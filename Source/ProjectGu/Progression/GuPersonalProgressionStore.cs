using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ProjectGu.Progression
{
    internal sealed class GuPersonalProgressionStore : IGuPersonalProgressionStore, IExposable
    {
        private readonly Dictionary<(string PawnId, string DefName), double> values = new();
        private List<GuProgressionRow> savedRows;

        public double GetValue(string pawnId, GuProgressionDef kind) => values.GetValueOrDefault((pawnId, kind?.defName));

        public bool TrySetValue(string pawnId, GuProgressionDef kind, double value)
        {
            if (string.IsNullOrWhiteSpace(pawnId) || string.IsNullOrWhiteSpace(kind?.defName)
                || !double.IsFinite(value) || value < 0) return false;
            var key = (pawnId, kind.defName);
            if (value == 0) values.Remove(key);
            else values[key] = value;
            return true;
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                int version = (int)GuProgressionSaveVersion.Initial;
                Scribe_Values.Look(ref version, "guProgressionSchema", forceSave: true);
                if (values.Count == 0) return;
                var rows = values.OrderBy(pair => pair.Key.PawnId, StringComparer.Ordinal)
                    .ThenBy(pair => pair.Key.DefName, StringComparer.Ordinal)
                    .Select(pair => new GuProgressionRow(pair.Key.PawnId, pair.Key.DefName, pair.Value)).ToList();
                Scribe_Collections.Look(ref rows, "guProgressionRows", LookMode.Deep);
                return;
            }
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                int version = 0;
                Scribe_Values.Look(ref version, "guProgressionSchema");
                if (version != (int)GuProgressionSaveVersion.Initial)
                    throw new InvalidOperationException($"Unsupported personal progression schema {version}.");
            }
            Scribe_Collections.Look(ref savedRows, "guProgressionRows", LookMode.Deep);
            if (Scribe.mode != LoadSaveMode.PostLoadInit || savedRows == null) return;
            foreach (var row in savedRows)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.PawnId) || string.IsNullOrWhiteSpace(row.DefName)
                    || !double.IsFinite(row.Value) || row.Value <= 0 || !values.TryAdd((row.PawnId, row.DefName), row.Value))
                    throw new InvalidOperationException("Invalid or duplicate personal progression row.");
            }
            savedRows = null;
        }

        internal sealed class GuProgressionRow : IExposable
        {
            internal string PawnId;
            internal string DefName;
            internal double Value;

            public GuProgressionRow() { }

            internal GuProgressionRow(string pawnId, string defName, double value)
            {
                PawnId = pawnId;
                DefName = defName;
                Value = value;
            }

            public void ExposeData()
            {
                Scribe_Values.Look(ref PawnId, "guProgressionPawn");
                Scribe_Values.Look(ref DefName, "guProgressionKind");
                Scribe_Values.Look(ref Value, "guProgressionValue");
            }
        }
    }
}
