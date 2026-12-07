using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    [CreateAssetMenu(menuName = "One God Army/Hero", fileName = "Hero")]
    public class HeroDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public GodId god;
        public Rarity rarity;
        public CombatRole role;
        [TextArea] public string description;
        [Range(1, 10)] public int manaCost = 3;
        public float summonCooldown = 2f;
        [Header("Stats (level 1, one star)")]
        public float health = 300;
        public float damage = 30;
        public float attackSpeed = 1f;
        public float range = 1f;
        public float moveSpeed = 1.6f;
        [Range(0, 1)] public float critChance = 0.05f;
        public AttackStyle attackStyle = AttackStyle.Melee;
        public ProjectileStyle projectile = ProjectileStyle.Arrow;
        public TargetPriority targeting = TargetPriority.Nearest;
        public Element element = Element.Physical;
        public int unitsPerSummon = 1;
        [Header("Ability")]
        public HeroAbility ability;
        public string abilityName;
        [TextArea] public string abilityDescription;
        public float abilityValue1;
        public float abilityValue2;
        [Tooltip("0 = proc on every attack. Otherwise proc every N attacks.")]
        public int abilityEveryNAttacks;
        [Range(0, 1)] public float abilityChance = 1f;
        [Header("Secondary mechanic (higher rarities)")]
        public HeroAbility secondary;
        public float secondaryValue1;
        public float secondaryValue2;
        public VisualSpec visual = new VisualSpec();
    }
}
