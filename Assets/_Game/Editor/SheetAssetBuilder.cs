using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Imports the VFX and UI animation sheets of the Hero &amp; Effects pack (preprocessed by
    /// Tools/build_hero_effects_sprites.py into Art/Fx/fx_p*.png and Art/UIAnim/ui_p*.png) and writes the two
    /// SheetLibrary assets in Resources/Sheets. "Rebuild Hero + Effects Sprites" also rebuilds the 30 heroes.
    /// </summary>
    public static class SheetAssetBuilder
    {
        [System.Serializable] class RectMeta { public int page, x, y, w, h; }
        [System.Serializable] class SheetMeta { public string key, name; public int[] frames; public float fps, frameWorld, ppu; public bool loop; }
        [System.Serializable] class Meta { public string[] atlases; public RectMeta[] rects; public SheetMeta[] sheets; }

        const string LibDir = "Assets/_Game/Resources/Sheets";

        [MenuItem("One God Army/Art/Rebuild Hero + Effects Sprites")]
        public static void BuildAll()
        {
            EnemyAssetBuilder.BuildHeroes();
            BuildSheets();
        }

        [MenuItem("One God Army/Art/Rebuild VFX + UI Sheets")]
        public static void BuildSheets()
        {
            Build("ArtSource/HeroEffects/fx_sprites.json", "Assets/_Game/Art/Fx", "fx", "FxSheets", 1024);
            Build("ArtSource/HeroEffects/ui_sprites.json", "Assets/_Game/Art/UIAnim", "ui", "UISheets", 2048);
            AssetDatabase.SaveAssets();
            PvfxBuilder.Build(); // PVFX pixel effects replace / extend the pack's VFX sheets
        }

        static void Build(string json, string dir, string prefix, string libName, int maxSize)
        {
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(json));
            AssetDatabase.Refresh();
            var sprites = new Sprite[meta.rects.Length];
            float ppu = meta.sheets.Length > 0 ? meta.sheets[0].ppu : 112.5f;
            for (int page = 0; page < meta.atlases.Length; page++)
            {
                string path = $"{dir}/{meta.atlases[page]}";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Multiple;
                ti.spritePixelsPerUnit = ppu;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.isReadable = false;
                var ts = new TextureImporterSettings();
                ti.ReadTextureSettings(ts);
                ts.spriteMeshType = SpriteMeshType.FullRect;
                ts.spriteExtrude = 1;
                ts.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(ts);
                ti.maxTextureSize = maxSize;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.crunchedCompression = true;
                ti.compressionQuality = 70;
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var ps = ti.GetPlatformTextureSettings(platform);
                    ps.overridden = true; ps.maxTextureSize = maxSize; ps.format = TextureImporterFormat.ASTC_6x6; ps.compressionQuality = 50;
                    ti.SetPlatformTextureSettings(ps);
                }
                var web = ti.GetPlatformTextureSettings("WebGL");
                web.overridden = true; web.maxTextureSize = maxSize; web.format = TextureImporterFormat.DXT5Crunched; web.compressionQuality = 70;
                ti.SetPlatformTextureSettings(web);

                var factory = new SpriteDataProviderFactories();
                factory.Init();
                var dp = factory.GetSpriteEditorDataProviderFromObject(ti);
                dp.InitSpriteEditorDataProvider();
                var old = dp.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
                var rects = new List<SpriteRect>();
                for (int i = 0; i < meta.rects.Length; i++)
                {
                    var r = meta.rects[i];
                    if (r.page != page) continue;
                    string nm = $"{prefix}_{i:000}";
                    rects.Add(new SpriteRect
                    {
                        name = nm,
                        spriteID = old.TryGetValue(nm, out var id) ? id : GUID.Generate(),
                        rect = new Rect(r.x, r.y, r.w, r.h),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                    });
                }
                dp.SetSpriteRects(rects.ToArray());
                dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                ti.SaveAndReimport();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                    sprites[int.Parse(s.name.Substring(prefix.Length + 1))] = s;
            }

            Directory.CreateDirectory(LibDir);
            string libPath = $"{LibDir}/{libName}.asset";
            var lib = AssetDatabase.LoadAssetAtPath<SheetLibrary>(libPath);
            if (lib == null) { lib = ScriptableObject.CreateInstance<SheetLibrary>(); AssetDatabase.CreateAsset(lib, libPath); }
            lib.sheets = meta.sheets.Select(m => new SheetLibrary.Sheet
            {
                key = m.key, fps = m.fps, loop = m.loop, frameWorld = m.frameWorld,
                frames = m.frames.Select(i => sprites[i]).ToArray(),
            }).ToArray();
            EditorUtility.SetDirty(lib);
            Debug.Log($"[OneGodArmy] {libName}: {lib.sheets.Length} sheets, {meta.rects.Length} unique frames on {meta.atlases.Length} page(s).");
        }
    }
}
