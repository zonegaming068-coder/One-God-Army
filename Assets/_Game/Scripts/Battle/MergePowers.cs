using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// What a merge unlocks. 1 star: the hero's main ability. 2 stars: its second ability (or a role skill when it has
    /// none). 3 stars: a Divine power chosen by role. Merging is the way to new abilities, not only bigger numbers.
    /// </summary>
    public static class MergePowers
    {
        public struct Power
        {
            public HeroAbility ability;
            public float v1, v2;
            public string name, description;
            public bool Valid => ability != HeroAbility.None;
        }

        /// <summary>The ability a hero gains at 2 stars.</summary>
        public static Power Evolved(HeroDefinition h)
        {
            if (h.secondary != HeroAbility.None && h.secondary != HeroAbility.Dash && h.secondary != HeroAbility.Rebirth) // those two are innate
                return new Power { ability = h.secondary, v1 = h.secondaryValue1, v2 = h.secondaryValue2, name = Name(h.secondary), description = Describe(h.secondary, h.secondaryValue1, h.secondaryValue2) };
            var p = h.role switch
            {
                CombatRole.Tank => P(HeroAbility.StunHit, 0.6f, 0, "Shield Bash"),
                CombatRole.MeleeDPS => P(HeroAbility.Cleave, 1.0f, 0.35f, "Sweeping Blow"),
                CombatRole.RangedDPS => P(HeroAbility.PoisonHit, 0.3f, 3f, "Barbed Shots"),
                CombatRole.Mage => P(HeroAbility.BurnHit, 0.35f, 3f, "Searing Spell"),
                CombatRole.Healer => P(HeroAbility.ShieldAllies, 0.06f, 2.5f, "Soft Ward"),
                CombatRole.Support => P(HeroAbility.SlowHit, 0.3f, 2.5f, "Binding Strike"),
                CombatRole.Assassin => P(HeroAbility.CurseHit, 0.15f, 3f, "Weak Spot"),
                _ => P(HeroAbility.Summon, 1, 0.6f, "Lesser Summon"),
            };
            if (p.ability == h.ability) p = P(HeroAbility.SlowHit, 0.3f, 2.5f, "Binding Strike");
            if (p.ability == h.ability) p = P(HeroAbility.StunHit, 0.6f, 0, "Stunning Blow");
            return p;
        }

        /// <summary>The Divine power a hero gains at 3 stars.</summary>
        public static Power Divine(HeroDefinition h)
        {
            var p = h.role switch
            {
                CombatRole.Tank => P(HeroAbility.ShieldAllies, 0.12f, 2.5f, "Divine Aegis"),
                CombatRole.MeleeDPS => P(HeroAbility.Cleave, 1.3f, 0.5f, "Whirlwind"),
                CombatRole.RangedDPS => P(HeroAbility.Splash, 1.1f, 0.45f, "Explosive Volley"),
                CombatRole.Mage => P(HeroAbility.ChainLightning, 2, 0.5f, "Arc Surge"),
                CombatRole.Healer => P(HeroAbility.HealAllies, 0.8f, 3f, "Blessed Light"),
                CombatRole.Support => P(HeroAbility.ShieldAllies, 0.1f, 3f, "Guardian Ward"),
                CombatRole.Assassin => P(HeroAbility.Execute, 0.15f, 0, "Death Mark"),
                _ => P(HeroAbility.Summon, 1, 0.8f, "Call of the Dead"),
            };
            var evo = Evolved(h).ability;
            if (p.ability == h.ability || p.ability == evo) p = P(HeroAbility.StunHit, 0.7f, 0, "Divine Smite");
            if (p.ability == h.ability || p.ability == evo) p = P(HeroAbility.Knockback, 0.8f, 0, "Divine Shockwave");
            return p;
        }

        /// <summary>Divine powers that fire on every hit fire on every 2nd one; control and summons on every 3rd.</summary>
        public static int Every(HeroAbility a) =>
            a == HeroAbility.StunHit || a == HeroAbility.FreezeHit || a == HeroAbility.Knockback || a == HeroAbility.Summon ||
            a == HeroAbility.ShieldAllies || a == HeroAbility.ChainLightning || a == HeroAbility.HealAllies ? 3 : 2;

        static Power P(HeroAbility a, float v1, float v2, string name) => new Power { ability = a, v1 = v1, v2 = v2, name = name, description = Describe(a, v1, v2) };

        public static string Name(HeroAbility a) => a switch
        {
            HeroAbility.ChainLightning => "Chain Lightning", HeroAbility.HealAllies => "Healing", HeroAbility.ShieldAllies => "Shields",
            HeroAbility.PoisonHit => "Poison", HeroAbility.BurnHit => "Burn", HeroAbility.FreezeHit => "Freeze", HeroAbility.SlowHit => "Slow",
            HeroAbility.StunHit => "Stun", HeroAbility.CurseHit => "Curse", HeroAbility.ReviveOnce => "Second Life", HeroAbility.RallyAura => "Rally",
            _ => System.Text.RegularExpressions.Regex.Replace(a.ToString(), "(?<=[a-z])([A-Z])", " $1"),
        };

        public static string Describe(HeroAbility a, float v1, float v2) => a switch
        {
            HeroAbility.ChainLightning => $"Lightning jumps to {Mathf.RoundToInt(v1)} more enemies",
            HeroAbility.Cleave => "Hits every enemy around the target",
            HeroAbility.Splash => "Shots explode on impact",
            HeroAbility.HealAllies => "Heals the most wounded allies",
            HeroAbility.ShieldAllies => "Shields nearby allies",
            HeroAbility.Summon => "Calls a minion to fight",
            HeroAbility.PoisonHit => "Hits poison the target",
            HeroAbility.BurnHit => "Hits set the target on fire",
            HeroAbility.FreezeHit => "Hits freeze the target",
            HeroAbility.SlowHit => "Hits slow the target",
            HeroAbility.StunHit => "Hits stun the target",
            HeroAbility.Knockback => "Hits push enemies back",
            HeroAbility.CurseHit => $"Cursed targets take {Mathf.RoundToInt(v1 * 100)}% more damage",
            HeroAbility.Execute => $"Finishes enemies below {Mathf.RoundToInt(v1 * 100)}% health",
            HeroAbility.Thorns => "Reflects melee damage",
            HeroAbility.Lifesteal => "Heals from damage dealt",
            HeroAbility.Taunt => "Draws enemy attacks",
            HeroAbility.ReviveOnce => "Returns once after falling",
            HeroAbility.RallyAura => "Nearby allies attack faster",
            HeroAbility.Dash => "Dashes into battle",
            _ => "",
        };
    }
}
