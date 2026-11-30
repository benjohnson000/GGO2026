using UnityEngine;

namespace benjohnson
{
    /// <summary>
    /// The text and icon for one card of a tooltip, shown by a <see cref="TooltipCardView"/>. A tooltip is a main card
    /// for the hovered thing plus extra cards for the keywords it mentions (see <see cref="TooltipContent"/>).
    /// Empty parts are hidden by the view.
    /// </summary>
    public class TooltipCard
    {
        public string Title { get; set; }

        /// <summary>Optional short line under the title, such as "Debuff" or "Red Tile".</summary>
        public string Subtitle { get; set; }

        /// <summary>Main text. TextMesh Pro rich text is allowed.</summary>
        public string Body { get; set; }

        public Sprite Icon { get; set; }
        public Color IconColour { get; set; } = Color.white;

        public void Clear()
        {
            Title = null;
            Subtitle = null;
            Body = null;
            Icon = null;
            IconColour = Color.white;
        }
    }
}
