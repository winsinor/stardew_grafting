using System.Collections.Generic;
using StardewValley;

namespace OrchardGrafting.Items;

/// <summary>Item ids and helpers for the mod's custom items. All three are plain
/// Data/Objects entries (custom Tool subclasses would break the save serializer).</summary>
public static class ModItems
{
    public const string ShearsId = "winsinor.OrchardGrafting_Shears";
    public const string GoldenShearsId = "winsinor.OrchardGrafting_GoldenShears";
    public const string GraftCuttingId = "winsinor.OrchardGrafting_GraftCutting";

    public const string QualifiedShearsId = "(O)" + ShearsId;
    public const string QualifiedGoldenShearsId = "(O)" + GoldenShearsId;
    public const string QualifiedGraftCuttingId = "(O)" + GraftCuttingId;

    /// <summary>modData key on a Graft Cutting holding the qualified fruit id it carries.</summary>
    public const string CuttingFruitKey = "winsinor.OrchardGrafting/CuttingFruit";

    /// <summary>Asset name of the mod's item sprite sheet.</summary>
    public const string ItemTextureAsset = "Mods/winsinor.OrchardGrafting/Items";

    /// <summary>Qualified fruit ids of stone fruit — all plain Shears can work with.
    /// Cherry, Apricot, Peach: the classic Prunus set Granny knew how to graft.</summary>
    public static readonly HashSet<string> StoneFruitIds = new()
    {
        "(O)638", // Cherry
        "(O)634", // Apricot
        "(O)636", // Peach
    };

    public static bool IsStoneFruit(string qualifiedFruitId) => StoneFruitIds.Contains(qualifiedFruitId);

    public static bool IsShears(Item? item) => item?.QualifiedItemId is QualifiedShearsId or QualifiedGoldenShearsId;

    public static bool IsGoldenShears(Item? item) => item?.QualifiedItemId == QualifiedGoldenShearsId;

    public static bool IsGraftCutting(Item? item) => item?.QualifiedItemId == QualifiedGraftCuttingId;

    /// <summary>Create a Graft Cutting carrying the given fruit variety.</summary>
    public static Item CreateCutting(string qualifiedFruitId)
    {
        Item cutting = ItemRegistry.Create(QualifiedGraftCuttingId);
        cutting.modData[CuttingFruitKey] = qualifiedFruitId;
        return cutting;
    }

    /// <summary>The fruit variety a Graft Cutting carries, or null if missing/invalid.</summary>
    public static string? GetCuttingFruit(Item cutting)
    {
        return cutting.modData.TryGetValue(CuttingFruitKey, out string? id) && !string.IsNullOrEmpty(id)
            ? id
            : null;
    }
}
