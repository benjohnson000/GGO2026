namespace ggo2026
{
    /// <summary>Runtime behaviour for <see cref="ExtraSwapsCharmSO"/>.</summary>
    public class ExtraSwapsCharm : Charm
    {
        private readonly ExtraSwapsCharmSO settings;

        public ExtraSwapsCharm(ExtraSwapsCharmSO settings)
        {
            this.settings = settings;
        }

        // A modifier, so no Trigger here (it also runs for previews).
        public override int ModifySwapsPerTurn(Combat combat, int swaps) => swaps + settings.ExtraSwaps;
    }
}
