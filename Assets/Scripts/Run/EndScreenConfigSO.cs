using System.Collections.Generic;
using benjohnson;
using UnityEngine;

namespace ggo2026
{
    /// <summary>
    /// What the <see cref="EndScreen"/> lists and how the rows come in. The panels' slides (direction, speed, delay) are on
    /// their own <see cref="MenuPanel"/>s.
    /// </summary>
    [CreateAssetMenu(fileName = "End Screen Config", menuName = "GGO2026/End Screen Config")]
    public class EndScreenConfigSO : ScriptableObject
    {
        [Tooltip("The stats listed, top to bottom.")]
        [SerializeField] private List<EndScreenStatLine> lines = new List<EndScreenStatLine>
        {
            new EndScreenStatLine(RunStat.SwapsCompleted),
            new EndScreenStatLine(RunStat.TilesMatched),
            new EndScreenStatLine(RunStat.TilesTriggered),
            new EndScreenStatLine(RunStat.DamageDealt),
            new EndScreenStatLine(RunStat.DamageTaken),
            new EndScreenStatLine(RunStat.CharmTriggers),
            new EndScreenStatLine(RunStat.RunDuration),
        };

        [Tooltip("Leave out lines whose value is 0 (e.g. Charm Triggers in a run with no charms).")]
        [SerializeField] private bool hideZeroValues;

        [Header("Row Reveal")]
        [Min(0f)]
        [Tooltip("Seconds after the stats panel has slid in before the first row appears.")]
        [SerializeField] private float firstRowDelay = 0.1f;

        [Min(0f)]
        [Tooltip("Seconds between rows appearing. 0 shows every row at once.")]
        [SerializeField] private float rowInterval = 0.12f;

        [Min(0f)]
        [Tooltip("Seconds each row takes to pop and fade in. 0 appears at once.")]
        [SerializeField] private float rowPopDuration = 0.2f;

        [Min(1f)]
        [Tooltip("How big a row starts its pop, relative to its normal size.")]
        [SerializeField] private float rowPopScale = 1.15f;

        [Tooltip("Optional. Played as each row appears.")]
        [SerializeField] private SoundProfileSO rowSound;

        public IReadOnlyList<EndScreenStatLine> Lines => lines;
        public bool HideZeroValues => hideZeroValues;
        public float FirstRowDelay => firstRowDelay;
        public float RowInterval => rowInterval;
        public float RowPopDuration => rowPopDuration;
        public float RowPopScale => rowPopScale;
        public SoundProfileSO RowSound => rowSound;
    }
}
