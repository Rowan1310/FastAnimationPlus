
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Pathoschild.Stardew.Common;
using Pathoschild.Stardew.Common.Integrations.GenericModConfigMenu;
using Pathoschild.Stardew.FastAnimations.Framework;
using Pathoschild.Stardew.FastAnimations.Handlers;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace Pathoschild.Stardew.FastAnimations;

/// <summary>The mod entry point.</summary>
internal class ModEntry : Mod
{
    private const int MessageId = 918718254;

    private ModConfig Config = null!;

    private IAnimationHandler[] Handlers = null!;

    private IAnimationHandlerWithObjectList[] HandlersWithObjectList = null!;

    private readonly PerScreen<bool> ModPaused = new();

    public override void Entry(IModHelper helper)
    {
        I18n.Init(helper.Translation);
        CommonHelper.RemoveObsoleteFiles(this, "FastAnimations.pdb");

        this.Config = helper.ReadConfig<ModConfig>();
        this.UpdateConfig();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
        helper.Events.Player.Warped += this.OnWarped;
        helper.Events.World.ObjectListChanged += this.OnObjectListChanged;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.AddGenericModConfigMenu(
            new GenericModConfigMenuIntegrationForFastAnimations(
                isModPaused: () => this.ModPaused.Value,
                setModPaused: this.SetModPausedWithNotification
            ),
            get: () => this.Config,
            set: config => this.Config = config,
            onSaved: this.UpdateConfig
        );
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        foreach (IAnimationHandler handler in this.Handlers)
            handler.OnNewLocation(Game1.currentLocation);
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.eventUp || this.Handlers.Length == 0 || !e.IsLocalPlayer)
            return;

