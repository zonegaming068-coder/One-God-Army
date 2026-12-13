using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGodArmy.EditorTools
{
    /// <summary>Editor helpers: write the default content as editable ScriptableObject assets and set up the main scene.</summary>
    public static class OneGodArmySetup
    {
        const string ContentRoot = "Assets/_Game/Resources/OneGodArmy";
        const string ScenePath = "Assets/_Game/Scenes/Main.unity";

        [MenuItem("One God Army/Regenerate Content Assets")]
        public static void RegenerateContent()
        {
            if (AssetDatabase.IsValidFolder(ContentRoot) &&
                !EditorUtility.DisplayDialog("Regenerate content", "This overwrites every asset in " + ContentRoot + " with the built-in defaults. Continue?", "Regenerate", "Cancel"))
                return;
            WriteContent();
        }

        public static void WriteContent()
        {
            if (AssetDatabase.IsValidFolder(ContentRoot)) AssetDatabase.DeleteAsset(ContentRoot);
            Ensure("Assets/_Game/Resources", "OneGodArmy");
            foreach (var sub in new[] { "Gods", "Heroes", "Blessings", "Chests", "Worlds" }) Ensure(ContentRoot, sub);

            var db = DefaultContent.Build();
            AssetDatabase.StartAssetEditing();
            try
            {
                Create(db.config, ContentRoot + "/GameConfig.asset");
                foreach (var g in db.gods)
                {
                    Ensure(ContentRoot + "/Heroes", g.id.ToString());
                    foreach (var h in g.heroes) Create(h, $"{ContentRoot}/Heroes/{g.id}/{h.id}.asset");
                    Create(g, $"{ContentRoot}/Gods/{g.id}.asset");
                }
                foreach (var b in db.blessings) Create(b, $"{ContentRoot}/Blessings/{Safe(b.name, b.displayName)}.asset");
                foreach (var c in db.chests) Create(c, $"{ContentRoot}/Chests/{c.id}.asset");
                foreach (var w in db.worlds) Create(w, $"{ContentRoot}/Worlds/{w.index:00}_{Safe(w.name, w.displayName)}.asset");
                Create(db, ContentRoot + "/GameDatabase.asset");
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (var o in new Object[] { db, db.config }.Concat(db.gods).Concat(db.gods.SelectMany(g => g.heroes)).Concat(db.blessings).Concat(db.chests).Concat(db.worlds))
                EditorUtility.SetDirty(o);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[OneGodArmy] Wrote {db.gods.Count} gods, {db.gods.Sum(g => g.heroes.Count)} heroes, {db.blessings.Count} blessings, {db.chests.Count} chests, {db.worlds.Count} worlds to {ContentRoot}");
        }

        /// <summary>
        /// Writes the current defaults into the existing assets in place (GUIDs, names and references survive) and
        /// creates assets that are new. Use this after editing DefaultContent / GameConfig defaults.
        /// </summary>
        [MenuItem("One God Army/Update Content Assets In Place")]
        public static void SyncContent()
        {
            var def = DefaultContent.Build();
            T Put<T>(T src, string path) where T : ScriptableObject
            {
                var dst = AssetDatabase.LoadAssetAtPath<T>(path);
                if (dst == null) { AssetDatabase.CreateAsset(src, path); return src; }
                string n = dst.name;
                EditorUtility.CopySerialized(src, dst);
                dst.name = n;
                EditorUtility.SetDirty(dst);
                return dst;
            }
            foreach (var g in def.gods)
            {
                Ensure(ContentRoot + "/Heroes", g.id.ToString());
                g.heroes = g.heroes.Select(h => Put(h, $"{ContentRoot}/Heroes/{g.id}/{h.id}.asset")).ToList();
            }
            def.config = Put(def.config, ContentRoot + "/GameConfig.asset");
            def.gods = def.gods.Select(g => Put(g, $"{ContentRoot}/Gods/{g.id}.asset")).ToList();
            def.blessings = def.blessings.Select(b => Put(b, $"{ContentRoot}/Blessings/{Safe(b.name, b.displayName)}.asset")).ToList();
            def.chests = def.chests.Select(c => Put(c, $"{ContentRoot}/Chests/{c.id}.asset")).ToList();
            def.worlds = def.worlds.Select(w => Put(w, $"{ContentRoot}/Worlds/{w.index:00}_{Safe(w.name, w.displayName)}.asset")).ToList();
            Put(def, ContentRoot + "/GameDatabase.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("[OneGodArmy] Content assets updated in place.");
        }

        static string Safe(string a, string b)
        {
            var s = string.IsNullOrEmpty(a) ? b : a;
            foreach (var ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
            return s.Replace(' ', '_');
        }

        static void Create(Object o, string path)
        {
            if (AssetDatabase.Contains(o)) return;
            AssetDatabase.CreateAsset(o, path);
        }

        static void Ensure(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }

        [MenuItem("One God Army/Set Up Project (scene, portrait, build settings)")]
        public static void SetupProject()
        {
            // Main scene: just a camera. Everything else is built by App at runtime.
            Ensure("Assets/_Game", "Scenes");
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 9;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.06f, 0.14f);
                camGo.transform.position = new Vector3(0, 0, -10);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            foreach (var s in scenes) s.enabled = false;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            PlayerSettings.productName = "One God Army";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            AssetDatabase.SaveAssets();
            PortraitGameView();
            Debug.Log("[OneGodArmy] Project set up: Main scene, portrait orientation, build settings.");
        }

        [MenuItem("One God Army/Open Main Scene")]
        public static void OpenMain()
        {
            if (File.Exists(ScenePath) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }


        [MenuItem("One God Army/Portrait Game View (1080x1920)")]
        public static void PortraitGameView()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = singleton.GetProperty("instance").GetValue(null);
                var group = sizesType.GetProperty("currentGroup").GetValue(instance);
                var groupType = group.GetType();
                int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    var st = size.GetType();
                    if ((int)st.GetProperty("width").GetValue(size) == 1080 && (int)st.GetProperty("height").GetValue(size) == 1920) { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var typeEnum = asm.GetType("UnityEditor.GameViewSizeType");
                    var ctor = sizeType.GetConstructor(new[] { typeEnum, typeof(int), typeof(int), typeof(string) });
                    var newSize = ctor.Invoke(new object[] { System.Enum.Parse(typeEnum, "FixedResolution"), 1080, 1920, "One God Army Portrait" });
                    groupType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var gv = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                prop.SetValue(gv, index);
                gv.Repaint();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[OneGodArmy] Could not set the Game view size automatically: " + e.Message);
            }
        }

        [MenuItem("One God Army/Delete Save Data")]
        public static void DeleteSave()
        {
            SaveSystem.Delete();
            Debug.Log("[OneGodArmy] Save data deleted.");
        }
    }
}
