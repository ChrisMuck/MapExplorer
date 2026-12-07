using System.Text;
using WorldGen;

/// <summary>
/// Pins the special locations the generator places for a set of seeds. The placement rules moved from fixed code
/// into a table (see docs/archiv/world_generator_location_data_concept.md); this test proves that the table reproduces the
/// worlds the code produced before. Set GOLDEN_PRINT=1 to print new digests after an intended change.
/// </summary>
public sealed class WorldGeneratorPlacementTests
{
    private static readonly (uint Seed, int Width, int Height, int Factions, float Density, ulong Digest)[] Cases =
    {
        (1, 30, 22, 2, 1f, 7373828499751341977UL),
        (2, 30, 22, 2, 1f, 5048669873420997542UL),
        (3, 30, 22, 2, 1f, 4400303911272183130UL),
        (4, 30, 22, 2, 2.2f, 125149475340373125UL),
        (5, 30, 22, 2, 2.2f, 13553277299162189991UL),
        (6, 30, 22, 2, 2.2f, 16174546381001604155UL),
        (7, 30, 22, 2, 3.5f, 14715764634725514784UL),
        (8, 30, 22, 2, 3.5f, 7529701945332520377UL),
        (9, 30, 22, 2, 3.5f, 446452806983275128UL),
        (10, 30, 22, 3, 1f, 8094183152220194825UL),
        (11, 30, 22, 3, 1f, 1026790857578209822UL),
        (12, 30, 22, 3, 1f, 14701567001123391910UL),
        (13, 30, 22, 3, 2.2f, 10629845083050112803UL),
        (14, 30, 22, 3, 2.2f, 7065965490037214751UL),
        (15, 30, 22, 3, 2.2f, 5854317957960073662UL),
        (16, 30, 22, 3, 3.5f, 13380675133145158645UL),
        (17, 30, 22, 3, 3.5f, 6827068729579940738UL),
        (18, 30, 22, 3, 3.5f, 10237754614376539235UL),
        (19, 30, 22, 4, 1f, 13491225073277333154UL),
        (20, 30, 22, 4, 1f, 10486237740511161633UL),
        (21, 30, 22, 4, 1f, 5308948969391818373UL),
        (22, 30, 22, 4, 2.2f, 9076810538480797629UL),
        (23, 30, 22, 4, 2.2f, 17227969105177169272UL),
        (24, 30, 22, 4, 2.2f, 14042973085820576743UL),
        (25, 30, 22, 4, 3.5f, 18207875958577441569UL),
        (26, 30, 22, 4, 3.5f, 7286621553878658238UL),
        (27, 30, 22, 4, 3.5f, 4223036412622565382UL),
        (28, 40, 30, 2, 1f, 4318980660162783547UL),
        (29, 40, 30, 2, 1f, 12195536801235689186UL),
        (30, 40, 30, 2, 1f, 12214049083154866202UL),
        (31, 40, 30, 2, 2.2f, 12736839063195918290UL),
        (32, 40, 30, 2, 2.2f, 1307128990630539726UL),
        (33, 40, 30, 2, 2.2f, 4585979179205739752UL),
        (34, 40, 30, 2, 3.5f, 8440845230426088728UL),
        (35, 40, 30, 2, 3.5f, 4031431594049513880UL),
        (36, 40, 30, 2, 3.5f, 11095562664532705058UL),
        (37, 40, 30, 3, 1f, 1768883872978200469UL),
        (38, 40, 30, 3, 1f, 17980898914928165613UL),
        (39, 40, 30, 3, 1f, 14501949837866889528UL),
        (40, 40, 30, 3, 2.2f, 669267660993972418UL),
        (41, 40, 30, 3, 2.2f, 10102304993684612525UL),
        (42, 40, 30, 3, 2.2f, 10050481283230742016UL),
        (43, 40, 30, 3, 3.5f, 7447621308146316355UL),
        (44, 40, 30, 3, 3.5f, 1865463966384207287UL),
        (45, 40, 30, 3, 3.5f, 5552228572255862975UL),
        (46, 40, 30, 4, 1f, 8525818510635910552UL),
        (47, 40, 30, 4, 1f, 12066080226944708361UL),
        (48, 40, 30, 4, 1f, 7268226764578121873UL),
        (49, 40, 30, 4, 2.2f, 7995068717463666246UL),
        (50, 40, 30, 4, 2.2f, 17321875313482376783UL),
        (51, 40, 30, 4, 2.2f, 16866040299768557741UL),
        (52, 40, 30, 4, 3.5f, 6828260008982552656UL),
        (53, 40, 30, 4, 3.5f, 3601268623781429941UL),
        (54, 40, 30, 4, 3.5f, 436774905297552573UL),
        (55, 60, 45, 2, 1f, 15365880111141718329UL),
        (56, 60, 45, 2, 1f, 9000132179308629760UL),
        (57, 60, 45, 2, 1f, 2829853135134265455UL),
        (58, 60, 45, 2, 2.2f, 3462930123913318676UL),
        (59, 60, 45, 2, 2.2f, 16957968865491545823UL),
        (60, 60, 45, 2, 2.2f, 10682644755074488032UL),
        (61, 60, 45, 2, 3.5f, 2750037117124861748UL),
        (62, 60, 45, 2, 3.5f, 738761314923635467UL),
        (63, 60, 45, 2, 3.5f, 2158720350152494798UL),
        (64, 60, 45, 3, 1f, 10513957345692527164UL),
        (65, 60, 45, 3, 1f, 1676029383941403870UL),
        (66, 60, 45, 3, 1f, 6885221140531139096UL),
        (67, 60, 45, 3, 2.2f, 15436467253260492036UL),
        (68, 60, 45, 3, 2.2f, 3425998341538659673UL),
        (69, 60, 45, 3, 2.2f, 2623229100070103624UL),
        (70, 60, 45, 3, 3.5f, 15018306666664636723UL),
        (71, 60, 45, 3, 3.5f, 2012908812313013663UL),
        (72, 60, 45, 3, 3.5f, 611981436359569493UL),
        (73, 60, 45, 4, 1f, 14547461838353434450UL),
        (74, 60, 45, 4, 1f, 12287914387770089559UL),
        (75, 60, 45, 4, 1f, 16123531510956381958UL),
        (76, 60, 45, 4, 2.2f, 18242339291736657981UL),
        (77, 60, 45, 4, 2.2f, 2641428561928252468UL),
        (78, 60, 45, 4, 2.2f, 11287175485488864710UL),
        (79, 60, 45, 4, 3.5f, 11393894717489365173UL),
        (80, 60, 45, 4, 3.5f, 4994430793268881493UL),
        (81, 60, 45, 4, 3.5f, 520899712396347129UL),
        (82, 90, 68, 2, 1f, 77171090399823833UL),
        (83, 90, 68, 2, 1f, 7017690425668482566UL),
        (84, 90, 68, 2, 1f, 6212921942879363674UL),
        (85, 90, 68, 2, 2.2f, 15961057856129926160UL),
        (86, 90, 68, 2, 2.2f, 12011195743711697245UL),
        (87, 90, 68, 2, 2.2f, 14249175315567004819UL),
        (88, 90, 68, 2, 3.5f, 5539031119627352197UL),
        (89, 90, 68, 2, 3.5f, 6224111025378870031UL),
        (90, 90, 68, 2, 3.5f, 13424034206466734911UL),
        (91, 90, 68, 3, 1f, 15001914920765917672UL),
        (92, 90, 68, 3, 1f, 18384412489873703029UL),
        (93, 90, 68, 3, 1f, 1405236426398257250UL),
        (94, 90, 68, 3, 2.2f, 17401132385641066034UL),
        (95, 90, 68, 3, 2.2f, 10419836547839918964UL),
        (96, 90, 68, 3, 2.2f, 8062023492440279196UL),
        (97, 90, 68, 3, 3.5f, 2128509504019568647UL),
        (98, 90, 68, 3, 3.5f, 5333033033662488166UL),
        (99, 90, 68, 3, 3.5f, 16999846642214558626UL),
        (100, 90, 68, 4, 1f, 9200314401663111706UL),
        (101, 90, 68, 4, 1f, 11853569441361953777UL),
        (102, 90, 68, 4, 1f, 14363925552266120461UL),
        (103, 90, 68, 4, 2.2f, 537998805730995086UL),
        (104, 90, 68, 4, 2.2f, 15467457602066625793UL),
        (105, 90, 68, 4, 2.2f, 6412986523299125262UL),
        (106, 90, 68, 4, 3.5f, 16286637973327734621UL),
        (107, 90, 68, 4, 3.5f, 5123055993247243101UL),
        (108, 90, 68, 4, 3.5f, 8688069298058856485UL),
    };

