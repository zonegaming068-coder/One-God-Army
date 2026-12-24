using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OneGodArmy
{
    /// <summary>
    /// "Share" button: sends a picture of the result screen and a line of text to the phone's share sheet (TikTok,
    /// Instagram, messages...). In the browser it uses the Web Share API, armed on pointer-down so the share happens
    /// inside a real tap; where sharing files is not supported the picture is downloaded. In the Editor it is saved.
    /// </summary>
    public class ShareCard : MonoBehaviour, IPointerDownHandler
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void OGA_ArmShare(string base64, string text, string fileName);
#endif
        public byte[] jpg;
        public string text;

        public void OnPointerDown(PointerEventData e)
        {
            if (jpg == null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            OGA_ArmShare(Convert.ToBase64String(jpg), text, "one-god-army.jpg");
#else
            var path = System.IO.Path.Combine(Application.persistentDataPath, "one-god-army-share.jpg");
            System.IO.File.WriteAllBytes(path, jpg);
            Toaster.Show("Picture saved: " + path);
#endif
        }

        /// <summary>Takes the picture of the screen as it is at the end of this frame.</summary>
        public static System.Collections.IEnumerator Capture(Action<byte[]> done)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            byte[] data = null;
            if (tex != null)
            {
                // keep the upload small: phones capture at full resolution
                if (tex.height > 1400)
                {
                    float k = 1400f / tex.height;
                    var rt = RenderTexture.GetTemporary(Mathf.RoundToInt(tex.width * k), 1400);
                    Graphics.Blit(tex, rt);
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var small = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    small.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    small.Apply();
                    RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                    Destroy(tex); tex = small;
                }
                data = tex.EncodeToJPG(85);
                Destroy(tex);
            }
            done?.Invoke(data);
        }
    }
}