        foreach (IAnimationHandler handler in this.Handlers)
            handler.OnNewLocation(e.NewLocation);
    }

    private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
    {
        if (!e.IsCurrentLocation || this.HandlersWithObjectList.Length == 0)
            return;

        foreach (IAnimationHandlerWithObjectList handler in this.HandlersWithObjectList)
            handler.OnObjectListChanged(e);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.Handlers.Length == 0 || this.ModPaused.Value)
            return;

        int playerAnimationId = Game1.player.FarmerSprite.currentSingleAnimation;

        foreach (IAnimationHandler handler in this.Handlers)
        {
            if (handler.TryApply(playerAnimationId))
                break;
        }
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (this.Config.PauseModKey.JustPressed())
            this.SetModPausedWithNotification(!this.ModPaused.Value);
    }

    [MemberNotNull(nameof(ModEntry.Handlers))]
    private void UpdateConfig()
    {
        this.Handlers = this.GetHandlers(this.Config).ToArray();
        this.HandlersWithObjectList = this.Handlers.OfType<IAnimationHandlerWithObjectList>().ToArray();

        GameLocation location = Game1.currentLocation;

        if (location != null)
        {
            foreach (IAnimationHandler handler in this.Handlers)
                handler.OnNewLocation(location);
        }
    }

    private void SetModPausedWithNotification(bool paused)
    {
        if (this.ModPaused.Value == paused)
            return;

        this.ModPaused.Value = paused;

        string keybind = this.Config.PauseModKey.ToString();

        string message = paused
            ? I18n.ModPaused(keybind: keybind)
            : I18n.ModUnpaused(keybind: keybind);

        Game1.hudMessages.RemoveAll(p => p.number == ModEntry.MessageId);

        CommonHelper.ShowInfoMessage(
            message,
            duration: 1000,
            number: ModEntry.MessageId
        );
    }

    private IEnumerable<IAnimationHandler> GetHandlers(ModConfig config)
    {
        // player animations
        if (config.EatAndDrinkSpeed > 1 || config.DisableEatAndDrinkConfirmation)
            yield return new EatingHandler(config.EatAndDrinkSpeed, config.DisableEatAndDrinkConfirmation);
        if (config.FishingSpeed > 1)
            yield return new FishingHandler(config.FishingSpeed);
        if (config.HarvestSpeed > 1)
            yield return new HarvestHandler(config.HarvestSpeed);
        if (config.HoldUpItemSpeed > 1)
            yield return new HoldUpItemHandler(config.HoldUpItemSpeed);
        if (config.HorseFluteSpeed > 1)
            yield return new HorseFluteHandler(config.HorseFluteSpeed);
        if (config.MilkSpeed > 1)
            yield return new MilkingHandler(config.MilkSpeed);
        if (config.MountOrDismountSpeed > 1)
            yield return new MountHorseHandler(config.MountOrDismountSpeed);
        if (config.ReadBookSpeed > 1)
            yield return new ReadBookHandler(config.ReadBookSpeed);
        if (config.ShearSpeed > 1)
            yield return new ShearingHandler(config.ShearSpeed);
        if (config.ToolSwingSpeed > 1)
            yield return new ToolSwingHandler(config.ToolSwingSpeed);
        if (config.UseSlingshotSpeed > 1)
            yield return new SlingshotHandler(config.UseSlingshotSpeed);
        if (config.UseTotemSpeed > 1)
            yield return new UseTotemHandler(config.UseTotemSpeed);
        if (config.WeaponSwingSpeed > 1)
            yield return new WeaponSwingHandler(config.WeaponSwingSpeed);

        // world animations
        if (config.BreakGeodeSpeed > 1)
            yield return new BreakingGeodeHandler(config.BreakGeodeSpeed);
        if (config.CasinoSlotsSpeed > 1)
            yield return new CasinoSlotsHandler(config.CasinoSlotsSpeed);
        if (config.CraneGameSpeed > 1)
            yield return new CraneGameHandler(config.CraneGameSpeed);
        if (config.Experimental_EventSpeed > 1)
            yield return new EventHandler(config.Experimental_EventSpeed);
        if (config.FadeSpeed > 1)
            yield return new FadeHandler(config.FadeSpeed);
        if (config.FishingTextSpeed > 1)
            yield return new FishingTextHandler(config.FishingTextSpeed, this.Helper.Reflection);
        if (config.FishingTreasureSpeed > 1)
            yield return new FishingTreasureHandler(config.FishingTreasureSpeed);
        if (config.ForgeSpeed > 1)
            yield return new ForgeHandler(config.ForgeSpeed);
        if (config.OpenChestSpeed > 1)
            yield return new OpenChestHandler(config.OpenChestSpeed);
        if (config.OpenDialogueBoxSpeed > 1)
            yield return new OpenDialogueBoxHandler(config.OpenDialogueBoxSpeed);
        if (config.PamBusSpeed > 1)
            yield return new PamBusHandler(config.PamBusSpeed);
        if (config.ParrotExpressSpeed > 1)
            yield return new ParrotExpressHandler(config.ParrotExpressSpeed);
        if (config.PrizeTicketMachineSpeed > 1)
            yield return new PrizeTicketMachineHandler(config.PrizeTicketMachineSpeed, this.Helper.Reflection);
        if (config.TailorSpeed > 1)
            yield return new TailoringHandler(config.TailorSpeed);
        if (config.TreeFallSpeed > 1)
            yield return new TreeFallingHandler(config.TreeFallSpeed);
        if (config.WheelSpinSpeed > 1)
            yield return new WheelSpinHandler(config.WheelSpinSpeed);

        // UI animations
        if (config.DialogueTypeSpeed > 1)
            yield return new DialogueTypingHandler(config.DialogueTypeSpeed);
        if (config.ShippingMenuTransitionSpeed > 1)
            yield return new ShippingMenuHandler(config.ShippingMenuTransitionSpeed, this.Helper.Reflection);
        if (config.TitleMenuTransitionSpeed > 1)
            yield return new TitleMenuHandler(config.TitleMenuTransitionSpeed);
        if (config.LoadGameBlinkSpeed > 1)
            yield return new LoadGameMenuHandler(config.LoadGameBlinkSpeed);
    }
}
