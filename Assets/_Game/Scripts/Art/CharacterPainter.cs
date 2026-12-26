#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Painted characters for the armies and enemies. A character is a skeleton of bones; every body part, armour piece
    /// and weapon is painted (shaded, outlined) in its bone's own space, so a part keeps exactly the same shape in every
    /// frame and only moves with its bone. Poses per clip are keyed by time; the baker renders the frames into atlases.
    /// Units: the character stands on y = 0 and is about 1.0 tall, facing right.
    /// </summary>
    public static partial class PremiumIcons
    {
        // ------------------------------------------------------------------ bone frames

        public struct Bone
        {
            public Vector2 o; public float a; // origin, rotation (radians, local +y → world (-sin a, cos a))
            public Bone(Vector2 o, float a) { this.o = o; this.a = a; }
            public Vector2 W(Vector2 l) { float c = Mathf.Cos(a), s = Mathf.Sin(a); return o + new Vector2(l.x * c - l.y * s, l.x * s + l.y * c); }
            public Vector2 W(float x, float y) => W(new Vector2(x, y));
            public Vector2 L(Vector2 w) { var d = w - o; float c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(d.x * c + d.y * s, -d.x * s + d.y * c); }
            public Bone Child(Vector2 at, float relDeg) => new Bone(W(at), a + relDeg * Mathf.Deg2Rad);
            public Bone Child(float x, float y, float relDeg) => Child(new Vector2(x, y), relDeg);
        }

        /// <summary>Joint angles in degrees. Limbs: 0 hangs straight down, + swings forward (towards facing).</summary>
        public class Pose
        {
            public Vector2 root; public float rootRot;      // whole body, rotation about the feet (death falls)
            public float pelvis, torso, head;               // torso + leans forward, head + nods down
            public float armFU, armFL, armBU, armBL;        // front/back upper arm, elbow (+ bends forward)
            public float legFU, legFL, legBU, legBL;        // thigh, knee (+ bends the shin back)
            public float footF, footB;
            public float wpnF, wpnB;                        // weapon in the front/back hand, relative to the hand
            public float cape, glow, squash = 1f, blink, bob, smear;
            public bool ground = true;                      // drop the body so the lowest foot touches y = 0
            public Pose Clone() => (Pose)MemberwiseClone();

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                var r = a.Clone();
                foreach (var f in typeof(Pose).GetFields())
                {
                    if (f.FieldType == typeof(float)) f.SetValue(r, Mathf.Lerp((float)f.GetValue(a), (float)f.GetValue(b), t));
                    else if (f.FieldType == typeof(Vector2)) f.SetValue(r, Vector2.Lerp((Vector2)f.GetValue(a), (Vector2)f.GetValue(b), t));
                }
                r.ground = t < 0.5f ? a.ground : b.ground;
                return r;
            }
        }

        public class Skeleton
        {
            public Bone root, pelvis, torso, head, uaF, faF, handF, uaB, faB, handB, thF, shF, footF, thB, shB, footB, wpnF, wpnB;
        }

        // body measurements (chibi: big head, short limbs)
        public class Build
        {
            public float hip = 0.27f, torsoLen = 0.25f, thigh = 0.125f, shin = 0.115f, upper = 0.105f, fore = 0.095f;
            public float shoulderF = 0.035f, shoulderB = -0.045f, shoulderY = 0.205f, hipF = 0.03f, hipB = -0.03f;
            public float bulk = 1f;     // widens limbs and torso
            public float headScale = 1f;
        }

        public static Skeleton Solve(Pose p, Build b)
        {
            var s = new Skeleton();
            float D = Mathf.Deg2Rad;
            s.root = new Bone(p.root, -p.rootRot * D);
            s.pelvis = s.root.Child(0, b.hip, -p.pelvis);
            s.torso = s.pelvis.Child(0, 0, -p.torso);
            s.head = s.torso.Child(0.005f, b.torsoLen, p.head * -1f);
            s.uaF = s.torso.Child(b.shoulderF, b.shoulderY, 0); s.uaF.a = s.torso.a + Mathf.PI + p.armFU * D;
            s.faF = s.uaF.Child(0, b.upper, p.armFL);
            s.handF = s.faF.Child(0, b.fore, 0);
            s.wpnF = s.handF.Child(0, 0, p.wpnF);
            s.uaB = s.torso.Child(b.shoulderB, b.shoulderY + 0.005f, 0); s.uaB.a = s.torso.a + Mathf.PI + p.armBU * D;
            s.faB = s.uaB.Child(0, b.upper, p.armBL);
            s.handB = s.faB.Child(0, b.fore, 0);
            s.wpnB = s.handB.Child(0, 0, p.wpnB);
            s.thF = s.pelvis.Child(b.hipF, 0, 0); s.thF.a = s.pelvis.a + Mathf.PI + p.legFU * D;
            s.shF = s.thF.Child(0, b.thigh, -p.legFL);
            s.footF = s.shF.Child(0, b.shin, 0); s.footF.a = s.shF.a - Mathf.PI + p.footF * D;
            s.thB = s.pelvis.Child(b.hipB, 0, 0); s.thB.a = s.pelvis.a + Mathf.PI + p.legBU * D;
            s.shB = s.thB.Child(0, b.thigh, -p.legBL);
            s.footB = s.shB.Child(0, b.shin, 0); s.footB.a = s.shB.a - Mathf.PI + p.footB * D;
            if (p.ground)
            {
                float low = Mathf.Min(Mathf.Min(s.footF.W(-0.03f, -0.035f).y, s.footF.W(0.07f, -0.035f).y), Mathf.Min(s.footB.W(-0.03f, -0.035f).y, s.footB.W(0.07f, -0.035f).y));
                var lift = new Vector2(0, -low);
                foreach (var f in typeof(Skeleton).GetFields()) { var bn = (Bone)f.GetValue(s); bn.o += lift; f.SetValue(s, bn); }
            }
            if (p.bob != 0f)
                foreach (var f in typeof(Skeleton).GetFields()) { var bn = (Bone)f.GetValue(s); bn.o.y += p.bob; f.SetValue(s, bn); }
            return s;
        }

        // ------------------------------------------------------------------ painting helpers

        public static float Ell(Vector2 p, Vector2 c, float rx, float ry)
        {
            var q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
            return (q.magnitude - 1f) * Mathf.Min(rx, ry);
        }
        /// <summary>Tapered capsule from a (radius ra) to b (radius rb).</summary>
        public static float Cone(Vector2 p, Vector2 a, Vector2 b, float ra, float rb)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - Mathf.Lerp(ra, rb, h);
        }

        public static Color Dk(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color[] Dk(Color[] m, float k) => new[] { Dk(m[0], k), Dk(m[1], k), Dk(m[2], k) };

        /// <summary>A layer painted in a bone's space; bc/br is a rough bounding circle in that space.</summary>
        public static Layer On(Bone b, Layer l, Vector2 c, float r)
        {
            var f = l.sdf; var bn = b;
            l.sdf = p => f(bn.L(p));
            l.bc = bn.W(c); l.br = r;
            if (l.domeR <= 0f) { l.domeC = l.bc; l.domeR = r * 1.3f; }
            else l.domeC = bn.W(l.domeC);
            if (l.facets != null)
            {
                var v = new Vector2[l.facets.Length];
                for (int i = 0; i < v.Length; i++) v[i] = bn.W(l.facets[i]);
                l.facets = v; l.facetCentre = bn.W(l.facetCentre);
                l.sdf = p => Poly(p, v);
            }
            l.hairDir = new Vector2(-Mathf.Sin(bn.a), Mathf.Cos(bn.a));
            return l;
        }

        public static Layer SkinL(Sdf s, Color c, float bevel = 0.035f, float outline = 0.012f) =>
            new Layer { sdf = s, mat = Mat.Skin, dark = new Color(c.r * 0.62f, c.g * 0.42f, c.b * 0.42f, 1f), mid = c, light = Tint(c, 0.4f), bevel = bevel, outline = outline, dome = 0.5f, ink = new Color(0.24f, 0.1f, 0.08f, 1f) };
        public static Layer HairL(Sdf s, Color c, float outline = 0.012f) =>
            new Layer { sdf = s, mat = Mat.Hair, dark = Shade(c, 0.35f), mid = c, light = Tint(c, 0.55f), bevel = 0.03f, outline = outline, dome = 0.4f, ink = Ink(Shade(c, 0.3f)) };
        public static Layer Solid(Sdf s, Color c, float outline = 0f) =>
            new Layer { sdf = s, mat = Mat.Flat, dark = c, mid = c, bevel = 0.01f, outline = outline, ink = new Color(0.1f, 0.05f, 0.08f, 1f) };
        static Layer Bev(Layer l, float bevel, float outline = 0.012f, float dome = 0.35f) { l.bevel = bevel; l.outline = outline; l.dome = dome; return l; }

        // ------------------------------------------------------------------ renderer

        /// <summary>Renders the layers into a square cell (min corner, side in character units).</summary>
        public static Color32[] RenderCell(List<Layer> layers, Vector2 min, float span, int size)
        {
            var px = new Color32[size * size];
            float k = span / size;
            var rr = new float[layers.Count];
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                float pad = l.mat == Mat.Glow ? l.bevel : l.outline;
                rr[i] = l.br > 0f ? (l.br + pad + 2f * k) * (l.br + pad + 2f * k) : -1f;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(min.x + (x + 0.5f) * k, min.y + (y + 0.5f) * k);
                    var c = new Color(0, 0, 0, 0);
                    for (int i = 0; i < layers.Count; i++)
                    {
                        var l = layers[i];
                        if (rr[i] > 0f && (p - l.bc).sqrMagnitude > rr[i]) continue;
                        float d = l.sdf(p);
                        if (l.mat == Mat.Glow)
                        {
                            float a = Mathf.Clamp01(1f - d / l.bevel);
                            if (a > 0f) c = Over(c, l.mid, a * a * l.strength);
                            continue;
                        }
                        if (l.outline > 0f && d < l.outline + k)
                            c = Over(c, l.ink, Mathf.Clamp01(0.5f - (d - l.outline) / k) * l.strength);
                        if (d < k)
                            c = Over(c, ShadeLayer(l, p, d, k), Mathf.Clamp01(0.5f - d / k) * l.strength);
                    }
                    px[y * size + x] = c;
                }
            return px;
        }
    }
}
#endif
