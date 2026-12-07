using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>Builds the themed portrait battlefield: sky, floating islands, temple arena, props, ambient effects and camera.</summary>
    public class BattlefieldView : MonoBehaviour
    {
        public float halfWidth = 5.2f;
        public float godY, midY, topY, bottomY;
        public Camera cam;
        SpriteRenderer deployZone;
        readonly List<(Transform t, Vector3 basePos, float speed, float amp)> bobbers = new List<(Transform, Vector3, float, float)>();
        readonly List<(Transform t, float speed, float wrap)> drifters = new List<(Transform, float, float)>();
        float t;

        public static BattlefieldView Create(Transform parent, WorldDefinition w, GodDefinition god)
        {
            var go = new GameObject("Battlefield");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<BattlefieldView>();
            v.Build(w, god);
            return v;
        }

        public static Camera SetupCamera(float halfWidth)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            float aspect = Mathf.Max(0.3f, cam.aspect);
            cam.orthographicSize = Mathf.Max(halfWidth / aspect, 9f);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.12f);
            if (cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>();
            return cam;
        }

        float VY(float v) => cam.transform.position.y - cam.orthographicSize + v * 2f * cam.orthographicSize;

        void Build(WorldDefinition w, GodDefinition god)
        {
            cam = SetupCamera(halfWidth);
            float size = cam.orthographicSize;
            float camW = size * cam.aspect;
            bottomY = VY(0f);
            godY = VY(0.255f);
            midY = VY(0.5f);
            topY = VY(0.9f);

            // Sky
            var sky = Sprite("sky", SpriteFactory.Gradient(w.skyTop, w.skyBottom), Color.white, -1000);
            sky.transform.localScale = new Vector3(camW * 2f / 4f * 4f, size * 2f / 64f * 1f, 1);
            sky.transform.localScale = new Vector3(camW * 2.2f, size * 2.2f / 64f, 1);
            sky.transform.position = new Vector3(0, 0, 5);
            // sun / divine glow
            var sun = Sprite("sun", SpriteFactory.Glow, w.accent.WithAlpha(0.55f), -990, true);
            sun.transform.position = new Vector3(camW * 0.45f, VY(0.95f), 0);
            sun.transform.localScale = Vector3.one * 9f;

            // Distant floating islands
            var rnd = new System.Random(w.index * 31 + 7);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(-camW, camW, (i + 0.5f) / 5f) + (float)(rnd.NextDouble() - 0.5) * 1.5f;
                float y = VY(0.86f + (float)rnd.NextDouble() * 0.12f);
                float s = 0.8f + (float)rnd.NextDouble() * 1.1f;
                var island = Island(w, x, y, s, -980 + i, rnd);
                bobbers.Add((island, island.position, 0.5f + (float)rnd.NextDouble() * 0.5f, 0.12f));
            }

            // Clouds drifting
            for (int i = 0; i < 6; i++)
            {
                var c = Sprite("cloud", SpriteFactory.Cloud, w.fog.WithAlpha(0.35f + (float)rnd.NextDouble() * 0.3f), -970);
                c.transform.position = new Vector3(Mathf.Lerp(-camW, camW, (float)rnd.NextDouble()), VY(0.78f + (float)rnd.NextDouble() * 0.22f), 0);
                c.transform.localScale = new Vector3(3f + (float)rnd.NextDouble() * 3f, 1.6f + (float)rnd.NextDouble(), 1);
                drifters.Add((c.transform, 0.15f + (float)rnd.NextDouble() * 0.25f, camW + 3f));
            }

            // Arena floor
            float floorTop = VY(0.97f);
            float floorBottom = bottomY - 0.5f;
            var floor = Sprite("floor", SpriteFactory.ArenaFloor(w.groundA, w.groundB, w.accent, w.index), Color.white, -900);
            floor.transform.position = new Vector3(0, (floorTop + floorBottom) * 0.5f, 0);
            floor.transform.localScale = new Vector3(halfWidth * 2.25f / 10f, (floorTop - floorBottom) / 20f, 1);
            // floor fades into the sky at the top
            var fade = Sprite("floorFade", SpriteFactory.Gradient(w.skyBottom, w.skyBottom.WithAlpha(0f)), Color.white, -899);
            fade.transform.position = new Vector3(0, floorTop - 0.8f, 0);
            fade.transform.localScale = new Vector3(halfWidth * 2.4f, 2.2f / 64f, 1);
            // side shadows
            for (int side = -1; side <= 1; side += 2)
            {
                var sh = Sprite("edge", SpriteFactory.Gradient(new Color(0, 0, 0, 0.0f), new Color(0, 0, 0, 0.45f)), Color.white, -898);
                sh.transform.position = new Vector3(side * (halfWidth + 0.2f), (floorTop + floorBottom) * 0.5f, 0);
                sh.transform.rotation = Quaternion.Euler(0, 0, side * 90f);
                sh.transform.localScale = new Vector3(floorTop - floorBottom, 1.6f / 64f, 1);
            }

            // Columns and braziers along the edges
            for (float y = godY - 1.5f; y < topY + 1f; y += 2.6f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Column(new Vector3(side * (halfWidth - 0.15f), y, 0), w);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Brazier(new Vector3(side * (halfWidth - 1.1f), godY + 0.4f, 0), w.accent);
                Brazier(new Vector3(side * (halfWidth - 0.9f), midY + 1.8f, 0), w.accent);
            }

            // Deployment zone
            deployZone = Sprite("deployZone", SpriteFactory.UIRound(24, 3), god.themeColor.WithAlpha(0.0f), -880, true);
            deployZone.drawMode = SpriteDrawMode.Sliced;
            deployZone.size = new Vector2(halfWidth * 2f - 0.6f, midY - (godY + 0.5f));
            deployZone.transform.position = new Vector3(0, (midY + godY + 0.5f) * 0.5f, 0);
            var midLine = Sprite("midLine", SpriteFactory.Flat(SpriteFactory.Shape.Box), god.themeColor.WithAlpha(0.25f), -879, true);
            midLine.transform.position = new Vector3(0, midY, 0);
            midLine.transform.localScale = new Vector3(halfWidth * 2f / 1.28f * 0.9f, 0.04f, 1);

            // God pedestal
            var ped = Sprite("pedestalShadow", SpriteFactory.Shadow, Color.white, -870);
            ped.transform.position = new Vector3(0, godY - 0.1f, 0);
            ped.transform.localScale = new Vector3(3.4f, 1.2f, 1);
            var pedTop = Sprite("pedestal", SpriteFactory.Shaded(SpriteFactory.Shape.Circle), w.groundA.Lerp(Color.white, 0.25f), -869);
            pedTop.transform.position = new Vector3(0, godY, 0);
            pedTop.transform.localScale = new Vector3(2.1f, 0.75f, 1);
            var pedRim = Sprite("pedestalRim", SpriteFactory.RingSprite, Palette.Gold, -868, true);
            pedRim.transform.position = new Vector3(0, godY, 0);
            pedRim.transform.localScale = new Vector3(2.2f, 0.8f, 1);
            var pedGlow = Sprite("pedestalGlow", SpriteFactory.Glow, god.visual.glow.WithAlpha(0.45f), -867, true);
            pedGlow.transform.position = new Vector3(0, godY, 0);
            pedGlow.transform.localScale = new Vector3(4.5f, 1.8f, 1);
            bobbers.Add((pedGlow.transform, pedGlow.transform.position, 1.2f, 0f));

            // Ambient effects per world
            Ambient(w, camW, size);

            // Top fog & bottom darkening for UI legibility
            var topFog = Sprite("topFog", SpriteFactory.Gradient(w.fog.WithAlpha(0.55f), w.fog.WithAlpha(0f)), Color.white, 14000);
            topFog.transform.position = new Vector3(0, VY(0.95f), 0);
            topFog.transform.localScale = new Vector3(camW * 2.2f, 2.5f / 64f, 1);
            var vignette = Sprite("vignette", SpriteFactory.RadialVignette, new Color(0, 0, 0, 0.55f), 14001);
            vignette.transform.position = new Vector3(0, 0, 0);
            vignette.transform.localScale = new Vector3(camW * 2.2f / 1.28f, size * 2.2f / 1.28f, 1);
        }

        void Ambient(WorldDefinition w, float camW, float size)
        {
            var area = new Vector2(camW * 2f, size * 2f);
            var root = new GameObject("ambient").transform;
            root.SetParent(transform, false);
            switch (w.environmentEffect)
            {
                case "Embers":
                    root.position = new Vector3(0, bottomY - 1f, 0);
                    Fx.CreateAmbient(root, new Color(1f, 0.55f, 0.2f, 0.9f), new Vector2(area.x, 1f), 10, 1.2f, 0.12f, -0.05f, SpriteFactory.SoftDot, true, 14200);
                    break;
                case "Bubbles":
                    root.position = new Vector3(0, bottomY - 1f, 0);
                    Fx.CreateAmbient(root, new Color(0.8f, 1f, 1f, 0.6f), new Vector2(area.x, 1f), 8, 0.9f, 0.25f, -0.03f, SpriteFactory.RingSprite, true, 14200);
                    break;
                case "Snow":
                    root.position = new Vector3(0, VY(1.02f), 0);
                    root.rotation = Quaternion.Euler(0, 0, 180f);
                    Fx.CreateAmbient(root, new Color(1f, 1f, 1f, 0.85f), new Vector2(area.x, 1f), 18, 1f, 0.12f, 0.02f, SpriteFactory.SoftDot, false, 14200);
                    break;
                case "Sand":
                case "Dust":
                    root.position = new Vector3(-camW - 1f, 0, 0);
                    root.rotation = Quaternion.Euler(0, 0, -90f);
                    Fx.CreateAmbient(root, w.fog.WithAlpha(0.5f), new Vector2(area.y, 1f), 12, 1.6f, 0.1f, 0f, SpriteFactory.SoftDot, false, 14200);
                    break;
                case "Stars":
                case "Void":
                    root.position = new Vector3(0, 0, 0);
                    Fx.CreateAmbient(root, w.accent.WithAlpha(0.8f), area, 10, 0.1f, 0.15f, -0.01f, SpriteFactory.Spark, true, -950);
                    break;
                default: // Clouds: golden motes drifting upward
                    root.position = new Vector3(0, bottomY - 1f, 0);
                    Fx.CreateAmbient(root, new Color(1f, 0.92f, 0.6f, 0.7f), new Vector2(area.x, 1f), 6, 0.7f, 0.1f, -0.02f, SpriteFactory.SoftDot, true, 14200);
                    break;
            }
        }

        Transform Island(WorldDefinition w, float x, float y, float s, int order, System.Random rnd)
        {
            var root = new GameObject("island").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(x, y, 0);
            root.localScale = Vector3.one * s;
            var rock = Child(root, "rock", SpriteFactory.Shaded(SpriteFactory.Shape.Triangle), w.groundB.Mul(0.7f), order);
            rock.transform.localPosition = new Vector3(0, -0.55f, 0);
            rock.transform.localRotation = Quaternion.Euler(0, 0, 180);
            rock.transform.localScale = new Vector3(1.2f, 0.9f, 1);
            var top = Child(root, "top", SpriteFactory.Shaded(SpriteFactory.Shape.Circle), w.groundA.Lerp(w.accent, 0.1f), order + 1);
            top.transform.localScale = new Vector3(1.45f, 0.35f, 1);
            // temple
            int cols = 2 + rnd.Next(0, 3);
            for (int i = 0; i < cols; i++)
            {
                var c = Child(root, "col", SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.04f), Color.white.Mul(0.93f), order + 2);
                c.transform.localPosition = new Vector3(Mathf.Lerp(-0.45f, 0.45f, cols == 1 ? 0.5f : (float)i / (cols - 1)), 0.32f, 0);
                c.transform.localScale = new Vector3(0.08f, 0.45f, 1);
            }
            var roof = Child(root, "roof", SpriteFactory.Shaded(SpriteFactory.Shape.Triangle, 0.04f), w.accent.Lerp(Color.white, 0.5f), order + 3);
            roof.transform.localPosition = new Vector3(0, 0.68f, 0);
            roof.transform.localScale = new Vector3(0.75f, 0.22f, 1);
            var glow = Child(root, "glow", SpriteFactory.Glow, w.accent.WithAlpha(0.3f), order - 1, true);
            glow.transform.localScale = Vector3.one * 2.6f;
            return root;
        }

        void Column(Vector3 pos, WorldDefinition w)
        {
            var shadow = Sprite("colShadow", SpriteFactory.Shadow, Color.white, -860);
            shadow.transform.position = pos + new Vector3(0, -0.05f, 0);
            shadow.transform.localScale = new Vector3(0.9f, 0.3f, 1);
            var col = Sprite("column", SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.04f), w.groundA.Lerp(Color.white, 0.55f), Mathf.RoundToInt(-pos.y * 100f));
            col.transform.position = pos + new Vector3(0, 0.75f, 0);
            col.transform.localScale = new Vector3(0.3f, 1.25f, 1);
            var cap = Sprite("capital", SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.05f), w.accent.Lerp(Color.white, 0.4f), Mathf.RoundToInt(-pos.y * 100f) + 1);
            cap.transform.position = pos + new Vector3(0, 1.55f, 0);
            cap.transform.localScale = new Vector3(0.42f, 0.12f, 1);
            var bas = Sprite("base", SpriteFactory.Shaded(SpriteFactory.Shape.Box, 0.05f), w.groundB.Lerp(Color.white, 0.3f), Mathf.RoundToInt(-pos.y * 100f) + 1);
            bas.transform.position = pos + new Vector3(0, 0.0f, 0);
            bas.transform.localScale = new Vector3(0.42f, 0.12f, 1);
        }

        void Brazier(Vector3 pos, Color flame)
        {
            var bowl = Sprite("brazier", SpriteFactory.Shaded(SpriteFactory.Shape.Crescent), new Color(0.55f, 0.4f, 0.25f), Mathf.RoundToInt(-pos.y * 100f));
            bowl.transform.position = pos + new Vector3(0, 0.25f, 0);
            bowl.transform.rotation = Quaternion.Euler(0, 0, -90);
            bowl.transform.localScale = new Vector3(0.28f, 0.35f, 1);
            var glow = Sprite("brazierGlow", SpriteFactory.Glow, new Color(1f, 0.6f, 0.2f, 0.6f), 13000, true);
            glow.transform.position = pos + new Vector3(0, 0.45f, 0);
            glow.transform.localScale = Vector3.one * 1.6f;
            bobbers.Add((glow.transform, glow.transform.position, 7f, 0f));
            var fireRoot = new GameObject("fire").transform;
            fireRoot.SetParent(transform, false);
            fireRoot.position = pos + new Vector3(0, 0.4f, 0);
            var ps = Fx.CreateAmbient(fireRoot, new Color(1f, 0.6f, 0.2f, 1f), new Vector2(0.15f, 0.05f), 14, 0.8f, 0.22f, -0.2f, SpriteFactory.SoftDot, true, 13001);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        }

        SpriteRenderer Sprite(string n, Sprite s, Color c, int order, bool additive = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.color = c;
            r.sortingOrder = order;
            r.sharedMaterial = additive ? Mats.Additive : Mats.Sprite;
            return r;
        }

        SpriteRenderer Child(Transform parent, string n, Sprite s, Color c, int order, bool additive = false)
        {
            var r = Sprite(n, s, c, order, additive);
            r.transform.SetParent(parent, false);
            return r;
        }

        public void ShowDeployZone(bool show)
        {
            if (deployZone == null) return;
            var c = deployZone.color;
            c.a = show ? 0.6f : 0f;
            deployZone.color = c;
        }

        void Update()
        {
            t += Time.deltaTime;
            foreach (var b in bobbers)
            {
                if (b.amp > 0) b.t.position = b.basePos + new Vector3(0, Mathf.Sin(t * b.speed + b.basePos.x) * b.amp, 0);
            }
            foreach (var d in drifters)
            {
                var p = d.t.position;
                p.x += d.speed * Time.deltaTime;
                if (p.x > d.wrap) p.x = -d.wrap;
                d.t.position = p;
            }
        }
    }

    public class CameraRig : MonoBehaviour
    {
        Vector3 basePos;
        void Start() => basePos = transform.position;
        public void ResetBase(Vector3 p) => basePos = p;
        void LateUpdate() => transform.position = basePos + Fx.ShakeOffset;
    }
}
