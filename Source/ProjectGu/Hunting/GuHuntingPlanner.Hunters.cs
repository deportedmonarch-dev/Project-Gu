using System.Collections.Generic;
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
        private const int TargetChecks = 12;
        private const int ReachChecks = 3;

        private readonly HashSet<Pawn_GuWildProjection> wildOnMap = new();
        private readonly Dictionary<Pawn, (int Probe, int Scout)> hunterDue = new();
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
                var job = JobMaker.MakeJob(GuHunterDefOf.GU_CaptureWildGu, wild);
                job.workGiverDef = GuHunterDefOf.GU_ScoutAndCapture;
                captureOffers++;
                return job;
            }

            bool canScout = now >= due.Scout;
            if (canScout) due.Scout = now + ScoutInterval;
            hunterDue[pawn] = due;
            if (!canScout) return null;
            var cell = FindScoutCell(pawn);
            if (!cell.IsValid) return null;
            var scout = JobMaker.MakeJob(GuHunterDefOf.GU_SearchSurface, cell);
            scout.workGiverDef = GuHunterDefOf.GU_ScoutAndCapture;
            scout.expiryInterval = 900;
            scoutOffers++;
            return scout;
        }

        private Pawn_GuWildProjection FindCapture(Pawn pawn, int now)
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

        private IntVec3 FindScoutCell(Pawn pawn)
        {
            int requests = 0;
            for (int i = 0; i < ScoutSamples; i++)
            {
                scoutChecks++;
                var cell = pawn.Position + new IntVec3(Rand.RangeInclusive(-ScoutRadius, ScoutRadius), 0,
                    Rand.RangeInclusive(-ScoutRadius, ScoutRadius));
                if (cell.DistanceToSquared(pawn.Position) < 64 || !ScoutCellAllowed(pawn, cell)) continue;
                hunterReachChecks++;
                if (pawn.CanReach(cell, PathEndMode.OnCell, pawn.NormalMaxDanger())) return cell;
                if (++requests >= ReachChecks) break;
            }
            return IntVec3.Invalid;
        }

        internal static bool ScoutCellAllowed(Pawn pawn, IntVec3 cell) =>
            GuSurfaceEcology.SearchGround(pawn.Map, cell) && cell.InAllowedArea(pawn) && !cell.IsForbidden(pawn);

        internal void CompleteScout(Pawn pawn, bool found)
        {
            var due = hunterDue.GetValueOrDefault(pawn);
            hunterDue[pawn] = (found ? Now : due.Probe, System.Math.Max(due.Scout, Now + ProbeInterval));
        }

        internal void HunterStartedPursuit() => captureAttempts++;
        internal void HunterCaptured() => captures++;
    }
}
