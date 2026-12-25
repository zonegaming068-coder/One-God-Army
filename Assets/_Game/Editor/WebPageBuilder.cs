using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OneGodArmy.EditorTools
{
    /// <summary>
    /// After a WebGL build, replaces Unity's default page with the game's own: a portrait full-screen page with
    /// the One God Army loading screen (logo, god icon, gold progress bar), no Unity footer, and home-screen
    /// app icons and a web manifest so "Add to Home Screen" on a phone opens it like an installed app.
    /// Works on the build output only, so the project settings (WebGL template) stay as they are.
    /// </summary>
    public class WebPageBuilder : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;
            Write(report.summary.outputPath);
            WriteCrazyGamesCopy(report.summary.outputPath);
        }

        /// <summary>
        /// A second copy of the build for CrazyGames: same game files, but the page first loads and initialises the
        /// CrazyGames SDK (gameplay events and cloud progress saves go through it; see CrazyGames.cs).
        /// </summary>
        [MenuItem("One God Army/Web/Make CrazyGames Copy Of Last Build")]
        static void CrazyLast() => WriteCrazyGamesCopy("Builds/WebGL_Divine");

        public static void WriteCrazyGamesCopy(string srcDir)
        {
            var dst = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(srcDir)), "WebGL_CrazyGames");
            if (Directory.Exists(dst)) Directory.Delete(dst, true);
            foreach (var d in Directory.GetDirectories(srcDir, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(d.Replace(srcDir, dst));
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(srcDir, "*", SearchOption.AllDirectories))
                File.Copy(f, f.Replace(srcDir, dst), true);
            Write(dst, true);
        }

        [MenuItem("One God Army/Web/Rewrite Web Page In Last Build")]
        static void RewriteLast() => Write("Builds/WebGL_Divine");

        public static void Write(string outDir) => Write(outDir, false);

        public static void Write(string outDir, bool crazyGames)
        {
            var build = Path.Combine(outDir, "Build");
            if (!Directory.Exists(build)) { Debug.LogWarning("WebPageBuilder: no Build folder in " + outDir); return; }
            string F(string pattern) => Path.GetFileName(Directory.GetFiles(build, pattern).OrderBy(f => f.Length).FirstOrDefault() ?? "");
            string loader = F("*.loader.js"), data = F("*.data*"), framework = F("*.framework.js*"), code = F("*.wasm*");
            if (loader == "" || data == "" || framework == "" || code == "") { Debug.LogWarning("WebPageBuilder: build files not found"); return; }

            WriteIcon(Path.Combine(outDir, "icon-512.png"), 512);
            WriteIcon(Path.Combine(outDir, "apple-touch-icon.png"), 180);
            WriteIcon(Path.Combine(outDir, "favicon.png"), 64);
            WriteBackdrop(Path.Combine(outDir, "backdrop.jpg"));
            // wide screens (CrazyGames shows games 16:9 on desktop): the portrait game sits on blurred god art instead of black bars
            if (File.Exists(SidesPath)) File.Copy(SidesPath, Path.Combine(outDir, "sides.jpg"), true);
            File.WriteAllText(Path.Combine(outDir, "manifest.webmanifest"), Manifest);
            File.WriteAllText(Path.Combine(outDir, "index.html"), Page
                .Replace("%LOADER%", loader).Replace("%DATA%", data).Replace("%FRAMEWORK%", framework).Replace("%CODE%", code)
                .Replace("%VERSION%", PlayerSettings.bundleVersion)
                .Replace("%BOOT%", crazyGames ? CrazyBoot : "document.body.appendChild(script);"));
            Debug.Log("WebPageBuilder: wrote the One God Army page into " + outDir);
        }

        // CrazyGames: load the official SDK, wait for init (it preloads the player's cloud save), then start the game
        const string CrazyBoot = @"var sdk = document.createElement('script');
  sdk.src = 'https://sdk.crazygames.com/crazygames-sdk-v3.js';
  var started = false;
  function startGame() { if (started) return; started = true; document.body.appendChild(script); }
  sdk.onload = function () {
    window.CrazyGames.SDK.init()
      .then(function () {
        window.OGA_CG_READY = true;
        var u = window.CrazyGames.SDK.user;
        if (!u || !u.isUserAccountAvailable) return;
        // a guest who logs in while playing: reload so the game starts with their account and its save
        u.addAuthListener(function (user) { if (user && !window.OGA_CG_USER) location.reload(); });
        return u.getUser().then(function (user) { window.OGA_CG_USER = user ? user.username : null; })
          .catch(function (e) { console.warn('CrazyGames getUser failed', e); });
      })
      .catch(function (e) { console.warn('CrazyGames SDK init failed', e); })
      .then(startGame);
  };
  sdk.onerror = startGame;
  document.head.appendChild(sdk);";

        const string SidesPath = "Assets/_Game/Editor/WebSides.jpg";
        const string ArtPath = "Assets/_Game/Art/UI/Gods/Zeus_Selection.png";

        static Texture2D LoadArt()
        {
            if (!File.Exists(ArtPath)) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(ArtPath));
            return t;
        }

        /// <summary>App icon: Zeus's painted face (square crop of the god art) with a soft vignette; the painted bolt if the art is missing.</summary>
        static void WriteIcon(string path, int size)
        {
            var art = LoadArt();
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            // crop in art pixels (origin bottom-left): the head and the raised bolt glow
            float cx = 0.5f, cy = 0.79f, half = 0.25f; // centre and half-size as a fraction of the art width
            float aspect = art != null ? (float)art.width / art.height : 1f;
            cy = Mathf.Min(cy, 1f - half * aspect - 0.002f);   // keep the crop inside the art (it wrapped the bottom edge onto the top)
            Texture2D bolt = null;
            if (art == null) { BlessingIcons.KeepReadable = true; BlessingIcons.ClearCache(); bolt = BlessingIcons.Ui(BlessingIcons.UiIcon.Battle).texture; }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                Color c;
                if (art != null)
                {
                    float au = cx + (u - 0.5f) * 2f * half, av = cy + (v - 0.5f) * 2f * half * aspect;
                    c = art.GetPixelBilinear(au, av);
                    float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    c = Color.Lerp(c, c * 0.55f, Mathf.Clamp01((r - 0.45f) / 0.3f));
                    c = Color.Lerp(c, c * 1.12f, 0.5f);
                }
                else
                {
                    c = Color.Lerp(new Color(0.08f, 0.05f, 0.2f), new Color(0.36f, 0.16f, 0.62f), v);
                    var b = bolt.GetPixelBilinear((u - 0.11f) / 0.78f, (v - 0.13f) / 0.78f);
                    c = Color.Lerp(c, new Color(b.r, b.g, b.b, 1f), b.a);
                }
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (art != null) Object.DestroyImmediate(art);
            if (bolt != null) { BlessingIcons.KeepReadable = false; BlessingIcons.ClearCache(); }
        }

        /// <summary>The loading screen backdrop: the full Zeus art as a light JPG.</summary>
        static void WriteBackdrop(string path)
        {
            var art = LoadArt();
            if (art == null) return;
            File.WriteAllBytes(path, art.EncodeToJPG(78));
            Object.DestroyImmediate(art);
        }

        const string Manifest = @"{
  ""name"": ""One God Army"",
  ""short_name"": ""God Army"",
  ""start_url"": ""."",
  ""display"": ""fullscreen"",
  ""orientation"": ""portrait"",
  ""background_color"": ""#140c2e"",
  ""theme_color"": ""#140c2e"",
  ""icons"": [ { ""src"": ""icon-512.png"", ""sizes"": ""512x512"", ""type"": ""image/png"" }, { ""src"": ""apple-touch-icon.png"", ""sizes"": ""180x180"", ""type"": ""image/png"" } ]
}";

        const string Page = @"<!DOCTYPE html>
