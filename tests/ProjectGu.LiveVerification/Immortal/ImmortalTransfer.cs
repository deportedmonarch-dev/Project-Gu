using ProjectGu.Underground;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace ProjectGu.Verification.Immortal;

internal static class ImmortalTransfer
{
    internal static bool Refuse(string explanation, out string reason)
    {
        reason = explanation;
        return false;
    }

    internal static IntVec3 Landing(Map map, IntVec3 near, Pawn pawn) =>
        GenRadial.RadialCellsAround(near, 8f, true).FirstOrDefault(
            cell => JobDriver_GuPocketProbeTravel.CanLand(map, cell, pawn), IntVec3.Invalid);

    internal static ImmortalProbeRecord For(Pawn pawn) => ImmortalProbeComponent.Instance.Records.SingleOrDefault(
        record => record.Mode != EnvironmentMode.Dropped && record.Owner == pawn);

    internal static IEnumerable<Gizmo> PawnCommands(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Faction != Faction.OfPlayer || !pawn.RaceProps.Humanlike) yield break;
        var record = For(pawn);
        if (pawn.Map.Parent is ImmortalEnvironmentParent parent)
            record = ImmortalProbeComponent.Instance.Records.Single(row => row.Parent == parent);
        if (record == null)
        {
            yield return Command("Create immortal environment", () =>
            {
                if (!ImmortalProbeComponent.Instance.TryCreate(pawn, out _, out var reason)) Message(reason);
            });
        }
        else
        {
            yield return Command(pawn.Map == record.Parent.Map ? "Exit immortal environment" : "Enter immortal environment",
                () => Order(pawn));
        }
    }

    internal static IEnumerable<Gizmo> CaravanCommands(Caravan caravan)
    {
        foreach (var pawn in caravan.PawnsListForReading)
            if (For(pawn) is { } record)
                yield return Command($"Enter immortal environment ({pawn.LabelShort})", () =>
                {
                    if (!EnterCaravan(record, caravan, pawn, out var reason)) Message(reason);
                });
    }

    internal static Command_Action Command(string label, Action action) => new() { defaultLabel = label, action = action };
    internal static void Message(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);

    internal static JobDef ChannelDef => DefDatabase<JobDef>.GetNamed("GU_ImmortalProbeChannel");

    internal static void Order(Pawn pawn)
    {
        var job = JobMaker.MakeJob(ChannelDef);
        job.count = pawn.Drafted ? 1 : 0;
        pawn.jobs.StartJob(job, JobCondition.InterruptForced, keepCarryingThingOverride: true);
    }

    internal static bool Move(Pawn pawn, bool injectFailure, out string reason)
    {
        if (!ImmortalProbeComponent.Enabled || pawn == null || !pawn.Spawned || pawn.Downed || pawn.Dead)
            return Refuse("Only an able spawned pawn can travel.", out reason);
        var component = ImmortalProbeComponent.Instance;
        if (component.Busy) return Refuse("Another environment operation is in progress.", out reason);
        var from = pawn.Map;
        var record = from.Parent is ImmortalEnvironmentParent parent
            ? component.Records.SingleOrDefault(row => row.Parent == parent) : For(pawn);
        if (record?.Parent.Map is not { } environment)
            return Refuse("No owned loaded environment is accessible.", out reason);

        component.Busy = true;
        try
        {
            if (from == environment)
            {
                if (record.Mode == EnvironmentMode.Dropped)
                    return ExitToSurface(pawn, record.DroppedSite.Tile, null, out reason);
                if (record.AnchorCaravan is { Spawned: true } caravan)
                    return ExitToSurface(pawn, caravan.Tile, caravan, out reason);
                var anchor = Find.Maps.FirstOrDefault(map => map.uniqueID == record.AnchorMapId);
                return anchor != null
                    ? MoveOnMaps(pawn, anchor, record.AnchorCell, injectFailure, out reason)
                    : ExitToSurface(pawn, record.AnchorTile, null, out reason);
            }

            if (!from.Tile.Layer.IsRootSurface) return Refuse("Entry requires a surface map.", out reason);
            var sourceCell = pawn.Position;
            if (!MoveOnMaps(pawn, environment, environment.Center, injectFailure, out reason)) return false;
            record.AnchorCell = sourceCell;
            record.AnchorTile = from.Tile;
            record.AnchorMapId = from.uniqueID;
            record.AnchorCaravan = null;
            record.Revision++;
            return true;
        }
        finally { component.Busy = false; }
    }

    private static bool MoveOnMaps(Pawn pawn, Map target, IntVec3 near, bool injectFailure, out string reason)
    {
        var arrival = Landing(target, near, pawn);
        if (!arrival.IsValid) return Refuse("There is no safe arrival cell.", out reason);
        bool drafted = pawn.Drafted;
        var carried = pawn.carryTracker.CarriedThing;
        // Pawn.DeSpawn normally drops carried Things on the source map.
        if (carried != null) pawn.carryTracker.innerContainer.Remove(carried);
        try
        {
            return JobDriver_GuPocketProbeTravel.TryMove(pawn, target, arrival,
                () => !injectFailure && Find.Maps.Contains(target), out reason);
        }
        finally
        {
            if (pawn.Spawned && pawn.drafter != null) pawn.drafter.Drafted = drafted;
            LiveImmortalGate.Require(carried == null || pawn.carryTracker.innerContainer.TryAdd(carried, false),
                "Native carry tracker accepted the original stack after the map transfer.");
        }
    }

    internal static bool EnterCaravan(ImmortalProbeRecord record, Caravan caravan, Pawn pawn, out string reason)
    {
        var component = ImmortalProbeComponent.Instance;
        if (!ImmortalProbeComponent.Enabled || component.Busy || record.Mode == EnvironmentMode.Dropped
            || record.Parent.Map is not { } map)
            return Refuse("The owned environment is unavailable.", out reason);
        if (record.Owner != pawn || pawn.Dead || pawn.Downed)
            return Refuse("Only the living, able owner can enter.", out reason);
        if (!caravan.Spawned || pawn.GetCaravan() != caravan)
            return Refuse("The owner must belong to this spawned caravan.", out reason);
        // The probe refuses before mutation because it hasn't proved custody for all sole-caravan cargo.
        if (caravan.PawnsListForReading.Count == 1)
            return Refuse("Sole-member entry is unavailable until caravan cargo custody is verified.", out reason);
        var landing = Landing(map, map.Center, pawn);
        if (!landing.IsValid) return Refuse("There is no safe arrival cell.", out reason);
        component.Busy = true;
        try
        {
            caravan.RemovePawn(pawn);
            Find.WorldPawns.RemovePawn(pawn);
            GenSpawn.Spawn(pawn, landing, map);
            LiveImmortalGate.Require(pawn.Map == map, "Caravan traveler reached the environment.");
            record.AnchorCaravan = caravan;
            record.AnchorTile = caravan.Tile;
            record.AnchorMapId = -1;
            record.AnchorCell = IntVec3.Invalid;
            record.Revision++;
            reason = null;
            return true;
        }
        catch
        {
            if (pawn.Spawned && pawn.Map == map) pawn.DeSpawn();
            if (JobDriver_GuPocketProbeTravel.CanRestoreUnheld(pawn)) JoinCaravan(caravan, pawn);
            throw;
        }
        finally { component.Busy = false; }
    }

    private static bool ExitToSurface(Pawn pawn, PlanetTile tile, Caravan caravan, out string reason)
    {
        if (!tile.Valid || !tile.Layer.IsRootSurface || !GenWorldClosest.TryFindClosestPassableTile(tile, out var passable))
            return Refuse("There is no valid surface anchor.", out reason);
        var source = pawn.Map;
        var cell = pawn.Position;
        var rotation = pawn.Rotation;
        if (caravan == null)
        {
            caravan = CaravanExitMapUtility.ExitMapAndCreateCaravan(new[] { pawn }, pawn.Faction, passable, passable,
                PlanetTile.Invalid, sendMessage: false);
        }
        else
        {
            pawn.DeSpawnOrDeselect();
            JoinCaravan(caravan, pawn);
        }
        if (caravan != null && pawn.GetCaravan() == caravan)
        {
            reason = null;
            return true;
        }
        JobDriver_GuPocketProbeTravel.TryRestorePawn(pawn, source, cell, rotation);
        return Refuse("Caravan exit failed.", out reason);
    }

    private static void JoinCaravan(Caravan caravan, Pawn pawn)
    {
        caravan.AddPawn(pawn, true);
        // The caravan saves pawn references. WorldPawns saves the unspawned pawns themselves.
        if (caravan.ContainsPawn(pawn) && !pawn.IsWorldPawn()) Find.WorldPawns.PassToWorld(pawn);
    }
}

public sealed class ImmortalChannel : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        AddEndCondition(() => pawn.Downed || pawn.Drafted != (job.count == 1)
            ? JobCondition.Incompletable : JobCondition.Ongoing);
        yield return Toils_General.Wait(60);
        yield return Toils_General.Do(() =>
        {
            if (!ImmortalTransfer.Move(pawn, false, out var reason)) ImmortalTransfer.Message(reason);
        });
    }

    public override void Notify_DamageTaken(DamageInfo dinfo) => EndJobWith(JobCondition.InterruptForced);
}
