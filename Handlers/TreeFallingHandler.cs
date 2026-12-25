
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Pathoschild.Stardew.Common;
using Pathoschild.Stardew.FastAnimations.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace Pathoschild.Stardew.FastAnimations.Handlers;

/// <summary>Handles the falling-tree animation.</summary>
internal sealed class TreeFallingHandler : BaseAnimationHandler
{
    private Dictionary<Vector2, TerrainFeature> Trees = [];

    private readonly List<KeyValuePair<Vector2, TerrainFeature>> FallingTrees = [];

    private int TicksUntilNextScan;

    private const int ScanIntervalTicks = 4;

    public TreeFallingHandler(float multiplier)
        : base(multiplier)
    {
        if (Context.IsWorldReady)
            this.UpdateTreeCache(Game1.currentLocation);
    }

    public override void OnNewLocation(GameLocation location)
    {
        this.UpdateTreeCache(location);
    }

    public override bool TryApply(int playerAnimationId)
    {
        if (!Context.IsWorldReady)
            return false;

        if (this.TicksUntilNextScan <= 0)
        {
            this.RefreshFallingTrees();
            this.TicksUntilNextScan = ScanIntervalTicks - 1;
        }
        else
        {
            this.TicksUntilNextScan--;
        }

        if (this.FallingTrees.Count == 0)
            return false;

        Rectangle visibleTiles = TileHelper.GetVisibleArea();
        GameTime gameTime = Game1.currentGameTime;
        bool applied = false;

        for (int i = this.FallingTrees.Count - 1; i >= 0; i--)
        {
            KeyValuePair<Vector2, TerrainFeature> pair = this.FallingTrees[i];
            TerrainFeature tree = pair.Value;

            if (tree.Location is null || !this.IsFalling(tree))
            {
                this.FallingTrees.RemoveAt(i);
                continue;
            }

            if (!visibleTiles.Contains((int)pair.Key.X, (int)pair.Key.Y))
                continue;

            applied |= this.ApplySkipsWhile(() =>
            {
                tree.tickUpdate(gameTime);
                return tree.Location is not null;
            });

            if (tree.Location is null || !this.IsFalling(tree))
                this.FallingTrees.RemoveAt(i);
        }

        return applied;
    }

    private void UpdateTreeCache(GameLocation location)
    {
        this.Trees =
            (
                from pair in location.terrainFeatures.FieldDict
                let tree = pair.Value.Value as Tree
                let fruitTree = pair.Value.Value as FruitTree
                where
                    (
                        tree != null
                        && !tree.stump.Value
                        && tree.growthStage.Value > Tree.bushStage
                    )
                    || (
                        fruitTree != null
                        && !fruitTree.stump.Value
                        && fruitTree.growthStage.Value > FruitTree.bushStage
                    )
                select pair
            )
            .ToDictionary(p => p.Key, p => p.Value.Value);

        this.FallingTrees.Clear();
        this.TicksUntilNextScan = 0;
    }

    private void RefreshFallingTrees()
    {
        this.FallingTrees.Clear();

        Rectangle visibleTiles = TileHelper.GetVisibleArea();

        foreach (KeyValuePair<Vector2, TerrainFeature> pair in this.Trees)
        {
            if (
                visibleTiles.Contains((int)pair.Key.X, (int)pair.Key.Y)
                && this.IsFalling(pair.Value)
                && pair.Value.Location is not null
            )
            {
                this.FallingTrees.Add(pair);
            }
        }
    }

    private bool IsFalling(TerrainFeature feature)
    {
        return feature switch
        {
            Tree tree => tree.falling.Value,
            FruitTree tree => tree.falling.Value,
            _ => false
        };
    }
}
