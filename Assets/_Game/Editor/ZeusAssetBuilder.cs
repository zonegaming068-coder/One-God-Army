using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Imports the Zeus asset pack output (Tools/build_zeus_sprites.py) into Unity:
    /// texture import settings (sprites, ground pivot, no mipmaps, full-rect meshes, mobile/WebGL
    /// compression), animation clips with events, the Animator controller and the runtime
    /// SpriteAnimSet. Safe to run again: sprite IDs and asset GUIDs are kept.
    /// </summary>
    public static class ZeusAssetBuilder
    {
        const string ArtDir = "Assets/_Game/Art/Characters/Zeus";
        const string AnimDir = ArtDir + "/Animations";
        const string UiDir = "Assets/_Game/Art/UI/Gods";
        const string SetPath = "Assets/_Game/Resources/Characters/Zeus_AnimSet.asset";
        const string MetaJson = "ArtSource/Zeus/zeus_sprites.json";

        [System.Serializable] class ClipMeta { public string atlas; public int count; public int cols; public float[] frameMs; public bool loop; public int impactFrame = -1; public int[] swapFrames; public float[] muzzle; }
        [System.Serializable] class Clips { public ClipMeta Idle, Attack, Hit, Death; }
        [System.Serializable] class Meta { public float[] cell; public float[] pivot; public float pixelsPerUnit; public Clips clips; }

        [MenuItem("One God Army/Art/Rebuild Zeus Sprites + Animator")]
        public static void Build()
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(MetaJson));
            var cell = new Vector2(meta.cell[0], meta.cell[1]);
            var pivot = new Vector2(meta.pivot[0], meta.pivot[1]);
            Directory.CreateDirectory(AnimDir);
            Directory.CreateDirectory(Path.GetDirectoryName(SetPath));
            AssetDatabase.Refresh();

            var idle = ImportSheet("Zeus_Idle", meta.clips.Idle, cell, pivot, meta.pixelsPerUnit);
            var attack = ImportSheet("Zeus_Attack", meta.clips.Attack, cell, pivot, meta.pixelsPerUnit);
            var hit = ImportSheet("Zeus_Hit", meta.clips.Hit, cell, pivot, meta.pixelsPerUnit);
            var death = ImportSheet("Zeus_Death", meta.clips.Death, cell, pivot, meta.pixelsPerUnit);

            var ca = meta.clips.Attack;
            var idleClip = MakeClip("Zeus_Idle", idle, new[] { 1f }, true, null);
            var attackEvents = new List<(int frame, float frac, string id)> { (ca.impactFrame, 0.35f, "Impact") };
            for (int i = 0; i < ca.swapFrames.Length; i++) attackEvents.Add((ca.swapFrames[i], 0f, "Swap" + i));
            var attackClip = MakeClip("Zeus_Attack", attack, Sec(ca.frameMs), false, attackEvents);
            var hitClip = MakeClip("Zeus_Hit", hit, Sec(meta.clips.Hit.frameMs), false, null);
            var deathClip = MakeClip("Zeus_Death", death, Sec(meta.clips.Death.frameMs), false, new List<(int, float, string)> { (death.Length - 1, 0.5f, "DeathEnd") });

            var controller = BuildController(idleClip, attackClip, hitClip, deathClip);

            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<SpriteAnimSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.controller = controller;
            set.idle = new SpriteAnimSet.Clip { name = "Idle", frames = idle, durations = new[] { 4f }, loop = true };
            set.attack = new SpriteAnimSet.Clip { name = "Attack", frames = attack, durations = Sec(ca.frameMs), loop = false };
            set.hit = new SpriteAnimSet.Clip { name = "Hit", frames = hit, durations = Sec(meta.clips.Hit.frameMs), loop = false };
            set.death = new SpriteAnimSet.Clip { name = "Death", frames = death, durations = Sec(meta.clips.Death.frameMs), loop = false };
            set.pivot = pivot;
            set.cellPixels = cell;
            set.pixelsPerUnit = meta.pixelsPerUnit;
            set.impactFrame = ca.impactFrame;
            set.swapFrames = ca.swapFrames;
            if (ca.muzzle != null && ca.muzzle.Length == 2) set.muzzle = new Vector2(ca.muzzle[0], ca.muzzle[1]);

            // Epic Fantasy selection portrait + figure mask
            set.portrait = ImportPortrait(UiDir + "/Zeus_Selection.png");
            set.portraitMask = ImportMask(UiDir + "/Zeus_Selection_Mask.png");
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Zeus art built: idle {idle.Length}, attack {attack.Length} (impact frame {ca.impactFrame} at {set.ImpactTime:0.00}s), hit {hit.Length}, death {death.Length}.");
        }

        static float[] Sec(float[] ms) => ms.Select(m => m / 1000f).ToArray();

        // ------------------------------------------------------------------ textures

        static Sprite[] ImportSheet(string name, ClipMeta m, Vector2 cell, Vector2 pivot, float ppu)
        {
            string path = $"{ArtDir}/{name}.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.isReadable = false;
            var ts = new TextureImporterSettings();
            ti.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect; // no automatic tight cropping: every frame keeps the same box
            ts.spriteExtrude = 1;
            ts.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(ts);
            Compression(ti, 2048);

            // Slice the grid with one shared ground pivot (keep sprite IDs between rebuilds).
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
            dp.InitSpriteEditorDataProvider();
            var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            int rows = Mathf.CeilToInt(m.count / (float)m.cols);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < m.count; i++)
            {
                int cx = i % m.cols, cy = i / m.cols;
                string n = $"{name}_{i:00}";
                rects.Add(new SpriteRect
                {
                    name = n,
                    spriteID = old.TryGetValue(n, out var id) ? id : GUID.Generate(),
                    rect = new Rect(cx * cell.x, (rows - 1 - cy) * cell.y, cell.x, cell.y),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot,
                    border = Vector4.zero,
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            names?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            dp.Apply();
            ti.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        }

        static void Compression(TextureImporter ti, int maxSize)
        {
            ti.maxTextureSize = maxSize;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.crunchedCompression = true; // smaller WebGL download (CrazyGames)
            ti.compressionQuality = 80;
            foreach (var platform in new[] { "Android", "iPhone" })
            {
                var ps = ti.GetPlatformTextureSettings(platform);
                ps.overridden = true;
                ps.maxTextureSize = maxSize;
                ps.format = TextureImporterFormat.ASTC_6x6;
                ps.compressionQuality = 50;
                ti.SetPlatformTextureSettings(ps);
            }
            var web = ti.GetPlatformTextureSettings("WebGL");
            web.overridden = true;
            web.maxTextureSize = maxSize;
            web.format = TextureImporterFormat.DXT5Crunched;
            web.compressionQuality = 80;
            ti.SetPlatformTextureSettings(web);
        }

        static Sprite ImportPortrait(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            var ts = new TextureImporterSettings();
            ti.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(ts);
            Compression(ti, 1024);
            var web = ti.GetPlatformTextureSettings("WebGL");
            web.format = TextureImporterFormat.DXT1Crunched; // opaque
            ti.SetPlatformTextureSettings(web);
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Texture2D ImportMask(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.SingleChannel;
            var ts = new TextureImporterSettings();
            ti.ReadTextureSettings(ts);
            ts.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            ti.SetTextureSettings(ts);
            ti.mipmapEnabled = false;
            ti.sRGBTexture = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed; // 60 KB R8, sampled for smooth warping
            ti.maxTextureSize = 256;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ clips

        static AnimationClip MakeClip(string name, Sprite[] frames, float[] durations, bool loop, List<(int frame, float frac, string id)> events)
        {
            string path = $"{AnimDir}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = 60f;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new List<ObjectReferenceKeyframe>();
            float t = 0f;
            var starts = new float[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                starts[i] = t;
                keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[i] });
                t += durations[Mathf.Min(i, durations.Length - 1)];
            }
            // closing key so the last frame is shown for its full duration (Death then holds it)
            keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[frames.Length - 1] });
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            st.stopTime = t;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            var evs = new List<AnimationEvent>();
            if (events != null)
                foreach (var e in events)
                {
                    int f = Mathf.Clamp(e.frame, 0, frames.Length - 1);
                    float d = durations[Mathf.Min(f, durations.Length - 1)];
                    evs.Add(new AnimationEvent { time = starts[f] + d * e.frac, functionName = "OnAnimEvent", stringParameter = e.id });
                }
            AnimationUtility.SetAnimationEvents(clip, evs.ToArray());
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimatorController BuildController(AnimationClip idle, AnimationClip attack, AnimationClip hit, AnimationClip death)
        {
            string path = AnimDir + "/Zeus.controller";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Death", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Reset", AnimatorControllerParameterType.Trigger);
            c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = c.layers[0].stateMachine;

            var sIdle = sm.AddState("Idle", new Vector3(300, 0));
            sIdle.motion = idle;
            var sAttack = sm.AddState("Attack", new Vector3(560, -120));
            sAttack.motion = attack;
            sAttack.speedParameterActive = true;
            sAttack.speedParameter = "AttackSpeed";
            var sHit = sm.AddState("Hit", new Vector3(560, 120));
            sHit.motion = hit;
            var sDeath = sm.AddState("Death", new Vector3(300, 260));
            sDeath.motion = death;
            sm.defaultState = sIdle;
            foreach (var s in new[] { sIdle, sAttack, sHit, sDeath }) s.writeDefaultValues = false;

            AnimatorStateTransition T(AnimatorState from, AnimatorState to, string trigger)
            {
                var tr = from.AddTransition(to);
                tr.hasExitTime = false;
                tr.duration = 0f; // frame animation: hard cut, no blending/ghosting
                tr.hasFixedDuration = true;
                tr.AddCondition(AnimatorConditionMode.If, 0, trigger);
                return tr;
            }
            void Exit(AnimatorState from)
            {
                var tr = from.AddTransition(sIdle);
                tr.hasExitTime = true;
                tr.exitTime = 1f;
                tr.duration = 0f;
                tr.hasFixedDuration = true;
            }

            // Death has top priority from any state and never re-enters itself.
            var any = sm.AddAnyStateTransition(sDeath);
            any.hasExitTime = false;
            any.duration = 0f;
            any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, "Death");
            T(sIdle, sAttack, "Attack");
            T(sHit, sAttack, "Attack");   // attacking interrupts a hit reaction
            T(sIdle, sHit, "Hit");
            T(sAttack, sHit, "Hit");      // only requested by code after the impact frame
            Exit(sAttack);
            Exit(sHit);
            T(sDeath, sIdle, "Reset");    // respawn / revive only
            EditorUtility.SetDirty(c);
            return c;
        }
    }
}
