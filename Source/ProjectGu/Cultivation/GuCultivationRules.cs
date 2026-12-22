using System;
using ProjectGu.Interface;
using Verse;

namespace ProjectGu.Cultivation
{
    /// <summary>
    /// CM1-1: the one place where cultivation permission is decided. In order: Project GU eligibility, then the pawn's
    /// effective player policy (assigned policy plus individual overrides), then the optional external authority. Every
    /// layer must permit the action. Read-only: nothing here mutates game state (PA-5).
    /// </summary>
    internal static class GuCultivationRules
    {
        internal const string AscensionRefusal = "Immortal ascension is never started by an autonomous permission; it needs a direct order.";
        private static bool authorityFailureLogged;

        private static GuWorldComponent World => Current.Game?.GetComponent<GuWorldComponent>();

        /// <summary>Which policy category applies to this pawn now: immortal once they own a blessed land and no mortal aperture remains.</summary>
        internal static GuPolicyCategory CategoryOf(Pawn pawn) =>
            pawn != null && GuApertureActions.FindAperture(pawn) == null
            && Immortal.GuImmortalEnvironments.Instance?.FindOwnedBy(pawn) != null
                ? GuPolicyCategory.Immortal : GuPolicyCategory.Mortal;

        /// <summary>Whether the pawn may perform the operation. Null permits; otherwise a short player-facing reason.</summary>
        internal static string Refusal(Pawn pawn, GuCultivationOperation operation, bool manual = false, Hediff_Aperture aperture = null)
        {
            aperture ??= GuApertureActions.FindAperture(pawn);
            if (pawn == null || aperture == null) return "requires a mortal aperture";
            // Eligibility. A breakthrough at the final mortal rank would be ascension, which no permission authorizes.
            if (operation == GuCultivationOperation.Breakthrough && aperture.Rank >= GuPrimevalStock.RankCount) return AscensionRefusal;

            if (!manual && PolicyRefusal(pawn, aperture, operation) is { } policy) return policy;
            return AuthorityRefusal(World?.CultivationAuthority, pawn, operation, manual);
        }

        internal static bool Permits(Pawn pawn, GuCultivationOperation operation, bool manual = false, Hediff_Aperture aperture = null) =>
            Refusal(pawn, operation, manual, aperture) == null;

        /// <summary>The player-policy layer only: autonomous actions need the pawn's effective setting to allow them.</summary>
        internal static string PolicyRefusal(Pawn pawn, Hediff_Aperture aperture, GuCultivationOperation operation)
        {
            var settings = aperture.CultivationSettings;
            bool allowed = operation switch
            {
                GuCultivationOperation.Cultivate => settings.Cultivate,
                GuCultivationOperation.Breakthrough => settings.Breakthrough,
                GuCultivationOperation.RareAids => settings.RareAids,
                GuCultivationOperation.AbsorbStones => settings.Stones.Allowed && settings.Stones.Automatic,
                _ => false
            };
            if (allowed) return null;
            var field = operation switch
            {
                GuCultivationOperation.Cultivate => GuPolicyField.Cultivate,
                GuCultivationOperation.Breakthrough => GuPolicyField.Breakthrough,
                GuCultivationOperation.RareAids => GuPolicyField.RareAids,
                _ => GuPolicyField.StoneAllowed | GuPolicyField.StoneAutomatic
            };
            var policies = World?.Cultivation?.Policies;
            string id = pawn.GetUniqueLoadID();
            if (policies == null || policies.MigrationPending) return "not permitted by this pawn's cultivation settings";
            return (policies.OverridesFor(id) & field) != 0
                ? "not permitted by this pawn's individual setting"
                : $"not permitted by the cultivation policy \"{policies.PolicyFor(id, GuPolicyCategory.Mortal).Label}\"";
        }

        /// <summary>The external-authority layer. A failing authority refuses (fail closed) and is logged once per session.</summary>
        internal static string AuthorityRefusal(IGuCultivationAuthority authority, Pawn pawn, GuCultivationOperation operation, bool manual)
        {
            if (authority == null) return null;
            try
            {
                return authority.Refusal(operation, pawn, manual) is { Length: > 0 } reason ? reason : null;
            }
            catch (Exception error)
            {
                if (!authorityFailureLogged)
                {
                    authorityFailureLogged = true;
                    Log.Error($"[Project Gu] The external cultivation authority failed; affected actions are refused. {error}");
                }
                return "the external cultivation authority could not be consulted";
            }
        }
    }
}
