using RimWorld;
using Verse;

namespace ProjectGu.Verification.Immortal;

public sealed class ImmortalGenStep : GenStep
{
    public override int SeedPart => 112458431;

    public override void Generate(Map map, GenStepParams parms)
    {
        var soil = TerrainDefOf.Soil;
        var gravel = DefDatabase<TerrainDef>.GetNamed("Gravel");
        foreach (var cell in map.AllCells)
            map.terrainGrid.SetTerrain(cell, Rand.Chance(0.05f) ? gravel : soil);
        var rock = DefDatabase<ThingDef>.GetNamed("Granite");
        var grass = DefDatabase<ThingDef>.GetNamed("Plant_Grass");
        for (int i = 0; i < 12; i++)
        {
            var cell = new IntVec3(4 + i * 4, 0, 5 + i % 3);
            GenSpawn.Spawn(i % 3 == 0 ? rock : grass, cell, map);
        }
    }
}
