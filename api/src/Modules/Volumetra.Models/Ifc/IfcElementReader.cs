using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace Volumetra.Models.Ifc;

/// <param name="Problems">Trechos do arquivo que não puderam ser lidos: pode faltar elemento ou quantidade.</param>
internal sealed record IfcContent(IReadOnlyList<BuildingElement> Elements, int Problems);

internal static class IfcElementReader
{
    // A geometria é mais de 80% das entidades do arquivo, e aqui ninguém a usa. Sem ela, um IFC
    // de 53 MB vai de 1 milhão de entidades para 8 mil, o que cabe na memória da hospedagem.
    private static readonly string[] Geometry =
    [
        .. new[] { typeof(Xbim.Ifc2x3.EntityFactoryIfc2x3), typeof(Xbim.Ifc4.EntityFactoryIfc4), typeof(Xbim.Ifc4x3.EntityFactoryIfc4x3Add2) }
            .SelectMany(factory => factory.Assembly.GetTypes())
            .Where(type => !type.IsAbstract && typeof(IIfcRepresentationItem).IsAssignableFrom(type))
            .Select(type => type.Name.ToUpperInvariant())
            .Distinct(),
    ];

    public static bool Supports(string schema) => FactoryFor(schema) is not null;

    /// <param name="ifc">Conteúdo descompactado, com o cabeçalho já conferido.</param>
    public static IfcContent Read(Stream ifc, string schema, long size)
    {
        RequireCultureData();
        var factory = FactoryFor(schema) ?? throw new NotSupportedException($"Schema {schema}.");
        using var model = new MemoryModel(factory, NullLoggerFactory.Instance) { AllowMissingReferences = true };
        var problems = model.LoadStep21(ifc, size, null, Geometry);

        // Sem o cache, cada element.IsDefinedBy percorre todas as relações do arquivo.
        using var inverses = model.BeginInverseCaching();
        var projectUnits = model.Instances.OfType<IIfcUnitAssignment>()
            .SelectMany(assignment => assignment.Units)
            .OfType<IIfcNamedUnit>()
            .GroupBy(unit => unit.UnitType)
            .ToDictionary(group => group.Key, group => group.First());

        var elements = model.Instances.OfType<IIfcElement>()
            // Aberturas são recortes em outro elemento, não algo que se orce.
            .Where(element => element is not IIfcFeatureElement)
            .ToList();
        var unique = elements
            .Where(element => !string.IsNullOrEmpty(element.GlobalId.ToString()))
            // GlobalId diferencia maiúsculas de minúsculas. Repetido, não dá para saber a quem o 3D se refere.
            .DistinctBy(element => element.GlobalId.ToString(), StringComparer.Ordinal)
            .Select(element => ToBuildingElement(element, projectUnits))
            .ToList();

        return new(unique, problems + elements.Count - unique.Count);
    }

    private static IEntityFactory? FactoryFor(string schema) => schema.ToUpperInvariant() switch
    {
        "IFC2X3" => new Xbim.Ifc2x3.EntityFactoryIfc2x3(),
        "IFC4" => new Xbim.Ifc4.EntityFactoryIfc4(),
        "IFC4X3" or "IFC4X3_ADD1" or "IFC4X3_ADD2" => new Xbim.Ifc4x3.EntityFactoryIfc4x3Add2(),
        _ => null,
    };

    // Sem dados de cultura (modo invariante, padrão nas imagens mínimas do .NET), o xBIM lê todo
    // número do IFC como 0 e não avisa. Quantidade errada em silêncio é pior do que não subir.
    public static void RequireCultureData()
    {
        try
        {
            CultureInfo.GetCultureInfo("en-US");
        }
        catch (CultureNotFoundException exception)
        {
            throw new InvalidOperationException(
                "A leitura do IFC exige ICU. Use uma imagem com ICU e desligue DOTNET_SYSTEM_GLOBALIZATION_INVARIANT.",
                exception);
        }
    }

    private static BuildingElement ToBuildingElement(
        IIfcElement element,
        Dictionary<IfcUnitEnum, IIfcNamedUnit> projectUnits)
    {
        var quantities =
            from relation in element.IsDefinedBy
            from definition in relation.RelatingPropertyDefinition.PropertySetDefinitions
            let set = definition as IIfcElementQuantity
            where set is not null
            from physical in set.Quantities
            let quantity = ToQuantity(set, physical, projectUnits)
            where quantity is not null
            select quantity;

        return new BuildingElement(
            element.GlobalId.ToString()!,
            element.ExpressType.Name,
            element.Name?.ToString(),
            MarkConflicts(quantities));
    }

    // O Revit 2021, por exemplo, grava o NetVolume da parede duas vezes, uma delas em mm³ com
    // unidade de m³. Escolher um dos valores aqui seria adivinhar em silêncio.
    private static List<Quantity> MarkConflicts(IEnumerable<Quantity> quantities) =>
        quantities
            .GroupBy(quantity => (quantity.Set, quantity.Name))
            .SelectMany(same => same.Distinct().Count() > 1
                ? same.Select(quantity => quantity with { Conflicting = true })
                : same)
            .ToList();

    private static Quantity? ToQuantity(
        IIfcElementQuantity set,
        IIfcPhysicalQuantity physical,
        Dictionary<IfcUnitEnum, IIfcNamedUnit> projectUnits)
    {
        (double Value, IfcUnitEnum? UnitType)? measure = physical switch
        {
            IIfcQuantityLength q => (q.LengthValue, IfcUnitEnum.LENGTHUNIT),
            IIfcQuantityArea q => (q.AreaValue, IfcUnitEnum.AREAUNIT),
            IIfcQuantityVolume q => (q.VolumeValue, IfcUnitEnum.VOLUMEUNIT),
            IIfcQuantityWeight q => (q.WeightValue, IfcUnitEnum.MASSUNIT),
            IIfcQuantityCount q => (Convert.ToDouble(q.CountValue.Value, CultureInfo.InvariantCulture), null),
            _ => null,
        };
        if (measure is not { } found)
        {
            return null;
        }

        var ownUnit = ((IIfcPhysicalSimpleQuantity)physical).Unit;
        var unit = ownUnit ?? (found.UnitType is { } type ? projectUnits.GetValueOrDefault(type) : null);
        var symbol = found.UnitType is null ? "un" : unit?.Symbol;

        return new Quantity(set.Name?.ToString() ?? "", physical.Name.ToString()!, found.Value, symbol);
    }
}
