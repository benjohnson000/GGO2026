using UnityEngine;

namespace ggo2026
{
    /// <summary>Artifact: each stack negates one debuff application (any number of stacks), then is used up.</summary>
    [CreateAssetMenu(menuName = "GGO2026/Status/Artifact", fileName = "Artifact")]
    public class ArtifactStatusSO : StatusDataSO
    {
        public override StatusEffect CreateEffect() => new ArtifactStatus();

        protected override string GenerateDescription() => "Negates the next debuff applied. Each stack negates one.";
    }
}
