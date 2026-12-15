using ProjectGu.Cultivation;
using ProjectGu.Interface;
using ProjectGu.Progression;

internal sealed class TestEssenceStock(long capacityUnits) : IGuEssenceStock
{
    private readonly Dictionary<GuEssenceQuality, long> stock = new();
    private readonly Dictionary<string, List<(GuEssenceQuality Quality, long Units)>> holds = new();

    public GuEssenceKind Kind => GuEssenceKind.Primeval;
    public long CapacityUnits => capacityUnits;
    public long TotalUnits => stock.Values.Sum();

    public long UnitsAt(GuEssenceQuality quality, bool includeReserved = true)
    {
        long total = stock.GetValueOrDefault(quality);
        return includeReserved ? total : total - holds.Values.SelectMany(hold => hold)
            .Where(portion => portion.Quality == quality).Sum(portion => portion.Units);
    }

    public bool TryDeposit(GuEssenceQuality quality, long units)
    {
        if (!IsMortalQuality(quality) || units <= 0 || units > CapacityUnits - TotalUnits) return false;
        stock[quality] = UnitsAt(quality) + units;
        return true;
    }

    public bool TrySpend(long units, GuEssenceSpendPolicy policy)
    {
        if (!TryAllocate(units, policy, out var portions)) return false;
        Debit(portions);
        return true;
    }

    public bool TryReserve(string reservationId, long units, GuEssenceSpendPolicy policy)
    {
        if (string.IsNullOrWhiteSpace(reservationId) || holds.ContainsKey(reservationId)
            || !TryAllocate(units, policy, out var portions)) return false;
        holds.Add(reservationId, portions);
        return true;
    }

    public bool TryCommitReservation(string reservationId)
    {
        if (reservationId == null || !holds.Remove(reservationId, out var portions)) return false;
        Debit(portions);
        return true;
    }

    public bool TryReleaseReservation(string reservationId) => reservationId != null && holds.Remove(reservationId);

    private static bool IsMortalQuality(GuEssenceQuality quality) => quality.Rank is >= 1 and <= 5
        && Enum.IsDefined(quality.Stage);

    private static int QualityOrder(GuEssenceQuality quality) => quality.Rank * 4 + (int)quality.Stage;

    private bool TryAllocate(long units, GuEssenceSpendPolicy policy,
        out List<(GuEssenceQuality Quality, long Units)> portions)
    {
        portions = [];
        if (units <= 0 || !Enum.IsDefined(policy.Order)
            || (policy.Minimum is { } minimum && !IsMortalQuality(minimum))
            || (policy.Maximum is { } maximum && !IsMortalQuality(maximum))) return false;

        int low = policy.Minimum is { } first ? QualityOrder(first) : int.MinValue;
        int high = policy.Maximum is { } last ? QualityOrder(last) : int.MaxValue;
        var eligible = stock.Keys.Where(quality => QualityOrder(quality) >= low && QualityOrder(quality) <= high);
        var ordered = policy.Order == GuEssenceSpendOrder.LowestFirst
            ? eligible.OrderBy(QualityOrder) : eligible.OrderByDescending(QualityOrder);
        foreach (var quality in ordered)
        {
            long amount = Math.Min(units, UnitsAt(quality, includeReserved: false));
            if (amount == 0) continue;
            portions.Add((quality, amount));
            units -= amount;
            if (units == 0) return true;
        }
        return false;
    }

    private void Debit(List<(GuEssenceQuality Quality, long Units)> portions)
    {
        foreach (var portion in portions) stock[portion.Quality] -= portion.Units;
    }
}

internal sealed class TestEssencePotency(Func<GuEssenceKind, GuEssenceQuality, GuEssenceQuality, double> multiplier)
    : IGuEssencePotency
{
    public double Multiplier(GuEssenceKind kind, GuEssenceQuality source, GuEssenceQuality target) => multiplier(kind, source, target);
}

internal sealed class TestCultivationState : IGuCultivationState, IGuCultivationEvents
{
    internal readonly Dictionary<string, GuCultivationState> States = new();

    public event Action<GuCultivationEvent> Changed;

    public bool TryGetState(string pawnId, out GuCultivationState state) => States.TryGetValue(pawnId, out state);

    internal void Publish(GuCultivationEvent notification)
    {
        if (notification.After is { } state) States[notification.PawnId] = state;
        else States.Remove(notification.PawnId);
        Changed?.Invoke(notification);
    }
}

internal sealed class TestCultivationPacing : IGuCultivationPacing
{
    internal readonly Dictionary<(GuCultivationPace Pace, GuCultivationState State), long> WallGoals = new();

    public GuCultivationPace Pace { get; set; }

    public bool TryGetWallGoal(GuCultivationState state, out long nourishmentUnits) =>
        WallGoals.TryGetValue((Pace, state), out nourishmentUnits);
}

internal sealed class TestPersonalProgressionStore : IGuPersonalProgressionStore
{
    private readonly Dictionary<(string PawnId, string Kind), double> values = new();

    public double GetValue(string pawnId, GuProgressionDef kind) => values.GetValueOrDefault((pawnId, kind?.defName));

    public bool TrySetValue(string pawnId, GuProgressionDef kind, double value)
    {
        if (string.IsNullOrWhiteSpace(pawnId) || string.IsNullOrWhiteSpace(kind?.defName)
            || !double.IsFinite(value) || value < 0) return false;

        var key = (pawnId, kind.defName);
        if (value == 0) values.Remove(key);
        else values[key] = value;
        return true;
    }
}
