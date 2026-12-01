namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="MetallicizeStatusSO"/>.</summary>
    public class MetallicizeStatus : StatusEffect
    {
        public override void OnTurnEnded(Combat combat, Combatant combatant)
        {
            if (combatant != Owner || Stacks <= 0) return;

            // Like Plated Armor (and Slay the Spire), Dexterity and Frail don't change it.
            combat.Enqueue(new GainBlockAction(Owner, Stacks, ignoresModifiers: true));
        }
    }
}
