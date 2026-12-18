using System.Linq;
using ProjectGu.Immortal;
using UnityEngine;
using Verse;

namespace ProjectGu.Interface
{
    internal sealed class Dialog_GuAscensionReadiness : Window
    {
        private readonly string pawnName;
        private readonly AscensionAssessment assessment;
        private bool showContributors;
        private Vector2 scroll;
        private float contentHeight;

        public override Vector2 InitialSize => new(630f, 620f);

        private Dialog_GuAscensionReadiness(Pawn pawn, AscensionAssessment assessment)
        {
            pawnName = pawn.LabelShortCap;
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
            var window = new Dialog_GuAscensionReadiness(pawn, GuAscension.Assess(context));
            Find.WindowStack.Add(window);
            return window;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width - 26f, 32f), "Ascension readiness");
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, 34f, rect.width, 24f), pawnName);
            var viewport = new Rect(0f, 67f, rect.width, rect.height - 124f);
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
            if (Widgets.ButtonText(new Rect(0f, y, 175f, 28f), showContributors ? "Hide contributors" : "Show contributors"))
                showContributors = !showContributors;
            if (assessment.Risk == AscensionRiskBand.Extreme
                && Widgets.ButtonText(new Rect(width - 175f, y, 175f, 28f), "Review fatal risk"))
                ShowFatalWarning();
            contentHeight = y + 34f;
            Widgets.EndScrollView();
        }

        private void DrawQi(float width, ref float y, string label, AscensionQi qi, string advice)
        {
            Widgets.DrawLineHorizontal(0f, y, width);
            y += 6f;
            ReadLine(width, ref y, $"{label}   ·   {qi.Condition}   ({qi.Available} / {GuAscension.MaximumQi})");
            ReadLine(width, ref y, advice);
            if (showContributors)
            {
                foreach (var entry in qi.Contributors)
                    ReadLine(width, ref y, $"{entry.Label}  {entry.Points:+0.#;-0.#;0}   {entry.Reason}");
            }
            y += 12f;
        }

        internal void ShowFatalWarning()
        {
            if (assessment.Risk != AscensionRiskBand.Extreme) return;
            Find.WindowStack.Add(new Dialog_MessageBox(
                "This ascension can kill the cultivator. A catastrophic failure can destroy their cultivation and cause severe injury or death. Improve the weakest qi or choose a safer site before attempting ascension.",
                buttonAText: "I understand", buttonBText: "Back", title: "Fatal ascension risk", buttonADestructive: true));
        }

        private static void ReadLine(float width, ref float y, string text)
        {
            float height = Text.CalcHeight(text, width);
            Widgets.Label(new Rect(0f, y, width, height), text);
            y += height + 3f;
        }
    }
}
