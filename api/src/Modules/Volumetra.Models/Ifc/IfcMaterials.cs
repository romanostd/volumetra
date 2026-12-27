using Xbim.Ifc4.Interfaces;

namespace Volumetra.Models.Ifc;

internal static class IfcMaterials
{
    public static List<Material> Of(IIfcElement element, IIfcTypeObject? type, IfcUnits units)
    {
        var own = Read(element.HasAssociations, units);
        return own.Count > 0 || type is null ? own : Read(type.HasAssociations, units);
    }

    private static List<Material> Read(IEnumerable<IIfcRelAssociates> associations, IfcUnits units)
    {
        var materials = associations
            .OfType<IIfcRelAssociatesMaterial>()
            .SelectMany(association => Read(association.RelatingMaterial, units))
            .ToList();
        var layers = materials.Where(material => material.Thickness is not null).ToList();
        return layers.Count > 0 ? layers : [.. materials.Distinct()];
    }

    private static IEnumerable<Material> Read(IIfcMaterialSelect? material, IfcUnits units) => material switch
    {
        IIfcMaterial m => Named(m),
        IIfcMaterialList list => list.Materials.SelectMany(m => Named(m)),
        IIfcMaterialLayerSetUsage usage => Read(usage.ForLayerSet, units),
        IIfcMaterialLayerSet set => set.MaterialLayers.SelectMany(layer => Read(layer, units)),
        IIfcMaterialLayer layer => Named(layer.Material, units.ToSi((double)layer.LayerThickness.Value, IfcUnitEnum.LENGTHUNIT)),
        IIfcMaterialProfileSetUsage usage => Read(usage.ForProfileSet, units),
        IIfcMaterialProfileSet set => set.MaterialProfiles.SelectMany(profile => Named(profile.Material)),
        IIfcMaterialProfile profile => Named(profile.Material),
        IIfcMaterialConstituentSet set => set.MaterialConstituents.SelectMany(constituent => Named(constituent.Material)),
        IIfcMaterialConstituent constituent => Named(constituent.Material),
        _ => [],
    };

    private static IEnumerable<Material> Named(IIfcMaterial? material, double? thickness = null)
    {
        var name = material?.Name.ToString()?.Trim();
        return string.IsNullOrEmpty(name) ? [] : [new Material(name, thickness is { } t ? Math.Round(t, 9) : null)];
    }
}
