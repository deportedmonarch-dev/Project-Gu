using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using ProjectGu;
using ProjectGu.Cultivation;
using ProjectGu.Domain;
using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using Verse;

internal static class AscensionChecks
{
    internal static void Run(string root)
    {
        var balance = ReadBalance(root);
        var record = balance.lifestyles[0].records[0];
        Check(record.Points(0) == 0 && record.Points(record.halfSaturation) == record.cap / 2,
            "A record starts at zero and reaches half its cap at half-saturation.");
        float secondGain = record.Points(2 * record.halfSaturation) - record.Points(record.halfSaturation);
        Check(secondGain > 0 && secondGain < record.cap / 2 && record.Points(10000 * record.halfSaturation) < record.cap,
            "Repeating a record gives smaller gains below its cap.");

        AscensionQi EvaluateHuman(Func<RecordDef, float> counts) =>
            GuAscension.AssessHuman(balance, 5, (int)GuMinorStage.Peak, 100, 1f, false, counts);
        var human = EvaluateHuman(def => def.defName is "KillsHumanlikes" or "PawnsDownedHumanlikes" ? 0 : 100_000_000);
        Check(human.Condition == AscensionQiCondition.Abundant && human.Contributors.All(entry => !entry.Label.StartsWith("Combat")),
            "Two productive non-combat lifestyles can reach Abundant.");
        Check(human.Contributors.Count == 5 + 2 * balance.lifestyleGroupsCounted
            && human.Available == Math.Min(100, (int)Math.Round(human.Contributors.Sum(entry => entry.Points))),
            "Only the best lifestyles contribute to the itemized, capped Human Qi total.");
        var withoutRecords = EvaluateHuman(_ => 0);
        Check(withoutRecords.Available == 55 && withoutRecords.Condition == AscensionQiCondition.Sufficient
            && withoutRecords.Contributors.Take(4).Select(entry => entry.Points).SequenceEqual(new[] { 25f, 15f, 10f, 5f })
            && human.Available - withoutRecords.Available == 40
            && balance.lifestyles.Count == 4 && balance.lifestyles.All(group => group.records.Sum(weight => weight.cap) == 20f),
            "Rank 5 Peak contributes 25, aptitude 15, health 10, neutral attainment 5 and the best two lifestyles add up to 40.");

        foreach (var (value, expected) in new (int, GuImmortalGrade?)[]
        {
            (0, null), (1, GuImmortalGrade.Low), (39, GuImmortalGrade.Low),
            (40, GuImmortalGrade.Medium), (69, GuImmortalGrade.Medium), (70, GuImmortalGrade.High), (100, GuImmortalGrade.High)
        })
        {
            var assessment = GuAscension.Project(balance, Pool(100), Pool(value), Pool(100), false);
            Check(assessment.ProjectedQuality == value && assessment.ProjectedGrade == expected,
                $"Quality {value} uses the lowest pool and selects grade {expected}.");
        }
        Check(GuAscension.Project(balance, Pool(99), Pool(50), Pool(90), false).Risk == AscensionRiskBand.Low
            && GuAscension.Project(balance, Pool(100), Pool(50), Pool(90), false).Risk == AscensionRiskBand.Moderate
            && GuAscension.Project(balance, Pool(100), Pool(25), Pool(90), true).Risk == AscensionRiskBand.Extreme
            && GuAscension.PhysiqueVolatility(balance, true) == 15f && GuAscension.PhysiqueVolatility(balance, false) == 0f,
            "Instability bands use qi imbalance and physique volatility.");

        var tile = new Tile { PrimaryBiome = new BiomeDef { label = "fixture biome" }, hilliness = Hilliness.LargeHills };
        var origin = new AscensionContext(new Pawn(), new PlanetTile(0, 0));
        var tileOnly = GuAscension.Assess(origin, balance, tile);
        var unopenedMap = (Map)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Map));
        var withoutCell = GuAscension.Assess(origin with { Map = unopenedMap }, balance, tile);
        Check(tileOnly.Heaven.Available == 67 && tileOnly.Earth.Available == 59
            && tileOnly.Earth.Contributors.Last().Points == 0 && tileOnly.Heaven.Contributors[1].Reason.StartsWith("Tile estimate"),
            "Tile-only suitability uses biome and hilliness with provisional estimates for local factors.");
        Check(Same(tileOnly.Human, withoutCell.Human) && Same(tileOnly.Heaven, withoutCell.Heaven)
            && Same(tileOnly.Earth, withoutCell.Earth) && tileOnly.ProjectedQuality == withoutCell.ProjectedQuality
            && tileOnly.ProjectedGrade == withoutCell.ProjectedGrade && tileOnly.Risk == withoutCell.Risk
            && tileOnly.ProjectedInstability == withoutCell.ProjectedInstability,
            "Without a cell, assessment ignores map data and reports deterministic contributions.");
        Console.WriteLine("PASS ascension contributors, best lifestyles, grade and risk boundaries, tile-only assessment and determinism.");
    }

    internal static void CheckLifecycle(string root, string directory)
    {
        var balance = ReadBalance(root);
        string Refusal(int rank = 5, bool peak = true, bool immortal = false, bool land = false,
            bool breakthrough = false, int quality = 40) =>
            GuImmortalEnvironments.AscensionRefusal(rank, peak, immortal, land, breakthrough, quality);
        Check(Refusal() == null && Refusal(immortal: true).Contains("immortal") && Refusal(rank: 6).Contains("immortal")
            && Refusal(land: true).Contains("blessed land") && Refusal(breakthrough: true).Contains("breakthrough")
            && Refusal(quality: 0).Contains("each qi pool") && Refusal(rank: 4).Contains("Rank 5 Peak")
            && Refusal(peak: false).Contains("Rank 5 Peak"), "Ascension has a single Rank 5 Peak eligibility rule.");

        var session = new GuAscensionSession
        {
            AttemptId = "fixture-attempt", Tile = new PlanetTile(11, 1), Cell = new IntVec3(3, 0, 7),
            ApertureId = "fixture-aperture", ApertureLoadId = "Hediff_17",
            HumanAvailable = 95, HeavenAvailable = 82, EarthAvailable = 51,
            BalancingTicks = 2719,
            LastHealth = 1f, Physique = balance.physiqueVolatility, Seed = 1729
        };
        session.ShatteringTicks = 1000;
        session.AbsorbQi();
        Check(session.HumanAbsorbed == 47.5f && session.HeavenAbsorbed == 41f && session.EarthAbsorbed == 25.5f
            && session.Imbalance == 22f, "Half of shattering absorbs half of each pool.");
        var owner = new GuImmortalEnvironments(null);
        var pawn = new Pawn();
        session.Pawn = pawn;
        owner.TrackAscension(session);
        int removals = 0;
        bool Remove() { removals++; return true; }
        Check(!session.TryDestroyAperture(Remove) && owner.DiscardShattering(pawn) && owner.AscensionFor(pawn) == null
            && !session.ApertureDestroyed && removals == 0, "Cancellation removes only the reversible attempt.");
        session.Pawn = null;
        session.ShatteringTicks = GuAscensionSession.ShatteringDuration;
        session.AbsorbQi();
        session.Phase = AscensionPhase.Balancing;
        Check(!session.TryDestroyAperture(() => false) && !session.ApertureDestroyed
            && session.TryDestroyAperture(Remove) && !session.TryDestroyAperture(Remove) && removals == 1,
            "Committed destruction can retry an incomplete removal and invokes successful removal exactly once.");
        session.SampleHealth(0.75f, balance);
        Check(session.Damage == 12.5f, "Health loss contributes one point per two percent.");
        session.SampleHealth(0.9f, balance);
        Check(session.Damage == 12.5f, "Healing does not reverse instability.");
        session.SampleHealth(0.2f, balance);
        for (int i = 0; i < 4; i++) session.RecordMentalBreak(balance);
        Check(session.Damage == balance.damageCap && session.MentalBreak == balance.mentalBreakCap,
            "Disruption accumulates only to its configured caps.");
        foreach (int edge in new[] { 29, 30, 59, 60, 100 })
        {
            var result = GuAscensionSession.EvaluateOutcome(balance, session.Seed, edge, 50);
            Check(result == GuAscensionSession.EvaluateOutcome(balance, session.Seed, edge, 50)
                && (edge > 30 || result == AscensionOutcome.Success)
                && (edge >= 60 || result is AscensionOutcome.Success or AscensionOutcome.Failure)
                && (edge > 60 || result != AscensionOutcome.Death), $"Deterministic outcome at instability {edge}.");
        }
        Check(GuAscensionSession.EvaluateOutcome(balance, session.Seed, 0, 0) == AscensionOutcome.Failure,
            "An empty absorbed pool fails even at low instability.");
        Check(GuAscensionSession.EvaluateOutcome(balance, 3, 59, 50) == AscensionOutcome.Failure
            && GuAscensionSession.EvaluateOutcome(balance, 3, 60, 50) == AscensionOutcome.Catastrophe
            && GuAscensionSession.EvaluateOutcome(balance, 12, 100, 50) == AscensionOutcome.Death,
            "Fixed seeds produce moderate failure, catastrophic survival and catastrophic death.");
        session.Resolve(balance);
        session.Phase = AscensionPhase.Pending;
        var outcome = session.Outcome;
        var alteredBalance = new GuAscensionBalanceDef { moderateAt = 101 };
        session.Resolve(alteredBalance);
        Check(session.Outcome == outcome && outcome != AscensionOutcome.Unresolved, "Resolution is write-once.");
        CheckSessionScribe(session, directory);
        CheckFailureCustody(directory);
        CheckSuccessEconomy(balance, directory);
        Console.WriteLine("PASS ascension eligibility, absorption, disruption caps, seeded outcomes and session persistence.");
    }

    private static void CheckFailureCustody(string directory)
    {
        var species = new GuSpeciesDef { defName = "AscensionCustodyFixture", minRank = 1 };
        GuRecord Create(string id) =>
            GuRecord.CreateManifested(id, species, "fixture", null, 0, GuCondition.Dormant, GuManifestationKind.Thing, id);
        var held = Create("held");
        held.CommitContainment(GuContainerKind.MortalAperture, "aperture", "host");
        var carried = Create("carried");
        var allegiance = new GuRefinement();
        typeof(GuRefinement).GetField("cultivatorId", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(allegiance, "cultivator");
        typeof(GuRecord).GetField("refinement", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(carried, allegiance);
        var elsewhere = Create("elsewhere");
        elsewhere.CommitContainment(GuContainerKind.MortalAperture, "aperture", "other-host");
        Check(GuIndividualRegistry.FailedAscensionClaims([held, carried, elsewhere, Create("unbound")],
            "aperture", "host", "cultivator").Select(record => record.Id).SequenceEqual(new[] { "held", "carried" }),
            "Exactly two claims belong to this failed ascension, including the bonded Gu carried outside the aperture.");

        string path = Path.Combine(directory, "ascension-failure-receipt.xml");
        try
        {
            File.WriteAllText(path, "<verification><owner><guImmortalAscensionReceipts><li>committed-failure</li>"
                + "</guImmortalAscensionReceipts></owner></verification>");
            GuImmortalEnvironments owner = null;
            Scribe.loader.InitLoading(path);
            Scribe_Deep.Look(ref owner, "owner", (object)null);
            Scribe.loader.FinalizeLoading();
            var replay = new GuAscensionSession { AttemptId = "committed-failure", Outcome = AscensionOutcome.Death };
            Check(owner.TryResolveAscension(replay) && owner.TryResolveAscension(replay)
                && !owner.TryResolveAscension(new GuAscensionSession { AttemptId = "unknown" }) && owner.Records.Count == 0,
                "The failed attempt receipt completes replay without a second custody, injury, death or land operation.");
        }
        finally { File.Delete(path); }
        Console.WriteLine("PASS failed ascension claim counts and persistent resolution receipt.");
    }

    private static void CheckSuccessEconomy(GuAscensionBalanceDef balance, string directory)
    {
        Check(GuImmortalEnvironmentRecord.MultiplyTimeFlow(2, []) == 2
            && GuImmortalEnvironmentRecord.MultiplyTimeFlow(2, [1.5, 0.75]) == 2.25,
            "Effective time flow multiplies base and modifiers, with a neutral empty list.");
        const long unit = IGuEssenceStock.UnitsPerEssence;
        string path = Path.Combine(directory, "ascension-essence.xml");
        var pawn = new Pawn { def = new ThingDef { defName = "AscensionFixturePawn" } };
        foreach (var (quality, expected) in new[] { (1, 1.5), (39, 1.5), (40, 4d), (69, 4d), (70, 9d), (100, 9d) })
        {
            var row = GuAscension.GradeForQuality(balance, quality);
            int index = (int)row.grade;
            var formation = new GuImmortalFormation(17, row.grade, 1d, row.baseTimeFlow);
            var land = new GuImmortalEnvironmentRecord(new("grade-attempt"), pawn, formation, 0, row);
            Check(land.MapSize == 50 + 10 * index && row.springReserve == 20 + 20 * index
                && row.startingGreenGrapeEssence == index + 1 && land.EffectiveTimeFlow == row.baseTimeFlow,
                $"Quality {quality} selects the whole approved land row.");
            int transfers = 0;
            Check(!land.TryCommitAscensionCustody("another-attempt", () => throw new InvalidOperationException())
                && !land.TryCommitAscensionCustody("grade-attempt", () => false)
                && land.TryCommitAscensionCustody("grade-attempt", () => ++transfers == 1)
                && land.TryCommitAscensionCustody("grade-attempt", () => throw new InvalidOperationException())
                && transfers == 1, "Failed custody can be retried, and a committed attempt executes no second move.");

            var essence = new GuImmortalEssenceProduction(0, land.EffectiveTimeFlow,
                GuImmortalEnvironmentRecord.EssenceRate(row.essencePerInternalDay, 1d, 1d), 100 * unit);
            Check(essence.TryDeposit(GuImmortalEssenceProduction.GreenGrape, row.startingGreenGrapeEssence * unit), "Place starting stock.");
            essence.Settle(GenDate.TicksPerDay);
            double accrued = (double)essence.LifetimeAccrued / unit + essence.ReadState().FractionalCycles;
            Check(Math.Abs(accrued - expected) < 1e-9, $"Quality {quality} produces {expected} essence per outside day.");
            int saveTick = GenDate.TicksPerDay + GenDate.TicksPerDay / 4;
            essence.Settle(saveTick);
            var before = essence.ReadState();
            long startingStock = essence.TotalUnits;
            try
            {
                Scribe.saver.InitSaving(path, "verification");
                Scribe_Deep.Look(ref essence, "essence");
                Scribe.saver.FinalizeSaving();
                GuImmortalEssenceProduction restored = null;
                Scribe.loader.InitLoading(path);
                Scribe_Deep.Look(ref restored, "essence");
                Scribe.loader.FinalizeLoading();
                restored.Settle(saveTick);
                Check(restored.TotalUnits == startingStock && restored.ReadState().FractionalCycles == before.FractionalCycles,
                    "Reload and replay preserve stock and the partial cycle.");
                // ABC-14: a ledger saved with the old 100-bead cap loads uncapped, with stock and history unchanged.
                Check(restored.CapacityUnits == GuImmortalEssenceProduction.Uncapped && restored.LifetimeOverflow == essence.LifetimeOverflow,
                    "A capped ledger from an older save loads with uncapped bead storage.");
                int end = 2 * GenDate.TicksPerDay;
                essence.Settle(end);
                restored.Settle(end);
                Check(restored.TotalUnits == essence.TotalUnits && restored.LifetimeAccrued == essence.LifetimeAccrued
                    && restored.ReadState().FractionalCycles == essence.ReadState().FractionalCycles,
                    "The reloaded ledger produces the same next settlement without fractional duplication.");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
        Console.WriteLine("PASS approved grades, effective time flow, interrupted custody replay and fractional essence persistence.");
    }

    private static void CheckSessionScribe(GuAscensionSession session, string directory)
    {
        string path = Path.Combine(directory, "ascension-scribe.xml");
        try
        {
            File.WriteAllText(path, "<verification><owner /></verification>");
            GuImmortalEnvironments legacy = null;
            Scribe.loader.InitLoading(path);
            Scribe_Deep.Look(ref legacy, "owner", (object)null);
            Scribe.loader.FinalizeLoading();
            Check(legacy.AscensionFor(new Pawn()) == null, "A missing session key loads as no ascension.");

            Scribe.saver.InitSaving(path, "verification");
            Scribe_Deep.Look(ref session, "session");
            Scribe.saver.FinalizeSaving();
            GuAscensionSession restored = null;
            Scribe.loader.InitLoading(path);
            Scribe_Deep.Look(ref restored, "session");
            Scribe.loader.FinalizeLoading();
            foreach (var field in typeof(GuAscensionSession).GetFields(
                         System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                Check(Equals(field.GetValue(session), field.GetValue(restored)), $"Round-trip ascension field {field.Name}.");
        }
        finally { File.Delete(path); }
    }

    private static AscensionQi Pool(int available) => new(available, AscensionQiCondition.Sufficient, []);

    private static bool Same(AscensionQi first, AscensionQi second) => first.Available == second.Available
        && first.Condition == second.Condition && first.Contributors.SequenceEqual(second.Contributors);

    private static GuAscensionBalanceDef ReadBalance(string root)
    {
        var xml = XDocument.Load(Path.Combine(root, "Defs/GuAscensionBalanceDefs/GU_AscensionBalance.xml"));
        var node = xml.Root!.Elements().Single();
        var balance = new GuAscensionBalanceDef();
        ReadNumericFields(node, balance);
        balance.lifestyles = node.Element("lifestyles")!.Elements().Select(group => new AscensionLifestyle
        {
            label = (string)group.Element("label"),
            records = group.Element("records")!.Elements().Select(entry =>
            {
                string name = (string)entry.Element("record");
                var weight = new AscensionRecordWeight { record = new RecordDef { defName = name, label = name } };
                ReadNumericFields(entry, weight);
                return weight;
            }).ToList()
        }).ToList();
        balance.grades = node.Element("grades")!.Elements().Select(entry =>
        {
            var band = new AscensionGradeBand { grade = Enum.Parse<GuImmortalGrade>((string)entry.Element("grade")) };
            ReadNumericFields(entry, band);
            return band;
        }).ToList();
        return balance;
    }

    private static void ReadNumericFields(XElement node, object target)
    {
        foreach (var field in target.GetType().GetFields(System.Reflection.BindingFlags.Public
                     | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
        {
            if (field.FieldType != typeof(int) && field.FieldType != typeof(float)) continue;
            string value = node.Element(field.Name)!.Value;
            field.SetValue(target, Convert.ChangeType(value, field.FieldType, CultureInfo.InvariantCulture));
        }
    }

    private static void Check(bool result, string message)
    {
        if (!result) throw new InvalidOperationException(message);
    }
}
