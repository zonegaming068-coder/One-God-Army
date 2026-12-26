using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Imports the PVFX Foundry pixel effects (CC0; packed by Tools/build_pvfx.py into Art/Fx/pvfx_p*.png) and
    /// puts them into Resources/Sheets/FxSheets: a PVFX sheet replaces the Hero &amp; Effects sheet with the same key
    /// (or adds a new key) and is flagged fullColor. "Rebuild VFX + UI Sheets" re-applies this at its end.
    /// </summary>
    public static class PvfxBuilder
    {
        [System.Serializable] class RectMeta { public int page, x, y, w, h; public float px, py; }
        [System.Serializable] class SheetMeta { public string key, name; public int[] frames; public float fps, frameWorld, ppu; public bool loop; }
        [System.Serializable] class Meta { public string[] atlases; public RectMeta[] rects; public SheetMeta[] sheets; }

        const string Json = "ArtSource/PVFX/pvfx_sprites.json";
        const string Dir = "Assets/_Game/Art/Fx";
        const string LibPath = "Assets/_Game/Resources/Sheets/FxSheets.asset";

        [MenuItem("One God Army/Art/Rebuild PVFX Sheets")]
        public static void Build()
        {
            if (!File.Exists(Json)) return;
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(Json));
            AssetDatabase.Refresh();
            var sprites = new Sprite[meta.rects.Length];
            float ppu = meta.sheets.Length > 0 ? meta.sheets[0].ppu : 100f;
            for (int page = 0; page < meta.atlases.Length; page++)
            {
                string path = $"{Dir}/{meta.atlases[page]}";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Multiple;
                ti.spritePixelsPerUnit = ppu;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Point; // pixel art stays crisp when scaled up
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.isReadable = false;
                var ts = new TextureImporterSettings();
                ti.ReadTextureSettings(ts);
                ts.spriteMeshType = SpriteMeshType.FullRect;
                ts.spriteExtrude = 0;
                ts.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(ts);
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.crunchedCompression = true;
                ti.compressionQuality = 90;
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var ps = ti.GetPlatformTextureSettings(platform);
                    ps.overridden = true; ps.maxTextureSize = 2048; ps.format = TextureImporterFormat.ASTC_4x4; ps.compressionQuality = 50;
                    ti.SetPlatformTextureSettings(ps);
                }
                var web = ti.GetPlatformTextureSettings("WebGL");
                web.overridden = true; web.maxTextureSize = 2048; web.format = TextureImporterFormat.DXT5Crunched; web.compressionQuality = 90;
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
                    string nm = $"pvfx_{i:000}";
                    rects.Add(new SpriteRect
                    {
                        name = nm,
                        spriteID = old.TryGetValue(nm, out var id) ? id : GUID.Generate(),
                        rect = new Rect(r.x, r.y, r.w, r.h),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(r.px, r.py),
                    });
                }
                dp.SetSpriteRects(rects.ToArray());
                dp.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
                dp.Apply();
                ti.SaveAndReimport();
                foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                    sprites[int.Parse(s.name.Substring(5))] = s;
            }

            var lib = AssetDatabase.LoadAssetAtPath<SheetLibrary>(LibPath);
            if (lib == null) { Debug.LogError("[OneGodArmy] FxSheets missing: run Rebuild VFX + UI Sheets first."); return; }
            var list = (lib.sheets ?? new SheetLibrary.Sheet[0]).ToList();
            foreach (var m in meta.sheets)
            {
                var s = new SheetLibrary.Sheet { key = m.key, fps = m.fps, loop = m.loop, frameWorld = m.frameWorld, fullColor = true, frames = m.frames.Select(i => sprites[i]).ToArray() };
                int at = list.FindIndex(x => x != null && x.key == m.key);
                if (at >= 0) list[at] = s; else list.Add(s);
            }
            lib.sheets = list.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[OneGodArmy] PVFX: {meta.sheets.Length} sheets ({meta.rects.Length} frames) in FxSheets.");
        }
    }
}
