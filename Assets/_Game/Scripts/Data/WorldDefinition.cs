using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    [CreateAssetMenu(menuName = "One God Army/World", fileName = "World")]
    public class WorldDefinition : ScriptableObject
    {
        public int index;
        public string displayName;
        [TextArea] public string description;
        public int stageCount = 10;
        public float difficulty = 1f;
        public Color skyTop, skyBottom, groundA, groundB, accent, fog;
        public string environmentEffect = "Clouds";
        public List<EnemySpec> enemies = new List<EnemySpec>();
        public BossSpec boss = new BossSpec();
        public int completionGold = 1000, completionCrystals = 100, completionShards = 10;
    }
}
