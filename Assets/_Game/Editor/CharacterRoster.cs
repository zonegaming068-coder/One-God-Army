using System.Collections.Generic;
using UnityEngine;
using P = OneGodArmy.PremiumIcons;

namespace OneGodArmy.EditorTools
{
    /// <summary>Who each painted character is: outfit, colours and weapon. Keyed by the hero/enemy id.</summary>
    public static class CharacterRoster
    {
        static Color H(string s) => P.H(s);

        static readonly Color[] Obsidian = { H("120E1C"), H("3B3352"), H("9C8FC4") };
        static readonly Color[] Bone = { H("5E5440"), H("D9D0B4"), H("FFFBEA") };
        static readonly Color[] Storm = { H("0B3A8C"), H("2F7BFF"), H("CFE6FF") };
        static readonly Color[] Stone = { H("2E2A30"), H("8A8090"), H("E2DCE6") };

        public static Dictionary<string, P.HumanSpec> Humans()
        {
            var d = new Dictionary<string, P.HumanSpec>();
            P.HumanSpec Add(string id, P.HumanSpec s) { s.id = id; d[id] = s; return s; }

            // ------------------------------------------------ Zeus army: gold, sky blue, white
            var knight = Add("zeus_thunder_knight", new P.HumanSpec { shield = true });
            knight.build.bulk = 1.12f;

            Add("zeus_storm_archer", new P.HumanSpec
            {
                weapon = P.Weapon.Bow, helm = P.Helm.None, hair = H("E8C46A"), brows = H("A07A30"), cuirass = false, skirt = true,
                cloth = H("2B8CE0"), cape1 = H("1F5FB8"), armor = P.Gold, leather = H("8A5A2E"), longHair = true, eyes = H("2BB5FF"),
            });
            Add("zeus_thunder_mage", new P.HumanSpec
            {
                weapon = P.Weapon.Staff, helm = P.Helm.WizardHat, robe = true, cuirass = false, cape = false, beard = true, hair = H("EDEDF5"), brows = H("CFCFDA"),
                cloth = H("2A4FD8"), cape1 = H("1C36A8"), trim = H("FFD54A"), armor = P.Gold, magic = H("8FEAFF"), gem = H("3FE0FF"),
            });
            var guard = Add("zeus_divine_guardian", new P.HumanSpec
            {
                weapon = P.Weapon.Spear, shield = true, helm = P.Helm.Winged, helmMetal = P.Silver, armor = P.Silver, cloth = H("F2F5FF"), cape1 = H("2F6BFF"),
                shieldFace = H("F4F7FF"), shieldRim = P.Gold, trim = H("FFD54A"),
            });
            guard.build.bulk = 1.1f;
            var titan = Add("zeus_sky_titan", new P.HumanSpec
            {
                weapon = P.Weapon.Hammer, helm = P.Helm.Crown, beard = true, hair = H("D8D8E6"), brows = H("B8B8C8"), armor = Storm, cloth = H("1E3FA8"),
                cape1 = H("FFD54A"), blade = P.Silver, hilt = P.Gold, glowEyes = true, magic = H("9FF0FF"),
            });
            titan.build.bulk = 1.35f; titan.build.headScale = 0.95f;
            var golem = Add("zeus_lightning_golem", new P.HumanSpec
            {
                weapon = P.Weapon.None, helm = P.Helm.None, bald = true, skin = H("8C8FA8"), armor = Storm, cloth = H("3A3F5C"), cape = false,
                glowEyes = true, magic = H("7FE7FF"), leather = H("4A4E66"), cuirass = true, emblemBolt = true, cracks = true, skirt = false,
            });
            golem.build.bulk = 1.4f;

            // ------------------------------------------------ Hades army: obsidian, purple, bone, soul green-violet
            Add("hades_skeleton_warrior", new P.HumanSpec
            {
                skeleton = true, helm = P.Helm.Horned, helmMetal = Obsidian, armor = Obsidian, cloth = H("4A2A6A"), cape = false, shield = true,
                shieldFace = H("3A2450"), shieldRim = Obsidian, emblemBolt = false, magic = H("B57BFF"), blade = P.Silver, hilt = Obsidian, gem = H("C77DFF"),
            });
            Add("hades_soul_archer", new P.HumanSpec
            {
                weapon = P.Weapon.Bow, helm = P.Helm.Hood, cape1 = H("3A2457"), cloth = H("4E2F73"), trim = H("B57BFF"), skin = H("C9B8D8"), cuirass = false,
                glowEyes = true, magic = H("C38BFF"), armor = Obsidian, leather = H("3A2A2A"),
            });
            Add("hades_necromancer", new P.HumanSpec
            {
                weapon = P.Weapon.Staff, helm = P.Helm.Hood, robe = true, cape = false, cape1 = H("2B1A40"), cloth = H("3E2560"), trim = H("8EF0A0"),
                skin = H("BFB0CC"), glowEyes = true, magic = H("7CFF9A"), gem = H("7CFF9A"), armor = Bone, hilt = Bone,
            });
            Add("hades_shadow_reaper", new P.HumanSpec
            {
                weapon = P.Weapon.Scythe, helm = P.Helm.Hood, robe = true, cape = false, cape1 = H("161226"), cloth = H("231A3A"), trim = H("6B4FA8"),
                skeleton = true, magic = H("A97BFF"), blade = new[] { H("2A2638"), H("9A94B8"), H("F2EEFF") }, armor = Obsidian,
            });
            var dk = Add("hades_death_knight", new P.HumanSpec
            {
                helm = P.Helm.Horned, helmMetal = Obsidian, armor = Obsidian, cloth = H("5A1E3A"), cape1 = H("3A1028"), trim = H("C77DFF"),
                blade = new[] { H("1E1A2A"), H("6E5FA0"), H("E0D4FF") }, hilt = Obsidian, glowEyes = true, magic = H("C77DFF"), emblemBolt = false, gem = H("C77DFF"),
                skin = H("B8A8C4"),
            });
            dk.build.bulk = 1.12f;
            var bt = Add("hades_bone_titan", new P.HumanSpec
            {
                skeleton = true, weapon = P.Weapon.Axe, helm = P.Helm.Crown, helmMetal = Obsidian, armor = Obsidian, magic = H("B57BFF"), cape = false,
                blade = Bone, gem = H("C77DFF"),
            });
            bt.build.bulk = 1.4f;
            var se = Add("hades_soul_emperor", new P.HumanSpec
            {
                weapon = P.Weapon.Staff, helm = P.Helm.Crown, robe = true, cape = false, cloth = H("2E1A48"), trim = H("FFD54A"), helmMetal = P.Gold, armor = P.Gold,
                skin = H("C2B4D2"), beard = true, hair = H("2A2236"), glowEyes = true, magic = H("C38BFF"), gem = H("C77DFF"),
            });
            se.build.bulk = 1.2f;
            return d;
        }

