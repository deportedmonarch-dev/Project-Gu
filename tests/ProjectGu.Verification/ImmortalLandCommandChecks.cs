using ProjectGu.Immortal;
using static ProjectGu.Immortal.GuImmortalLandCommands;
using static ProjectGu.Immortal.GuImmortalLandCommands.ActionKind;

internal static class ImmortalLandCommandChecks
{
    internal static void Run()
    {
        var carried = new Availability(CanUse: true, Materialized: true, Placed: false,
            HasEntrances: false, HasSelectedEntrance: false, OnSurface: true,
            Inside: false, OnSiteMap: false, BesideSite: false);
        var placed = carried with { Placed = true, OnSiteMap = true, BesideSite = true };
        var inside = placed with { Inside = true, OnSurface = false, OnSiteMap = false, BesideSite = false };
        var entrance = carried with { HasEntrances = true, HasSelectedEntrance = true };

        Check(Place, carried, null, "carried on the surface");
        Check(Place, placed, "already placed", "already placed");
        Check(Place, entrance, "Close its entrances", "existing entrance");
        Check(Place, carried with { OnSurface = false }, "must be on the surface", "off the surface");
        Check(Place, carried with { Materialized = false }, "Materialize", "abstract land");
        Check(Place, carried with { CanUse = false }, "standing colony owner", "unavailable owner");

        Check(Retract, placed, null, "owner beside placed site");
        Check(Retract, inside, null, "owner inside");
        Check(Retract, placed with { HasEntrances = true }, null, "placed with entrances");
        Check(Retract, carried, "before retracting", "carried land");
        Check(Retract, placed with { BesideSite = false }, "beside its placed site", "owner away from site");
        Check(Retract, placed with { Materialized = false }, "Materialize", "abstract land");
        Check(Retract, placed with { CanUse = false }, "standing colony owner", "unavailable owner");

        Check(OpenEntrance, carried, null, "carried on the surface");
        Check(OpenEntrance, placed, null, "owner on site map");
        Check(OpenEntrance, inside, null, "owner inside placed land");
        Check(OpenEntrance, placed with { OnSiteMap = false, BesideSite = false }, "placed site's map", "owner on another map");
        Check(OpenEntrance, carried with { OnSurface = false }, "must be on the surface", "carried off surface");
        Check(OpenEntrance, entrance, "Close the existing entrance", "existing entrance");
        Check(OpenEntrance, carried with { Materialized = false }, "Materialize", "abstract land");
        Check(OpenEntrance, carried with { CanUse = false }, "standing colony owner", "unavailable owner");

        Check(CloseEntrance, entrance, null, "selected entrance exists");
        Check(CloseEntrance, entrance with { Materialized = false }, null, "selected entrance with unavailable interior");
        Check(CloseEntrance, carried, "already closed", "no entrance");
        Check(CloseEntrance, entrance with { HasSelectedEntrance = false }, "already closed", "stale entrance selection");
        Check(CloseEntrance, entrance with { CanUse = false }, "standing colony owner", "unavailable owner");
    }

    private static void Check(ActionKind action, Availability state, string expected, string description)
    {
        var refusal = Refusal(action, state);
        if (expected == null ? refusal != null : refusal?.Contains(expected, StringComparison.Ordinal) != true)
            throw new InvalidOperationException($"{action} ({description}): expected {expected ?? "availability"}, received {refusal ?? "availability"}.");
        Console.WriteLine($"PASS Blessed land {action}: {description}");
    }
}
