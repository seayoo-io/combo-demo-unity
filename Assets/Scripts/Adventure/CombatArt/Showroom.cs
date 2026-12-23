using System;
using UnityEngine;

namespace ComboAdventure
{
    internal sealed class Showroom : IDisposable
    {
        const int Ink = PixelHud.Ink, Steel = 0x49628D, Light = 0x94ABCA;
        readonly Texture2D[] bays = new Texture2D[2];

        public void Draw(PixelHud ui, int hero, float time)
        {
            int index = hero == 2 ? 1 : 0;
            int accent = index == 1 ? 0xFFC334 : 0x59FFE1;
            if (bays[index] == null) bays[index] = Build(accent, index == 1).ToTexture();
            var saved = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(46, 50, 166, 134), bays[index]);

            // Charging strips and drifting motes stay clear of the pilot silhouette.
            for (int i = 0; i < 2; i++)
            {
                int x = 57 + 141 * i;
                int step = (int)(time * 7) % 8;
                ui.Fill(new Rect(x, 121 - step * 7, 3, 5), PixelHud.Snow);
                for (int j = 0; j < 4; j++)
                {
                    float u = (time * .28f + i * .12f + j * .25f) % 1;
                    int dx = (i == 0 ? 1 : -1) * (12 + j * 8);
                    ui.Fill(new Rect(x + dx, 148 - Mathf.Round(80 * u), 2, 2), accent, 3 * u * (1 - u));
                }
            }
            GUI.color = saved;
        }

        PixelStamp Build(int accent, bool amber)
        {
            var p = new PixelStamp(166, 134);
            int glow = amber ? 0xB26B37 : 0x1589A3;
            p.Box(0x111F42, 0, 0, 166, 134);
            p.Poly(0x233660, 44, 0, 122, 0, 150, 100, 16, 100);
            p.Oval(0x2E4976, 83, 62, 58, 51);
            p.Oval(0x385887, 83, 60, 48, 45);
            for (int y = 12; y < 96; y += 10) p.Box(0x2A426C, 21, y, 124, 1);
            p.Box(Ink, 0, 94, 166, 40);
            p.Box(Steel, 0, 98, 166, 36);
            for (int i = -5; i <= 5; i++) p.Line(0x24345C, 83 + i * 16, 98, 83 + i * 34, 133);
            p.Box(0x253962, 0, 115, 166, 2);

            // Paint one steel girder and reflect the hardware across the bay.
            p.Poly(Ink, 0, 0, 53, 0, 42, 11, 27, 11, 21, 20, 21, 90, 9, 105, 0, 105);
            p.Poly(Steel, 0, 0, 49, 0, 40, 8, 26, 8, 17, 19, 17, 88, 6, 99, 0, 99);
            p.Box(0x203355, 0, 10, 7, 79);
            p.Line(Light, 17, 19, 26, 8);
            p.Box(Light, 17, 19, 1, 66);
            p.Box(glow, 25, 2, 17, 4);
            p.Box(accent, 26, 2, 15, 2);
            p.Box(Ink, 9, 20, 7, 59);
            for (int i = 0; i < 8; i++)
            {
                p.Box(glow, 10, 22 + i * 7, 5, 5);
                p.Box(accent, 11, 22 + i * 7, 3, 4);
            }
            for (int i = 0; i < 5; i++)
                p.Poly(PixelHud.Gold, 5 + i * 6, 133, 10 + i * 6, 128, 13 + i * 6, 128, 8 + i * 6, 133);
            for (int y = 0; y < 134; y++)
                for (int x = 0; x < 83; x++)
                    p.Pixels[y * 166 + 165 - x] = p.Pixels[y * 166 + x];

            p.Oval(Ink, 83, 116, 67, 16);
            p.Oval(0x263657, 83, 115, 65, 14);
            p.Oval(glow, 83, 114, 65, 13);
            p.Oval(accent, 83, 113, 65, 12);
            p.Oval(Ink, 83, 111, 66, 12);
            p.Oval(Light, 83, 108, 65, 13);
            p.Oval(Steel, 83, 108, 62, 12);
            p.Oval(Ink, 83, 108, 56, 10);
            p.Oval(accent, 83, 108, 54, 9);
            p.Oval(0x627EAA, 83, 108, 50, 8);
            for (int i = -2; i <= 2; i++)
            {
                int x = 76 + i * 24, y = 121 - i * i;
                p.Box(Ink, x, y, 14, 7);
                p.Box(Steel, x + 1, y, 12, 6);
                p.Box(Light, x + 1, y, 12, 1);
                p.Box(accent, x + 3, y + 3, 8, 2);
            }
            return p;
        }

        public void Dispose()
        {
            foreach (var bay in bays)
                if (bay != null) UnityEngine.Object.Destroy(bay);
        }
    }
}
