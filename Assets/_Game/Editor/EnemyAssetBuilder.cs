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
        [System.Serializable]
        class Clips
        {
            public ClipMeta idle, walk, attack, hit, death, special, spawn, ability, entrance, enrage;
            public ClipMeta special_ground_slam, special_summon, special_charge, special_volley, special_regeneration, special_time_stop;
            public ClipMeta Mech(string m) => m switch
            {
                "ground_slam" => special_ground_slam, "summon" => special_summon, "charge" => special_charge,
                "volley" => special_volley, "regeneration" => special_regeneration, "time_stop" => special_time_stop, _ => null
            };
        }
        [System.Serializable] class RectMeta { public int page, x, y; }
        [System.Serializable]
        class EnemyMeta
        {
            public string id, name, world, type, weapon; public bool boss; public float relativeSize;
            public string[] atlases; public float[] cell, pivot, eyes, muzzle; public float pixelsPerUnit, height, shadowWidth;
            public RectMeta[] rects; public Clips clips;
        }
        [System.Serializable] class Meta { public EnemyMeta[] enemies; }

        public static readonly string[] Mechanics = { "ground_slam", "summon", "charge", "volley", "regeneration", "time_stop" };
        // Spawn / Ability / Entrance / Enrage / Mech_* are one-shots started with Animator.Play (no trigger soup);
        // states a character has no clip for are never played (SpriteAnimSet.Has* guards) and fall back to Idle.
        static readonly string[] States = new[] { "Idle", "Walk", "Attack", "Hit", "Special", "Death", "Spawn", "Ability", "Entrance", "Enrage" }
            .Concat(Mechanics.Select(m => "Mech_" + m)).ToArray();
        const string BaseControllerPath = "Assets/_Game/Art/Characters/Character_Base.controller";

        // Hero & Effects pack (Tools/build_hero_effects_sprites.py)
        const string HeroArtDir = "Assets/_Game/Art/Heroes";
        const string HeroAnimDir = HeroArtDir + "/Animations";
        const string HeroSetDir = "Assets/_Game/Resources/Characters/Heroes";
        const string HeroJson = "ArtSource/HeroEffects/hero_sprites.json";
        const string HeroesDir = "Assets/_Game/Resources/OneGodArmy/Heroes";

        [MenuItem("One God Army/Art/Rebuild Enemy Sprites + Animators")]
        public static void Build()
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(MetaJson));
            var baseController = BuildBaseController(out var placeholders);
            var built = BuildAll(meta, ArtDir, AnimDir, SetDir, false, baseController, placeholders);
            if (File.Exists(AnimDir + "/Enemy_Base.controller")) AssetDatabase.DeleteAsset(AnimDir + "/Enemy_Base.controller"); // superseded by Character_Base
            ImportPortraits();
            int linked = LinkWorlds(built, true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Enemy art built: {built.Count} enemies ({meta.enemies.Count(x => x.boss)} bosses), {linked} world entries linked.");
        }

        /// <summary>Heroes of Zeus, Hades and Poseidon (30). Gods keep their own art; future gods are not touched.</summary>
        [MenuItem("One God Army/Art/Rebuild Hero Sprites + Animators")]
        public static void BuildHeroes()
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(HeroJson));
            var baseController = AssetDatabase.LoadAssetAtPath<AnimatorController>(BaseControllerPath);
            Dictionary<string, AnimationClip> placeholders;
            if (baseController == null || baseController.layers[0].stateMachine.states.Length != States.Length) baseController = BuildBaseController(out placeholders);
            else placeholders = baseController.layers[0].stateMachine.states.ToDictionary(s => s.state.name, s => (AnimationClip)s.state.motion);
            var built = BuildAll(meta, HeroArtDir, HeroAnimDir, HeroSetDir, true, baseController, placeholders);
            ImportPortraits();
            int linked = LinkHeroes(built, true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Hero art built: {built.Count} heroes, {linked} hero definitions linked.");
        }

        [MenuItem("One God Army/Art/Remove Hero Sprites (use procedural rigs)")]
        public static void UnlinkHeroes()
        {
            int n = LinkHeroes(null, false);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Hero art unlinked from {n} heroes (procedural rigs). Imported files were kept.");
        }

        static HashSet<string> BuildAll(Meta meta, string artDir, string animDir, string setDir, bool heroes, AnimatorController baseController, Dictionary<string, AnimationClip> placeholders)
        {
            Directory.CreateDirectory(animDir);
            Directory.CreateDirectory(setDir);
            AssetDatabase.Refresh();
            var built = new HashSet<string>();
            int n = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var e in meta.enemies)
                    foreach (var a in e.atlases) PrepareImporter($"{artDir}/{a}", e);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            try
            {
                foreach (var e in meta.enemies)
                {
                    EditorUtility.DisplayProgressBar(heroes ? "Hero sprites" : "Enemy sprites", e.name, n++ / (float)meta.enemies.Length);
                    var sprites = SliceAtlases(e, artDir);
                    BuildEnemy(e, sprites, baseController, placeholders, animDir, setDir, heroes);
                    built.Add(e.id);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            return built;
        }

        static int LinkHeroes(HashSet<string> built, bool link)
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:HeroDefinition", new[] { HeroesDir }))
            {
                var h = AssetDatabase.LoadAssetAtPath<HeroDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (h == null) continue;
                if (link && !built.Contains(h.id)) continue; // future gods' heroes: no art, stay as they are
                if (!link && !(h.visual.animSet ?? "").StartsWith("Heroes/")) continue;
                h.visual.animSet = link ? "Heroes/" + h.id : "";
                EditorUtility.SetDirty(h);
                n++;
            }
            return n;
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

        static Sprite[] SliceAtlases(EnemyMeta e, string artDir)
        {
            var cell = new Vector2(e.cell[0], e.cell[1]);
            var pivot = new Vector2(e.pivot[0], e.pivot[1]);
            var result = new Sprite[e.rects.Length];
            for (int page = 0; page < e.atlases.Length; page++)
            {
                string path = $"{artDir}/{e.atlases[page]}";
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
            string path = BaseControllerPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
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
            c.AddParameter(new AnimatorControllerParameter { name = "OneShotSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = c.layers[0].stateMachine;
            var st2 = new Dictionary<string, AnimatorState>();
            var pos = new Dictionary<string, Vector3> { { "Idle", new Vector3(300, 0) }, { "Walk", new Vector3(300, -160) }, { "Attack", new Vector3(600, -120) }, { "Hit", new Vector3(600, 80) }, { "Special", new Vector3(600, 240) }, { "Death", new Vector3(300, 260) } };
            for (int i = 0; i < States.Length; i++) if (!pos.ContainsKey(States[i])) pos[States[i]] = new Vector3(0, -240 + 70 * i);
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
            // Ability shares the attack fitting (it is the hero's attack on proc swings)
            st2["Ability"].speedParameterActive = true;
            st2["Ability"].speedParameter = "AttackSpeed";
            foreach (var s in States.Where(x => x == "Spawn" || x == "Entrance" || x == "Enrage" || x.StartsWith("Mech_")))
            {
                st2[s].speedParameterActive = true;
                st2[s].speedParameter = "OneShotSpeed";
            }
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
            foreach (var s in States.Where(x => x == "Spawn" || x == "Ability" || x == "Entrance" || x == "Enrage" || x.StartsWith("Mech_")))
            {
                Exit(s);
                T(s, "Hit").AddCondition(AnimatorConditionMode.If, 0, "Hit"); // code only asks when allowed
            }
            T("Death", "Idle").AddCondition(AnimatorConditionMode.If, 0, "Reset");
            EditorUtility.SetDirty(c);
            return c;
        }

        static void BuildEnemy(EnemyMeta e, Sprite[] sprites, AnimatorController baseController, Dictionary<string, AnimationClip> placeholders, string animDir, string setDir, bool hero)
        {
            string dir = $"{animDir}/{e.world}";
            Directory.CreateDirectory(dir);
            string ocPath = $"{dir}/{e.id}.overrideController";
            if (File.Exists(ocPath)) AssetDatabase.DeleteAsset(ocPath);
            var oc = new AnimatorOverrideController(baseController) { name = e.id };
            AssetDatabase.CreateAsset(oc, ocPath);

            var set = LoadOrCreateSet($"{setDir}/{e.id}_AnimSet.asset");
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            SpriteAnimSet.Clip Make(string state, ClipMeta m)
            {
                if (m == null || m.frames == null || m.frames.Length == 0) return null;
                var frames = m.frames.Select(i => sprites[i]).ToArray();
                float d = 1f / Mathf.Max(1f, m.fps);
                var durations = Enumerable.Repeat(d, frames.Length).ToArray();
                var events = new List<(int, float, string)>();
                if (state == "Attack") events.Add((Mathf.Max(0, m.impactFrame), 0.35f, "Impact"));
                if (state == "Ability") events.Add((Mathf.Max(0, m.impactFrame), 0.35f, "Impact")); // ability swing resolves like an attack
                if (state == "Special" || state.StartsWith("Mech_")) events.Add((Mathf.Max(0, m.impactFrame), 0.35f, "SpecialImpact"));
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
            set.spawn = Make("Spawn", e.clips.spawn);
            set.ability = Make("Ability", e.clips.ability);
            set.entrance = e.boss ? Make("Entrance", e.clips.entrance) : null;
            set.enrage = e.boss ? Make("Enrage", e.clips.enrage) : null;
            var mech = new List<SpriteAnimSet.MechanicClip>();
            if (e.boss)
                foreach (var m in Mechanics)
                {
                    var cm = e.clips.Mech(m);
                    var clip = Make("Mech_" + m, cm);
                    if (clip != null) mech.Add(new SpriteAnimSet.MechanicClip { mechanic = m, clip = clip, impactFrame = Mathf.Max(0, cm.impactFrame) });
                }
            set.mechanicSpecials = mech.ToArray();
            set.abilityImpactFrame = e.clips.ability != null && e.clips.ability.impactFrame >= 0 ? e.clips.ability.impactFrame : 6;
            // states without a clip keep a valid motion (never played: code checks the set first)
            var idleClip = overrides.First(o => o.Key == placeholders["Idle"]).Value;
            foreach (var s in States)
                if (!overrides.Any(o => o.Key == placeholders[s]))
                    overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(placeholders[s], s == "Special" ? overrides.First(o => o.Key == placeholders["Attack"]).Value : idleClip));
            oc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(oc);

            set.controller = oc;
            set.godIdleEffects = false;
            // VisualSpec.size applies exactly once (enemies: the pack relativeSize; heroes: their existing size).
            set.referenceSize = 1f;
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
