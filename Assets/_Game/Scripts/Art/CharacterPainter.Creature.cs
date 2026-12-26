#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Painted creatures: hounds (one or three heads), birds, dragons and hydras.</summary>
    public static partial class PremiumIcons
    {
        public enum Beast { Hound, Bird, Dragon, Hydra }

        public class BeastSpec
        {
            public string id;
            public Beast kind;
            public int heads = 1;
            public float size = 1f;
            public Color body = H("2F6BFF"), belly = H("FFE3A0"), wing = H("2346C8"), horn = H("FFF0C8"), eye = H("FFE34A");
            public Color[] metal = Gold;
            public Color glow = H("7FE7FF");
            public bool undead, fire, flaming;
        }

        public class BeastPose
        {
            public Vector2 root; public float rootRot;
            public float bob, lean, flap, legPhase, legAmp, neck, jaw, tail, glow, fold, recoil, alpha = 1f;
            public BeastPose Clone() => (BeastPose)MemberwiseClone();
            public static BeastPose Lerp(BeastPose a, BeastPose b, float t)
            {
                var r = a.Clone();
                foreach (var f in typeof(BeastPose).GetFields())
                {
                    if (f.FieldType == typeof(float)) f.SetValue(r, Mathf.Lerp((float)f.GetValue(a), (float)f.GetValue(b), t));
                    else if (f.FieldType == typeof(Vector2)) f.SetValue(r, Vector2.Lerp((Vector2)f.GetValue(a), (Vector2)f.GetValue(b), t));
                }
                return r;
            }
        }

        /// <summary>A tapered tube through points (neck, tail).</summary>
        static float Tube(Vector2 p, Vector2[] pts, float r0, float r1)
        {
            float best = 9f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float a = i / (float)(pts.Length - 1), b = (i + 1) / (float)(pts.Length - 1);
                best = Mathf.Min(best, Cone(p, pts[i], pts[i + 1], Mathf.Lerp(r0, r1, a), Mathf.Lerp(r0, r1, b)));
            }
            return best;
        }

        static Vector2[] Curve(Vector2 a, Vector2 dirA, float len, float bendDeg, int n = 7)
        {
            var v = new Vector2[n];
            var d = dirA.normalized; var p = a;
            for (int i = 0; i < n; i++)
            {
                v[i] = p;
                p += d * (len / (n - 1));
                d = Rot(d, -bendDeg / (n - 1)); // Rot is clockwise for +deg; bend + curls counter-clockwise
            }
            return v;
        }

        static Layer World(Layer l, Vector2 c, float r) { l.bc = c; l.br = r; if (l.domeR <= 0f) { l.domeC = c; l.domeR = r * 1.3f; } return l; }

        static Layer Scales(Sdf s, Color c, float bevel = 0.04f) => Bev(Gloss(s, c, bevel), bevel, 0.012f, 0.45f);

        public static List<Layer> PaintBeast(BeastSpec b, BeastPose p)
        {
            switch (b.kind)
            {
                case Beast.Bird: return Bird(b, p);
                case Beast.Dragon: return Dragon(b, p);
                case Beast.Hydra: return Hydra(b, p);
                default: return Hound(b, p);
            }
        }

        // ------------------------------------------------------------------ head of a hound / dragon / hydra

        static void BeastHead(List<Layer> L, BeastSpec b, Bone hd, float jaw, float k, bool back, bool serpent)
        {
            var body = back ? Dk(b.body, 0.75f) : b.body;
            float s = k;
            // lower jaw (rotates open)
            var jw = hd.Child(new Vector2(0.02f, -0.025f) * s, -jaw * 32f);
            L.Add(On(jw, Scales(q => Cone(q, new Vector2(0.0f, 0f), new Vector2(0.15f * s, -0.01f * s), 0.032f * s, 0.018f * s), Dk(body, 0.85f), 0.03f), new Vector2(0.07f * s, 0), 0.1f * s));
            if (jaw > 0.05f)
            {
                L.Add(On(jw, Solid(q => Cone(q, new Vector2(0.01f, 0.012f) * s, new Vector2(0.14f * s, 0.0f), 0.015f * s, 0.008f * s), H("7A1E2A")), new Vector2(0.07f * s, 0), 0.08f * s));
                for (int i = 0; i < 3; i++) { float x = (0.05f + i * 0.035f) * s; L.Add(On(jw, Solid(q => Poly(q, Pts(x - 0.009f * s, 0.012f * s, x + 0.009f * s, 0.012f * s, x, 0.035f * s)), H("FFF8E8"), 0.004f), new Vector2(x, 0.02f * s), 0.03f * s)); }
            }
            // skull + snout
            Sdf skull = q => Mathf.Min(Ell(q, new Vector2(0f, 0.02f) * s, 0.085f * s, 0.07f * s), Cone(q, new Vector2(0.03f, 0.015f) * s, new Vector2(0.17f * s, 0.0f), 0.05f * s, 0.03f * s));
            if (b.undead)
                L.Add(On(hd, Bev(Gloss(skull, back ? Dk(H("E2DAC2"), 0.75f) : H("E2DAC2"), 0.03f), 0.03f, 0.012f, 0.5f), new Vector2(0.06f * s, 0.01f), 0.13f * s));
            else
                L.Add(On(hd, Scales(skull, body, 0.035f), new Vector2(0.06f * s, 0.01f), 0.13f * s));
            if (!serpent)
            {
                // ear / horn
                if (b.kind == Beast.Hound)
                    L.Add(On(hd, Scales(q => Poly(q, Pts(-0.05f * s, 0.06f * s, 0.0f, 0.075f * s, -0.07f * s, 0.16f * s)), Dk(body, 0.8f), 0.02f), new Vector2(-0.04f * s, 0.1f * s), 0.07f * s));
                else
                    L.Add(On(hd, Bev(Gloss(q => Tube(q, Curve(new Vector2(-0.02f, 0.06f) * s, new Vector2(-1f, 0.6f), 0.13f * s, 50f, 5), 0.018f * s, 0.004f * s), back ? Dk(b.horn, 0.75f) : b.horn, 0.02f), 0.02f, 0.01f), new Vector2(-0.06f * s, 0.1f * s), 0.1f * s));
            }
            else
                L.Add(On(hd, Bev(Gloss(q => Poly(q, Pts(-0.06f * s, 0.05f * s, 0.02f * s, 0.07f * s, -0.12f * s, 0.12f * s)), b.wing, 0.02f), 0.02f, 0.01f), new Vector2(-0.05f * s, 0.08f * s), 0.07f * s));
            // nostril, brow ridge, eye
            L.Add(On(hd, Solid(q => Ell(q, new Vector2(0.155f, 0.02f) * s, 0.008f * s, 0.005f * s), H("1A0E10")), new Vector2(0.155f, 0.02f) * s, 0.02f * s));
            var eyeC = new Vector2(0.035f, 0.045f) * s;
            L.Add(On(hd, Solid(q => Ell(q, eyeC, 0.022f * s, 0.016f * s), H("1A0E14")), eyeC, 0.03f * s));
            L.Add(On(hd, GlowL(q => Ell(q, eyeC + new Vector2(0.004f, 0.0f) * s, 0.012f * s, 0.008f * s), new Color(b.eye.r, b.eye.g, b.eye.b, 1f), 0.018f * s), eyeC, 0.04f * s));
            L.Add(On(hd, Solid(q => Cone(q, new Vector2(0.005f, 0.07f) * s, new Vector2(0.065f, 0.06f) * s, 0.01f * s, 0.006f * s), Dk(body, 0.5f)), new Vector2(0.035f, 0.065f) * s, 0.04f * s));
            if (b.flaming && !back)
                L.Add(On(hd, GlowL(q => Ell(q, new Vector2(-0.05f, 0.08f) * s, 0.035f * s, 0.02f * s), new Color(1f, 0.45f, 0.1f, 0.5f), 0.035f * s), new Vector2(-0.05f, 0.08f) * s, 0.07f * s));
        }

        // ------------------------------------------------------------------ hound (hellhound, cerberus)

        static List<Layer> Hound(BeastSpec b, BeastPose p)
        {
            var L = new List<Layer>();
            float s = b.size;
            var root = new Bone(p.root, -p.rootRot * Mathf.Deg2Rad);
            var body = root.Child(new Vector2(0, 0.25f * s + p.bob), -p.lean - p.recoil * 10f);
            var dark = Dk(b.body, 0.72f);
            float ph = p.legPhase * Mathf.PI * 2f;

            void LegPair(Vector2 at, float phase, bool back, bool hind)
            {
                float sw = Mathf.Sin(ph + phase) * 28f * p.legAmp - p.fold * (hind ? -40f : 50f);
                var up = body.Child(at, 0); up.a = body.a + Mathf.PI + sw * Mathf.Deg2Rad;
                float knee = (hind ? -35f : 20f) * (0.6f + 0.4f * Mathf.Max(0f, Mathf.Cos(ph + phase)) * p.legAmp) - p.fold * 30f;
                var lo = up.Child(0, 0.11f * s, hind ? knee : -knee * 0.4f);
                var paw = lo.Child(0, 0.1f * s, 0); paw.a = lo.a - Mathf.PI;
                var c = back ? dark : b.body;
                L.Add(On(up, Scales(q => Cone(q, Vector2.zero, new Vector2(0, 0.11f * s), (hind ? 0.085f : 0.07f) * s, 0.042f * s), c), new Vector2(0, 0.05f * s), 0.11f * s));
                L.Add(On(lo, Scales(q => Cone(q, Vector2.zero, new Vector2(0, 0.1f * s), 0.04f * s, 0.032f * s), c), new Vector2(0, 0.05f * s), 0.08f * s));
                L.Add(On(paw, Scales(q => Ell(q, new Vector2(0.025f, 0.0f) * s, 0.055f * s, 0.03f * s), Dk(c, 0.85f), 0.02f), new Vector2(0.02f * s, 0), 0.06f * s));
                L.Add(On(paw, Solid(q => Mathf.Min(Poly(q, Pts(0.055f * s, 0.0f, 0.085f * s, -0.012f * s, 0.055f * s, -0.02f * s)), Poly(q, Pts(0.04f * s, -0.008f * s, 0.07f * s, -0.024f * s, 0.04f * s, -0.024f * s))), H("F2EEE0"), 0.004f), new Vector2(0.06f * s, -0.01f), 0.04f * s));
            }
            // far legs
            LegPair(new Vector2(0.15f, -0.04f) * s, Mathf.PI, true, false);
            LegPair(new Vector2(-0.16f, -0.02f) * s, 0f, true, true);
            // tail
            var tailPts = Curve(body.W(new Vector2(-0.24f, 0.04f) * s), Rot(new Vector2(-1f, 0.5f), p.tail), 0.26f * s, -70f + p.tail);
            L.Add(World(Scales(q => Tube(q, tailPts, 0.035f * s, 0.008f * s), dark), tailPts[3], 0.2f * s));
            if (b.flaming) L.Add(World(GlowL(q => Circle(q, tailPts[6], 0.03f * s), new Color(1f, 0.5f, 0.1f, 0.9f), 0.06f * s), tailPts[6], 0.1f * s));
            // body
            Sdf torso = q => Mathf.Min(Ell(q, new Vector2(0.0f, 0f), 0.25f * s, 0.14f * s), Ell(q, new Vector2(0.13f, 0.03f) * s, 0.16f * s, 0.16f * s));
            if (b.undead)
            {
                L.Add(On(body, Scales(torso, b.body, 0.05f), new Vector2(0.03f, 0), 0.28f * s));
                for (int i = 0; i < 4; i++) { float x = (-0.06f + i * 0.05f) * s; L.Add(On(body, Solid(q => Mathf.Max(Box(q, new Vector2(x, -0.01f * s), new Vector2(0.008f * s, 0.07f * s), 0.006f), torso(q)), H("E2DAC2")), new Vector2(x, 0), 0.08f * s)); }
            }
            else
            {
                L.Add(On(body, Scales(torso, b.body, 0.06f), new Vector2(0.03f, 0), 0.28f * s));
                L.Add(On(body, Bev(Cloth(q => Mathf.Max(Ell(q, new Vector2(0.06f, -0.06f) * s, 0.2f * s, 0.06f * s), torso(q)), b.belly), 0.03f, 0f), new Vector2(0.06f * s, -0.06f * s), 0.2f * s));
            }
            // spiked collar
            L.Add(On(body, Bev(Metal(q => Ell(q, new Vector2(0.2f, 0.04f) * s, 0.035f * s, 0.11f * s), b.metal, 0.02f), 0.02f, 0.01f), new Vector2(0.2f, 0.04f) * s, 0.12f * s));
            for (int i = 0; i < 3; i++) { float y = (-0.03f + i * 0.06f) * s; L.Add(On(body, Bev(Metal(q => Poly(q, Pts(0.225f * s, y - 0.012f * s, 0.265f * s, y, 0.225f * s, y + 0.012f * s)), Silver, 0.01f), 0.01f, 0.006f), new Vector2(0.24f * s, y), 0.03f * s)); }
            if (b.flaming)
                L.Add(On(body, GlowL(q => Ell(q, new Vector2(0.0f, 0.11f) * s, 0.2f * s, 0.035f * s), new Color(1f, 0.4f, 0.1f, 0.55f), 0.06f * s), new Vector2(0, 0.11f * s), 0.25f * s));
            // near legs
            LegPair(new Vector2(0.17f, -0.05f) * s, 0f, false, false);
            LegPair(new Vector2(-0.14f, -0.03f) * s, Mathf.PI, false, true);
            // heads: back to front
            int n = Mathf.Max(1, b.heads);
            for (int i = 0; i < n; i++)
            {
                float off = n == 1 ? 0f : (i - (n - 1) * 0.5f);
                var neckBase = body.W(new Vector2(0.2f, 0.06f + 0.02f * off) * s);
                var nb = new Bone(neckBase, body.a);
                var hdB = nb.Child(new Vector2(0.1f + 0.07f * off, 0.14f - 0.12f * off) * s, -p.neck + off * 22f);
                var neckC = i < n - 1 ? dark : b.body;
                var n0 = neckBase; var n1 = hdB.o;
                L.Add(World(Scales(q => Cone(q, n0, n1, 0.075f * s, 0.055f * s), neckC), (n0 + n1) * 0.5f, 0.14f * s));
                BeastHead(L, b, hdB, p.jaw, s * (n > 1 ? 1.15f : 1.3f), i < n - 1, false);
            }
            if (p.glow > 0f)
                L.Add(World(GlowL(q => Circle(q, body.W(new Vector2(0.4f, 0.2f) * s), 0.05f * s), new Color(b.glow.r, b.glow.g, b.glow.b, 0.8f * p.glow), 0.12f * s), body.W(new Vector2(0.4f, 0.2f) * s), 0.2f * s));
            return L;
        }

        // ------------------------------------------------------------------ bird (eagle, phoenix)

        static void Wing(List<Layer> L, BeastSpec b, Bone sh, float flap, float fold, bool back, bool membrane)
        {
            var c = back ? Dk(b.wing, 0.7f) : b.wing;
            float s = b.size;
            var w = sh.Child(0, 0, 0); w.a = sh.a + (75f - flap + fold * 60f) * Mathf.Deg2Rad; // local +y points out along the wing
            if (membrane)
            {
                // bat wing: arm bone + three finger spars + membrane
                var tip = new Vector2(0.0f, 0.38f) * s;
                var f1 = new Vector2(0.14f, 0.34f) * s; var f2 = new Vector2(0.2f, 0.2f) * s; var f3 = new Vector2(0.18f, 0.05f) * s;
                var mem = Pts(0, 0, tip.x, tip.y, f1.x, f1.y, (f1.x + f2.x) * 0.5f + 0.02f * s, (f1.y + f2.y) * 0.5f - 0.04f * s, f2.x, f2.y, (f2.x + f3.x) * 0.5f + 0.03f * s, (f2.y + f3.y) * 0.5f - 0.03f * s, f3.x, f3.y, 0.06f * s, -0.02f * s);
                var memC = b.undead ? new Color(c.r, c.g, c.b, 0.85f) : c;
                L.Add(On(w, Bev(Cloth(q => Poly(q, mem), memC), 0.04f, 0.01f, 0.3f), new Vector2(0.1f, 0.18f) * s, 0.24f * s));
                var spar = b.undead ? H("E2DAC2") : Dk(b.body, 0.8f);
                if (back) spar = Dk(spar, 0.75f);
                L.Add(On(w, Bev(Gloss(q => Mathf.Min(Mathf.Min(Seg(q, Vector2.zero, tip, 0.014f * s), Seg(q, new Vector2(0, 0.3f) * s, f1, 0.008f * s)), Mathf.Min(Seg(q, new Vector2(0, 0.3f) * s, f2, 0.008f * s), Seg(q, new Vector2(0, 0.3f) * s, f3, 0.008f * s))), spar, 0.015f), 0.015f, 0.008f), new Vector2(0.08f, 0.2f) * s, 0.24f * s));
                L.Add(On(w, Bev(Gloss(q => Poly(q, Pts(tip.x - 0.01f * s, tip.y, tip.x + 0.01f * s, tip.y, tip.x - 0.02f * s, tip.y + 0.05f * s)), b.horn, 0.01f), 0.01f, 0.006f), tip, 0.06f * s));
                return;
            }
            // feathered wing: covert + primaries fanned along the wing
            L.Add(On(w, Scales(q => Ell(q, new Vector2(0.03f, 0.12f) * s, 0.07f * s, 0.15f * s), c, 0.04f), new Vector2(0.03f, 0.12f) * s, 0.16f * s));
            for (int i = 0; i < 6; i++)
            {
                float k = i / 5f;
                var basePt = new Vector2(0.03f + 0.05f * k, 0.06f + 0.2f * (1f - k)) * s;
                float ang = -10f - 75f * k;
                var dir = Rot(Vector2.up, -ang);
                var fc = Color.Lerp(c, b.fire ? H("FFD23A") : Tint(c, 0.5f), k * 0.6f);
                float len = (0.2f + 0.08f * (1f - Mathf.Abs(k - 0.3f))) * s;
                var a0 = basePt; var a1 = basePt + dir * len;
                L.Add(On(w, Bev(Cloth(q => Cone(q, a0, a1, 0.03f * s, 0.012f * s), fc), 0.025f, 0.009f, 0.3f), (a0 + a1) * 0.5f, len * 0.6f));
            }
            if (b.fire)
                L.Add(On(w, GlowL(q => Ell(q, new Vector2(0.12f, 0.3f) * s, 0.12f * s, 0.06f * s), new Color(1f, 0.55f, 0.1f, 0.45f), 0.08f * s), new Vector2(0.12f, 0.3f) * s, 0.2f * s));
        }

        static List<Layer> Bird(BeastSpec b, BeastPose p)
        {
            var L = new List<Layer>();
            float s = b.size;
            var root = new Bone(p.root, -p.rootRot * Mathf.Deg2Rad);
            float hover = Mathf.Lerp(0.42f, 0.1f, p.fold) * s;
            var body = root.Child(new Vector2(0, hover + p.bob), 8f - p.lean - p.recoil * 15f);
            // back wing
            Wing(L, b, body.Child(new Vector2(-0.02f, 0.06f) * s, 0), p.flap + 8f, p.fold, true, false);
            // tail fan
            for (int i = 0; i < 5; i++)
            {
                float a = 160f + i * 9f + p.tail;
                var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                var a0 = body.W(new Vector2(-0.12f, -0.02f) * s);
                var a1 = a0 + (Vector2)(Quaternion.Euler(0, 0, body.a * Mathf.Rad2Deg) * d) * ((b.fire ? 0.3f : 0.2f) * s);
                var tc = b.fire ? Color.Lerp(H("FF6A1A"), H("FFD23A"), i / 4f) : (i % 2 == 0 ? Tint(b.body, 0.6f) : b.body);
                L.Add(World(Bev(Cloth(q => Cone(q, a0, a1, 0.03f * s, 0.016f * s), tc), 0.025f, 0.01f, 0.3f), (a0 + a1) * 0.5f, 0.18f * s));
                if (b.fire) L.Add(World(GlowL(q => Circle(q, a1, 0.02f * s), new Color(1f, 0.6f, 0.15f, 0.7f), 0.05f * s), a1, 0.08f * s));
            }
            // talons
            for (int i = 0; i < 2; i++)
            {
                var leg = body.Child(new Vector2(0.0f + i * 0.04f, -0.08f) * s, 0); leg.a = body.a + Mathf.PI + (10f - p.fold * 40f) * Mathf.Deg2Rad;
                var lc = i == 0 ? Dk(b.metal[1], 0.75f) : b.metal[1];
                L.Add(On(leg, Bev(Gloss(q => Cone(q, Vector2.zero, new Vector2(0, 0.1f) * s, 0.016f * s, 0.012f * s), lc, 0.015f), 0.015f, 0.008f), new Vector2(0, 0.05f) * s, 0.07f * s));
                L.Add(On(leg, Solid(q => Mathf.Min(Cone(q, new Vector2(0, 0.1f) * s, new Vector2(0.04f, 0.13f) * s, 0.008f * s, 0.003f * s), Cone(q, new Vector2(0, 0.1f) * s, new Vector2(-0.03f, 0.13f) * s, 0.008f * s, 0.003f * s)), H("2A1A12"), 0.004f), new Vector2(0, 0.11f) * s, 0.05f * s));
            }
            // body + chest
            Sdf torso = q => Mathf.Min(Ell(q, new Vector2(0f, 0f), 0.15f * s, 0.11f * s), Ell(q, new Vector2(0.08f, 0.05f) * s, 0.09f * s, 0.09f * s));
            L.Add(On(body, Scales(torso, b.body, 0.05f), Vector2.zero, 0.18f * s));
            L.Add(On(body, Bev(Cloth(q => Mathf.Max(Ell(q, new Vector2(0.08f, 0.0f) * s, 0.08f * s, 0.1f * s), torso(q)), b.belly), 0.04f, 0f), new Vector2(0.08f * s, 0), 0.1f * s));
            // head
            var hd = body.Child(new Vector2(0.14f, 0.12f) * s, -20f - p.neck);
            L.Add(On(hd, Scales(q => Ell(q, Vector2.zero, 0.075f * s, 0.07f * s), b.fire ? H("FFB03A") : Tint(b.body, b.kind == Beast.Bird && !b.fire ? 0.85f : 0f), 0.04f), Vector2.zero, 0.08f * s));
            // beak (opens with jaw)
            var beakTop = Pts(0.045f * s, 0.02f * s, 0.15f * s, 0.0f, 0.12f * s, -0.04f * s, 0.06f * s, -0.015f * s);
            var bjaw = hd.Child(new Vector2(0.05f, -0.015f) * s, -p.jaw * 25f);
            L.Add(On(bjaw, Bev(Metal(q => Poly(q, Pts(0f, 0f, 0.07f * s, -0.02f * s, 0.0f, -0.03f * s)), Dk(b.metal, 0.85f), 0.015f), 0.015f, 0.009f), new Vector2(0.03f * s, -0.015f * s), 0.05f * s));
            L.Add(On(hd, Bev(Metal(q => Poly(q, beakTop), b.metal, 0.02f), 0.02f, 0.01f), new Vector2(0.1f * s, -0.01f * s), 0.07f * s));
            L.Add(On(hd, Solid(q => Ell(q, new Vector2(0.02f, 0.015f) * s, 0.02f * s, 0.017f * s), H("1A0E14")), new Vector2(0.02f, 0.015f) * s, 0.03f * s));
            L.Add(On(hd, GlowL(q => Circle(q, new Vector2(0.024f, 0.016f) * s, 0.009f * s), new Color(b.eye.r, b.eye.g, b.eye.b, 1f), 0.016f * s), new Vector2(0.02f, 0.015f) * s, 0.04f * s));
            L.Add(On(hd, Solid(q => Cone(q, new Vector2(-0.01f, 0.045f) * s, new Vector2(0.05f, 0.03f) * s, 0.012f * s, 0.006f * s), Dk(b.body, 0.45f)), new Vector2(0.02f, 0.04f) * s, 0.04f * s));
            // crest feathers
            for (int i = 0; i < 3; i++)
            {
                var a0 = new Vector2(-0.03f - i * 0.02f, 0.05f) * s; var a1 = a0 + Rot(new Vector2(-1f, 0.6f), -10f * i) * 0.08f * s;
                L.Add(On(hd, Bev(Cloth(q => Cone(q, a0, a1, 0.018f * s, 0.006f * s), b.fire ? H("FFD23A") : b.wing), 0.015f, 0.008f), (a0 + a1) * 0.5f, 0.06f * s));
            }
            // front wing
            Wing(L, b, body.Child(new Vector2(0.03f, 0.07f) * s, 0), p.flap, p.fold, false, false);
            if (b.fire || p.glow > 0f)
                L.Add(World(GlowL(q => Circle(q, body.W(Vector2.zero), 0.12f * s), new Color(b.glow.r, b.glow.g, b.glow.b, (b.fire ? 0.25f : 0f) + 0.5f * p.glow), 0.2f * s), body.W(Vector2.zero), 0.35f * s));
            return L;
        }

        // ------------------------------------------------------------------ dragon

        static List<Layer> Dragon(BeastSpec b, BeastPose p)
        {
            var L = new List<Layer>();
            float s = b.size;
            var root = new Bone(p.root, -p.rootRot * Mathf.Deg2Rad);
            float hover = Mathf.Lerp(0.36f, 0.12f, p.fold) * s;
            var body = root.Child(new Vector2(0, hover + p.bob), 8f - p.lean - p.recoil * 12f);
            var dark = Dk(b.body, 0.72f);
            Wing(L, b, body.Child(new Vector2(0.02f, 0.07f) * s, 0), p.flap + 10f, p.fold, true, true);
            // tail
            var tailPts = Curve(body.W(new Vector2(-0.14f, -0.01f) * s), Rot(new Vector2(-1f, -0.2f), p.tail), 0.4f * s, 70f + p.tail * 0.5f, 8);
            L.Add(World(Scales(q => Tube(q, tailPts, 0.06f * s, 0.012f * s), dark), tailPts[4], 0.3f * s));
            var tip = tailPts[7]; var tdir = (tailPts[7] - tailPts[6]).normalized;
            L.Add(World(Bev(Gloss(q => Poly(q, new[] { tip + new Vector2(-tdir.y, tdir.x) * 0.04f * s, tip + tdir * 0.08f * s, tip - new Vector2(-tdir.y, tdir.x) * 0.04f * s }), b.undead ? H("E2DAC2") : b.wing, 0.015f), 0.015f, 0.009f), tip, 0.08f * s));
            // hind legs
            for (int i = 0; i < 2; i++)
            {
                var up = body.Child(new Vector2(-0.06f + i * 0.04f, -0.06f) * s, 0); up.a = body.a + Mathf.PI + (-20f + 25f * Mathf.Sin(p.legPhase * 6.283f + i * 3.1f) * p.legAmp - p.fold * 30f) * Mathf.Deg2Rad;
                var lo = up.Child(0, 0.11f * s, -40f);
                var c = i == 0 ? dark : b.body;
                L.Add(On(up, Scales(q => Cone(q, Vector2.zero, new Vector2(0, 0.11f * s), 0.05f * s, 0.03f * s), c), new Vector2(0, 0.05f) * s, 0.09f * s));
                L.Add(On(lo, Scales(q => Cone(q, Vector2.zero, new Vector2(0, 0.1f * s), 0.028f * s, 0.022f * s), c), new Vector2(0, 0.05f) * s, 0.07f * s));
                L.Add(On(lo, Solid(q => Mathf.Min(Cone(q, new Vector2(0, 0.1f) * s, new Vector2(0.05f, 0.12f) * s, 0.01f * s, 0.003f * s), Cone(q, new Vector2(0, 0.1f) * s, new Vector2(-0.02f, 0.13f) * s, 0.01f * s, 0.003f * s)), H("F2EEE0"), 0.004f), new Vector2(0, 0.11f) * s, 0.05f * s));
            }
            // body
            Sdf torso = q => Mathf.Min(Ell(q, Vector2.zero, 0.18f * s, 0.11f * s), Ell(q, new Vector2(0.1f, 0.04f) * s, 0.1f * s, 0.1f * s));
            L.Add(On(body, Scales(torso, b.body, 0.06f), new Vector2(0.02f, 0), 0.22f * s));
            if (b.undead)
            {
                for (int i = 0; i < 4; i++) { float x = (-0.07f + i * 0.045f) * s; L.Add(On(body, Bev(Gloss(q => Mathf.Max(Ell(q, new Vector2(x, -0.01f * s), 0.014f * s, 0.085f * s), torso(q) + 0.01f), H("E2DAC2"), 0.01f), 0.01f, 0.006f), new Vector2(x, 0), 0.09f * s)); }
                L.Add(On(body, GlowL(q => Circle(q, new Vector2(0.02f, -0.01f) * s, 0.04f * s), new Color(b.glow.r, b.glow.g, b.glow.b, 0.7f), 0.06f * s), Vector2.zero, 0.12f * s));
            }
            else
            {
                L.Add(On(body, Bev(Cloth(q => Mathf.Max(Ell(q, new Vector2(0.05f, -0.06f) * s, 0.17f * s, 0.06f * s), torso(q)), b.belly), 0.03f, 0f), new Vector2(0.05f * s, -0.06f * s), 0.18f * s));
                for (int i = 0; i < 4; i++) { float x = (-0.06f + i * 0.05f) * s; L.Add(On(body, Solid(q => Mathf.Max(Box(q, new Vector2(x, -0.07f * s), new Vector2(0.003f * s, 0.05f * s)), Mathf.Max(Ell(q, new Vector2(0.05f, -0.06f) * s, 0.17f * s, 0.06f * s), torso(q))), Dk(b.belly, 0.7f)), new Vector2(x, -0.07f * s), 0.06f * s)); }
            }
            // back spikes
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.1f + i * 0.06f) * s;
                L.Add(On(body, Bev(Gloss(q => Poly(q, Pts(x - 0.02f * s, 0.085f * s, x + 0.02f * s, 0.095f * s, x - 0.015f * s, 0.15f * s)), b.horn, 0.01f), 0.01f, 0.007f), new Vector2(x, 0.11f * s), 0.05f * s));
            }
            // neck + head
            var neckPts = Curve(body.W(new Vector2(0.13f, 0.06f) * s), Rot(new Vector2(0.5f, 1f), p.neck * 0.5f), 0.22f * s, -60f + p.neck, 6);
            L.Add(World(Scales(q => Tube(q, neckPts, 0.07f * s, 0.045f * s), b.body), neckPts[3], 0.18f * s));
            if (!b.undead)
                L.Add(World(Bev(Cloth(q => Mathf.Max(Tube(q, neckPts, 0.04f * s, 0.025f * s), -(Tube(q, neckPts, 0.07f * s, 0.045f * s)) - 0.5f), b.belly), 0.02f, 0f), neckPts[3], 0.18f * s));
            var nd = (neckPts[5] - neckPts[4]).normalized;
            var hd = new Bone(neckPts[5], Mathf.Atan2(nd.y, nd.x) - 0.6f - p.neck * 0.01f);
            BeastHead(L, b, hd, p.jaw, s * 1.05f, false, false);
            if (p.jaw > 0.3f && (p.glow > 0f))
            {
                var mouth = hd.W(new Vector2(0.17f, -0.02f) * s);
                L.Add(World(GlowL(q => Circle(q, mouth, 0.04f * s), new Color(b.glow.r, b.glow.g, b.glow.b, 0.9f * p.glow), 0.1f * s), mouth, 0.16f * s));
            }
            Wing(L, b, body.Child(new Vector2(0.06f, 0.08f) * s, 0), p.flap, p.fold, false, true);
            return L;
        }

        // ------------------------------------------------------------------ hydra

        static List<Layer> Hydra(BeastSpec b, BeastPose p)
        {
            var L = new List<Layer>();
            float s = b.size;
            var root = new Bone(p.root, -p.rootRot * Mathf.Deg2Rad);
            var body = root.Child(new Vector2(0, 0.17f * s + p.bob), -p.lean * 0.5f - p.recoil * 8f);
            var dark = Dk(b.body, 0.72f);
            int n = Mathf.Max(3, b.heads);
            // back necks first
            void Neck(int i, bool back)
            {
                float off = i - (n - 1) * 0.5f;
                float sway = Mathf.Sin(p.legPhase * 6.283f + i * 2.1f) * 8f;
                var basePt = body.W(new Vector2(0.06f + off * 0.04f, 0.08f) * s);
                var pts = Curve(basePt, Rot(new Vector2(0.1f + off * 0.7f, 1f), p.neck * 0.6f + sway), (0.36f - Mathf.Abs(off) * 0.07f) * s, -60f + p.neck + off * 10f, 7);
                var c = back ? dark : b.body;
                L.Add(World(Scales(q => Tube(q, pts, 0.055f * s, 0.035f * s), c), pts[3], 0.24f * s));
                L.Add(World(Bev(Cloth(q => Mathf.Max(Tube(q, pts, 0.03f * s, 0.018f * s), q.x - 9f), back ? Dk(b.belly, 0.75f) : b.belly), 0.02f, 0f), pts[3], 0.24f * s));
                var d = (pts[6] - pts[5]).normalized;
                var hd = new Bone(pts[6], Mathf.Atan2(d.y, d.x) - 0.9f);
                BeastHead(L, b, hd, p.jaw * (i == n - 1 ? 1f : 0.7f), s * 1.0f, back, true);
            }
            // tail
            var tailPts = Curve(body.W(new Vector2(-0.2f, 0.0f) * s), Rot(new Vector2(-1f, -0.1f), p.tail), 0.34f * s, 80f + p.tail * 0.4f, 8);
            L.Add(World(Scales(q => Tube(q, tailPts, 0.075f * s, 0.012f * s), dark), tailPts[4], 0.25f * s));
            for (int i = 0; i < n - 1; i++) Neck(i, true);
            // stubby legs
            for (int i = 0; i < 2; i++)
            {
                var lg = body.Child(new Vector2(-0.1f + i * 0.2f, -0.06f) * s, 0); lg.a = body.a + Mathf.PI + (Mathf.Sin(p.legPhase * 6.283f + i * 3.1f) * 20f * p.legAmp) * Mathf.Deg2Rad;
                L.Add(On(lg, Scales(q => Cone(q, Vector2.zero, new Vector2(0, 0.12f * s), 0.05f * s, 0.04f * s), b.body), new Vector2(0, 0.06f) * s, 0.09f * s));
                L.Add(On(lg, Solid(q => Mathf.Min(Cone(q, new Vector2(0, 0.12f) * s, new Vector2(0.05f, 0.14f) * s, 0.012f * s, 0.003f * s), Cone(q, new Vector2(0, 0.12f) * s, new Vector2(-0.02f, 0.15f) * s, 0.012f * s, 0.003f * s)), H("F2EEE0"), 0.004f), new Vector2(0, 0.13f) * s, 0.05f * s));
            }
            Sdf torso = q => Ell(q, Vector2.zero, 0.24f * s, 0.14f * s);
            L.Add(On(body, Scales(torso, b.body, 0.06f), Vector2.zero, 0.26f * s));
            L.Add(On(body, Bev(Cloth(q => Mathf.Max(Ell(q, new Vector2(0.03f, -0.08f) * s, 0.2f * s, 0.07f * s), torso(q)), b.belly), 0.03f, 0f), new Vector2(0.03f, -0.08f) * s, 0.2f * s));
            for (int i = 0; i < 5; i++)
            {
                float x = (-0.14f + i * 0.06f) * s;
                L.Add(On(body, Bev(Gloss(q => Poly(q, Pts(x - 0.025f * s, 0.11f * s, x + 0.025f * s, 0.12f * s, x - 0.01f * s, 0.19f * s)), b.wing, 0.01f), 0.01f, 0.007f), new Vector2(x, 0.14f * s), 0.06f * s));
            }
            Neck(n - 1, false);
            if (p.glow > 0f) L.Add(World(GlowL(q => Circle(q, body.W(new Vector2(0.0f, 0.0f)), 0.1f * s), new Color(b.glow.r, b.glow.g, b.glow.b, 0.5f * p.glow), 0.2f * s), body.o, 0.35f * s));
            return L;
        }

        // ------------------------------------------------------------------ clips

        public static List<ClipDef> BeastClips(BeastSpec b)
        {
            bool fly = b.kind == Beast.Bird || b.kind == Beast.Dragon;
            var idle = new BeastPose { flap = 10f, neck = 0f, tail = 0f };
            BeastPose Kb(Action<BeastPose> set, BeastPose from) { var q = from.Clone(); set(q); return q; }
            BeastPose Tr(BeastPose[] keys, float t)
            {
                float x = Mathf.Clamp01(t) * (keys.Length - 1);
                int i = Mathf.Min(keys.Length - 2, Mathf.FloorToInt(x));
                return BeastPose.Lerp(keys[i], keys[i + 1], Ease(x - i));
            }
            var c = new List<ClipDef>();
            // creature clips return a human Pose wrapper? No: the baker asks for layers through a delegate
            c.Add(new ClipDef { name = "idle", frames = 8, fps = 8, loop = true, beast = i =>
            {
                float ph = i / 8f * Mathf.PI * 2f, sn = Mathf.Sin(ph);
                return Kb(q => { q.bob = (fly ? 0.025f : 0.006f) * sn; q.flap = fly ? 10f + 32f * sn : 0f; q.neck = 4f * Mathf.Sin(ph + 1f); q.tail = 10f * Mathf.Sin(ph + 2f); q.legPhase = i / 8f; q.legAmp = 0f; q.jaw = b.kind == Beast.Hound ? 0.25f + 0.1f * sn : 0f; }, idle);
            } });
            c.Add(new ClipDef { name = "walk", frames = 8, fps = 12, loop = true, beast = i =>
            {
                float ph = i / 8f * Mathf.PI * 2f, sn = Mathf.Sin(ph);
                return Kb(q => { q.legPhase = i / 8f; q.legAmp = 1f; q.bob = fly ? 0.03f * sn : 0.012f * Mathf.Abs(Mathf.Cos(ph)); q.flap = fly ? 10f + 45f * sn : 0f; q.lean = fly ? 8f : 4f; q.tail = 15f * Mathf.Sin(ph + 1f); q.neck = 3f * sn; q.jaw = b.kind == Beast.Hound ? 0.35f : 0f; }, idle);
            } });
            var atk = new[]
            {
                idle,
                Kb(q => { q.lean = -14f; q.neck = 22f; q.jaw = 0.2f; q.flap = fly ? 50f : 0f; q.root = new Vector2(-0.04f, 0); }, idle),
                Kb(q => { q.lean = -18f; q.neck = 30f; q.jaw = 0.5f; q.flap = fly ? 55f : 0f; q.root = new Vector2(-0.05f, 0); q.glow = 0.4f; }, idle),
                Kb(q => { q.lean = 16f; q.neck = -22f; q.jaw = 1f; q.flap = fly ? -30f : 0f; q.root = new Vector2(0.07f, 0); q.glow = 1f; }, idle),
                Kb(q => { q.lean = 18f; q.neck = -26f; q.jaw = 1f; q.flap = fly ? -35f : 0f; q.root = new Vector2(0.08f, 0); q.glow = 1f; }, idle),
                Kb(q => { q.lean = 6f; q.neck = -6f; q.jaw = 0.4f; q.flap = fly ? 10f : 0f; q.root = new Vector2(0.02f, 0); q.glow = 0.3f; }, idle),
                idle
            };
            c.Add(new ClipDef { name = "attack", frames = 8, fps = 12, loop = false, impact = 4, beast = i => Tr(atk, i / 7f) });
            var hit = new[] { idle, Kb(q => { q.recoil = 1f; q.neck = 20f; q.jaw = 0.6f; q.root = new Vector2(-0.04f, 0); q.flap = fly ? 60f : 0f; }, idle), idle };
            c.Add(new ClipDef { name = "hit", frames = 4, fps = 15, loop = false, beast = i => Tr(hit, i / 3f) });
            var death = new[]
            {
                idle,
                Kb(q => { q.recoil = 1.2f; q.neck = 30f; q.jaw = 1f; q.flap = fly ? 70f : 0f; }, idle),
                Kb(q => { q.fold = 0.6f; q.neck = -20f; q.jaw = 0.8f; q.bob = fly ? -0.1f : -0.06f; q.flap = fly ? 20f : 0f; q.rootRot = fly ? 0f : -8f; }, idle),
                Kb(q => { q.fold = 1f; q.neck = -40f; q.jaw = 0.5f; q.bob = fly ? -0.2f : -0.12f; q.lean = -10f; q.rootRot = fly ? 25f : -12f; q.tail = -20f; }, idle),
                Kb(q => { q.fold = 1f; q.neck = -45f; q.jaw = 0.4f; q.bob = fly ? -0.22f : -0.13f; q.lean = -10f; q.rootRot = fly ? 30f : -12f; q.tail = -25f; }, idle),
            };
            c.Add(new ClipDef { name = "death", frames = 8, fps = 10, loop = false, beast = i => Tr(death, Mathf.Min(1f, i / 6f)) });
            var spawn = new[]
            {
                Kb(q => { q.fold = 0.8f; q.bob = -0.08f; q.neck = 25f; q.glow = 1f; q.flap = fly ? 80f : 0f; }, idle),
                Kb(q => { q.fold = 0.3f; q.neck = 15f; q.jaw = 0.8f; q.glow = 0.8f; q.flap = fly ? 60f : 0f; }, idle),
                Kb(q => { q.neck = -5f; q.jaw = 0.3f; q.glow = 0.3f; }, idle),
                idle
            };
            c.Add(new ClipDef { name = "spawn", frames = 6, fps = 12, loop = false, beast = i => Tr(spawn, i / 5f) });
            var ab = new[]
            {
                idle,
                Kb(q => { q.lean = -16f; q.neck = 35f; q.jaw = 0.6f; q.glow = 0.6f; q.flap = fly ? 70f : 0f; q.bob = fly ? 0.04f : 0.01f; }, idle),
                Kb(q => { q.lean = -20f; q.neck = 42f; q.jaw = 1f; q.glow = 1f; q.flap = fly ? 80f : 0f; q.bob = fly ? 0.06f : 0.015f; }, idle),
                Kb(q => { q.lean = -20f; q.neck = 42f; q.jaw = 1f; q.glow = 1f; q.flap = fly ? 75f : 0f; q.bob = fly ? 0.06f : 0.015f; }, idle),
                Kb(q => { q.lean = 18f; q.neck = -24f; q.jaw = 1f; q.glow = 1f; q.flap = fly ? -35f : 0f; q.root = new Vector2(0.06f, 0); }, idle),
                Kb(q => { q.lean = 10f; q.neck = -12f; q.jaw = 0.6f; q.glow = 0.5f; q.flap = fly ? 0f : 0f; q.root = new Vector2(0.03f, 0); }, idle),
                idle
            };
            c.Add(new ClipDef { name = "ability", frames = 10, fps = 12, loop = false, impact = 6, beast = i => Tr(ab, i / 9f) });
            return c;
        }
    }
}
#endif
