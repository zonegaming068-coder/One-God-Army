using System.Linq;
using UnityEngine;

namespace OneGodArmy
{
    public partial class BattleManager
    {
        float ActivePower => godDef.active.power * (1f + (godProg.activeLevel - 1) * 0.12f) * (evolution >= EvolutionStage.Ascended ? 1.3f : 1f);
        float UltPower => godDef.ultimate.power * (1f + (godProg.ultimateLevel - 1) * 0.12f) * (evolution >= EvolutionStage.Supreme ? 1.4f : 1f);
        float CooldownMul => Mathf.Max(0.4f, 1f - blessings.Sum(BlessingEffect.AbilityCooldownPct) / 100f);

        void GodPassiveOnAttack(Unit target)
        {
            if (target == null) return;
            switch (godDef.passive.type)
            {
                case GodPassiveType.StaticCharge:
                    ChainLightning(god, target, Mathf.RoundToInt(godDef.passive.value1 + blessings.Sum(BlessingEffect.ChainJumps)), god.damage * godDef.passive.value2);
                    break;
                case GodPassiveType.TidalBlessing:
                    if (target.Alive) target.AddStatus(StatusType.Slow, 1.5f, godDef.passive.value2);
                    break;
            }
        }

        /// <summary>
        /// Plays a god cast clip (Hades pack: special, summon, ultimate, revive, victory) when the god's art has it.
        /// A swing still waiting for its impact frame resolves first, so no damage is lost or doubled; normal
        /// attacks during the cast resolve without their own swing (InSpecial).
        /// </summary>
        bool GodGesture(string clip)
        {
            if (god == null || god.dead || god.view == null) return false;
            if (god.view.SpriteAnim == null || god.view.SpriteAnim.set.Mechanic(clip) == null) return false;
            if (god.pendingImpact != null) { var prev = god.pendingImpact; god.pendingImpact = null; prev(); }
            return god.view.PlayMechanic(clip);
        }

        /// <summary>Seconds from the start of a god cast clip to its cast / spawn / heal frame (0 if none).</summary>
        float GodCastTime(string clip)
        {
            var mc = god != null && god.view != null && god.view.SpriteAnim != null ? god.view.SpriteAnim.set.Mechanic(clip) : null;
            if (mc == null) return 0f;
            int f = Mathf.Min(mc.impactFrame, mc.clip.durations.Length - 1);
            return mc.clip.TimeOfFrame(f) + mc.clip.durations[f] * 0.35f;
        }

        /// <summary>Finds the point with the most enemies within radius (prefers bosses and the front line).</summary>
        Vector2 BestClusterPoint(float radius)
        {
            Vector2 best = god.Pos + Vector2.up * 4f;
            float bestScore = -1;
            foreach (var e in enemies)
            {
                if (!e.Alive || e.Pos.y > TopY) continue;
                float score = 0;
                foreach (var o in enemies)
                    if (o.Alive && (o.Pos - e.Pos).sqrMagnitude < radius * radius) score += o.isBoss ? 4f : 1f;
                score += Mathf.Clamp01((TopY - e.Pos.y) / 10f) * 0.5f;
                if (score > bestScore) { bestScore = score; best = e.Pos; }
            }
            return best;
        }

        public void SkyBolt(Vector3 at, Color color, float width)
        {
            var top = new Vector3(at.x + Random.Range(-1f, 1f), TopY + 4f, 0);
            Fx.Lightning(top, at, color, 0.35f * width, 0.3f, 12);
            Fx.Flash(at, color, 2.5f * width, 0.35f);
            Fx.Ring(at, color, 2f * width, 0.35f);
        }

