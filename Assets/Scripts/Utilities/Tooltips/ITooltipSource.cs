namespace benjohnson
{
    /// <summary>
    /// Something the player can hover to see a tooltip: a status icon, a tile, a charm. Usually the view component on the
    /// hovered object, so it can include live values (current stacks, damage after modifiers).
    /// A <see cref="TooltipTrigger"/> on the same object finds it automatically.
    /// </summary>
    public interface ITooltipSource
    {
        /// <summary>
        /// Fills <paramref name="content"/>, which arrives cleared. Called each time the tooltip opens, so the text is
        /// always current. Fill <see cref="TooltipContent.Main"/> (or call <see cref="TooltipContent.SetMain"/>) and
        /// add a card for each keyword mentioned with <see cref="TooltipContent.AddKeyword"/>.
        /// </summary>
        void BuildTooltip(TooltipContent content);
    }
}
