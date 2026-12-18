using System;
using System.Linq;
using HarmonyLib;
using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal sealed partial class GuImmortalEnvironmentRecord
    {
        internal PlanetTile LastKnownTile = PlanetTile.Invalid;
        internal PlanetTile DroppedTile = PlanetTile.Invalid;
        private string formerOwnerId;
        private bool sealedAgainstEntry;
        private bool unplaced;

        internal string FormerOwnerId => formerOwnerId;
        internal bool IsOwnerless => OwnerId == null;
        internal bool IsSealed => sealedAgainstEntry;
        private bool Unplaced => unplaced;

        internal void DropOwnership(PlanetTile tile)
        {
            formerOwnerId = OwnerId;
            OwnerId = null;
            OwnerPawn = null;
            DroppedTile = tile;
            unplaced = !tile.Valid;
            sealedAgainstEntry = true;
        }

        private void ExposeDeathContinuity()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
                GuImmortalEnvironments.Instance?.RememberOwnerLocation(OwnerPawn);
            Scribe_Values.Look(ref LastKnownTile, "guImmortalLastKnownTile", PlanetTile.Invalid);
            Scribe_Values.Look(ref DroppedTile, "guImmortalDroppedTile", PlanetTile.Invalid);
            Scribe_Values.Look(ref formerOwnerId, "guImmortalFormerOwner");
            Scribe_Values.Look(ref sealedAgainstEntry, "guImmortalSealed");
            Scribe_Values.Look(ref unplaced, "guImmortalUnplaced");
        }
    }

    public sealed partial class GuImmortalEnvironments
    {
        internal void RememberOwnerLocation(Pawn pawn)
        {
            if (FindOwnedBy(pawn) is not GuImmortalEnvironmentRecord land || pawn.Dead) return;
            var tile = CurrentGeographicTile(pawn);
            if (tile.Valid) land.LastKnownTile = tile;
        }

        internal PlanetTile CurrentGeographicTile(Pawn pawn)
        {
            var tile = pawn.MapHeld?.Tile ?? pawn.Tile;
            if (!tile.Valid || tile.Layer is not GuUndergroundAddressLayer) return tile;

            if (RecordAt(tile) is { } visited)
            {
                if (visited.Placement.Site is { } site) return site;
                if (visited.Returns.TryGetValue(pawn.GetUniqueLoadID(), out var anchor)) return anchor.Location.Tile;
                return PlanetTile.Invalid;
            }

            return Current.Game.GetComponent<GuPocketProbeComponent>()?.SurfaceNavigationTile(tile) ?? PlanetTile.Invalid;
        }

        internal void DropAfterDeath(GuImmortalEnvironmentRecord land, Pawn pawn, PlanetTile deathTile, bool notify)
        {
            if (!pawn.Dead || land.Owner != pawn) return;
            int now = GenTicks.TicksGame;
            SettleEconomy(land, now, out _);
            land.Spring?.TryAdvanceNative(now);

            var tile = land.Placement.Site ?? (deathTile.Valid ? deathTile : land.LastKnownTile);
            byOwner.Remove(land.OwnerId);
            land.DropOwnership(tile);
            // Unknown deaths retain their geography in the record without exposing a world marker.
            if (notify && tile.Valid && land.PlacedSite is not { Spawned: true })
            {
                try { land.PlacedSite = CreatePlacedSite(land, tile, null); }
                catch (Exception error) { Log.Error($"[Project GU] Could not show dropped blessed land {land.Id.Value}: {error}"); }
            }

            Publish(new(land.Id, GuImmortalEnvironmentChangeKind.OwnerChanged));
            if (notify) GuImmortalLandDroppedLetter.Notify(land, pawn);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuImmortalDeathHooks
    {
        private readonly record struct DeathLocation(GuImmortalEnvironmentRecord Land, PlanetTile Tile, bool Notify);

        internal static bool Installed { get; }

        static GuImmortalDeathHooks()
        {
            var harmony = new Harmony("projectgu.livingcultivation.immortaldeath");
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.Kill)),
                prefix: new HarmonyMethod(typeof(GuImmortalDeathHooks), nameof(BeforeDeath)),
                postfix: new HarmonyMethod(typeof(GuImmortalDeathHooks), nameof(AfterDeath)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Pawn), nameof(Pawn.DeSpawn)),
                prefix: new HarmonyMethod(typeof(GuImmortalDeathHooks), nameof(BeforeDespawn)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Caravan), nameof(Caravan.RemovePawn)),
                prefix: new HarmonyMethod(typeof(GuImmortalDeathHooks), nameof(BeforeLeavingCaravan)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(Caravan), nameof(Caravan.RemoveAllPawns)),
                prefix: new HarmonyMethod(typeof(GuImmortalDeathHooks), nameof(BeforeEmptyingCaravan)));
            Installed = true;
        }

        private static void BeforeDeath(Pawn __instance, out DeathLocation __state)
        {
            __state = default;
            var directory = GuImmortalEnvironments.Instance;
            if (directory?.FindOwnedBy(__instance) is not GuImmortalEnvironmentRecord land) return;
            var map = __instance.MapHeld;
            bool notify = __instance.Faction == Faction.OfPlayer
                || (map != null && map.mapPawns.FreeColonistsSpawned.Any(witness => !witness.Downed
                    && GenSight.LineOfSight(witness.Position, __instance.PositionHeld, map)));
            __state = new(land, directory.CurrentGeographicTile(__instance), notify);
        }

        private static void AfterDeath(Pawn __instance, DeathLocation __state)
        {
            if (__state.Land != null)
                GuImmortalEnvironments.Instance?.DropAfterDeath(__state.Land, __instance, __state.Tile, __state.Notify);
        }

        private static void BeforeDespawn(Pawn __instance) =>
            GuImmortalEnvironments.Instance?.RememberOwnerLocation(__instance);

        private static void BeforeLeavingCaravan(Pawn p) =>
            GuImmortalEnvironments.Instance?.RememberOwnerLocation(p);

        private static void BeforeEmptyingCaravan(Caravan __instance)
        {
            if (GuImmortalEnvironments.Instance is not { } directory) return;
            foreach (var pawn in __instance.PawnsListForReading) directory.RememberOwnerLocation(pawn);
        }
    }
}