        public static Dictionary<string, P.BeastSpec> Beasts()
        {
            var d = new Dictionary<string, P.BeastSpec>();
            void Add(string id, P.BeastSpec s) { s.id = id; d[id] = s; }
            Add("zeus_storm_eagle", new P.BeastSpec { kind = P.Beast.Bird, body = H("6B4A2E"), belly = H("F4EEDC"), wing = H("4E3520"), metal = P.Gold, eye = H("FFD23A"), glow = H("8FEAFF") });
            Add("zeus_divine_phoenix", new P.BeastSpec { kind = P.Beast.Bird, fire = true, body = H("FF6A1A"), belly = H("FFE38A"), wing = H("FF3D1A"), metal = P.Gold, eye = H("FFF6C0"), glow = H("FFB03A"), size = 1.15f });
            Add("zeus_storm_dragon", new P.BeastSpec { kind = P.Beast.Dragon, body = H("2F6BFF"), belly = H("FFE3A0"), wing = H("1C3FA8"), horn = H("FFF0C8"), eye = H("9FF0FF"), glow = H("9FF0FF") });
            Add("zeus_thunder_hydra", new P.BeastSpec { kind = P.Beast.Hydra, heads = 3, body = H("2A9C8C"), belly = H("F2E6B0"), wing = H("FFD54A"), eye = H("FFE34A"), glow = H("9FF0FF") });
            Add("hades_hellhound", new P.BeastSpec { kind = P.Beast.Hound, body = H("3A2A32"), belly = H("5A3A3A"), eye = H("FF7A2A"), metal = Obsidian, flaming = true, glow = H("FF7A2A") });
            Add("hades_cerberus", new P.BeastSpec { kind = P.Beast.Hound, heads = 3, body = H("2E2434"), belly = H("4E3446"), eye = H("FF5A2A"), metal = Obsidian, flaming = true, glow = H("FF7A2A"), size = 1.1f });
            Add("hades_undead_dragon", new P.BeastSpec { kind = P.Beast.Dragon, undead = true, body = H("3A3248"), belly = H("E2DAC2"), wing = H("4A3A66"), horn = H("E2DAC2"), eye = H("7CFF9A"), glow = H("7CFF9A") });
            return d;
        }

        /// <summary>World height for the painted figure (old pack figures were about 1.33 tall).</summary>
        public static float Height(string id) => id.Contains("titan") || id.Contains("golem") || id.Contains("emperor") ? 1.55f : 1.4f;
    }
}
