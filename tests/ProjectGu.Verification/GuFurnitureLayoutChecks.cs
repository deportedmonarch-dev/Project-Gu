using System.Globalization;
using System.Xml.Linq;
using ProjectGu.Sustenance;
using UnityEngine;

internal static class GuFurnitureLayoutChecks
{
    // Regression floor for a stored Gu's visible figure (its larger dimension), in cells. Human review of the
    // native frames remains the acceptance criterion; this only catches figures collapsing towards dots.
    private const float LegibleFloor = 0.24f;

    internal static void Run(string root)
    {
        var defsRoot = Path.Combine(root, "Defs/ThingDefs");
        var furniture = XDocument.Load(Path.Combine(defsRoot, "GU_FeedingFurniture.xml"));
        var aspects = CapturedGuAspects(defsRoot);
        Check(aspects.Count >= 5, "Every captured Gu with project art declares its measured visible bounds");
        aspects["full-canvas fallback"] = new Vector2(1, 1);
        foreach (var name in new[] { "GU_SmallStorageBowl", "GU_LargeStorageBowl" })
        {
            var def = furniture.Root!.Elements().Single(node => node.Element("defName")?.Value == name);
            var extension = def.Element("modExtensions")!.Elements("li")
                .Single(li => (string?)li.Attribute("Class") == "ProjectGu.Sustenance.GuBowlBasin");
            var basin = new GuBowlBasin
            {
                centerOffset = ReadVector(extension, "centerOffset"),
                radii = ReadVector(extension, "radii"),
                visibleSize = (float)extension.Element("visibleSize")!,
                minVisibleSize = (float)extension.Element("minVisibleSize")!,
                maxDisplayed = (int)extension.Element("maxDisplayed")!
            };
            Check(basin.minVisibleSize >= LegibleFloor && basin.minVisibleSize <= basin.visibleSize,
                $"{name}: the shrink floor keeps figures legible");
            Check(basin.maxDisplayed >= 1 && basin.maxDisplayed <= GuFurnitureLayout.MaxPattern, $"{name}: bounded display");
            float halfFootprint = name == "GU_SmallStorageBowl" ? 0.5f : 1f;
            var species = aspects.ToArray();
            for (int count = 1; count <= basin.maxDisplayed; count++)
            {
                // Every species in every position, and a mixed arrangement.
                foreach (var (label, aspect) in species)
                    VerifyArrangement(basin, halfFootprint, count, _ => aspect, $"{name} with {count} {label}");
                VerifyArrangement(basin, halfFootprint, count, index => species[index % species.Length].Value, $"{name} with {count} mixed");
            }
        }
        (int Id, string Species)[] gu = { (1, "Moonlight"), (2, "Moonlight"), (3, "Liquor"), (4, "Moonlight"),
            (5, "Black Boar"), (6, "White Boar") };
        var diverse = GuFurnitureLayout.Representatives(gu, 3, entry => entry.Species);
        Check(diverse.Select(entry => entry.Id).SequenceEqual(new[] { 1, 3, 5 }),
            "The lowest ID of each species takes precedence over same-species duplicates");
        var spare = GuFurnitureLayout.Representatives(gu.Take(4).ToArray(), 3, entry => entry.Species);
        Check(spare.Select(entry => entry.Id).SequenceEqual(new[] { 1, 3, 2 }),
            "Spare positions use the lowest remaining IDs");
        Check(!GuFurnitureLayout.ShowCount(0, 6) && !GuFurnitureLayout.ShowCount(4, 6) && !GuFurnitureLayout.ShowCount(6, 6)
            && GuFurnitureLayout.ShowCount(7, 6) && GuFurnitureLayout.ShowCount(40, 6),
            "Count appears exactly when some Gu share a drawn figure");
        Check(GuFurnitureLayout.AltarFill(0, 8) == GuAltarFill.Empty
            && GuFurnitureLayout.AltarFill(1d / 75, 8) == GuAltarFill.Partial
            && GuFurnitureLayout.AltarFill(4 - 1d / 75, 8) == GuAltarFill.Partial
            && GuFurnitureLayout.AltarFill(4, 8) == GuAltarFill.Heavy
            && GuFurnitureLayout.AltarFill(8, 8) == GuAltarFill.Heavy, "Altar thresholds use physical stack equivalents");
        Console.WriteLine("PASS: Gu bowl figures fit the basin at legible size for every species and arrangement; representatives, count markers and altar fill thresholds.");
    }