        public bool CastActive()
        {
            if (!ActiveReady) return false;
            activeCooldown = activeCooldownMax * CooldownMul;
            if (!GodGesture("special")) god.view.PlayAttack(true, 1f);
            var a = godDef.active;
            float dmg = god.damage * ActivePower;
            switch (a.type)
            {
                case GodAbilityType.Thunderbolt:
                {
                    var c = BestClusterPoint(a.radius);
                    float r = a.radius * (evolution >= EvolutionStage.Ascended ? 1.3f : 1f);
                    SkyBolt(c, new Color(0.6f, 0.85f, 1f), 1.6f);
                    Sfx.Play("zeus_impact");
                    HeroFx.GodAbility("thunderbolt", (Vector3)c + Vector3.up * 1.4f, 1.6f, new Color(0.6f, 0.88f, 1f));
                    Schedule(0.08f, () => SkyBolt(c + Random.insideUnitCircle * 0.5f, Color.white, 1f));
                    Fx.Burst(c, new Color(0.6f, 0.9f, 1f), 24, 6f, 0.25f, 0.5f, 2f);
                    Fx.Shake(0.3f, 0.35f);
                    foreach (var e in InRadius(enemies, c, r))
                    {
                        DealDamage(god, e, dmg, Element.Lightning, true, true);
                        if (e.Alive) e.AddStatus(StatusType.Stun, a.duration, 1f);
                    }
                    break;
                }
                case GodAbilityType.GraspOfTheDead when HadesFx.Ready:
                {
                    // SpecialAttack cast -> SpectralHandsRise at the target -> SpectralHandsSlam. The existing damage,
                    // root and poison land exactly once, on the slam's ground impact; then the hands sink away.
                    var c = BestClusterPoint(a.radius);
                    float cast = GodCastTime("special");
                    Schedule(cast, () => { HadesFx.SpectralHands(c, a.radius, Color.white); Sfx.Play("hades_hands_rise"); });
                    Schedule(cast + HadesFx.HandsImpactDelay + 0.5f, () => Sfx.Play("hades_hands_vanish")); // hands sink after the slam
                    Schedule(cast + HadesFx.HandsImpactDelay, () =>
                    {
                        Sfx.Play("hades_hands_slam");
                        if (state != State.Fighting) return;
                        if (HadesFx.LogTimings) Debug.Log($"[Hades] grasp damage t={Time.time:0.000} targets={InRadius(enemies, c, a.radius).Count}");
                        Fx.Ring(c, new Color(0.7f, 0.4f, 1f), a.radius * 2.2f, 0.5f);
                        Fx.Smoke(c, new Color(0.45f, 0.25f, 0.6f, 0.6f), 8, 1f);
                        Fx.Shake(0.2f, 0.3f);
                        foreach (var e in InRadius(enemies, c, a.radius))
                        {
                            DealDamage(god, e, dmg * 0.6f, Element.Undead, true, true);
                            if (!e.Alive) continue;
                            e.AddStatus(StatusType.Stun, a.duration, 1f);
                            e.AddStatus(StatusType.Poison, a.duration + 2f, dmg * 0.25f, god);
                            if (evolution >= EvolutionStage.Ascended) e.AddStatus(StatusType.Curse, 4f, 0.2f);
                        }
                    });
                    break;
                }
                case GodAbilityType.GraspOfTheDead:
                {
                    var c = BestClusterPoint(a.radius);
                    Fx.Ring(c, new Color(0.4f, 1f, 0.7f), a.radius * 2.2f, 0.6f);
                    HeroFx.GodAbility("grasp_of_the_dead", c, a.radius, new Color(0.45f, 1f, 0.65f));
                    Fx.Smoke(c, new Color(0.2f, 0.6f, 0.4f, 0.6f), 8, 1f);
                    for (int i = 0; i < 7; i++)
                    {
                        var p = c + Random.insideUnitCircle * a.radius;
                        Fx.Sprite(SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), p, new Color(0.9f, 0.88f, 0.8f), 0.9f, 0.4f, 0.25f, Vector3.up * 0.6f, false, 1.5f, 0, 14000);
                    }
                    Fx.Shake(0.2f, 0.3f);
                    foreach (var e in InRadius(enemies, c, a.radius))
                    {
                        DealDamage(god, e, dmg * 0.6f, Element.Undead, true, true);
                        if (!e.Alive) continue;
                        e.AddStatus(StatusType.Stun, a.duration, 1f);
                        e.AddStatus(StatusType.Poison, a.duration + 2f, dmg * 0.25f, god);
                        if (evolution >= EvolutionStage.Ascended) e.AddStatus(StatusType.Curse, 4f, 0.2f);
                    }
                    break;
                }
                case GodAbilityType.TidalWave:
                {
                    float waveY = GodY + 0.5f;
                    Sfx.Play("pos_tidal_wave");
                    for (int k = -1; k <= 1; k++) HeroFx.GodAbility("tidal_wave", new Vector3(k * HalfWidth * 0.6f, waveY + 1.5f, 0), 1.6f, new Color(0.35f, 0.85f, 1f));
                    float hitWidth = a.radius;
                    var hitSet = new System.Collections.Generic.HashSet<Unit>();
                    int steps = 14;
                    for (int i = 0; i <= steps; i++)
                    {
                        float y = Mathf.Lerp(waveY, TopY, (float)i / steps);
                        Schedule(i * 0.07f, () =>
                        {
                            for (int k = -3; k <= 3; k++)
                            {
                                var p = new Vector3(k * HalfWidth / 3.2f, y, 0);
                                Fx.Sprite(SpriteFactory.Cloud, p, new Color(0.5f, 0.9f, 1f, 0.85f), 0.45f, 1.2f, 1.8f, Vector3.up * 2f, false, 0, 0, 14500);
                                Fx.Sprite(SpriteFactory.Glow, p, new Color(0.3f, 0.8f, 1f, 0.5f), 0.4f, 1.4f, 2f, default, true);
                            }
                            foreach (var e in enemies.ToList())
                            {
                                if (!e.Alive || hitSet.Contains(e) || Mathf.Abs(e.Pos.y - y) > hitWidth) continue;
                                hitSet.Add(e);
                                DealDamage(god, e, dmg, Element.Water, true, true);
                                if (e.Alive)
                                {
                                    Knockback(e, Vector2.up, 1.6f);
                                    e.AddStatus(StatusType.Slow, a.duration + 1f, 0.4f);
                                }
                            }
                        });
                    }
                    Fx.Shake(0.2f, 0.6f);
                    break;
                }
                default:
                {
                    var c = BestClusterPoint(2f);
                    Fx.Flash(c, godDef.themeColor, 4f, 0.5f);
                    foreach (var e in InRadius(enemies, c, 2f)) DealDamage(god, e, dmg, godDef.element, true, true);
                    break;
                }
            }
            Sfx.Play("ability");
            return true;
        }