    // The generator names its locations by catalog variant id now; the pinned digests were taken with the old display names.
    private static readonly Dictionary<string, string> LegacyNames = new()
    {
        ["broken-bridge"] = "Zerstörte Brücke",
        ["blocked-pass"] = "Verschütteter Pass",
        ["old-ruin"] = "Alte Ruine",
        ["marked-grave"] = "Vergessenes Grab",
        ["stone-circle"] = "Steinkreis",
        ["ruined-shrine"] = "Verfallener Schrein",
        ["sealed-gate"] = "Versiegeltes Tor",
        ["sealed-cave"] = "Verschlossene Höhle",
        ["warded-threshold"] = "Gebannte Schwelle",
        ["abandoned-camp"] = "Verlassenes Lager",
        ["cold-fireplace"] = "Kalte Feuerstelle",
        ["broken-cart"] = "Zerbrochener Karren",
        ["old-boat-camp"] = "Altes Bootslager",
        ["freshwater-spring"] = "Süßwasserquelle",
        ["fishing-grounds"] = "Fischgrund",
        ["healing-herbs"] = "Heilkräuter",
        ["timber-stand"] = "Holzbestand",
        ["salt-deposit"] = "Salzvorkommen",
        ["berry-grove"] = "Beerenhain",
        ["restless-marsh"] = "Giftiger Sumpf",
        ["volcanic-vent"] = "Vulkanschlund",
        ["dead-zone"] = "Tote Zone",
        ["signal-tower"] = "Signalturm",
        ["wind-carved-peak"] = "Gipfelmal",
        ["colossus-statue"] = "Kolossstatue",
        ["old-lighthouse"] = "Alter Leuchtturm",
        ["border-stones"] = "Grenzsteine",
        ["border-warning-sign"] = "Warnzeichen",
        ["skull-marks"] = "Schädelmarken",
        ["wind-ribbons"] = "Bänder im Wind"
    };

