using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>A status and a stack count, e.g. one of a combatant's starting statuses ("Interrupt 120").</summary>
    [Serializable]
    public class StatusStacks
    {
        [SerializeField] private StatusDataSO status;
        [SerializeField] private int stacks = 1;

        public StatusDataSO Status => status;
        public int Stacks => stacks;
    }
}
