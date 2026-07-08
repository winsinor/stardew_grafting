using HarmonyLib;
using OrchardGrafting.Content;
using OrchardGrafting.Grafting;
using OrchardGrafting.Patches;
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

        var harmony = new Harmony(this.ModManifest.UniqueID);
        FruitTreeDayUpdatePatch.Apply(harmony);

        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.Content.AssetsInvalidated += this.OnAssetsInvalidated;
        helper.Events.Content.AssetRequested += (_, e) => ContentEvents.OnAssetRequested(helper, e);
        helper.Events.Input.ButtonPressed += (_, e) => GraftingHandler.OnButtonPressed(helper, e);
    }

    private void OnAssetsInvalidated(object? sender, AssetsInvalidatedEventArgs e)
    {
        foreach (IAssetName name in e.Names)
        {
            if (name.IsEquivalentTo("Data/FruitTrees"))
                FruitTreeDayUpdatePatch.InvalidateCache();
        }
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
