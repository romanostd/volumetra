using System.Globalization;
using Xbim.Ifc4.Interfaces;
using Xbim.IO.Memory;

namespace Volumetra.Models;

internal static class IfcElementReader
{
    public static IReadOnlyList<BuildingElement> Read(string path)
    {
        using var model = MemoryModel.OpenRead(path);
        // Sem o cache, cada element.IsDefinedBy percorre todas as relações do arquivo.
        using var inverses = model.BeginInverseCaching();
        var projectUnits = model.Instances.OfType<IIfcUnitAssignment>()
            .SelectMany(assignment => assignment.Units)
            .OfType<IIfcNamedUnit>()
            .GroupBy(unit => unit.UnitType)
            .ToDictionary(group => group.Key, group => group.First());

        return model.Instances.OfType<IIfcElement>()
            // Aberturas são recortes em outro elemento, não algo que se orce.
            .Where(element => element is not IIfcFeatureElement)
            .Select(element => ToBuildingElement(element, projectUnits))
            .ToList();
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
            quantities.ToList());
    }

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
