using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    [CreateAssetMenu(menuName = "One God Army/Chest", fileName = "Chest")]
    public class ChestDefinition : ScriptableObject
    {
        public ChestId id;
        public string displayName;
        public int costCrystals;
        public bool purchasable = true;
        public int cardCount = 5;
        public int goldMin = 50, goldMax = 120;
        public int shardsMin, shardsMax;
        public int crystalsMin, crystalsMax;
        [Tooltip("Probability weights for Rare, Super Rare, Epic, Mythic, Legendary")]
        public float[] rarityWeights = { 70, 22, 5, 2, 1 };
        [Tooltip("At least one card of this rarity or higher")] public bool hasGuarantee;
        public Rarity guaranteedMinimum = Rarity.Epic;
        public int guaranteedCount = 1;
        public Color color = Color.white;
        public Color accent = Color.yellow;
    }
}
