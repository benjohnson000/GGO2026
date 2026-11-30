using System.Text;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Collects the text of a tooltip as each effect adds its line (<see cref="TileEffect.Describe"/>,
    /// <see cref="IntentActionSO.DescribeTooltip"/>), and the keyword cards they mention. Effects read
    /// <see cref="Combat"/> to show live numbers (after Strength, Weak and so on) and format them with
    /// <see cref="Number"/>; outside a fight it is null and base numbers are shown.
    /// </summary>
    public class EffectDescriber
    {
        private readonly StringBuilder text = new StringBuilder();
        private readonly TooltipContent content;
        private readonly Combatant owner;
        private readonly string increasedColour;
        private readonly string decreasedColour;

        /// <summary>The fight, or null outside one (e.g. in the deck screen).</summary>
        public Combat Combat { get; }

        /// <summary>The side doing the effect: the player for tiles, the enemy for intents. Null outside a fight.</summary>
        public Combatant Owner => Combat == null ? null : owner ?? Combat.Player;

        /// <summary>The other side, or null outside a fight.</summary>
        public Combatant Opponent => Combat?.GetOpponent(Owner);

        /// <summary>The colour of the tile being described, for colour-tagged damage; None for intents.</summary>
        public TileColour Colour { get; }

        /// <summary>The tooltip's text so far, one line per effect.</summary>
        public string Text => text.ToString();

        /// <param name="settings">Colours for changed numbers. Null shows them uncoloured.</param>
        /// <param name="owner">Who does the effects. Null is the player, as for tiles.</param>
        public EffectDescriber(TooltipContent content, Combat combat, TileColour colour, TooltipSettingsSO settings, Combatant owner = null)
        {
            this.content = content;
            this.owner = owner;
            Combat = combat;
            Colour = colour;
            if (settings == null) return;

            increasedColour = ColorUtility.ToHtmlStringRGB(settings.IncreasedColour);
            decreasedColour = ColorUtility.ToHtmlStringRGB(settings.DecreasedColour);
        }

        /// <summary>Adds one line of text. TextMesh Pro rich text is allowed.</summary>
        public void AddLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return;

            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }

        /// <summary>Adds a card explaining <paramref name="keyword"/> (e.g. a status), once per tooltip.</summary>
        public void AddKeyword(ITooltipKeyword keyword)
        {
            content.AddKeyword(keyword);
        }

        /// <summary><paramref name="live"/> as text, coloured when modifiers raised or lowered it from <paramref name="baseValue"/>.</summary>
        public string Number(int baseValue, int live)
        {
            if (live == baseValue || increasedColour == null) return live.ToString();
            return $"<color=#{(live > baseValue ? increasedColour : decreasedColour)}>{live}</color>";
        }
    }
}