        /// <summary>Army of the Damned: 6 empowered temporary summons (own pool), drains every enemy, limited heal for the god.</summary>
        void ArmyOfTheDamned(GodAbilitySpec u, float dmg)
        {
            for (int i = 0; i < Bal.maxUltimateSummons; i++)
                    {
                        var pos = new Vector2(Mathf.Lerp(-HalfWidth + 1f, HalfWidth - 1f, i / Mathf.Max(1f, Bal.maxUltimateSummons - 1f)), Mathf.Lerp(DeployMinY, DeployMaxY, 0.6f));
                        Schedule(i * 0.1f, () =>
                        {
                            Fx.Smoke(pos, new Color(0.3f, 1f, 0.7f, 0.7f), 4, 0.6f);
                            HeroFx.GodAbility("army_of_the_damned", pos, 0.9f, new Color(0.4f, 1f, 0.7f));
                            Fx.Flash(pos, new Color(0.3f, 1f, 0.7f), 1.5f, 0.4f);
                            if (UltimateSummons >= Bal.maxUltimateSummons) return;
                            var s = SpawnSummon(null, pos, 1.6f * (evolution >= EvolutionStage.Supreme ? 1.25f : 1f), SummonPool.Ultimate);
                            s.view.SetStars(2, Color.green);
                        });
                    }
                    float drained = 0;
                    int souls = 0;
                    foreach (var e in enemies.ToList())
                    {
                        if (!e.Alive) continue;
                        if (HadesFx.Ready && souls++ < 10) HadesFx.SoulDrain(e, () => god != null && god.view != null ? god.view.CenterWorld : Vector3.zero, Color.white);
                        else Fx.Lightning(e.view.CenterWorld, god.view.CenterWorld, new Color(0.4f, 1f, 0.7f, 0.8f), 0.08f, 0.5f, 6);
                        drained += UltHit(e, dmg * 0.6f, Element.Undead, false);
                    }
                    Heal(god, Mathf.Min(drained * 0.25f, god.maxHp * Bal.ultMaxGodHeal), true, true);
        }

