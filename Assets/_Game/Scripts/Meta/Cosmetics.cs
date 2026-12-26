using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// Cosmetics bought with crystals: card frames (the border around every hero card) and arena themes
    /// (any world's battlefield floor, used in every battle). Looks only, no stats.
    /// </summary>
    public static class Cosmetics
    {
        public struct Frame
        {
            public string id, name;
            public int price;
            public Color main, glow;
            public bool spin;
        }

        public static readonly Frame[] Frames =
        {
            new Frame { id = "gold", name = "Golden Laurel", price = 150, main = new Color(1f, 0.8f, 0.25f), glow = new Color(1f, 0.85f, 0.3f, 0.55f) },
            new Frame { id = "storm", name = "Storm Bolt", price = 250, main = new Color(0.45f, 0.85f, 1f), glow = new Color(0.4f, 0.8f, 1f, 0.7f) },
            new Frame { id = "souls", name = "Soul Fire", price = 250, main = new Color(0.55f, 1f, 0.6f), glow = new Color(0.3f, 1f, 0.5f, 0.6f) },
            new Frame { id = "blood", name = "War Blood", price = 300, main = new Color(1f, 0.3f, 0.25f), glow = new Color(1f, 0.2f, 0.15f, 0.6f) },
            new Frame { id = "cosmic", name = "Starlight", price = 500, main = new Color(0.85f, 0.6f, 1f), glow = new Color(0.8f, 0.5f, 1f, 0.7f), spin = true },
        };

        public const int ArenaPrice = 200;
        /// <summary>Set while building a preview card, so the equipped frame is not added on top.</summary>
        public static bool SuppressAuto;

        public static bool Owns(string key) => Profile.Data.cosmetics.Contains(key);
        static string FrameKey(string id) => "frame_" + id;
        static string ArenaKey(int world) => "arena_" + world;

        public static bool OwnsFrame(string id) => string.IsNullOrEmpty(id) || Owns(FrameKey(id));
        /// <summary>A world's own floor is free when the player has reached that world.</summary>
        public static bool OwnsArena(int world) => world < 0 || Owns(ArenaKey(world)) || Profile.WorldUnlocked(world);

        static bool Buy(string key, int price)
        {
            if (Owns(key)) return true;
            if (Profile.Data.crystals < price) { Toaster.Show("Not enough Crystals"); return false; }
            Profile.Add(Currency.Crystals, -price);
            Profile.Data.cosmetics.Add(key);
            Profile.Save();
            return true;
        }

        public static bool BuyFrame(Frame f) => Buy(FrameKey(f.id), f.price);
        public static bool BuyArena(int world) => Buy(ArenaKey(world), ArenaPrice);

        public static void EquipFrame(string id) { if (!OwnsFrame(id)) return; Profile.Data.cardFrame = id ?? ""; Profile.Save(); }
        public static void EquipArena(int world) { if (!OwnsArena(world)) return; Profile.Data.arenaTheme = world; Profile.Save(); }

        public static Frame? Equipped
        {
            get
            {
                var id = Profile.Data.cardFrame;
                if (string.IsNullOrEmpty(id)) return null;
                foreach (var f in Frames) if (f.id == id) return f;
                return null;
            }
        }

        /// <summary>The floor every battle uses: the chosen theme, or the battle's own world.</summary>
        public static WorldDefinition ArenaFor(WorldDefinition w)
        {
            int t = Profile.Data?.arenaTheme ?? -1;
            if (t < 0 || !OwnsArena(t)) return w;
            return GameDatabase.Instance.World(t) ?? w;
        }

        /// <summary>Puts the equipped frame (or a given one, for previews) around a hero card.</summary>
        public static void Decorate(CardView cv, float w, string previewId = null)
        {
            Frame? f = null;
            if (previewId != null) { foreach (var x in Frames) if (x.id == previewId) f = x; }
            else if (SuppressAuto || Profile.Data == null) return;
            else f = Equipped;
            if (f == null || cv == null || cv.frame == null) return;
            var fr = f.Value;
            cv.frame.color = fr.main;
            var glow = UI.Img(cv.transform, SpriteFactory.Glow, fr.glow, "frameGlow");
            glow.rectTransform.Stretch(-w * 0.22f, -w * 0.22f, -w * 0.22f, -w * 0.22f);
            glow.transform.SetAsFirstSibling();
            glow.raycastTarget = false;
            UIAnimator.On(glow).pulse = 0.06f;
            var rim = UI.Img(cv.frame.transform, SpriteFactory.UIRound(26, 2), fr.main.Lerp(Color.white, 0.55f), "frameRim");
            rim.rectTransform.Stretch(w * 0.012f, w * 0.012f, w * 0.012f, w * 0.012f);
            rim.raycastTarget = false;
            // a gem on each corner makes the frame read at a glance, even on small battle cards
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector2(i % 2, i / 2);
                var gem = UI.Img(cv.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Diamond), fr.main.Lerp(Color.white, 0.2f), "frameGem");
                gem.rectTransform.Place(corner, new Vector2(corner.x < 0.5f ? w * 0.06f : -w * 0.06f, corner.y < 0.5f ? w * 0.06f : -w * 0.06f), new Vector2(w * 0.15f, w * 0.15f));
                gem.raycastTarget = false;
                if ((i == 2 && cv.costText != null) || (i == 1 && fr.spin)) gem.gameObject.SetActive(false);
            }
            if (fr.spin)
            {
                var st = UI.Img(cv.transform, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0f), new Color(1f, 0.95f, 1f, 0.9f), "frameStar");
                st.rectTransform.Place(new Vector2(1, 0), new Vector2(-w * 0.08f, w * 0.08f), new Vector2(w * 0.2f, w * 0.2f));
                st.raycastTarget = false;
                UIAnimator.On(st).spin = 60f;
            }
        }
    }
}
