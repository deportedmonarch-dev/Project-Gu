using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectGu.Immortal
{
    internal static class GuImmortalMaterialization
    {
        private readonly record struct SpawnEntry(ThingDef Def, ThingDef Stuff, IntVec3 Cell, Rot4 Rotation, int Count);

        // The caller owns the provisional map and retains the ledger if generation or projection fails.
        internal static void ApplyCredits(Map map, IGuImmortalLedger ledger)
        {
            if (ledger.ResourceCredits.Count == 0 && ledger.StructureCredits.Count == 0) return;

            var occupied = new HashSet<IntVec3>();
            var entries = new List<SpawnEntry>();
            foreach (var credit in ledger.StructureCredits)
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(credit.DefName);
                var stuff = credit.StuffDefName == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(credit.StuffDefName);
                if (def?.category != ThingCategory.Building || !credit.Rotation.IsValid || !credit.Cell.IsValid
                    || (def.MadeFromStuff && stuff?.stuffProps?.CanMake(def) != true)
                    || (!def.MadeFromStuff && credit.StuffDefName != null))
                    throw new InvalidOperationException($"Invalid blessed land structure credit {credit.DefName}.");

                foreach (var cell in GenAdj.OccupiedRect(credit.Cell, credit.Rotation, def.size))
                {
                    if (!cell.InBounds(map) || cell.GetThingList(map).Count != 0 || !occupied.Add(cell))
                        throw new InvalidOperationException($"Blessed land structure credit {credit.DefName} conflicts at {cell}.");
                }
                entries.Add(new SpawnEntry(def, stuff, credit.Cell, credit.Rotation, 1));
            }

            using var cells = map.AllCells.Where(cell => cell.Standable(map) && cell.GetThingList(map).Count == 0
                && !occupied.Contains(cell)).GetEnumerator();
            foreach (var credit in ledger.ResourceCredits.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(credit.Key);
                if (def?.category != ThingCategory.Item || def.MadeFromStuff || def.stackLimit < 1 || credit.Value < 0)
                    throw new InvalidOperationException($"Invalid blessed land resource credit {credit.Key}.");

                for (long remaining = credit.Value; remaining > 0;)
                {
                    if (!cells.MoveNext()) throw new InvalidOperationException("The credited resources do not fit on this blessed land.");
                    int count = (int)Math.Min(remaining, def.stackLimit);
                    entries.Add(new SpawnEntry(def, null, cells.Current, Rot4.North, count));
                    remaining -= count;
                }
            }

            foreach (var entry in entries)
            {
                var thing = ThingMaker.MakeThing(entry.Def, entry.Stuff);
                thing.stackCount = entry.Count;
                if (thing is Building) thing.SetFactionDirect(map.ParentFaction);
                if (GenSpawn.Spawn(thing, entry.Cell, map, entry.Rotation) != thing || !thing.Spawned)
                    throw new InvalidOperationException($"The credited {entry.Def.defName} did not spawn on the blessed land.");
            }
        }
    }
}
