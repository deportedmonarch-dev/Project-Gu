using System.Reflection;
using System.Runtime.CompilerServices;
using ProjectGu;
using Verse;

/// <summary>
/// CM1-5 load compatibility: a save without any Project GU data loads with an empty, saveable store, while saved Project GU
/// data that fails to load keeps the protective guard (saving stays blocked).
/// </summary>
internal static class SaveCompatibilityChecks
{
    internal static void Run(string directory)
    {
        var previous = Current.Game;
        try
        {
            CheckAbsentData();
            CheckFailedSavedData(directory);
        }
        finally { Current.Game = previous; }
        Console.WriteLine("PASS save compatibility: absent Project GU data starts an empty saveable store; failed saved data stays blocked.");
    }

    private static Game FreshGame()
    {
        var game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
        typeof(Game).GetField("maps", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, new List<Map>());
        game.components = [];
        Current.Game = game;
        return game;
    }

    private static (GuWorldComponent World, GuIndividualRegistry Registry) FillComponents(Game game)
    {
        // What the engine's FillComponents does for a component type missing from the save: construct, never ExposeData.
        var world = new GuWorldComponent(game);
        var registry = new GuIndividualRegistry(game);
        game.components = [registry, world];
        return (world, registry);
    }

    private static void CheckAbsentData()
    {
        var game = FreshGame();
        var (world, registry) = FillComponents(game);
        registry.LoadedGame();
        world.LoadedGame();
        Check(world.CanSaveCultivators && world.PendingLegacyRows == null && world.Cultivation.Policies is { MigrationPending: false },
            "A save that never contained Project GU loads an empty committed store that can be saved (no PostLoadInit failure)");

        var other = FreshGame();
        var (reversed, reversedRegistry) = FillComponents(other);
        reversed.LoadedGame();
        Check(!reversed.CanSaveCultivators, "The absent-data store still waits for the registry handoff");
        reversedRegistry.LoadedGame();
        Check(reversed.CanSaveCultivators, "Either LoadedGame order publishes the empty store once");
    }

    private static void CheckFailedSavedData(string directory)
    {
        string path = Path.Combine(directory, "compatibility-corrupt.xml");
        File.WriteAllText(path, "<verification><component><guCultivationWorkMigrated>True</guCultivationWorkMigrated></component></verification>");
        var game = FreshGame();
        try
        {
            // Saved data whose load began and was then discarded (the engine's SaveableFromNode logs an exception and drops the
            // instance; FillComponents then adds a fresh one). Whatever the failure, the begun load marks the game.
            Scribe.loader.InitLoading(path);
            Scribe.EnterNode("component");
            var discarded = new GuWorldComponent(game);
            discarded.ExposeData();
        }
        finally
        {
            Scribe.ForceStop();
            File.Delete(path);
        }
        var (world, registry) = FillComponents(game);
        registry.LoadedGame();
        world.LoadedGame();
        Check(!world.CanSaveCultivators,
            "Saved Project GU data that fails to load is not mistaken for absent data: saving stays blocked");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Save compatibility check failed: " + description);
        Console.WriteLine("PASS: " + description);
    }
}
