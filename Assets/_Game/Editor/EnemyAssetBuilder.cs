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
    /// Imports the prototype enemy pack (48 enemies, preprocessed by Tools/build_enemy_sprites.py into
    /// Assets/_Game/Art/Enemies/&lt;world&gt;/&lt;id&gt;.png + ArtSource/Enemies/enemy_sprites.json):
    /// sprite slicing with one ground pivot per enemy, mobile/WebGL compression, one shared Animator
    /// controller (Idle / Walk / Attack / Hit / Special / Death) with an AnimatorOverrideController per
    /// enemy, clips with Impact / SpecialImpact / DeathEnd events and one SpriteAnimSet per enemy in
    /// Resources/Characters/Enemies. The world definitions only get VisualSpec.animSet ids; stats, AI and
    /// spawns are untouched. "Remove Enemy Sprites" switches back to the procedural rigs (reversible).
    /// Replacing the art later = new PNGs + this menu again; gameplay code does not change.
    /// </summary>
    public static class EnemyAssetBuilder
    {
        const string ArtDir = "Assets/_Game/Art/Enemies";
        const string AnimDir = ArtDir + "/Animations";
        const string SetDir = "Assets/_Game/Resources/Characters/Enemies";
        const string PortraitDir = "Assets/_Game/Resources/Characters/Portraits";
        const string MetaJson = "ArtSource/Enemies/enemy_sprites.json";
        const string WorldsDir = "Assets/_Game/Resources/OneGodArmy/Worlds";

        [System.Serializable] class ClipMeta { public int[] frames; public float fps; public bool loop; public int impactFrame = -1; }
        [System.Serializable] class Clips { public ClipMeta idle, walk, attack, hit, death, special; }
        [System.Serializable] class RectMeta { public int page, x, y; }
        [System.Serializable]
        class EnemyMeta
        {
            public string id, name, world, type, weapon; public bool boss; public float relativeSize;
            public string[] atlases; public float[] cell, pivot, eyes, muzzle; public float pixelsPerUnit, height, shadowWidth;
            public RectMeta[] rects; public Clips clips;
        }
        [System.Serializable] class Meta { public EnemyMeta[] enemies; }

        static readonly string[] States = { "Idle", "Walk", "Attack", "Hit", "Special", "Death" };

        [MenuItem("One God Army/Art/Rebuild Enemy Sprites + Animators")]
        public static void Build()
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(MetaJson));
            Directory.CreateDirectory(AnimDir);
            Directory.CreateDirectory(SetDir);
            AssetDatabase.Refresh();
            var baseController = BuildBaseController(out var placeholders);
            var built = new HashSet<string>();
            int n = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var e in meta.enemies)
                    foreach (var a in e.atlases) PrepareImporter($"{ArtDir}/{a}", e);
            }
            finally { AssetDatabase.StopAssetEditing(); }

            foreach (var e in meta.enemies)
            {
                EditorUtility.DisplayProgressBar("Enemy sprites", e.name, n++ / (float)meta.enemies.Length);
                var sprites = SliceAtlases(e);
                BuildEnemy(e, sprites, baseController, placeholders);
                built.Add(e.id);
            }
            EditorUtility.ClearProgressBar();
            ImportPortraits();
            int linked = LinkWorlds(built, true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Enemy art built: {built.Count} enemies ({meta.enemies.Count(x => x.boss)} bosses), {linked} world entries linked.");
        }

        [MenuItem("One God Army/Art/Remove Enemy Sprites (use procedural rigs)")]
        public static void Unlink()
        {
            int n = LinkWorlds(null, false);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Enemy art unlinked from {n} world entries (procedural rigs). Imported files were kept.");
        }

        // ------------------------------------------------------------------ world links

        static int LinkWorlds(HashSet<string> built, bool link)
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:WorldDefinition", new[] { WorldsDir }))
            {
                var w = AssetDatabase.LoadAssetAtPath<WorldDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var e in w.enemies) n += Set(e.visual, e.id);
                n += Set(w.boss.visual, w.boss.displayName.ToLowerInvariant().Replace(' ', '_'));
                EditorUtility.SetDirty(w);
            }
            return n;

            int Set(VisualSpec v, string id)
            {
                if (link && !built.Contains(id)) { Debug.LogWarning($"[OneGodArmy] No enemy art for '{id}'"); return 0; }
                v.animSet = link ? "Enemies/" + id : "";
                return 1;
            }
        }

        // ------------------------------------------------------------------ textures

        static void PrepareImporter(string path, EnemyMeta e)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = e.pixelsPerUnit;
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
            ts.spriteMeshType = SpriteMeshType.FullRect; // same quad for every frame: no pivot drift
            ts.spriteExtrude = 1;
            ts.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(ts);
            // Bosses: full size on mobile, 1024 cap on WebGL (download + memory for CrazyGames).
            Compression(ti, e.boss ? 2048 : 1024, 1024);
        }

        static void Compression(TextureImporter ti, int maxSize, int webMax)
        {
            ti.maxTextureSize = maxSize;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.crunchedCompression = true;
            ti.compressionQuality = 70;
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
            web.maxTextureSize = webMax;
            web.format = TextureImporterFormat.DXT5Crunched;
            web.compressionQuality = 70;
            ti.SetPlatformTextureSettings(web);
        }

        static Sprite[] SliceAtlases(EnemyMeta e)
        {
            var cell = new Vector2(e.cell[0], e.cell[1]);
            var pivot = new Vector2(e.pivot[0], e.pivot[1]);
            var result = new Sprite[e.rects.Length];
            for (int page = 0; page < e.atlases.Length; page++)
            {
                string path = $"{ArtDir}/{e.atlases[page]}";
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                var factory = new SpriteDataProviderFactories();
                factory.Init();
                var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
                dp.InitSpriteEditorDataProvider();
                var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
                var rects = new List<SpriteRect>();
                for (int i = 0; i < e.rects.Length; i++)
                {
                    var r = e.rects[i];
                    if (r.page != page) continue;
                    string nm = $"{e.id}_{i:00}";
                    rects.Add(new SpriteRect
                    {
                        name = nm,
                        spriteID = old.TryGetValue(nm, out var id) ? id : GUID.Generate(),
                        rect = new Rect(r.x, r.y, cell.x, cell.y),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        border = Vector4.zero,
                    });
                }
                dp.SetSpriteRects(rects.ToArray());
                dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                ti.SaveAndReimport();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                {
                    int idx = int.Parse(s.name.Substring(e.id.Length + 1));
                    result[idx] = s;
                }
            }
            return result;
        }

        static void ImportPortraits()
        {
            if (!Directory.Exists(PortraitDir)) return;
            AssetDatabase.Refresh();
            foreach (var path in Directory.GetFiles(PortraitDir, "*.png"))
            {
                var p = path.Replace('\\', '/');
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(p);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                Compression(ti, 256, 256);
                ti.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ animation

        static AnimatorController BuildBaseController(out Dictionary<string, AnimationClip> placeholders)
        {
            string path = AnimDir + "/Enemy_Base.controller";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            placeholders = new Dictionary<string, AnimationClip>();
            foreach (var s in States)
            {
                var clip = new AnimationClip { name = "Base_" + s, frameRate = 60f };
                if (s == "Idle" || s == "Walk")
                {
                    var st = AnimationUtility.GetAnimationClipSettings(clip);
                    st.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, st);
                }
                AssetDatabase.AddObjectToAsset(clip, c);
                placeholders[s] = clip;
            }
            c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Special", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Death", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Reset", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            c.AddParameter(new AnimatorControllerParameter { name = "SpecialSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = c.layers[0].stateMachine;
            var st2 = new Dictionary<string, AnimatorState>();
            var pos = new Dictionary<string, Vector3> { { "Idle", new Vector3(300, 0) }, { "Walk", new Vector3(300, -160) }, { "Attack", new Vector3(600, -120) }, { "Hit", new Vector3(600, 80) }, { "Special", new Vector3(600, 240) }, { "Death", new Vector3(300, 260) } };
            foreach (var s in States)
            {
                var state = sm.AddState(s, pos[s]);
                state.motion = placeholders[s];
                state.writeDefaultValues = false;
                st2[s] = state;
            }
            st2["Attack"].speedParameterActive = true;
            st2["Attack"].speedParameter = "AttackSpeed";
            st2["Special"].speedParameterActive = true;
            st2["Special"].speedParameter = "SpecialSpeed";
            sm.defaultState = st2["Idle"];

            AnimatorStateTransition T(string from, string to)
            {
                var tr = st2[from].AddTransition(st2[to]);
                tr.hasExitTime = false;
                tr.duration = 0f; // frame animation: hard cuts, no blending / ghosting
                tr.hasFixedDuration = true;
                return tr;
            }
            void Exit(string from)
            {
                // one-shots return to the right locomotion state
                foreach (var (to, moving) in new[] { ("Walk", true), ("Idle", false) })
                {
                    var tr = st2[from].AddTransition(st2[to]);
                    tr.hasExitTime = true;
                    tr.exitTime = 1f;
                    tr.duration = 0f;
                    tr.hasFixedDuration = true;
                    tr.AddCondition(moving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Moving");
                }
            }

            var any = sm.AddAnyStateTransition(st2["Death"]); // highest priority, never re-enters itself
            any.hasExitTime = false;
            any.duration = 0f;
            any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, "Death");
            foreach (var loco in new[] { "Idle", "Walk" })
            {
                T(loco, "Special").AddCondition(AnimatorConditionMode.If, 0, "Special");
                T(loco, "Attack").AddCondition(AnimatorConditionMode.If, 0, "Attack");
                T(loco, "Hit").AddCondition(AnimatorConditionMode.If, 0, "Hit");
            }
            T("Idle", "Walk").AddCondition(AnimatorConditionMode.If, 0, "Moving");
            T("Walk", "Idle").AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");
            T("Hit", "Attack").AddCondition(AnimatorConditionMode.If, 0, "Attack");
            T("Attack", "Hit").AddCondition(AnimatorConditionMode.If, 0, "Hit"); // code only asks after the impact frame
            T("Attack", "Special").AddCondition(AnimatorConditionMode.If, 0, "Special");
            T("Hit", "Special").AddCondition(AnimatorConditionMode.If, 0, "Special");
            Exit("Attack");
            Exit("Hit");
            Exit("Special");
            T("Death", "Idle").AddCondition(AnimatorConditionMode.If, 0, "Reset");
            EditorUtility.SetDirty(c);
            return c;
        }

        static void BuildEnemy(EnemyMeta e, Sprite[] sprites, AnimatorController baseController, Dictionary<string, AnimationClip> placeholders)
        {
            string dir = $"{AnimDir}/{e.world}";
            Directory.CreateDirectory(dir);
            string ocPath = $"{dir}/{e.id}.overrideController";
            if (File.Exists(ocPath)) AssetDatabase.DeleteAsset(ocPath);
            var oc = new AnimatorOverrideController(baseController) { name = e.id };
            AssetDatabase.CreateAsset(oc, ocPath);

            var set = LoadOrCreateSet($"{SetDir}/{e.id}_AnimSet.asset");
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            SpriteAnimSet.Clip Make(string state, ClipMeta m)
            {
                if (m == null || m.frames == null || m.frames.Length == 0) return null;
                var frames = m.frames.Select(i => sprites[i]).ToArray();
                float d = 1f / Mathf.Max(1f, m.fps);
                var durations = Enumerable.Repeat(d, frames.Length).ToArray();
                var events = new List<(int, float, string)>();
                if (state == "Attack") events.Add((Mathf.Max(0, m.impactFrame), 0.35f, "Impact"));
                if (state == "Special") events.Add((Mathf.Max(0, m.impactFrame), 0.35f, "SpecialImpact"));
                if (state == "Death") events.Add((frames.Length - 1, 0.5f, "DeathEnd"));
                var clip = MakeClip($"{e.id}_{state}", frames, durations, m.loop, events);
                AssetDatabase.AddObjectToAsset(clip, oc);
                overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(placeholders[state], clip));
                return new SpriteAnimSet.Clip { name = state, frames = frames, durations = durations, loop = m.loop };
            }
            set.idle = Make("Idle", e.clips.idle);
            set.walk = Make("Walk", e.clips.walk);
            set.attack = Make("Attack", e.clips.attack);
            set.hit = Make("Hit", e.clips.hit);
            set.death = Make("Death", e.clips.death);
            set.special = e.boss ? Make("Special", e.clips.special) : null;
            // no special clip: keep the state valid with the attack clip (never triggered by code)
            if (set.special == null) overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(placeholders["Special"], overrides.First(o => o.Key == placeholders["Attack"]).Value));
            oc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(oc);

            set.controller = oc;
            set.godIdleEffects = false;
            set.referenceSize = 1f;   // VisualSpec.size (the pack's relativeSize) applies exactly once
            set.worldScale = 1f;
            set.pivot = new Vector2(e.pivot[0], e.pivot[1]);
            set.cellPixels = new Vector2(e.cell[0], e.cell[1]);
            set.pixelsPerUnit = e.pixelsPerUnit; // 512 px boss sheets use 2x PPU: same physical scale as 256 px sheets
            set.characterHeight = e.height;
            set.shadowWidth = Mathf.Clamp(e.shadowWidth, 0.45f, 1.3f);
            set.impactFrame = Mathf.Max(0, e.clips.attack.impactFrame);
            set.specialImpactFrame = e.clips.special != null && e.clips.special.impactFrame >= 0 ? e.clips.special.impactFrame : 6;
            set.muzzle = new Vector2(e.muzzle[0], e.muzzle[1]);
            set.eyesPoint = new Vector2(e.eyes[0], e.eyes[1]);
            set.breathAmount = 0f;
            set.swapFrames = new int[0];
            set.swapPoints = new Vector2[0];
            set.portraitSparks = new Vector2[0];
            set.portrait = null;
            set.portraitMask = null;
            EditorUtility.SetDirty(set);
        }

        static SpriteAnimSet LoadOrCreateSet(string path)
        {
            var set = AssetDatabase.LoadAssetAtPath<SpriteAnimSet>(path);
            if (set != null) return set;
            set = ScriptableObject.CreateInstance<SpriteAnimSet>();
            AssetDatabase.CreateAsset(set, path);
            return set;
        }

        static AnimationClip MakeClip(string name, Sprite[] frames, float[] durations, bool loop, List<(int frame, float frac, string id)> events)
        {
            var clip = new AnimationClip { name = name, frameRate = 60f }; // rendered at 60 fps, frames hold at the pack's 8-15 fps
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new List<ObjectReferenceKeyframe>();
            float t = 0f;
            var starts = new float[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                starts[i] = t;
                if (i == 0 || frames[i] != frames[i - 1]) keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[i] });
                t += durations[i];
            }
            keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[frames.Length - 1] }); // last frame shows its full time; Death holds it
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            st.stopTime = t;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            var evs = new List<AnimationEvent>();
            foreach (var e in events)
            {
                int f = Mathf.Clamp(e.frame, 0, frames.Length - 1);
                evs.Add(new AnimationEvent { time = starts[f] + durations[f] * e.frac, functionName = "OnAnimEvent", stringParameter = e.id });
            }
            AnimationUtility.SetAnimationEvents(clip, evs.ToArray());
            return clip;
        }
    }
}
