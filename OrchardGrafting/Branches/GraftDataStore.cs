using System.Linq;
using System.Text.Json;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace OrchardGrafting.Branches;

/// <summary>Reads/writes <see cref="TreeGraftData"/> on a fruit tree's modData.</summary>
public static class GraftDataStore
{
    /// <summary>modData key holding the JSON-serialized branch state.</summary>
    public const string ModDataKey = "winsinor.OrchardGrafting/Branches";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Get the tree's graft data, seeding default native branches the first
    /// time a mature tree is seen (migration path for existing saves).</summary>
    public static TreeGraftData GetOrCreate(FruitTree tree)
    {
        if (tree.modData.TryGetValue(ModDataKey, out string? raw) && !string.IsNullOrEmpty(raw))
        {
            try
            {
                TreeGraftData? parsed = JsonSerializer.Deserialize<TreeGraftData>(raw, SerializerOptions);
                if (parsed is not null && parsed.Branches.Count > 0)
                    return parsed;
            }
            catch (JsonException)
            {
                // corrupted entry — fall through and reseed defaults
            }
        }

        var data = TreeGraftData.CreateDefault(GetNativeFruitId(tree));
        Save(tree, data);
        return data;
    }

    /// <summary>Get existing graft data without seeding defaults. Null if the tree has none yet.</summary>
    public static TreeGraftData? GetExisting(FruitTree tree)
    {
        if (!tree.modData.TryGetValue(ModDataKey, out string? raw) || string.IsNullOrEmpty(raw))
            return null;
        try
        {
            return JsonSerializer.Deserialize<TreeGraftData>(raw, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static void Save(FruitTree tree, TreeGraftData data)
    {
        tree.modData[ModDataKey] = JsonSerializer.Serialize(data, SerializerOptions);
    }

    /// <summary>Resolve the qualified item id of the fruit this tree bears natively.
    /// Uses the first fruit entry in the tree's Data/FruitTrees definition.</summary>
    public static string GetNativeFruitId(FruitTree tree)
    {
        var data = tree.GetData();
        string? itemId = data?.Fruit?.FirstOrDefault()?.ItemId;
        if (string.IsNullOrEmpty(itemId))
            return "(O)638"; // cherry as a safe fallback; should never happen for valid trees
        return ItemRegistry.QualifyItemId(itemId) ?? itemId;
    }
}
