using System;

namespace ProjectGu.Cultivation
{
    /// <summary>The intrinsic aptitude percentage and persistent structural integrity (zero to one).</summary>
    public readonly record struct GuApertureCondition(int AptitudePercent, double Integrity);

    /// <summary>
    /// An adjustment from a named effect. Positive integrity repairs, negative integrity damages. Reason is a stable
    /// attribution code. AttemptId optionally correlates this change to the session that caused it.
    /// </summary>
    public readonly record struct GuApertureAdjustment(string Reason, int AptitudePoints = 0,
        double IntegrityDelta = 0, string AttemptId = null);

    /// <summary>An attributed, committed change owned by the pawn with the given native load ID.</summary>
    public readonly record struct GuApertureConditionChange(string PawnId, GuApertureCondition Before,
        GuApertureCondition After, GuApertureAdjustment Adjustment);

    /// <summary>
    /// I6. Read and modify a mortal aperture on the game thread using Pawn.GetUniqueLoadID(). Aptitude stays within
    /// the aperture's supported bounds. Changes do not replace an extreme physique or truncate over-capacity essence
    /// after an aptitude reduction. Integrity is persistent and independent of wall nourishment and assault cracks.
    /// </summary>
    public interface IGuApertureCondition
    {
        /// <summary>Returns false when there is no applicable aperture.</summary>
        bool TryGetCondition(string pawnId, out GuApertureCondition condition);

        /// <summary>
        /// Clamps both adjusted values to their supported bounds and commits them together. Returns false without
        /// mutation or events for an unknown pawn, a blank reason, a non-finite integrity delta, or no change.
        /// A successful commit raises Changed and also publishes I2 IntegrityChanged when integrity changed.
        /// </summary>
        bool TryAdjustCondition(string pawnId, GuApertureAdjustment adjustment);

        /// <summary>Raised after commit, with no load replay or subscriber ordering requirement.</summary>
        event Action<GuApertureConditionChange> Changed;
    }
}
