using System;

namespace OneGodArmy
{
    /// <summary>Temporary Battle Level of one battle. Independent of player, god and hero levels; discarded with the battle.</summary>
    public class BattleProgress
    {
        readonly BalanceConfig cfg;
        public int Level { get; private set; } = 1;
        public float Xp { get; private set; }
        public float TotalXp { get; private set; }
        /// <summary>Level-ups whose blessing has not been chosen yet.</summary>
        public int Pending { get; private set; }
        /// <summary>Caches earned after the last level.</summary>
        public int Overflow { get; private set; }

        public event Action<int> LevelUp;
        public event Action<int> OverflowReward;

        public BattleProgress(BalanceConfig cfg) { this.cfg = cfg; }

        public bool MaxLevel => Level >= cfg.MaxBattleLevel;
        public int Needed => cfg.XpForNext(Level);
        public float Fraction => Math.Min(1f, Xp / Math.Max(1, Needed));

        public void Add(float xp)
        {
            if (xp <= 0f) return;
            Xp += xp;
            TotalXp += xp;
            while (Xp >= Needed)
            {
                Xp -= Needed;
                if (!MaxLevel)
                {
                    Level++;
                    Pending++;
                    LevelUp?.Invoke(Level);
                }
                else
                {
                    Overflow++;
                    if (Overflow <= cfg.maxOverflowRewards) OverflowReward?.Invoke(Overflow);
                }
            }
        }

        public void ConsumePending() { if (Pending > 0) Pending--; }
    }
}
