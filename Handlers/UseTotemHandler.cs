
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Pathoschild.Stardew.FastAnimations.Framework;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using SObject = StardewValley.Object;

namespace Pathoschild.Stardew.FastAnimations.Handlers;

/// <summary>Handles the use-totem animation.</summary>
internal sealed class UseTotemHandler : BaseAnimationHandler
{
    private readonly List<TemporaryAnimatedSprite> TemporarySprites = [];

    public UseTotemHandler(float multiplier)
        : base(multiplier) { }

    public override bool TryApply(int playerAnimationId)
    {
        Farmer player = Game1.player;
        Item? totem = player.CurrentItem;

        if (totem?.Name?.Contains("Totem") is not true || !this.IsUsingTotem(player))
            return false;

        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(totem.QualifiedItemId);
        Rectangle itemSourceRect = data.GetSourceRect();
        Rectangle sprinklesArea = new(0, 10 * 64, 64 * 8, 128);
        string animationsName = Game1.animationsName;

        return this.ApplySkipsWhile(() =>
        {
            player.Update(Game1.currentGameTime, player.currentLocation);

            this.CollectTemporarySprites(
                player,
                data.TextureName,
                itemSourceRect,
                animationsName,
                sprinklesArea
            );

            foreach (TemporaryAnimatedSprite sprite in this.TemporarySprites)
            {
                bool done = sprite.update(Game1.currentGameTime);

                if (done)
                    player.currentLocation.TemporarySprites.Remove(sprite);
            }

            if (totem.QualifiedItemId == "(O)681")
                Game1.updatePause(Game1.currentGameTime);

            return this.IsUsingTotem(player);
        });
    }

    private void CollectTemporarySprites(
        Farmer player,
        string textureName,
        Rectangle itemSourceRect,
        string animationsName,
        Rectangle sprinklesArea
    )
    {
        this.TemporarySprites.Clear();

        foreach (TemporaryAnimatedSprite sprite in player.currentLocation.TemporarySprites)
        {
            bool isItemSprite =
                sprite.textureName == textureName
                && sprite.sourceRect == itemSourceRect;

            bool isSprinklesSprite =
                sprite.textureName == animationsName
                && sprite.sourceRect.Intersects(sprinklesArea);

            bool isRainTotemSprite =
                sprite.initialParentTileIndex == 0;

            if (isItemSprite || isSprinklesSprite || isRainTotemSprite)
                this.TemporarySprites.Add(sprite);
        }
    }

    private bool IsUsingTotem(Farmer player)
    {
        return player.FarmerSprite.currentAnimation is [{ frame: 57, milliseconds: 2000 }, ..];
    }
}
