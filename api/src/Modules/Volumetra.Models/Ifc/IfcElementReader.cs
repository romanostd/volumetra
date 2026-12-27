using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace Volumetra.Models.Ifc;

internal sealed record IfcContent(IReadOnlyList<BuildingElement> Elements, int Problems);

internal static class IfcElementReader
{
    private static readonly string[] SkippedGeometryTypes =
    [
        .. new[] { typeof(Xbim.Ifc2x3.EntityFactoryIfc2x3), typeof(Xbim.Ifc4.EntityFactoryIfc4), typeof(Xbim.Ifc4x3.EntityFactoryIfc4x3Add2) }
            .SelectMany(factory => factory.Assembly.GetTypes())
            .Where(type => !type.IsAbstract && typeof(IIfcRepresentationItem).IsAssignableFrom(type))
            .Select(type => type.Name.ToUpperInvariant())
            .Distinct(),
    ];

    public static bool Supports(string schema) => FactoryFor(schema) is not null;

    public static IfcContent Read(Stream ifc, string schema, long size)
    {
        RequireCultureData();
        var factory = FactoryFor(schema) ?? throw new NotSupportedException($"Schema {schema}.");
        using var model = new MemoryModel(factory, NullLoggerFactory.Instance) { AllowMissingReferences = true };
        var problems = model.LoadStep21(ifc, size, null, SkippedGeometryTypes);

        using var inverses = model.BeginInverseCaching();
        var units = new IfcUnits(model);

        var elements = model.Instances.OfType<IIfcElement>()
            .Where(element => !IsCutoutOfAnotherElement(element))
            .ToList();
        var unique = elements
            .Where(element => !string.IsNullOrEmpty(element.GlobalId.ToString()))
            .DistinctBy(element => element.GlobalId.ToString(), StringComparer.Ordinal)
            .Select(element => ToBuildingElement(element, units))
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

    private static bool IsCutoutOfAnotherElement(IIfcElement element) => element is IIfcFeatureElement;

    private static BuildingElement ToBuildingElement(IIfcElement element, IfcUnits units)
    {
        var quantities =
            from relation in element.IsDefinedBy
            from definition in relation.RelatingPropertyDefinition.PropertySetDefinitions
            let set = definition as IIfcElementQuantity
            where set is not null
            from physical in set.Quantities
            let quantity = ToQuantity(set, physical, units)
            where quantity is not null
            select quantity;
        var type = element.IsTypedBy.FirstOrDefault()?.RelatingType;

        return new BuildingElement(
            element.GlobalId.ToString()!,
            element.ExpressType.Name,
            element.Name?.ToString(),
            type?.Name?.ToString(),
            element.Decomposes.Select(relation => relation.RelatingObject).OfType<IIfcElement>().FirstOrDefault()?.GlobalId.ToString(),
            IfcMaterials.Of(element, type, units),
            quantities.ToList());
    }

    private static Quantity? ToQuantity(IIfcElementQuantity set, IIfcPhysicalQuantity physical, IfcUnits units)
    {
        (Measure Measure, double Value, IfcUnitEnum? UnitType)? measured = physical switch
        {
            IIfcQuantityLength q => (Measure.Length, q.LengthValue, IfcUnitEnum.LENGTHUNIT),
            IIfcQuantityArea q => (Measure.Area, q.AreaValue, IfcUnitEnum.AREAUNIT),
            IIfcQuantityVolume q => (Measure.Volume, q.VolumeValue, IfcUnitEnum.VOLUMEUNIT),
            IIfcQuantityWeight q => (Measure.Weight, q.WeightValue, IfcUnitEnum.MASSUNIT),
            IIfcQuantityCount q => (Measure.Count, Convert.ToDouble(q.CountValue.Value, CultureInfo.InvariantCulture), null),
            _ => null,
        };
        if (measured is not var (measure, value, unitType))
        {
            return null;
        }

        var own = ((IIfcPhysicalSimpleQuantity)physical).Unit;
        return new Quantity(
            set.Name?.ToString() ?? "",
            physical.Name.ToString()!,
            measure,
            value,
            unitType is { } type ? units.For(type, own)?.Symbol : "un",
            unitType is { } kind ? units.ToSi(value, kind, own) : value);
    }
}
