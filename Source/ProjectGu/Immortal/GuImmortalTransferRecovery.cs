using System;
using System.Collections.Generic;
using ProjectGu.Underground;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Immortal
{
    internal sealed class GuImmortalTransferRecovery : IExposable
    {
        internal string Operation;
        internal string Signature;
        internal List<GuImmortalPawnMove> Moves = new();

        public GuImmortalTransferRecovery() { }

        internal bool Restore()
        {
            bool complete = true;
            for (int i = Moves.Count - 1; i >= 0; i--)
                complete &= Moves[i].Restore();
            return complete;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Operation, "guImmortalRecoveryOperation");
            Scribe_Values.Look(ref Signature, "guImmortalRecoverySignature");
            Scribe_Collections.Look(ref Moves, "guImmortalRecoveryMoves", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) Moves ??= new();
        }
    }

    internal sealed class GuImmortalPawnMove : IExposable
    {
        private Pawn pawn;
        private GuImmortalMapAnchor origin;
        private GuImmortalMapAnchor target;

        public GuImmortalPawnMove() { }

        internal GuImmortalPawnMove(Pawn pawn, GuImmortalMapAnchor origin, GuImmortalMapAnchor target)
        {
            this.pawn = pawn;
            this.origin = origin;
            this.target = target;
        }

        internal bool Move(Func<bool> validate, out string reason)
        {
            if (target.Map is not { } map || !JobDriver_GuPocketProbeTravel.CanLand(map, target.Cell, pawn) || !validate())
            {
                reason = "The route or landing space changed before the colonist crossed.";
                return false;
            }
            Thing cargo = pawn.carryTracker?.CarriedThing;
            if (cargo != null)
            {
                var hands = pawn.carryTracker.GetDirectlyHeldThings();
                var pack = pawn.inventory?.GetDirectlyHeldThings();
                if (pack == null || cargo is Pawn or Corpse
                    || hands.TryTransferToContainer(cargo, pack, cargo.stackCount, out _, false) <= 0)
                {
                    reason = "The colonist cannot secure the carried goods for travel.";
                    return false;
                }
            }
            return JobDriver_GuPocketProbeTravel.TryMove(pawn, map, target.Cell, validate, out reason);
        }

        internal bool Restore()
        {
            if (pawn is null or { Dead: true } or { Destroyed: true }) return true;
            if (pawn.Spawned && pawn.Map == origin.Map) return true;
            if (!GuImmortalEnvironments.TryArrival(pawn, origin, null, out var map, out var cell)) return false;
            if (pawn.Spawned) return JobDriver_GuPocketProbeTravel.TryMove(pawn, map, cell, () => origin.Map == map, out _);
            if (pawn.holdingOwner != null) return false;
            try
            {
                if (pawn.IsWorldPawn()) Find.WorldPawns.RemovePawn(pawn);
                GenSpawn.Spawn(pawn, cell, map);
                return pawn.Spawned && pawn.Map == map;
            }
            catch (Exception error)
            {
                if (JobDriver_GuPocketProbeTravel.CanRestoreUnheld(pawn) && !pawn.IsWorldPawn())
                    Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
                Log.Error($"[Project GU] Blessed land could not restore {pawn}. {error}");
                return false;
            }
        }

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "guImmortalMovingPawn", saveDestroyedThings: true);
            Scribe_Deep.Look(ref origin, "guImmortalMoveOrigin");
            Scribe_Deep.Look(ref target, "guImmortalMoveTarget");
        }
    }
}
