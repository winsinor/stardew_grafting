using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using OrchardGrafting.Branches;
using OrchardGrafting.Items;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace OrchardGrafting.Grafting;

/// <summary>Handles using Shears (and, later, Graft Cuttings) on fruit trees.</summary>
internal static class GraftingHandler
{
    public static void OnButtonPressed(IModHelper helper, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !Context.IsPlayerFree)
            return;
        if (!e.Button.IsActionButton() && !e.Button.IsUseToolButton())
            return;

        Farmer who = Game1.player;
        Item? held = who.CurrentItem;
        if (held is null)
            return;

        FruitTree? tree = GetMatureFruitTreeAt(who.currentLocation, e.Cursor.GrabTile);
        if (tree is null)
            return;

        if (ModItems.IsShears(held))
        {
            helper.Input.Suppress(e.Button);
            UseShearsOnTree(helper, who, tree, goldenShears: ModItems.IsGoldenShears(held));
        }
    }

    private static FruitTree? GetMatureFruitTreeAt(GameLocation location, Vector2 tile)
    {
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature)
            && feature is FruitTree tree
            && tree.growthStage.Value >= FruitTree.treeStage
            && !tree.stump.Value)
        {
            return tree;
        }
        return null;
    }

    private static void UseShearsOnTree(IModHelper helper, Farmer who, FruitTree tree, bool goldenShears)
    {
        // plain shears only know stone fruit rootstock (Granny's technique)
        if (!goldenShears && !ModItems.IsStoneFruit(GraftDataStore.GetNativeFruitId(tree)))
        {
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("message.notStoneFruit"), HUDMessage.error_type));
            return;
        }

        var responses = new List<Response>
        {
            new("prune", helper.Translation.Get("menu.prune")),
            new("cancel", helper.Translation.Get("menu.cancel"))
        };

        who.currentLocation.createQuestionDialogue(
            helper.Translation.Get("menu.title"),
            responses.ToArray(),
            (Farmer _, string answer) =>
            {
                if (answer == "prune")
                    StartPrune(helper, who, tree, goldenShears);
            });
    }

    /// <summary>Show the branch chooser (or prune directly if only one option).</summary>
    private static void StartPrune(IModHelper helper, Farmer who, FruitTree tree, bool goldenShears)
    {
        TreeGraftData data = GraftDataStore.GetOrCreate(tree);

        if (data.ActiveBranches.Count() <= 1)
        {
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("message.lastBranch"), HUDMessage.error_type));
            return;
        }

        // pick which branches this tool may cut
        List<int> prunable = new();
        for (int i = 0; i < data.Branches.Count; i++)
        {
            FruitBranch branch = data.Branches[i];
            if (branch.IsRegrowing)
                continue;
            if (!goldenShears && !ModItems.IsStoneFruit(branch.FruitItemId))
                continue;
            prunable.Add(i);
        }

        if (prunable.Count == 0)
        {
            Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("message.nothingPrunable"), HUDMessage.error_type));
            return;
        }

        // one variety → no need to ask which branch
        if (prunable.Select(i => data.Branches[i].FruitItemId).Distinct().Count() == 1)
        {
            PruneBranch(helper, who, tree, data, prunable[0]);
            return;
        }

        // chooser: one response per distinct variety
        var responses = new List<Response>();
        foreach (int index in prunable.GroupBy(i => data.Branches[i].FruitItemId).Select(g => g.First()))
        {
            string fruitName = ItemRegistry.GetDataOrErrorItem(data.Branches[index].FruitItemId).DisplayName;
            int count = prunable.Count(i => data.Branches[i].FruitItemId == data.Branches[index].FruitItemId);
            responses.Add(new Response($"branch_{index}", helper.Translation.Get("menu.branchOption", new { fruit = fruitName, count })));
        }
        responses.Add(new Response("cancel", helper.Translation.Get("menu.cancel")));

        who.currentLocation.createQuestionDialogue(
            helper.Translation.Get("menu.whichBranch"),
            responses.ToArray(),
            (Farmer _, string answer) =>
            {
                if (answer.StartsWith("branch_") && int.TryParse(answer["branch_".Length..], out int index))
                    PruneBranch(helper, who, tree, GraftDataStore.GetOrCreate(tree), index);
            });
    }

    /// <summary>Cut the branch: it becomes a regrowing stub and the player gets a Graft Cutting.</summary>
    private static void PruneBranch(IModHelper helper, Farmer who, FruitTree tree, TreeGraftData data, int branchIndex)
    {
        if (branchIndex < 0 || branchIndex >= data.Branches.Count)
            return;
        FruitBranch branch = data.Branches[branchIndex];
        if (branch.IsRegrowing || data.ActiveBranches.Count() <= 1)
            return;

        int today = Game1.Date.TotalDays;
        string fruitId = branch.FruitItemId;

        branch.PrunedOnDay = today;
        branch.RegrowOnDay = today + TreeGraftData.RegrowDays;
        GraftDataStore.Save(tree, data);

        // fewer active branches can shrink the cap; shed overflow fruit
        while (tree.fruit.Count > data.StorageCap)
            tree.fruit.RemoveAt(tree.fruit.Count - 1);

        Item cutting = ModItems.CreateCutting(fruitId);
        who.addItemByMenuIfNecessary(cutting);

        tree.shake(tree.Tile, doEvenIfStillShaking: true);
        Game1.playSound("harvest");
        string fruitName = ItemRegistry.GetDataOrErrorItem(fruitId).DisplayName;
        Game1.addHUDMessage(new HUDMessage(helper.Translation.Get("message.pruned", new { fruit = fruitName }), HUDMessage.newQuest_type));
    }
}
