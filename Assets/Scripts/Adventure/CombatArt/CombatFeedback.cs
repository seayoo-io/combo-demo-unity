using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class CombatArt
    {
        struct EffectStamp
        {
            public float Start;
            public Vector2 Position;
            public BattleEffect Effect;
            public int Value;
        }

        // Reuse a bounded set of short-lived animation slots. One simulation tick may hit an entire wave.
        readonly EffectStamp[] effects = new EffectStamp[96];
        int effectCount;

        void OnEffect(BattleEffect kind, Vector2 pos, int value)
        {
            sounds.Play(kind);
            switch (kind)
            {
                case BattleEffect.Hit:
                case BattleEffect.Hurt:
                case BattleEffect.Blast:
                case BattleEffect.Kill:
                case BattleEffect.Collect:
                case BattleEffect.Revive:
                case BattleEffect.LevelUp:
                case BattleEffect.Bomb:
                    if (effectCount >= effects.Length) return;
                    effects[effectCount++] = new EffectStamp
                    {
                        Effect = kind,
                        Position = pos,
                        Value = value,
                        Start = sim.Elapsed
                    };
                    break;
            }
        }

        void DrawEffects(float t)
        {
            for (int i = effectCount - 1; i >= 0; i--)
            {
                var f = effects[i];
                float age = t - f.Start;
                if (age >= .48f)
                {
                    effects[i] = effects[--effectCount];
                    continue;
                }

                float progress = age / .48f, alpha = 1 - progress * progress;
                Vector2 p = f.Position;
                switch (f.Effect)
                {
                    case BattleEffect.Hurt:
                    case BattleEffect.Hit:
                        bool hurt = f.Effect == BattleEffect.Hurt;
                        if (age < .12f)
                        {
                            float width = 31 - age * 145;
                            Sprite(flash, p.x, p.y, width, width, hurt ? Red : Gold);
                            Sprite(flash, p.x, p.y, width * .59f, width * .59f, Color.white);
                        }
                        if (ShowDamage)
                        {
                            float rise = Mathf.Min(p.y - 30, 16 + progress * 15);
                            Number(f.Value, p.x + 6, p.y - rise, Fade(hurt ? Red : Color.white, alpha));
                        }
                        break;
                    case BattleEffect.Kill:
                        float radius = f.Value >= 5 ? 44 : f.Value == 2 ? 23 : 14;
                        if (age < .24f)
                        {
                            float size = radius * (1 + Mathf.Sin(age * 12f));
                            Sprite(blast, p.x, p.y, size, size, Fade(Color.white, Mathf.Clamp01(2 - age * 8)));
                        }
                        Scatter(p, radius, progress, Gold);
                        break;
                    case BattleEffect.Collect:
                        float sparkle = 16 * (1 - progress);
                        Sprite(flash, p.x, p.y, sparkle, sparkle, Fade(Cyan, alpha));
                        break;
                    default:
                        bool bomb = f.Effect == BattleEffect.Bomb;
                        bool pulse = f.Effect == BattleEffect.Blast;
                        float diameter = (bomb || pulse ? f.Value * 2 : 80) * (1 - alpha * alpha);
                        Color tint = bomb ? Red : pulse ? Cyan : Gold;
                        Sprite(wave, p.x, p.y, diameter, diameter, Fade(tint, 1 - progress));
                        if (age < .18f) Sprite(danger, p.x, p.y, diameter, diameter, Fade(tint, .27f));
                        Scatter(p, diameter * .45f, progress, tint);
                        break;
                }
            }
        }

        void Scatter(Vector2 p, float radius, float progress, Color color)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.0472f + p.y;
                float travel = (1 + progress) * (i % 2 == 0 ? .48f : .88f) * radius;
                float x = p.x + Mathf.Cos(angle) * travel;
                float y = p.y + Mathf.Sin(angle) * travel - 20 * progress * (1 - progress);
                float size = (i % 2 == 0 ? 5 : 3) * (1 - progress);
                Sprite(Texture2D.whiteTexture, x, y, size, size, i % 2 == 0 ? color : Color.white);
            }
        }

        void Number(int value, float x, float y, Color color)
        {
            do
            {
                Sprite(digits[value % 10], x, y, 8, 11, color);
                x -= 6;
                value /= 10;
            } while (value > 0);
        }
    }
}
