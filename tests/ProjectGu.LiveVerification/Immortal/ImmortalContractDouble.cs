using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using LudeonTK;
using ProjectGu.Immortal;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace ProjectGu.Verification.Immortal;

/// <summary>A session-only I10 fixture. It assigns an abstract record without running cultivation or creating native state.</summary>
internal sealed class ImmortalContractDouble : IGuImmortalEnvironments
{
    private static readonly ConditionalWeakTable<Game, ImmortalContractDouble> Games = new();
    private readonly Dictionary<GuImmortalEnvironmentId, IGuImmortalEnvironment> records = new();
    private readonly Dictionary<Pawn, IGuImmortalEnvironment> owned = new();

    public event Action<GuImmortalEnvironmentChange> Changed;

    public IGuImmortalEnvironment Find(GuImmortalEnvironmentId environment) => records.GetValueOrDefault(environment);

    public IGuImmortalEnvironment FindOwnedBy(Pawn owner) => owner == null ? null : owned.GetValueOrDefault(owner);

    public bool TryCreate(Pawn owner, GuImmortalFormation formation, out IGuImmortalEnvironment environment, out string reason)
    {
        environment = null;
        if (owner == null || owner.Dead || owned.ContainsKey(owner))
        {
            reason = "Choose a living pawn without an environment fixture.";
            return false;
        }

        if (!Enum.IsDefined(formation.Grade) || !double.IsFinite(formation.Condition) || formation.Condition is < 0 or > 1
            || !double.IsFinite(formation.TimeRatio) || formation.TimeRatio <= 0)
        {
            reason = "The environment fixture needs a valid grade, condition and time ratio.";
            return false;
        }

        var id = new GuImmortalEnvironmentId(Guid.NewGuid().ToString("N"));
        var clock = new GuImmortalClock(formation.TimeRatio, 0, Verse.Find.TickManager?.TicksGame ?? 0);
        environment = new AbstractFixture(id, owner, formation.Seed, formation.Grade, formation.Condition, clock);
        records.Add(id, environment);
        owned.Add(owner, environment);
        reason = null;
        Changed?.Invoke(new GuImmortalEnvironmentChange(id, GuImmortalEnvironmentChangeKind.Created));
        return true;
    }

    [DebugAction("Project GU Verification", "Give pawn an abstract environment fixture", actionType = DebugActionType.ToolMapForPawns,
        allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void GiveEnvironment(Pawn pawn)
    {
        var fixture = Games.GetValue(Current.Game, _ => new ImmortalContractDouble());
        var formation = new GuImmortalFormation(173, GuImmortalGrade.Low, 1, 1);
        if (fixture.TryCreate(pawn, formation, out var land, out var reason))
            Messages.Message($"{pawn.LabelShort} now owns abstract environment fixture {land.Id.Value}.", MessageTypeDefOf.NeutralEvent, false);
        else
            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
    }

    private sealed record AbstractFixture(GuImmortalEnvironmentId Id, Pawn Owner, int Seed, GuImmortalGrade Grade,
        double Condition, GuImmortalClock Clock) : IGuImmortalEnvironment
    {
        public IGuImmortalLedger Ledger { get; } = EmptyLedger.Instance;
        public IReadOnlyDictionary<string, long> DaoMarks => EmptyLedger.Counts;
        public GuImmortalRepresentation Representation => GuImmortalRepresentation.Abstract;
        public PlanetTile? Address => null;
        public GuImmortalPlacement Placement => new(GuImmortalPlacementKind.Carried, null);
        public IReadOnlyList<GuImmortalEntrance> OpenEntrances => Array.Empty<GuImmortalEntrance>();
    }

    private sealed class EmptyLedger : IGuImmortalLedger
    {
        internal static readonly EmptyLedger Instance = new();
        internal static readonly IReadOnlyDictionary<string, long> Counts =
            new ReadOnlyDictionary<string, long>(new Dictionary<string, long>());

        public IReadOnlyDictionary<string, long> ResourceCredits => Counts;
        public IReadOnlyList<GuImmortalStructureCredit> StructureCredits => Array.Empty<GuImmortalStructureCredit>();
    }
}
