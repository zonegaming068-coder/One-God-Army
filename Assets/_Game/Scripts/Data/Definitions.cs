using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Describes how a character is drawn. All visuals are built from this spec, so final artwork can
    /// replace the procedural placeholder by assigning <see cref="overrideSprite"/> without touching gameplay code.
    /// </summary>

    [Serializable]
    public class VisualSpec
    {
        public BodyShape body = BodyShape.Knight;
        public WeaponType weapon = WeaponType.Sword;
        public Color primary = new Color(0.25f, 0.45f, 0.95f);
        public Color secondary = new Color(0.95f, 0.8f, 0.3f);
        public Color skin = new Color(1f, 0.85f, 0.7f);
        public Color glow = new Color(0.5f, 0.8f, 1f);
        public float size = 1f;
        public bool flying;
        public bool horns;
        public bool crown;
        public bool cape;
        public bool wings;
        [Tooltip("Optional final artwork. When set it replaces the procedural placeholder body.")]
        public Sprite overrideSprite;
        [Tooltip("Optional imported frame animation set (Resources/Characters/<id>_AnimSet). Replaces the procedural body in battle and menus.")]
        public string animSet;

        public VisualSpec Clone() => (VisualSpec)MemberwiseClone();
    }

    [Serializable]
    public class GodAbilitySpec
    {
        public GodAbilityType type;
        public string name;
        [TextArea] public string description;
        public float cooldown = 12f;
        public float power = 2f;
        public float radius = 2.5f;
        public float duration = 2f;
    }

    [Serializable]
    public class GodPassiveSpec
    {
        public GodPassiveType type;
        public string name;
        [TextArea] public string description;
        public float value1;
        public float value2;
    }

    [Serializable]
    public class BossSpec
    {
        public string displayName;
        public float health = 6000;
        public float damage = 90;
        public float attackSpeed = 0.6f;
        public float range = 1.4f;
        public float moveSpeed = 0.6f;
        public List<BossMechanic> mechanics = new List<BossMechanic>();
        public VisualSpec visual = new VisualSpec();
    }

    [Serializable]
    public class EnemySpec
    {
        public string id;
        public string displayName;
        public EnemyArchetype archetype;
        public float health = 120;
        public float damage = 14;
        public float attackSpeed = 0.8f;
        public float range = 0.9f;
        public float moveSpeed = 1.1f;
        public AttackStyle attackStyle = AttackStyle.Melee;
        public ProjectileStyle projectile = ProjectileStyle.Arrow;
        public int unlockStage;
        public VisualSpec visual = new VisualSpec();
    }

    [Serializable]
    public class QuestSpec
    {
        public string id;
        public string description;
        public QuestType type;
        public int target;
        public Currency rewardCurrency;
        public int rewardAmount;
        public bool weekly;
    }

    [Serializable]
    public class AchievementSpec
    {
        public string id;
        public string displayName;
        public string description;
        public QuestType type;
        public int target;
        public int rewardCrystals;
        public ChestId rewardChest = ChestId.Achievement;
        public bool givesChest;
    }
}
