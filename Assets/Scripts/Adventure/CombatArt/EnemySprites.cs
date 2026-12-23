namespace ComboAdventure
{
    internal static class EnemySprites
    {
        const int Ink = PixelStamp.Ink;
        const int Dark = 0x29253D, Mid = 0x50516F, Light = 0x9294AA, Edge = 0xE1D8E1;
        const int Red = 0xF52238, Maroon = 0x8D1A37, Gold = 0xFF962B, White = 0xFFFFCD;

        internal static PixelStamp Build(int kind, bool alt)
        {
            switch (kind)
            {
                case 0: return Bee(alt);
                case 1: return Walker(alt, false);
                case 2: return Tank(alt, false);
                case 3: return Turret(alt);
                case 4: return Walker(alt, true);
                case 5: return Tank(alt, true);
                case 6: return Sentinel(alt, false);
                default: return Sentinel(alt, true);
            }
        }

        static void Eye(PixelStamp p, int x, int y, int r)
        {
            p.Oval(Ink, x, y, r + 1, r + 1);
            p.Oval(Maroon, x, y, r, r);
            p.Oval(Red, x, y, r - 1, r - 1);
            p.Oval(Gold, x, y, r - 2, r - 2);
            p.Box(White, x - 1, y - 1, 2, 2);
        }

        static void Head(PixelStamp p, int x, int y)
        {
            p.Box(Ink, x - 7, y - 5, 15, 12);
            p.Box(Dark, x - 6, y - 6, 13, 12);
            p.Box(Mid, x - 6, y - 5, 13, 7);
            p.Box(Light, x - 5, y - 6, 11, 3);
            p.Box(Edge, x - 4, y - 6, 8, 1);
            p.Box(Light, x - 6, y - 4, 1, 5);
            p.Box(Red, x + 5, y, 1, 2);
            Eye(p, x - 2, y, 3);
        }

        static PixelStamp Bee(bool alt)
        {
            var p = new PixelStamp(31, 25);
            p.Box(Dark, 13, 15, 5, 4);
            p.Oval(Gold, 15, 19, 2, alt ? 1 : 3);
            p.Box(White, 15, 18, 1, alt ? 2 : 4);
            int a = alt ? 10 : 1;
            for (int k = -1; k <= 1; k += 2)
            {
                p.Poly(Edge, 15 + k * 5, 10, 15 + k * 10, a + 1, 15 + k * 14, a, 15 + k * 13, a + 4, 15 + k * 7, 12);
                p.Line(White, 15 + k * 12, a + 1, 15 + k * 7, 9);
            }
            Head(p, 15, 11);
            return p.Outline();
        }

        static PixelStamp Walker(bool alt, bool armored)
        {
            var p = new PixelStamp(35, 25);
            for (int k = -1; k <= 1; k += 2)
                for (int j = 0; j < 2; j++)
                {
                    int x = 17 + k * (9 + 4 * j), y = 13 - j * 4 + ((alt == (k == 1)) ? 2 : 0);
                    p.Line(Ink, x - k * 5, 12, x, y);
                    p.Box(Dark, x - 2, y, 5, 5);
                    p.Box(Light, x - 2, y, 4, 3);
                    p.Box(Edge, x - 1, y, 3, 1);
                    p.Poly(Mid, x - 1, y + 1, x + 1, y + 1, x + k * 2, y + 8, x, y + 6);
                    p.Line(Dark, x, y + 3, x + k * 2, y + 8);
                }
            Head(p, 17, 10);
            if (armored)
            {
                p.Poly(Maroon, 10, 7, 13, 2, 21, 2, 24, 6, 24, 10, 20, 7);
                p.Box(Red, 13, 2, 8, 3);
                p.Box(Edge, 13, 2, 5, 1);
                for (int k = -1; k <= 1; k += 2)
                {
                    int x = 17 + k * 6;
                    p.Poly(Gold, x - 2, 13, x + 2, 13, x + 2, 16, x - k * 3, 20, x - 2, 16);
                    p.Line(White, x, 13, x - k * 3, 19);
                }
            }
            return p.Outline();
        }

        static PixelStamp Tank(bool alt, bool boss)
        {
            var p = new PixelStamp(51, 37);
            for (int i = 0; i < 2; i++)
            {
                int x = 9 + i * 15, y = 16 + i * 3;
                p.Box(Ink, x, y, 25, 14);
                p.Box(Dark, x + 1, y - 1, 23, 14);
                for (int j = 0; j < 3; j++)
                {
                    p.Oval(Mid, x + 6 + j * 7, y + 6, 3, 4);
                    p.Oval(Ink, x + 6 + j * 7, y + 6, 1, 2);
                }
                p.Box(Light, x + 1, y, 6, 12);
                p.Box(Mid, x + 2, y, 5, 12);
                for (int j = 0; j < 4; j++) p.Box(Dark, x + 1, y + j * 3 + (alt ? 1 : 0), 6, 1);
            }
            p.Poly(Mid, 22, 18, 29, 11, 43, 11, 48, 18, 47, 22, 26, 22);
            p.Poly(Light, 22, 18, 29, 11, 43, 11, 38, 18);
            p.Line(Edge, 22, 18, 29, 11);
            p.Poly(Red, 30, 18, 36, 11, 40, 11, 34, 18);
            p.Box(Dark, 30, 18, 4, 4);
            p.Line(Ink, 40, 11, 40, 4);
            p.Oval(Red, 40, 4, 1, 2);
            p.Dot(White, 40, 3);
            p.Box(Ink, 16, 8, 17, 16);
            p.Box(Dark, 17, 9, 15, 13);
            p.Box(Mid, 17, 10, 14, 8);
            p.Poly(boss ? Red : Light, 17, 10, 23, 5, 35, 5, 36, 10, 31, 13, 17, 13);
            p.Box(Edge, 22, 5, 11, 1);
            p.Box(Edge, 17, 10, 12, 1);
            Eye(p, 23, 16, 4);
            p.Box(Ink, 3, 14, 13, 7);
            p.Box(Mid, 4, 14, 11, 5);
            p.Box(Edge, 5, 14, 9, 1);
            p.Box(Dark, 2, 15, 7, 7);
            p.Box(Light, 3, 15, 5, 2);
            Eye(p, 4, 19, 2);
            p.Box(Dark, 15, 24, 8, 4);
            p.Box(Red, 16, 25, 6, 1);
            if (boss)
            {
                for (int k = 0; k < 2; k++)
                {
                    int x = 10 + 19 * k;
                    p.Poly(Gold, x - 4, 23, x + 6, 23, x + 6, 29, x - 7, 35, x - 3, 28);
                    p.Box(White, x - 4, 23, 9, 1);
                    p.Line(White, x + 4, 28, x - 6, 34);
                    p.Box(Red, x, 25, 4, 2);
                }
                p.Box(Maroon, 32, 9, 11, 10);
                p.Box(Red, 33, 10, 10, 4);
                p.Box(Edge, 34, 10, 8, 1);
                p.Box(Ink, 34, 13, 6, 3);
                p.Box(Gold, 34, 14, 6, 1);
            }
            return p.Outline();
        }

        static PixelStamp Turret(bool alt)
        {
            var p = new PixelStamp(29, 27);
            p.Oval(Dark, 15, 19, 12, 6);
            p.Oval(Mid, 15, 17, 12, 5);
            p.Oval(Light, 15, 16, 11, 4);
            p.Box(Gold, 11, 22, 8, 2);
            Head(p, 15, 10);
            for (int k = 0; k < 2; k++)
            {
                int x = 2 + 18 * k;
                p.Box(Ink, x, 6, 6, 13);
                p.Box(Light, x + 1, 7, 4, 10);
                p.Box(Mid, x + 2, 8, 3, 7);
                p.Box(alt ? Gold : Red, x + 1, 14, 4, 2);
            }
            return p.Outline();
        }

        static PixelStamp Sentinel(bool alt, bool final)
        {
            var p = new PixelStamp(53, 47);
            int hot = final ? 0xFF3AAF : 0xFFE665;
            int shade = final ? 0x9A2183 : 0xDE610F;
            for (int k = -1; k <= 1; k += 2)
            {
                int a = 26 + 22 * k, y = alt ? 4 : 7;
                p.Poly(Mid, 26, 20, a, y, a, 24, 26, 33);
                p.Poly(shade, 26, 20, a, y, a, 14, 26, 27);
                p.Line(hot, 26, 20, a, y);
                p.Poly(Light, 26, 22, a, 20, a, 33, a - 7 * k, 40, a - 3 * k, 30, 26, 26);
                p.Oval(Dark, a - 3 * k, 22, 5, 9);
                p.Oval(Mid, a - 3 * k, 21, 4, 8);
                Eye(p, a - 3 * k, 23, 3);
            }
            p.Oval(Dark, 26, 21, 13, 17);
            p.Oval(Mid, 26, 18, 12, 14);
            p.Oval(Light, 26, 14, 10, 9);
            p.Oval(Edge, 26, 10, 7, 4);
            p.Poly(shade, 14, 14, 26, 19, 38, 14, 36, 29, 26, 36, 16, 29);
            p.Poly(hot, 16, 17, 26, 22, 36, 17, 34, 25, 26, 32, 18, 25);
            Eye(p, 26, 22, 7);
            p.Oval(White, 25, 21, 2, 2);
            if (final)
            {
                p.Poly(shade, 15, 15, 14, 3, 21, 10, 26, 1, 31, 10, 38, 3, 37, 15, 26, 18);
                p.Line(hot, 14, 3, 21, 10); p.Line(hot, 26, 1, 21, 10);
                p.Line(hot, 38, 3, 31, 10); p.Line(hot, 26, 1, 31, 10);
                p.Oval(White, 26, 10, 2, 3);
            }
            p.Poly(hot, 21, 37, 31, 37, 26, alt ? 45 : 41);
            return p.Outline();
        }
    }
}
