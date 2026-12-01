namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="LeastCommonColourCharmSO"/>.</summary>
    public class LeastCommonColourCharm : Charm
    {
        private readonly LeastCommonColourCharmSO settings;

        public LeastCommonColourCharm(LeastCommonColourCharmSO settings)
        {
            this.settings = settings;
        }

        public override void ModifyOutgoingDamage(Combat combat, DamageInfo damage)
        {
            if (Applies(damage)) damage.Amount += settings.Bonus;
        }

        // The modifier can't flash (it also runs for previews), so the flash follows the hit it boosted.
        public override void OnDamageDealt(Combat combat, DamageEvent damageEvent)
        {
            if (Applies(damageEvent.Damage)) Trigger(combat);
        }

        private bool Applies(DamageInfo damage)
        {
            return damage.Source == Owner && damage.Kind == DamageKind.Attack && IsLeastCommon(damage.Colour);
        }

        /// <summary>True if no colour in the deck has fewer tiles than <paramref name="colour"/> (which the deck must have).</summary>
        private bool IsLeastCommon(TileColour colour)
        {
            Deck deck = Context != null ? Context.Deck : null;
            if (deck == null || !TileColourUtils.IsMatchable(colour)) return false;

            int count = CountTiles(deck, colour);
            if (count == 0) return false;

            foreach (TileColour other in TileColourUtils.All)
            {
                int otherCount = CountTiles(deck, other);
                if (otherCount > 0 && otherCount < count) return false;
            }
            return true;
        }

        private static int CountTiles(Deck deck, TileColour colour)
        {
            int count = 0;
            foreach (TileDataSO tile in deck.Tiles)
            {
                if (tile != null && tile.Colour == colour) count++;
            }
            return count;
        }
    }
}
