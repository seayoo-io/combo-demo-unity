using System;
using UnityEngine;

namespace ComboAdventure
{
    // Procedural one-shot arcade sounds. Synthesis is performed only once per session.
    internal sealed class BattleSounds : IDisposable
    {
        const int SampleRate = 22050;
        readonly AudioSource source, music;
        AudioClip theme;
        readonly int clickIndex;
        readonly AudioClip[] bank;
        readonly float[] nextPlay;
        readonly System.Random rng = new System.Random(14);
        internal bool Muted
        {
            get => source == null || source.mute;
            set
            {
                if (source != null) source.mute = value;
                if (music != null) music.mute = value;
            }
        }

        internal BattleSounds(GameObject owner)
        {
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = .38f;
            music = owner.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.spatialBlend = 0;
            music.volume = .26f;
            music.loop = true;
            clickIndex = Enum.GetValues(typeof(BattleEffect)).Length;
            bank = new AudioClip[clickIndex + 1];
            nextPlay = new float[bank.Length];
            bank[clickIndex] = Chime("Adventure_Click", .032f, 660, 990);
            Tone(BattleEffect.Fire, .105f, 980, 180, .09f);
            Tone(BattleEffect.Hit, .065f, 480, 120, .32f);
            Tone(BattleEffect.Kill, .21f, 175, 28, .79f);
            Tone(BattleEffect.Hurt, .30f, 280, 54, .28f);
            Tone(BattleEffect.Missile, .22f, 370, 780, .26f);
            Tone(BattleEffect.Bomb, .41f, 136, 22, .93f);
            Tone(BattleEffect.Blast, .25f, 140, 1360, .23f);
            Tune(BattleEffect.Collect, .055f, 880, 1320);
            Tune(BattleEffect.LevelUp, .09f, 523, 659, 784, 1047);
            Tune(BattleEffect.Revive, .09f, 440, 659, 880, 988, 1319);
            Tune(BattleEffect.BossEnter, .14f, 196, 147, 196, 155, 110);
            Tune(BattleEffect.Warn, .105f, 588, 880);
            Tune(BattleEffect.Win, .11f, 523, 659, 784, 988, 1047, 1319, 1568);
            Tune(BattleEffect.Lose, .16f, 392, 330, 294, 247, 196);
        }

        internal void Music(bool on)
        {
            if (music == null) return;
            if (!on) { music.Pause(); return; }
            if (music.isPlaying) return;
            if (theme == null)
            {
                theme = Create("Harbor Theme", HarborTheme.Make(SampleRate));
                music.clip = theme;
                music.Play();
            }
            else music.UnPause();
        }

        internal void Click()
        {
            if (!Muted && bank[clickIndex] != null) source.PlayOneShot(bank[clickIndex], .86f);
        }

        AudioClip Create(string name, float[] pcm)
        {
            var clip = AudioClip.Create(name, pcm.Length, 1, SampleRate, false);
            if (clip == null || !clip.SetData(pcm, 0))
                Debug.LogWarning("[Adventure] Could not initialize sound " + name);
            return clip;
        }

        void Tone(BattleEffect effect, float duration, float start, float end, float noise)
        {
            float phase = 0, hiss = 0;
            var pcm = new float[(int)(SampleRate * duration)];
            for (int i = 0; i < pcm.Length; i++)
            {
                float t = (float)i / pcm.Length;
                phase += (start + (end - start) * t) * 2 * Mathf.PI / SampleRate;
                hiss = hiss * .54f + (float)(rng.NextDouble() - .5) * .92f;
                float body = Mathf.Sin(phase) * .37f + Mathf.Sin(phase * 2) * .12f;
                pcm[i] = Mathf.Lerp(body, hiss, noise) * (1 - t) * (1 - t) * Mathf.Min(1, i / 27f);
            }
            bank[(int)effect] = Create("Adventure_" + effect, pcm);
        }

        void Tune(BattleEffect effect, float beat, params int[] pitches)
        {
            bank[(int)effect] = Chime("Adventure_" + effect, beat, pitches);
        }

        AudioClip Chime(string name, float beat, params int[] pitches)
        {
            int samples = Mathf.RoundToInt(SampleRate * beat);
            var pcm = new float[samples * (pitches.Length + 1)];
            for (int n = 0; n < pitches.Length; n++)
                for (int i = 0; i < samples * 2; i++)
                {
                    float t = (float)i / (samples * 2);
                    float a = 2 * Mathf.PI * pitches[n] * i / SampleRate;
                    float tone = Mathf.Sin(a) * .34f + Mathf.Sin(a * 3) * .08f;
                    pcm[n * samples + i] += tone * Mathf.Min(1, i / 64f) * (1 - t) * (1 - t);
                }
            return Create(name, pcm);
        }

        internal void Play(BattleEffect effect)
        {
            int i = (int)effect;
            if (Muted || Time.unscaledTime < nextPlay[i] || bank[i] == null) return;
            nextPlay[i] = Time.unscaledTime + (effect == BattleEffect.Collect ? .1f : .055f);
            source.PlayOneShot(bank[i]);
        }

        public void Dispose()
        {
            if (source != null)
            {
                source.Stop();
                UnityEngine.Object.Destroy(source);
            }
            if (music != null)
            {
                music.Stop();
                UnityEngine.Object.Destroy(music);
            }
            if (theme != null) UnityEngine.Object.Destroy(theme);
            foreach (var clip in bank)
                if (clip != null) UnityEngine.Object.Destroy(clip);
        }
    }
}
