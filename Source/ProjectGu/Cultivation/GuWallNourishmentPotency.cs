using ProjectGu.Interface;

namespace ProjectGu.Cultivation
{
    /// <summary>Provisional same-rank minor-wall effectiveness pending cross-rank calibration.</summary>
    internal sealed class GuWallNourishmentPotency : IGuEssencePotency
    {
        internal static int ForStage(GuMinorStage stage) => 1 << (int)stage;

        public double Multiplier(GuEssenceKind kind, GuEssenceQuality source, GuEssenceQuality target) =>
            kind == GuEssenceKind.Primeval && source.Rank == target.Rank
            && GuPrimevalStock.Index(source) >= 0 && GuPrimevalStock.Index(target) >= 0 ? ForStage(source.Stage) : 0;
    }
}
