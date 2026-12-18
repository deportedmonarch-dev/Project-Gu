using ProjectGu.Immortal;

namespace ProjectGu
{
    public partial class Hediff_Aperture
    {
        private bool IsCommittedAscensionRemoval =>
            GuImmortalEnvironments.Instance?.AscensionFor(pawn) is
                { Phase: AscensionPhase.Balancing, ApertureDestroyed: false } session
            && session.ApertureLoadId == GetUniqueLoadID();

        internal bool RemoveForCommittedAscension()
        {
            if (!IsCommittedAscensionRemoval) return false;
            if (pawn.health.hediffSet.hediffs.Contains(this)) pawn.health.RemoveHediff(this);
            return !pawn.health.hediffSet.hediffs.Contains(this);
        }
    }
}
