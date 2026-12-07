using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    [CreateAssetMenu(menuName = "One God Army/God", fileName = "God")]
    public class GodDefinition : ScriptableObject
    {
        public GodId id;
        public string displayName;
        public string title;
        [TextArea] public string lore;
        public Element element;
        public int unlockCostCrystals;
        public bool playable = true;
        public Color themeColor = Color.cyan;
        public Color accentColor = Color.yellow;
        public Color backgroundTop = new Color(0.2f, 0.3f, 0.6f);
        public Color backgroundBottom = new Color(0.05f, 0.05f, 0.15f);
        [Header("Base stats (level 1)")]
        public float health = 2500;
        public float damage = 55;
        public float attackSpeed = 1.1f;
        public float range = 6.5f;
        [Range(0, 1)] public float critChance = 0.1f;
        [Header("Growth per level")]
        public float healthPerLevel = 0.06f;
        public float damagePerLevel = 0.05f;
        public ProjectileStyle projectile = ProjectileStyle.Bolt;
        public GodPassiveSpec passive = new GodPassiveSpec();
        public GodAbilitySpec active = new GodAbilitySpec();
        public GodAbilitySpec ultimate = new GodAbilitySpec();
        [Tooltip("Descriptions of what each evolution stage adds")]
        public string[] evolutionPerks = new string[4];
        public List<HeroDefinition> heroes = new List<HeroDefinition>();
        public VisualSpec visual = new VisualSpec();
    }
}
