using ProjectGu.Cultivation;
using ProjectGu.Progression;
using RimWorld;
using Verse;

namespace ProjectGu
{
    public partial class GuWorldComponent
    {
        private GuCultivationSave cultivation = new();
        private bool cultivationPaceNoticePending;

        internal GuCultivationSave Cultivation => cultivation;
        public IGuCultivationPacing CultivationPacing => cultivation.Pacing;
        public IGuPersonalProgressionStore PersonalProgression => cultivation.Progression;

        /// <summary>Optional I8 authorization provider. The default allows otherwise eligible resource use.</summary>
        public IGuCultivationResourcePolicy CultivationResourcePolicy { get; set; }

        private void SendCultivationPaceNotice()
        {
            if (!cultivationPaceNoticePending || Find.LetterStack == null) return;
            Find.LetterStack.ReceiveLetter("Cultivation pacing",
                "This colony now uses Accelerated cultivation pacing. Cultivators keep their rank, stage, essence and accumulated wall nourishment. "
                + "You can change the colony's pace in the Aperture tab.", LetterDefOf.NeutralEvent);
            cultivationPaceNoticePending = false;
        }
    }
}
