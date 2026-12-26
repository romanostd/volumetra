using System.Globalization;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace Volumetra.Models.Ifc;

/// <summary>Unidades do projeto, que valem quando a própria quantidade não declara a sua.</summary>
internal sealed class IfcUnits(IModel model)
{
    private readonly Dictionary<IfcUnitEnum, IIfcNamedUnit> _project = model.Instances.OfType<IIfcUnitAssignment>()
        .SelectMany(assignment => assignment.Units)
        .OfType<IIfcNamedUnit>()
        .GroupBy(unit => unit.UnitType)
        .ToDictionary(group => group.Key, group => group.First());

    public IIfcNamedUnit? For(IfcUnitEnum type, IIfcNamedUnit? own = null) => own ?? _project.GetValueOrDefault(type);

    /// <returns>Null quando a unidade falta ou não é das que se somam aqui.</returns>
    public double? ToSi(double value, IfcUnitEnum type, IIfcNamedUnit? own = null) =>
        For(type, own) is { } unit && unit.UnitType == type ? value * Factor(unit) : null;

    private static double? Factor(IIfcNamedUnit unit) => unit switch
    {
        IIfcSIUnit si => Factor(si),
        IIfcConversionBasedUnit { ConversionFactor: { UnitComponent: IIfcNamedUnit reference } factor } =>
            Convert.ToDouble(factor.ValueComponent.Value, CultureInfo.InvariantCulture) * Factor(reference),
        _ => null,
    };

    private static double? Factor(IIfcSIUnit unit)
    {
        var prefix = unit.Prefix switch
        {
            null => 1,
            IfcSIPrefix.KILO => 1e3,
            IfcSIPrefix.HECTO => 1e2,
            IfcSIPrefix.DECA => 1e1,
            IfcSIPrefix.DECI => 1e-1,
            IfcSIPrefix.CENTI => 1e-2,
            IfcSIPrefix.MILLI => 1e-3,
            IfcSIPrefix.MICRO => 1e-6,
            _ => (double?)null,
        };
        return unit.Name switch
        {
            IfcSIUnitName.METRE => prefix,
            // O prefixo é do metro: milímetro ao quadrado, e não milésimo de metro quadrado.
            IfcSIUnitName.SQUARE_METRE => prefix * prefix,
            IfcSIUnitName.CUBIC_METRE => prefix * prefix * prefix,
            IfcSIUnitName.GRAM => prefix / 1000,
            _ => null,
        };
    }
}
