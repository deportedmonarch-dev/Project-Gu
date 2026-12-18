using System.Linq;
using ProjectGu.Immortal;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    internal sealed class Dialog_GuAscensionReadiness : Window
    {
        private readonly AscensionContext context;
        private readonly AscensionAssessment assessment;
        internal bool ShowContributors { get; set; }
        private Vector2 scroll;
        private float contentHeight;

        public override Vector2 InitialSize => new(630f, 442f);

        private Dialog_GuAscensionReadiness(AscensionContext context, AscensionAssessment assessment)
        {
            this.context = context;
            this.assessment = assessment;
            forcePause = true;
            doCloseX = true;
            doCloseButton = true;
            absorbInputAroundWindow = true;
        }

        internal static void DrawEntry(Rect column, ref float y, Pawn pawn)
        {
            if (Widgets.ButtonText(new Rect(column.x, y, column.width, 28f), "Ascension readiness"))
                Open(pawn);
            y += 36f;
        }

        internal static Dialog_GuAscensionReadiness Open(Pawn pawn)
        {
            Map map = pawn.Map;
            var context = new AscensionContext(pawn, pawn.Tile, map, map == null ? null : pawn.Position);
            var window = new Dialog_GuAscensionReadiness(context, GuAscension.Assess(context));
            Find.WindowStack.Add(window);
            return window;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width - 26f, 32f), "Ascension readiness");
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, 34f, rect.width, 24f), context.Pawn.LabelShortCap);
            var viewport = new Rect(0f, 60f, rect.width, rect.height - 109f);
            var content = new Rect(0f, 0f, viewport.width - 18f, contentHeight);
            Widgets.BeginScrollView(viewport, ref scroll, content);
            float y = 0f;
            float width = content.width;
            string land = assessment.ProjectedGrade is { } grade ? $"{grade} grade" : "No viable grade";
            ReadLine(width, ref y, $"Projected blessed land   {assessment.ProjectedQuality} / {GuAscension.MaximumQi}   ·   {land}");
            string risk = assessment.Risk switch
            {
                AscensionRiskBand.Extreme => "Extreme risk   ·   Ascension can be fatal",
                AscensionRiskBand.Moderate => "Moderate risk   ·   Failure can cost cultivation and cause injury",
                _ => "Low risk under current conditions"
            };
            ReadLine(width, ref y, risk);
            if (assessment.ProjectedQuality == 0)
                ReadLine(width, ref y, "Ascension cannot succeed while any qi pool is empty.");
            y += 10f;
            DrawQi(width, ref y, "Human Qi", assessment.Human,
                assessment.Human.Condition == AscensionQiCondition.Abundant ? "Your foundation and life experience support ascension."
                    : "Strengthen your aperture, recover your health, or build experience across two lifestyles.");
            DrawQi(width, ref y, "Heaven Qi", assessment.Heaven,
                assessment.Heaven.Contributors.First(item => item.Label == "Sky exposure").Reason + " "
                + assessment.Heaven.Contributors.First(item => item.Label == "Weather").Reason);
            DrawQi(width, ref y, "Earth Qi", assessment.Earth,
                assessment.Earth.Contributors.First(item => item.Label == "Terrain").Reason + " "
                + assessment.Earth.Contributors.First(item => item.Label == "Spirit spring").Reason);
            var owner = GuImmortalEnvironments.Instance;
            string refusal = owner.AscensionRefusal(context, assessment);
            if (refusal != null && assessment.ProjectedQuality > 0) ReadLine(width, ref y, refusal);
            if (Widgets.ButtonText(new Rect(0f, y, 175f, 28f), ShowContributors ? "Hide contributors" : "Show contributors"))
                ShowContributors = !ShowContributors;
            bool extreme = assessment.Risk == AscensionRiskBand.Extreme;
            if (refusal == null && Widgets.ButtonText(new Rect(width - 175f, y, 175f, 28f),
                    extreme ? "Review fatal risk" : "Begin ascension"))
            {
                if (extreme) ShowFatalWarning();
                else Commit(false);
            }
            contentHeight = y + 34f;
            Widgets.EndScrollView();
            float height = Mathf.Min(UI.screenHeight - 30f, contentHeight + 109f + Margin * 2f);
            if (!Mathf.Approximately(height, windowRect.height))
            {
                windowRect.height = height;
                windowRect.y = Mathf.Clamp(windowRect.y, 0f, UI.screenHeight - height);
            }
        }

        private void DrawQi(float width, ref float y, string label, AscensionQi qi, string advice)
        {
            Widgets.DrawLineHorizontal(0f, y, width);
            y += 6f;
            ReadLine(width, ref y, $"{label}   ·   {qi.Condition}   ({qi.Available} / {GuAscension.MaximumQi})");
            ReadLine(width, ref y, advice);
            if (ShowContributors)
            {
                foreach (var entry in qi.Contributors)
                    ReadLine(width, ref y, $"{entry.Label}  {entry.Points:+0.#;-0.#;0}   {entry.Reason}");
            }
            y += 12f;
        }

        internal void ShowFatalWarning()
        {
            if (assessment.Risk != AscensionRiskBand.Extreme) return;
            Find.WindowStack.Add(new FatalRiskDialog(() => Commit(true)));
        }

        private void Commit(bool confirmedFatalRisk)
        {
            if (GuImmortalEnvironments.Instance.TryCommitAscension(context, confirmedFatalRisk, out string reason))
                Close();
            else
            {
                Messages.Message(reason, context.Pawn, MessageTypeDefOf.RejectInput, false);
                Close();
                Open(context.Pawn);
            }
        }

        private sealed class FatalRiskDialog(System.Action commit) : Dialog_MessageBox(
            "This ascension can kill the cultivator. A catastrophic failure can destroy their cultivation and cause severe injury or death. Improve the weakest qi or choose a safer site before attempting ascension.",
            buttonAText: "Begin ascension", buttonAAction: commit, buttonBText: "Back", title: "Fatal ascension risk", buttonADestructive: true)
        {
            public override Vector2 InitialSize => new(530f, 220f);
        }

        private static void ReadLine(float width, ref float y, string text)
        {
            float height = Text.CalcHeight(text, width);
            Widgets.Label(new Rect(0f, y, width, height), text);
            y += height + 3f;
        }
    }
}