        public bool CastUltimate()
        {
            if (!UltimateReady) return false;
            ultCharge = 0f;
            ultActiveUntil = simTime + godDef.ultimate.duration + 0.5f;
            foreach (var e in enemies) e.ultDamageLeft = e.maxHp * Bal.ultBossDamageCap;
            Profile.Data.stats.ultimatesUsed++;
            Profile.Track(QuestType.UseUltimate, 1);
            var u = godDef.ultimate;
            float dmg = god.damage * UltPower;
            Banner?.Invoke(u.name.ToUpperInvariant(), godDef.accentColor);
            Fx.Flash(god.view.CenterWorld, godDef.visual.glow, 8f, 0.8f);
            Fx.Shake(0.35f, 0.5f);
            Haptics.Medium();
            switch (u.type)
            {
                case GodAbilityType.WrathOfOlympus:
                {
                    int ticks = Mathf.RoundToInt(u.duration / 0.25f);
                    for (int i = 0; i < ticks; i++)
                    {
                        Schedule(0.2f + i * 0.25f, () =>
                        {
                            var alive = enemies.Where(e => e.Alive && e.Pos.y < TopY + 0.5f).OrderBy(_ => Random.value).Take(3).ToList();
                            foreach (var e in alive)
                            {
                                SkyBolt(e.view.CenterWorld, new Color(0.65f, 0.9f, 1f), 1.1f);
                                HeroFx.GodAbility("wrath_of_olympus", e.view.CenterWorld + Vector3.up * 1.2f, 1.2f, new Color(0.65f, 0.9f, 1f));
                                UltHit(e, dmg * 0.35f, Element.Lightning, true);
                                if (e.Alive) e.AddStatus(StatusType.Stun, 0.3f, 1f);
                            }
                            if (alive.Count > 0) { Fx.Shake(0.12f, 0.15f); Sfx.Play("zeus_impact"); }
                        });
                    }
                    break;
                }
                case GodAbilityType.ArmyOfTheDamned:
                {
                    // Hades' Ultimate clip: the army rises and the drain hits on its cast frame.
                    float cast = GodGesture("ultimate") ? GodCastTime("ultimate") : 0f;
                    if (cast > 0f) { Schedule(cast, () => { if (state == State.Fighting || state == State.Intro) ArmyOfTheDamned(u, dmg); }); break; }
                    ArmyOfTheDamned(u, dmg);
                    break;
                }
                case GodAbilityType.Maelstrom:
                {
                    var c = new Vector2(0, (field.midY + TopY) * 0.5f);
                    HeroFx.GodAbility("maelstrom", c, 3.5f, new Color(0.3f, 0.8f, 1f));
                    for (int i = 0; i < 10; i++)
                    {
                        int ii = i;
                        Schedule(ii * 0.12f, () =>
                        {
                            Fx.Ring(c, new Color(0.3f, 0.8f, 1f, 0.8f), 9f - ii * 0.5f, 0.6f);
                            Fx.Sprite(SpriteFactory.Glow, c, new Color(0.2f, 0.6f, 1f, 0.5f), 0.6f, 6f, 8f, default, true);
                        });
                    }
                    foreach (var e in enemies)
                        if (e.Alive) e.AddStatus(StatusType.Freeze, u.duration, 1f);
                    int ticks = 6;
                    for (int i = 0; i < ticks; i++)
                        Schedule(0.3f + i * (u.duration / ticks), () =>
                        {
                            foreach (var e in enemies.ToList())
                                if (e.Alive) UltHit(e, dmg / ticks, Element.Water, false, true);
                        });
                    break;
                }
                default:
                    foreach (var e in enemies.ToList()) if (e.Alive) UltHit(e, dmg, godDef.element, true);
                    break;
            }
            Sfx.Play("ultimate");
            CombatAudio.UltimateStarted();
            Schedule(Mathf.Max(1f, u.duration), CombatAudio.UltimateEnded);
            return true;
        }

