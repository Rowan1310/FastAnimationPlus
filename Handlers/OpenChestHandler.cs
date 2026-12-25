
using System.Collections.Generic;
using System.Linq;
using Pathoschild.Stardew.FastAnimations.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;

namespace Pathoschild.Stardew.FastAnimations.Handlers;

/// <summary>Handles the chest-open animation.</summary>
internal sealed class OpenChestHandler : BaseAnimationHandler, IAnimationHandlerWithObjectList
{
    private readonly List<Chest> Chests = [];
    private Chest? OpeningChest;
    private int TicksUntilNextScan;

    private const int ScanIntervalTicks = 4;

    public OpenChestHandler(float multiplier)
        : base(multiplier)
    {
        if (Context.IsWorldReady)
            this.UpdateChestCache(Game1.currentLocation);
    }

    public override bool TryApply(int playerAnimationId)
    {
        if (this.OpeningChest is not null && !this.IsOpening(this.OpeningChest))
        {
            this.OpeningChest = null;
            this.TicksUntilNextScan = 0;
        }

        if (this.OpeningChest is null)
        {
            if (this.TicksUntilNextScan > 0)
            {
                this.TicksUntilNextScan--;
                return false;
            }

            this.OpeningChest = this.GetOpeningChest();
            this.TicksUntilNextScan = ScanIntervalTicks - 1;
        }

        Chest? chest = this.OpeningChest;

        return
            chest is not null
            && this.ApplySkipsWhile(() =>
            {
                chest.updateWhenCurrentLocation(Game1.currentGameTime);
                return this.IsOpening(chest);
            });
    }

    public override void OnNewLocation(GameLocation location)
    {
        this.UpdateChestCache(location);
    }

    public void OnObjectListChanged(ObjectListChangedEventArgs e)
    {
        this.UpdateChestCache(e.Location);
    }

    private Chest? GetOpeningChest()
    {
        foreach (Chest chest in this.Chests)
        {
            if (this.IsOpening(chest))
                return chest;
        }

        return null;
    }

    private bool IsOpening(Chest? chest)
    {
        return chest?.frameCounter.Value > 0;
    }

    private void UpdateChestCache(GameLocation location)
    {
        this.Chests.Clear();
        this.Chests.AddRange(
            location.objects.Values.OfType<Chest>()
        );

        this.OpeningChest = null;
        this.TicksUntilNextScan = 0;
    }
}
