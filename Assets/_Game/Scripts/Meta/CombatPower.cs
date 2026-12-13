using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// One number for "how strong is this god with this deck", and the power a campaign stage is balanced for. A level 1
    /// god with a starter deck is 300. The recommendation is a guide: nothing is ever locked behind it.
    /// </summary>
    public static class CombatPower
    {
        static readonly float[] RarityFactor = { 1f, 1.06f, 1.14f, 1.22f, 1.3f };

        static float Rate(float godHealthMul, float godDamageMul, int capacity, float armyQuality) =>
            120f * Mathf.Sqrt(godHealthMul * godDamageMul) + 180f * (capacity / (float)GameDatabase.Instance.config.balance.capacityStart) * armyQuality;

        public static int Of(GodProgress gp, IEnumerable<HeroDefinition> deck)
        {
            var cfg = GameDatabase.Instance.config;
            var l = deck.Where(h => h != null).ToList();
            float q = l.Count == 0 ? 0f : l.Average(h => Profile.HeroLevelMultiplier(Profile.Hero(h.id)?.level ?? 1) * RarityFactor[(int)h.rarity]);
            return Round(Rate(Profile.GodStatMultiplier(gp, true), Profile.GodStatMultiplier(gp, false), cfg.ArmyCapacity(gp.level), q));
        }

        /// <summary>Power of the selected god with its current deck.</summary>
        public static int Player()
        {
            var id = Profile.Data.selectedGod;
            Profile.EnsureDeck(id);
            return Of(Profile.God(id), Profile.Deck(id).heroes.Select(GameDatabase.Instance.Hero));
        }

        /// <summary>God and hero level of a regular player who arrives at this stage without any purchase.</summary>
        public static (int god, int hero) ReferenceLevels(int world, int stage)
        {
            var b = GameDatabase.Instance.config.balance;
            float k = Mathf.Clamp01((world * 10 + stage) / (GameDatabase.Instance.worlds.Count * 10f - 1f));
            return (Mathf.RoundToInt(Mathf.Lerp(1, b.campaignGodLevelEnd, Mathf.Pow(k, 0.85f))), Mathf.RoundToInt(Mathf.Lerp(1, b.campaignHeroLevelEnd, Mathf.Pow(k, 0.75f))));
        }

        public static int Recommended(int world, int stage)
        {
            var cfg = GameDatabase.Instance.config;
            float k = Mathf.Clamp01((world * 10 + stage) / (GameDatabase.Instance.worlds.Count * 10f - 1f));
            float gl = Mathf.Lerp(1, cfg.balance.campaignGodLevelEnd, Mathf.Pow(k, 0.85f)), hl = Mathf.Lerp(1, cfg.balance.campaignHeroLevelEnd, Mathf.Pow(k, 0.75f));
            float hpMul = 1f + (gl - 1f) * 0.06f, dmgMul = 1f + (gl - 1f) * 0.05f;
            float cap = cfg.balance.capacityStart + (cfg.balance.capacityMax - cfg.balance.capacityStart) * (gl - 1f) / (cfg.maxGodLevel - 1f);
            float quality = (1f + (hl - 1f) * cfg.heroStatPerLevel) * Mathf.Lerp(1.02f, 1.15f, k);
            return Round(120f * Mathf.Sqrt(hpMul * dmgMul) + 180f * cap / cfg.balance.capacityStart * quality);
        }

        static int Round(float v) => Mathf.RoundToInt(v / 5f) * 5;

        /// <summary>Green = ready, yellow = a hard fight, red = upgrade first.</summary>
        public static Color Rating(int have, int need) =>
            have >= need ? new Color(0.55f, 1f, 0.6f) : have >= need * 0.85f ? new Color(1f, 0.88f, 0.4f) : new Color(1f, 0.5f, 0.42f);
    }
}
