using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// Bakes the painted premium icons (currencies, every chest's body and lid, all gear designs) to PNGs in
    /// Resources/PremiumIcons, so the game loads them instead of painting each one at run time (~0.3 s apiece).
    /// Re-run after changing a design in PremiumIcons.*.cs.
    /// </summary>
    public static class PremiumIconBaker
    {
        const string Dir = "Assets/_Game/Resources/PremiumIcons/";

        [MenuItem("One God Army/Art/Bake Premium Icons")]
        public static string Bake()
        {
            Directory.CreateDirectory(Dir);
            PremiumIcons.Baking = true;
            BlessingIcons.KeepReadable = true;
            typeof(PremiumIcons).GetMethod("ResetCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
            var sprites = new List<Sprite>();
            try
            {
                foreach (Currency c in System.Enum.GetValues(typeof(Currency)))
                {
                    var s = PremiumIcons.Currency(c);
                    if (s != null) sprites.Add(s);
                }
                foreach (var c in GameDatabase.Instance.chests)
                {
                    var pr = PremiumIcons.Chest(c.color, c.accent, c.id >= ChestId.Mythic && c.id <= ChestId.God);
                    sprites.Add(pr.body); sprites.Add(pr.lid);
                }
                foreach (var k in GearChests.Kinds)
                {
                    var pr = PremiumIcons.Chest(k.wood, k.trim, false);
                    sprites.Add(pr.body); sprites.Add(pr.lid);
                }
                for (int s = 0; s < 6; s++)
                    for (int d = 0; d < 3; d++)
                        sprites.Add(PremiumIcons.Gear((GearSlot)s, d));
                foreach (var s in sprites)
                    File.WriteAllBytes(Dir + s.texture.name + ".png", s.texture.EncodeToPNG());
            }
            finally
            {
                PremiumIcons.Baking = false;
                BlessingIcons.KeepReadable = false;
                typeof(PremiumIcons).GetMethod("ResetCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
            }
            AssetDatabase.Refresh();
            foreach (var s in sprites)
            {
                var path = Dir + s.texture.name + ".png";
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti == null) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePivot = new Vector2(0.5f, 0.5f);
                ti.spritePixelsPerUnit = 100;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = true;
                ti.filterMode = FilterMode.Trilinear;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                var web = ti.GetPlatformTextureSettings("WebGL");
                web.overridden = true; web.maxTextureSize = 256; web.format = TextureImporterFormat.DXT5; ti.SetPlatformTextureSettings(web);
                ti.SaveAndReimport();
            }
            return sprites.Count + " icons baked";
        }
    }
}
