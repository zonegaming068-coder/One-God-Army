using System;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Kill combo: every enemy killed within <see cref="ComboWindow"/> seconds of the last one adds to the combo.
    /// Milestones pay a little gold and mana, so a big chain of kills feels like a jackpot.
    /// </summary>
    public partial class BattleManager
    {
        public const float ComboWindow = 2.5f;
        static readonly int[] ComboMilestones = { 10, 25, 50, 100, 150, 200, 300, 500 };

        public int combo, bestCombo;
        public float comboTimer;
        /// <summary>A kill added to the combo (new count).</summary>
        public event Action<int> ComboChanged;
        /// <summary>A milestone was reached: count, gold paid.</summary>
        public event Action<int, int> ComboMilestone;
        /// <summary>The combo ran out (final count).</summary>
        public event Action<int> ComboEnded;

        void ComboKill()
        {
            combo++;
            comboTimer = ComboWindow;
            if (combo > bestCombo) bestCombo = combo;
            ComboChanged?.Invoke(combo);
            if (Array.IndexOf(ComboMilestones, combo) >= 0 || (combo > 500 && combo % 100 == 0))
            {
                int gold = Mathf.RoundToInt(combo * 0.6f);
                goldFromKills += gold;
                mana = Mathf.Min(Cfg.maxMana, mana + (combo >= 50 ? 2f : 1f));
                ComboMilestone?.Invoke(combo, gold);
            }
        }

        void TickCombo(float dt)
        {
            if (combo == 0) return;
            if ((comboTimer -= dt) > 0f) return;
            int c = combo;
            combo = 0;
            ComboEnded?.Invoke(c);
        }
    }
}
