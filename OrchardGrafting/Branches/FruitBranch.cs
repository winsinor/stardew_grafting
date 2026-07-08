namespace OrchardGrafting.Branches;

/// <summary>One branch on a fruit tree. A tree starts with three native branches
/// and can carry up to five via grafting.</summary>
public class FruitBranch
{
    /// <summary>Qualified item id of the fruit this branch bears (e.g. "(O)638" for Cherry).</summary>
    public string FruitItemId { get; set; } = "";

    /// <summary>True if this branch bears the tree's own variety (rootstock regrows as native).</summary>
    public bool IsNative { get; set; } = true;

    /// <summary>Absolute game day (Game1.Date.TotalDays) when a pruned branch finishes regrowing.
    /// Null when the branch is fully grown.</summary>
    public int? RegrowOnDay { get; set; }

    /// <summary>Absolute game day the branch was pruned. Used to derive the cosmetic
    /// regrowth stage (advances every 14 days). Null when not regrowing.</summary>
    public int? PrunedOnDay { get; set; }

    /// <summary>Whether the branch is currently a stub growing back.</summary>
    public bool IsRegrowing => this.RegrowOnDay is not null;

    /// <summary>Cosmetic regrowth stage: 0 = fresh stub, 1 = after 14 days, 2 = fully regrown (unused; branch resets).</summary>
    public int GetRegrowthStage(int today)
    {
        if (this.PrunedOnDay is not int pruned)
            return 0;
        return (today - pruned) / 14;
    }
}
