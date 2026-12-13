using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    [CreateAssetMenu(menuName = "One God Army/Blessing", fileName = "Blessing")]
    public class BlessingDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        [Tooltip("Use {0} for the value")] public string description;
        public Rarity rarity;
        public BlessingEffect effect;
        public float value;
        public int maxStacks = 3;
        public bool hasGodRestriction;
        public GodId exclusiveGod;
        public string glyph = "✦";

        public string FormatDescription() => string.Format(description, value);
        /// <summary>The description with the total bonus at this rank.</summary>
        public string DescriptionAt(int rank) => string.Format(System.Globalization.CultureInfo.InvariantCulture, description, System.Math.Round(value * rank, 2));
    }
}
