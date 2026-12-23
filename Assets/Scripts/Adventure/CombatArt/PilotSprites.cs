namespace ComboAdventure
{
    // Same suit pattern at two scales, with separate poses for steps, recoil and idle blinking.
    internal static class PilotSprites
    {
        const int Ink = PixelStamp.Ink;
        const int White = 0xFFFFF3, Silver = 0xCDC9DA, Metal = 0x8E8BA9, Steel = 0x504968;

        static readonly int[][] Hull =
        {
            new [] { 0x104DAD, 0x147AEC, 0x1FA3FF, 0x26DAFF, 0xACFEFF },
            new [] { 0x0A595F, 0x009887, 0x10C996, 0x49F6BB, 0xC5FFF5 },
            new [] { 0x8D321A, 0xD65110, 0xFF8F0A, 0xFFD63D, 0xFFF29E }
        };
        static readonly int[][] Suit =
        {
            new [] { 0x8D0930, 0xCD0732, 0xFF2148, 0xFF6968 },
            new [] { 0x3B265F, 0x5D38A1, 0x8851E8, 0xBFA0FF },
            new [] { 0x242643, 0x384162, 0x55688F, 0x91A6C0 }
        };

        static readonly int[][] Paint =
        {
            new [] { 0x125694, 0x0085BE, 0x08D6DA, 0x59FFF1, 0xDBFFFF },
            new [] { 0x8E242C, 0xDF4027, 0xFF7326, 0xFFB82F, 0xFFF2B4 },
            new [] { 0x481C96, 0x742FD7, 0xA55BFD, 0xE0A5FF, 0xFFEEFF }
        };

        internal static PixelStamp Build(int mech, int step, bool blink, bool firing, int skin = 0)
        {
            var p = new PixelStamp(76, 80);
            var h = skin == 0 ? Hull[mech] : Paint[skin-1];
            var s = skin == 0 ? Suit[mech] : Suit[skin % 3];
            int knee = step * 3;
            Boot(p, 17 + knee, 75 - (step > 0 ? 3 : 0), s);
            Boot(p, 46 - knee, 74 - (step < 0 ? 3 : 0), s);
            p.Oval(Ink, 65, 17, 8, 12);
            p.Oval(Metal, 65, 17, 7, 11);
            p.Oval(Silver, 65, 14, 7, 7);
            p.Box(White, 62, 6, 6, 3);

            // Far arm.
            p.Oval(Ink, 63, 52, 8, 13);
            p.Oval(h[0], 63, 52, 7, 12);
            p.Oval(h[1], 63, 50, 6, 11);
            p.Oval(h[2], 63, 48, 5, 9);
            if (mech == 1)
            {
                p.Poly(Ink, 15, 29, 1, 16, 2, 39, 11, 56, 21, 48);
                p.Poly(White, 14, 31, 3, 21, 4, 37, 13, 48);
                p.Poly(0x89C6EF, 4, 28, 13, 36, 13, 43, 5, 37);
            }

            p.Poly(Ink, 20, 10, 57, 10, 64, 15, 67, 60, 62, 67, 53, 70, 18, 69, 11, 62, 13, 32);
            p.Poly(s[0], 19, 19, 60, 14, 64, 41, 65, 60, 61, 65, 52, 68, 19, 67, 14, 62);
            p.Poly(s[1], 18, 20, 61, 19, 64, 45, 65, 59, 61, 62, 49, 65, 17, 64, 13, 60);
            p.Poly(s[2], 18, 20, 61, 19, 64, 44, 64, 58, 57, 61, 39, 62, 19, 58, 15, 54);
            p.Poly(s[3], 14, 31, 24, 28, 33, 44, 43, 51, 55, 51, 62, 46, 59, 53, 48, 55, 32, 52, 25, 40, 16, 33);
            p.Box(s[1], 22, 57, 4, 1);
            p.Box(s[1], 21, 53, 2, 1);
            Star(p, 49, 60, 4, White);

            p.Poly(Ink, 17, 10, 58, 10, 63, 16, 62, 45, 57, 52, 40, 53, 32, 50, 28, 43, 26, 36, 23, 33, 15, 31);
            p.Poly(h[2], 18, 11, 57, 11, 62, 16, 61, 45, 56, 51, 39, 51, 33, 49, 29, 42, 27, 35, 23, 32, 15, 30);
            p.Poly(h[3], 21, 11, 57, 11, 61, 15, 59, 21, 33, 17, 23, 26);
            p.Box(h[4], 25, 11, 30, 1);
            p.Poly(h[1], 23, 22, 32, 20, 29, 29, 24, 32, 18, 29);
            p.Poly(h[1], 48, 22, 61, 21, 61, 42, 53, 39, 50, 34);
            p.Poly(h[0], 60, 43, 61, 42, 61, 45, 56, 48);
            p.Poly(h[0], 32, 30, 37, 34, 43, 32, 39, 36, 41, 42, 36, 37, 30, 39, 35, 35);
            p.Box(Ink, 40, blink ? 22 : 19, 5, blink ? 1 : 6);
            if (!blink) p.Dot(0x485273, 40, 19);

            int x = 11 - knee;
            p.Oval(Ink, x + 5, 46, 8, 12);
            p.Oval(Ink, x, 55, 8, 10);
            p.Poly(Ink, x - 8, 53, x - 3, 39, x + 5, 33, x + 12, 41, x + 7, 60, x + 1, 66, x - 6, 64);
            p.Poly(h[1], x - 7, 53, x - 2, 39, x + 5, 35, x + 10, 41, x + 6, 59, x + 1, 64, x - 5, 62);
            p.Poly(h[2], x - 7, 53, x - 2, 39, x + 5, 35, x + 10, 41, x + 6, 51, x + 4, 61, x - 4, 61, x - 7, 59);
            p.Poly(h[3], x - 7, 51, x - 2, 39, x + 4, 35, x + 6, 36, x, 45, x - 1, 53, x - 7, 58);
            p.Line(h[4], x - 4, 45, x, 38);
            if (mech == 2)
            {
                p.Poly(Ink, 3, 44, 11, 35, 21, 35, 26, 41, 25, 50, 15, 50, 9, 55, 3, 54);
                p.Poly(h[1], 4, 44, 11, 36, 21, 36, 25, 41, 24, 49, 15, 49, 9, 54, 4, 53);
                p.Poly(h[3], 4, 44, 11, 36, 21, 36, 25, 41, 14, 41, 7, 49, 4, 49);
                p.Line(h[4], 4, 44, 11, 37);
                p.Box(Steel, 14, 43, 9, 4);
                p.Box(White, 16, 44, 5, 1);
            }

            // Drum with a five point embossed badge.
            p.Oval(Ink, 20, 17, 12, 14);
            p.Oval(Steel, 20, 17, 11, 13);
            p.Box(Metal, 14, 5, 11, 21);
            p.Oval(Silver, 20, 15, 11, 10);
            p.Box(White, 15, 4, 10, 4);
            p.Box(White, 26, 8, 4, 3);
            p.Box(0xEFE3FA, 20, 16, 12, 4);
            p.Oval(Ink, 13, 17, 10, 13);
            p.Oval(Silver, 13, 17, 9, 12);
            p.Oval(Metal, 13, 17, 8, 10);
            p.Oval(Steel, 13, 18, 7, 9);
            p.Oval(Metal, 13, 19, 7, 8);
            Star(p, 13, 18, 7, Steel);
            Star(p, 13, 17, 7, White);
            Star(p, 13, 17, 6, Silver);
            if (mech == 1)
            {
                p.Poly(Ink, 11, 23, 14, 14, 1, 4, 3, 16);
                p.Poly(White, 10, 21, 13, 15, 3, 7, 4, 16);
            }
            if (mech == 1)
            {
                Barrel(p, h, 59, 21, 8, firing);
                Barrel(p, h, 58, 31, 8, firing);
            }
            else Barrel(p, h, 60, 26, mech == 2 ? 13 : 11, firing);
            return p.Outline();
        }

        static void Star(PixelStamp p, int x, int y, int r, int color)
        {
            int a = r / 2, b = r / 3;
            p.Poly(color, x, y - r, x + b, y - b, x + r, y - b, x + a, y + 1, x + r * 2 / 3, y + r, x, y + a,
                x - r * 2 / 3, y + r, x - a, y + 1, x - r, y - b, x - b, y - b);
        }

        static void Boot(PixelStamp p, int x, int y, int[] s)
        {
            p.Box(Ink, x + 1, y - 11, 17, 12);
            p.Box(Ink, x, y - 6, 19, 7);
            p.Box(s[0], x + 2, y - 10, 14, 10);
            p.Box(s[1], x + 1, y - 5, 17, 5);
            p.Box(s[2], x + 4, y - 5, 13, 4);
            p.Box(s[3], x + 6, y - 5, 8, 1);
        }

        static void Barrel(PixelStamp p, int[] h, int x, int y, int r, bool fire)
        {
            if (fire) x -= 4;
            p.Oval(Ink, x - 3, y, r - 2, r + 1);
            p.Oval(h[0], x - 3, y, r - 3, r);
            p.Box(Ink, x - 4, y - r - 1, 10, r * 2 + 3);
            p.Box(h[0], x - 4, y - r, 10, r * 2 + 1);
            p.Box(h[1], x - r + 1, y - 5, r + 6, r);
            p.Box(h[2], x - r, y - 4, r + 4, 6);
            p.Box(h[3], x - r, y - 5, r + 4, 4);
            p.Box(h[4], x - r + 2, y - 8, r + 2, 5);
            p.Box(White, x - r + 3, y - 6, r + 3, 2);
            p.Oval(Ink, x + 5, y, r - 2, r + 1);
            p.Oval(White, x + 5, y, r - 3, r);
            p.Oval(h[4], x + 5, y, r - 4, r - 1);
            p.Oval(h[0], x + 5, y, r - 6, r - 4);
            p.Oval(Ink, x + 4, y, r - 7, r - 5);
            p.Oval(fire ? White : h[1], x + 6, y, r - 7, r - 5);
        }
    }
}
