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
    public sealed class GuMoonlightStudy : GameComponent
    {
        private const int StudyTicks = 2500;
        private Dictionary<string, float> readingProgress = new();
        internal bool Learned { get; private set; }
        internal static ResearchProjectDef Research => DefDatabase<ResearchProjectDef>.GetNamedSilentFail("GU_GuYueCultivation");
        internal static bool RequiredFor(ResearchProjectDef project) =>
            project != null && project == Research && Current.Game?.GetComponent<GuMoonlightStudy>()?.Learned != true;

        public GuMoonlightStudy(Game game) { }

        internal void Read(Pawn reader, float amount)
        {
            if (Learned || reader.Faction != Faction.OfPlayer || !(amount > 0f)) return;
            string id = reader.GetUniqueLoadID();
            float progress = readingProgress.GetValueOrDefault(id) + amount;
            if (progress < StudyTicks)
            {
                readingProgress[id] = progress;
                return;
            }

            Learned = true;
            readingProgress.Clear();
            Messages.Message("The ancestral Moonlight manual has been studied. Gu Yue cultivation can now be researched once its prerequisites are met.",
                reader, MessageTypeDefOf.PositiveEvent);
        }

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

    public sealed class GuMoonlightManualOutcome : BookOutcomeDoer
    {
        private static GuMoonlightStudy Study => Current.Game?.GetComponent<GuMoonlightStudy>();
        public override bool DoesProvidesOutcome(Pawn reader) => Study is { Learned: false } && reader?.Faction == Faction.OfPlayer;
        public override void OnReadingTick(Pawn reader, float factor) => Study?.Read(reader, factor);
        public override string GetBenefitsString(Pawn reader = null) => Study?.Learned == true
            ? "The clan has studied this cultivation method."
            : "Personal study unlocks Gu Yue cultivation for colony research.";
        public override bool BenefitDetailsCanChange(Pawn reader = null) => true;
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
            harmony.Patch(AccessTools.PropertyGetter(typeof(ResearchProjectDef), nameof(ResearchProjectDef.CanStartNow)),
                postfix: new HarmonyMethod(typeof(GuSpringCultivationPatches), nameof(RequireManualStudy)));
            harmony.Patch(AccessTools.Method(typeof(ResearchManager), nameof(ResearchManager.ResearchPerformed)),
                prefix: new HarmonyMethod(typeof(GuSpringCultivationPatches), nameof(AllowResearchWork)));
            harmony.Patch(AccessTools.Method(typeof(MainTabWindow_Research), "DrawResearchPrerequisites"),
                postfix: new HarmonyMethod(typeof(GuSpringCultivationPatches), nameof(DrawManualRequirement)));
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

        private static void RequireManualStudy(ResearchProjectDef __instance, ref bool __result)
        {
            if (__result && GuMoonlightStudy.RequiredFor(__instance)) __result = false;
        }

        private static bool AllowResearchWork(ResearchManager __instance) =>
            !__instance.IsCurrentProject(GuMoonlightStudy.Research) || !GuMoonlightStudy.RequiredFor(GuMoonlightStudy.Research);

        private static void DrawManualRequirement(Rect rect, ref float y, ResearchProjectDef project)
        {
            if (project != GuMoonlightStudy.Research) return;
            bool studied = !GuMoonlightStudy.RequiredFor(project);
            rect.xMin += 6f;
            Widgets.Label(rect, ref y, studied
                ? "- Ancestral Moonlight manual (studied)"
                : "- Ancestral Moonlight manual (study required)");
        }
    }
}
