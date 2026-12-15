using System;

namespace FluffyClimbers.Gameplay
{
    /// <summary>
    /// Hook point for the core UI toolkit (UiKit, ShopKit, Purchases): what it needs from the game without knowing the game.
    /// Hook: <see cref="PlaySfx"/> plays one cue; the game (or a test, or another game) installs it, normally through CoreHooks.Install.
    /// Null = silent. <see cref="Play"/> is the null-safe call the toolkit uses (no allocation: the delegate is built once at install).
    /// </summary>
    public static class UiHooks
    {
        /// <summary>The sound player. Installed by the game; null means no sound.</summary>
        public static Action<Sfx> PlaySfx;

        /// <summary>Plays <paramref name="id"/> through <see cref="PlaySfx"/> when one is installed.</summary>
        public static void Play(Sfx id)
        {
            Action<Sfx> h = PlaySfx;
            if (h != null) h(id);
        }
    }
}
