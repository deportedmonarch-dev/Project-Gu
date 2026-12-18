using System.Globalization;
using System.Xml.Linq;
using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using Verse;

internal static class AscensionChecks
{
    internal static void Run(string root)
    {
        var balance = ReadBalance(root);
        var record = balance.lifestyles[0].records[0];
        Check(record.Points(0) == 0 && record.Points(record.halfSaturation) == record.cap / 2,
            "A record starts at zero and reaches half its cap at half-saturation.");
        float secondGain = record.Points(2 * record.halfSaturation) - record.Points(record.halfSaturation);
        Check(secondGain > 0 && secondGain < record.cap / 2 && record.Points(10000 * record.halfSaturation) < record.cap,
            "Repeating a record gives smaller gains below its cap.");

        AscensionQi EvaluateHuman(Func<RecordDef, float> counts) => GuAscension.AssessHuman(balance, 4, 2, 70, 0.8f, false, counts);
        var human = EvaluateHuman(def => def.defName is "KillsHumanlikes" or "PawnsDownedHumanlikes" ? 0 : 5000);
        Check(human.Condition == AscensionQiCondition.Abundant && human.Contributors.All(entry => !entry.Label.StartsWith("Combat")),
            "Two productive non-combat lifestyles can reach Abundant.");
        Check(human.Contributors.Count == 5 + 2 * balance.lifestyleGroupsCounted
            && human.Available == Math.Min(100, (int)Math.Round(human.Contributors.Sum(entry => entry.Points))),
            "Only the best lifestyles contribute to the itemized, capped Human Qi total.");
        var withoutRecords = EvaluateHuman(_ => 0);
        Check(withoutRecords.Available == 60 && withoutRecords.Condition == AscensionQiCondition.Sufficient
            && withoutRecords.Contributors.Single(entry => entry.Label == "Attainment").Points == 8,
            "Aperture, aptitude, health and neutral attainment add their configured points.");

        foreach (var (value, expected) in new (int, GuImmortalGrade?)[]
        {
            (0, null), (1, GuImmortalGrade.Low), (39, GuImmortalGrade.Low),
            (40, GuImmortalGrade.Medium), (69, GuImmortalGrade.Medium), (70, GuImmortalGrade.High), (100, GuImmortalGrade.High)
        })
        {
            var assessment = GuAscension.Project(balance, Pool(100), Pool(value), Pool(100), false);
            Check(assessment.ProjectedQuality == value && assessment.ProjectedGrade == expected,
                $"Quality {value} uses the lowest pool and selects grade {expected}.");
        }
        Check(GuAscension.Project(balance, Pool(99), Pool(50), Pool(90), false).Risk == AscensionRiskBand.Low
            && GuAscension.Project(balance, Pool(100), Pool(50), Pool(90), false).Risk == AscensionRiskBand.Moderate
            && GuAscension.Project(balance, Pool(100), Pool(50), Pool(90), true).Risk == AscensionRiskBand.Extreme,
            "Instability bands use qi imbalance and physique volatility.");

        var tile = new Tile { PrimaryBiome = new BiomeDef { label = "fixture biome" }, hilliness = Hilliness.LargeHills };
        var origin = new AscensionContext(new Pawn(), new PlanetTile(0, 0));
        var tileOnly = GuAscension.Assess(origin, balance, tile);
        var unopenedMap = (Map)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Map));
        var withoutCell = GuAscension.Assess(origin with { Map = unopenedMap }, balance, tile);
        Check(tileOnly.Heaven.Available == 67 && tileOnly.Earth.Available == 59
            && tileOnly.Earth.Contributors.Last().Points == 0 && tileOnly.Heaven.Contributors[1].Reason.StartsWith("Tile estimate"),
            "Tile-only suitability uses biome and hilliness with provisional estimates for local factors.");
        Check(Same(tileOnly.Human, withoutCell.Human) && Same(tileOnly.Heaven, withoutCell.Heaven)
            && Same(tileOnly.Earth, withoutCell.Earth) && tileOnly.ProjectedQuality == withoutCell.ProjectedQuality
            && tileOnly.ProjectedGrade == withoutCell.ProjectedGrade && tileOnly.Risk == withoutCell.Risk
            && tileOnly.ProjectedInstability == withoutCell.ProjectedInstability,
            "Without a cell, assessment ignores map data and reports deterministic contributions.");
        Console.WriteLine("PASS ascension contributors, best lifestyles, grade and risk boundaries, tile-only assessment and determinism.");
    }

    private static AscensionQi Pool(int available) => new(available, AscensionQiCondition.Sufficient, []);

    private static bool Same(AscensionQi first, AscensionQi second) => first.Available == second.Available
        && first.Condition == second.Condition && first.Contributors.SequenceEqual(second.Contributors);

    private static GuAscensionBalanceDef ReadBalance(string root)
    {
        var xml = XDocument.Load(Path.Combine(root, "Defs/GuAscensionBalanceDefs/GU_AscensionBalance.xml"));
        var node = xml.Root!.Elements().Single();
        var balance = new GuAscensionBalanceDef();
        ReadNumericFields(node, balance);
        balance.lifestyles = node.Element("lifestyles")!.Elements().Select(group => new AscensionLifestyle
        {
            label = (string)group.Element("label"),
            records = group.Element("records")!.Elements().Select(entry =>
            {
                string name = (string)entry.Element("record");
                var weight = new AscensionRecordWeight { record = new RecordDef { defName = name, label = name } };
                ReadNumericFields(entry, weight);
                return weight;
            }).ToList()
        }).ToList();
        balance.grades = node.Element("grades")!.Elements().Select(entry =>
        {
            var band = new AscensionGradeBand { grade = Enum.Parse<GuImmortalGrade>((string)entry.Element("grade")) };
            ReadNumericFields(entry, band);
            return band;
        }).ToList();
        return balance;
    }

    private static void ReadNumericFields(XElement node, object target)
    {
        foreach (var field in target.GetType().GetFields(System.Reflection.BindingFlags.Public
                     | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
        {
            if (field.FieldType != typeof(int) && field.FieldType != typeof(float)) continue;
            string value = node.Element(field.Name)!.Value;
            field.SetValue(target, Convert.ChangeType(value, field.FieldType, CultureInfo.InvariantCulture));
        }
    }

    private static void Check(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }
}
