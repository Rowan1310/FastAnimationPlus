using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Minigames;
using Pathoschild.Stardew.FastAnimations.Framework;

namespace Pathoschild.Stardew.FastAnimations.Handlers;

/// <summary>Handles animation speeding for the Crane Game minigame.</summary>
internal class CraneGameHandler : BaseAnimationHandler
{
    /*********
    ** Public methods
    *********/
    /// <summary>Construct an instance.</summary>
    /// <param name="multiplier">The animation speed multiplier to apply.</param>
    public CraneGameHandler(float multiplier)
        : base(multiplier) { }

    /// <inheritdoc />
    public override bool TryApply(int playerAnimationId)
    {
        if (this.Multiplier <= 1 || Game1.currentMinigame is not CraneGame craneGame)
            return false;

        GameTime gameTime = Game1.currentGameTime;
        if (gameTime is null)
            return false;

        return this.ApplySkipsWhile(() =>
        {
            // Hentikan skip lebih awal jika minigame sudah selesai/ditutup
            if (Game1.currentMinigame is not CraneGame activeCraneGame || !ReferenceEquals(activeCraneGame, craneGame))
                return false;

            return !activeCraneGame.tick(gameTime);
        });
    }
}
