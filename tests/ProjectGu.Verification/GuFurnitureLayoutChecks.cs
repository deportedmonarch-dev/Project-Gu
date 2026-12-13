using System.Globalization;
using System.Xml.Linq;
using ProjectGu.Sustenance;
using UnityEngine;

internal static class GuFurnitureLayoutChecks
{
    internal static void Run(string root)
    {
        var defs = XDocument.Load(Path.Combine(root, "Defs/ThingDefs/GU_FeedingFurniture.xml"));
        foreach (var name in new[] { "GU_SmallStorageBowl", "GU_LargeStorageBowl" })
        {
            var def = defs.Root!.Elements().Single(node => node.Element("defName")?.Value == name);
            var extension = def.Element("modExtensions")!.Element("li")!;
            var basin = new GuBowlBasin
            {
                centerOffset = ReadVector(extension, "centerOffset"),
                radii = ReadVector(extension, "radii"),
                itemScale = (float)extension.Element("itemScale")!,
                maxDisplayedPerCell = (int)extension.Element("maxDisplayedPerCell")!
            };
            bool small = name == "GU_SmallStorageBowl";
            var cells = small
                ? new[] { new Vector2(-0.5f, -0.5f) }
                : new[] { new Vector2(-1, -1), new Vector2(0, -1), new Vector2(-1, 0), new Vector2(0, 0) };
            foreach (int total in small ? new[] { 1 } : new[] { 1, 4, 10, 40 })
            {
                // Test all quadrants and both concentrated and spread-out storage.
                foreach (var cell in cells)
                {
                    foreach (int actual in new[] { Math.Min(total, 10), (total + cells.Length - 1) / cells.Length }.Distinct())
                        VerifyCell(basin, cell, actual, $"{name} at {total}");
                }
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
        Check(!GuFurnitureLayout.ShowCount(0, 3) && !GuFurnitureLayout.ShowCount(3, 3)
            && GuFurnitureLayout.ShowCount(4, 3) && GuFurnitureLayout.ShowCount(10, 3),
            "Count appears exactly when some Gu are hidden");
        Check(GuFurnitureLayout.AltarFill(0, 8) == GuAltarFill.Empty
            && GuFurnitureLayout.AltarFill(1d / 75, 8) == GuAltarFill.Partial
            && GuFurnitureLayout.AltarFill(4 - 1d / 75, 8) == GuAltarFill.Partial
            && GuFurnitureLayout.AltarFill(4, 8) == GuAltarFill.Heavy
            && GuFurnitureLayout.AltarFill(8, 8) == GuAltarFill.Heavy, "Altar thresholds use physical stack equivalents");
        Console.WriteLine("PASS: Gu bowl basin and cell containment, representatives, count markers, and altar fill thresholds.");
    }

    private static void VerifyCell(GuBowlBasin basin, Vector2 cell, int actual, string context)
    {
        int count = Math.Min(actual, basin.maxDisplayedPerCell);
        float previousRight = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var (center, size) = GuFurnitureLayout.BowlSlot(basin, cell, count, i);
            Check(size > 0 && center.x - size / 2 > previousRight, $"{context}: distinct non-overlapping sprites");
            previousRight = center.x + size / 2;
            foreach (float dx in new[] { -size / 2, size / 2 })
            foreach (float dz in new[] { -size / 2, size / 2 })
            {
                float x = center.x + dx;
                float z = center.y + dz;
                Check(x > cell.x && x < cell.x + 1 && z > cell.y && z < cell.y + 1,
                    $"{context}: sprite corners fit their native cell");
                float u = (x - basin.centerOffset.x) / basin.radii.x;
                float v = (z - basin.centerOffset.y) / basin.radii.y;
                Check(u * u + v * v <= 1, $"{context}: sprite corners fit the measured ellipse");
            }
        }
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
