using System.Collections.Generic;
using Animancer;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// An enemy: name and health (from <see cref="CombatantDataSO"/>), the intents it can telegraph and the order it
    /// plays them in (startup, interrupt and random lists; see <see cref="IntentSchedule"/>), and the rewards offered
    /// when it is defeated.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Enemy", fileName = "new Enemy")]
    public class EnemyDataSO : CombatantDataSO
    {
        [Tooltip("Every move this enemy can make. The lists below pick from these by label; one is shown each player turn " +
                 "and fires when it ends. With all three lists empty, every intent is in the random pool with weight 1.")]
        [SerializeField] private List<EnemyIntent> intents = new List<EnemyIntent>();

        [Header("Intent Order")]
        [Tooltip("Played in order at the start of the fight, each once, e.g. setup buffs or a first Snooze.")]
        [SerializeField] private List<IntentRef> startupIntents = new List<IntentRef>();

        [Tooltip("Played in order after an Interrupt status runs out, the first one at once (e.g. Snooze, then Enraged). " +
                 "Afterwards the startup intents carry on, skipping the one that was interrupted, then the random pool.")]
        [SerializeField] private List<IntentRef> interruptIntents = new List<IntentRef>();

        [Tooltip("Picked from at random, by weight, every turn once the startup intents are done.")]
        [SerializeField] private List<WeightedIntentRef> randomIntents = new List<WeightedIntentRef>();

        [Header("Rewards")]
        [Tooltip("Shown on the reward screen after this enemy is defeated, in this order, before the rewards every win gives (EncounterView › Global Rewards).")]
        [SerializeReference, Polymorphic] private List<RewardSource> rewards = new List<RewardSource> { new CoinRewardSource(10) };

        public IReadOnlyList<EnemyIntent> Intents => intents;

        public IReadOnlyList<RewardSource> Rewards => rewards;

        /// <summary>
        /// A fresh <see cref="IntentSchedule"/> for one fight, with the lists' labels looked up in <see cref="Intents"/>.
        /// Labels no intent has are left out, with a warning.
        /// </summary>
        public IntentSchedule CreateIntentSchedule(System.Random rng)
        {
            List<EnemyIntent> randomPool = new List<EnemyIntent>();
            List<int> randomWeights = new List<int>();

            bool noLists = startupIntents.Count == 0 && interruptIntents.Count == 0 && randomIntents.Count == 0;
            if (noLists)
            {
                // Older enemies, made before the lists: everything is random, equally likely.
                foreach (EnemyIntent intent in intents)
                {
                    if (intent == null) continue;
                    randomPool.Add(intent);
                    randomWeights.Add(1);
                }
            }
            else
            {
                foreach (WeightedIntentRef entry in randomIntents)
                {
                    EnemyIntent intent = entry?.Intent?.Resolve(intents, $"{name} › Random Intents");
                    if (intent == null) continue;
                    randomPool.Add(intent);
                    randomWeights.Add(entry.Weight);
                }
            }

            return new IntentSchedule(Resolve(startupIntents, "Startup Intents"), Resolve(interruptIntents, "Interrupt Intents"),
                                      randomPool, randomWeights, rng);
        }

        /// <summary>Rolls a fresh set of rewards for one win. Sources that offer nothing are left out.</summary>
        public List<Reward> CreateRewards(System.Random rng)
        {
            List<Reward> result = new List<Reward>();
            RewardSource.CreateAll(rewards, rng, result);
            return result;
        }

        private List<EnemyIntent> Resolve(List<IntentRef> refs, string listName)
        {
            List<EnemyIntent> result = new List<EnemyIntent>();
            foreach (IntentRef intentRef in refs)
            {
                EnemyIntent intent = intentRef?.Resolve(intents, $"{name} › {listName}");
                if (intent != null) result.Add(intent);
            }
            return result;
        }
    }
}
