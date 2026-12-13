using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Pooled lightweight effects: flashes, rings, bursts, lightning, floating damage numbers, screen shake.</summary>
    public class Fx : MonoBehaviour
    {
        static Fx inst;
        public static Fx Instance
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("[Fx]");
                    inst = go.AddComponent<Fx>();
                }
                return inst;
            }
        }

        public static bool HighQuality = true;
        public static bool DamageNumbers = true;
        /// <summary>Headless battle simulation: no effect is spawned at all.</summary>
        public static bool Suppressed;
        public static float TimeScale = 1f;

        class SpriteFx
        {
            public SpriteRenderer r;
            public float t, life;
            public Vector3 vel;
            public float startScale, endScale;
            public Color color;
            public float gravity;
            public float spin;
            public bool active;
        }

        class BoltFx
        {
            public LineRenderer lr;
            public float t, life;
            public Color color;
            public bool active;
        }

        class NumberFx
        {
            public TextMeshPro text;
            public float t, life;
            public Vector3 vel;
            public float scale;
            public bool active;
        }

        readonly List<SpriteFx> sprites = new List<SpriteFx>();
        readonly List<BoltFx> bolts = new List<BoltFx>();
        readonly List<NumberFx> numbers = new List<NumberFx>();
        Transform root;

        // Screen shake
        float shakeAmp, shakeT;
        public static Vector3 ShakeOffset { get; private set; }

        void Awake()
        {
            root = transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < sprites.Count; i++)
            {
                var f = sprites[i];
                if (!f.active) continue;
                f.t += dt;
                float k = f.t / f.life;
                if (k >= 1f) { f.active = false; f.r.gameObject.SetActive(false); continue; }
                f.vel.y -= f.gravity * dt;
                f.r.transform.position += f.vel * dt;
                f.r.transform.Rotate(0, 0, f.spin * dt);
                f.r.transform.localScale = Vector3.one * Mathf.Lerp(f.startScale, f.endScale, 1f - (1f - k) * (1f - k));
                var c = f.color;
                c.a *= 1f - k * k;
                f.r.color = c;
            }
            for (int i = 0; i < bolts.Count; i++)
            {
                var b = bolts[i];
                if (!b.active) continue;
                b.t += dt;
                float k = b.t / b.life;
                if (k >= 1f) { b.active = false; b.lr.gameObject.SetActive(false); continue; }
                var c = b.color;
                c.a *= 1f - k;
                b.lr.startColor = c;
                b.lr.endColor = c;
                // flicker
                if (Random.value < 0.35f) Jitter(b.lr);
            }
            for (int i = 0; i < numbers.Count; i++)
            {
                var n = numbers[i];
                if (!n.active) continue;
                n.t += dt;
                float k = n.t / n.life;
                if (k >= 1f) { n.active = false; n.text.gameObject.SetActive(false); continue; }
                n.text.transform.position += n.vel * dt;
                n.vel *= 1f - dt * 3f;
                float pop = k < 0.12f ? Mathf.Lerp(0.4f, 1.25f, k / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.12f) / 0.15f));
                n.text.transform.localScale = Vector3.one * n.scale * pop;
                n.text.alpha = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
            }

            if (shakeT > 0f)
            {
                shakeT -= Time.unscaledDeltaTime;
                float a = shakeAmp * Mathf.Clamp01(shakeT / 0.35f);
                ShakeOffset = new Vector3((Mathf.PerlinNoise(Time.unscaledTime * 40f, 0) - 0.5f) * 2f * a, (Mathf.PerlinNoise(0, Time.unscaledTime * 40f) - 0.5f) * 2f * a, 0);
            }
            else ShakeOffset = Vector3.zero;
        }

        public static void Shake(float amplitude, float duration = 0.3f)
        {
            if (Suppressed) return;
            var f = Instance;
            f.shakeAmp = Mathf.Max(f.shakeAmp * (f.shakeT > 0 ? 1 : 0), amplitude);
            f.shakeT = Mathf.Max(f.shakeT, duration);
            Haptics.Light();
        }

        public static void ClearAll()
        {
            SheetFx.ClearAll();
            FrameFx.ClearAll();
            if (inst == null) return;
            foreach (var s in inst.sprites) { s.active = false; if (s.r) s.r.gameObject.SetActive(false); }
            foreach (var b in inst.bolts) { b.active = false; if (b.lr) b.lr.gameObject.SetActive(false); }
            foreach (var n in inst.numbers) { n.active = false; if (n.text) n.text.gameObject.SetActive(false); }
        }

        SpriteFx GetSprite()
        {
            foreach (var s in sprites) if (!s.active) return s;
            var go = new GameObject("fx");
            go.transform.SetParent(root, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = 20000;
            var f = new SpriteFx { r = r };
            sprites.Add(f);
            return f;
        }

        public static void Sprite(Sprite sp, Vector3 pos, Color color, float life, float startScale, float endScale, Vector3 vel = default, bool additive = true, float gravity = 0, float spin = 0, int order = 20000)
        {
            if (Suppressed) return;
            var f = Instance.GetSprite();
            f.active = true;
            f.t = 0; f.life = life; f.vel = vel; f.startScale = startScale; f.endScale = endScale; f.color = color; f.gravity = gravity; f.spin = spin;
            f.r.sprite = sp;
            f.r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            f.r.sortingOrder = order;
            f.r.color = color;
            f.r.transform.position = pos;
            f.r.transform.rotation = Quaternion.Euler(0, 0, spin != 0 ? Random.Range(0, 360f) : 0);
            f.r.transform.localScale = Vector3.one * startScale;
            f.r.gameObject.SetActive(true);
        }

        public static void Flash(Vector3 pos, Color color, float size = 1f, float life = 0.25f)
            => Sprite(SpriteFactory.Glow, pos, color, life, size * 0.4f, size, default, true);

        public static void Ring(Vector3 pos, Color color, float radius, float life = 0.4f)
            => Sprite(SpriteFactory.RingSprite, pos, color, life, radius * 0.2f, radius * 0.85f, default, true);

        public static void Burst(Vector3 pos, Color color, int count, float speed = 3f, float size = 0.25f, float life = 0.5f, float gravity = 4f)
        {
            if (Suppressed) return;
            if (!HighQuality) count = Mathf.Max(1, count / 2);
            for (int i = 0; i < count; i++)
            {
                var dir = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f) * speed;
                Sprite(i % 3 == 0 ? SpriteFactory.Spark : SpriteFactory.SoftDot, pos, color, life * Random.Range(0.7f, 1.2f), size * Random.Range(0.6f, 1.2f), 0.02f, new Vector3(dir.x, dir.y + speed * 0.3f, 0), true, gravity, Random.Range(-200, 200));
            }
        }

        public static void Smoke(Vector3 pos, Color color, int count = 5, float size = 0.6f)
        {
            for (int i = 0; i < count; i++)
            {
                var d = Random.insideUnitCircle * 0.6f;
                Sprite(SpriteFactory.Cloud, pos + (Vector3)(d * 0.3f), color, Random.Range(0.5f, 0.8f), size * 0.5f, size * 1.3f, new Vector3(d.x, Mathf.Abs(d.y) + 0.4f, 0), false, 0, Random.Range(-30, 30), 19990);
            }
        }

        // ------------------------------------------------------------ lightning

        BoltFx GetBolt()
        {
            foreach (var b in bolts) if (!b.active) return b;
            var go = new GameObject("bolt");
            go.transform.SetParent(root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = new Material(Mats.Additive) { mainTexture = SpriteFactory.LineTexture };
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = 2;
            lr.sortingOrder = 20010;
            lr.useWorldSpace = true;
            var b2 = new BoltFx { lr = lr };
            bolts.Add(b2);
            return b2;
        }

        public static void Lightning(Vector3 from, Vector3 to, Color color, float width = 0.18f, float life = 0.22f, int segments = 9)
        {
            if (Suppressed) return;
            var b = Instance.GetBolt();
            b.active = true; b.t = 0; b.life = life; b.color = color;
            var lr = b.lr;
            lr.positionCount = segments + 1;
            lr.widthMultiplier = width;
            lr.SetPosition(0, from);
            lr.SetPosition(segments, to);
            for (int i = 1; i < segments; i++) lr.SetPosition(i, Vector3.Lerp(from, to, (float)i / segments));
            Jitter(lr);
            lr.startColor = lr.endColor = color;
            lr.gameObject.SetActive(true);
            // white core
            if (HighQuality && width > 0.1f)
            {
                var core = Instance.GetBolt();
                core.active = true; core.t = 0; core.life = life * 0.8f; core.color = Color.white;
                core.lr.positionCount = lr.positionCount;
                for (int i = 0; i < lr.positionCount; i++) core.lr.SetPosition(i, lr.GetPosition(i));
                core.lr.widthMultiplier = width * 0.35f;
                core.lr.startColor = core.lr.endColor = Color.white;
                core.lr.gameObject.SetActive(true);
            }
        }

        static void Jitter(LineRenderer lr)
        {
            int n = lr.positionCount;
            if (n < 3) return;
            var a = lr.GetPosition(0);
            var b = lr.GetPosition(n - 1);
            var dir = (b - a);
            var perp = new Vector3(-dir.y, dir.x, 0).normalized;
            float amp = Mathf.Clamp(dir.magnitude * 0.08f, 0.08f, 0.5f);
            for (int i = 1; i < n - 1; i++)
            {
                var p = Vector3.Lerp(a, b, (float)i / (n - 1)) + perp * Random.Range(-amp, amp);
                lr.SetPosition(i, p);
            }
        }

        // ------------------------------------------------------------ numbers

        NumberFx GetNumber()
        {
            foreach (var n in numbers) if (!n.active) return n;
            var go = new GameObject("dmg");
            go.transform.SetParent(root, false);
            var t = go.AddComponent<TextMeshPro>();
            t.font = Fonts.Title;
            t.alignment = TextAlignmentOptions.Center;
            t.fontSize = 6;
            t.sortingOrder = 21000;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(20, 10, 30, 255);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var nf = new NumberFx { text = t };
            numbers.Add(nf);
            return nf;
        }

        public static void Number(Vector3 pos, string text, Color color, float scale = 1f, float life = 0.8f)
        {
            if (!DamageNumbers || Suppressed) return;
            var n = Instance.GetNumber();
            n.active = true; n.t = 0; n.life = life; n.scale = scale;
            n.vel = new Vector3(Random.Range(-0.6f, 0.6f), 2.2f, 0);
            n.text.text = text;
            n.text.color = color;
            n.text.alpha = 1f;
            n.text.transform.position = pos + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);
            n.text.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------ particle systems

        public static ParticleSystem CreateAura(Transform parent, Color color, float size)
        {
            var go = new GameObject("auraFx");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, 0.2f, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.6f;
            main.startSize = 0.12f * size;
            main.startColor = color;
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.15f;
            var em = ps.emission;
            em.rateOverTime = HighQuality ? 10 : 4;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.4f * size;
            shape.rotation = new Vector3(0, 0, 0);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = new Material(Mats.Additive) { mainTexture = SpriteFactory.SoftDot.texture };
            r.sortingOrder = 50;
            ps.Play();
            return ps;
        }

        public static ParticleSystem CreateAmbient(Transform parent, Color color, Vector2 area, float rate, float speed, float size, float gravity, Sprite sprite, bool additive, int order)
        {
            var go = new GameObject("ambientFx");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.maxParticles = 120;
            main.gravityModifier = gravity;
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.prewarm = true;
            var em = ps.emission;
            em.rateOverTime = HighQuality ? rate : rate * 0.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, area.y, 0.1f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = new Material(additive ? Mats.Additive : Mats.Sprite) { mainTexture = sprite.texture };
            r.sortingOrder = order;
            ps.Play();
            return ps;
        }
    }

    /// <summary>Hooks for mobile haptics. Platform implementations can be plugged in later.</summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        public static void Light() { }
        public static void Medium()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            if (Enabled) Handheld.Vibrate();
#endif
        }
    }
}
