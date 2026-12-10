using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace OneGodArmy
{
    /// <summary>
    /// God Selection / Upgrade portrait: the static Epic Fantasy portrait, with the approved 60 fps souls
    /// loop (only the souls move) layered on top once the video has really produced a frame. If video is
    /// unsupported, blocked (autoplay policy) or fails, the static portrait simply stays: same framing.
    /// </summary>
    public class GodSelectionVideo : MonoBehaviour
    {
        VideoPlayer player;
        RawImage raw;
        RenderTexture rt;
        bool shown;
        public bool VideoActive => shown;
        public static bool AllowVideo = true;

        public static Image Create(RectTransform parent, GodSelectionArt art, Vector2 box)
        {
            var size = Cover(art.portrait != null ? art.portrait.rect.size : art.videoSize, box);
            var img = UI.Img(parent, art.portrait, Color.white, "selectionPortrait");
            img.raycastTarget = false;
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            // keep the face / upper body in frame when the portrait is taller than the box
            float overflow = Mathf.Max(0f, size.y - box.y);
            r.anchoredPosition = new Vector2(0, Mathf.Clamp((art.focusFromTop - 0.5f) * size.y, -overflow * 0.5f, overflow * 0.5f));
            if (AllowVideo && !string.IsNullOrEmpty(art.videoFile))
            {
                var v = img.gameObject.AddComponent<GodSelectionVideo>();
                v.Begin(art);
            }
            return img;
        }

        static Vector2 Cover(Vector2 src, Vector2 box)
        {
            float k = Mathf.Max(box.x / src.x, box.y / src.y);
            return src * k;
        }

        void Begin(GodSelectionArt art)
        {
            var rawGo = new GameObject("souls", typeof(RectTransform));
            rawGo.transform.SetParent(transform, false);
            raw = rawGo.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var rr = raw.rectTransform;
            rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = rr.offsetMax = Vector2.zero;
            raw.enabled = false;

            // 2/3 of the source resolution: the frame shows ~512 px wide, keeps VRAM ~2.9 MB
            rt = new RenderTexture(Mathf.RoundToInt(art.videoSize.x * 2f / 3f), Mathf.RoundToInt(art.videoSize.y * 2f / 3f), 0, RenderTextureFormat.ARGB32) { name = "GodSelectionVideo" };
            rt.Create();
            raw.texture = rt;

            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.Url;
            player.url = System.IO.Path.Combine(Application.streamingAssetsPath, art.videoFile);
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.aspectRatio = VideoAspectRatio.Stretch;
            player.skipOnDrop = true;
            player.waitForFirstFrame = true;
            player.sendFrameReadyEvents = true;
            player.errorReceived += (vp, msg) => Fallback(msg);
            player.frameReady += OnFrame;
            player.prepareCompleted += vp => vp.Play();
            player.Prepare();
        }

        void OnFrame(VideoPlayer vp, long frame)
        {
            if (shown) return;
            shown = true;
            raw.enabled = true;
            vp.sendFrameReadyEvents = false; // only needed for the first frame
        }

        void Fallback(string why)
        {
            Debug.Log("[OneGodArmy] Selection video unavailable, static portrait kept: " + why);
            shown = false;
            if (raw) raw.enabled = false;
            if (player) player.enabled = false;
        }

        void OnDestroy()
        {
            if (player) player.Stop();
            if (rt) { rt.Release(); Destroy(rt); }
        }
    }
}
