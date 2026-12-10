using System.Collections.Generic;
using Verse;

namespace ProjectGu.Hunting
{
    /// <summary>Live deployments re-register after load. Only due lures enter the attraction path.</summary>
    public sealed class GuLureSchedule(Map map) : MapComponent(map)
    {
        private const int MaxEventsPerTick = 8;
        private readonly SortedSet<Building_GuDeployedLure> due = new(Comparer<Building_GuDeployedLure>.Create((left, right) =>
        {
            int time = left.ScheduledTick.CompareTo(right.ScheduledTick);
            return time != 0 ? time : left.thingIDNumber.CompareTo(right.thingIDNumber);
        }));

        internal void Schedule(Building_GuDeployedLure lure, int tick)
        {
            due.Remove(lure);
            lure.ScheduledTick = tick;
            due.Add(lure);
        }

        internal void Unschedule(Building_GuDeployedLure lure) => due.Remove(lure);

        public override void FinalizeInit()
        {
            // Existing saves have cell designations without selectable markers.
            foreach (var order in map.designationManager.SpawnedDesignationsOfDef(GuLureDeployment.Order))
                GuLureDeployment.EnsureMarker(map, order.target.Cell);
        }

        public override void MapComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            for (int i = 0; i < MaxEventsPerTick && due.Min is { } lure && lure.ScheduledTick <= now; i++)
            {
                due.Remove(lure);
                lure.ResolveDue(now);
            }
        }
    }
}
