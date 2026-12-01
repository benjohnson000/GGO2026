using System;
using UnityEngine;

namespace ggo2026
{
    /// <summary>One row of the <see cref="EndScreen"/>'s stats: which <see cref="RunStat"/>, its label, and when it shows.</summary>
    [Serializable]
    public class EndScreenStatLine
    {
        /// <summary>Which results a line shows on.</summary>
        public enum Visibility
        {
            Always,
            VictoryOnly,
            DefeatOnly,
        }

        [SerializeField] private RunStat stat;

        [Tooltip("Shown beside the value. Empty uses the stat's default label.")]
        [SerializeField] private string label;

        [Tooltip("Which results this line shows on.")]
        [SerializeField] private Visibility showOn = Visibility.Always;

        public EndScreenStatLine()
        {
        }

        public EndScreenStatLine(RunStat stat)
        {
            this.stat = stat;
        }

        public RunStat Stat => stat;

        /// <summary>The label to show: the line's own, or <see cref="RunStats.DefaultLabel"/>.</summary>
        public string Label => string.IsNullOrWhiteSpace(label) ? RunStats.DefaultLabel(stat) : label;

        /// <summary>True if the line shows after a run won (<paramref name="playerWon"/>) or lost.</summary>
        public bool ShowsFor(bool playerWon)
        {
            switch (showOn)
            {
                case Visibility.VictoryOnly: return playerWon;
                case Visibility.DefeatOnly: return !playerWon;
                default: return true;
            }
        }
    }
}
