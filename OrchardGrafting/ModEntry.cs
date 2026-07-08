using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace OrchardGrafting;

/// <summary>Mod entry point. Wires SMAPI events and Harmony patches.</summary>
public class ModEntry : Mod
{
    /// <summary>Static access for Harmony patches and helpers.</summary>
    internal static IMonitor? StaticMonitor { get; private set; }
    internal static IModHelper? StaticHelper { get; private set; }

    public override void Entry(IModHelper helper)
    {
        StaticMonitor = this.Monitor;
        StaticHelper = helper;

        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;

        // Part 2 will register the Harmony fruit-growth patch here.
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        // Branch data is seeded lazily per-tree via GraftDataStore.GetOrCreate,
        // so no bulk migration is needed on load.
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        // Part 2: regrowth ticking + branch growth happen in the FruitTree.dayUpdate patch.
        // Part 5: Granny/Evelyn mail checks will run here.
    }
}
