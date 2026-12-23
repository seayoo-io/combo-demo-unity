using System;

namespace ComboAdventure
{
    // Upper left origin. These tiny sprites are drawn once and uploaded as point-filtered textures.
    internal sealed class PixelStamp
    {
        internal const int Ink = 0x10102A;
        internal readonly int Width, Height;
        internal readonly int[] Pixels;
        readonly int[] crossings = new int[64];

        internal PixelStamp(int w, int h)
        {
            Width = w;
            Height = h;
            Pixels = new int[w * h];
        }

        internal void Dot(int rgb, int x, int y)
        {
            if ((uint)x < Width && (uint)y < Height) Pixels[y * Width + x] = rgb;
        }

        internal void Box(int rgb, int x, int y, int w, int h)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++) Dot(rgb, xx, yy);
        }

        internal void Oval(int rgb, int x, int y, int rx, int ry)
        {
            for (int yy = -ry; yy <= ry; yy++)
            {
                double f = yy / (ry + 0.3);
                int span = (int)((rx + 0.4) * Math.Sqrt(1 - f * f));
                Box(rgb, x - span, y + yy, 1 + 2 * span, 1);
            }
        }

        internal void Line(int rgb, int x, int y, int u, int v)
        {
            int steps = Math.Max(Math.Abs(u - x), Math.Abs(v - y));
            if (steps == 0) { Dot(rgb, x, y); return; }
            for (int i = 0; i <= steps; i++)
                Dot(rgb, x + (int)Math.Round(i * (u - x) / (double)steps),
                    y + (int)Math.Round(i * (v - y) / (double)steps));
        }

        internal void Poly(int rgb, params int[] xy)
        {
            int lo = Height, hi = -1;
            for (int i = 1; i < xy.Length; i += 2)
            {
                lo = Math.Min(lo, xy[i]);
                hi = Math.Max(hi, xy[i]);
            }
            for (int y = lo; y <= hi; y++)
            {
                int n = 0;
                for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
                {
                    int ya = xy[i + 1], yb = xy[j + 1];
                    if ((ya > y) == (yb > y)) continue;
                    crossings[n++] = xy[i] + (int)Math.Round((y - ya) * (xy[j] - xy[i]) / (double)(yb - ya));
                }
                Array.Sort(crossings, 0, n);
                for (int i = 0; i + 1 < n; i += 2)
                    Box(rgb, crossings[i], y, crossings[i + 1] - crossings[i] + 1, 1);
            }
        }

        internal PixelStamp Outline()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (Pixels[y * Width + x] != 0) continue;
                    if (Filled(x - 1, y) || Filled(x + 1, y) || Filled(x, y - 1) || Filled(x, y + 1))
                        Pixels[y * Width + x] = -1;
                }
            for (int i = 0; i < Pixels.Length; i++)
                if (Pixels[i] == -1) Pixels[i] = Ink;
            return this;
        }

        bool Filled(int x, int y)
        {
            return (uint)x < Width && (uint)y < Height && Pixels[y * Width + x] > 0;
        }
    }
}