    public void RunAll()
    {
        var print = Environment.GetEnvironmentVariable("GOLDEN_PRINT") == "1";
        var index = 0;
        foreach (var testCase in BuildCases())
        {
            var digest = DigestFor(testCase.Seed, testCase.Width, testCase.Height, testCase.Factions, testCase.Density);
            if (print)
            {
                Console.WriteLine($"        ({testCase.Seed}, {testCase.Width}, {testCase.Height}, {testCase.Factions}, {testCase.Density.ToString(System.Globalization.CultureInfo.InvariantCulture)}f, {digest}UL),");
            }
            else if (index < Cases.Length && Cases[index].Digest != digest)
            {
                throw new InvalidOperationException($"Generator placement changed for seed {testCase.Seed} ({testCase.Width}x{testCase.Height}, {testCase.Factions} factions, density {testCase.Density}): expected {Cases[index].Digest}, got {digest}.");
            }

            index++;
        }

        if (!print && index != Cases.Length)
        {
            throw new InvalidOperationException($"Expected {Cases.Length} generator placement cases but ran {index}.");
        }
    }

    public static IEnumerable<(uint Seed, int Width, int Height, int Factions, float Density)> BuildCases()
    {
        var sizes = new[] { (30, 22), (40, 30), (60, 45), (90, 68) };
        var factionCounts = new[] { 2, 3, 4 };
        var densities = new[] { 1.0f, 2.2f, 3.5f };
        uint seed = 1;
        foreach (var size in sizes)
        {
            foreach (var factions in factionCounts)
            {
                foreach (var density in densities)
                {
                    for (var repeat = 0; repeat < 3; repeat++)
                    {
                        yield return (seed++, size.Item1, size.Item2, factions, density);
                    }
                }
            }
        }
    }

    public static ulong DigestFor(uint seed, int width, int height, int factions, float density, PlacementTable? placement = null)
    {
        var parameters = new GenerationParams
        {
            Seed = seed,
            MapWidth = width,
            MapHeight = height,
            FactionCount = factions,
            LocationDensity = density,
            Placement = placement
        };
        var world = new WorldGenerator().Generate(parameters);
        var text = new StringBuilder();
        foreach (var special in world.Specials)
        {
            text.Append(special.Cell.I).Append('|').Append(special.Archetype).Append('|').Append(LegacyNames.TryGetValue(special.Variant, out var legacy) ? legacy : special.Variant)
                .Append('|').Append(special.Owner).Append('|').Append(special.WatchedBy).Append('|').Append(special.Ancient)
                .Append('|').Append(string.Join(",", special.Modifiers)).Append('|').Append(string.Join(",", special.ContextTags))
                .Append('|').Append(string.Join(",", special.EvidenceSeedIds.Where(id => !id.StartsWith("evidence-site-", StringComparison.Ordinal)))).Append('|').Append(special.Anchor.Kind);
            foreach (var cell in special.Anchor.Cells)
            {
                text.Append(':').Append(cell.I).Append('b').Append(cell.Biome);
            }

            text.Append('\n');
        }

        text.Append("cells:");
        foreach (var cell in world.Grid.Cells)
        {
            text.Append(cell.Biome).Append(cell.Special == null ? "-" : LegacyNames.TryGetValue(cell.Special, out var legacy) ? legacy : cell.Special).Append(';');
        }

        ulong hash = 14695981039346656037UL;
        foreach (var b in Encoding.UTF8.GetBytes(text.ToString()))
        {
            hash = (hash ^ b) * 1099511628211UL;
        }

        return hash;
    }
}
