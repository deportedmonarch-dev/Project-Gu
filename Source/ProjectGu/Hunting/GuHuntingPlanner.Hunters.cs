using System;
using System.Collections.Generic;
using System.Numerics;
using ProjectGu.Jobs;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectGu.Hunting
{
    public sealed partial class GuHuntingPlanner
    {
        internal const int PursuitTicks = 1200;
        internal const int TargetRetryTicks = 3600;
        private const int ProbeInterval = 180;
        private const int ScoutInterval = 1200;
        private const int ScoutSamples = 12;
        private const int ScoutRadius = 24;
        private const int RouteRadius = 32;
        private const int MinLegSquared = 36;
        private const int InterestBlock = 8;
        private const int TargetChecks = 12;
        private const int ReachChecks = 3;

        private readonly HashSet<Pawn_GuWildProjection> wildOnMap = new();
        private readonly Dictionary<Pawn, (int Probe, int Scout)> hunterDue = new();
        private readonly Dictionary<IntVec3, (ulong Zone, ulong Lure)> scoutInterest = new();
        private long scoutOffers, captureOffers, captureAttempts, captures, hunterCandidates, hunterReachChecks, scoutChecks;
        internal (long Scouts, long CaptureOffers, long Attempts, long Captures, long Candidates, long ReachChecks, long ScoutChecks)
            HunterMetrics => (scoutOffers, captureOffers, captureAttempts, captures, hunterCandidates, hunterReachChecks, scoutChecks);

        private void TrackHunterTarget(Thing thing)
        {
            if (thing is Pawn_GuWildProjection wild) wildOnMap.Add(wild);
        }

        private void ForgetHunterThing(Thing thing)
        {
            if (thing is Pawn_GuWildProjection wild) wildOnMap.Remove(wild);
            else if (thing is Pawn pawn) hunterDue.Remove(pawn);
        }

        internal Job TryOfferHunt(Pawn pawn)
        {
            int now = Now;
            var due = hunterDue.GetValueOrDefault(pawn);
            if (now < due.Probe) return null;
            due.Probe = now + ProbeInterval;
            if (FindCapture(pawn, now) is { } wild)
            {
                hunterDue[pawn] = due;
                return OfferCapture(wild);
            }

            bool canScout = now >= due.Scout;
            if (canScout) due.Scout = now + ScoutInterval;
            hunterDue[pawn] = due;
            if (!canScout) return null;
            var cell = FindScoutCell(pawn, pawn.Position, IntVec3.Invalid, preferInterest: true);
            if (!cell.IsValid) return null;
            var scout = JobMaker.MakeJob(GuHunterDefOf.GU_SearchSurface, cell);
            scout.workGiverDef = GuHunterDefOf.GU_ScoutAndCapture;
            scoutOffers++;
            return scout;
        }

        internal Job OfferCapture(Pawn_GuWildProjection wild)
        {
            var job = JobMaker.MakeJob(GuHunterDefOf.GU_CaptureWildGu, wild);
            job.workGiverDef = GuHunterDefOf.GU_ScoutAndCapture;
            captureOffers++;
            return job;
        }

        internal Pawn_GuWildProjection FindCapture(Pawn pawn, int now)
        {
            if (wildOnMap.Count == 0 || Current.Game?.GetComponent<GuIndividualRegistry>() is not { } registry) return null;
            int candidates = 0;
            int requests = 0;
            foreach (var cell in GenRadial.RadialCellsAround(pawn.Position, JobDriver_GuSearchSurface.SearchRadius, true))
            {
                if (!cell.InBounds(map) || cell.Fogged(map)) continue;
                foreach (var thing in cell.GetThingList(map))
                {
                    if (thing is not Pawn_GuWildProjection wild) continue;
                    if (candidates++ >= TargetChecks) return null;
                    hunterCandidates++;
                    if (wild.AutomaticPursuitAfter > now || !WorkGiver_GuHunter.CanApproach(pawn, wild)
                        || !GenSight.LineOfSight(pawn.Position, cell, map, true)
                        || !WorkGiver_GuHunter.IsSupportedTarget(wild) || !pawn.CanReserve(wild)
                        || !GuIndividualRegistry.CaptureDestination(wild, pawn, respectAllowedArea: true).IsValid) continue;
                    hunterReachChecks++;
                    if (registry.CanOrderWildCapture(wild, pawn)) return wild;
                    if (++requests >= ReachChecks) return null;
                }
            }
            return null;
        }

        internal IntVec3 FindScoutCell(Pawn pawn, IntVec3 origin, IntVec3 previous, bool preferInterest)
        {
            int requests = 0;
            if (preferInterest && scoutInterest.Count != 0)
            {
                var (lure, zone) = FindScoutInterests(pawn, origin, previous);
                int direction = Rand.Range(0, 4);
                for (int i = 0; i < 8 && requests < ReachChecks - 1; i++)
                {
                    bool nearLure = i % 2 == 0;
                    var anchor = nearLure ? lure : zone;
                    if (!anchor.IsValid) continue;
                    var cell = nearLure ? anchor + GenAdj.CardinalDirections[(direction + i / 2) % 4] * 4
                        : i == 1 ? anchor : anchor + ScoutOffset(3);
                    if (!nearLure && (!cell.InBounds(map) || ZoneAt(cell) == null)) continue;
                    if (Reachable(cell)) return cell;
                }
            }

            for (int i = 0; i < ScoutSamples; i++)
            {
                var cell = pawn.Position + ScoutOffset(ScoutRadius);
                if (Reachable(cell)) return cell;
                if (requests >= ReachChecks) break;
            }
            return IntVec3.Invalid;

            bool Reachable(IntVec3 cell)
            {
                scoutChecks++;
                if (!InScoutRange(pawn, cell, origin, previous) || !ScoutCellAllowed(pawn, cell)) return false;
                requests++;
                hunterReachChecks++;
                return pawn.CanReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger());
            }
        }

        private static IntVec3 ScoutOffset(int radius) => new(Rand.RangeInclusive(-radius, radius), 0,
            Rand.RangeInclusive(-radius, radius));

        private static bool InScoutRange(Pawn pawn, IntVec3 cell, IntVec3 origin, IntVec3 previous) =>
            cell.DistanceToSquared(pawn.Position) >= MinLegSquared
            && (!previous.IsValid || cell.DistanceToSquared(previous) >= MinLegSquared)
            && WithinSquare(cell, pawn.Position, ScoutRadius) && WithinSquare(cell, origin, RouteRadius);

        private static bool WithinSquare(IntVec3 cell, IntVec3 center, int radius) =>
            Math.Abs(cell.x - center.x) <= radius && Math.Abs(cell.z - center.z) <= radius;

        private void TrackScoutInterest(IntVec3 cell, bool zone, bool added)
        {
            var block = new IntVec3(cell.x / InterestBlock, 0, cell.z / InterestBlock);
            var masks = scoutInterest.GetValueOrDefault(block);
            ulong bit = 1UL << (cell.z % InterestBlock * InterestBlock + cell.x % InterestBlock);
            if (zone) masks.Zone = added ? masks.Zone | bit : masks.Zone & ~bit;
            else masks.Lure = added ? masks.Lure | bit : masks.Lure & ~bit;
            if ((masks.Zone | masks.Lure) == 0) scoutInterest.Remove(block);
            else scoutInterest[block] = masks;
        }

        private (IntVec3 Lure, IntVec3 Zone) FindScoutInterests(Pawn pawn, IntVec3 origin, IntVec3 previous)
        {
            var area = CellRect.CenteredOn(pawn.Position, ScoutRadius).ClipInsideMap(map);
            var lure = IntVec3.Invalid;
            var zone = IntVec3.Invalid;
            int lureDistance = int.MaxValue, zoneDistance = int.MaxValue;
            for (int z = area.minZ / InterestBlock; z <= area.maxZ / InterestBlock; z++)
                for (int x = area.minX / InterestBlock; x <= area.maxX / InterestBlock; x++)
                {
                    if (!scoutInterest.TryGetValue(new IntVec3(x, 0, z), out var masks)) continue;
                    Consider(masks.Lure, x, z, ref lure, ref lureDistance, isZone: false);
                    Consider(masks.Zone, x, z, ref zone, ref zoneDistance, isZone: true);
                }

            return (lure, zone);

            void Consider(ulong mask, int x, int z, ref IntVec3 best, ref int distance, bool isZone)
            {
                if (mask == 0) return;
                int offset = Rand.Range(0, 64);
                int bit = (BitOperations.TrailingZeroCount(BitOperations.RotateRight(mask, offset)) + offset) % 64;
                var cell = new IntVec3(x * InterestBlock + bit % InterestBlock, 0, z * InterestBlock + bit / InterestBlock);
                int square = cell.DistanceToSquared(pawn.Position);
                if (square >= distance || !WithinSquare(cell, pawn.Position, ScoutRadius)
                    || !WithinSquare(cell, origin, RouteRadius) || cell.Fogged(map) || cell.IsForbidden(pawn)
                    || isZone && !InScoutRange(pawn, cell, origin, previous)) return;
                best = cell;
                distance = square;
            }
        }

        internal static bool ScoutCellAllowed(Pawn pawn, IntVec3 cell) =>
            GuSurfaceEcology.SearchGround(pawn.Map, cell) && cell.InAllowedArea(pawn) && !cell.IsForbidden(pawn);

        internal void CompleteScout(Pawn pawn)
        {
            var due = hunterDue.GetValueOrDefault(pawn);
            hunterDue[pawn] = (Now, Math.Max(due.Scout, Now + ProbeInterval));
        }

        internal void HunterStartedPursuit() => captureAttempts++;
        internal void HunterCaptured() => captures++;
    }
}
