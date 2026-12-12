namespace ProjectGu.Sustenance
{
    /// <summary>Optional component on the Thing that directly holds a dormant Gu.</summary>
    public interface IGuSustenanceRate
    {
        double SustenanceRateMultiplier { get; }
    }
}
