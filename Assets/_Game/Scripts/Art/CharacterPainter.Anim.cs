#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    public static partial class PremiumIcons
    {
        /// <summary>One clip: its frame count, fps, loop flag, impact frame and a pose for each frame.</summary>
        public class ClipDef { public string name; public int frames; public float fps; public bool loop; public int impact = -1; public Func<int, Pose> pose; public Func<int, BeastPose> beast; }

        static Pose K(Action<Pose> set, Pose from) { var p = from.Clone(); set(p); return p; }
        static float Ease(float t) => t * t * (3f - 2f * t);
        /// <summary>Points the front-hand weapon at an absolute angle (degrees from straight down, + towards facing).</summary>
        static void Aim(Pose p, float abs) => p.wpnF = abs - p.armFU - p.armFL;

        /// <summary>Pose at time t (0..1) through keys spaced evenly, eased between keys.</summary>
        static Pose Track(Pose[] keys, float t)
        {
            if (keys.Length == 1) return keys[0].Clone();
            float x = Mathf.Clamp01(t) * (keys.Length - 1);
            int i = Mathf.Min(keys.Length - 2, Mathf.FloorToInt(x));
            return Pose.Lerp(keys[i], keys[i + 1], Ease(x - i));
        }

        /// <summary>The standard melee / ranged / caster clip set for a humanoid.</summary>
        public static List<ClipDef> HumanClips(HumanSpec h)
        {
            bool bow = h.weapon == Weapon.Bow, caster = h.weapon == Weapon.Staff, pole = h.weapon == Weapon.Spear || h.weapon == Weapon.Scythe;
            var idle = new Pose { torso = 4, head = -2, armFU = 14, armFL = 48, wpnF = 88, armBU = 32, armBL = 62, legFU = 12, legFL = 8, legBU = -12, legBL = 8, footF = -12, footB = 12, cape = 0.2f };
            if (!h.shield) { idle.armBU = -8; idle.armBL = 30; } else { idle.armBU = 22; idle.armBL = 48; }
            if (pole) { idle.armFU = 25; idle.armFL = 60; idle.wpnF = 95; }
            if (caster) { idle.armFU = 18; idle.armFL = 55; idle.wpnF = 100; }
            if (bow) { idle.armFU = 30; idle.armFL = 25; Aim(idle, 165); idle.armBU = 20; idle.armBL = 50; }

            var clips = new List<ClipDef>();
            clips.Add(new ClipDef { name = "idle", frames = 8, fps = 8, loop = true, pose = i =>
            {
                float ph = i / 8f * Mathf.PI * 2f, s = Mathf.Sin(ph);
                return K(p => { p.bob = 0.006f * s; p.torso += 1.5f * s; p.head -= 2f * s; p.armFU += 2.5f * s; p.armBU -= 2f * s; p.cape = 0.2f + 0.15f * Mathf.Sin(ph + 1f); p.blink = i == 5 ? 1f : 0f; p.glow = caster ? 0.3f + 0.2f * s : 0f; }, idle);
            } });
            clips.Add(new ClipDef { name = "walk", frames = 8, fps = 12, loop = true, pose = i =>
            {
                float ph = i / 8f * Mathf.PI * 2f, s = Mathf.Sin(ph), c = Mathf.Cos(ph);
                return K(p =>
                {
                    p.torso += 6f; p.legFU = 28f * s; p.legBU = -28f * s;
                    p.legFL = 6f + 34f * Mathf.Max(0f, -c); p.legBL = 6f + 34f * Mathf.Max(0f, c);
                    p.footF = -10f * s; p.footB = 10f * s;
                    p.bob = 0.014f * Mathf.Abs(c) - 0.007f;
                    p.armFU += -14f * s; p.armBU += 10f * s;
                    p.head = -2f + 2f * Mathf.Sin(ph * 2f); p.cape = 0.55f + 0.25f * Mathf.Sin(ph * 2f);
                }, idle);
            } });

            Pose[] atk;
            if (bow)
            {
                atk = new[]
                {
                    idle,
                    K(p => { p.armFU = 82; p.armFL = 0; Aim(p, 180); p.armBU = 85; p.armBL = 40; p.torso = -2; }, idle),
                    K(p => { p.armFU = 86; p.armFL = 0; Aim(p, 180); p.armBU = 70; p.armBL = 105; p.torso = -6; p.glow = 1f; }, idle),
                    K(p => { p.armFU = 86; p.armFL = 0; Aim(p, 180); p.armBU = 68; p.armBL = 112; p.torso = -8; p.glow = 1f; }, idle),
                    K(p => { p.armFU = 86; p.armFL = 0; Aim(p, 180); p.armBU = 40; p.armBL = 40; p.torso = 2; p.glow = 0f; }, idle),
                    K(p => { p.armFU = 60; p.armFL = 15; Aim(p, 172); p.armBU = 25; p.armBL = 45; p.torso = 2; }, idle),
                    idle
                };
                // bow is held in the BACK (left) hand when drawing: swap roles via wpnB
            }
            else if (caster)
            {
                atk = new[]
                {
                    idle,
                    K(p => { p.armFU = -40; p.armFL = 70; p.wpnF = 110; p.torso = -6; p.glow = 0.6f; }, idle),
                    K(p => { p.armFU = -70; p.armFL = 50; p.wpnF = 110; p.torso = -10; p.glow = 1f; p.armBU = 40; p.armBL = 80; }, idle),
                    K(p => { p.armFU = 70; p.armFL = 10; p.wpnF = 80; p.torso = 14; p.glow = 1f; p.armBU = 60; p.armBL = 20; }, idle),
                    K(p => { p.armFU = 80; p.armFL = 8; p.wpnF = 75; p.torso = 16; p.glow = 0.8f; p.armBU = 55; p.armBL = 20; }, idle),
                    K(p => { p.armFU = 50; p.armFL = 30; p.wpnF = 85; p.torso = 10; p.glow = 0.4f; }, idle),
                    idle
                };
            }
            else if (pole)
            {
                atk = new[]
                {
                    idle,
                    K(p => { p.armFU = -20; p.armFL = 95; p.wpnF = 75; p.torso = -8; p.legFU = 5; p.legBU = -20; }, idle),
                    K(p => { p.armFU = -35; p.armFL = 105; p.wpnF = 70; p.torso = -12; }, idle),
                    K(p => { p.armFU = 70; p.armFL = 30; p.wpnF = 60; p.torso = 18; p.legFU = 32; p.legFL = 20; p.legBU = -28; p.smear = 1f; }, idle),
                    K(p => { p.armFU = 85; p.armFL = 8; p.wpnF = 60; p.torso = 22; p.legFU = 34; p.legFL = 22; p.legBU = -30; }, idle),
                    K(p => { p.armFU = 60; p.armFL = 40; p.wpnF = 70; p.torso = 14; p.legFU = 25; p.legBU = -20; }, idle),
                    idle
                };
            }
            else
            {
                atk = new[]
                {
                    idle,
                    K(p => { p.armFU = -70; p.armFL = 80; Aim(p, 200); p.torso = -8; p.head = 0; }, idle),
                    K(p => { p.armFU = -120; p.armFL = 50; Aim(p, 222); p.torso = -14; p.legFU = 6; p.legBU = -18; }, idle),
                    K(p => { p.armFU = 35; p.armFL = 25; Aim(p, 105); p.torso = 12; p.legFU = 26; p.legBU = -24; p.smear = 1f; }, idle),
                    K(p => { p.armFU = 80; p.armFL = 12; Aim(p, 62); p.torso = 24; p.head = 6; p.legFU = 34; p.legFL = 22; p.legBU = -30; p.legBL = 10; }, idle),
                    K(p => { p.armFU = 92; p.armFL = 18; Aim(p, 45); p.torso = 20; p.legFU = 30; p.legFL = 20; p.legBU = -26; }, idle),
                    idle
                };
            }
            clips.Add(new ClipDef { name = "attack", frames = 8, fps = 12, loop = false, impact = 4, pose = i => Track(atk, i / 7f) });

            var hit = new[] { idle, K(p => { p.torso = -18; p.head = -16; p.armFU -= 25; p.armBU -= 15; p.root = new Vector2(-0.03f, 0); p.legFL = 18; p.cape = 0.8f; }, idle), idle };
            clips.Add(new ClipDef { name = "hit", frames = 4, fps = 15, loop = false, pose = i => Track(hit, i / 3f) });

            var death = new[]
            {
                idle,
                K(p => { p.torso = -22; p.head = -20; p.armFU = -30; p.armBU = -20; p.legFL = 20; p.legBL = 20; }, idle),
                K(p => { p.torso = -10; p.head = 10; p.armFU = 20; p.armFL = 10; p.armBU = 10; p.legFU = 30; p.legFL = 70; p.legBU = 10; p.legBL = 60; }, idle),
                K(p => { p.ground = false; p.rootRot = -45; p.root = new Vector2(0.12f, 0.0f); p.torso = -15; p.head = -10; p.armFU = -60; p.armBU = -50; p.legFU = 20; p.legFL = 30; }, idle),
                K(p => { p.ground = false; p.rootRot = -85; p.root = new Vector2(0.3f, 0.12f); p.torso = 0; p.head = -5; p.armFU = -120; p.armFL = 10; p.armBU = -100; p.legFU = 15; p.legFL = 10; p.legBU = -5; p.legBL = 5; p.cape = 1f; }, idle),
                K(p => { p.ground = false; p.rootRot = -90; p.root = new Vector2(0.32f, 0.13f); p.torso = 4; p.head = 0; p.armFU = -150; p.armFL = 5; p.armBU = -130; p.legFU = 8; p.legFL = 4; p.legBU = -4; p.legBL = 4; p.cape = 0.4f; }, idle),
            };
            clips.Add(new ClipDef { name = "death", frames = 8, fps = 10, loop = false, pose = i => Track(death, Mathf.Min(1f, i / 6f)) });

            var spawn = new[]
            {
                K(p => { p.torso = 28; p.head = 12; p.legFU = 70; p.legFL = 110; p.legBU = -15; p.legBL = 100; p.armFU = 50; p.armBU = 60; p.glow = 1f; }, idle),
                K(p => { p.torso = 12; p.head = 4; p.legFU = 40; p.legFL = 60; p.legBU = -15; p.legBL = 50; p.glow = 0.8f; }, idle),
                K(p => { p.torso = -4; p.head = -6; p.glow = 0.3f; }, idle),
                idle
            };
            clips.Add(new ClipDef { name = "spawn", frames = 6, fps = 12, loop = false, pose = i => Track(spawn, i / 5f) });

            Pose[] ab = caster || bow
                ? new[]
                {
                    idle,
                    K(p => { p.armFU = -120; p.armFL = 20; p.wpnF = 100; p.torso = -10; p.head = -10; p.glow = 0.7f; p.armBU = -60; p.armBL = 20; }, idle),
                    K(p => { p.armFU = -150; p.armFL = 10; p.wpnF = 100; p.torso = -14; p.head = -14; p.glow = 1f; p.armBU = -90; p.armBL = 10; p.bob = 0.02f; }, idle),
                    K(p => { p.armFU = -150; p.armFL = 10; p.wpnF = 100; p.torso = -14; p.head = -14; p.glow = 1f; p.armBU = -90; p.armBL = 10; p.bob = 0.025f; }, idle),
                    K(p => { p.armFU = 75; p.armFL = 10; p.wpnF = 80; p.torso = 18; p.head = 6; p.glow = 1f; }, idle),
                    K(p => { p.armFU = 70; p.armFL = 20; p.wpnF = 85; p.torso = 14; p.glow = 0.5f; }, idle),
                    idle
                }
                : new[]
                {
                    idle,
                    K(p => { p.armFU = -150; p.armFL = 15; Aim(p, 175); p.torso = -10; p.head = -10; p.glow = 0.8f; }, idle),
                    K(p => { p.armFU = -175; p.armFL = 5; Aim(p, 182); p.torso = -14; p.head = -16; p.glow = 1f; p.bob = 0.02f; }, idle),
                    K(p => { p.armFU = -175; p.armFL = 5; Aim(p, 182); p.torso = -14; p.head = -16; p.glow = 1f; p.bob = 0.025f; }, idle),
                    K(p => { p.armFU = 60; p.armFL = 15; Aim(p, 80); p.torso = 26; p.head = 8; p.glow = 1f; p.smear = 1f; p.legFU = 34; p.legFL = 24; p.legBU = -28; }, idle),
                    K(p => { p.armFU = 85; p.armFL = 10; Aim(p, 55); p.torso = 28; p.head = 8; p.glow = 0.7f; p.legFU = 36; p.legFL = 26; p.legBU = -30; }, idle),
                    idle
                };
            clips.Add(new ClipDef { name = "ability", frames = 10, fps = 12, loop = false, impact = 6, pose = i => Track(ab, i / 9f) });
            return clips;
        }
    }
}
#endif
