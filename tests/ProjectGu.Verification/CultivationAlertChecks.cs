using ProjectGu.Interface;
using ProjectGu.Sustenance;

/// <summary>
/// CM-1 Slice 3: actionable alerts. The CM1-9 feeding rules (persistent failure, non-obstacles reset the count), the obstacle
/// and action wording, the idle-cultivator actions, and the structure: native Alert subclasses on a bounded cache, and no
/// per-Gu hunger messages left in the sustenance sweep.
/// </summary>
internal static class CultivationAlertChecks
{
    internal static void Run(string root)
    {
        CheckPersistentFailure();
        CheckWording();
        CheckIdleActions(root);
        CheckStructure(root);
        Console.WriteLine("PASS CM-1 S3 alerts: persistent feeding failures, obstacle and action wording, idle actions, native alert structure, consolidated warnings.");
    }

    private static GuProvisionResult Failed(string reason) => new(false, 0, 0, null, null, reason);

    private static void CheckPersistentFailure()
    {
        var component = new GuSustenanceComponent(null);
        const string id = "gu-1";
        string noFood = "no moonflower in Ana's inventory or reachable stockpiles";
        component.RecordProvision(id, Failed(noFood));
        Check(component.FailureCount(id) == 1 && component.PersistentFailure(id) == null,
            "One failed provisioning attempt is not yet an obstacle (it may be momentary)");
        component.RecordProvision(id, Failed(noFood));
        Check(component.PersistentFailure(id) == noFood, "Two consecutive failures make a persistent obstacle with its reason");
        component.RecordProvision(id, new GuProvisionResult(true, 1, 2, "GU_Moonflower", "inventory", null));
        Check(component.FailureCount(id) == 0 && component.PersistentFailure(id) == null, "A successful feeding clears the obstacle");

        foreach (var harmless in new[] { "it is sated", "hunger is paused", GuFeedingAttention.FeedingOffReason })
        {
            component.RecordProvision(id, Failed(noFood));
            component.RecordProvision(id, Failed(harmless));
            Check(component.FailureCount(id) == 0, $"'{harmless}' is not an obstacle and resets the count");
        }
        component.RecordProvision(id, Failed(noFood));
        component.RecordProvision(id, Failed(GuFeedingAttention.NoCultivatorReason));
        Check(component.PersistentFailure(id) == GuFeedingAttention.NoCultivatorReason,
            "Having no cultivator to provision it is an obstacle, and the latest reason is reported");
        Check(GuFeedingAttention.PersistentFailures == 2, "An obstacle counts as persistent after two attempts (about two in-game hours)");
    }

    private static void CheckWording()
    {
        var food = GuFeedingAttention.Describe("no moonflower in Ana's inventory or reachable stockpiles", "Ana", null, "moonflower");
        Check(food.Obstacle == "no moonflower in Ana's inventory or reachable stockpiles"
            && food.Action == "store moonflower in a stockpile on the cultivator's map or in their inventory, or feed it by hand"
            && food.Kind == "No moonflower within reach"
            && GuFeedingAttention.Describe("no moonflower in Bo's inventory or reachable stockpiles", "Bo", null, "moonflower").Action == food.Action,
            $"No food names the food and the cultivator, and one shared action says where to put it, so the alert lists it once ({food.Action})");
        var bowl = GuFeedingAttention.Describe(GuFeedingAttention.NoCultivatorReason, null, "storage bowl", "beer");
        Check(bowl.Obstacle == "its storage bowl has no beer to give it" && bowl.Action.StartsWith("stock its storage bowl with beer", StringComparison.Ordinal),
            "A housed Gu names its empty housing");
        var ground = GuFeedingAttention.Describe(GuFeedingAttention.NoCultivatorReason, null, null, "beer");
        Check(ground.Obstacle == "nothing feeds it automatically where it is" && ground.Action.Contains("by hand"),
            "A Gu outside any cultivator's care says nothing feeds it and how to fix that");
        var access = GuFeedingAttention.Describe("the Gu access policy does not allow provisioning", "Ana", null, "moonflower");
        Check(access.Action.Contains("access policy"), "An access refusal names the access policy");
        Check(!GuFeedingAttention.CountsAsFailure(new GuProvisionResult(true, 1, 1, "x", "inventory", null)), "A feeding is never a failure");
    }