<html lang=""en"">
<head>
<meta charset=""utf-8"">
<title>One God Army</title>
<meta name=""viewport"" content=""width=device-width, height=device-height, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover"">
<meta name=""theme-color"" content=""#140c2e"">
<meta name=""apple-mobile-web-app-capable"" content=""yes"">
<meta name=""mobile-web-app-capable"" content=""yes"">
<meta name=""apple-mobile-web-app-status-bar-style"" content=""black-translucent"">
<meta name=""apple-mobile-web-app-title"" content=""God Army"">
<link rel=""apple-touch-icon"" href=""apple-touch-icon.png"">
<link rel=""icon"" type=""image/png"" href=""favicon.png"">
<link rel=""manifest"" href=""manifest.webmanifest"">
<style>
  html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #0b0720; touch-action: none;
    -webkit-user-select: none; user-select: none; -webkit-tap-highlight-color: transparent; }
  #sides { position: fixed; inset: -60px; background: url(sides.jpg) center/cover, #0b0720; filter: blur(16px) brightness(.5) saturate(1.15); }
  #stage { position: fixed; left: 50%; top: 0; transform: translateX(-50%); height: 100%; width: min(100vw, calc(100vh * 9 / 16));
    background: #140c2e; box-shadow: 0 0 80px rgba(120, 70, 255, 0.35); overflow: hidden; }
  #unity-canvas { width: 100%; height: 100%; display: block; background: #140c2e; }
  #loading { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center;
    background: linear-gradient(180deg, rgba(14,8,40,.35) 0%, rgba(14,8,40,.55) 45%, rgba(10,6,28,.96) 78%), url(backdrop.jpg) center top/cover, #140c2e;
    transition: opacity .6s ease; z-index: 2; justify-content: flex-end; padding-bottom: 16%; box-sizing: border-box; }
  #loading.done { opacity: 0; pointer-events: none; }
  #rays { position: absolute; width: 220%; height: 220%; left: -60%; top: -70%;
    background: repeating-conic-gradient(from 0deg at 50% 50%, rgba(255,215,120,.06) 0deg 10deg, rgba(255,215,120,0) 10deg 22.5deg);
    animation: spin 40s linear infinite; }
  @keyframes spin { to { transform: rotate(360deg); } }
  #icon { display: none; }
  @keyframes bob { 50% { transform: translateY(-8px); } }
  #title { position: relative; margin-top: 0; animation: bob 2.6s ease-in-out infinite; font: 900 clamp(34px, 11vw, 64px)/1 'Arial Black', Impact, 'Segoe UI', sans-serif; letter-spacing: 2px;
    text-transform: uppercase; color: #ffe37a; text-align: center;
    background: linear-gradient(#fff6c8, #ffd24a 55%, #e88c12); -webkit-background-clip: text; background-clip: text; -webkit-text-fill-color: transparent;
    filter: drop-shadow(0 4px 0 #3a1a00) drop-shadow(0 0 18px rgba(255,190,60,.55)); }
  @keyframes bob { 50% { transform: translateY(-6px); } }
  #tag { position: relative; margin-top: 8px; color: #d8ccff; font: 600 clamp(13px, 3.6vw, 18px) 'Segoe UI', Arial, sans-serif; letter-spacing: 3px; text-transform: uppercase; opacity: .85; }
  #bar { position: relative; margin-top: 14%; width: 62%; height: 18px; border-radius: 12px; background: rgba(0,0,0,.45);
    border: 2px solid #ffd24a; box-shadow: 0 0 18px rgba(255,200,80,.35) inset; overflow: hidden; }
  #fill { height: 100%; width: 0%; border-radius: 10px; background: linear-gradient(#fff1a8, #ffc22e 60%, #e08a00); transition: width .25s ease; }
  #pct { position: relative; margin-top: 10px; color: #fff; font: 700 15px 'Segoe UI', Arial, sans-serif; opacity: .8; }
  #ver { position: absolute; bottom: 14px; color: rgba(255,255,255,.35); font: 12px 'Segoe UI', Arial, sans-serif; }
  #err { position: absolute; left: 6%; right: 6%; bottom: 10%; color: #fff; background: rgba(180,30,40,.9); padding: 12px; border-radius: 10px;
    font: 14px 'Segoe UI', Arial, sans-serif; display: none; text-align: center; z-index: 3; }
</style>
</head>
<body>
<div id=""sides""></div>
<div id=""stage"">
  <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
  <div id=""loading"">
    <div id=""rays""></div>
    <div id=""icon""></div>
    <div id=""title"">One God Army</div>
    <div id=""tag"">Lead the armies of Olympus</div>
    <div id=""bar""><div id=""fill""></div></div>
    <div id=""pct"">Loading 0%</div>
    <div id=""ver"">v%VERSION%</div>
  </div>
  <div id=""err""></div>
</div>
<script>
  var canvas = document.querySelector('#unity-canvas');
  var buildUrl = 'Build';
  var config = {
    dataUrl: buildUrl + '/%DATA%',
    frameworkUrl: buildUrl + '/%FRAMEWORK%',
    codeUrl: buildUrl + '/%CODE%',
    streamingAssetsUrl: 'StreamingAssets',
    companyName: 'One God Army',
    productName: 'One God Army',
    productVersion: '%VERSION%',
    showBanner: function (msg, type) {
      if (type !== 'error') { console.warn(msg); return; }
      var e = document.querySelector('#err'); e.textContent = msg; e.style.display = 'block';
    }
  };
  var shown = 0;
  function progress(p) {
    shown = Math.max(shown, p);
    document.querySelector('#fill').style.width = Math.round(shown * 100) + '%';
    document.querySelector('#pct').textContent = shown < 1 ? 'Loading ' + Math.round(shown * 100) + '%' : 'Starting...';
  }
  var script = document.createElement('script');
  script.src = buildUrl + '/%LOADER%';
  script.onload = function () {
    createUnityInstance(canvas, config, progress).then(function () {
      progress(1);
      setTimeout(function () { document.querySelector('#loading').classList.add('done'); }, 350);
    }).catch(function (m) { config.showBanner(String(m), 'error'); });
  };
  %BOOT%
</script>
</body>
</html>
";
    }
}
