using System.Collections.Generic;
using benjohnson;

namespace ggo2026
{
    /// <summary>
    /// The tooltip for an enemy's telegraphed intent: its name, when it fires, and one line per action with live
    /// numbers (e.g. its attack after its Strength and your Vulnerable), plus a keyword card for each status it applies.
    /// One instance per view, updated as the intent and countdown change; the text is built when the tooltip opens.
    /// </summary>
    public class IntentTooltipSource : ITooltipSource
    {
        private Combat combat;
        private Combatant enemy;
        private EnemyIntent intent;
        private int countdown;

        /// <param name="fight">The fight, for live numbers, or null to show base numbers.</param>
        public void Set(Combat fight, Combatant owner, EnemyIntent shownIntent, int shownCountdown)
        {
            combat = fight;
            enemy = owner;
            intent = shownIntent;
            countdown = shownCountdown;
        }

        public void BuildTooltip(TooltipContent content)
        {
            TooltipCard main = content.Main;
            main.Title = string.IsNullOrEmpty(intent?.Label) ? "Intent" : intent.Label;
            if (intent == null) return;

            main.Subtitle = countdown == 1 ? "In 1 swap" : $"In {countdown} swaps";

            TooltipController controller = TooltipController.instance;
            EffectDescriber describer = new EffectDescriber(content, combat, TileColour.None, controller != null ? controller.Settings : null, enemy);

            IReadOnlyList<IntentActionEntry> actions = intent.Actions;
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i] != null) actions[i].DescribeTooltip(describer);
            }

            string text = describer.Text;
            main.Body = string.IsNullOrEmpty(text) ? "Wait." : text;
        }
    }
}