    private static void CheckIdleActions(string root)
    {
        Check(GuCultivationTable.StoneAction("daily stone budget reached", 3) == "raise their daily stone limit (3 used today), or wait for tomorrow",
            "A reached daily limit names the limit and today's use");
        Check(GuCultivationTable.StoneAction("stone use is disabled for this pawn", 0)!.StartsWith("allow stone use", StringComparison.Ordinal)
            && GuCultivationTable.StoneAction("automatic stone use is disabled for this pawn", 0)!.StartsWith("allow automatic stone use", StringComparison.Ordinal),
            "Disabled stone use names the setting to change");
        Check(GuCultivationTable.StoneAction("requires an undrafted cultivator who can handle a stone", 0) == null
            && GuCultivationTable.StoneAction("Society Core forbids it", 0) == null,
            "Causes the player cannot fix from the Cultivation tab raise no alert");
        // CM1-11: the player's own limits are shown in the tab but never alert; only obstacles to permitted cultivation do.
        string table = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface/GuCultivationTable.cs"));
        Check(table.Contains("if (action != null && !intentional)", StringComparison.Ordinal)
            && table.Split("intentional = true;").Length - 1 == 1 && table.Contains("intentional = action != null;", StringComparison.Ordinal),
            "Stone settings, the daily limit and the treasury reserve are deliberate limits: shown, not alerted");
        Check(table.Contains("row.BreakthroughHeld = prohibited;", StringComparison.Ordinal) && !table.Contains("Attention.Add(\"breakthrough", StringComparison.Ordinal),
            "A prohibited breakthrough is shown as held and never counts as needing attention");
        string columns = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface/PawnColumnWorker_GuCultivation.cs"));
        Check(columns.Contains("row.IdleCause != null ? Warning : Muted", StringComparison.Ordinal), "Only actionable obstacles are drawn in warning colour; deliberate limits are grey");
    }

    private static void CheckStructure(string root)
    {
        string alerts = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Interface/GuCultivationAlerts.cs"));
        foreach (var name in new[] { "Alert_GuStarving : Alert_Critical", "Alert_GuFeedingBlocked : Alert", "Alert_GuCultivatorsIdle : Alert" })
            Check(alerts.Contains("public sealed class " + name, StringComparison.Ordinal), $"Native alert {name.Split(' ')[0]} exists and is public");
        Check(!alerts.Contains("Breakthrough", StringComparison.Ordinal), "No breakthrough alert: a prohibited breakthrough is deliberate, not an obstacle (CM1-11)");
        Check(alerts.Contains("RefreshTicks = 250", StringComparison.Ordinal) && alerts.Split("GuCultivationAlerts.RefreshIfDue()").Length - 1 == 3,
            "Every alert reads one cache rebuilt at most every 250 ticks");
        Check(!alerts.Contains("LetterStack", StringComparison.Ordinal) && !alerts.Contains("Messages.Message", StringComparison.Ordinal),
            "The alerts send no letters and no messages of their own");
        Check(!alerts.Contains("Society", StringComparison.OrdinalIgnoreCase) && !alerts.Contains("AllThings", StringComparison.Ordinal)
            && !alerts.Contains("AllPawns", StringComparison.Ordinal), "The alerts reference no Society Core and scan no maps");
        string sweep = File.ReadAllText(Path.Combine(root, "Source/ProjectGu/Sustenance/GuSustenanceComponent.cs"));
        Check(!sweep.Contains("Messages.Message", StringComparison.Ordinal) && !sweep.Contains("is hungry. Feed it", StringComparison.Ordinal),
            "The sustenance sweep no longer sends one hunger message per Gu");
        Check(sweep.Contains("LetterStack.ReceiveLetter", StringComparison.Ordinal), "A Gu's death by starvation is still reported by letter");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("CM-1 S3 alerts check failed: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
