using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace ProjectGu.Springs
{
    /// <summary>
    /// Saved record of the pre-techprint manual study ("guMoonlightManualStudied"), kept so older saves load and migrate
    /// (see GuYueTechprint.cs). There is no custom reading or unlock mechanic any more (ABC-1): with Royalty the native
    /// techprint gates Gu Yue cultivation; without Royalty it is ordinary research (ABC-8).
    /// </summary>
    public sealed partial class GuMoonlightStudy : GameComponent
    {
        private Dictionary<string, float> readingProgress = new();
        internal bool Learned { get; private set; }
        internal static ResearchProjectDef Research => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(GuYueTechprint.ProjectDefName);

        public GuMoonlightStudy(Game game) { }

        public override void ExposeData()
        {
            bool learned = Learned;
            Scribe_Values.Look(ref learned, "guMoonlightManualStudied");
            Scribe_Collections.Look(ref readingProgress, "guMoonlightManualReading", LookMode.Value, LookMode.Value);
            Learned = learned;
            if (Scribe.mode == LoadSaveMode.PostLoadInit) readingProgress ??= new();
        }
    }

    public sealed class GuMoonlightManualProperties : BookOutcomeProperties
    {
        public override Type DoerClass => typeof(GuMoonlightManualOutcome);
    }

    /// <summary>The old book form of the manual, kept so existing copies load. Reading it unlocks nothing.</summary>
    public sealed class GuMoonlightManualOutcome : BookOutcomeDoer
    {
        public override bool DoesProvidesOutcome(Pawn reader) => false;
        public override string GetBenefitsString(Pawn reader = null) => ModsConfig.RoyaltyActive
            ? "An old copy of the ancestral Moonlight manual. The clan's knowledge is kept in the techprint form, applied at a research bench."
            : "An old copy of the ancestral Moonlight manual, kept as a clan heirloom. Gu Yue cultivation is researched like any other project.";
    }

    public sealed class GuSpringNourishmentRecipe : RecipeDef
    {
        public bool specialized;
        public float essenceCost = 3f;
    }

    public sealed class Bill_GuSpringNourishment : Bill_Production
    {
        public Bill_GuSpringNourishment() { }
        internal Bill_GuSpringNourishment(GuSpringNourishmentRecipe recipe, Precept_ThingStyle precept) : base(recipe, precept) { }

        private GuSpringNourishmentRecipe Nourishment => (GuSpringNourishmentRecipe)recipe;
        private CompGuSpiritSpring Spring => (billStack?.billGiver as Thing)?.TryGetComp<CompGuSpiritSpring>();

        public override bool ShouldDoNow() =>
            Spring?.NeedsNourishment(Nourishment.specialized) == true && base.ShouldDoNow();

        public override bool PawnAllowedToStartAnew(Pawn pawn)
        {
            if (!base.PawnAllowedToStartAnew(pawn)) return false;
            if (Aperture(pawn)?.CanSpendEssence(Nourishment.essenceCost) == true) return true;
            JobFailReason.Is("A cultivator with enough primeval essence is required.");
            return false;
        }

        private static Hediff_Aperture Aperture(Pawn pawn) =>
            IsCultivatorColonist(pawn) && pawn.IsColonistPlayerControlled &&
            Current.Game?.GetComponent<GuIndividualRegistry>() is { } registry &&
            registry.TryGetAbilityCaster(pawn, out _, out var aperture) ? aperture : null;

        internal static bool IsCultivatorColonist(Pawn pawn) =>
            pawn is { IsColonist: true } && (pawn.HostFaction == null || pawn.IsSlave);

        public override bool CanFinishNow => Spring?.NeedsNourishment(Nourishment.specialized) == true;

        public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
        {
            var spring = Spring;
            var nourishment = Nourishment;
            if (spring?.NeedsNourishment(nourishment.specialized) == true &&
                Aperture(billDoer)?.TrySpendEssence(nourishment.essenceCost) == true)
                spring.ReceiveNourishment(nourishment.specialized);
            else
            {
                if (spring?.NeedsNourishment(nourishment.specialized) == true)
                    Messages.Message($"{billDoer.LabelShort} no longer has enough primeval essence to nourish the spring.",
                        billDoer, MessageTypeDefOf.RejectInput, false);
                return;
            }

            base.Notify_IterationCompleted(billDoer, ingredients);
        }
    }

    public sealed class Building_GuSpiritSpring : Building_WorkTable
    {
        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.LoadingVars && billStack == null)
                billStack = new BillStack(this);
        }

        internal void DrawNourishmentEffect(Pawn worker)
        {
            if (ProjectGuMod.Settings?.cosmeticEffects == false || !this.IsHashIntervalTick(90) ||
                !Spawned || Map != worker.Map || Map != Find.CurrentMap || worker.Position.Fogged(Map)) return;
            FleckMaker.ThrowDustPuffThick(worker.DrawPos, Map, 0.55f, new Color(0.59f, 0.82f, 0.86f, 0.65f));
        }
    }

    public sealed class WorkGiver_GuNourishSpring : WorkGiver_DoBill
    {
        public override Job JobOnThing(Pawn pawn, Thing thing, bool forced = false)
        {
            var job = base.JobOnThing(pawn, thing, forced);
            if (job?.bill is Bill_GuSpringNourishment)
                job.def = DefDatabase<JobDef>.GetNamed("GU_NourishAtSpring");
            return job;
        }
    }

    public sealed class JobDriver_GuNourishSpring : JobDriver_DoBill
    {
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOnBurningImmobile(TargetIndex.A);
            this.FailOn(() => job.bill.DeletedOrDereferenced || !BillGiver.CurrentlyUsableForBills());
            yield return Toils_General.Do(() => job.bill.Notify_DoBillStarted(pawn));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.Do(() =>
            {
                var spring = job.targetA.Thing.TryGetComp<CompGuSpiritSpring>();
                var cell = spring?.RitualCell(pawn) ?? IntVec3.Invalid;
                if (!cell.IsValid || !pawn.Reserve(cell, job)) EndJobWith(JobCondition.Incompletable);
                else job.SetTarget(TargetIndex.C, cell);
            });
            yield return Toils_Goto.GotoCell(TargetIndex.C, PathEndMode.OnCell);
            var work = Toils_Recipe.DoRecipeWork().FailOn(() => pawn.Position != job.targetC.Cell);
            work.AddPreTickAction(() => ((Building_GuSpiritSpring)job.targetA.Thing).DrawNourishmentEffect(pawn));
            yield return work;
            yield return Toils_Recipe.CheckIfRecipeCanFinishNow();
            yield return Toils_Recipe.FinishRecipeAndStartStoringProduct(TargetIndex.None);
        }
    }

    [StaticConstructorOnStartup]
    internal static class GuSpringCultivationPatches
    {
        static GuSpringCultivationPatches()
        {
            var harmony = new Harmony("projectgu.livingcultivation.springcultivation");
            harmony.Patch(AccessTools.Method(typeof(BillUtility), nameof(BillUtility.MakeNewBill)),
                prefix: new HarmonyMethod(typeof(GuSpringCultivationPatches), nameof(MakeNourishmentBill)));
            harmony.Patch(AccessTools.Method(typeof(BackCompatibility), nameof(BackCompatibility.GetBackCompatibleType)),
                postfix: new HarmonyMethod(typeof(GuSpringCultivationPatches), nameof(UpgradeSpringBuilding)));
        }

        private static void UpgradeSpringBuilding(XmlNode node, ref Type __result)
        {
            // Pre-5B saves explicitly name Building. Resolve the subclass before Scribe binds the original Thing ID.
            if (__result == typeof(Building) && node?["def"]?.InnerText == "GU_SpiritSpring")
                __result = typeof(Building_GuSpiritSpring);
        }

        private static bool MakeNourishmentBill(RecipeDef recipe, Precept_ThingStyle precept, ref Bill __result)
        {
            if (recipe is not GuSpringNourishmentRecipe nourishment) return true;
            __result = new Bill_GuSpringNourishment(nourishment, precept);
            return false;
        }

    }
}
