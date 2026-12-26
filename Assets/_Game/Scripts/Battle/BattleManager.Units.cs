using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    public partial class BattleManager
    {
        // ------------------------------------------------------------ spawning

        Unit NewUnit(string name, Team team, VisualSpec visual, Color rarityGlow, Vector2 pos, bool isGod = false, bool enemyLook = false, float sizeMul = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(unitRoot, false);
            go.transform.position = pos;
            var u = go.AddComponent<Unit>();
            u.team = team;
            u.displayName = name;
            u.view = CharacterView.Create(go.transform, visual, rarityGlow, isGod, enemyLook, sizeMul);
            u.view.SetFacing(team == Team.Player ? 1 : -1);
            u.spawnedTime = simTime;
            if (u.view.SpriteAnim != null && !u.view.SpriteAnim.InSpecial)
            {
                // Frame-animated characters deal their damage on the clip's impact frame.
                u.view.SpriteAnim.Impact += () =>
                {
                    var a = u.pendingImpact;
                    u.pendingImpact = null;
                    if (u.Alive) a?.Invoke();
                };
            }
            return u;
        }

        void SpawnGod()
        {
            var v = godDef.visual.Clone();
            if (evolution >= EvolutionStage.Ascended) v.wings = true;
            var u = NewUnit(godDef.displayName, Team.Player, v, godDef.visual.glow, new Vector2(0, GodY), true);
            u.isGod = true;
            u.role = CombatRole.RangedDPS;
            u.maxHp = u.hp = godDef.health * Profile.GodStatMultiplier(godProg, true);
            u.damage = godDef.damage * Profile.GodStatMultiplier(godProg, false);
            u.attackSpeed = godDef.attackSpeed;
            u.range = godDef.range;
            u.critChance = godDef.critChance + Gear.Bonus(GearStat.GodCrit);
            u.attackSpeed *= 1f + Gear.Bonus(GearStat.GodAttackSpeed);
            u.attackStyle = godDef.id == GodId.Zeus ? AttackStyle.Beam : AttackStyle.Projectile;
            u.projectile = godDef.projectile;
            u.element = godDef.element;
            u.radius = 0.7f;
            u.homePosition = u.Pos;
            if (evolution >= EvolutionStage.Awakened) Fx.CreateAura(u.transform, godDef.visual.glow, 1.6f);
            GodAura.Create(u.view, evolution, godDef.visual.glow);
            u.AttachBar(HealthBar.Create(unitRoot));
            players.Add(u);
            god = u;
        }

        public bool Summon(int card, Vector2? at = null)
        {
            if (!CanSummon(card)) return false;
            var h = setup.deck[card];
            mana -= h.manaCost;
            GodGesture("summon"); // Hades: summoning cast while the minion's spawn VFX plays at the deploy point
            StartCardCooldown(card);
            int count = h.unitsPerSummon;
            if (Random.value < blessings.Sum(BlessingEffect.ExtraSummonChance) / 100f && UsedCapacity + CapacityCost(h) * (count + 1) <= MaxCapacity) count++;
            Vector2 basePos = at ?? DefaultDeployPoint();
            basePos.y = Mathf.Clamp(basePos.y, DeployMinY, DeployMaxY);
            basePos.x = Mathf.Clamp(basePos.x, -HalfWidth + 0.5f, HalfWidth - 0.5f);
            for (int i = 0; i < count; i++)
            {
                var p = basePos + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 0.6f);
                var u = SpawnHero(h, p, HeroLevel(h), 1);
                if (i >= h.unitsPerSummon) Fx.Number(u.view.HeadWorld, "x2!", new Color(1f, 0.9f, 0.4f), 0.8f);
            }
            Profile.Data.stats.heroesSummoned += count;
            Profile.Track(QuestType.SummonHeroes, count);
            Sfx.Play("summon");
            return true;
        }

        Vector2 DefaultDeployPoint()
        {
            // Lean toward where the enemies are coming from.
            float x = 0f;
            var front = enemies.Where(e => e.Alive).OrderBy(e => e.Pos.y).FirstOrDefault();
            if (front != null) x = Mathf.Clamp(front.Pos.x * 0.6f, -HalfWidth + 1f, HalfWidth - 1f);
            return new Vector2(x + Random.Range(-1.2f, 1.2f), Mathf.Lerp(DeployMinY, DeployMaxY, Random.Range(0.25f, 0.6f)));
        }

        public Unit SpawnHero(HeroDefinition h, Vector2 pos, int level, int stars, SummonPool pool = SummonPool.Army, float summonPower = 1f)
        {
            var u = NewUnit(h.displayName, Team.Player, h.visual, Palette.Of(h.rarity).WithAlpha(h.rarity >= Rarity.Epic ? 1f : 0f), pos);
            u.hero = h;
            u.heroLevel = level;
            u.stars = stars;
            u.pool = pool;
            u.isSummon = pool != SummonPool.Army;
            u.summonPower = summonPower;
            u.capacityCost = u.isSummon ? 0 : CapacityCost(h);
            if (u.isSummon) u.expiresAt = simTime + (pool == SummonPool.Ultimate ? Bal.ultSummonLifetime : Bal.minionLifetime);
            u.homePosition = pos;
            RecalculateHero(u, false);
            u.hp = u.maxHp;
            u.healBudget = u.maxHp * Bal.heroHealBurst;
            u.reviveAvailable = !u.isSummon && (h.ability == HeroAbility.ReviveOnce || h.secondary == HeroAbility.ReviveOnce);
            u.rebirthAvailable = h.ability == HeroAbility.Rebirth || h.secondary == HeroAbility.Rebirth;
            u.AttachBar(HealthBar.Create(unitRoot));
            players.Add(u);
            if (setup.god == GodId.Hades && HadesFx.Ready)
            {
                HadesMinionSpawn(u);
                if (h.ability == HeroAbility.Dash || h.secondary == HeroAbility.Dash) Schedule(HadesFx.SwapDelay + 0.3f, () => Dash(u));
                return u;
            }
            // summon effect
            if (u.Flying) Sfx.Play("cb_wings");
            u.view.PlaySpawn();
            HeroFx.Portal(u.Pos, h.god, h.rarity);
            Fx.Flash(u.view.CenterWorld, Palette.Of(h.rarity), 2.2f, 0.35f);
            Fx.Ring(u.Pos, Palette.Of(h.rarity), 2.2f, 0.45f);
            Fx.Burst(u.view.CenterWorld, Palette.Of(h.rarity), h.rarity >= Rarity.Mythic ? 18 : 8, 3f, 0.2f, 0.5f, 3f);
            if (h.rarity == Rarity.Legendary) { Fx.Shake(0.12f, 0.25f); SkyBolt(u.view.CenterWorld, Palette.Legendary, 0.8f); }
            if (h.ability == HeroAbility.Dash || h.secondary == HeroAbility.Dash) Schedule(0.3f, () => Dash(u));
            return u;
        }

        /// <summary>
        /// Universal Hades minion spawn (every hero / summon fighting for Hades): the ground cracks, an unarmoured
        /// skeleton rises and dense fog hides it; behind the fog the skeleton becomes the real hero, which then
        /// shows through MinionFogReveal in its own Idle / Walk / Hover. The unit already exists (one spawn, one
        /// mana charge: callers are unchanged) but stays hidden and inactive until the swap frame.
        /// </summary>
        void HadesMinionSpawn(Unit u)
        {
            u.spawning = true;
            u.view.gameObject.SetActive(false);
            if (u.bar != null) u.bar.gameObject.SetActive(false);
            float hgt = u.view.Height * u.view.transform.localScale.y;
            int order = Mathf.RoundToInt(-u.Pos.y * 100f) + 10 + (u.Flying ? 3000 : 0);
            HadesFx.MinionSpawn(u.transform.position, hgt, hgt * 0.8f, u.Flying, order);
            Schedule(HadesFx.SwapDelay * 0.5f, () => { if (u != null && !u.dead) Sfx.Play("hades_fog"); }); // the fog thickens over the risen skeleton
            Schedule(HadesFx.SwapDelay, () =>
            {
                if (u == null || u.dead || !u.spawning) return;
                u.spawning = false;
                Sfx.Play("hades_reveal");
                if (u.Flying) Sfx.Play("cb_wings");
                if (HadesFx.LogTimings) Debug.Log($"[Hades] minion {u.hero?.id} revealed t={Time.time:0.000}");
                u.view.gameObject.SetActive(true);
                if (u.bar != null) u.bar.gameObject.SetActive(true);
                u.spawnedTime = simTime;
                u.revealHoldUntil = simTime + 0.5f; // stays in place while MinionFogReveal thins (no visible slide out of the fog)
                u.RefreshBar();
            });
        }

        /// <summary>Applies level, battle stars and blessings to a hero's stats. Keeps the health fraction.</summary>
        public void RecalculateHero(Unit u, bool keepFraction)
        {
            var h = u.hero;
            float frac = keepFraction && u.maxHp > 0 ? u.hp / u.maxHp : 1f;
            int s = Mathf.Clamp(u.stars, 1, 3) - 1;
            float lvl = Profile.HeroLevelMultiplier(u.heroLevel);
            float summonMul = u.isSummon ? 0.6f * u.summonPower : 1f;
            float healthMul = u.isSummon ? Bal.summonHealth * u.summonPower : Bal.heroHealth;
            u.maxHp = h.health * lvl * Cfg.starHealthMult[s] * (1f + HealthBonusPct(h) / 100f) * healthMul * (1f + gearArmyHealth);
            u.damage = h.damage * lvl * Cfg.starDamageMult[s] * (1f + DamageBonusPct(u) / 100f) * summonMul * (1f + gearArmyDamage);
            u.maxHp *= DailyChallenge.HeroHealthMul(setup);
            u.damage *= DailyChallenge.HeroDamageMul(setup);
            u.attackSpeed = h.attackSpeed * Cfg.starAttackSpeedMult[s] * (1f + (blessings.Sum(BlessingEffect.AttackSpeedPct) + (h.visual.flying ? blessings.Sum(BlessingEffect.FlyingPct) : 0f)) / 100f);
            u.moveSpeed = h.moveSpeed * (1f + blessings.Sum(BlessingEffect.MoveSpeedPct) / 100f);
            u.range = h.range;
            u.critChance = h.critChance + blessings.Sum(BlessingEffect.CritChance) / 100f;
            u.critDamage = 1.6f + blessings.Sum(BlessingEffect.CritDamage) / 100f;
            u.attackStyle = h.attackStyle;
            u.projectile = h.projectile;
            u.element = h.element;
            u.targeting = h.targeting;
            u.role = h.role;
            u.rarity = h.rarity;
            u.ability = h.ability; u.abilityV1 = h.abilityValue1; u.abilityV2 = h.abilityValue2;
            u.abilityEvery = h.abilityEveryNAttacks; u.abilityChance = h.abilityChance;
            // merges unlock abilities: 2 stars the second ability, 3 stars a Divine power (summoned units get neither)
            var evo = MergePowers.Evolved(h);
            bool evolved = u.stars >= 2 && !u.isSummon && evo.Valid;
            u.secondary = evolved ? evo.ability : HeroAbility.None; u.secondaryV1 = evolved ? evo.v1 : 0f; u.secondaryV2 = evolved ? evo.v2 : 0f;
            var div = u.stars >= 3 && !u.isSummon ? MergePowers.Divine(h) : default;
            u.divine = div.ability; u.divineV1 = div.v1; u.divineV2 = div.v2;
            u.abilityMult = Cfg.starAbilityMult[s];
            u.radius = 0.3f * h.visual.size;
            u.tauntRadius = h.ability == HeroAbility.Taunt ? h.abilityValue1 : u.secondary == HeroAbility.Taunt ? u.secondaryV1 : 0f;
            u.aggroRange = 99f;
            u.hp = u.maxHp * frac;
            float giant = 1f + blessings.Sum(BlessingEffect.HeroHealthPct) / 100f * 0.35f;
            u.view.transform.localScale = Vector3.one * Mathf.Min(1.25f, giant) * (u.isSummon ? 0.85f : 1f);
            u.view.SetStars(u.stars, Palette.Of(h.rarity));
            u.RefreshBar();
        }

        void SpawnEnemy(SpawnEntry s, Vector2 pos)
        {
            var e = s.enemy;
            bool elite = (s.traits & EnemyTrait.Elite) != 0;
            var u = NewUnit(e.displayName, Team.Enemy, e.visual, new Color(0, 0, 0, 0), pos, false, true, (elite ? 1.25f : 1f) * DailyChallenge.EnemyScale(setup));
            u.traits = s.traits;
            u.xpValue = XpOf(e, s.traits, s.xpMult);
            float power = s.power;
            u.enemy = e;
            u.maxHp = u.hp = e.health * power * DailyChallenge.EnemyHealthMul(setup);
            u.damage = e.damage * (s.damagePower >= 0f ? s.damagePower : Mathf.Pow(power, 0.85f)) * DailyChallenge.EnemyDamageMul(setup);
            u.attackSpeed = e.attackSpeed;
            u.range = e.range;
            u.moveSpeed = e.moveSpeed;
            u.attackStyle = e.attackStyle;
            u.projectile = e.projectile;
            u.critChance = 0.03f;
            u.radius = 0.3f * e.visual.size;
            u.aggroRange = e.archetype == EnemyArchetype.Archer || e.archetype == EnemyArchetype.Shaman ? 4.2f : 3.2f;
            u.role = e.archetype == EnemyArchetype.Brute ? CombatRole.Tank : CombatRole.MeleeDPS;
            if (e.archetype == EnemyArchetype.Shaman) u.ability = HeroAbility.HealAllies;
            if (e.archetype == EnemyArchetype.Runner) u.targeting = TargetPriority.Backline;
            if (HasModifier(WaveModifier.BloodMoon)) u.attackSpeedMul = 1f + Bal.bloodMoonAttackSpeed * modifierStrength;
            SetupTraits(u);
            if (u.Flying) Sfx.Play("cb_wings");
            u.AttachBar(HealthBar.Create(unitRoot));
            enemies.Add(u);
            u.RefreshBar();
        }

        void SpawnBoss(SpawnEntry s)
        {
            bool champion = s.champion;
            var baseEnemy = s.enemy;
            float power = s.power;
            BossSpec b = s.boss;
            if (champion)
            {
                b = new BossSpec
                {
                    displayName = "Champion " + baseEnemy.displayName,
                    health = baseEnemy.health * 7f, damage = baseEnemy.damage * 1.8f, range = baseEnemy.range * 1.2f, attackSpeed = baseEnemy.attackSpeed,
                    moveSpeed = baseEnemy.moveSpeed * 0.85f, mechanics = new List<BossMechanic> { BossMechanic.GroundSlam, BossMechanic.SummonMinions, BossMechanic.Enrage },
                    visual = baseEnemy.visual.Clone(),
                };
                b.visual.size = baseEnemy.visual.size * 1.45f;
                b.visual.crown = true;
            }
            var u = NewUnit(b.displayName, Team.Enemy, b.visual, new Color(1f, 0.25f, 0.2f, 1f), new Vector2(s.pos.HasValue ? s.pos.Value.x * (HalfWidth - 1.4f) : 0f, TopY + 1f), false, true);
            u.isBoss = true;
            u.xpValue = (champion ? Bal.xpChampion : Bal.xpBoss) * s.xpMult;
            if (HasModifier(WaveModifier.BloodMoon)) u.attackSpeedMul = 1f + Bal.bloodMoonAttackSpeed * modifierStrength;
            u.boss = b;
            u.maxHp = u.hp = b.health * power;
            u.damage = b.damage * (s.damagePower >= 0f ? s.damagePower : Mathf.Pow(power, 0.85f));
            u.ultDamageLeft = u.maxHp * Bal.ultBossDamageCap;
            u.attackSpeed = b.attackSpeed;
            u.range = b.range;
            u.moveSpeed = b.moveSpeed;
            u.attackStyle = AttackStyle.Melee;
            u.radius = 0.35f * b.visual.size;
            u.aggroRange = 4f;
            u.role = CombatRole.Tank;
            u.bossMechanicTimer = 5f;
            u.AttachBar(HealthBar.Create(unitRoot));
            enemies.Add(u);
            currentBoss = u;
            BossSpawned?.Invoke(u);
            Banner?.Invoke(b.displayName.ToUpperInvariant(), new Color(1f, 0.35f, 0.25f));
            Fx.Shake(champion ? 0.25f : 0.45f, 0.8f);
            Fx.Flash(new Vector3(0, TopY - 1f, 0), new Color(1f, 0.3f, 0.2f), 10f, 0.8f);
            CombatAudio.BossEntrance(u);
            Sfx.Music("boss");
        }

        Unit SpawnSummon(Unit owner, Vector2 pos, float powerMul, SummonPool pool = SummonPool.Minion)
        {
            // Each god's generic minion, reusing its rare melee hero's look.
            var godHeroes = GameDatabase.Instance.God(setup.god).heroes;
            var basis = setup.god == GodId.Hades ? godHeroes.First(h => h.displayName == "Skeleton Warrior") : godHeroes.First(h => h.rarity == Rarity.Rare);
            var u = SpawnHero(basis, pos, owner != null && owner.hero != null ? owner.heroLevel : HeroLevel(basis), 1, pool, powerMul);
            Sfx.Play("{god}_spawn");
            return u;
        }

        // ------------------------------------------------------------ AI

        void TickUnit(Unit u, float dt)
        {
            if (u == null) return;
            if (u.dead) { if (u.view && u.view.Dying) u.view.Tick(dt, false); return; }
            if (u.spawning) return; // Hades minion still inside its spawn fog

            if (u.expiresAt > 0f && simTime >= u.expiresAt) { Fx.Smoke(u.Pos, new Color(0.5f, 0.9f, 0.75f, 0.5f), 3, 0.5f); u.hp = 0f; Die(u, null); return; }
            bool wasDisabled = u.Disabled;
            TickStatuses(u, dt);
            if (u.dead) return;
            u.TickLimits(dt, wasDisabled);

            float tint = 0f; Color? tintCol = null;
            if (u.Has(StatusType.Freeze)) { tint = 0.55f; tintCol = new Color(0.6f, 0.9f, 1f); }
            else if (u.Has(StatusType.Poison)) { tint = 0.25f; tintCol = new Color(0.4f, 1f, 0.3f); }
            else if (u.Has(StatusType.Burn)) { tint = 0.25f; tintCol = new Color(1f, 0.5f, 0.1f); }
            else if (u.Has(StatusType.Curse)) { tint = 0.25f; tintCol = new Color(0.6f, 0.2f, 0.9f); }
            else if (u.enraged) { tint = 0.3f; tintCol = new Color(1f, 0.2f, 0.1f); }

            if (u.dragging) { u.view.Tick(dt, false, tint, tintCol); u.view.SetSortingByY(u.Pos.y, 5000); return; }
            if (u.Disabled) { u.view.Tick(dt, false, tint, tintCol); return; }
            // Summon / boss-arrival clip: the unit materialises in place before it acts.
            if (u.view.InIntro) { u.view.Tick(dt, false, tint, tintCol); u.view.SetSortingByY(u.Pos.y); return; }
            if (u.revealHoldUntil > simTime) { u.view.Tick(dt, false, tint, tintCol); u.view.SetSortingByY(u.Pos.y); return; }

            if (u.attackCooldown > 0) u.attackCooldown -= dt;

            // passive auras
            if (u.team == Team.Player && setup.god == GodId.Poseidon && !u.isGod)
                Heal(u, u.maxHp * godDef.passive.value1 * dt, false);
            if (u.ability == HeroAbility.RallyAura && (auraTimer -= dt) <= 0f)
            {
                auraTimer = 0.5f;
                foreach (var a in players) if (a.Alive && Vector2.Distance(a.Pos, u.Pos) < u.abilityV2) a.AddStatus(StatusType.AttackSpeedBuff, 0.8f, u.abilityV1 * u.abilityMult);
            }
            if (u.isBoss) TickBoss(u, dt);
            else if (u.team == Team.Enemy) TickTraits(u, dt);

            // targeting
            if (u.target == null || !u.target.Alive || Random.value < dt * 2f) u.target = FindTarget(u);

            bool moving = false;
            if (u.target != null)
            {
                Vector2 to = u.target.Pos - u.Pos;
                float dist = to.magnitude - u.radius - u.target.radius;
                u.view.SetFacing(to.x == 0 ? (u.team == Team.Player ? 1 : -1) : to.x);
                if (dist <= u.range)
                {
                    if (u.attackCooldown <= 0f)
                    {
                        u.attackCooldown = 1f / Mathf.Max(0.1f, u.AttackSpeedNow);
                        Attack(u, u.target);
                    }
                }
                else if (!u.isGod)
                {
                    MoveTowards(u, u.target.Pos, dt);
                    moving = true;
                }
            }
            else if (!u.isGod)
            {
                Vector2 dest = u.team == Team.Player ? u.homePosition : god.Pos;
                if ((dest - u.Pos).sqrMagnitude > 0.05f) { MoveTowards(u, dest, dt); moving = true; }
            }

            ClampToField(u);
            u.view.Tick(dt, moving, tint, tintCol);
            u.view.SetSortingByY(u.Pos.y);
        }

        void MoveTowards(Unit u, Vector2 dest, float dt)
        {
            var p = u.Pos;
            var np = Vector2.MoveTowards(p, dest, u.MoveSpeedNow * dt);
            u.transform.position = np;
            u.view.SetFacing(dest.x - p.x);
        }

        void ClampToField(Unit u)
        {
            var p = u.transform.position;
            p.x = Mathf.Clamp(p.x, -HalfWidth + 0.3f, HalfWidth - 0.3f);
            if (u.team == Team.Player && !u.isGod) p.y = Mathf.Clamp(p.y, GodY - 0.3f, TopY + 0.5f);
            u.transform.position = p;
        }

        void Separate(List<Unit> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (!a.Alive || a.isGod || a.dragging) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    var b = list[j];
                    if (!b.Alive || b.dragging) continue;
                    if (a.Flying != b.Flying) continue;
                    Vector2 d = a.Pos - b.Pos;
                    float min = (a.radius + b.radius) * 0.9f;
                    float m = d.sqrMagnitude;
                    if (m < min * min && m > 0.0001f)
                    {
                        float dist = Mathf.Sqrt(m);
                        Vector2 push = d / dist * (min - dist) * 0.5f;
                        a.transform.position += (Vector3)push;
                        if (!b.isGod) b.transform.position -= (Vector3)push;
                    }
                    else if (m <= 0.0001f) a.transform.position += (Vector3)Random.insideUnitCircle * 0.05f;
                }
            }
        }

        Unit FindTarget(Unit u)
        {
            if (u.team == Team.Player)
            {
                Unit best = null;
                float bestScore = float.MaxValue;
                foreach (var e in enemies)
                {
                    if (!e.Alive) continue;
                    if (e.Pos.y > TopY + 0.3f) continue; // not yet on the field
                    float d = Vector2.Distance(u.Pos, e.Pos);
                    if (u.isGod && d > u.range + e.radius + u.radius) continue;
                    float score = u.targeting switch
                    {
                        TargetPriority.Backline => -e.Pos.y + (e.enemy != null && (e.enemy.archetype == EnemyArchetype.Archer || e.enemy.archetype == EnemyArchetype.Shaman) ? -5f : 0f),
                        TargetPriority.LowestHealth => e.hp,
                        _ => d + (u.role == CombatRole.Tank ? Vector2.Distance(e.Pos, god.Pos) * 0.5f : 0f),
                    };
                    if (score < bestScore) { bestScore = score; best = e; }
                }
                return best;
            }
            else
            {
                if (u.HasTrait(EnemyTrait.Infiltrator)) return InfiltratorTarget(u);
                // taunters first
                foreach (var p in players)
                    if (p.Alive && p.tauntRadius > 0 && Vector2.Distance(p.Pos, u.Pos) < p.tauntRadius + 0.5f) return p;
                Unit best = null;
                float bestD = u.aggroRange;
                foreach (var p in players)
                {
                    if (!p.Alive || p.isGod || p.dragging) continue;
                    float d = Vector2.Distance(u.Pos, p.Pos);
                    if (u.targeting == TargetPriority.Backline && (p.role == CombatRole.RangedDPS || p.role == CombatRole.Mage || p.role == CombatRole.Healer)) d -= 1.5f;
                    if (d < bestD) { bestD = d; best = p; }
                }
                return best ?? (god.Alive ? god : null);
            }
        }

        /// <summary>Runs past the front line to the ranged heroes, then the god. Only a taunt right next to it stops it.</summary>
        Unit InfiltratorTarget(Unit u)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            foreach (var p in players)
            {
                if (!p.Alive || p.isGod || p.dragging) continue;
                float d = Vector2.Distance(u.Pos, p.Pos);
                if (p.tauntRadius > 0 && d < Mathf.Min(1.6f, p.tauntRadius)) return p;
                bool back = BlessingState.IsRanged(p.role) || p.role == CombatRole.Healer || p.role == CombatRole.Support;
                if (back && d < bestD) { bestD = d; best = p; }
            }
            return best ?? (god.Alive ? god : null);
        }

        // ------------------------------------------------------------ statuses

        void TickStatuses(Unit u, float dt)
        {
            for (int i = u.statuses.Count - 1; i >= 0; i--)
            {
                var s = u.statuses[i];
                s.time -= dt;
                if (s.type == StatusType.Poison || s.type == StatusType.Burn)
                {
                    s.tick -= dt;
                    if (s.tick <= 0f)
                    {
                        s.tick = 0.5f;
                        DealDamage(s.source, u, s.value * 0.5f, s.type == StatusType.Burn ? Element.Fire : Element.Curse, false, true, true);
                        // a unit that revived from this tick has lost all its statuses
                        if (u.dead || i >= u.statuses.Count || u.statuses[i] != s) return;
                    }
                }
                if (s.time <= 0f) u.statuses.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------ attacks

        /// <summary>Abilities that trigger on an attack (and so get the Ability animation); the rest are passive.</summary>
        static bool IsProcAbility(HeroAbility a) => a switch
        {
            HeroAbility.None or HeroAbility.Taunt or HeroAbility.RallyAura or HeroAbility.ReviveOnce or HeroAbility.Rebirth
                or HeroAbility.Dash or HeroAbility.Lifesteal or HeroAbility.Pierce or HeroAbility.Thorns or HeroAbility.TimeWarp => false,
            _ => true,
        };

        void Attack(Unit u, Unit target)
        {
            bool ranged = u.attackStyle != AttackStyle.Melee;
            // The ability roll happens when the swing starts, so a proc swing can play the Ability clip;
            // its damage still resolves exactly once, on that clip's impact frame.
            int next = u.attackCount + 1;
            bool proc = u.ability != HeroAbility.None && (u.abilityEvery <= 0 || next % u.abilityEvery == 0) && Random.value <= u.abilityChance;
            if (u.view.SpriteAnim != null && !u.view.SpriteAnim.InSpecial)
            {
                // A previous swing that never reached its impact frame resolves now: damage is never lost or doubled.
                if (u.pendingImpact != null) { var prev = u.pendingImpact; u.pendingImpact = null; prev(); }
                // Ability clip only for real procs (every Nth swing or a chance roll); abilities that fire on every
                // attack (abilityEvery 0, chance 1, e.g. Thunder Mage's chain) keep the normal attack clip.
                bool special = u.abilityEvery >= 2 || u.abilityChance < 0.999f;
                bool abilityClip = proc && special && IsProcAbility(u.ability) && u.view.PlayAbility(u.AttackSpeedNow);
                if (abilityClip) HeroFx.AbilityCast(u);
                else u.view.PlayAttack(ranged, u.AttackSpeedNow);
                u.pendingImpact = () =>
                {
                    var t = target != null && target.Alive ? target : FindTarget(u);
                    if (t == null || !t.Alive) return;
                    ResolveAttack(u, t, ranged, proc);
                };
                return;
            }
            // Procedural rig, or a boss mid-special (its special animation stands in for the swing).
            if (u.view.SpriteAnim == null) u.view.PlayAttack(ranged, u.AttackSpeedNow);
            else if (u.pendingImpact != null) { var prev = u.pendingImpact; u.pendingImpact = null; prev(); }
            ResolveAttack(u, target, ranged, proc);
        }

        void ResolveAttack(Unit u, Unit target, bool ranged, bool proc)
        {
            u.attackCount++;
            CombatAudio.Attack(u, proc);

            var targets = new List<Unit> { target };
            if (proc && u.ability == HeroAbility.Multishot) targets.AddRange(NearestEnemiesOf(u, target, Mathf.RoundToInt(u.abilityV1 * (u.stars >= 3 ? 1.5f : 1f)), 6f));
            if (u.isGod) { /* gods never multi-shot via ability */ }

            foreach (var t in targets)
            {
                var tt = t;
                switch (u.attackStyle)
                {
                    case AttackStyle.Melee:
                        Schedule(0.12f / Mathf.Max(1f, u.AttackSpeedNow), () =>
                        {
                            if (!u.Alive || !tt.Alive) return;
                            float dealt = DealDamage(u, tt, u.damage, u.element, true, false);
                            OnHitEffects(u, tt, dealt, proc);
                        });
                        break;
                    case AttackStyle.Beam:
                    {
                        var from = u.view.MuzzleWorld;
                        Fx.Lightning(from, tt.view.CenterWorld, ElementColor(u), u.isGod ? 0.28f : 0.18f, 0.2f);
                        Fx.Flash(tt.view.CenterWorld, ElementColor(u), 1f, 0.2f);
                        float dealt = DealDamage(u, tt, u.damage, u.element, true, false);
                        OnHitEffects(u, tt, dealt, proc);
                        break;
                    }
                    default:
                    {
                        if (u.isGod && godDef.id == GodId.Hades && HadesFx.Ready)
                        {
                            // Soul Drain: the same single hit as the old orb (same damage call and on-hit effects),
                            // resolved when the soul is torn out; the soul then flies from the enemy to Hades' hand.
                            float dealt = DealDamage(u, tt, u.damage, u.element, true, false);
                            OnHitEffects(u, tt, dealt, proc);
                            var caster = u;
                            Vector3 hand = caster.Pos; // last known place, in case the battle is closed while the soul still flies
                            HadesFx.SoulDrain(tt, () => hand = caster != null && caster.view != null ? caster.view.MuzzleWorld : hand, new Color(1f, 1f, 1f, 0.95f),
                                () => { if (caster != null && caster.view != null) Fx.Flash(caster.view.MuzzleWorld, new Color(0.75f, 0.45f, 1f), 0.7f, 0.18f); });
                            break;
                        }
                        var p = GetProjectile();
                        int pierce = u.ability == HeroAbility.Pierce ? Mathf.RoundToInt(u.abilityV1) : 0;
                        p.Launch(u, tt, u.view.MuzzleWorld, u.damage, u.projectile, ElementColor(u), pierce, (proj, hitUnit) =>
                        {
                            if (hitUnit == null || !hitUnit.Alive) return;
                            CombatAudio.ProjectileHit(u, hitUnit);
                            float dealt = DealDamage(u, hitUnit, proj.damage, u.element, true, false);
                            OnHitEffects(u, hitUnit, dealt, proc);
                        });
                        break;
                    }
                }
            }
            if (u.isGod) GodPassiveOnAttack(target);
            if ((u.ability == HeroAbility.Dash && proc) && u.attackCount > 1) Schedule(0.2f, () => Dash(u));
        }

        Projectile GetProjectile()
        {
            foreach (var p in projectiles) if (!p.active) return p;
            var np = Projectile.Create(projectileRoot);
            projectiles.Add(np);
            return np;
        }

        public Color ElementColor(Unit u)
        {
            if (u.team == Team.Enemy) return new Color(1f, 0.45f, 0.35f);
            return u.element switch
            {
                Element.Lightning => new Color(0.55f, 0.85f, 1f),
                Element.Undead => new Color(0.4f, 1f, 0.7f),
                Element.Water => new Color(0.3f, 0.85f, 1f),
                Element.Fire => new Color(1f, 0.55f, 0.2f),
                _ => new Color(1f, 0.95f, 0.8f),
            };
        }

        List<Unit> NearestEnemiesOf(Unit u, Unit exclude, int count, float maxDist)
        {
            var pool = u.team == Team.Player ? enemies : players;
            return pool.Where(e => e.Alive && e != exclude && e.Pos.y < TopY + 0.3f && Vector2.Distance(e.Pos, exclude.Pos) < maxDist)
                .OrderBy(e => Vector2.Distance(e.Pos, exclude.Pos)).Take(count).ToList();
        }

        List<Unit> InRadius(List<Unit> pool, Vector2 c, float r)
        {
            var res = new List<Unit>();
            foreach (var e in pool) if (e.Alive && (e.Pos - c).sqrMagnitude <= (r + e.radius) * (r + e.radius)) res.Add(e);
            return res;
        }

        void OnHitEffects(Unit u, Unit t, float dealt, bool proc)
        {
            if (u == null) return;
            if (proc) ApplyAbility(u, u.ability, u.abilityV1, u.abilityV2, t, dealt);
            if (u.secondary != HeroAbility.None)
            {
                bool cc = u.secondary == HeroAbility.StunHit || u.secondary == HeroAbility.FreezeHit || u.secondary == HeroAbility.Knockback || u.secondary == HeroAbility.Summon || u.secondary == HeroAbility.ShieldAllies || u.secondary == HeroAbility.ChainLightning;
                if (!cc || u.attackCount % 3 == 0) ApplyAbility(u, u.secondary, u.secondaryV1, u.secondaryV2, t, dealt);
            }
            if (u.divine != HeroAbility.None && u.attackCount % MergePowers.Every(u.divine) == 0) ApplyAbility(u, u.divine, u.divineV1, u.divineV2, t, dealt);
            if (u.team == Team.Player && !u.isGod)
            {
                float burn = blessings.Sum(BlessingEffect.BurnOnHit) / 100f;
                if (burn > 0 && t.Alive) t.AddStatus(StatusType.Burn, 3f, u.damage * burn, u);
                float poison = blessings.Sum(BlessingEffect.PoisonOnHit) / 100f;
                if (poison > 0 && t.Alive) t.AddStatus(StatusType.Poison, 4f, u.damage * poison, u);
                float slow = blessings.Sum(BlessingEffect.SlowOnHit) / 100f;
                if (slow > 0 && t.Alive) t.AddStatus(StatusType.Slow, 2f, slow);
                float ls = blessings.Sum(BlessingEffect.Lifesteal) / 100f;
                if (u.ability == HeroAbility.Lifesteal) ls += u.abilityV1 * u.abilityMult;
                if (ls > 0) Heal(u, dealt * Mathf.Min(Bal.maxLifesteal, ls), false);
            }
            if (u.HasTrait(EnemyTrait.Wounding) && t.Alive) t.AddStatus(StatusType.Wound, Bal.woundDuration, 1f);
            if (u.ability == HeroAbility.Execute) TryExecute(u, t, u.abilityV1);
            if (u.team == Team.Enemy && u.ability == HeroAbility.HealAllies && u.attackCount % 3 == 0)
                foreach (var a in InRadius(enemies, u.Pos, 2.5f)) Heal(a, u.damage * 1.5f, true);
        }

        void ApplyAbility(Unit u, HeroAbility ab, float v1, float v2, Unit t, float dealt)
        {
            float m = u.abilityMult;
            var foes = u.team == Team.Player ? enemies : players;
            var friends = u.team == Team.Player ? players : enemies;
            switch (ab)
            {
                case HeroAbility.ChainLightning:
                    ChainLightning(u, t, Mathf.RoundToInt(v1 + (u.stars - 1) + (u.team == Team.Player ? blessings.Sum(BlessingEffect.ChainJumps) : 0)), u.damage * v2 * m);
                    break;
                case HeroAbility.Cleave:
                case HeroAbility.Splash:
                {
                    var c = t != null ? t.Pos : u.Pos;
                    Fx.Ring(c, ElementColor(u), v1 * 2f, 0.35f);
                    if (ab == HeroAbility.Splash) Fx.Flash(c, ElementColor(u), v1 * 1.5f, 0.3f);
                    foreach (var e in InRadius(foes, c, v1)) if (e != t) DealDamage(u, e, u.damage * v2 * m, u.element, false, true);
                    break;
                }
                case HeroAbility.HealAllies:
                {
                    var hurt = InRadius(friends, u.Pos, v2).OrderBy(a => a.HpFraction).Take(3);
                    foreach (var a in hurt)
                    {
                        Heal(a, u.damage * v1 * m * SupportMul(u), true);
                        Fx.Lightning(u.view.MuzzleWorld, a.view.CenterWorld, new Color(0.5f, 1f, 0.6f), 0.08f, 0.25f, 5);
                    }
                    break;
                }
                case HeroAbility.ShieldAllies:
                    foreach (var a in InRadius(friends, u.Pos, v2)) if (!a.isGod || u.team == Team.Enemy) AddShield(a, a.maxHp * v1 * m * SupportMul(u));
                    Fx.Ring(u.Pos, new Color(0.7f, 0.9f, 1f), v2 * 2f, 0.4f);
                    break;
                case HeroAbility.Summon:
                    if (u.team == Team.Player && !u.isSummon) // summoned units never summon
                        for (int i = 0; i < Mathf.RoundToInt(v1) && Minions < MaxMinions; i++)
                        {
                            var pos = u.Pos + Random.insideUnitCircle * 0.8f + Vector2.up * 0.3f;
                            Fx.Smoke(pos, new Color(0.3f, 0.8f, 0.6f, 0.7f), 3, 0.4f);
                            SpawnSummon(u, pos, v2 * m);
                        }
                    break;
                case HeroAbility.PoisonHit:
                    if (t.Alive) t.AddStatus(StatusType.Poison, v2, u.damage * v1 * m, u);
                    break;
                case HeroAbility.BurnHit:
                    if (t.Alive) { t.AddStatus(StatusType.Burn, v2, u.damage * v1 * m, u); Fx.Burst(t.view.CenterWorld, new Color(1f, 0.5f, 0.1f), 4, 1.5f, 0.18f, 0.4f, -2f); }
                    break;
                case HeroAbility.FreezeHit:
                    if (t.Alive) { t.AddStatus(StatusType.Freeze, v1 * m, 1f); Fx.Burst(t.view.CenterWorld, new Color(0.7f, 0.95f, 1f), 6, 2f, 0.2f, 0.4f, 0f); }
                    break;
                case HeroAbility.SlowHit:
                    if (t.Alive) t.AddStatus(StatusType.Slow, v2, Mathf.Min(0.7f, v1 * m));
                    break;
                case HeroAbility.StunHit:
                    if (t.Alive) { t.AddStatus(StatusType.Stun, v1 * m, 1f); Fx.Number(t.view.HeadWorld, "STUN", new Color(1f, 0.95f, 0.4f), 0.6f, 0.6f); }
                    break;
                case HeroAbility.Knockback:
                    if (t.Alive) Knockback(t, (t.Pos - u.Pos).normalized, v1 * m);
                    break;
                case HeroAbility.CurseHit:
                    if (t.Alive) t.AddStatus(StatusType.Curse, v2, v1 * m);
                    break;
                case HeroAbility.Execute:
                    TryExecute(u, t, v1);
                    break;
            }
        }

        float SupportMul(Unit u) => u.team == Team.Player ? 1f + blessings.Sum(BlessingEffect.HealingPct) / 100f : 1f;

        void TryExecute(Unit u, Unit t, float threshold)
        {
            if (t == null || !t.Alive || t.isBoss || t.isGod) return;
            if (t.HpFraction <= threshold)
            {
                Fx.Number(t.view.HeadWorld, "EXECUTE", new Color(0.8f, 0.4f, 1f), 0.8f);
                DealDamage(u, t, t.hp + t.shield + 1, Element.Physical, false, true, true);
            }
        }

        void ChainLightning(Unit u, Unit first, int jumps, float dmg)
        {
            var hit = new HashSet<Unit> { first };
            var from = first;
            var foes = u.team == Team.Player ? enemies : players;
            for (int i = 0; i < jumps; i++)
            {
                Unit next = null;
                float best = 3.2f;
                foreach (var e in foes)
                {
                    if (!e.Alive || hit.Contains(e)) continue;
                    float d = Vector2.Distance(e.Pos, from.Pos);
                    if (d < best) { best = d; next = e; }
                }
                if (next == null) break;
                Fx.Lightning(from.view.CenterWorld, next.view.CenterWorld, ElementColor(u), 0.14f, 0.22f, 6);
                hit.Add(next);
                DealDamage(u, next, dmg, Element.Lightning, true, true);
                from = next;
            }
        }

        public void Knockback(Unit t, Vector2 dir, float dist)
        {
            if (t.isGod) return;
            if (t.isBoss) dist *= 0.15f;
            dist *= t.TakeKnockback();
            if (dir.sqrMagnitude < 0.01f) dir = t.team == Team.Enemy ? Vector2.up : Vector2.down;
            t.transform.position += (Vector3)(dir.normalized * dist);
        }

        void Dash(Unit u)
        {
            if (u == null || !u.Alive) return;
            var target = enemies.Where(e => e.Alive && e.Pos.y < TopY).OrderByDescending(e => e.Pos.y).FirstOrDefault();
            if (target == null) return;
            Fx.Smoke(u.Pos, new Color(1, 1, 1, 0.6f), 3, 0.5f);
            u.transform.position = target.Pos + new Vector2(Random.Range(-0.4f, 0.4f), -0.4f);
            u.target = target;
            Fx.Flash(u.view.CenterWorld, ElementColor(u), 1.5f, 0.25f);
        }

        // ------------------------------------------------------------ damage & healing

        /// <returns>Damage actually dealt to health and shield.</returns>
        public float DealDamage(Unit src, Unit t, float amount, Element el, bool canCrit, bool isAbility, bool silentNumbers = false)
        {
            if (t == null || !t.Alive) return 0f;
            bool crit = false;
            if (canCrit && src != null && Random.value < src.critChance)
            {
                crit = true;
                amount *= src.critDamage;
            }
            if (src != null && src.team == Team.Player)
            {
                amount *= OutgoingMul(src, t, el);
            }
            if (t.team == Team.Player) amount *= IncomingMul(t) * HordeFury;
            if (t.Has(StatusType.Curse)) amount *= 1f + t.StatusValue(StatusType.Curse);
            if (t.isGod && setup.mode == GameMode.Campaign && setup.stage == 0 && setup.world == 0) amount *= 0.6f; // gentle first battle
            amount *= Random.Range(0.92f, 1.08f);
            amount = Mathf.Min(amount, hitLimit); // Ultimate against a boss: the cap applies after every multiplier

            float dealt = amount;
            if (t.shield > 0)
            {
                float absorbed = Mathf.Min(t.shield, amount);
                t.shield -= absorbed;
                amount -= absorbed;
            }
            t.hp -= amount;
            t.lastHitTime = simTime;
            t.view.PlayHit(crit ? new Color(1f, 0.9f, 0.4f) : Color.white, crit || dealt >= t.maxHp * 0.025f);
            if (!silentNumbers || isAbility) HeroFx.Impact(t, src != null && src.team == Team.Enemy ? Element.Physical : el, crit || isAbility);
            t.RefreshBar();

            if (!silentNumbers || dealt >= 1f)
            {
                var col = t.team == Team.Player ? new Color(1f, 0.45f, 0.4f) : crit ? new Color(1f, 0.85f, 0.2f) : Color.white;
                if (el == Element.Curse && t.team == Team.Enemy) col = new Color(0.6f, 1f, 0.5f);
                if (el == Element.Fire && t.team == Team.Enemy) col = new Color(1f, 0.6f, 0.3f);
                if (t.team == Team.Enemy || t.isGod || Random.value < 0.4f)
                {
                    bool heavy = t.team == Team.Enemy && dealt >= t.maxHp * 0.12f;
                    Fx.Number(t.view.HeadWorld + Vector3.up * 0.2f, crit ? Mathf.RoundToInt(dealt) + "!" : Mathf.RoundToInt(dealt).ToString(), col, crit ? 1.5f : heavy ? 1.1f : (silentNumbers ? 0.6f : 0.85f), crit ? 0.95f : 0.8f);
                    if (crit && t.team == Team.Enemy) Fx.Sprite(SpriteFactory.Spark, t.view.HeadWorld + Vector3.up * 0.35f, new Color(1f, 0.8f, 0.3f, 0.9f), 0.22f, 0.6f, 1.6f, default, true, 0, 20500);
                    if (t.team == Team.Enemy && (t.isBoss ? crit && dealt >= t.maxHp * 0.03f : heavy && (crit || src == null || src.isGod))) HitStop(t.isBoss ? 0.07f : 0.045f);
                }
            }
            if (crit)
            {
                Fx.Burst(t.view.CenterWorld, new Color(1f, 0.85f, 0.3f), 6, 3f, 0.18f, 0.35f, 0f);
                Sfx.Play("crit");
            }
            else if (!silentNumbers) Fx.Sprite(SpriteFactory.Spark, t.view.CenterWorld, ElementColorFor(src), 0.18f, 0.35f, 0.7f, default, true, 0, 300);

            // thorns
            if (src != null && !isAbility && src.Alive && src.attackStyle == AttackStyle.Melee && src.team != t.team)
            {
                float th = (t.ability == HeroAbility.Thorns ? t.abilityV1 : 0) + (t.secondary == HeroAbility.Thorns ? t.secondaryV1 : 0);
                if (t.team == Team.Player && !t.isGod) th += blessings.Sum(BlessingEffect.Thorns) / 100f;
                if (th > 0) DealDamage(null, src, dealt * th, Element.Physical, false, true, true);
            }

            // execute blessing
            if (t.team == Team.Enemy && t.Alive && !t.isBoss && !t.HasTrait(EnemyTrait.Elite))
            {
                float ex = blessings.Sum(BlessingEffect.ExecuteThreshold) / 100f;
                if (ex > 0 && t.hp / t.maxHp <= ex)
                {
                    Fx.Number(t.view.HeadWorld, "JUDGED", new Color(1f, 0.85f, 0.3f), 0.7f);
                    t.hp = 0;
                }
            }

            if (t.hp <= 0f) Die(t, src);
            if (t.isGod && (simTime - lastGodHitShake) > 0.5f && dealt > t.maxHp * 0.03f) { lastGodHitShake = simTime; Fx.Shake(0.08f, 0.15f); CombatAudio.GodHurt(); }
            return dealt;
        }

        float lastGodHitShake;
        float hitLimit = float.MaxValue;

        Color ElementColorFor(Unit u) => u == null ? Color.white : ElementColor(u);

        /// <summary>Heals within the unit's healing budget (players regain only a limited share of health per second, so
        /// stacked sustain cannot make anyone immortal). ignoreLimit is for rare one-off heals.</summary>
        public void Heal(Unit u, float amount, bool showNumber, bool ignoreLimit = false)
        {
            if (u == null || !u.Alive || amount <= 0) return;
            if (u.Has(StatusType.Wound)) amount *= Bal.woundHealing;
            if (u.team == Team.Player && !ignoreLimit)
            {
                amount = Mathf.Min(amount, u.healBudget, u.maxHp - u.hp);
                u.healBudget -= amount;
                if (amount <= 0f) return;
            }
            float before = u.hp;
            u.hp = Mathf.Min(u.maxHp, u.hp + amount);
            if (showNumber && u.hp - before >= 1f) HeroFx.Heal(u);
            if (showNumber && u.hp - before >= 1f) Fx.Number(u.view.HeadWorld, "+" + Mathf.RoundToInt(u.hp - before), new Color(0.45f, 1f, 0.5f), 0.7f);
            u.RefreshBar();
        }

        public void AddShield(Unit u, float amount)
        {
            if (u == null || !u.Alive) return;
            u.shield = Mathf.Min(u.maxHp * 0.6f, u.shield + amount);
            HeroFx.Shield(u);
            u.RefreshBar();
        }

        /// <summary>Set by the HUD where ads exist: asks the player to watch an ad to bring the god back. ok(true) revives.</summary>
        public System.Action<System.Action<bool>> ReviveOffer;
        bool adReviveUsed, adReviveAsking;

        void Die(Unit u, Unit killer)
        {
            if (u.dead || adReviveAsking) return;
            // the god falls: once per battle the player may watch an ad to rise again
            if (u.isGod && ReviveOffer != null && !adReviveUsed && state == State.Fighting)
            {
                adReviveUsed = true;
                adReviveAsking = true;
                u.hp = 1f;
                paused = true;
                ReviveOffer(ok =>
                {
                    adReviveAsking = false;
                    paused = false;
                    if (this == null || u == null) return;
                    if (!ok) { Die(u, killer); return; }
                    u.hp = u.maxHp;
                    u.statuses.Clear();
                    Banner?.Invoke("REVIVED!", new Color(1f, 0.9f, 0.4f));
                    Fx.Flash(u.view.CenterWorld, new Color(1f, 0.9f, 0.5f), 6f, 0.8f);
                    Fx.Burst(u.view.CenterWorld, new Color(1f, 0.9f, 0.5f), 30, 5f, 0.3f, 1f, 1f);
                    foreach (var e in InRadius(enemies, u.Pos, 3f)) DealDamage(u, e, e.maxHp * 0.25f, Element.Lightning, false, true);
                    u.RefreshBar();
                });
                return;
            }
            // Revive mechanics
            if (u.isGod && !godRevived && blessings.Has(BlessingEffect.GodRevive))
            {
                godRevived = true;
                u.hp = u.maxHp * blessings.Sum(BlessingEffect.GodRevive) / 100f;
                u.statuses.Clear();
                Banner?.Invoke("IMMORTALITY!", new Color(1f, 0.9f, 0.4f));
                Sfx.Play("{god}_revive");
                GodGesture("revive"); // Hades: purple souls orbit him and restore his energy (standing heal, no corpse)
                Fx.Flash(u.view.CenterWorld, new Color(1f, 0.9f, 0.5f), 6f, 0.8f);
                Fx.Burst(u.view.CenterWorld, new Color(1f, 0.9f, 0.5f), 30, 5f, 0.3f, 1f, 1f);
                u.RefreshBar();
                return;
            }
            if (u.reviveAvailable)
            {
                u.reviveAvailable = false;
                u.hp = u.maxHp * u.abilityV1;
                u.statuses.Clear();
                Fx.Smoke(u.Pos, new Color(0.8f, 0.8f, 0.7f, 0.7f), 4, 0.5f);
                Fx.Number(u.view.HeadWorld, "RISE!", new Color(0.5f, 1f, 0.7f), 0.8f);
                u.RefreshBar();
                return;
            }
            if (u.rebirthAvailable)
            {
                u.rebirthAvailable = false;
                float mult = u.ability == HeroAbility.Rebirth ? u.abilityV1 : u.hero != null ? u.hero.secondaryValue1 : 1f;
                foreach (var e in InRadius(enemies, u.Pos, 2.4f)) DealDamage(u, e, u.damage * mult * 3f, Element.Fire, false, true);
                Fx.Flash(u.view.CenterWorld, new Color(1f, 0.6f, 0.2f), 5f, 0.6f);
                Fx.Burst(u.view.CenterWorld, new Color(1f, 0.6f, 0.2f), 30, 5f, 0.3f, 0.8f, 1f);
                Fx.Shake(0.15f, 0.3f);
                u.hp = u.maxHp * 0.5f;
                u.statuses.Clear();
                u.RefreshBar();
                return;
            }
            if (u.HasTrait(EnemyTrait.Undying) && !u.resurrected)
            {
                // Undead Legion: rises once, pays its XP only on the final death
                u.resurrected = true;
                u.hp = u.maxHp * Bal.undeadLegionHealth;
                u.statuses.Clear();
                Fx.Smoke(u.Pos, new Color(0.4f, 1f, 0.6f, 0.7f), 4, 0.5f);
                Fx.Number(u.view.HeadWorld, "RISES!", new Color(0.5f, 1f, 0.7f), 0.8f);
                u.RefreshBar();
                return;
            }
            if (u.team == Team.Player && !u.isGod && !u.isSummon && !u.resurrected && Random.value < blessings.Sum(BlessingEffect.HeroResurrection) / 100f)
            {
                u.resurrected = true; // at most once per hero
                u.hp = u.maxHp * 0.4f;
                u.statuses.Clear();
                Fx.Flash(u.view.CenterWorld, new Color(1f, 1f, 0.8f), 2.5f, 0.6f);
                Fx.Number(u.view.HeadWorld, "RESURRECTED", new Color(1f, 0.95f, 0.6f), 0.7f);
                u.RefreshBar();
                return;
            }

            u.dead = true;
            u.hp = 0;
            u.pendingImpact = null;
            CombatAudio.Death(u);
            u.RefreshBar();
            Fx.Burst(u.view.CenterWorld, u.team == Team.Enemy ? new Color(1f, 0.85f, 0.5f) : new Color(0.7f, 0.85f, 1f), u.isBoss ? 40 : 8, u.isBoss ? 6f : 3f, 0.22f, 0.6f, 3f);
            Fx.Smoke(u.Pos, new Color(0.9f, 0.9f, 0.95f, 0.5f), u.isBoss ? 10 : 3, u.isBoss ? 1.5f : 0.5f);
            if (u.team == Team.Enemy)
            {
                // a little pop on every kill: white flash, a gold ring and a soul spark that floats up
                Fx.Flash(u.view.CenterWorld, new Color(1f, 1f, 0.9f), u.isBoss ? 4f : 1.3f, 0.18f);
                Fx.Ring(u.view.CenterWorld, new Color(1f, 0.85f, 0.4f, 0.8f), u.isBoss ? 3f : 0.9f, 0.32f);
                Fx.Sprite(SpriteFactory.Spark, u.view.CenterWorld, new Color(1f, 0.95f, 0.7f, 0.9f), 0.7f, 0.45f, 0.15f, new Vector3(0, 2.4f, 0), true, 0, 0, 20400);
                if (u.isBoss) HitStop(0.22f);
            }

            if (u.team == Team.Enemy)
            {
                kills++;
                ComboKill();
                GrantXp(u);
                Profile.Data.stats.enemiesKilled++;
                Profile.Track(QuestType.KillEnemies, 1);
                goldFromKills += Mathf.RoundToInt(blessings.Sum(BlessingEffect.GoldOnKill));
                mana = Mathf.Min(Cfg.maxMana, mana + blessings.Sum(BlessingEffect.ManaOnKill));
                // Hades passive: Soul Reap
                if (setup.god == GodId.Hades && !u.isBoss)
                {
                    float chance = godDef.passive.value1 + blessings.Sum(BlessingEffect.SoulHarvest) / 100f;
                    if (Random.value < chance && Minions < MaxMinions)
                    {
                        var pos = u.Pos;
                        Schedule(0.4f, () =>
                        {
                            if (Minions >= MaxMinions) return;
                            Fx.Smoke(pos, new Color(0.3f, 1f, 0.7f, 0.6f), 4, 0.6f);
                            SpawnSummon(null, pos, godDef.passive.value2);
                        });
                    }
                }
                if (u.isBoss)
                {
                    Fx.Shake(0.5f, 0.8f);
                    Banner?.Invoke("BOSS DEFEATED!", new Color(1f, 0.85f, 0.3f));
                    if (currentBoss == u) currentBoss = enemies.FirstOrDefault(e => e.isBoss && e.Alive && e != u);
                    Profile.Data.stats.bossesDefeated++;
                }
            }
            if (u.bar != null) u.bar.gameObject.SetActive(false);
            if (u.team == Team.Enemy) u.view.soulColor = new Color(1f, 0.55f, 0.4f, 0.55f);
            u.view.PlayDeath(() =>
            {
                if (u.team == Team.Player) players.Remove(u); else enemies.Remove(u);
                u.DestroyUnit();
            });

            if (u.isGod) Schedule(Mathf.Max(0.6f, u.view.DeathDuration - 0.3f), () => Finish(false));
        }

        // ------------------------------------------------------------ merge

        public Unit HeroAt(Vector2 world, float maxDist = 0.75f)
        {
            Unit best = null;
            float bestD = maxDist;
            foreach (var p in players)
            {
                if (!p.Alive || p.isGod || p.isSummon) continue;
                float d = Vector2.Distance(world, p.Pos + Vector2.up * 0.4f * p.view.Height);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        public Unit MergeCandidate(Unit dragged)
        {
            if (dragged == null || dragged.stars >= 3) return null;
            Unit best = null;
            float bestD = 1.0f;
            foreach (var p in players)
            {
                if (p == dragged || !p.Alive || p.isGod || p.isSummon || p.hero != dragged.hero || p.stars != dragged.stars) continue;
                float d = Vector2.Distance(p.Pos, dragged.Pos);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        public bool Merge(Unit keep, Unit consume)
        {
            if (keep == null || consume == null || keep.hero != consume.hero || keep.stars != consume.stars || keep.stars >= 3) return false;
            float frac = Mathf.Max(keep.HpFraction, consume.HpFraction);
            consume.dead = true;
            players.Remove(consume);
            consume.DestroyUnit();
            keep.stars++;
            keep.resurrected |= consume.resurrected; // merging does not buy a second resurrection
            keep.reviveAvailable &= consume.reviveAvailable;
            RecalculateHero(keep, false);
            keep.hp = keep.maxHp * Mathf.Clamp01(frac + 0.25f);
            keep.RefreshBar();
            var col = keep.stars == 3 ? new Color(1f, 0.8f, 0.2f) : new Color(0.6f, 0.9f, 1f);
            Fx.Flash(keep.view.CenterWorld, col, 3.5f, 0.6f);
            Fx.Ring(keep.Pos, col, 3f, 0.5f);
            Fx.Burst(keep.view.CenterWorld, col, keep.stars == 3 ? 30 : 16, 4f, 0.25f, 0.7f, 2f);
            if (keep.stars == 3) { Fx.Shake(0.15f, 0.3f); SkyBolt(keep.view.CenterWorld, col, 1f); }
            HeroFx.Merge(keep);
            var gained = keep.stars == 3 ? MergePowers.Divine(keep.hero) : MergePowers.Evolved(keep.hero);
            Fx.Number(keep.view.HeadWorld + Vector3.up * 0.3f, keep.stars == 3 ? "DIVINE!" : "EVOLVED!", col, 1f, 1.1f);
            if (gained.Valid) Fx.Number(keep.view.HeadWorld + Vector3.up * 0.75f, "NEW: " + gained.name.ToUpperInvariant(), Color.Lerp(col, Color.white, 0.4f), 0.85f, 1.6f);
            if (!buildingArmy) MergeUnlocked?.Invoke(keep, gained);
            Profile.Data.stats.merges++;
            Profile.Track(QuestType.MergeHeroes, 1);
            Sfx.Play(keep.stars >= 3 ? "merge_3star" : "merge_2star");
            Haptics.Medium();
            return true;
        }

        public void MoveHeroHome(Unit u, Vector2 pos)
        {
            pos.x = Mathf.Clamp(pos.x, -HalfWidth + 0.4f, HalfWidth - 0.4f);
            pos.y = Mathf.Clamp(pos.y, DeployMinY, TopY - 1f);
            u.transform.position = pos;
            u.homePosition = new Vector2(pos.x, Mathf.Clamp(pos.y, DeployMinY, DeployMaxY));
            u.target = null;
        }
    }
}
