using System;
using System.Collections.Generic;

namespace ggo2026
{
    /// <summary>
    /// A screen that offers several tile bundles and lets the player pick one (the pick-3 screen). Implement this on
    /// its MonoBehaviour and assign it to the <see cref="RewardScreen"/>'s Tile Choice Screen field.
    /// </summary>
    public interface ITileChoicePresenter
    {
        /// <summary>
        /// Shows <paramref name="options"/>. Calls <paramref name="onPicked"/> once with the chosen offer and where its
        /// tiles were on screen, or with null if the player closes the screen without picking (the reward then stays
        /// in the list).
        /// </summary>
        void Show(IReadOnlyList<TileRewardOffer> options, Action<TileChoicePick> onPicked);

        /// <summary>Closes the screen if it is open, without calling back.</summary>
        void Hide();
    }
}
