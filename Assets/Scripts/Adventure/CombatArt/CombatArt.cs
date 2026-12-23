using System;
using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    /// <summary>
    /// Combat visuals in the same 480x270 logical space as the simulation.
    /// All animation clocks use simulation time so a modal freezes the whole board.
    /// </summary>
    public sealed partial class CombatArt : IDisposable
    {
        readonly List<Texture2D> textures = new List<Texture2D>();
        readonly Texture2D[,] pilots = new Texture2D[12, 5], foes = new Texture2D[8, 2];
        readonly Texture2D[,] damageFlash = new Texture2D[8, 2];
        readonly Texture2D playerRing, shadow, coin, crystal, guard, bullet, hostile, missile;
        readonly Texture2D wave, flash, blast, danger, stripe, crosshair;
        readonly Texture2D[] digits = new Texture2D[10];
        readonly BattleSounds sounds;
        BattleSim sim;
        public bool ShowDamage { get; set; } = true;
        public bool Muted { get => sounds.Muted; set => sounds.Muted = value; }

        static readonly Color Shade = new Color(.07f, .075f, .22f, .62f);
        static readonly Color Cyan = new Color(.02f, .94f, 1f);
        static readonly Color Red = new Color(1f, .18f, .24f);
        static readonly Color Gold = new Color(1f, .79f, .13f);

        public void Music(bool on) => sounds.Music(on);
        public void Click() => sounds.Click();

        public CombatArt(GameObject owner)
        {
            shadow = Stamp(31, 15, p => p.Oval(0xffffff, 15, 7, 15, 7));
            playerRing = Ring(19, 8, 1.8f);
            wave = Ring(32, 32, 1.4f);
            danger = Stamp(57, 57, p => p.Oval(0xffffff, 28, 28, 28, 28));
            stripe = Stamp(256, 12, p =>
            {
                for (int y = 0; y < 12; y++)
                    for (int x = 0; x < 256; x++)
                        p.Dot(y == 0 || y == 11 || (x - y + 12) % 12 < 6 ? 0xFFFFFF : 0xB07479, x, y);
            });
            crosshair = Stamp(13, 13, p =>
            {
                p.Box(0xFFFFFF, 6, 0, 1, 13);
                p.Box(0xFFFFFF, 0, 6, 13, 1);
            });
            coin = Stamp(13, 12, p =>
            {
                p.Oval(0xA63916, 6, 6, 5, 4);
                p.Oval(0xFFAA07, 6, 5, 5, 4);
                p.Oval(0xFFE043, 6, 4, 4, 3);
                p.Oval(0xFFF4AB, 6, 3, 3, 2);
                p.Oval(0x64293D, 6, 5, 2, 2);
                p.Box(0xFFE997, 4, 7, 5, 1);
                p.Box(0xFFFFFF, 3, 2, 3, 1);
                p.Outline();
            });
            crystal = Stamp(11, 15, p =>
            {
                p.Poly(0x0284CD, 5, 1, 9, 6, 5, 14, 1, 6);
                p.Poly(0x00D4FE, 5, 1, 7, 6, 5, 13, 1, 6);
                p.Poly(0xF0FFFF, 5, 1, 6, 6, 1, 6);
                p.Poly(0x7CFFFF, 5, 1, 9, 6, 5, 7);
                p.Box(0xFFFFFF, 1, 6, 6, 1);
                p.Outline();
            });
            guard = Stamp(15, 13, p =>
            {
                p.Oval(0x38466A, 7, 6, 6, 3);
                p.Box(0xEAE7EE, 2, 4, 11, 3);
                p.Oval(0x2A5CA3, 7, 6, 4, 5);
                p.Oval(0x15F4FF, 7, 5, 3, 3);
                p.Box(0xFFFFFF, 6, 3, 2, 3);
                p.Box(0x79DFFF, 6, 10, 3, 2);
                p.Outline();
            });
            bullet = Bolt(0x00B7F9, 0x0EFFFF);
            hostile = Bolt(0xC21236, 0xFF351E);
            missile = Stamp(19, 9, p =>
            {
                p.Poly(0xFF6E17, 0, 4, 8, 2, 8, 7);
                p.Box(0xFFFF93, 3, 4, 6, 1);
                p.Box(0x241D48, 7, 1, 7, 7);
                p.Box(0xF74829, 8, 1, 4, 7);
                p.Poly(0xFFBB28, 9, 2, 14, 2, 18, 4, 14, 7, 9, 7);
                p.Box(0xFFFFFF, 10, 3, 5, 2);
            });
            flash = Stamp(17, 17, p =>
            {
                p.Poly(0xffffff, 0, 8, 6, 6, 8, 0, 10, 6, 16, 8, 10, 10, 8, 16, 6, 10);
                p.Line(0xffffff, 4, 4, 12, 12);
                p.Line(0xffffff, 4, 12, 12, 4);
            });
            blast = Stamp(25, 25, p =>
            {
                p.Poly(0xEF331A, 3, 3, 10, 7, 16, 0, 16, 10, 24, 8, 19, 15, 23, 21, 14, 18, 10, 24, 8, 17, 0, 15, 7, 12);
                p.Oval(0xFF711C, 12, 12, 8, 7);
                p.Oval(0xFFC02A, 8, 10, 5, 5);
                p.Oval(0xFFD741, 15, 13, 6, 6);
                p.Oval(0xFFFDEA, 12, 12, 5, 5);
            });

            for (int i = 0; i < 12; i++)
            {
                int mech = i % 3, skin = i / 3;
                pilots[i, 0] = Upload(PilotSprites.Build(mech, 0, false, false, skin));
                pilots[i, 1] = Upload(PilotSprites.Build(mech, 0, true, false, skin));
                pilots[i, 2] = Upload(PilotSprites.Build(mech, 0, false, true, skin));
                pilots[i, 3] = Upload(PilotSprites.Build(mech, 1, false, false, skin));
                pilots[i, 4] = Upload(PilotSprites.Build(mech, -1, false, false, skin));
            }
            for (int i = 0; i < 8; i++)
                for (int f = 0; f < 2; f++)
                {
                    var enemy = EnemySprites.Build(i, f != 0);
                    foes[i, f] = Upload(enemy);
                    damageFlash[i, f] = Upload(enemy, true);
                }
            string[] glyphs = { "75557", "26227", "71747", "71717", "55711", "74717", "74757", "71111", "75757", "75717" };
            for (int i = 0; i < glyphs.Length; i++)
            {
                var p = new PixelStamp(5, 7);
                for (int y = 0; y < 5; y++)
                    for (int x = 0; x < 3; x++) if (((glyphs[i][y] - '0') & (4 >> x)) != 0) p.Dot(0xFFFFFF, x + 1, y + 1);
                digits[i] = Upload(p.Outline());
            }
            sounds = new BattleSounds(owner);
        }

        Texture2D Ring(int rx, int ry, float thickness)
        {
            return Stamp(rx * 2 + 1, ry * 2 + 1, p =>
            {
                p.Oval(0xFFFFFF, rx, ry, rx, ry);
                p.Oval(0, rx, ry, rx - Mathf.RoundToInt(thickness), ry - Mathf.RoundToInt(thickness));
            });
        }

        Texture2D Bolt(int rim, int body)
        {
            return Stamp(13, 7, p =>
            {
                p.Poly(rim, 0, 3, 5, 0, 10, 0, 12, 2, 12, 5, 10, 7, 5, 7);
                p.Oval(body, 7, 3, 4, 2);
                p.Box(0xFFFED0, 4, 3, 6, 1);
                p.Box(0xFFFFFF, 6, 2, 4, 3);
            });
        }

        Texture2D Stamp(int w, int h, Action<PixelStamp> draw)
        {
            var p = new PixelStamp(w, h);
            draw(p);
            return Upload(p);
        }

        Texture2D Upload(PixelStamp sprite, bool solidWhite = false)
        {
            var t = sprite.ToTexture(solidWhite);
            textures.Add(t);
            return t;
        }

        // Center anchors keep HUD and simulation coordinates in agreement. Pixel snapping prevents shimmer.
        static void Sprite(Texture2D image, float x, float y, float width, float height, Color tint, bool flip = false)
        {
            if (width < .5f || height < .5f) return;
            var rect = new Rect(Mathf.Round(x - width * .5f), Mathf.Round(y - height * .5f), Mathf.Round(width), Mathf.Round(height));
            GUI.color = tint;
            if (flip) GUI.DrawTextureWithTexCoords(rect, image, new Rect(1, 0, -1, 1));
            else GUI.DrawTexture(rect, image);
        }

        static void Point(Texture2D image, Vector2 pos, Color tint)
        {
            Sprite(image, pos.x, pos.y, image.width, image.height, tint);
        }

        static void Along(Texture2D image, Vector2 pos, Vector2 direction, float width, float height, Color tint)
        {
            var old = GUI.matrix;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            GUI.matrix = old * Matrix4x4.TRS(pos, Quaternion.Euler(0, 0, angle), Vector3.one);
            Sprite(image, 0, 0, width, height, tint);
            GUI.matrix = old;
        }

        static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public void DrawHero(int mechIndex, float centerX, float centerY, float height, float time, int skin = 0)
        {
            var old = GUI.color;
            float lean = Mathf.Round(Mathf.Sin(time * 3.8f) * height * .011f);
            Sprite(shadow, centerX, centerY + height * .45f, height * 1.02f, height * .12f, Shade);
            var p = pilots[mechIndex+skin*3, time % 3.2f > 3.03f ? 1 : 0];
            Sprite(p, centerX, centerY + lean, height * .95f, height - lean * 2, old);
            GUI.color = old;
        }

        public void Tick(BattleSim current)
        {
            if (sim != current)
            {
                Reset();
                sim = current;
                if (sim != null) sim.Effect += OnEffect;
            }
        }

        public void Reset()
        {
            if (sim != null) sim.Effect -= OnEffect;
            sim = null;
            effectCount = 0;
        }

        public void Dispose()
        {
            Reset();
            foreach (var t in textures) UnityEngine.Object.Destroy(t);
            textures.Clear();
            sounds.Dispose();
        }

        public void Draw(BattleSim battle, int skin = 0)
        {
            if (battle == null) return;
            Tick(battle);
            var old = GUI.color;
            float t = battle.Elapsed;
            foreach (var drop in battle.Pickups)
            {
                var p = drop.Pos;
                var icon = drop.Value > 1 ? coin : crystal;
                // Reduce shimmer and extra draws when there are many unclaimed drops.
                bool detailed = battle.Pickups.Count <= 30 || drop.Magnetic;
                if (detailed) Sprite(shadow, p.x, p.y + 5, 10, 4, Shade);
                float bob = Mathf.Sin(p.x * .15f + t * 5);
                Sprite(icon, p.x, p.y - 2 + bob, icon.width, icon.height, Color.white);
                if (detailed && bob > .92f) Sprite(flash, p.x + 3, p.y - 5, 7, 7, Color.white);
            }
            foreach (var e in battle.Enemies)
            {
                if (e.Warn > 0) DrawWarning(e, t);
                if (e.Spawn > 0)
                {
                    float r = e.Radius + 6 * e.Spawn;
                    Sprite(wave, e.Pos.x, e.Pos.y, r * 2, r * 2, Fade(Red, .8f));
                    Point(crosshair, e.Pos, Color.white);
                }
            }
            foreach (var e in battle.Enemies) DrawFoe(e, t);
            DrawPlayer(battle, skin);
            foreach (var g in battle.Guards) Point(guard, g, Color.white);
            foreach (var s in battle.Shots)
            {
                var glyph = s.Hostile ? hostile : s.Missile ? missile : bullet;
                Along(glyph, s.Pos, s.Velocity, glyph.width, glyph.height, Color.white);
            }
            DrawEffects(t);
            GUI.color = old;
        }

        void DrawPlayer(BattleSim b, int skin)
        {
            Vector2 p = b.Player;
            float t = b.Elapsed;
            Sprite(shadow, p.x, p.y + 10, 35, 11, Shade);
            if (b.Hp == 0 && b.State != BattleState.Won)
            {
                var saved = GUI.matrix;
                GUI.matrix = saved * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, -72), Vector3.one);
                Sprite(pilots[b.Hero+skin*3, 1], 0, 0, 31, 32, new Color(.65f, .6f, .8f));
                GUI.matrix = saved;
                return;
            }
            Sprite(playerRing, p.x, p.y + 10, 41, 15, Cyan);
            if (b.Invincible > 0) Sprite(wave, p.x, p.y, 42, 42, Fade(Cyan, .85f));
            int step = b.Move.sqrMagnitude > .01f ? (int)(t * 12) % 4 : 0;
            int frame = b.Recoil > 0 ? 2 : step == 1 ? 3 : step == 3 ? 4 : 0;
            Color tint = b.HitFlash > 0 ? new Color(1f, .38f, .42f) : Color.white;
            if (b.Invincible > 0 && (int)(t * 15) % 2 == 0) tint.a = .7f;
            Sprite(pilots[b.Hero+skin*3, frame], p.x, p.y - 4 - step % 2, 33, 34, tint, b.Aim.x < 0);
            if (b.Recoil > .04f)
            {
                Vector2 tip = p + b.Aim * 15;
                Sprite(flash, tip.x, tip.y, 12, 12, Cyan);
                Sprite(flash, tip.x, tip.y, 7, 7, Color.white);
            }
        }

        static readonly float[] EnemyScales = { .88f, .84f, 1, .95f, 1f, 1.5f, 1.3f, 1.38f };

        void DrawFoe(Enemy e, float t)
        {
            if (e.Hp <= 0) return;
            int k = e.Kind;
            int frame = ((int)(t * 11) + e.Id) & 1;
            var stamp = foes[k, frame];
            float scale = EnemyScales[k];
            bool flies = k == 0 || k >= 6;
            float lift = flies ? 4 + 1.5f * Mathf.Sin(6 * t + e.Id) : frame;
            float x = e.Pos.x, y = e.Pos.y;
            float width = stamp.width * scale, height = stamp.height * scale;
            if (e.Spawn > 0)
            {
                Sprite(stamp, x, y - lift, width * .72f, height * .72f, Fade(Color.white, .4f), e.Aim.x > 0);
                return;
            }
            Sprite(shadow, x, y + height * .32f, width * .86f, height * .31f, Shade);
            Sprite(stamp, x, y - lift, width, height, Color.white, e.Aim.x > 0);
            if (e.HitFlash > 0)
                Sprite(damageFlash[k, frame], x, y - lift, width, height, Fade(Color.white, e.HitFlash * 7), e.Aim.x > 0);
            if (k < 5 && e.Hp < e.MaxHp)
            {
                float health = (float)e.Hp / e.MaxHp;
                Sprite(Texture2D.whiteTexture, x, y - height * .58f - lift, 20, 3, Shade);
                Sprite(Texture2D.whiteTexture, x - 9 + 9 * health, y - height * .58f - lift, 18 * health, 1, Red);
            }
        }

        void DrawWarning(Enemy e, float time)
        {
            float progress = 1 - e.Warn / e.WarnDuration;
            var tint = Fade(Red, .42f + .22f * progress + .1f * Mathf.Sin(time * 28));
            if (e.Pattern == 0)
            {
                Along(stripe, (e.Pos + e.Target) * .5f, e.Target - e.Pos, (e.Target - e.Pos).magnitude, e.Radius * 2, tint);
            }
            else if (e.Pattern == 2)
            {
                Sprite(danger, e.Target.x, e.Target.y, 52, 52, tint);
                Sprite(wave, e.Target.x, e.Target.y, 52, 52, Red);
                Sprite(wave, e.Target.x, e.Target.y, 52 * progress, 52 * progress, Gold);
                Point(crosshair, e.Target, Color.white);
            }
            else
            {
                bool fan = e.Pattern == 1;
                float angle = Mathf.Atan2(e.Aim.y, e.Aim.x);
                for (int a = fan ? -54 : 0; a <= (fan ? 54 : 336); a += fan ? 18 : 24)
                {
                    float f = angle + a * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
                    Along(stripe, e.Pos + dir * 50, dir, 45, 4, tint);
                }
            }
        }
    }
}
