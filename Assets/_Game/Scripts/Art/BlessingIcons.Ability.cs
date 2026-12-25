using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>God ability icons (passive, active, ultimate) for the Gods page, painted in the blessing icon style.</summary>
    public static partial class BlessingIcons
    {
        /// <summary>slot 0 = passive, 1 = active, 2 = ultimate.</summary>
        public static Sprite Ability(GodDefinition g, int slot)
        {
            string key = $"ab_{g.id}_{slot}";
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Paint(AbilityDesign(g, slot), key);
            cache[key] = s;
            return s;
        }

        static readonly Color Ghost = H("C8FFD8"), GhostDark = H("2F9E6A");
        static readonly Color Soul = H("D9B8FF"), SoulDark = H("7C3AED");
        static readonly Color Sea = H("9FF3FF"), SeaDark = H("0E8FB8");

        static List<Layer> AbilityDesign(GodDefinition g, int slot)
        {
            if (slot == 0)
                switch (g.passive.type)
                {
                    case GodPassiveType.StaticCharge:   // sparks crackle off every strike
                        return Icon(L(Xf(BoltShape, V(-0.08f, 0.04f), 0.9f), Sky, SkyDark),
                            Small(L(StarShape(4, 0.9f, 0.3f), Gold, GoldDark), V(0.5f, 0.52f), 0.36f),
                            Small(L(StarShape(4, 0.9f, 0.3f), Gold, GoldDark), V(-0.55f, -0.5f), 0.28f));
                    case GodPassiveType.SoulReap:       // a soul rises from the fallen
                        return Icon(L(Xf(SkullShape, V(0, -0.12f), 0.85f), Bone, BoneDark),
                            Small(L(DropShape, Soul, SoulDark), V(0.5f, 0.55f), 0.42f));
                    case GodPassiveType.TidalBlessing:  // healing water
                        return With(Drop(Sea, SeaDark), Plus(Leaf, LeafDark));
                }
            if (slot == 1)
                switch (g.active.type)
                {
                    case GodAbilityType.Thunderbolt:
                        return Icon(L(Xf(BoltShape, V(0.02f, -0.22f), 0.78f), Gold, GoldDark),
                            L(Xf(CloudShape, V(0, 0.42f), 0.8f), Steel, SteelDark));
                    case GodAbilityType.GraspOfTheDead:
                        return Icon(L(Xf(SkullShape, V(0, 0.05f), 0.95f), Ghost, GhostDark),
                            L(p => Box(p, V(0, -0.72f), V(0.7f, 0.1f), 0.08f), SoulDark, Ink));
                    case GodAbilityType.TidalWave:
                        return Icon(L(Xf(WaveShape, Vector2.zero, 1f), Sea, SeaDark));
                }
            if (slot == 2)
                switch (g.ultimate.type)
                {
                    case GodAbilityType.WrathOfOlympus:
                        return Icon(L(Xf(BoltShape, V(-0.32f, -0.12f), 0.7f, 10f), Gold, GoldDark),
                            L(Xf(BoltShape, V(0.36f, -0.12f), 0.7f, -10f), Gold, GoldDark),
                            Small(L(CrownShape, Gold, GoldDark), V(0, 0.62f), 0.42f));
                    case GodAbilityType.ArmyOfTheDamned:
                        return Icon(Small(L(SkullShape, Bone, BoneDark), V(-0.45f, -0.2f), 0.55f),
                            Small(L(SkullShape, Bone, BoneDark), V(0.45f, -0.2f), 0.55f),
                            Small(L(SkullShape, Soul, SoulDark), V(0, 0.22f), 0.66f));
                    case GodAbilityType.Maelstrom:
                        return Icon(L(TargetRings, Sea, SeaDark), L(p => Circle(p, Vector2.zero, 0.14f), Ice, IceDark));
                }
            // gods still to come: an icon from their element; the passive gets a plus, the ultimate a crown
            var baseIcon = ElementIcon(g.element);
            if (slot == 0) return With(baseIcon, Plus(Leaf, LeafDark));
            if (slot == 2) return With(baseIcon, Small(L(CrownShape, Gold, GoldDark), V(0.45f, 0.55f), 0.4f));
            return baseIcon;
        }

        static List<Layer> ElementIcon(Element e)
        {
            switch (e)
            {
                case Element.Lightning: case Element.Thunder: return Bolt(Gold, GoldDark);
                case Element.Undead: return Icon(L(Xf(SkullShape, Vector2.zero, 0.95f), Bone, BoneDark));
                case Element.Water: return Drop(Sea, SeaDark);
                case Element.Fire: return Icon(L(Xf(FlameShape, V(0, 0.02f), 0.95f), Fire, FireDark));
                case Element.Protection: return Shield(Steel, SteelDark);
                case Element.Curse: return Icon(L(Xf(SkullShape, Vector2.zero, 0.95f), Soul, SoulDark));
                case Element.Illusion: return Icon(L(Xf(EyeShape, Vector2.zero, 0.95f), Mana, ManaDark), L(p => Circle(p, Vector2.zero, 0.3f), Ink, Ink, false));
                case Element.Arcane: return Icon(L(StarShape(6, 0.9f, 0.45f), Mana, ManaDark));
                case Element.Time: return Icon(L(Xf(HourglassShape, Vector2.zero, 0.95f), Ice, IceDark), L(Xf(HourglassFrame, Vector2.zero, 0.95f), Wood, WoodDark));
                default: return Sword(Steel, SteelDark);
            }
        }
    }
}
