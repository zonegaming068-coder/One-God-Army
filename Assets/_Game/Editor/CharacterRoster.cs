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

        // ================================================================== enemies (8 worlds; bosses keep their own sprites)

        public static Dictionary<string, P.HumanSpec> EnemyHumans()
        {
            var d = new Dictionary<string, P.HumanSpec>();
            P.HumanSpec Add(string id, P.HumanSpec s) { s.id = id; d[id] = s; return s; }
            var bronze = P.Bronze; var iron = P.DarkIron;
            var gold = P.Gold; var silver = P.Silver;
            var ice = new[] { H("2A4A6E"), H("8FC4F0"), H("F2FBFF") };
            var violet = new[] { H("24143E"), H("7A52C8"), H("E6D8FF") };

            // ---- Olympus rebels
            Add("satyr_raider", new P.HumanSpec { helm = P.Helm.None, goatHorns = true, hooves = true, bareLegs = true, beard = true, hair = H("6A3E1E"), brows = H("4A2A14"), skin = H("D9A070"),
                cuirass = false, cape = false, cloth = H("B0302A"), leather = H("6A3E1E"), armor = bronze, weapon = P.Weapon.Axe, blade = silver, hilt = bronze, eyes = H("D89A1A") });
            var cyc = Add("cyclops_brute", new P.HumanSpec { helm = P.Helm.None, cyclops = true, bald = true, skin = H("C98A5A"), brows = H("5A3018"), bareLegs = true, cuirass = false, cape = false,
                cloth = H("6A4A2A"), leather = H("4A2A14"), armor = bronze, weapon = P.Weapon.Hammer, blade = new[] { H("4A2A14"), H("8A5A2E"), H("D8A878") }, hilt = bronze, eyes = H("E04A1A") });
            cyc.build.bulk = 1.35f;
            Add("oracle_of_rebellion", new P.HumanSpec { helm = P.Helm.None, longHair = true, hair = H("EDE6F5"), brows = H("BFB6CC"), robe = true, cape = false, cuirass = false, cloth = H("6A2A8A"), trim = H("FFD54A"),
                cape1 = H("4A1A66"), weapon = P.Weapon.Staff, armor = gold, hilt = gold, magic = H("D88BFF"), gem = H("C77DFF"), eyes = H("A04AE0") });

            // ---- Underworld dead
            Add("restless_shade", new P.HumanSpec { ghost = true, robe = true, cape = false, cuirass = false, helm = P.Helm.Hood, cape1 = H("2A3A6A"), cloth = H("3A4E86"), trim = H("8FB4FF"),
                skin = H("A8B8E0"), glowEyes = true, magic = H("9FD0FF"), weapon = P.Weapon.None, armor = silver, gem = H("9FD0FF") });
            Add("styx_archer", new P.HumanSpec { skeleton = true, weapon = P.Weapon.Bow, helm = P.Helm.None, cape = true, cape1 = H("1E4A4A"), cloth = H("2A5A5A"), armor = iron, magic = H("5AF0C8"), hilt = iron });
            var ghoul = Add("ghoul_brute", new P.HumanSpec { helm = P.Helm.None, bald = true, horns = H("D8CFA8"), skin = H("7FA060"), brows = H("3A4A20"), bareLegs = true, cuirass = false, cape = false,
                cloth = H("3A2A3A"), leather = H("3A2A20"), weapon = P.Weapon.Hammer, blade = new[] { H("2A2A2A"), H("6A6A6A"), H("BABABA") }, hilt = iron, glowEyes = true, magic = H("E8F060") });
            ghoul.build.bulk = 1.3f;
            Add("fury", new P.HumanSpec { helm = P.Helm.None, longHair = true, hair = H("8A1A2A"), brows = H("5A1018"), skin = H("E0A0A8"), horns = H("3A2028"), wings = H("8A2A3A"),
                cuirass = false, cape = false, cloth = H("5A1A2A"), armor = iron, weapon = P.Weapon.Sword, blade = new[] { H("4A1010"), H("C84040"), H("FFC0C0") }, hilt = iron, eyes = H("FF4A3A"), glowEyes = true, magic = H("FF6A4A") });

            // ---- Atlantis deep ones
            Add("fishman_raider", new P.HumanSpec { helm = P.Helm.None, bald = true, fishFin = true, skin = H("3FA08C"), brows = H("1E5A4E"), bareLegs = true, cuirass = false, cape = false, cape1 = H("2A7AC8"),
                cloth = H("1E4A7A"), leather = H("2A3A4A"), armor = new[] { H("1E4A4A"), H("4AB0A0"), H("C8FFF0") }, weapon = P.Weapon.Spear, blade = new[] { H("1E3A5A"), H("5AA8E0"), H("E0F6FF") }, hilt = gold, eyes = H("FFE04A") });
            Add("siren", new P.HumanSpec { helm = P.Helm.None, longHair = true, hair = H("2AC8C0"), brows = H("1A8A86"), skin = H("BFE0F0"), robe = true, cape = false, cuirass = false, cloth = H("1E6AA8"), trim = H("8FF0FF"),
                weapon = P.Weapon.Staff, armor = new[] { H("1E4A6A"), H("7AD0F0"), H("F0FFFF") }, hilt = gold, magic = H("8FF0FF"), gem = H("3FE0FF"), eyes = H("2AB5E0") });
            Add("abyss_archer", new P.HumanSpec { helm = P.Helm.Hood, fishFin = true, skin = H("2A7A86"), cape1 = H("12304A"), cloth = H("1A3A5A"), trim = H("4AF0E0"), weapon = P.Weapon.Bow, cuirass = false,
                armor = new[] { H("12304A"), H("3A8AA8"), H("C0F0FF") }, glowEyes = true, magic = H("4AF0E0"), leather = H("1A2A3A") });

            // ---- Spartan renegades
            Add("rogue_hoplite", new P.HumanSpec { helm = P.Helm.Greek, helmMetal = bronze, crest = H("C82A2A"), armor = bronze, cloth = H("A82A2A"), cape1 = H("7A1A1A"), trim = H("E0A040"), weapon = P.Weapon.Spear,
                shield = true, shieldFace = H("A82A2A"), shieldRim = bronze, emblemBolt = false, blade = silver, hilt = bronze, gem = H("FF6A3A") });
            Add("javelin_thrower", new P.HumanSpec { helm = P.Helm.Greek, helmMetal = bronze, crest = H("E0C040"), armor = bronze, cloth = H("8A2A1A"), cape1 = H("6A1A10"), trim = H("E0A040"), weapon = P.Weapon.Spear,
                cuirass = false, emblemBolt = false, blade = bronze, hilt = bronze, gem = H("FF6A3A") });
            var bot = Add("bronze_automaton", new P.HumanSpec { helm = P.Helm.None, bald = true, skin = H("B07A3A"), brows = H("5A3A18"), cracks = true, glowEyes = true, magic = H("FF9A2A"), cuirass = true, emblemBolt = false,
                armor = bronze, cloth = H("6A4A2A"), cape = false, weapon = P.Weapon.Hammer, blade = bronze, hilt = iron, leather = H("4A3020"), gem = H("FF9A2A") });
            bot.build.bulk = 1.25f;
            var ber = Add("berserker", new P.HumanSpec { helm = P.Helm.None, bald = true, beard = true, hair = H("C8602A"), brows = H("8A3A18"), skin = H("E0A878"), bareLegs = true, cuirass = false, cape = false,
                cloth = H("6A4A30"), leather = H("4A2A18"), weapon = P.Weapon.Axe, blade = silver, hilt = iron, eyes = H("E04A1A") });
            ber.build.bulk = 1.2f;

            // ---- Ancient Egypt
            Add("mummy", new P.HumanSpec { helm = P.Helm.None, bald = true, wrapped = true, skin = H("D8CCA8"), cuirass = false, cape = false, cloth = H("C8B890"), leather = H("8A7A5A"),
                weapon = P.Weapon.None, glowEyes = true, magic = H("6AF0FF"), armor = gold });
            Add("tomb_archer", new P.HumanSpec { helm = P.Helm.Nemes, helmMetal = gold, cape1 = H("1E4AA8"), trim = H("FFD54A"), skin = H("B8784A"), cuirass = false, cape = false, cloth = H("F0E6CC"),
                armor = gold, weapon = P.Weapon.Bow, leather = H("8A5A2A"), eyes = H("3A2A1A") });
            var golem = Add("sand_golem", new P.HumanSpec { helm = P.Helm.None, bald = true, skin = H("C8A060"), brows = H("7A5A30"), cracks = true, glowEyes = true, magic = H("FFB03A"), bareLegs = true, cuirass = false,
                cape = false, skirt = false, cloth = H("A88048"), leather = H("7A5A30"), weapon = P.Weapon.None });
            golem.build.bulk = 1.35f;
            Add("cult_priest", new P.HumanSpec { helm = P.Helm.Nemes, helmMetal = gold, cape1 = H("1A1A1A"), trim = H("FFD54A"), skin = H("A86A40"), robe = true, cape = false, cuirass = false, cloth = H("2A2A3A"),
                armor = gold, weapon = P.Weapon.Staff, hilt = gold, magic = H("4AFF9A"), gem = H("3AE08A"), eyes = H("3A2A1A") });

            // ---- Asgard
            Add("draugr", new P.HumanSpec { helm = P.Helm.Horned, helmMetal = iron, armor = iron, skin = H("8A9AA8"), beard = true, hair = H("DDE6EE"), cloth = H("3A4A5A"), cape1 = H("2A3440"),
                weapon = P.Weapon.Axe, blade = ice, hilt = iron, glowEyes = true, magic = H("6AD0FF"), emblemBolt = false, gem = H("6AD0FF") });
            Add("rune_archer", new P.HumanSpec { helm = P.Helm.Hood, cape1 = H("2A5A8A"), cloth = H("3A6AA0"), trim = H("8FE0FF"), skin = H("E8C8A8"), cuirass = false, weapon = P.Weapon.Bow,
                armor = ice, leather = H("5A3A2A"), eyes = H("4AB0FF"), magic = H("8FE0FF") });
            var giant = Add("frost_giant", new P.HumanSpec { helm = P.Helm.None, beard = true, hair = H("EEF6FF"), brows = H("C8D8E8"), longHair = true, skin = H("9FC4E8"), bareLegs = true, cuirass = false, cape = false,
                cloth = H("5A6A86"), leather = H("4A3A30"), weapon = P.Weapon.Hammer, blade = ice, hilt = iron, eyes = H("2A6AC8") });
            giant.build.bulk = 1.4f;
            Add("ice_wraith", new P.HumanSpec { ghost = true, robe = true, cape = false, cuirass = false, helm = P.Helm.Hood, cape1 = H("5A8AB8"), cloth = H("8FC0E8"), trim = H("E8FBFF"),
                skin = H("D8EEFF"), glowEyes = true, magic = H("BFF0FF"), weapon = P.Weapon.None, armor = ice, gem = H("BFF0FF") });

            // ---- Realm of Titans
            var spawn = Add("titan_spawn", new P.HumanSpec { helm = P.Helm.None, bald = true, horns = H("FFD54A"), skin = H("9A8AB8"), brows = H("4A3A6A"), armor = new[] { H("3A2A10"), H("B88A2A"), H("FFE8A0") },
                cloth = H("4A3A7A"), cape1 = H("3A2A6A"), weapon = P.Weapon.Sword, blade = gold, hilt = iron, emblemBolt = false, glowEyes = true, magic = H("FFD54A"), gem = H("FFD54A") });
            spawn.build.bulk = 1.15f;
            Add("star_archer", new P.HumanSpec { helm = P.Helm.Hood, cape1 = H("2A2460"), cloth = H("3A3480"), trim = H("FFE68A"), skin = H("B8A8E0"), cuirass = false, weapon = P.Weapon.Bow,
                armor = violet, glowEyes = true, magic = H("FFE68A"), leather = H("3A2A4A") });
            var hek = Add("hekatoncheir", new P.HumanSpec { helm = P.Helm.None, bald = true, beard = true, hair = H("6A5A4A"), skin = H("B09A80"), extraArms = true, bareLegs = true, cuirass = false, cape = false,
                cloth = H("6A5A3A"), leather = H("4A3A2A"), weapon = P.Weapon.Hammer, blade = gold, hilt = iron, eyes = H("E0A030") });
            hek.build.bulk = 1.3f;
            Add("time_priest", new P.HumanSpec { helm = P.Helm.Hood, robe = true, cape = false, cuirass = false, beard = true, hair = H("EEEEF5"), cape1 = H("3A2A6A"), cloth = H("4A3A8A"), trim = H("FFD54A"),
                weapon = P.Weapon.Staff, armor = gold, hilt = gold, magic = H("FFE68A"), gem = H("FFD54A"), skin = H("E8C8A8") });

            // ---- Primordial Chaos
            Add("void_spawn", new P.HumanSpec { ghost = true, robe = true, cape = false, cuirass = false, helm = P.Helm.None, bald = true, horns = H("2A1A3A"), skin = H("6A4A9A"), brows = H("2A1A4A"),
                cloth = H("2A1A4A"), trim = H("C77DFF"), glowEyes = true, magic = H("D88BFF"), weapon = P.Weapon.None, armor = violet, gem = H("C77DFF") });
            Add("nyx_archer", new P.HumanSpec { helm = P.Helm.Hood, cape1 = H("1A1030"), cloth = H("2A1A48"), trim = H("C77DFF"), skin = H("8A78B8"), cuirass = false, weapon = P.Weapon.Bow,
                armor = violet, glowEyes = true, magic = H("D88BFF"), leather = H("2A1A2A") });
            var beh = Add("chaos_behemoth", new P.HumanSpec { helm = P.Helm.None, bald = true, horns = H("E0D0FF"), skin = H("5A3A7A"), brows = H("2A1A3A"), bareLegs = true, cuirass = false, cape = false,
                cloth = H("2A1A3A"), leather = H("2A1A2A"), weapon = P.Weapon.Axe, blade = violet, hilt = iron, glowEyes = true, magic = H("D88BFF") });
            beh.build.bulk = 1.45f;
            return d;
        }

        public static Dictionary<string, P.BeastSpec> EnemyBeasts()
        {
            var d = new Dictionary<string, P.BeastSpec>();
            void Add(string id, P.BeastSpec s) { s.id = id; d[id] = s; }
            Add("harpy", new P.BeastSpec { kind = P.Beast.Bird, body = H("B07A5A"), belly = H("E8C8A8"), wing = H("7A3A7A"), metal = P.Gold, eye = H("FF4A6A"), glow = H("FF6A9A") });
            Add("centaur_archer", new P.BeastSpec { kind = P.Beast.Hound, body = H("8A5A30"), belly = H("C8A070"), metal = P.Bronze, eye = H("FFD54A"), size = 0.95f, legLen = 1.55f,
                rider = new P.HumanSpec { noLegs = true, weapon = P.Weapon.Bow, helm = P.Helm.None, beard = true, hair = H("5A3A1A"), skin = H("D8A070"), cuirass = false, cape = false, cloth = H("3A7A3A"), armor = P.Bronze, leather = H("5A3A1A"), eyes = H("2A6A2A") } });
            Add("bone_bat", new P.BeastSpec { kind = P.Beast.Bat, undead = true, body = H("5A4E6A"), belly = H("E2DAC2"), wing = H("4A3E5A"), horn = H("E2DAC2"), eye = H("7CFF9A"), glow = H("7CFF9A") });
            Add("crab_knight", new P.BeastSpec { kind = P.Beast.Crab, body = H("E0603A"), wing = H("2A6AC8"), metal = P.Silver, eye = H("1A1A1A") });
            Add("eel_lancer", new P.BeastSpec { kind = P.Beast.Serpent, body = H("3A6AB8"), belly = H("BFE0FF"), wing = H("8FE0FF"), eye = H("FFE04A"), glow = H("8FFFF0") });
            Add("stymphalian_bird", new P.BeastSpec { kind = P.Beast.Bird, body = H("A86A2A"), belly = H("E8B070"), wing = H("C88A3A"), metal = P.Bronze, eye = H("FF4A1A"), glow = H("FFB03A") });
            Add("scarab_swarm", new P.BeastSpec { kind = P.Beast.Swarm, body = H("2A8A7A"), metal = P.Gold, eye = H("FFD54A"), glow = H("4AF0C8") });
            Add("frost_wolf", new P.BeastSpec { kind = P.Beast.Hound, body = H("C8DCEE"), belly = H("F4FAFF"), metal = new[] { H("2A4A6E"), H("8FC4F0"), H("F2FBFF") }, eye = H("4AB0FF"), glow = H("8FE0FF"), size = 0.95f });
            Add("chrono_wisp", new P.BeastSpec { kind = P.Beast.Orb, body = H("9A6AFF"), metal = P.Gold, glow = H("D8B0FF") });
            Add("chaos_hound", new P.BeastSpec { kind = P.Beast.Hound, body = H("3A2450"), belly = H("5A3A7A"), metal = new[] { H("24143E"), H("7A52C8"), H("E6D8FF") }, eye = H("D88BFF"), flaming = true, glow = H("C77DFF"), size = 0.95f });
            Add("erebus_bat", new P.BeastSpec { kind = P.Beast.Bat, body = H("4A2A6A"), belly = H("8A6AB0"), wing = H("5A2A8A"), horn = H("E0D0FF"), eye = H("FF6AE0"), glow = H("D88BFF") });
            return d;
        }

        /// <summary>World height for the painted figure (old pack figures were about 1.33 tall).</summary>
        public static float Height(string id) => id.Contains("titan") || id.Contains("golem") || id.Contains("emperor") ? 1.55f : 1.4f;
    }
}
