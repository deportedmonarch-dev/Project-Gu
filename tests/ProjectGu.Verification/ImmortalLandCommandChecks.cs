using ProjectGu.Immortal;
using static ProjectGu.Immortal.GuImmortalLandAction;

internal static class ImmortalLandCommandChecks
{
    internal static void Run()
    {
        GuImmortalLandCommands.Availability carried = new(Loaded: true, StandingOwner: true, Placed: false,
            HasRoutes: false, OnSurface: true, Inside: false, OnSiteMap: false, BesideSite: false);
        var openCarried = carried with { HasRoutes = true };
        var placed = carried with { Placed = true, OnSiteMap = true, BesideSite = true };
        var inside = placed with { Inside = true, OnSiteMap = false, BesideSite = false, OnSurface = false };
        var away = placed with { BesideSite = false };
        var offMap = carried with { StandingOwner = false, OnSurface = false };
        var abstractLand = carried with { Loaded = false };

        Check(carried, Place, true);
        Check(carried, OpenEntrance, true);
        Check(carried, Retract, false);
        Check(carried, CloseEntrance, false);
        Check(openCarried, Place, false);
        Check(openCarried, OpenEntrance, false);
        Check(openCarried, CloseEntrance, true);
        Check(placed, Place, false);
        Check(placed, Retract, true);
        Check(inside, Retract, true);
        Check(inside, OpenEntrance, true);
        Check(away, Retract, false);
        Check(away, OpenEntrance, true);
        Check(away with { OnSiteMap = false }, OpenEntrance, false);
        Check(offMap, Place, false);
        Check(offMap with { HasRoutes = true }, CloseEntrance, false);
        Check(abstractLand, Place, false);
        Check(abstractLand, OpenEntrance, false);
        Console.WriteLine("PASS immortal land command availability (18 cases).");
    }

    private static void Check(GuImmortalLandCommands.Availability state, GuImmortalLandAction action, bool expected)
    {
        var refusal = state.Refusal(action);
        if ((refusal == null) != expected || refusal == "")
            throw new InvalidOperationException($"Expected availability {expected} for {action} with {state}; got {refusal ?? "available"}.");
    }
}
