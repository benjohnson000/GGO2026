using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// The enemy does nothing. Lets an intent (e.g. a Snooze) show an icon for its idle turn. The entry's amount and
    /// hits are ignored, and no number is shown.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Intent Action/Snooze", fileName = "new SnoozeAction")]
    public class SnoozeActionSO : IntentActionSO
    {
        public override CombatAction CreateAction(Combat combat, Combatant enemy, IntentActionEntry entry) => null;

        public override string Describe(IntentActionEntry entry) => "Snooze";

        public override string DescribeAmount(IntentActionEntry entry) => string.Empty;

        public override void DescribeTooltip(EffectDescriber describer, IntentActionEntry entry)
        {
            describer.AddLine("Do nothing.");
        }
    }
}
