using Microsoft.Xna.Framework.Graphics;
using OrchardGrafting.Items;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Objects;

namespace OrchardGrafting.Content;

/// <summary>Registers the mod's custom items and textures via content asset edits.</summary>
internal static class ContentEvents
{
    public static void OnAssetRequested(IModHelper helper, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(ModItems.ItemTextureAsset))
        {
            e.LoadFromModFile<Texture2D>("assets/items.png", AssetLoadPriority.Exclusive);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset =>
            {
                var objects = asset.AsDictionary<string, ObjectData>().Data;

                objects[ModItems.ShearsId] = new ObjectData
                {
                    Name = "Grafting Shears",
                    DisplayName = helper.Translation.Get("item.shears.name"),
                    Description = helper.Translation.Get("item.shears.description"),
                    Type = "Basic",
                    Category = StardewValley.Object.toolCategory,
                    Price = 500,
                    Texture = ModItems.ItemTextureAsset,
                    SpriteIndex = 0,
                    ExcludeFromShippingCollection = true
                };

                objects[ModItems.GoldenShearsId] = new ObjectData
                {
                    Name = "Golden Shears",
                    DisplayName = helper.Translation.Get("item.goldenShears.name"),
                    Description = helper.Translation.Get("item.goldenShears.description"),
                    Type = "Basic",
                    Category = StardewValley.Object.toolCategory,
                    Price = 5000,
                    Texture = ModItems.ItemTextureAsset,
                    SpriteIndex = 1,
                    ExcludeFromShippingCollection = true
                };

                objects[ModItems.GraftCuttingId] = new ObjectData
                {
                    Name = "Graft Cutting",
                    DisplayName = helper.Translation.Get("item.graftCutting.name"),
                    Description = helper.Translation.Get("item.graftCutting.description"),
                    Type = "Basic",
                    Category = StardewValley.Object.SeedsCategory,
                    Price = 100,
                    Texture = ModItems.ItemTextureAsset,
                    SpriteIndex = 2,
                    ExcludeFromShippingCollection = true
                };
            });
        }
    }
}
