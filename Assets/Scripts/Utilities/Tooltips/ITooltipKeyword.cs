namespace benjohnson
{
    /// <summary>
    /// Something that explains itself in one card, such as a status or a rules keyword. Added as an extra card when a
    /// tooltip mentions it (<see cref="TooltipContent.AddKeyword"/>), and each keyword appears at most once per tooltip.
    /// Usually a ScriptableObject, so the card shows general rules rather than live values.
    /// </summary>
    public interface ITooltipKeyword
    {
        /// <summary>Fills <paramref name="card"/>, which arrives cleared.</summary>
        void BuildCard(TooltipCard card);
    }
}