    private static void VerifyArrangement(GuBowlBasin basin, float halfFootprint, int count, Func<int, Vector2> aspect, string context)
    {
        var centers = new List<Vector2>();
        var figures = new List<(Vector2 Center, Vector2 Half)>();
        for (int i = 0; i < count; i++)
        {
            var (center, half) = GuFurnitureLayout.BowlFigure(basin, count, i, aspect(i));
            float visible = 2 * Math.Max(half.x, half.y);
            Check(visible >= basin.minVisibleSize - 0.001f && visible >= LegibleFloor - 0.001f,
                $"{context}: figure {i} is legible ({visible:F3} cells)");
            Check(GuFurnitureLayout.OutlineInside(basin, center, half), $"{context}: figure {i} outline lies in the basin");
            Check(Math.Abs(center.x) + half.x < halfFootprint && Math.Abs(center.y) + half.y < halfFootprint,
                $"{context}: figure {i} stays on the bowl");
            foreach (var other in centers)
                Check((other - center).magnitude >= basin.minVisibleSize * 0.6f, $"{context}: figure {i} does not hide another");
            foreach (var (otherCenter, otherHalf) in figures)
                Check(!(Math.Abs(center.x - otherCenter.x) <= otherHalf.x && Math.Abs(center.y - otherCenter.y) <= otherHalf.y)
                    && !(Math.Abs(center.x - otherCenter.x) <= half.x && Math.Abs(center.y - otherCenter.y) <= half.y),
                    $"{context}: clicking figure {i} cannot land on another figure's centre");
            centers.Add(center);
            figures.Add((center, half));
        }
        if (count > 2)
        {
            // Natural use of the basin: figures are not confined to a single row.
            float spreadZ = centers.Max(c => c.y) - centers.Min(c => c.y);
            Check(spreadZ > basin.radii.y * 0.4f, $"{context}: figures spread through the basin");
        }
    }

    private static Dictionary<string, Vector2> CapturedGuAspects(string defsRoot)
    {
        var result = new Dictionary<string, Vector2>();
        foreach (var file in Directory.GetFiles(defsRoot, "*.xml"))
        foreach (var def in XDocument.Load(file).Root!.Elements("ThingDef"))
        {
            string? texPath = def.Element("graphicData")?.Element("texPath")?.Value;
            bool captured = def.Element("thingCategories")?.Elements("li").Any(li => li.Value == "GU_DormantGu") == true;
            if (!captured || texPath == null || !texPath.StartsWith("ProjectGU/Gu/", StringComparison.Ordinal)) continue;
            string name = def.Element("defName")!.Value;
            var bounds = def.Element("modExtensions")?.Elements("li")
                .SingleOrDefault(li => (string?)li.Attribute("Class") == "ProjectGu.Sustenance.GuItemVisibleBounds");
            Check(bounds != null, $"{name} declares the visible bounds of {texPath}");
            var min = ReadVector(bounds!, "min");
            var max = ReadVector(bounds!, "max");
            Check(min.x >= 0 && min.y >= 0 && max.x <= 1 && max.y <= 1 && max.x - min.x > 0.2f && max.y - min.y > 0.2f,
                $"{name} visible bounds are a plausible UV rectangle");
            var drawSize = ReadSize(def.Element("graphicData")!.Element("drawSize")?.Value);
            var unit = drawSize / Math.Max(drawSize.x, drawSize.y);
            result[name] = Vector2.Scale(max - min, unit);
        }
        return result;
    }

    private static Vector2 ReadSize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Vector2.one;
        var parts = value.Trim('(', ')', ' ').Split(',');
        float x = float.Parse(parts[0], CultureInfo.InvariantCulture);
        return parts.Length == 1 ? new Vector2(x, x) : new Vector2(x, float.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    private static Vector2 ReadVector(XElement extension, string name)
    {
        var values = extension.Element(name)!.Value.Trim('(', ')').Split(',');
        return new Vector2(float.Parse(values[0], CultureInfo.InvariantCulture), float.Parse(values[1], CultureInfo.InvariantCulture));
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
