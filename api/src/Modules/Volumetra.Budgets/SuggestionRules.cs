namespace Volumetra.Budgets;

internal sealed record SizedComposition(double Size, string Code);

internal sealed record LayerRule(
    string Name, string[] Words, string[] Except, double Tolerance, params SizedComposition[] Sizes);

internal sealed record WholeRule(
    string[] Types, string[] Words, string[] Except, string Unit, params string[] Codes);

internal static class SuggestionRules
{
    public static readonly IReadOnlyList<string> AreaNames = ["NetSideArea", "NetArea", "GrossSideArea", "GrossArea", "Area"];

    public static readonly IReadOnlyList<string> VolumeNames = ["NetVolume", "GrossVolume"];

    public static readonly IReadOnlyList<string> LengthNames = ["Length"];

    private const string Wall = "IfcWall";
    private const string Slab = "IfcSlab";
    private const string Roof = "IfcRoof";
    private const string Covering = "IfcCovering";

    private static readonly string[] Concrete = ["concreto", "concrete", "beton", "stahlbeton", "ortbeton", "betong", "hormigon"];

    private static readonly string[] NotCastConcrete =
    [
        "bloco", "block", "cmu", "masonry", "celular", "aerated", "autoclaved", "porenbeton", "gasbeton", "leve", "leicht",
        "lightweight", "magro", "lean", "telha", "tile", "precast", "pre-moldad", "premoldad",
    ];

    private static readonly string[] CeramicTiles =
        ["porcelanato", "porcelain", "piso ceramico", "ceramic tile", "floor tile", "ceramica", "fliesen"];

    private static readonly string[] Plasterboard =
        ["drywall", "gesso acartonado", "gypsum board", "gypsum wall board", "plasterboard", "gipskarton"];

    public static readonly IReadOnlyList<LayerRule> WallLayers =
    [
        new("cellular", ["concreto celular", "aerated", "autoclaved", "porenbeton", "gasbeton"], [], 0.025,
            new(0.10, "101154"), new(0.15, "101155"), new(0.20, "101156")),
        new("concrete-block", ["bloco de concreto", "blocos de concreto", "concrete block", "concrete masonry", "cmu"], [], 0.015,
            new(0.09, "103316"), new(0.14, "103318"), new(0.19, "103320")),
        new("solid-brick", ["tijolo macico", "solid brick"], [], 0.02, new SizedComposition(0.10, "101159")),
        new("ceramic-block", ["bloco ceramico", "blocos ceramicos", "tijolo", "ceramic block", "brick", "ziegel", "ladrillo"],
            ["macico", "solid", "concret"], 0.015,
            new(0.09, "103364"), new(0.115, "103366"), new(0.14, "103368"), new(0.19, "103370")),
    ];

    public static readonly IReadOnlyList<string> PlasterWords =
        ["reboco", "emboco", "massa unica", "argamassa", "plaster", "putz", "stucco", "render"];

    public static readonly IReadOnlyList<string> PlasterExceptions =
        [.. Plasterboard, "assentamento", "rendering"];

    public static readonly IReadOnlyList<string> InnerPlasterCodes = ["87879", "104958"];

    public static readonly IReadOnlyList<string> OuterPlasterCodes = ["87905", "87775"];

    public static readonly IReadOnlyList<string> OuterWords = ["extern", "fachada", "exterior", "facade", "aussen"];

    public static readonly IReadOnlyList<LayerRule> FloorLayers =
    [
        new("screed", ["contrapiso", "screed", "estrich"], [], 0.01,
            new(0.02, "87620"), new(0.03, "87630"), new(0.04, "87640")),
        new("tiles", CeramicTiles, ["telha", "roof"], 0.02, new SizedComposition(0.01, "87248")),
    ];

    public static readonly IReadOnlyList<WholeRule> Whole =
    [
        new([Wall], Plasterboard, [.. Concrete, "tijolo", "brick", "bloco", "block"], "m²", "96359"),
        new([Wall], Concrete, NotCastConcrete, "m³", "99439"),
        new([Slab], Concrete, NotCastConcrete, "m³", "103675"),
        new(["IfcBeam"], Concrete, NotCastConcrete, "m³", "103675"),
        new(["IfcColumn"], Concrete, NotCastConcrete, "m³", "103672"),
        new(["IfcFooting"], Concrete, NotCastConcrete, "m³", "96558"),
        new(["IfcStair", "IfcStairFlight"], Concrete, NotCastConcrete, "m³", "103686"),
        new([Roof, Slab, Covering], ["telha ceramica", "telha de barro", "clay tile", "roof tile", "dachziegel"],
            ["concret"], "m²", "94195", "92539"),
        new([Roof, Slab, Covering], ["telha de concreto", "concrete tile", "concrete roof tile"], [], "m²", "94189", "92539"),
        new([Roof, Slab, Covering], ["fibrocimento", "fiber cement", "fibre cement"], [], "m²", "94207"),
        new([Roof, Slab, Covering], ["telha metalica", "telha de aco", "metal roof", "standing seam"],
            ["termoacustica", "sandwich", "sanduiche"], "m²", "94213"),
        new([Roof, Slab, Covering], ["telha termoacustica", "telha sanduiche", "sandwich panel"], [], "m²", "94216"),
        new([Covering], ["forro de gesso", "forro em drywall", .. Plasterboard], [], "m²", "96110"),
        new([Covering], ["forro de pvc", "forro em pvc", "pvc ceiling"], [], "m²", "96111"),
        new([Covering], ["forro mineral", "fibra mineral", "mineral fiber", "mineral fibre", "acoustic ceiling"], [], "m²", "104757"),
        new([Covering], CeramicTiles, ["telha", "roof", "wall", "parede"], "m²", "87248"),
        new(["IfcWindow"], ["aluminio", "aluminum", "aluminium"], [], "m²", "94570"),
        new(["IfcDoor"], ["porta de correr de aluminio", "aluminium sliding", "aluminum sliding"], [], "m²", "100702"),
        new(["IfcRailing"], ["aco galvanizado", "galvanized steel", "galvanised steel"], [], "m", "99842"),
        new(["IfcSanitaryTerminal", "IfcFlowTerminal"], ["bacia sanitaria", "vaso sanitario", "toilet", "water closet"], [], "un", "86888"),
        new(["IfcSanitaryTerminal", "IfcFlowTerminal"], ["lavatorio com coluna", "pedestal sink", "pedestal lavatory"], [], "un", "86903"),
    ];

    public static readonly LayerRule WoodenDoor = new(
        "wooden-door", ["madeira", "wood", "wooden", "timber", "holz"], ["vidro", "glass", "correr", "sliding", "dupla", "double"], 0.05,
        new(0.60, "90841"), new(0.70, "90842"), new(0.80, "90843"), new(0.90, "90844"));
}
