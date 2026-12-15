using System.Collections.Generic;
using System.Linq;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal sealed partial class GuImmortalEnvironmentRecord
    {
        internal GuImmortalPlacedSite PlacedSite;
        internal GuImmortalMapAnchor PlacementAnchor;
        internal List<GuImmortalRoute> Routes = new();
        internal Dictionary<string, GuImmortalMapAnchor> Returns = new();

        private GuImmortalPlacement ReadPlacement() => PlacedSite is { Spawned: true }
            ? new(GuImmortalPlacementKind.Placed, PlacedSite.Tile)
            : new(GuImmortalPlacementKind.Carried, null);

        private IReadOnlyList<GuImmortalEntrance> ReadEntrances() => Routes.Where(route => route.IsOpen(this))
            .Select(route => route.Entrance).ToArray();

        partial void ExposePlacement()
        {
            Scribe_References.Look(ref PlacedSite, "guImmortalPlacedSite");
            Scribe_Deep.Look(ref PlacementAnchor, "guImmortalPlacementAnchor");
            Scribe_Collections.Look(ref Routes, "guImmortalRoutes", LookMode.Deep);
            Scribe_Collections.Look(ref Returns, "guImmortalReturns", LookMode.Value, LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
            Routes ??= new();
            Returns ??= new();
        }
    }

    internal sealed class GuImmortalMapAnchor : IExposable
    {
        private PlanetTile tile = PlanetTile.Invalid;
        private int mapId = -1;
        private IntVec3 cell = IntVec3.Invalid;

        public GuImmortalMapAnchor() { }

        internal GuImmortalMapAnchor(Map map, IntVec3 cell)
        {
            tile = map.Tile;
            mapId = map.uniqueID;
            this.cell = cell;
        }

        internal GuImmortalReturnLocation Location => new(tile, mapId, cell, null);
        internal Map Map => Find.Maps.FirstOrDefault(map => map.uniqueID == mapId && map.Tile == tile);
        internal IntVec3 Cell => cell;

        public void ExposeData()
        {
            Scribe_Values.Look(ref tile, "guImmortalAnchorTile", PlanetTile.Invalid);
            Scribe_Values.Look(ref mapId, "guImmortalAnchorMap", -1);
            Scribe_Values.Look(ref cell, "guImmortalAnchorCell", IntVec3.Invalid);
        }
    }

    internal sealed class GuImmortalRoute : IExposable
    {
        internal string Id;
        internal GuImmortalMapAnchor Anchor;
        internal Building_GuImmortalEntrance Outside;
        internal Building_GuImmortalEntrance Inside;

        internal GuImmortalEntrance Entrance => new(Id, Anchor.Location, Inside.Position);

        internal bool IsOpen(GuImmortalEnvironmentRecord land) =>
            Outside is { Spawned: true } && Inside is { Spawned: true }
            && Outside.Map == Anchor?.Map && Outside.Position == Anchor.Cell && Inside.Map == land.LiveMap;

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "guImmortalEntranceId");
            Scribe_Deep.Look(ref Anchor, "guImmortalEntranceAnchor");
            Scribe_References.Look(ref Outside, "guImmortalEntranceOutside");
            Scribe_References.Look(ref Inside, "guImmortalEntranceInside");
        }
    }

    public sealed class GuImmortalPlacedSite : WorldObject
    {
        private string environmentId;

        internal GuImmortalEnvironmentId EnvironmentId
        {
            get => new(environmentId);
            set => environmentId = value.Value;
        }

        public override string Label => GuImmortalEnvironments.Instance?.Record(EnvironmentId)?.Owner is { } owner
            ? $"{owner.LabelShort}'s blessed land"
            : base.Label;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref environmentId, "guImmortalSiteEnvironment");
        }
    }
}
