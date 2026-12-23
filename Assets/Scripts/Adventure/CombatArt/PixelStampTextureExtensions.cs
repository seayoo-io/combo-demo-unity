using UnityEngine;

namespace ComboAdventure
{
    internal static class PixelStampTextureExtensions
    {
        internal static Texture2D ToTexture(this PixelStamp stamp, bool solidWhite = false)
        {
            int w = stamp.Width, h = stamp.Height;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            var data = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int c = stamp.Pixels[y * w + x];
                    if (c == 0) continue;
                    if (solidWhite) c = 0xFFFFFF;
                    data[(h - 1 - y) * w + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            t.SetPixels32(data);
            t.Apply(false, true);
            return t;
        }
    }
}
