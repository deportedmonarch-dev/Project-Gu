using Verse;

namespace ProjectGu.Progression
{
    /// <summary>Personal progression categories. Aptitude belongs to the aperture.</summary>
    public enum GuProgressionCategory { Knowledge, Proficiency, Attainment }

    /// <summary>A named progression kind, identified in the save by its stable Def name.</summary>
    public sealed class GuProgressionDef : Def
    {
        /// <summary>I7. The proficiency kind advanced through cultivation practice.</summary>
        public const string CultivationProficiencyDefName = "GU_ProgressionCultivationProficiency";

        public GuProgressionCategory category;
    }

    /// <summary>
    /// I17. Sparse, per-save personal progression keyed by the pawn's stable save load ID and a progression Def.
    /// Consumers update their own kinds from gameplay events. A kind defines what its value means. The store
    /// treats kinds independently and does no periodic work.
    /// </summary>
    public interface IGuPersonalProgressionStore
    {
        /// <summary>A missing entry reads as zero, including on older saves.</summary>
        double GetValue(string pawnId, GuProgressionDef kind);

        /// <summary>
        /// Stores a finite nonnegative value for this pawn and kind. A zero value removes the entry. An invalid
        /// pawn identity, kind or value returns false and leaves all entries unchanged.
        /// </summary>
        bool TrySetValue(string pawnId, GuProgressionDef kind, double value);
    }

    /// <summary>Independent schema for the progression sub-object. Older saves begin with an empty store.</summary>
    internal enum GuProgressionSaveVersion { Absent = 0, Initial = 1 }
}
