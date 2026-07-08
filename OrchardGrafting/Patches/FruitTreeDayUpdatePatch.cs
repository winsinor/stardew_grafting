using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using OrchardGrafting.Branches;
using StardewValley;
using StardewValley.GameData.FruitTrees;
using StardewValley.TerrainFeatures;

namespace OrchardGrafting.Patches;

/// <summary>Replaces vanilla single-variety daily fruit growth with per-branch growth,
/// and ticks pruned-branch regrowth.</summary>
internal static class FruitTreeDayUpdatePatch
{
    /// <summary>Cached reverse lookup: qualified fruit item id → seasons its parent tree grows in.</summary>
    private static Dictionary<string, List<Season>>? FruitSeasonCache;

    public static void Apply(Harmony harmony)
    {
        harmony.Patch(
            original: AccessTools.Method(typeof(FruitTree), nameof(FruitTree.dayUpdate)),
            prefix: new HarmonyMethod(typeof(FruitTreeDayUpdatePatch), nameof(Before_DayUpdate)),
            postfix: new HarmonyMethod(typeof(FruitTreeDayUpdatePatch), nameof(After_DayUpdate))
        );
    }

    /// <summary>Invalidate the season cache (call when Data/FruitTrees changes).</summary>
    public static void InvalidateCache()
    {
        FruitSeasonCache = null;
    }

    private static void Before_DayUpdate(FruitTree __instance, out int __state)
    {
        // remember how many fruit the tree held so the postfix can undo vanilla's addition
        __state = __instance.fruit.Count;
    }

    private static void After_DayUpdate(FruitTree __instance, int __state)
    {
        try
        {
            HandleDayUpdate(__instance, fruitCountBefore: __state);
        }
        catch (Exception ex)
        {
            ModEntry.StaticMonitor?.Log($"Failed in {nameof(FruitTreeDayUpdatePatch)}: {ex}", StardewModdingAPI.LogLevel.Error);
        }
    }

    private static void HandleDayUpdate(FruitTree tree, int fruitCountBefore)
    {
        if (tree.growthStage.Value < FruitTree.treeStage)
            return;

        int today = Game1.Date.TotalDays;
        TreeGraftData data = GraftDataStore.GetOrCreate(tree);
        bool dirty = false;

        // tick regrowth: a pruned branch returns as the tree's native variety
        foreach (FruitBranch branch in data.Branches)
        {
            if (branch.IsRegrowing && today >= branch.RegrowOnDay)
            {
                branch.FruitItemId = GraftDataStore.GetNativeFruitId(tree);
                branch.IsNative = true;
                branch.RegrowOnDay = null;
                branch.PrunedOnDay = null;
                dirty = true;
            }
        }

        // undo vanilla's daily fruit (it only knows the tree's own variety and a cap of 3);
        // we re-roll growth below under branch rules
        while (tree.fruit.Count > fruitCountBefore)
            tree.fruit.RemoveAt(tree.fruit.Count - 1);

        // drop fruit over the storage cap (e.g. cap shrank after a new variety was grafted)
        while (tree.fruit.Count > data.StorageCap)
            tree.fruit.RemoveAt(tree.fruit.Count - 1);

        // grow one fruit on a random eligible branch
        if (CanGrowFruitToday(tree, data))
        {
            FruitBranch? branch = PickGrowingBranch(tree, data);
            if (branch is not null)
            {
                Item fruit = ItemRegistry.Create(branch.FruitItemId);
                tree.fruit.Add(fruit);
            }
        }

        if (dirty)
            GraftDataStore.Save(tree, data);
    }

    private static bool CanGrowFruitToday(FruitTree tree, TreeGraftData data)
    {
        return tree.fruit.Count < data.StorageCap
            && !tree.stump.Value
            && tree.struckByLightningCountdown.Value <= 0;
    }

    /// <summary>Pick a random active branch whose variety is in season here. Branch count acts
    /// as natural weighting: more branches of a variety mean it grows more often.</summary>
    private static FruitBranch? PickGrowingBranch(FruitTree tree, TreeGraftData data)
    {
        bool ignoreSeasons = tree.IgnoresSeasonsHere();
        Season season = tree.Location?.GetSeason() ?? Game1.season;

        List<FruitBranch> eligible = data.ActiveBranches
            .Where(b => ignoreSeasons || IsFruitInSeason(b.FruitItemId, season))
            .ToList();

        if (eligible.Count == 0)
            return null;
        return eligible[Game1.random.Next(eligible.Count)];
    }

    /// <summary>Whether a fruit's parent tree type grows in the given season.</summary>
    internal static bool IsFruitInSeason(string qualifiedFruitId, Season season)
    {
        FruitSeasonCache ??= BuildFruitSeasonCache();
        return FruitSeasonCache.TryGetValue(qualifiedFruitId, out List<Season>? seasons)
            && seasons.Contains(season);
    }

    private static Dictionary<string, List<Season>> BuildFruitSeasonCache()
    {
        var cache = new Dictionary<string, List<Season>>();
        foreach (FruitTreeData treeData in Game1.fruitTreeData.Values)
        {
            if (treeData.Seasons is null || treeData.Fruit is null)
                continue;
            foreach (FruitTreeFruitData fruitData in treeData.Fruit)
            {
                string? id = fruitData.ItemId;
                if (string.IsNullOrEmpty(id))
                    continue;
                string qualified = ItemRegistry.QualifyItemId(id) ?? id;
                if (!cache.ContainsKey(qualified))
                    cache[qualified] = treeData.Seasons.ToList();
            }
        }
        return cache;
    }
}
