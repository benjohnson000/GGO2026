using System.Collections.Generic;
using benjohnson;

namespace ggo2026
{
    /// <summary>
    /// A tile's tooltip: its name, colour and one generated line per effect (see <see cref="TileEffect.Describe"/>),
    /// with a keyword card for each status its effects mention. Numbers are live when given a fight.
    /// Plain C#, so the board, the deck screen and rewards can all show tiles the same way.
    /// </summary>
    public class TileTooltipSource : ITooltipSource
    {
        private readonly TileDataSO data;
        private readonly TileColour colour;
        private readonly bool isCombo;
        private readonly Combat combat;

        /// <param name="combat">The fight, for live numbers, or null to show base numbers.</param>
        public TileTooltipSource(Tile tile, Combat combat)
            : this(tile.Data, tile.Colour, tile.IsCombo, combat)
        {
        }

        /// <param name="combat">The fight, for live numbers, or null to show base numbers.</param>
        public TileTooltipSource(TileDataSO data, Combat combat)
            : this(data, data != null ? data.Colour : TileColour.None, false, combat)
        {
        }

        private TileTooltipSource(TileDataSO data, TileColour colour, bool isCombo, Combat combat)
        {
            this.data = data;
            this.colour = colour;
            this.isCombo = isCombo;
            this.combat = combat;
        }

        public void BuildTooltip(TooltipContent content)
        {
            string colourName = TileColourUtils.IsMatchable(colour) ? colour.ToString() : "Colourless";
            TooltipCard main = content.Main;
            if (data == null)
            {
                // A fallback filler: no name, no effects.
                main.Title = $"{colourName} Tile";
                return;
            }

            main.Title = data.DisplayName;
            main.Subtitle = isCombo ? $"{colourName} Combo Tile" : $"{colourName} Tile";

            TooltipController controller = TooltipController.instance;
            EffectDescriber describer = new EffectDescriber(content, combat, colour, controller != null ? controller.Settings : null);

            IReadOnlyList<TileEffect> effects = data.Effects;
            for (int i = 0; i < effects.Count; i++)
            {
                // Entries added in the inspector with no type picked are null.
                if (effects[i] != null) effects[i].Describe(describer);
            }
            main.Body = describer.Text;
        }
    }
}