        // ------------------------------------------------------------ bosses

        void TickBoss(Unit b, float dt)
        {
            if (b.boss == null) return;
            // entrance: walk in slowly
            if (b.Pos.y > TopY - 1f) return;
            if (!b.entrancePlayed)
            {
                // Arrival: the boss stops at the field edge for its Entrance clip (mechanics start after it).
                b.entrancePlayed = true;
                CombatAudio.HeavyStep(b);
                if (b.view.PlayEntrance()) { HeroFx.BossEntrance(b); Fx.Shake(0.2f, 0.35f); }
            }

            if (!b.enraged && b.boss.mechanics.Contains(BossMechanic.Enrage) && b.HpFraction < 0.4f)
            {
                b.enraged = true;
                b.moveSpeed *= 1.3f;
                Banner?.Invoke($"{b.boss.displayName.ToUpperInvariant()} IS ENRAGED!", new Color(1f, 0.3f, 0.2f));
                Fx.Flash(b.view.CenterWorld, new Color(1f, 0.2f, 0.1f), 5f, 0.6f);
                if (b.pendingImpact != null) { var prev = b.pendingImpact; b.pendingImpact = null; prev(); }
                b.view.PlayEnrage();
                HeroFx.Enrage(b);
                CombatAudio.BossEnrage(b);
                Fx.Shake(0.3f, 0.5f);
            }

            TickReinforcements(b);
            b.bossMechanicTimer -= dt;
            if (b.bossMechanicTimer > 0) return;
            b.bossMechanicTimer = b.enraged ? Random.Range(4f, 5.5f) : Random.Range(6f, 8f);
            var options = b.boss.mechanics.Where(m => m != BossMechanic.Enrage).ToList();
            if (options.Count == 0) return;
            var mech = options[Random.Range(0, options.Count)];
            // Sprite bosses play the clip made for this mechanic (Hero & Effects pack; only mechanics the boss
            // really has were imported), else their generic Special clip. The impact frame is fitted onto the
            // mechanic's existing timing (slam 0.8 s, charge dash 0.5 s); damage rules are unchanged.
            if (b.pendingImpact != null) { var prev = b.pendingImpact; b.pendingImpact = null; prev(); }
            string clipKey = mech switch
            {
                BossMechanic.GroundSlam => "ground_slam", BossMechanic.SummonMinions => "summon", BossMechanic.Charge => "charge",
                BossMechanic.Barrage => "volley", BossMechanic.Regenerate => "regeneration", BossMechanic.TimeStop => "time_stop", _ => "",
            };
            bool special = b.view.PlayMechanic(clipKey, mech == BossMechanic.GroundSlam ? 0.8f : mech == BossMechanic.Charge ? 0.5f : 0f);
            HeroFx.BossMechanic(b, clipKey);
            CombatAudio.BossSpecial(b);
            switch (mech)
            {
                case BossMechanic.GroundSlam:
                {
                    var c = b.Pos;
                    float r = 1.6f + b.view.Height * 0.4f;
                    Fx.Ring(c, new Color(1f, 0.2f, 0.1f, 0.7f), r * 2f, 0.8f);
                    Fx.Number(b.view.HeadWorld, "!", new Color(1f, 0.3f, 0.2f), 1.6f, 0.8f);
                    Schedule(0.8f, () =>
                    {
                        if (!b.Alive) return;
                        if (!special) b.view.PlayAttack(false, 0.6f);
                        Fx.Shake(0.35f, 0.4f);
                        Fx.Smoke(c, new Color(0.8f, 0.7f, 0.6f, 0.7f), 8, 1.2f);
                        Fx.Ring(c, new Color(1f, 0.8f, 0.5f), r * 2.2f, 0.4f);
                        foreach (var p in InRadius(players, c, r))
                        {
                            DealDamage(b, p, b.damage * 1.6f, Element.Physical, false, true);
                            if (p.Alive) { p.AddStatus(StatusType.Stun, 0.9f, 1f); Knockback(p, (p.Pos - c).normalized, 0.8f); }
                        }
                    });
                    break;
                }
                case BossMechanic.SummonMinions:
                {
                    SpawnBossMinions(b, 3, 0.8f);
                    Fx.Number(b.view.HeadWorld, "MINIONS!", new Color(1f, 0.5f, 0.3f), 1f);
                    break;
                }
                case BossMechanic.Charge:
                {
                    var target = god.Alive ? god : FindTarget(b);
                    if (target == null) break;
                    var start = b.Pos;
                    var dir = (target.Pos - start).normalized;
                    var end = start + dir * Mathf.Min(3.5f, Vector2.Distance(start, target.Pos) - 1f);
                    Fx.Number(b.view.HeadWorld, "CHARGE!", new Color(1f, 0.4f, 0.2f), 1f);
                    Schedule(0.5f, () => { if (b.Alive) CombatAudio.HeavyStep(b); });
                    for (int i = 1; i <= 8; i++)
                    {
                        float k = i / 8f;
                        Schedule(0.5f + i * 0.04f, () =>
                        {
                            if (!b.Alive) return;
                            b.transform.position = Vector2.Lerp(start, end, k);
                            Fx.Smoke(b.Pos, new Color(0.8f, 0.7f, 0.6f, 0.5f), 1, 0.6f);
                            foreach (var p in InRadius(players, b.Pos, 0.9f))
                            {
                                if (p.isGod) continue;
                                DealDamage(b, p, b.damage * 0.5f, Element.Physical, false, true, true);
                                if (p.Alive) Knockback(p, new Vector2(Mathf.Sign(p.Pos.x - b.Pos.x), 0), 0.6f);
                            }
                        });
                    }
                    break;
                }
                case BossMechanic.Barrage:
                {
                    var targets = players.Where(p => p.Alive).OrderBy(_ => Random.value).Take(5).ToList();
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var t = targets[i];
                        Schedule(i * 0.15f, () =>
                        {
                            if (!b.Alive || !t.Alive) return;
                            var p = GetProjectile();
                            p.Launch(b, t, b.view.CenterWorld + Vector3.up * 0.4f, b.damage * 0.7f, ProjectileStyle.Orb, new Color(1f, 0.3f, 0.2f), 0, (proj, hit) =>
                            {
                                if (hit != null && hit.Alive) DealDamage(b, hit, proj.damage, Element.Physical, false, true);
                            });
                        });
                    }
                    break;
                }
                case BossMechanic.Regenerate:
                    for (int i = 0; i < 6; i++) Schedule(i * 0.5f, () => { if (b.Alive) { Heal(b, b.maxHp * 0.015f, true); Fx.Burst(b.view.CenterWorld, new Color(0.4f, 1f, 0.5f), 3, 1.5f, 0.2f, 0.5f, -1f); } });
                    break;
                case BossMechanic.TimeStop:
                    Banner?.Invoke("TIME STOPS!", new Color(0.8f, 0.6f, 1f));
                    Fx.Flash(new Vector3(0, field.midY, 0), new Color(0.6f, 0.4f, 1f), 14f, 0.8f);
                    foreach (var p in players) if (p.Alive && !p.isGod) p.AddStatus(StatusType.Freeze, 1.6f, 1f);
                    break;
            }
        }
    }
}
