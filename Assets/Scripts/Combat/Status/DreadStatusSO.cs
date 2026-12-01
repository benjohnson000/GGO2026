using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// Dread (Slay the Spire 2's Doom): at the end of its owner's turn, if its stacks are at least the owner's health,
    /// the owner dies. Never decays.
    /// </summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Dread", fileName = "Dread")]
    public class DreadStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new DreadStatus();

        protected override string GenerateDescription() =>
            "At the end of its turn, dies if its health is at or below its stacks.";
    }
}
