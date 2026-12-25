using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// The default game content. Used to generate ScriptableObject assets in the editor and as an
    /// in-memory fallback at runtime. Designers tune the generated assets afterwards.
    /// </summary>
    public static class DefaultContent
    {
        static Color C(string hex) => Palette.Hex(hex);

        public static GameDatabase Build()
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.name = "GameDatabase (runtime default)";
            db.config = ScriptableObject.CreateInstance<GameConfig>();
            db.config.name = "GameConfig";
            db.gods.AddRange(BuildGods());
            db.blessings.AddRange(BuildBlessings());
            db.chests.AddRange(BuildChests());
            db.worlds.AddRange(BuildWorlds());
            db.quests.AddRange(BuildQuests());
            db.achievements.AddRange(BuildAchievements());
            return db;
        }

        // ------------------------------------------------------------------ heroes

        static HeroDefinition H(GodId god, string name, Rarity r, CombatRole role, int mana,
            float hp, float dmg, float atkSpd, float range, float move, AttackStyle style, ProjectileStyle proj,
            HeroAbility ab, float v1, float v2, int everyN, string abName, string abDesc,
            BodyShape body, WeaponType weapon, Color primary, Color secondary, float size = 1f, bool flying = false,
            string desc = "")
        {
            var h = ScriptableObject.CreateInstance<HeroDefinition>();
            h.id = god.ToString().ToLowerInvariant() + "_" + name.ToLowerInvariant().Replace(' ', '_');
            h.name = h.id;
            h.displayName = name;
            h.god = god;
            h.rarity = r;
            h.role = role;
            h.manaCost = mana;
            h.summonCooldown = 1.5f + mana * 0.35f;
            h.health = hp;
            h.damage = dmg;
            h.attackSpeed = atkSpd;
            h.range = range;
            h.moveSpeed = move;
            h.critChance = 0.05f + (int)r * 0.02f;
            h.attackStyle = style;
            h.projectile = proj;
            h.ability = ab;
            h.abilityValue1 = v1;
            h.abilityValue2 = v2;
            h.abilityEveryNAttacks = everyN;
            h.abilityName = abName;
            h.abilityDescription = abDesc;
            h.description = desc;
            h.targeting = role == CombatRole.Assassin ? TargetPriority.Backline : TargetPriority.Nearest;
            h.element = god switch { GodId.Zeus => Element.Lightning, GodId.Hades => Element.Undead, GodId.Poseidon => Element.Water, _ => Element.Physical };
            h.visual = new VisualSpec
            {
                body = body, weapon = weapon, primary = primary, secondary = secondary, size = size, flying = flying,
                glow = Palette.Of(r), skin = body == BodyShape.Skeleton || body == BodyShape.Ghost ? C("E7E2D3") : C("F6CFA9"),
                cape = r >= Rarity.Epic, crown = r == Rarity.Legendary,
            };
            // Hero & Effects pack art (Resources/Characters/Heroes/<id>_AnimSet); missing set = procedural rig.
            if (god == GodId.Zeus || god == GodId.Hades || god == GodId.Poseidon) h.visual.animSet = "Heroes/" + h.id;
            return h;
        }

        static HeroDefinition Sec(this HeroDefinition h, HeroAbility ab, float v1, float v2 = 0)
        {
            h.secondary = ab; h.secondaryValue1 = v1; h.secondaryValue2 = v2; return h;
        }

        static HeroDefinition Units(this HeroDefinition h, int n) { h.unitsPerSummon = n; return h; }
        static HeroDefinition Target(this HeroDefinition h, TargetPriority t) { h.targeting = t; return h; }

        static List<HeroDefinition> ZeusHeroes()
        {
            var g = GodId.Zeus;
            Color blue = C("2F6FE0"), gold = C("F7C948"), white = C("E8F1FF"), sky = C("7CC4FF"), storm = C("4B5BA8");
            return new List<HeroDefinition>
            {
                H(g, "Thunder Knight", Rarity.Rare, CombatRole.Tank, 3, 510, 28, 0.9f, 0.9f, 1.5f, AttackStyle.Melee, ProjectileStyle.Arrow,
                    HeroAbility.ShieldAllies, 0.12f, 1.8f, 5, "Aegis Charge", "Every 5th strike shields nearby allies for 12% of their max health.",
                    BodyShape.Knight, WeaponType.Sword, blue, gold, 1f, false, "Olympus' front-line guard in storm-forged plate."),
                H(g, "Storm Archer", Rarity.Rare, CombatRole.RangedDPS, 2, 230, 29, 1.1f, 4.2f, 1.6f, AttackStyle.Projectile, ProjectileStyle.Arrow,
                    HeroAbility.Multishot, 2, 0, 4, "Volley", "Every 4th shot fires 2 extra charged arrows.",
                    BodyShape.Archer, WeaponType.Bow, sky, white, 0.95f, false, "Swift marksman whose arrows crackle with static."),
                H(g, "Thunder Mage", Rarity.SuperRare, CombatRole.Mage, 4, 260, 42, 0.75f, 3.8f, 1.4f, AttackStyle.Beam, ProjectileStyle.Bolt,
                    HeroAbility.ChainLightning, 3, 0.7f, 0, "Arc Lightning", "Bolts jump to 3 more enemies for 70% damage.",
                    BodyShape.Mage, WeaponType.Staff, storm, sky, 1f, false, "Channels the raw storm through a crystal staff."),
                H(g, "Storm Eagle", Rarity.SuperRare, CombatRole.Assassin, 3, 290, 36, 1.4f, 0.8f, 2.9f, AttackStyle.Melee, ProjectileStyle.Feather,
                    HeroAbility.Dash, 0, 0, 6, "Dive Strike", "Dives onto the enemy back line. Repeats every 6 attacks.",
                    BodyShape.Bird, WeaponType.Claws, white, gold, 0.9f, true, "Zeus' sacred eagle hunts the weakest prey.")
                    .Sec(HeroAbility.StunHit, 0.4f),
                H(g, "Lightning Golem", Rarity.Epic, CombatRole.Tank, 5, 1750, 54, 0.6f, 1.0f, 1.0f, AttackStyle.Melee, ProjectileStyle.Arrow,
                    HeroAbility.Thorns, 0.35f, 0, 0, "Static Hull", "Reflects 35% of melee damage taken.",
                    BodyShape.Golem, WeaponType.None, C("5B6C9E"), sky, 1.35f, false, "A walking storm cloud bound in marble.")
                    .Sec(HeroAbility.Cleave, 1.4f, 0.6f),
                H(g, "Divine Guardian", Rarity.Epic, CombatRole.Support, 4, 800, 32, 0.8f, 2.6f, 1.3f, AttackStyle.Projectile, ProjectileStyle.Spear,
                    HeroAbility.ShieldAllies, 0.2f, 2.6f, 3, "Sacred Bulwark", "Every 3rd attack shields allies for 20% of max health.",
                    BodyShape.Knight, WeaponType.Spear, white, gold, 1.05f, false, "Temple sentinel blessed with an unbreakable aegis.")
                    .Sec(HeroAbility.Taunt, 2f),
                H(g, "Thunder Hydra", Rarity.Mythic, CombatRole.Mage, 6, 1250, 55, 1.0f, 3.6f, 1.1f, AttackStyle.Projectile, ProjectileStyle.Bolt,
                    HeroAbility.Multishot, 2, 0, 0, "Three Heads", "Every attack hits 3 different enemies.",
                    BodyShape.Hydra, WeaponType.None, C("3D5AFE"), sky, 1.4f, false, "Each head breathes a different storm.")
                    .Sec(HeroAbility.StunHit, 0.25f),
                H(g, "Sky Titan", Rarity.Mythic, CombatRole.Tank, 7, 3100, 96, 0.5f, 1.3f, 0.9f, AttackStyle.Melee, ProjectileStyle.Arrow,
                    HeroAbility.Cleave, 2.0f, 1.0f, 0, "Heaven Splitter", "Every blow crushes all enemies around the target.",
                    BodyShape.Titan, WeaponType.Hammer, C("8EA2D8"), gold, 1.7f, false, "A titan who chose to defend Olympus.")
                    .Sec(HeroAbility.Knockback, 1.0f),
                H(g, "Storm Dragon", Rarity.Legendary, CombatRole.RangedDPS, 8, 2200, 90, 0.8f, 3.6f, 1.4f, AttackStyle.Projectile, ProjectileStyle.Bolt,
                    HeroAbility.Splash, 1.6f, 0.8f, 0, "Tempest Breath", "Lightning breath explodes on impact.",
                    BodyShape.Dragon, WeaponType.None, C("2541B2"), C("9BE7FF"), 1.6f, true, "Ancient dragon of the high storms.")
                    .Sec(HeroAbility.ChainLightning, 2, 0.5f),
                H(g, "Divine Phoenix", Rarity.Legendary, CombatRole.Healer, 7, 1350, 48, 0.9f, 3.2f, 1.6f, AttackStyle.Projectile, ProjectileStyle.Fireball,
                    HeroAbility.HealAllies, 1.4f, 3.2f, 2, "Sunfire Mend", "Every 2nd attack heals nearby allies.",
                    BodyShape.Bird, WeaponType.None, C("FF8A3D"), C("FFE066"), 1.35f, true, "Reborn in golden flame from Zeus' altar.")
                    .Sec(HeroAbility.Rebirth, 1.5f),
            };
        }

        static List<HeroDefinition> HadesHeroes()
        {
            var g = GodId.Hades;
            Color bone = C("E7E2D3"), soul = C("62F5B5"), dark = C("2B2340"), purple = C("7C3AED"), ember = C("FF6B3D");
            return new List<HeroDefinition>
            {
                H(g, "Skeleton Warrior", Rarity.Rare, CombatRole.MeleeDPS, 2, 330, 27, 1.0f, 0.85f, 1.6f, AttackStyle.Melee, ProjectileStyle.Bone,
                    HeroAbility.ReviveOnce, 0.4f, 0, 0, "Restless Bones", "Reassembles once after death with 40% health. Summons 2.",
                    BodyShape.Skeleton, WeaponType.Sword, bone, dark, 0.9f, false, "Cheap, numerous and annoyingly persistent.").Units(2),
                H(g, "Soul Archer", Rarity.Rare, CombatRole.RangedDPS, 3, 230, 30, 1.0f, 4.2f, 1.5f, AttackStyle.Projectile, ProjectileStyle.Bone,
                    HeroAbility.CurseHit, 0.2f, 3f, 0, "Soul Mark", "Cursed targets take 20% more damage for 3s.",
                    BodyShape.Skeleton, WeaponType.Bow, bone, soul, 0.95f, false, "Fires arrows carved from the souls of the damned."),
                H(g, "Necromancer", Rarity.SuperRare, CombatRole.Summoner, 4, 280, 34, 0.8f, 3.4f, 1.3f, AttackStyle.Projectile, ProjectileStyle.Orb,
                    HeroAbility.Summon, 1, 0.7f, 5, "Raise Dead", "Every 5th attack raises a short-lived skeleton.",
                    BodyShape.Mage, WeaponType.Staff, dark, soul, 1f, false, "Speaks the forbidden names of the dead."),
                H(g, "Hellhound", Rarity.SuperRare, CombatRole.MeleeDPS, 3, 360, 34, 1.3f, 0.8f, 2.6f, AttackStyle.Melee, ProjectileStyle.Fireball,
                    HeroAbility.BurnHit, 0.35f, 3f, 0, "Hellfire Bite", "Bites set enemies ablaze.",
                    BodyShape.Beast, WeaponType.Claws, C("3B1F2B"), ember, 0.95f, false, "Faster than mortal fear."),
                H(g, "Shadow Reaper", Rarity.Epic, CombatRole.Assassin, 4, 420, 58, 1.1f, 0.9f, 2.4f, AttackStyle.Melee, ProjectileStyle.Bone,
                    HeroAbility.Execute, 0.2f, 0, 0, "Final Harvest", "Instantly kills non-boss enemies below 20% health.",
                    BodyShape.Ghost, WeaponType.Scythe, C("1E1B2E"), purple, 1.05f, true, "Collects what is owed to the Underworld.")
                    .Sec(HeroAbility.Dash, 0),
                H(g, "Death Knight", Rarity.Epic, CombatRole.Tank, 5, 1750, 52, 0.75f, 1.0f, 1.2f, AttackStyle.Melee, ProjectileStyle.Bone,
                    HeroAbility.Lifesteal, 0.28f, 0, 0, "Soul Drinker", "Heals for 28% of damage dealt.",
                    BodyShape.Knight, WeaponType.Sword, C("2A2A3A"), soul, 1.15f, false, "A fallen champion bound to Hades' will.")
                    .Sec(HeroAbility.Taunt, 2.2f),
                H(g, "Cerberus", Rarity.Mythic, CombatRole.MeleeDPS, 6, 2200, 90, 1.0f, 1.1f, 1.8f, AttackStyle.Melee, ProjectileStyle.Fireball,
                    HeroAbility.Cleave, 1.6f, 0.75f, 0, "Three Jaws", "Each bite strikes all nearby enemies.",
                    BodyShape.Beast, WeaponType.Claws, C("2E1A24"), ember, 1.5f, false, "The guardian of the gate, now unleashed.")
                    .Sec(HeroAbility.BurnHit, 0.3f, 3f),
                H(g, "Bone Titan", Rarity.Mythic, CombatRole.Tank, 7, 3500, 94, 0.5f, 1.3f, 0.85f, AttackStyle.Melee, ProjectileStyle.Bone,
                    HeroAbility.Summon, 2, 0.7f, 5, "Ossuary", "Every 5th slam raises 2 short-lived skeletons.",
                    BodyShape.Titan, WeaponType.Hammer, bone, soul, 1.7f, false, "Built from the bones of a thousand armies.")
                    .Sec(HeroAbility.Thorns, 0.25f),
                H(g, "Undead Dragon", Rarity.Legendary, CombatRole.RangedDPS, 8, 2750, 116, 0.8f, 3.6f, 1.4f, AttackStyle.Projectile, ProjectileStyle.Orb,
                    HeroAbility.Splash, 1.7f, 0.75f, 0, "Plague Breath", "Toxic breath explodes and poisons the area.",
                    BodyShape.Dragon, WeaponType.None, C("3A3550"), soul, 1.6f, true, "Death could not keep it from the sky.")
                    .Sec(HeroAbility.PoisonHit, 0.4f, 4f),
                H(g, "Soul Emperor", Rarity.Legendary, CombatRole.Summoner, 8, 2500, 96, 0.85f, 3.4f, 1.2f, AttackStyle.Beam, ProjectileStyle.Orb,
                    HeroAbility.ChainLightning, 3, 0.65f, 0, "Soul Chain", "Soul beams chain between 4 enemies.",
                    BodyShape.Emperor, WeaponType.Staff, C("1B1530"), soul, 1.3f, false, "Rules the souls Hades does not bother with.")
                    .Sec(HeroAbility.Summon, 2, 0.8f),
            };
        }

        static List<HeroDefinition> PoseidonHeroes()
        {
            var g = GodId.Poseidon;
            Color teal = C("0EA5A4"), deep = C("0B3B66"), coral = C("FF7A7A"), pearl = C("E9FBFF"), aqua = C("5EEAD4"), gold = C("F5C451");
            return new List<HeroDefinition>
            {
                H(g, "Ocean Warrior", Rarity.Rare, CombatRole.MeleeDPS, 2, 460, 31, 1.0f, 0.9f, 1.6f, AttackStyle.Melee, ProjectileStyle.Water,
                    HeroAbility.Knockback, 0.6f, 0, 3, "Riptide Strike", "Every 3rd strike knocks the enemy back.",
                    BodyShape.Knight, WeaponType.Spear, teal, gold, 1f, false, "Shield-wall fighter of the Atlantean guard."),
                H(g, "Coral Archer", Rarity.Rare, CombatRole.RangedDPS, 3, 220, 28, 1.05f, 4.2f, 1.5f, AttackStyle.Projectile, ProjectileStyle.Arrow,
                    HeroAbility.SlowHit, 0.3f, 2f, 0, "Coral Barbs", "Arrows slow enemies by 30% for 2s.",
                    BodyShape.Archer, WeaponType.Bow, coral, pearl, 0.95f, false, "Her coral arrows never miss a tide."),
                H(g, "Tide Mage", Rarity.SuperRare, CombatRole.Healer, 4, 290, 28, 0.85f, 3.4f, 1.3f, AttackStyle.Projectile, ProjectileStyle.Water,
                    HeroAbility.HealAllies, 1.6f, 2.8f, 2, "Healing Tide", "Every 2nd cast heals nearby allies.",
                    BodyShape.Mage, WeaponType.Staff, deep, aqua, 1f, false, "Bends the healing waters of the deep."),
                H(g, "Sea Serpent", Rarity.SuperRare, CombatRole.RangedDPS, 4, 430, 46, 0.9f, 3.6f, 1.5f, AttackStyle.Projectile, ProjectileStyle.Water,
                    HeroAbility.Pierce, 2, 0, 0, "Pressure Jet", "Water jets pierce through 2 enemies.",
                    BodyShape.Serpent, WeaponType.None, C("14B8A6"), C("FDE68A"), 1.1f, false, "Coils, waits, then fires."),
                H(g, "Water Golem", Rarity.Epic, CombatRole.Tank, 5, 1700, 49, 0.7f, 1.0f, 1.0f, AttackStyle.Melee, ProjectileStyle.Water,
                    HeroAbility.Taunt, 2.4f, 0, 0, "Undertow", "Pulls enemy attention to itself.",
                    BodyShape.Golem, WeaponType.None, C("38BDF8"), pearl, 1.35f, false, "A living wave that refuses to break.")
                    .Sec(HeroAbility.SlowHit, 0.35f, 2.5f),
                H(g, "Trident Guardian", Rarity.Epic, CombatRole.Support, 5, 1000, 45, 0.9f, 1.4f, 1.3f, AttackStyle.Melee, ProjectileStyle.Spear,
                    HeroAbility.RallyAura, 0.25f, 2.6f, 0, "War Conch", "Nearby allies attack 25% faster.",
                    BodyShape.Knight, WeaponType.Trident, deep, gold, 1.1f, false, "Keeper of the sacred trident vault.")
                    .Sec(HeroAbility.Knockback, 0.5f),
                H(g, "Abyssal Hydra", Rarity.Mythic, CombatRole.Mage, 6, 1150, 46, 1.0f, 3.6f, 1.1f, AttackStyle.Projectile, ProjectileStyle.Water,
                    HeroAbility.Multishot, 2, 0, 0, "Abyssal Heads", "Every attack hits 3 enemies.",
                    BodyShape.Hydra, WeaponType.None, C("0F4C5C"), aqua, 1.4f, false, "Sleeps beneath the trench. Rarely.")
                    .Sec(HeroAbility.PoisonHit, 0.3f, 3f),
                H(g, "Leviathan", Rarity.Mythic, CombatRole.Tank, 7, 2800, 85, 0.55f, 1.4f, 0.9f, AttackStyle.Melee, ProjectileStyle.Water,
                    HeroAbility.Cleave, 2.0f, 0.9f, 0, "Tidal Crush", "Crushes every enemy around its target.",
                    BodyShape.Serpent, WeaponType.None, C("0B3B66"), C("67E8F9"), 1.75f, false, "The sea itself, given teeth.")
                    .Sec(HeroAbility.Knockback, 1.2f),
                H(g, "Kraken", Rarity.Legendary, CombatRole.Tank, 8, 3400, 76, 0.75f, 1.6f, 0.9f, AttackStyle.Melee, ProjectileStyle.Water,
                    HeroAbility.Cleave, 2.2f, 0.8f, 0, "Eight Arms", "Tentacles slam every enemy in reach.",
                    BodyShape.Kraken, WeaponType.None, C("7C2D5A"), C("F9A8D4"), 1.7f, false, "Tamed by Poseidon, feared by everyone else.")
                    .Sec(HeroAbility.StunHit, 0.6f),
                H(g, "Ocean Emperor", Rarity.Legendary, CombatRole.Support, 8, 1700, 62, 0.85f, 3.4f, 1.2f, AttackStyle.Projectile, ProjectileStyle.Water,
                    HeroAbility.FreezeHit, 1.2f, 0, 3, "Abyssal Frost", "Every 3rd attack freezes the target.",
                    BodyShape.Emperor, WeaponType.Trident, C("0E4D92"), gold, 1.3f, false, "Lord of drowned kingdoms.")
                    .Sec(HeroAbility.ShieldAllies, 0.15f, 3f),
            };
        }

        static readonly Dictionary<GodId, string[]> FutureHeroNames = new Dictionary<GodId, string[]>
        {
            { GodId.Ares, new[] { "Spartan Hoplite", "Flame Slinger", "War Priest", "Blaze Hound", "Bronze Colossus", "Phalanx Captain", "Fire Chimera", "War Titan", "Inferno Drake", "Lord of Battle" } },
            { GodId.Athena, new[] { "Shield Maiden", "Owl Scout", "Oracle", "Sentinel Lion", "Marble Guardian", "Aegis Bearer", "Wisdom Sphinx", "Pallas Colossus", "Golden Owl", "Champion of Athens" } },
            { GodId.Anubis, new[] { "Tomb Guard", "Desert Archer", "Hex Priest", "Jackal Runner", "Sand Golem", "Mummy Lord", "Scarab Swarm", "Obelisk Titan", "Sphinx Ancient", "Pharaoh Eternal" } },
            { GodId.Thor, new[] { "Viking Raider", "Rune Thrower", "Storm Skald", "Thunder Goat", "Iron Berserker", "Shield Jarl", "Frost Giant", "Mountain Thane", "Jormungandr Spawn", "Hammer Lord" } },
            { GodId.Loki, new[] { "Trickster", "Mirror Archer", "Illusionist", "Shade Fox", "Mask Golem", "Twin Phantom", "Chaos Wolf", "Shapeshifter", "Fenrir", "King of Lies" } },
            { GodId.Odin, new[] { "Einherjar", "Raven Archer", "Rune Seer", "Sleipnir Rider", "Valkyrie", "Ancient Ent", "Huginn and Muninn", "Allfather Guard", "Yggdrasil Wyrm", "Grand Valkyrie" } },
            { GodId.Kronos, new[] { "Hourglass Soldier", "Chrono Archer", "Time Weaver", "Sand Runner", "Clockwork Golem", "Eon Guardian", "Paradox Hydra", "Titan of Ages", "Epoch Dragon", "Lord of Time" } },
        };

        static List<HeroDefinition> FutureHeroes(GodId god, Color a, Color b)
        {
            var names = FutureHeroNames[god];
            var roles = new[] { CombatRole.Tank, CombatRole.RangedDPS, CombatRole.Mage, CombatRole.Assassin, CombatRole.Tank, CombatRole.Support, CombatRole.MeleeDPS, CombatRole.Tank, CombatRole.RangedDPS, CombatRole.Summoner };
            var bodies = new[] { BodyShape.Knight, BodyShape.Archer, BodyShape.Mage, BodyShape.Beast, BodyShape.Golem, BodyShape.Knight, BodyShape.Beast, BodyShape.Titan, BodyShape.Dragon, BodyShape.Emperor };
            var weapons = new[] { WeaponType.Sword, WeaponType.Bow, WeaponType.Staff, WeaponType.Claws, WeaponType.None, WeaponType.Shield, WeaponType.Claws, WeaponType.Hammer, WeaponType.None, WeaponType.Staff };
            var list = new List<HeroDefinition>();
            for (int i = 0; i < 10; i++)
            {
                var r = (Rarity)(i / 2);
                bool ranged = roles[i] == CombatRole.RangedDPS || roles[i] == CombatRole.Mage || roles[i] == CombatRole.Summoner;
                float mult = 1f + (int)r * 0.9f;
                list.Add(H(god, names[i], r, roles[i], 2 + (int)r * 1 + (i % 2), (ranged ? 240 : 600) * mult, (ranged ? 32 : 30) * mult, 0.9f,
                    ranged ? 3.8f : 1f, 1.4f, ranged ? AttackStyle.Projectile : AttackStyle.Melee, ProjectileStyle.Orb,
                    HeroAbility.None, 0, 0, 0, "Coming soon", "Ability will be revealed when this god is released.",
                    bodies[i], weapons[i], a, b, 1f + (int)r * 0.12f, bodies[i] == BodyShape.Dragon));
            }
            return list;
        }

        // ------------------------------------------------------------------ gods

        static GodDefinition God(GodId id, string name, string title, Element el, int cost, bool playable, Color theme, Color accent, Color top, Color bottom)
        {
            var g = ScriptableObject.CreateInstance<GodDefinition>();
            g.id = id; g.name = "God_" + id; g.displayName = name; g.title = title; g.element = el; g.unlockCostCrystals = cost; g.playable = playable;
            g.themeColor = theme; g.accentColor = accent; g.backgroundTop = top; g.backgroundBottom = bottom;
            g.visual = new VisualSpec { body = BodyShape.Emperor, primary = theme, secondary = accent, glow = theme, size = 1.6f, crown = true, cape = true };
            g.evolutionPerks = new[]
            {
                "Mortal God: passive, active ability and ultimate.",
                "Awakened God: +15% stats, divine aura and 5% faster ultimate recharge.",
                "Ascended God: empowered active ability and halo of light.",
                "Supreme God: empowered ultimate and the supreme crown.",
            };
            return g;
        }

        static List<GodDefinition> BuildGods()
        {
            var list = new List<GodDefinition>();

            var zeus = God(GodId.Zeus, "ZEUS", "King of Olympus", Element.Lightning, 0, true, C("3B82F6"), C("FACC15"), C("4F7DF0"), C("101B45"));
            zeus.lore = "Ruler of the sky. His storms answer only to him.";
            zeus.health = 2900; zeus.damage = 55; zeus.attackSpeed = 1.15f; zeus.range = 6.8f; zeus.projectile = ProjectileStyle.Bolt;
            zeus.passive = new GodPassiveSpec { type = GodPassiveType.StaticCharge, name = "Static Charge", value1 = 2, value2 = 0.25f, description = "Zeus' bolts chain to 2 extra enemies for 25% damage." };
            zeus.active = new GodAbilitySpec { type = GodAbilityType.Thunderbolt, name = "Thunderbolt", cooldown = 12f, power = 4.5f, radius = 1.8f, duration = 1.2f, description = "Calls down a massive bolt that damages and stuns enemies in an area." };
            zeus.ultimate = new GodAbilitySpec { type = GodAbilityType.WrathOfOlympus, name = "Wrath of Olympus", cooldown = 75f, power = 4.6f, radius = 0, duration = 3f, description = "A storm of lightning strikes random enemies for 3 seconds. Bosses lose at most 20% of their health." };
            zeus.visual.body = BodyShape.Emperor; zeus.visual.weapon = WeaponType.Bolt; zeus.visual.primary = C("F1F5FF"); zeus.visual.secondary = C("FACC15"); zeus.visual.glow = C("7DD3FC"); zeus.visual.animSet = "Zeus";
            zeus.heroes = ZeusHeroes();
            list.Add(zeus);

            var hades = God(GodId.Hades, "HADES", "Lord of the Underworld", Element.Undead, 500, true, C("7C3AED"), C("34D399"), C("3B1F5C"), C("0C0814"));
            hades.lore = "Every soul eventually comes home to him.";
            hades.health = 2900; hades.damage = 56; hades.attackSpeed = 1.0f; hades.range = 6.3f; hades.projectile = ProjectileStyle.Orb;
            hades.passive = new GodPassiveSpec { type = GodPassiveType.SoulReap, name = "Soul Reap", value1 = 0.2f, value2 = 0.85f, description = "Slain enemies have a 20% chance to rise as skeletons that fight for Hades for 14 seconds." };
            hades.active = new GodAbilitySpec { type = GodAbilityType.GraspOfTheDead, name = "Grasp of the Dead", cooldown = 12f, power = 1.9f, radius = 2.2f, duration = 2.5f, description = "Skeletal hands erupt, rooting and poisoning enemies in an area." };
            hades.ultimate = new GodAbilitySpec { type = GodAbilityType.ArmyOfTheDamned, name = "Army of the Damned", cooldown = 90f, power = 2.5f, duration = 3f, radius = 0, description = "Raises 6 empowered skeletons for 18 seconds and drains life from every enemy." };
            hades.visual.weapon = WeaponType.Scythe; hades.visual.primary = C("2B2340"); hades.visual.secondary = C("34D399"); hades.visual.glow = C("A78BFA"); hades.visual.horns = true; hades.visual.animSet = "Hades";
            hades.heroes = HadesHeroes();
            list.Add(hades);

            // Poseidon is fully built but held back for a later update: locked, shown as COMING SOON
            var pos = God(GodId.Poseidon, "POSEIDON", "Lord of the Seas", Element.Water, 750, false, C("06B6D4"), C("FDE68A"), C("0E7490"), C("031B2E"));
            pos.lore = "The ocean rises when he is angry. He is often angry.";
            pos.health = 3100; pos.damage = 54; pos.attackSpeed = 1.05f; pos.range = 6.5f; pos.projectile = ProjectileStyle.Water;
            pos.passive = new GodPassiveSpec { type = GodPassiveType.TidalBlessing, name = "Tidal Blessing", value1 = 0.009f, value2 = 0.2f, description = "Heroes regenerate 0.9% health per second. Poseidon's attacks slow by 20%." };
            pos.active = new GodAbilitySpec { type = GodAbilityType.TidalWave, name = "Tidal Wave", cooldown = 13f, power = 2.4f, radius = 1.4f, duration = 1.6f, description = "A great wave sweeps up the field, damaging and pushing back every enemy it hits." };
            pos.ultimate = new GodAbilitySpec { type = GodAbilityType.Maelstrom, name = "Maelstrom", cooldown = 80f, power = 5f, duration = 3f, description = "A vast whirlpool freezes all enemies and crushes them with the weight of the sea." };
            pos.visual.weapon = WeaponType.Trident; pos.visual.primary = C("0E4D92"); pos.visual.secondary = C("FDE68A"); pos.visual.glow = C("67E8F9");
            pos.heroes = PoseidonHeroes();
            list.Add(pos);

            void Future(GodId id, string name, string title, Element el, int cost, string theme, string accent, string top, string bottom, string passive, string active, string ult, WeaponType w)
            {
                var g = God(id, name, title, el, cost, false, C(theme), C(accent), C(top), C(bottom));
                g.lore = "Coming in a future update.";
                g.passive = new GodPassiveSpec { type = GodPassiveType.Generic, name = passive, description = passive };
                g.active = new GodAbilitySpec { type = GodAbilityType.Generic, name = active, description = active };
                g.ultimate = new GodAbilitySpec { type = GodAbilityType.Generic, name = ult, description = ult };
                g.visual.weapon = w;
                g.heroes = FutureHeroes(id, C(theme), C(accent));
                list.Add(g);
            }

            Future(GodId.Ares, "ARES", "God of War", Element.Fire, 1000, "DC2626", "F59E0B", "7F1D1D", "1C0A0A", "Bloodlust", "Spear of Ruin", "Endless War", WeaponType.Spear);
            Future(GodId.Athena, "ATHENA", "Goddess of Wisdom", Element.Protection, 1250, "E5E7EB", "FBBF24", "6B7280", "111827", "Aegis", "Owl Sight", "Parthenon Shield", WeaponType.Shield);
            Future(GodId.Anubis, "ANUBIS", "Guardian of the Dead", Element.Curse, 1500, "CA8A04", "1E3A8A", "854D0E", "1C1305", "Weighing of Hearts", "Sand Curse", "Judgment of Duat", WeaponType.Staff);
            Future(GodId.Thor, "THOR", "God of Thunder", Element.Thunder, 2000, "1D4ED8", "E11D48", "1E3A8A", "0A0F24", "Mjolnir's Echo", "Hammer Throw", "Ragnarok Strike", WeaponType.Hammer);
            Future(GodId.Loki, "LOKI", "God of Mischief", Element.Illusion, 2500, "16A34A", "EAB308", "14532D", "05140A", "Mirror Image", "Trickster's Swap", "Grand Illusion", WeaponType.Orb);
            Future(GodId.Odin, "ODIN", "The Allfather", Element.Arcane, 3000, "6366F1", "CBD5E1", "312E81", "0B0A24", "Ravens' Wisdom", "Gungnir", "Twilight Runes", WeaponType.Spear);
            Future(GodId.Kronos, "KRONOS", "Titan of Time", Element.Time, 3500, "D97706", "A78BFA", "78350F", "1A0F05", "Borrowed Time", "Rewind", "Age of Stone", WeaponType.Scythe);
            return list;
        }

        // ------------------------------------------------------------------ blessings

        static BlessingDefinition B(string name, string desc, Rarity r, BlessingEffect e, float v, int stacks = 3, string glyph = "✦", GodId? god = null)
        {
            var b = ScriptableObject.CreateInstance<BlessingDefinition>();
            b.id = name.ToLowerInvariant().Replace(' ', '_').Replace("'", "");
            b.name = "Blessing_" + b.id;
            b.displayName = name; b.description = desc; b.rarity = r; b.effect = e; b.value = v; b.maxStacks = stacks; b.glyph = glyph;
            if (god.HasValue) { b.hasGodRestriction = true; b.exclusiveGod = god.Value; }
            return b;
        }

        static List<BlessingDefinition> BuildBlessings() => new List<BlessingDefinition>
        {
            // Core ranks (caps from the Divine Progression design)
            B("Heroic Might", "+{0}% hero damage", Rarity.Rare, BlessingEffect.HeroDamagePct, 8, 5, "⚔"),
            B("Wrath of the Gods", "+{0}% god damage", Rarity.Rare, BlessingEffect.GodDamagePct, 8, 5, "⚡"),
            B("Giant Army", "+{0}% hero max health", Rarity.Rare, BlessingEffect.HeroHealthPct, 10, 5, "▲"),
            B("Titan Blood", "+{0}% god max health", Rarity.Rare, BlessingEffect.GodHealthPct, 10, 5, "♥"),
            B("Eternal Rage", "+{0}% hero attack speed", Rarity.SuperRare, BlessingEffect.AttackSpeedPct, 5, 5, "»"),
            B("Mana Overflow", "+{0}% mana regeneration", Rarity.SuperRare, BlessingEffect.ManaRegenPct, 5, 4, "✧"),
            B("Ascension", "-{0}% ultimate recharge time", Rarity.SuperRare, BlessingEffect.UltChargePct, 5, 3, "☀"),
            B("Critical Army", "+{0}% hero critical chance", Rarity.SuperRare, BlessingEffect.CritChance, 3, 5, "✸"),
            B("Vampiric Pact", "Heroes heal for {0}% of damage dealt", Rarity.Epic, BlessingEffect.Lifesteal, 2, 5, "♥"),
            B("Aegis Ward", "Your god and heroes take {0}% less damage", Rarity.SuperRare, BlessingEffect.DamageReduction, 4, 5, "◈"),
            // Army composition
            B("Bulwark of Ajax", "Tanks gain +{0}% max health", Rarity.SuperRare, BlessingEffect.TankHealthPct, 12, 3, "◈"),
            B("Eagle Eye", "Archers, mages and summoners deal +{0}% damage", Rarity.SuperRare, BlessingEffect.RangedDamagePct, 8, 3, "➶"),
            B("Asclepius' Gift", "Heals and shields from your heroes are {0}% stronger", Rarity.SuperRare, BlessingEffect.HealingPct, 12, 3, "✚"),
            B("Wings of Nike", "Flying heroes gain +{0}% damage and attack speed", Rarity.SuperRare, BlessingEffect.FlyingPct, 8, 3, "➶"),
            B("Elemental Resonance", "Enemies that burn, freeze, are poisoned, slowed, stunned or cursed take +{0}% damage", Rarity.Epic, BlessingEffect.ElementalResonance, 6, 3, "✦"),
            B("Phalanx", "With a front-liner, a ranged hero and a healer or support alive, all heroes deal +{0}% damage and take that much less", Rarity.Epic, BlessingEffect.Phalanx, 5, 3, "⚔"),
            B("Humble Heroes", "Rare and Super Rare heroes gain +{0}% damage and health", Rarity.SuperRare, BlessingEffect.HumbleHeroes, 10, 3, "✦"),
            B("Legendary Awakening", "Legendary heroes deal +{0}% damage", Rarity.Epic, BlessingEffect.LegendaryAwakening, 12, 2, "♛"),
            // Offence
            B("Divine Lightning", "+{0}% lightning damage", Rarity.SuperRare, BlessingEffect.ElementDamagePct, 6, 3, "ϟ"),
            B("Chain Reaction", "Lightning jumps to {0} more enemies", Rarity.Epic, BlessingEffect.ChainJumps, 1, 2, "ϟ"),
            B("Brutal Strikes", "+{0}% critical damage", Rarity.SuperRare, BlessingEffect.CritDamage, 12, 3, "✸"),
            B("Final Judgment", "Normal enemies below {0}% health are executed", Rarity.Mythic, BlessingEffect.ExecuteThreshold, 4, 2, "☠"),
            B("Greek Fire", "Hero attacks burn for {0}% of their damage per second", Rarity.SuperRare, BlessingEffect.BurnOnHit, 6, 3, "♨"),
            B("Hydra Venom", "Hero attacks poison for {0}% of their damage per second", Rarity.SuperRare, BlessingEffect.PoisonOnHit, 6, 3, "☣"),
            B("Thorned Armor", "Heroes reflect {0}% of melee damage", Rarity.SuperRare, BlessingEffect.Thorns, 8, 3, "✷"),
            // Defence and control
            B("Immortality", "Your god revives once per battle with {0}% health", Rarity.Legendary, BlessingEffect.GodRevive, 35, 1, "✚"),
            B("Divine Protection", "Every 10 seconds heroes gain a shield of {0}% max health", Rarity.Epic, BlessingEffect.PeriodicShield, 4, 3, "◈"),
            B("Healing Rain", "Every 8 seconds heroes heal {0}% of max health (your god a quarter of that)", Rarity.Epic, BlessingEffect.HealingRain, 3, 3, "☂"),
            B("Divine Regeneration", "Your god regenerates {0}% health per second", Rarity.SuperRare, BlessingEffect.GodRegen, 0.12f, 3, "✚"),
            B("Divine Resurrection", "Each fallen hero has a {0}% chance to revive, once", Rarity.Mythic, BlessingEffect.HeroResurrection, 10, 2, "✟"),
            B("Frozen Time", "Every 20 seconds all enemies freeze for {0}s", Rarity.Mythic, BlessingEffect.FrozenTime, 0.8f, 2, "❄"),
            B("Gorgon's Gaze", "Hero attacks slow enemies by {0}%", Rarity.Rare, BlessingEffect.SlowOnHit, 6, 3, "◎"),
            // Economy and utility
            B("Double Army", "{0}% chance to summon a second unit if Army Capacity allows", Rarity.Epic, BlessingEffect.ExtraSummonChance, 8, 3, "⚔"),
            B("Offering", "+{0} mana at the start of each wave", Rarity.Rare, BlessingEffect.StartMana, 0.5f, 3, "✧"),
            B("Soul Siphon", "Each kill restores {0} mana", Rarity.Epic, BlessingEffect.ManaOnKill, 0.04f, 3, "✧"),
            B("Swift Summons", "+{0}% faster summon cooldowns", Rarity.Rare, BlessingEffect.SummonCooldownPct, 8, 3, "◷"),
            B("Divine Focus", "-{0}% god ability cooldown", Rarity.SuperRare, BlessingEffect.AbilityCooldownPct, 5, 3, "◷"),
            B("Hermes' Sandals", "+{0}% hero movement speed", Rarity.Rare, BlessingEffect.MoveSpeedPct, 8, 3, "➶"),
            B("Far Sight", "+{0}% god attack range", Rarity.Rare, BlessingEffect.GodRangePct, 8, 2, "◎"),
            B("Golden Army", "+{0}% battle gold", Rarity.Rare, BlessingEffect.RewardPct, 10, 3, "◉"),
            B("Midas Touch", "Each kill grants +{0} gold", Rarity.Rare, BlessingEffect.GoldOnKill, 1, 3, "◉"),
            // God specific
            B("Storm Caller", "Every 6 seconds a bolt strikes a random enemy for {0}% god damage", Rarity.Epic, BlessingEffect.StormCaller, 70, 3, "ϟ", GodId.Zeus),
            B("Soul Harvest", "Soul Reap chance +{0}%", Rarity.Epic, BlessingEffect.SoulHarvest, 4, 3, "☠", GodId.Hades),
            B("Tidal Pulse", "Every 8 seconds a wave slows and pushes back enemies near your army ({0}% god damage)", Rarity.Epic, BlessingEffect.TidalPulse, 30, 3, "≋", GodId.Poseidon),
        };

        // ------------------------------------------------------------------ chests

        static ChestDefinition Chest(ChestId id, string name, int cost, int cards, int gMin, int gMax, float[] w, bool guarantee, Rarity min, string col, string acc,
            int shardsMin = 0, int shardsMax = 0, int crysMin = 0, int crysMax = 0, bool purchasable = true)
        {
            var c = ScriptableObject.CreateInstance<ChestDefinition>();
            c.id = id; c.name = "Chest_" + id; c.displayName = name; c.costCrystals = cost; c.cardCount = cards; c.goldMin = gMin; c.goldMax = gMax;
            c.rarityWeights = w; c.hasGuarantee = guarantee; c.guaranteedMinimum = min; c.color = C(col); c.accent = C(acc);
            c.shardsMin = shardsMin; c.shardsMax = shardsMax; c.crystalsMin = crysMin; c.crystalsMax = crysMax; c.purchasable = purchasable;
            return c;
        }

        static List<ChestDefinition> BuildChests() => new List<ChestDefinition>
        {
            Chest(ChestId.Basic, "Basic Chest", 50, 5, 80, 150, new float[] { 70, 22, 5, 2, 1 }, false, Rarity.Rare, "8B5A2B", "D6A35C"),
            Chest(ChestId.Royal, "Royal Chest", 150, 15, 250, 450, new float[] { 60, 27, 9, 3, 1 }, false, Rarity.Rare, "2563EB", "FCD34D"),
            Chest(ChestId.Epic, "Epic Chest", 300, 30, 500, 800, new float[] { 50, 30, 14, 4.5f, 1.5f }, true, Rarity.Epic, "7E22CE", "E9D5FF"),
            Chest(ChestId.Mythic, "Mythic Chest", 600, 50, 900, 1400, new float[] { 42, 30, 18, 7.5f, 2.5f }, true, Rarity.Mythic, "B91C1C", "FCA5A5", 2, 5),
            Chest(ChestId.Legendary, "Legendary Chest", 1000, 20, 1200, 2000, new float[] { 30, 30, 22, 12, 6 }, true, Rarity.Legendary, "CA8A04", "FEF08A", 4, 8),
            Chest(ChestId.God, "God Chest", 2000, 40, 2500, 4000, new float[] { 0, 30, 35, 22, 13 }, true, Rarity.Legendary, "F8FAFC", "FBBF24", 25, 40, 0, 0),
            Chest(ChestId.Battle, "Battle Chest", 0, 4, 40, 90, new float[] { 72, 21, 5, 1.5f, 0.5f }, false, Rarity.Rare, "0F766E", "5EEAD4", 0, 1, 0, 3, false),
            Chest(ChestId.Achievement, "Achievement Chest", 0, 10, 150, 300, new float[] { 55, 28, 12, 4, 1 }, true, Rarity.Epic, "9333EA", "FDE68A", 1, 3, 5, 15, false),
        };

        // ------------------------------------------------------------------ worlds

        static EnemySpec E(string name, EnemyArchetype a, float hp, float dmg, float spd, float range, float move, BodyShape body, WeaponType w, Color p, Color s,
            float size = 1f, AttackStyle style = AttackStyle.Melee, ProjectileStyle proj = ProjectileStyle.Arrow, int unlockStage = 0)
        {
            return new EnemySpec
            {
                id = name.ToLowerInvariant().Replace(' ', '_'), displayName = name, archetype = a, health = hp, damage = dmg, attackSpeed = spd, range = range,
                moveSpeed = move, attackStyle = style, projectile = proj, unlockStage = unlockStage,
                visual = new VisualSpec { body = body, weapon = w, primary = p, secondary = s, size = size, glow = Palette.Hex("FF5A5A"), flying = a == EnemyArchetype.Flyer, horns = a == EnemyArchetype.Brute },
            };
        }

        static WorldDefinition W(int index, string name, string desc, float diff, string top, string bottom, string ga, string gb, string acc, string fog, string fx,
            List<EnemySpec> enemies, BossSpec boss)
        {
            var w = ScriptableObject.CreateInstance<WorldDefinition>();
            w.index = index; w.name = "World_" + index + "_" + name.Replace(' ', '_'); w.displayName = name; w.description = desc; w.difficulty = diff;
            w.skyTop = C(top); w.skyBottom = C(bottom); w.groundA = C(ga); w.groundB = C(gb); w.accent = C(acc); w.fog = C(fog); w.environmentEffect = fx;
            w.enemies = enemies; w.boss = boss; w.stageCount = 10;
            // Prototype enemy art pack (Resources/Characters/Enemies/<id>_AnimSet); missing sets fall back to the procedural rig.
            foreach (var e in enemies) e.visual.animSet = "Enemies/" + e.id;
            boss.visual.animSet = "Enemies/" + boss.displayName.ToLowerInvariant().Replace(' ', '_');
            w.completionGold = 1000 + index * 800; w.completionCrystals = 100 + index * 40; w.completionShards = 10 + index * 6;
            return w;
        }

        static BossSpec Boss(string name, float hp, float dmg, float range, BodyShape body, WeaponType w, string p, string s, float size, params BossMechanic[] m)
        {
            return new BossSpec
            {
                displayName = name, health = hp, damage = dmg, range = range, attackSpeed = 0.6f, moveSpeed = 0.55f, mechanics = new List<BossMechanic>(m),
                visual = new VisualSpec { body = body, weapon = w, primary = C(p), secondary = C(s), size = size, glow = C("FF3B3B"), horns = true, crown = true },
            };
        }

        static List<WorldDefinition> BuildWorlds()
        {
            var list = new List<WorldDefinition>
            {
                W(0, "Olympus", "Rebels storm the floating temples of the gods.", 1f, "7DB7FF", "E6F0FF", "E9E1CC", "CFC3A5", "FACC15", "FFFFFF", "Clouds",
                    new List<EnemySpec>
                    {
                        E("Satyr Raider", EnemyArchetype.Grunt, 140, 13, 0.9f, 0.85f, 1.15f, BodyShape.Imp, WeaponType.Axe, C("8D5A3B"), C("D9B48F")),
                        E("Harpy", EnemyArchetype.Flyer, 95, 11, 1.2f, 0.8f, 1.8f, BodyShape.Bird, WeaponType.Claws, C("9C6ADE"), C("F0ABFC"), 0.85f, unlockStage: 1),
                        E("Centaur Archer", EnemyArchetype.Archer, 120, 15, 0.75f, 3.6f, 1.0f, BodyShape.Archer, WeaponType.Bow, C("7C4A2D"), C("C2A170"), 1.05f, AttackStyle.Projectile, ProjectileStyle.Arrow, 2),
                        E("Cyclops Brute", EnemyArchetype.Brute, 520, 32, 0.55f, 1.1f, 0.75f, BodyShape.Brute, WeaponType.Hammer, C("A3714F"), C("5C4033"), 1.45f, unlockStage: 3),
                        E("Oracle of Rebellion", EnemyArchetype.Shaman, 160, 10, 0.7f, 3.0f, 0.9f, BodyShape.Mage, WeaponType.Staff, C("6D28D9"), C("FDE047"), 1f, AttackStyle.Projectile, ProjectileStyle.Orb, 5),
                    },
                    Boss("Minotaur King", 5200, 70, 1.4f, BodyShape.Brute, WeaponType.Axe, "7A3E1D", "F2C14E", 2.3f, BossMechanic.Charge, BossMechanic.GroundSlam, BossMechanic.Enrage)),
                W(1, "Underworld", "The dead have broken loose from the river Styx.", 1.36f, "2A1B3D", "5B2A4A", "3A2B36", "2A1F29", "34D399", "7C3AED", "Embers",
                    new List<EnemySpec>
                    {
                        E("Restless Shade", EnemyArchetype.Grunt, 150, 15, 1f, 0.85f, 1.2f, BodyShape.Ghost, WeaponType.Claws, C("4C3D66"), C("A7F3D0")),
                        E("Bone Bat", EnemyArchetype.Flyer, 100, 12, 1.2f, 0.8f, 1.9f, BodyShape.Bird, WeaponType.Claws, C("3F3F46"), C("E4E4E7"), 0.8f),
                        E("Styx Archer", EnemyArchetype.Archer, 130, 17, 0.75f, 3.6f, 1f, BodyShape.Skeleton, WeaponType.Bow, C("D6D3D1"), C("10B981"), 1f, AttackStyle.Projectile, ProjectileStyle.Bone),
                        E("Ghoul Brute", EnemyArchetype.Brute, 600, 34, 0.55f, 1.1f, 0.75f, BodyShape.Brute, WeaponType.Claws, C("4D5B3A"), C("B91C1C"), 1.45f),
                        E("Fury", EnemyArchetype.Runner, 180, 20, 1.3f, 0.8f, 2.4f, BodyShape.Imp, WeaponType.Claws, C("7F1D1D"), C("F97316"), 0.95f),
                    },
                    Boss("Cerberus", 8000, 85, 1.5f, BodyShape.Beast, WeaponType.Claws, "2E1A24", "FF6B3D", 2.4f, BossMechanic.Barrage, BossMechanic.Charge, BossMechanic.Enrage)),
                W(2, "Atlantis", "The drowned city rises with its monstrous guardians.", 1.45f, "0E7490", "67E8F9", "1F6E7A", "17545E", "FDE68A", "A5F3FC", "Bubbles",
                    new List<EnemySpec>
                    {
                        E("Fishman Raider", EnemyArchetype.Grunt, 170, 17, 1f, 0.85f, 1.15f, BodyShape.Imp, WeaponType.Spear, C("0F766E"), C("99F6E4")),
                        E("Siren", EnemyArchetype.Shaman, 170, 12, 0.8f, 3.2f, 0.95f, BodyShape.Mage, WeaponType.Orb, C("0EA5E9"), C("F0ABFC"), 1f, AttackStyle.Projectile, ProjectileStyle.Water),
                        E("Crab Knight", EnemyArchetype.Brute, 700, 30, 0.55f, 1.1f, 0.7f, BodyShape.Golem, WeaponType.Claws, C("DC2626"), C("FDBA74"), 1.4f),
                        E("Eel Lancer", EnemyArchetype.Runner, 190, 22, 1.2f, 0.9f, 2.3f, BodyShape.Serpent, WeaponType.None, C("1E3A8A"), C("FDE047"), 0.95f),
                        E("Abyss Archer", EnemyArchetype.Archer, 150, 19, 0.75f, 3.6f, 1f, BodyShape.Archer, WeaponType.Bow, C("164E63"), C("67E8F9"), 1f, AttackStyle.Projectile, ProjectileStyle.Water),
                    },
                    Boss("Kraken", 11000, 95, 2.2f, BodyShape.Kraken, WeaponType.None, "7C2D5A", "F9A8D4", 2.6f, BossMechanic.SummonMinions, BossMechanic.GroundSlam, BossMechanic.Regenerate)),
                W(3, "Spartan Kingdom", "Fallen titans march on the warrior city.", 1.34f, "B45309", "FCD34D", "A16207", "854D0E", "DC2626", "FDE68A", "Dust",
                    new List<EnemySpec>
                    {
                        E("Rogue Hoplite", EnemyArchetype.Grunt, 220, 20, 1f, 0.9f, 1.1f, BodyShape.Knight, WeaponType.Spear, C("991B1B"), C("FBBF24")),
                        E("Javelin Thrower", EnemyArchetype.Archer, 170, 22, 0.7f, 3.8f, 1f, BodyShape.Archer, WeaponType.Spear, C("7F1D1D"), C("FCD34D"), 1f, AttackStyle.Projectile, ProjectileStyle.Spear),
                        E("Bronze Automaton", EnemyArchetype.Brute, 850, 36, 0.5f, 1.1f, 0.7f, BodyShape.Golem, WeaponType.Hammer, C("B45309"), C("FDE68A"), 1.45f),
                        E("Stymphalian Bird", EnemyArchetype.Flyer, 140, 18, 1.2f, 0.8f, 2f, BodyShape.Bird, WeaponType.Claws, C("78716C"), C("F59E0B"), 0.9f),
                        E("Berserker", EnemyArchetype.Runner, 260, 26, 1.3f, 0.85f, 2.2f, BodyShape.Imp, WeaponType.Axe, C("450A0A"), C("F87171"), 1f),
                    },
                    Boss("Fallen Titan", 15000, 110, 1.8f, BodyShape.Titan, WeaponType.Hammer, "57534E", "F97316", 2.7f, BossMechanic.GroundSlam, BossMechanic.SummonMinions, BossMechanic.Enrage)),
                W(4, "Ancient Egypt", "Curses spill out of the desert tombs.", 1.3f, "F59E0B", "FEF3C7", "E7C27D", "C9A15B", "1E3A8A", "FDE68A", "Sand",
                    new List<EnemySpec>
                    {
                        E("Mummy", EnemyArchetype.Grunt, 280, 22, 0.9f, 0.85f, 0.95f, BodyShape.Ghost, WeaponType.Claws, C("D6CFB4"), C("1E3A8A")),
                        E("Scarab Swarm", EnemyArchetype.Runner, 200, 18, 1.4f, 0.8f, 2.3f, BodyShape.Imp, WeaponType.Claws, C("064E3B"), C("FBBF24"), 0.8f),
                        E("Tomb Archer", EnemyArchetype.Archer, 210, 25, 0.75f, 3.7f, 1f, BodyShape.Archer, WeaponType.Bow, C("92400E"), C("1D4ED8"), 1f, AttackStyle.Projectile, ProjectileStyle.Arrow),
                        E("Sand Golem", EnemyArchetype.Brute, 1000, 40, 0.5f, 1.1f, 0.65f, BodyShape.Golem, WeaponType.None, C("D4A15A"), C("78350F"), 1.5f),
                        E("Cult Priest", EnemyArchetype.Shaman, 230, 16, 0.8f, 3.2f, 0.9f, BodyShape.Mage, WeaponType.Staff, C("1E3A8A"), C("FBBF24"), 1f, AttackStyle.Projectile, ProjectileStyle.Orb),
                    },
                    Boss("Sphinx Pharaoh", 20000, 120, 2f, BodyShape.Beast, WeaponType.None, "CA8A04", "1E40AF", 2.6f, BossMechanic.Barrage, BossMechanic.SummonMinions, BossMechanic.Regenerate)),
                W(5, "Asgard", "Frost giants climb the rainbow bridge.", 1.25f, "1E40AF", "C7D2FE", "CBD5E1", "94A3B8", "60A5FA", "E0F2FE", "Snow",
                    new List<EnemySpec>
                    {
                        E("Draugr", EnemyArchetype.Grunt, 340, 25, 0.9f, 0.9f, 1f, BodyShape.Skeleton, WeaponType.Axe, C("94A3B8"), C("38BDF8")),
                        E("Frost Wolf", EnemyArchetype.Runner, 260, 22, 1.3f, 0.8f, 2.4f, BodyShape.Beast, WeaponType.Claws, C("E2E8F0"), C("60A5FA"), 0.95f),
                        E("Rune Archer", EnemyArchetype.Archer, 240, 28, 0.75f, 3.8f, 1f, BodyShape.Archer, WeaponType.Bow, C("1E3A8A"), C("BAE6FD"), 1f, AttackStyle.Projectile, ProjectileStyle.Arrow),
                        E("Frost Giant", EnemyArchetype.Brute, 1300, 46, 0.45f, 1.2f, 0.6f, BodyShape.Titan, WeaponType.Hammer, C("7DD3FC"), C("1E3A8A"), 1.6f),
                        E("Ice Wraith", EnemyArchetype.Flyer, 220, 20, 1.1f, 0.8f, 1.8f, BodyShape.Ghost, WeaponType.Claws, C("BAE6FD"), C("0EA5E9"), 0.9f),
                    },
                    Boss("Frost Jotun", 26000, 135, 1.8f, BodyShape.Titan, WeaponType.Axe, "BAE6FD", "1D4ED8", 2.8f, BossMechanic.GroundSlam, BossMechanic.Barrage, BossMechanic.Enrage)),
                W(6, "Realm of Titans", "Kronos stirs in his prison beyond time.", 1.2f, "4C1D95", "F0ABFC", "6B21A8", "3B0764", "F59E0B", "E9D5FF", "Stars",
                    new List<EnemySpec>
                    {
                        E("Titan Spawn", EnemyArchetype.Grunt, 420, 30, 0.9f, 0.9f, 1f, BodyShape.Brute, WeaponType.Claws, C("6B21A8"), C("F59E0B"), 1.1f),
                        E("Chrono Wisp", EnemyArchetype.Flyer, 260, 24, 1.2f, 0.8f, 2f, BodyShape.Ghost, WeaponType.Orb, C("A78BFA"), C("FDE68A"), 0.85f),
                        E("Star Archer", EnemyArchetype.Archer, 290, 32, 0.75f, 3.8f, 1f, BodyShape.Archer, WeaponType.Bow, C("312E81"), C("FDE68A"), 1f, AttackStyle.Projectile, ProjectileStyle.Bolt),
                        E("Hekatoncheir", EnemyArchetype.Brute, 1600, 52, 0.5f, 1.2f, 0.6f, BodyShape.Titan, WeaponType.Hammer, C("7C3AED"), C("FCD34D"), 1.65f),
                        E("Time Priest", EnemyArchetype.Shaman, 300, 22, 0.8f, 3.2f, 0.9f, BodyShape.Mage, WeaponType.Staff, C("4338CA"), C("F59E0B"), 1f, AttackStyle.Projectile, ProjectileStyle.Orb),
                    },
                    Boss("Kronos", 34000, 150, 2f, BodyShape.Emperor, WeaponType.Scythe, "4C1D95", "F59E0B", 2.7f, BossMechanic.TimeStop, BossMechanic.SummonMinions, BossMechanic.Barrage, BossMechanic.Enrage)),
                W(7, "Primordial Chaos", "Before the gods, there was only Chaos.", 1.12f, "020617", "7E22CE", "1E1B4B", "0F172A", "F43F5E", "C084FC", "Void",
                    new List<EnemySpec>
                    {
                        E("Void Spawn", EnemyArchetype.Grunt, 520, 34, 1f, 0.9f, 1.1f, BodyShape.Ghost, WeaponType.Claws, C("1E1B4B"), C("F43F5E")),
                        E("Chaos Hound", EnemyArchetype.Runner, 400, 30, 1.3f, 0.85f, 2.4f, BodyShape.Beast, WeaponType.Claws, C("3B0764"), C("F43F5E"), 1f),
                        E("Nyx Archer", EnemyArchetype.Archer, 340, 36, 0.75f, 3.8f, 1f, BodyShape.Archer, WeaponType.Bow, C("0F172A"), C("C084FC"), 1f, AttackStyle.Projectile, ProjectileStyle.Orb),
                        E("Chaos Behemoth", EnemyArchetype.Brute, 2000, 58, 0.5f, 1.2f, 0.6f, BodyShape.Golem, WeaponType.None, C("4C0519"), C("F472B6"), 1.7f),
                        E("Erebus Bat", EnemyArchetype.Flyer, 300, 28, 1.2f, 0.8f, 2f, BodyShape.Bird, WeaponType.Claws, C("111827"), C("A855F7"), 0.9f),
                    },
                    Boss("Chaos Primordial", 45000, 170, 2.2f, BodyShape.Kraken, WeaponType.None, "1E1B4B", "F43F5E", 3f, BossMechanic.TimeStop, BossMechanic.SummonMinions, BossMechanic.GroundSlam, BossMechanic.Barrage, BossMechanic.Enrage)),
            };
            return list;
        }

        // ------------------------------------------------------------------ quests & achievements

        static List<QuestSpec> BuildQuests() => new List<QuestSpec>
        {
            new QuestSpec { id = "d_win3", description = "Win 3 battles", type = QuestType.WinBattles, target = 3, rewardCurrency = Currency.Gold, rewardAmount = 300 },
            new QuestSpec { id = "d_kill150", description = "Defeat 150 enemies", type = QuestType.KillEnemies, target = 150, rewardCurrency = Currency.Gold, rewardAmount = 250 },
            new QuestSpec { id = "d_summon30", description = "Summon 30 heroes", type = QuestType.SummonHeroes, target = 30, rewardCurrency = Currency.Crystals, rewardAmount = 10 },
            new QuestSpec { id = "d_merge5", description = "Merge heroes 5 times", type = QuestType.MergeHeroes, target = 5, rewardCurrency = Currency.Crystals, rewardAmount = 10 },
            new QuestSpec { id = "d_ult3", description = "Unleash 3 ultimates", type = QuestType.UseUltimate, target = 3, rewardCurrency = Currency.Essence, rewardAmount = 20 },
            new QuestSpec { id = "w_win20", description = "Win 20 battles", type = QuestType.WinBattles, target = 20, rewardCurrency = Currency.Crystals, rewardAmount = 60, weekly = true },
            new QuestSpec { id = "w_kill1500", description = "Defeat 1500 enemies", type = QuestType.KillEnemies, target = 1500, rewardCurrency = Currency.DivineShards, rewardAmount = 10, weekly = true },
            new QuestSpec { id = "w_chests5", description = "Open 5 chests", type = QuestType.OpenChests, target = 5, rewardCurrency = Currency.Crystals, rewardAmount = 40, weekly = true },
            new QuestSpec { id = "w_blessings40", description = "Pick 40 blessings", type = QuestType.PickBlessings, target = 40, rewardCurrency = Currency.Gold, rewardAmount = 2000, weekly = true },
        };

        static List<AchievementSpec> BuildAchievements() => new List<AchievementSpec>
        {
            new AchievementSpec { id = "a_first_win", displayName = "First Victory", description = "Win your first battle", type = QuestType.WinBattles, target = 1, rewardCrystals = 20, givesChest = true },
            new AchievementSpec { id = "a_win25", displayName = "Warlord", description = "Win 25 battles", type = QuestType.WinBattles, target = 25, rewardCrystals = 60, givesChest = true },
            new AchievementSpec { id = "a_win100", displayName = "Conqueror", description = "Win 100 battles", type = QuestType.WinBattles, target = 100, rewardCrystals = 150, givesChest = true },
            new AchievementSpec { id = "a_kill500", displayName = "Slayer", description = "Defeat 500 enemies", type = QuestType.KillEnemies, target = 500, rewardCrystals = 30 },
            new AchievementSpec { id = "a_kill5000", displayName = "Divine Executioner", description = "Defeat 5000 enemies", type = QuestType.KillEnemies, target = 5000, rewardCrystals = 120, givesChest = true },
            new AchievementSpec { id = "a_merge25", displayName = "Divine Evolution", description = "Merge heroes 25 times", type = QuestType.MergeHeroes, target = 25, rewardCrystals = 40 },
            new AchievementSpec { id = "a_ult20", displayName = "Wrath Unleashed", description = "Use 20 ultimates", type = QuestType.UseUltimate, target = 20, rewardCrystals = 40 },
            new AchievementSpec { id = "a_chest10", displayName = "Treasure Hunter", description = "Open 10 chests", type = QuestType.OpenChests, target = 10, rewardCrystals = 50 },
            new AchievementSpec { id = "a_upgrade10", displayName = "Army Builder", description = "Upgrade heroes 10 times", type = QuestType.UpgradeHero, target = 10, rewardCrystals = 50, givesChest = true },
            new AchievementSpec { id = "a_waves100", displayName = "Unbreakable", description = "Clear 100 waves", type = QuestType.ClearWaves, target = 100, rewardCrystals = 60 },
        };
    }
}
