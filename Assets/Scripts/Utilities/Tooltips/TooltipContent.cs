using System.Collections.Generic;

namespace benjohnson
{
    /// <summary>
    /// Everything one tooltip shows: a <see cref="Main"/> card for the hovered thing, then an extra card per keyword it
    /// mentions, in the order they were added. Plain data, filled by an <see cref="ITooltipSource"/> and shown by the
    /// <see cref="TooltipController"/>. Cards are reused between tooltips, so don't keep references to them.
    /// </summary>
    public class TooltipContent
    {
        private readonly List<TooltipCard> extras = new List<TooltipCard>();
        private readonly HashSet<ITooltipKeyword> included = new HashSet<ITooltipKeyword>();
        private int extraCount;

        public TooltipCard Main { get; } = new TooltipCard();

        /// <summary>Number of extra cards after the main one.</summary>
        public int ExtraCount => extraCount;

        public TooltipCard GetExtra(int index) => extras[index];

        /// <summary>Fills the main card from <paramref name="keyword"/>, so it won't also get an extra card.</summary>
        public void SetMain(ITooltipKeyword keyword)
        {
            if (keyword == null) return;

            included.Add(keyword);
            keyword.BuildCard(Main);
        }

        /// <summary>
        /// Adds a card explaining <paramref name="keyword"/>, unless this tooltip already shows it.
        /// Returns whether a card was added.
        /// </summary>
        public bool AddKeyword(ITooltipKeyword keyword)
        {
            if (keyword == null || !included.Add(keyword)) return false;

            keyword.BuildCard(NextExtra());
            return true;
        }

        /// <summary>Adds an empty extra card to fill in directly, for one-off notes that aren't keywords.</summary>
        public TooltipCard AddCard() => NextExtra();

        public void Clear()
        {
            Main.Clear();
            included.Clear();
            extraCount = 0;
        }

        private TooltipCard NextExtra()
        {
            if (extraCount == extras.Count) extras.Add(new TooltipCard());

            TooltipCard card = extras[extraCount++];
            card.Clear();
            return card;
        }
    }
}
