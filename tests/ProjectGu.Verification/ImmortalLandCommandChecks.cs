using System.Reflection;
using System.Runtime.CompilerServices;
using ProjectGu.Immortal;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

internal static class ImmortalLandCommandChecks
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static void Run(Game game)
    {
        var surfaceParent = new Settlement { ID = 10001 };
        var interiorParent = new GuUndergroundLevelParent { ID = 10002 };
        var site = new GuImmortalPlacedSite { ID = 10003 };
        var surfaceAddress = new PlanetTile(30, 0);
        var interiorAddress = new PlanetTile(30, game.World.grid.PlanetLayers[2]);
        var tileField = typeof(WorldObject).GetField("tile", PrivateInstance)!;
        tileField.SetValue(surfaceParent, surfaceAddress);
        tileField.SetValue(interiorParent, interiorAddress);
        tileField.SetValue(site, surfaceAddress);
        var surface = MapFor(surfaceParent, 10001);
        var interior = MapFor(interiorParent, 10002);
        int firstIndex = game.Maps.Count;
        game.Maps.Add(surface);
        game.Maps.Add(interior);
        game.World.worldObjects.AllWorldObjects.Add(interiorParent);
        game.World.worldObjects.AllWorldObjects.Add(site);
        var spawned = (HashSet<WorldObject>)typeof(WorldObjectsHolder)
            .GetField("worldObjectsHashSet", PrivateInstance)!.GetValue(game.World.worldObjects)!;
        spawned.Add(interiorParent);
        spawned.Add(site);
        try
        {
            var owner = new Pawn
            {
                def = new ThingDef { race = new RaceProperties { intelligence = Intelligence.Humanlike } },
                Position = new IntVec3(10, 0, 10)
            };
            owner.health = new Pawn_HealthTracker(owner);
            var mapIndex = typeof(Thing).GetField("mapIndexOrState", PrivateInstance)!;
            mapIndex.SetValue(owner, checked((sbyte)firstIndex));
            var land = new GuImmortalEnvironmentRecord { OwnerPawn = owner, Parent = interiorParent };

            Check(GuImmortalLandCommands.TargetMap(land, false, out _) != null
                && GuImmortalLandCommands.TargetMap(land, true, out _) != null, "Abstract land has no placement or entrance targeting");

            land.CompleteMaterialization(0);
            string placeRefusal = GuImmortalLandCommands.TargetMap(land, false, out var placeMap);
            string openRefusal = GuImmortalLandCommands.TargetMap(land, true, out var carriedMap);
            Check(placeRefusal == null && placeMap == surface && openRefusal == null && carriedMap == surface,
                "Carried land targets the owner's surface for placement and entrance opening",
                $"Place refusal: {placeRefusal}, open refusal: {openRefusal}");
            Check(GuImmortalEnvironments.IsEntranceCellInRange(land, owner, surface, new IntVec3(11, 0, 11))
                && !GuImmortalEnvironments.IsEntranceCellInRange(land, owner, surface, new IntVec3(12, 0, 10)),
                "Carried entrance stays beside the owner");

            land.Routes.Add(new GuImmortalRoute { Id = "fixture" });
            Check(GuImmortalLandCommands.TargetMap(land, false, out _) != null
                && GuImmortalLandCommands.TargetMap(land, true, out _) != null
                && GuImmortalEnvironments.CloseEntranceRefusal(land, owner, "fixture", out _) == null,
                "Existing route has a close command and blocks placement and another opening");
            land.Routes.Clear();

            land.PlacedSite = site;
            land.PlacementAnchor = new GuImmortalMapAnchor(surface, new IntVec3(12, 0, 10));
            Check(GuImmortalLandCommands.TargetMap(land, true, out var placedMap) == null && placedMap == surface
                && GuImmortalEnvironments.IsEntranceCellInRange(land, owner, surface, new IntVec3(11, 0, 10))
                && !GuImmortalEnvironments.IsEntranceCellInRange(land, owner, surface, new IntVec3(13, 0, 10))
                && GuImmortalEnvironments.RetractRefusal(land, owner, null) != null,
                "An owner outside must target the overlap of both ranges and stand beside the site to retract");

            mapIndex.SetValue(owner, checked((sbyte)(firstIndex + 1)));
            Check(GuImmortalLandCommands.TargetMap(land, true, out var mapFromInside) == null && mapFromInside == surface
                && GuImmortalEnvironments.IsEntranceCellInRange(land, owner, surface, new IntVec3(13, 0, 10))
                && GuImmortalEnvironments.RetractRefusal(land, owner, null) == null
                && GuImmortalEnvironments.RetractRefusal(land, owner, [owner]) != null,
                "Placed land can open to the site and retract from inside, without moving the owner twice");

            owner.health.SetDead();
            Check(GuImmortalLandCommands.TargetMap(land, true, out _) != null
                && GuImmortalEnvironments.RetractRefusal(land, owner, null) != null,
                "A dead owner cannot open or retract");
        }
        finally
        {
            game.World.worldObjects.AllWorldObjects.Remove(interiorParent);
            game.World.worldObjects.AllWorldObjects.Remove(site);
            spawned.Remove(interiorParent);
            spawned.Remove(site);
            game.Maps.Remove(interior);
            game.Maps.Remove(surface);
        }
    }

    private static Map MapFor(MapParent parent, int id)
    {
        var map = (Map)RuntimeHelpers.GetUninitializedObject(typeof(Map));
        map.info = new MapInfo { parent = parent, Size = new IntVec3(31, 1, 31) };
        map.uniqueID = id;
        return map;
    }

    private static void Check(bool condition, string label, string details = null)
    {
        if (!condition) throw new InvalidOperationException($"{label}. {details}");
        Console.WriteLine($"PASS blessed land commands: {label}.");
    }
}
