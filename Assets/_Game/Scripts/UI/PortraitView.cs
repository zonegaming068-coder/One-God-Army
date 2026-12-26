using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>Renders a CharacterRig description as UI images (cards, menus), with gentle idle animation.</summary>
    public class PortraitView : MonoBehaviour
    {
        RectTransform rig, head, weapon, wingL, wingR;
        float t;
        public bool animate = true;
        SpriteIdleImage spriteIdle;
        VisualSpec spec;

        /// <param name="size">Height in UI pixels that a 1-unit-tall character should occupy.</param>
        public static PortraitView Create(Transform parent, VisualSpec v, Color glow, bool isGod, float size, bool enemy = false)
        {
            var root = UI.Rect(parent, "portrait");
            root.sizeDelta = new Vector2(size, size);
            var pv = root.gameObject.AddComponent<PortraitView>();
            pv.Build(v, glow, isGod, size, enemy);
            return pv;
        }

        void Build(VisualSpec v, Color glow, bool isGod, float size, bool enemy)
        {
            spec = v;
            bool packArt = !string.IsNullOrEmpty(v.animSet) && (v.animSet.StartsWith("Enemies/") || v.animSet.StartsWith("Heroes/"));
            if (packArt)
            {
                // Enemy / hero art packs: a small static portrait (Portraits/Enemies_<id>, Heroes_<id>), so menus
                // and hero cards never load the battle atlases.
                var pic = Resources.Load<Sprite>("Characters/Portraits/" + v.animSet.Replace('/', '_'));
                if (pic != null)
                {
                    var img = UI.Img(transform, pic, Color.white, "portrait");
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    img.rectTransform.Stretch();
                    return;
                }
            }
            // big menu portraits (home, god page) use the full-resolution menu idle when the god has one
            var set = packArt ? null : (size >= 300f ? SpriteAnimSet.LoadMenu(v.animSet) : null) ?? SpriteAnimSet.Load(v.animSet);
            if (set != null && set.idle?.frames?.Length > 0)
            {
                // Imported character art (e.g. Zeus): approved idle pose with breathing + lightning glow.
                var shadow = UI.Img(transform, SpriteFactory.Shadow, Color.white, "shadow");
                shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                shadow.rectTransform.sizeDelta = new Vector2(size * 0.62f, size * 0.16f);
                shadow.rectTransform.anchoredPosition = new Vector2(0, size * 0.04f);
                spriteIdle = SpriteIdleImage.Create((RectTransform)transform, set, size);
                return;
            }
            float s = v.size;
            // Fit tall characters into the box.
            float height = (v.flying ? 1.6f : 1.2f) * Mathf.Max(1f, s);
            float ppu = size / height;
            rig = UI.Rect(transform, "rig");
            rig.anchorMin = rig.anchorMax = new Vector2(0.5f, 0f);
            rig.pivot = new Vector2(0.5f, 0f);
            rig.anchoredPosition = new Vector2(0, size * 0.04f);
            rig.sizeDelta = Vector2.zero;
            rig.localScale = Vector3.one * s;

            RectTransform Bone(CharacterRig.Bone b)
            {
                var r = UI.Rect(rig, b.ToString());
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
                r.sizeDelta = Vector2.zero;
                r.anchoredPosition = CharacterRig.BonePivot(v, b) * ppu;
                return r;
            }
            var body = Bone(CharacterRig.Bone.Body);
            head = Bone(CharacterRig.Bone.Head);
            weapon = Bone(CharacterRig.Bone.Weapon);
            var legL = Bone(CharacterRig.Bone.LegL);
            var legR = Bone(CharacterRig.Bone.LegR);
            wingL = Bone(CharacterRig.Bone.WingL);
            wingR = Bone(CharacterRig.Bone.WingR);
            var aura = Bone(CharacterRig.Bone.Aura);

            // Ground shadow
            var sh = UI.Img(transform, SpriteFactory.Shadow, Color.white, "shadow");
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            sh.rectTransform.sizeDelta = new Vector2(ppu * 1.1f * s, ppu * 0.4f * s);
            sh.rectTransform.anchoredPosition = new Vector2(0, size * 0.04f);
            sh.transform.SetAsFirstSibling();

            if (v.overrideSprite != null)
            {
                var art = UI.Img(body, v.overrideSprite, Color.white, "art");
                art.preserveAspect = true;
                art.rectTransform.sizeDelta = new Vector2(ppu * 1.2f, ppu * 1.2f);
                return;
            }

            var parts = CharacterRig.Describe(v, glow, isGod, enemy);
            parts.Sort((a, b) => a.order.CompareTo(b.order));
            foreach (var p in parts)
            {
                var parent = p.bone switch
                {
                    CharacterRig.Bone.Body => body,
                    CharacterRig.Bone.Head => head,
                    CharacterRig.Bone.Weapon => weapon,
                    CharacterRig.Bone.LegL => legL,
                    CharacterRig.Bone.LegR => legR,
                    CharacterRig.Bone.WingL => wingL,
                    CharacterRig.Bone.WingR => wingR,
                    CharacterRig.Bone.Aura => aura,
                    _ => rig,
                };
                var img = UI.Img(parent, p.sprite, p.color, p.name);
                img.type = Image.Type.Simple;
                var bs = p.sprite.bounds.size;
                img.rectTransform.sizeDelta = new Vector2(bs.x * ppu, bs.y * ppu);
                img.rectTransform.anchoredPosition = p.pos * ppu;
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, p.rot);
                img.rectTransform.localScale = new Vector3(p.scale.x, p.scale.y, 1);
            }
            // Draw order: siblings across bones are not interleaved in UI, so reorder bones by their lowest part.
            aura.SetAsFirstSibling();
            wingL.SetSiblingIndex(1);
            legL.SetSiblingIndex(2);
            legR.SetSiblingIndex(3);
            body.SetSiblingIndex(4);
            head.SetSiblingIndex(5);
            wingR.SetSiblingIndex(6);
            weapon.SetAsLastSibling();
            t = Random.value * 5f;
        }

        void Update()
        {
            if (spriteIdle != null) spriteIdle.animate = animate;
            if (!animate || rig == null) return;
            t += Time.unscaledDeltaTime;
            float sy = 1f + Mathf.Sin(t * 2.4f) * 0.025f;
            rig.localScale = new Vector3(spec.size, spec.size * sy, 1);
            if (spec.flying) rig.anchoredPosition = new Vector2(0, Mathf.Sin(t * 2.6f) * 6f + 4f);
            weapon.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 6f - 8f);
            if (wingL) wingL.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 8f) * 15f);
            if (wingR) wingR.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(t * 8f) * 18f);
        }

        public void Mirror(bool left)
        {
            var sc = transform.localScale;
            sc.x = Mathf.Abs(sc.x) * (left ? -1 : 1);
            transform.localScale = sc;
        }
    }
}
