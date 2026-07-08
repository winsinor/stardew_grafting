using System.Collections.Generic;
using System.Linq;

namespace OrchardGrafting.Branches;

/// <summary>Per-tree grafting state, persisted in the tree's modData as JSON.</summary>
public class TreeGraftData
{
    /// <summary>Branches on a freshly matured (or migrated) tree.</summary>
    public const int DefaultBranchCount = 3;

    /// <summary>Hard cap on branches per tree.</summary>
    public const int MaxBranches = 5;

    /// <summary>Days for a pruned branch to grow back.</summary>
    public const int RegrowDays = 28;

    public List<FruitBranch> Branches { get; set; } = new();

    /// <summary>Absolute game day the tree was prepared for grafting (bark cleaned/notched).
    /// A graft only takes on the same day the tree was prepared.</summary>
    public int? PreparedOnDay { get; set; }

    /// <summary>Branches that are fully grown (not regrowing stubs).</summary>
    public IEnumerable<FruitBranch> ActiveBranches => this.Branches.Where(b => !b.IsRegrowing);

    /// <summary>Distinct fruit varieties among active branches.</summary>
    public int DistinctVarietyCount => this.ActiveBranches.Select(b => b.FruitItemId).Distinct().Count();

    /// <summary>How many fruit the tree can hold before it stops producing.
    /// One variety matches vanilla (3); each extra grafted variety costs a slot, floor 1.
    /// This is the grafting tradeoff: diverse trees can't store as much.</summary>
    public int StorageCap
    {
        get
        {
            int distinct = this.DistinctVarietyCount;
            return distinct <= 0 ? 0 : System.Math.Max(1, 4 - distinct);
        }
    }

    public bool IsPreparedOn(int day) => this.PreparedOnDay == day;

    public bool HasRoomForGraft => this.Branches.Count < MaxBranches;

    /// <summary>Seed the default native branches for a tree bearing the given fruit.</summary>
    public static TreeGraftData CreateDefault(string nativeFruitItemId)
    {
        var data = new TreeGraftData();
        for (int i = 0; i < DefaultBranchCount; i++)
        {
            data.Branches.Add(new FruitBranch
            {
                FruitItemId = nativeFruitItemId,
                IsNative = true
            });
        }
        return data;
    }
}
