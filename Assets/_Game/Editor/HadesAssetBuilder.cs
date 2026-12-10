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
    /// Imports the approved Hades Final Asset Pack (atlases from Tools/build_hades_sprites.py):
    /// texture settings (Sprite Multiple, alpha is transparency, no mipmaps, full-rect, mobile / WebGL
    /// compression), one clip per pack animation with the manifest FPS and events, the Hades Animator
    /// controller (+ a lightweight variant with the 30 fps idle), the runtime SpriteAnimSets, the world VFX set
    /// and the God Selection portrait. Links GodDefinition Hades to it. Zeus and other gods are not touched.
    /// Safe to run again: sprite IDs and asset GUIDs are kept.
    /// </summary>
    public static class HadesAssetBuilder
    {
        const string MetaJson = "ArtSource/HadesFinal/hades_sprites.json";
        const string ArtDir = "Assets/_Game/Art/Characters/Hades";
        const string AnimDir = ArtDir + "/Animations";
        const string VfxDir = "Assets/_Game/Art/Fx/Hades";
        const string SetPath = "Assets/_Game/Resources/Characters/Hades_AnimSet.asset";
        const string LiteSetPath = "Assets/_Game/Resources/Characters/Hades_Lite_AnimSet.asset";
        const string SelectionPath = "Assets/_Game/Resources/Characters/Hades_Selection.asset";
        const string VfxSetPath = "Assets/_Game/Resources/Sheets/HadesVfx.asset";
        const string GodAsset = "Assets/_Game/Resources/OneGodArmy/Gods/Hades.asset";
        const float SourcePpu = 128f; // one 384 px source cell = 3 world units (Zeus scale)

        [System.Serializable] class Frame { public string page; public int x, y, w, h, uy; }
        [System.Serializable] class Events { public int cast = -1, spawn_cast = -1, heal = -1, ready = -1, impact = -1, swap_hidden = -1; }
        [System.Serializable] class ClipMeta { public Frame[] frames; public float fps; public bool loop; public int[] cell; public float[] pivot; public Events events; public float scale; public float[] sourceCrop; }
        [System.Serializable] class GodClips { public ClipMeta Idle, Walk, Attack, Hit, Death, Victory, Summon, Ultimate, SpecialAttack, Revive; }
        [System.Serializable] class VfxClips { public ClipMeta SoulDrainProjectile, SpectralHandsRise, SpectralHandsSlam, MinionSkeletonSpawn, MinionFogReveal; }
        [System.Serializable] class Selection { public string portrait, video; public int fps, frames; }
        [System.Serializable] class Meta { public GodClips god; public VfxClips vfx; public Selection selection; }

        // the pack's events (zero-based): Attack cast 6, Summon spawn_cast 7, Ultimate cast 8, SpecialAttack cast 6, Revive heal 7
        [MenuItem("One God Army/Art/Rebuild Hades Sprites + Animator")]
        public static void Build()
        {
            var json = File.ReadAllText(MetaJson).Replace("\"events\": {}", "\"events\": {\"cast\": -1}");
            var meta = JsonUtility.FromJson<Meta>(json);
            Directory.CreateDirectory(AnimDir);
            Directory.CreateDirectory(Path.GetDirectoryName(VfxSetPath));
            AssetDatabase.Refresh();

            var g = meta.god;
            var godClips = new Dictionary<string, ClipMeta>
            {
                { "Idle", g.Idle }, { "Walk", g.Walk }, { "Attack", g.Attack }, { "Hit", g.Hit }, { "Death", g.Death }, { "Victory", g.Victory },
                { "Summon", g.Summon }, { "Ultimate", g.Ultimate }, { "SpecialAttack", g.SpecialAttack }, { "Revive", g.Revive },
            };
            var sprites = SlicePages(ArtDir, godClips, "Hades");
            var v = meta.vfx;
            var vfxClips = new Dictionary<string, ClipMeta>
            {
                { "SoulDrainProjectile", v.SoulDrainProjectile }, { "SpectralHandsRise", v.SpectralHandsRise }, { "SpectralHandsSlam", v.SpectralHandsSlam },
                { "MinionSkeletonSpawn", v.MinionSkeletonSpawn }, { "MinionFogReveal", v.MinionFogReveal },
            };
            var vfxSprites = SlicePages(VfxDir, vfxClips, "HadesVfx");

            // ---------------------------------------------------------------- clips
            SpriteAnimSet.Clip RC(string name, int stride = 1)
            {
                var m = godClips[name];
                var fr = sprites[name].Where((s, i) => i % stride == 0).ToArray();
                float d = stride / Mathf.Max(1f, m.fps);
                return new SpriteAnimSet.Clip { name = name, frames = fr, durations = Enumerable.Repeat(d, fr.Length).ToArray(), loop = m.loop };
            }
            var idle = RC("Idle"); var idleLite = RC("Idle", 2); idleLite.name = "IdleLite";
            var walk = RC("Walk"); var attack = RC("Attack"); var hit = RC("Hit"); var death = RC("Death"); var victory = RC("Victory");
            var summon = RC("Summon"); var ultimate = RC("Ultimate"); var special = RC("SpecialAttack"); var revive = RC("Revive");
            int Ev(int e, int fallback) => e >= 0 ? e : fallback;
            int castAttack = Ev(g.Attack.events.cast, 6), castSummon = Ev(g.Summon.events.spawn_cast, 7), castUlt = Ev(g.Ultimate.events.cast, 8);
            int castSpecial = Ev(g.SpecialAttack.events.cast, 6), healRevive = Ev(g.Revive.events.heal, 7);

            var aIdle = MakeClip("Hades_Idle", idle, true, null);
            var aIdleLite = MakeClip("Hades_IdleLite", idleLite, true, null);
            var aWalk = MakeClip("Hades_Walk", walk, true, null);
            var aAttack = MakeClip("Hades_Attack", attack, false, new[] { (castAttack, "Impact") });
            var aHit = MakeClip("Hades_Hit", hit, false, null);
            var aDeath = MakeClip("Hades_Death", death, false, new[] { (death.frames.Length - 1, "DeathEnd") });
            var mech = new Dictionary<string, AnimationClip>
            {
                { "special", MakeClip("Hades_SpecialAttack", special, false, new[] { (castSpecial, "SpecialImpact") }) },
                { "summon", MakeClip("Hades_Summon", summon, false, new[] { (castSummon, "SpecialImpact") }) },
                { "ultimate", MakeClip("Hades_Ultimate", ultimate, false, new[] { (castUlt, "SpecialImpact") }) },
                { "revive", MakeClip("Hades_Revive", revive, false, new[] { (healRevive, "SpecialImpact") }) },
                { "victory", MakeClip("Hades_Victory", victory, false, null) },
            };
            var full = BuildController(AnimDir + "/Hades.controller", aIdle, aWalk, aAttack, aHit, aDeath, mech);
            var lite = BuildController(AnimDir + "/Hades_Lite.controller", aIdleLite, aWalk, aAttack, aHit, aDeath, mech);

            // ---------------------------------------------------------------- anim sets
            var mechClips = new[]
            {
                new SpriteAnimSet.MechanicClip { mechanic = "special", clip = special, impactFrame = castSpecial },
                new SpriteAnimSet.MechanicClip { mechanic = "summon", clip = summon, impactFrame = castSummon },
                new SpriteAnimSet.MechanicClip { mechanic = "ultimate", clip = ultimate, impactFrame = castUlt },
                new SpriteAnimSet.MechanicClip { mechanic = "revive", clip = revive, impactFrame = healRevive },
                new SpriteAnimSet.MechanicClip { mechanic = "victory", clip = victory, impactFrame = 0 },
            };
            var ic = g.Idle.sourceCrop; // x0, y0, w, h in 384 px source space (top-down)
            Vector2 Cell(float sx, float sy) => new Vector2((sx - ic[0]) / ic[2], (ic[1] + ic[3] - sy) / ic[3]);
            void Fill(SpriteAnimSet set, RuntimeAnimatorController ctrl, SpriteAnimSet.Clip idleClip)
            {
                set.controller = ctrl;
                set.idle = idleClip; set.walk = walk; set.attack = attack; set.hit = hit; set.death = death;
                set.special = null; set.spawn = null; set.ability = null; set.entrance = null; set.enrage = null;
                set.mechanicSpecials = mechClips;
                set.godIdleEffects = false;
                set.holdDeathFrame = true;
                set.referenceSize = 1.6f;   // GodDefinition visual.size
                set.worldScale = 1f;
                set.pivot = new Vector2(g.Idle.pivot[0], g.Idle.pivot[1]);
                set.cellPixels = new Vector2(g.Idle.cell[0], g.Idle.cell[1]);
                set.pixelsPerUnit = SourcePpu * g.Idle.scale;
                set.characterHeight = 2.2f;  // ~283 source px body
                set.shadowWidth = 1.3f;
                set.impactFrame = castAttack;
                set.specialImpactFrame = castSpecial;
                set.muzzle = Cell(242f, 216f);     // extended hand / soul orb on the cast frame
                set.eyesPoint = Cell(198f, 136f);
                set.swapFrames = new int[0];
                set.swapPoints = new Vector2[0];
                set.breathAmount = 0f;
                set.portrait = null;
                set.portraitMask = null;
                set.portraitSparks = new Vector2[0];
                EditorUtility.SetDirty(set);
            }
            Fill(LoadOrCreate<SpriteAnimSet>(SetPath), full, idle);
            Fill(LoadOrCreate<SpriteAnimSet>(LiteSetPath), lite, idleLite);

            // ---------------------------------------------------------------- VFX
            SpriteAnimSet.Clip VC(string name)
            {
                var m = vfxClips[name];
                var fr = vfxSprites[name];
                return new SpriteAnimSet.Clip { name = name, frames = fr, durations = Enumerable.Repeat(1f / Mathf.Max(1f, m.fps), fr.Length).ToArray(), loop = false };
            }
            var vs = LoadOrCreate<HadesVfxSet>(VfxSetPath);
            vs.soulDrain = VC("SoulDrainProjectile");
            vs.handsRise = VC("SpectralHandsRise");
            vs.handsSlam = VC("SpectralHandsSlam");
            vs.skeletonSpawn = VC("MinionSkeletonSpawn");
            vs.fogReveal = VC("MinionFogReveal");
            vs.handsReadyFrame = Ev(v.SpectralHandsRise.events.ready, 7);
            vs.slamImpactFrame = Ev(v.SpectralHandsSlam.events.impact, 4);
            vs.swapHiddenFrame = Ev(v.MinionSkeletonSpawn.events.swap_hidden, 19);
            vs.unitsPerSourcePixel = 1f / SourcePpu;
            EditorUtility.SetDirty(vs);

            // ---------------------------------------------------------------- selection portrait
            var sel = LoadOrCreate<GodSelectionArt>(SelectionPath);
            sel.portrait = ImportPortrait(meta.selection.portrait);
            sel.videoFile = meta.selection.video;
            sel.videoSize = new Vector2(1086, 1448);
            sel.focusFromTop = 0.4f;
            EditorUtility.SetDirty(sel);

            // ---------------------------------------------------------------- link the god
            var god = AssetDatabase.LoadAssetAtPath<GodDefinition>(GodAsset);
            if (god != null)
            {
                god.visual.animSet = "Hades";
                EditorUtility.SetDirty(god);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] Hades art built: idle {idle.frames.Length} @60fps (lite {idleLite.frames.Length} @30fps), walk {walk.frames.Length}, attack {attack.frames.Length}, hit {hit.frames.Length}, death {death.frames.Length}, victory {victory.frames.Length}, summon {summon.frames.Length}, ultimate {ultimate.frames.Length}, special {special.frames.Length}, revive {revive.frames.Length}; VFX {vfxClips.Count} clips; god linked: {god != null}.");
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        // ------------------------------------------------------------------ textures

        static Dictionary<string, Sprite[]> SlicePages(string dir, Dictionary<string, ClipMeta> clips, string prefix)
        {
            var pages = clips.Values.SelectMany(c => c.frames.Select(f => f.page)).Distinct().ToList();
            var result = clips.ToDictionary(kv => kv.Key, kv => new Sprite[kv.Value.frames.Length]);
            foreach (var page in pages)
            {
                string path = $"{dir}/{page}.png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Multiple;
                var anyClip = clips.Values.First(c => c.frames.Any(f => f.page == page));
                ti.spritePixelsPerUnit = SourcePpu * anyClip.scale;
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
                ts.spriteMeshType = SpriteMeshType.FullRect; // no tight per-frame cropping: every frame keeps its clip box
                ts.spriteExtrude = 1;
                ts.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(ts);
                Compression(ti, 2048);

                var factory = new SpriteDataProviderFactories();
                factory.Init();
                var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
                dp.InitSpriteEditorDataProvider();
                var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
                var rects = new List<SpriteRect>();
                foreach (var kv in clips)
                    for (int i = 0; i < kv.Value.frames.Length; i++)
                    {
                        var f = kv.Value.frames[i];
                        if (f.page != page) continue;
                        string n = $"{prefix}_{kv.Key}_{i:000}";
                        rects.Add(new SpriteRect
                        {
                            name = n,
                            spriteID = old.TryGetValue(n, out var id) ? id : GUID.Generate(),
                            rect = new Rect(f.x, f.uy, f.w, f.h),
                            alignment = SpriteAlignment.Custom,
                            pivot = new Vector2(kv.Value.pivot[0], kv.Value.pivot[1]), // the clip's shared pivot = pack ground pivot
                            border = Vector4.zero,
                        });
                    }
                dp.SetSpriteRects(rects.ToArray());
                dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                ti.SaveAndReimport();

                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                {
                    // name: prefix_Clip_000
                    int us = s.name.LastIndexOf('_');
                    string clip = s.name.Substring(prefix.Length + 1, us - prefix.Length - 1);
                    if (result.TryGetValue(clip, out var arr) && int.TryParse(s.name.Substring(us + 1), out int idx) && idx < arr.Length) arr[idx] = s;
                }
            }
            foreach (var kv in result)
                if (kv.Value.Any(s => s == null)) Debug.LogError($"[OneGodArmy] Hades: missing sprites in {kv.Key}");
            return result;
        }

        static void Compression(TextureImporter ti, int maxSize)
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
            web.maxTextureSize = maxSize;
            web.format = TextureImporterFormat.DXT5Crunched;
            web.compressionQuality = 70;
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

        // ------------------------------------------------------------------ clips + controller

        static AnimationClip MakeClip(string name, SpriteAnimSet.Clip c, bool loop, (int frame, string id)[] events)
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
            var starts = new float[c.frames.Length];
            for (int i = 0; i < c.frames.Length; i++)
            {
                starts[i] = t;
                keys.Add(new ObjectReferenceKeyframe { time = t, value = c.frames[i] });
                t += c.durations[Mathf.Min(i, c.durations.Length - 1)];
            }
            // closing key: the last frame shows for its full duration (Death / Victory then hold it)
            keys.Add(new ObjectReferenceKeyframe { time = t, value = c.frames[c.frames.Length - 1] });
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            st.stopTime = t;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            var evs = new List<AnimationEvent>();
            if (events != null)
                foreach (var e in events)
                {
                    int f = Mathf.Clamp(e.frame, 0, c.frames.Length - 1);
                    float d = c.durations[Mathf.Min(f, c.durations.Length - 1)];
                    float frac = e.id == "DeathEnd" ? 0.5f : 0.35f;
                    evs.Add(new AnimationEvent { time = starts[f] + d * frac, functionName = "OnAnimEvent", stringParameter = e.id });
                }
            AnimationUtility.SetAnimationEvents(clip, evs.ToArray());
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// States named like the shared character controller so SpriteRigAnimator drives it unchanged:
        /// Idle / Walk loops, Attack / Hit return to locomotion, Death holds (Any State, never re-enters),
        /// Mech_special / summon / ultimate / revive are one-shot casts back to Idle, Mech_victory holds.
        /// All transitions are hard cuts (duration 0): no blending / ghosting between frames.
        /// </summary>
        static AnimatorController BuildController(string path, AnimationClip idle, AnimationClip walk, AnimationClip attack, AnimationClip hit, AnimationClip death, Dictionary<string, AnimationClip> mech)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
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
            AnimatorState S(string n, Motion m, Vector3 p)
            {
                var s = sm.AddState(n, p);
                s.motion = m;
                s.writeDefaultValues = false;
                return s;
            }
            var sIdle = S("Idle", idle, new Vector3(300, 0));
            var sWalk = S("Walk", walk, new Vector3(300, -160));
            var sAttack = S("Attack", attack, new Vector3(600, -120));
            sAttack.speedParameterActive = true; sAttack.speedParameter = "AttackSpeed";
            var sHit = S("Hit", hit, new Vector3(600, 80));
            var sDeath = S("Death", death, new Vector3(300, 260));
            sm.defaultState = sIdle;
            var mechStates = new Dictionary<string, AnimatorState>();
            int k = 0;
            foreach (var kv in mech)
            {
                var s = S("Mech_" + kv.Key, kv.Value, new Vector3(0, -240 + 90 * k++));
                s.speedParameterActive = true; s.speedParameter = "OneShotSpeed";
                mechStates[kv.Key] = s;
            }

            AnimatorStateTransition T(AnimatorState from, AnimatorState to)
            {
                var tr = from.AddTransition(to);
                tr.hasExitTime = false;
                tr.duration = 0f;
                tr.hasFixedDuration = true;
                return tr;
            }
            void Exit(AnimatorState from)
            {
                foreach (var (to, moving) in new[] { (sWalk, true), (sIdle, false) })
                {
                    var tr = from.AddTransition(to);
                    tr.hasExitTime = true;
                    tr.exitTime = 1f;
                    tr.duration = 0f;
                    tr.hasFixedDuration = true;
                    tr.AddCondition(moving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Moving");
                }
            }
            var any = sm.AddAnyStateTransition(sDeath);
            any.hasExitTime = false;
            any.duration = 0f;
            any.canTransitionToSelf = false;
            any.AddCondition(AnimatorConditionMode.If, 0, "Death");
            foreach (var loco in new[] { sIdle, sWalk })
            {
                T(loco, sAttack).AddCondition(AnimatorConditionMode.If, 0, "Attack");
                T(loco, sHit).AddCondition(AnimatorConditionMode.If, 0, "Hit");
            }
            T(sIdle, sWalk).AddCondition(AnimatorConditionMode.If, 0, "Moving");
            T(sWalk, sIdle).AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");
            T(sHit, sAttack).AddCondition(AnimatorConditionMode.If, 0, "Attack");
            T(sAttack, sHit).AddCondition(AnimatorConditionMode.If, 0, "Hit");
            Exit(sAttack);
            Exit(sHit);
            foreach (var kv in mechStates)
            {
                if (kv.Key == "victory") continue; // holds the victory pose
                Exit(kv.Value);
            }
            T(sDeath, sIdle).AddCondition(AnimatorConditionMode.If, 0, "Reset"); // only a real revive / respawn
            EditorUtility.SetDirty(c);
            return c;
        }
    }
}
