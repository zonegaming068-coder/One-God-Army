using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Battle hooks for the Hero &amp; Effects pack VFX sheets (pooled through <see cref="SheetFx"/>). They are a
    /// visual layer on top of the existing procedural effects: removing the library (or SheetFx.Enabled = false)
    /// leaves every mechanic unchanged. Frequent effects (impacts, heals, statuses) are throttled per unit.
    /// </summary>
    public static class HeroFx
    {
        public static Color GodColor(GodId g) => g switch
        {
            GodId.Zeus => new Color(0.55f, 0.85f, 1f),
            GodId.Hades => new Color(0.45f, 1f, 0.65f),
            GodId.Poseidon => new Color(0.3f, 0.8f, 1f),
            _ => Color.white,
        };

        public static Color ElementTint(Element e) => e switch
        {
            Element.Lightning or Element.Thunder => new Color(0.55f, 0.85f, 1f),
            Element.Undead => new Color(0.45f, 1f, 0.65f),
            Element.Water => new Color(0.3f, 0.8f, 1f),
            Element.Fire => new Color(1f, 0.55f, 0.2f),
            Element.Curse => new Color(0.7f, 0.35f, 1f),
            _ => new Color(1f, 0.92f, 0.75f),
        };

        static string ImpactKey(Element e) => e switch
        {
            Element.Lightning or Element.Thunder => "lightning_impact",
            Element.Undead => "death_impact",
            Element.Water => "water_impact",
            Element.Fire => "fire_impact",
            Element.Curse => "curse_impact",
            _ => "physical_impact",
        };

        /// <summary>Elemental summon portal under a new hero (god-specific sheet).</summary>
        public static void Portal(Vector2 feet, GodId god, Rarity r)
        {
            string key = god switch { GodId.Hades => "hades_portal", GodId.Poseidon => "poseidon_portal", _ => "zeus_portal" };
            float size = 1.9f + (int)r * 0.25f;
            // flattened ground ring behind the hero, plus a soft upright flare
            SheetFx.Play(key, new Vector3(feet.x, feet.y + 0.05f, 0), size, GodColor(god).WithAlpha(0.95f), true, Mathf.RoundToInt(-feet.y * 100f) - 5);
            SheetFx.Play(key, new Vector3(feet.x, feet.y + 0.6f, 0), size * 0.7f, Color.Lerp(GodColor(god), Color.white, 0.4f).WithAlpha(0.6f), true, 19000, null, 0f, 1.3f);
        }

        /// <summary>Hero ability swing (Ability clip started).</summary>
        public static void AbilityCast(Unit u)
        {
            if (u == null || u.view == null) return;
            var c = ElementTint(u.element);
            SheetFx.Play("haste", u.view.CenterWorld, 1.4f * Mathf.Max(0.8f, u.view.Height), c.WithAlpha(0.8f), true, 19000, u.transform, 0f, 1.2f);
        }

        /// <summary>Elemental hit flash on a damaged unit (throttled: at most ~6 per second per target).</summary>
        public static void Impact(Unit target, Element e, bool big)
        {
            if (target == null || target.view == null) return;
            string key = ImpactKey(e);
            if (!SheetFx.Throttle(target, "impact", big ? 0.08f : 0.16f)) return;
            if (!Fx.HighQuality && !big) return;
            var p = target.view.CenterWorld + (Vector3)(Random.insideUnitCircle * 0.15f);
            SheetFx.Play(key, p, (big ? 1.3f : 0.9f) * Mathf.Clamp(target.view.Height / 1.2f, 0.7f, 1.8f), ElementTint(e).WithAlpha(0.9f), true, 19100);
        }

        /// <summary>Status applied for the first time (refreshes do not replay). Loops on the unit for its duration.</summary>
        public static void Status(Unit u, StatusType type, float duration)
        {
            if (u == null || u.view == null || !u.Alive) return;
            string key; Color c;
            switch (type)
            {
                case StatusType.Burn: key = "burn"; c = new Color(1f, 0.5f, 0.15f); break;
                case StatusType.Freeze: key = "freeze"; c = new Color(0.65f, 0.92f, 1f); break;
                case StatusType.Poison: key = "poison"; c = new Color(0.45f, 1f, 0.3f); break;
                case StatusType.Stun: key = "stun"; c = new Color(1f, 0.9f, 0.4f); break;
                case StatusType.Curse: key = "curse"; c = new Color(0.7f, 0.35f, 1f); break;
                case StatusType.AttackSpeedBuff: key = "haste"; c = new Color(1f, 0.85f, 0.4f); break;
                default: return;
            }
            if (!SheetFx.Throttle(u, key, 0.6f)) return;
            float h = u.view.Height;
            var pos = type == StatusType.Stun ? u.view.HeadWorld + Vector3.up * 0.15f : u.view.CenterWorld;
            SheetFx.Play(key, pos, (type == StatusType.Stun ? 0.8f : 1.1f) * Mathf.Clamp(h / 1.2f, 0.7f, 1.8f), c.WithAlpha(0.75f), true, 19050, u.transform, Mathf.Clamp(duration, 0.3f, 4f));
        }

        public static void Heal(Unit u)
        {
            if (u == null || u.view == null || !SheetFx.Throttle(u, "heal", 1.2f)) return;
            SheetFx.Play("heal", u.view.CenterWorld, 1.2f * Mathf.Clamp(u.view.Height / 1.2f, 0.7f, 1.8f), new Color(0.45f, 1f, 0.55f, 0.8f), true, 19050, u.transform);
        }

        public static void Shield(Unit u)
        {
            if (u == null || u.view == null || !SheetFx.Throttle(u, "shield", 1.5f)) return;
            SheetFx.Play("shield", u.view.CenterWorld, 1.5f * Mathf.Clamp(u.view.Height / 1.2f, 0.7f, 1.8f), new Color(0.6f, 0.88f, 1f, 0.8f), true, 19050, u.transform);
        }

        /// <summary>Merge burst + star upgrade (2- or 3-star); 3 stars also get the looping gold aura.</summary>
        public static void Merge(Unit keep)
        {
            if (keep == null || keep.view == null) return;
            float h = Mathf.Clamp(keep.view.Height / 1.2f, 0.8f, 2f);
            bool three = keep.stars >= 3;
            var col = three ? new Color(1f, 0.82f, 0.25f) : new Color(0.6f, 0.9f, 1f);
            SheetFx.Play("merge", keep.view.CenterWorld, 2.4f * h, col, true, 19200, keep.transform);
            SheetFx.Play(three ? "star_3" : "star_2", keep.view.HeadWorld + Vector3.up * 0.35f, 1.3f * h, Color.Lerp(col, Color.white, 0.3f), true, 19250, keep.transform);
            if (three) SheetFx.Play("gold_aura", new Vector3(keep.Pos.x, keep.Pos.y + 0.05f, 0), 2.2f * h, new Color(1f, 0.8f, 0.25f, 0.55f), true, Mathf.RoundToInt(-keep.Pos.y * 100f) - 5, keep.transform, 600f);
        }

        /// <summary>God active / ultimate overlay at the cast point.</summary>
        public static void GodAbility(string key, Vector3 at, float radius, Color c)
        {
            SheetFx.Play(key, at, Mathf.Max(1.5f, radius * 2.2f), c, true, 19300);
        }

        public static void BossEntrance(Unit b)
        {
            if (b == null || b.view == null) return;
            if (!SheetFx.Play("boss_roar", new Vector3(b.Pos.x, b.Pos.y + 0.4f, 0), 4.5f, Color.white, false, 19100))
                SheetFx.Play("physical_impact", new Vector3(b.Pos.x, b.Pos.y + 0.1f, 0), 4f, new Color(1f, 0.45f, 0.3f, 0.8f), true, 19100);
        }

        public static void Enrage(Unit b)
        {
            if (b == null || b.view == null) return;
            if (!SheetFx.Play("enrage_flare", b.view.CenterWorld, 2.6f * Mathf.Max(1f, b.view.Height / 1.5f), Color.white, false, 19200, b.transform, 1.6f))
                SheetFx.Play("fire_impact", b.view.CenterWorld, 3.5f * Mathf.Max(1f, b.view.Height / 1.5f), new Color(1f, 0.3f, 0.15f), true, 19200, b.transform, 0f, 0.8f);
        }

        /// <summary>Mechanic tell over the boss (clip key: ground_slam, summon, charge, volley, regeneration, time_stop).</summary>
        public static void BossMechanic(Unit b, string mech)
        {
            if (b == null || b.view == null) return;
            switch (mech)
            {
                case "ground_slam": if (SheetFx.Play("ground_slam", new Vector3(b.Pos.x, b.Pos.y + 0.2f, 0), 4.5f, Color.white, false, 19100)) break; SheetFx.Play("physical_impact", new Vector3(b.Pos.x, b.Pos.y, 0), 4.5f, new Color(1f, 0.55f, 0.3f, 0.8f), true, 19100, null, 0f, 0.7f); break;
                case "summon": SheetFx.Play("hades_portal", new Vector3(b.Pos.x, b.Pos.y + 0.8f, 0), 3f, new Color(1f, 0.4f, 0.35f, 0.8f), true, 19100); break;
                case "charge": SheetFx.Play("haste", b.view.CenterWorld, 2.8f, new Color(1f, 0.5f, 0.3f, 0.8f), true, 19100, b.transform); break;
                case "volley": SheetFx.Play("fire_impact", b.view.CenterWorld + Vector3.up * 0.4f, 2.4f, new Color(1f, 0.35f, 0.25f, 0.8f), true, 19100, b.transform); break;
                case "regeneration": SheetFx.Play("heal", b.view.CenterWorld, 3f, new Color(0.45f, 1f, 0.55f, 0.8f), true, 19100, b.transform, 3f); break;
                case "time_stop": SheetFx.Play("curse_impact", b.view.CenterWorld, 6f, new Color(0.75f, 0.6f, 1f, 0.8f), true, 19300, null, 0f, 0.6f); break;
            }
        }
    }
}
