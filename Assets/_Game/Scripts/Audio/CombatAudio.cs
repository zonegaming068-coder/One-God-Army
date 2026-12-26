namespace OneGodArmy
{
    /// <summary>
    /// Picks the right sound for battle events (weapon, projectile, element, body type, boss). Called from gameplay
    /// events only (attack impact frame, projectile hit, death, boss mechanic), never per frame; the AudioManager
    /// rate-limits each event so large armies cannot stack or clip.
    /// </summary>
    public static class CombatAudio
    {
        static int ultLoop;

        static VisualSpec VisualOf(Unit u) => u.boss != null ? u.boss.visual : u.enemy != null ? u.enemy.visual : u.hero != null ? u.hero.visual : null;

        /// <summary>World-boss sound key (boss_&lt;key&gt;_*), or null for champions and unknown bosses.</summary>
        public static string BossKey(Unit u)
        {
            if (u == null || u.boss == null || string.IsNullOrEmpty(u.boss.displayName)) return null;
            string n = u.boss.displayName;
            if (n.StartsWith("Champion")) return null;
            if (n.Contains("Minotaur")) return "minotaur";
            if (n.Contains("Cerberus")) return "cerberus";
            if (n.Contains("Kraken")) return "kraken";
            if (n.Contains("Titan")) return "titan";
            if (n.Contains("Sphinx")) return "sphinx";
            if (n.Contains("Jotun")) return "jotun";
            if (n.Contains("Kronos")) return "kronos";
            if (n.Contains("Chaos")) return "chaos";
            return null;
        }

        /// <summary>Attack resolves (impact frame of the swing, or projectile release).</summary>
        public static void Attack(Unit u, bool proc)
        {
            if (u == null) return;
            if (u.isGod) { Sfx.Play("{god}_attack"); return; }
            if (u.isBoss)
            {
                var key = BossKey(u);
                if (key != null) { Sfx.Play("boss_" + key + "_attack"); return; }
            }
            Sfx.Play(AttackSound(u), u.team == Team.Enemy ? 0.85f : 1f);
            if (proc) Proc(u.ability);
        }

        static string AttackSound(Unit u)
        {
            if (u.attackStyle == AttackStyle.Beam) return ElementCast(u.element);
            if (u.attackStyle == AttackStyle.Projectile)
            {
                switch (u.projectile)
                {
                    case ProjectileStyle.Fireball: return "cb_fire_magic";
                    case ProjectileStyle.Water: return "cb_water_magic";
                    case ProjectileStyle.Bolt: return "cb_lightning_magic";
                    case ProjectileStyle.Bone: return "cb_necromancy";
                    case ProjectileStyle.Orb: return ElementCast(u.element);
                    default: return "cb_arrow_release";
                }
            }
            var v = VisualOf(u);
            if (v == null) return "cb_sword";
            switch (v.weapon)
            {
                case WeaponType.Sword: return u.role == CombatRole.Tank ? "cb_sword_heavy" : "cb_sword";
                case WeaponType.Axe: return "cb_axe";
                case WeaponType.Hammer: return "cb_hammer";
                case WeaponType.Spear: return "cb_spear";
                case WeaponType.Trident: return "cb_trident";
                case WeaponType.Scythe: return "cb_sword_heavy";
                case WeaponType.Claws: return "cb_claw";
                case WeaponType.Shield: return "cb_armor_impact";
                case WeaponType.Staff: case WeaponType.Orb: case WeaponType.Bolt: return ElementCast(u.element);
                case WeaponType.Bow: return "cb_arrow_release";
            }
            switch (v.body)
            {
                case BodyShape.Beast: case BodyShape.Serpent: case BodyShape.Hydra: case BodyShape.Imp: return "cb_bite";
                case BodyShape.Dragon: return "cb_dragon_breath";
                case BodyShape.Bird: return "cb_claw";
                case BodyShape.Ghost: return "cb_necromancy";
                default: return "cb_punch";
            }
        }

        static string ElementCast(Element e)
        {
            switch (e)
            {
                case Element.Lightning: case Element.Thunder: return "cb_lightning_magic";
                case Element.Fire: return "cb_fire_magic";
                case Element.Water: return "cb_water_magic";
                case Element.Undead: case Element.Curse: return "cb_necromancy";
                default: return "cb_magic_projectile";
            }
        }

        static void Proc(HeroAbility a)
        {
            switch (a)
            {
                case HeroAbility.HealAllies: Sfx.Play("cb_heal"); break;
                case HeroAbility.ShieldAllies: Sfx.Play("cb_shield_block"); break;
                case HeroAbility.PoisonHit: Sfx.Play("cb_poison"); break;
                case HeroAbility.BurnHit: Sfx.Play("cb_burn"); break;
                case HeroAbility.FreezeHit: Sfx.Play("cb_freeze"); break;
                case HeroAbility.RallyAura: Sfx.Play("cb_roar"); break;
            }
        }

        /// <summary>A projectile reached its target.</summary>
        public static void ProjectileHit(Unit owner, Unit target)
        {
            if (owner == null || target == null) return;
            switch (owner.projectile)
            {
                case ProjectileStyle.Arrow: case ProjectileStyle.Spear: case ProjectileStyle.Feather: case ProjectileStyle.Bone:
                    Sfx.Play("cb_arrow_impact", 0.8f); break;
                case ProjectileStyle.Fireball: Sfx.Play("cb_burn", 0.7f); break;
            }
        }

        /// <summary>The god takes a noticeable hit.</summary>
        public static void GodHurt() => Sfx.Play("{god}_hit");

        public static void Death(Unit u)
        {
            if (u == null) return;
            if (u.isGod) { StopUltimateLoop(); Sfx.Play("{god}_death"); return; }
            if (u.isBoss)
            {
                var key = BossKey(u);
                Sfx.Play(key != null ? "boss_" + key + "_death" : "cb_death_creature");
                return;
            }
            var v = VisualOf(u);
            string id = "cb_death_soldier";
            if (v != null)
            {
                switch (v.body)
                {
                    case BodyShape.Ghost: case BodyShape.Skeleton: id = "cb_death_spirit"; break;
                    case BodyShape.Golem: case BodyShape.Titan: id = "cb_death_construct"; break;
                    case BodyShape.Beast: case BodyShape.Bird: case BodyShape.Serpent: case BodyShape.Dragon:
                    case BodyShape.Hydra: case BodyShape.Kraken: case BodyShape.Imp: id = "cb_death_creature"; break;
                }
            }
            Sfx.Play(id, u.team == Team.Player ? 0.9f : 0.75f);
        }

        public static void BossEntrance(Unit u)
        {
            var key = BossKey(u);
            Sfx.Play(key != null ? "boss_" + key + "_entrance" : "cb_roar");
        }

        public static void BossEnrage(Unit u)
        {
            var key = BossKey(u);
            Sfx.Play(key != null ? "boss_" + key + "_enrage" : "cb_roar");
        }

        public static void BossSpecial(Unit u)
        {
            var key = BossKey(u);
            if (key != null) Sfx.Play("boss_" + key + "_special");
        }

        /// <summary>A titan or golem boss lands on the field or starts its charge.</summary>
        public static void HeavyStep(Unit u)
        {
            var v = VisualOf(u);
            if (v != null && (v.body == BodyShape.Titan || v.body == BodyShape.Golem)) Sfx.Play("cb_titan_step");
        }

        public static void UltimateStarted()
        {
            StopUltimateLoop();
            ultLoop = Sfx.PlayHandle("{god}_ult_loop");
        }

        public static void UltimateEnded()
        {
            if (ultLoop == 0) return;
            StopUltimateLoop();
            Sfx.Play("{god}_ult_end");
        }

        public static void StopUltimateLoop()
        {
            if (ultLoop != 0) Sfx.Stop(ultLoop, 0.5f);
            ultLoop = 0;
        }

        public static void PlayRarity(OneGodArmy.Rarity r)
        {
            switch (r)
            {
                case OneGodArmy.Rarity.Rare: Sfx.Play("rarity_rare"); break;
                case OneGodArmy.Rarity.SuperRare: Sfx.Play("rarity_superrare"); break;
                case OneGodArmy.Rarity.Epic: Sfx.Play("rarity_epic"); break;
                case OneGodArmy.Rarity.Mythic: Sfx.Play("rarity_mythic"); break;
                case OneGodArmy.Rarity.Legendary: Sfx.Play("rarity_legendary"); break;
            }
        }

        /// <summary>God selection screen: short ambience of the previewed god (only gods with a sound set).</summary>
        public static void GodPreview(GodId g)
        {
            if (g == GodId.Zeus || g == GodId.Hades || g == GodId.Poseidon) Sfx.Play(Sfx.GodPrefix(g) + "_select");
        }

        /// <summary>Battle is over (win, loss or leaving): stop battle loops.</summary>
        public static void BattleEnded()
        {
            StopUltimateLoop();
        }
    }
}
