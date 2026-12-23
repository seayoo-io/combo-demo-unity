using System;

namespace ComboAdventure
{
    /// <summary>An original sixteen-bar loop, in eighth notes at 120 bpm.</summary>
    internal static class HarborTheme
    {
        // MIDI pitch. 0 is a rest; sustained notes use the next empty slot.
        static readonly int[,] Melody =
        {
            { 76, 0, 79, 81, 0, 79, 76, 0 },
            { 74, 0, 71, 74, 0, 76, 0, 0 },
            { 72, 0, 76, 79, 0, 76, 72, 0 },
            { 71, 0, 67, 71, 0, 74, 0, 0 },
            { 69, 72, 76, 0, 0, 74, 72, 0 },
            { 67, 72, 74, 0, 76, 0, 79, 0 },
            { 77, 76, 74, 0, 69, 0, 72, 0 },
            { 74, 0, 0, 0, 0, 67, 71, 74 },
            { 76, 0, 79, 81, 0, 84, 83, 79 },
            { 81, 0, 0, 79, 0, 74, 76, 0 },
            { 72, 0, 76, 79, 0, 81, 79, 0 },
            { 76, 0, 74, 71, 0, 0, 67, 0 },
            { 69, 72, 76, 0, 77, 0, 79, 81 },
            { 79, 0, 0, 76, 0, 74, 72, 0 },
            { 74, 77, 76, 74, 0, 69, 72, 0 },
            { 71, 0, 67, 0, 0, 0, 72, 74 }
        };

        static readonly int[,] Chords =
        {
            { 48, 60, 64, 67 }, { 47, 59, 62, 67 },
            { 45, 60, 64, 69 }, { 40, 59, 64, 67 },
            { 41, 57, 60, 65 }, { 40, 55, 60, 64 },
            { 38, 57, 62, 65 }, { 43, 59, 62, 67 }
        };

        internal static float[] Make(int rate)
        {
            int step = rate / 4;
            var pcm = new float[step * Melody.Length];
            var random = new Random(67);
            for (int bar = 0; bar < Melody.GetLength(0); bar++)
                for (int i = 0; i < 8; i++)
                {
                    int start = (bar * 8 + i) * step;
                    int note = Melody[bar, i];
                    if (note > 0)
                    {
                        bool sustain = i < 7 && Melody[bar, i + 1] == 0;
                        int length = sustain ? step * 17 / 10 : step * 8 / 10;
                        Voice(pcm, rate, start, length, note, .235f, true);
                        Voice(pcm, rate, start + step * 3 / 2, length, note, .038f, false);
                    }
                    int chord = bar % 8;
                    Voice(pcm, rate, start, step * 4 / 5, Chords[chord, 1 + (i < 4 ? i : 7 - i) % 3], .087f, false);
                    if (i == 0 || i == 3 || i == 4 || i == 6)
                        Voice(pcm, rate, start, i == 0 ? step * 2 : step * 4 / 5, Chords[chord, 0] + (i == 3 ? 12 : 0), .28f, false);

                    bool kick = i == 0 || i == 4;
                    bool snare = i == 2 || i == 6;
                    float previous = 0;
                    int samples = kick || snare ? step / 2 : step / 8;
                    for (int j = 0; j < samples; j++)
                    {
                        float t = j / (float)samples;
                        float noise = (float)(random.NextDouble() - .5);
                        float v = kick ? (float)Math.Sin((130 - 42 * t) * 2 * Math.PI * j / rate) * .2f
                            : snare ? noise * .25f : (noise - previous) * .08f;
                        pcm[start + j] += v * (1 - t) * (1 - t);
                        previous = noise;
                    }
                }
            return pcm;
        }

        static void Voice(float[] pcm, int rate, int start, int length, int pitch, float volume, bool lead)
        {
            float frequency = 440 * (float)Math.Pow(2, (pitch - 69) / 12.0);
            float step = frequency / rate;
            float phase = 0;
            for (int i = 0; i < length; i++)
            {
                float triangle = 1 - Math.Abs(phase - .5f) * 4;
                float wave = lead ? .72f * triangle + (phase < .5f ? -.17f : .17f) : triangle;
                float a = 1 - i / (float)length;
                float attack = Math.Min(1, i / (rate * .005f));
                pcm[(start + i) % pcm.Length] += volume * wave * attack * a;
                phase += step;
                if (phase >= 1) phase -= 1;
            }
        }
    }
}
