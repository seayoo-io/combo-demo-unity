using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class BattleSim
    {
        // Pursuer, runner, armor, turret, charger, then one boss per stage.
        static readonly int[] BaseHealth = { 14, 10, 65, 24, 32, 900, 1100, 1300 };
        static readonly int[] ContactDamage = { 10, 8, 18, 12, 20, 20, 20, 20 };
        static readonly float[] EnemySpeed = { 30, 56, 18, 20, 28, 32, 27, 24 };
        static readonly float[] EnemyRadius = { 8, 7, 14, 10, 10, 22, 22, 22 };
        static readonly int[] WeightTotals = { 50, 70, 90, 100 };
        readonly Stack<Enemy> enemyPool = new Stack<Enemy>(MaxEnemies);
        int nextId;

        void SpawnWave()
        {
            if (tick == BossTime * 60) StartBoss();
            if (tick >= BossTime * 60 || (tick - 1) % 60 != 0) return;
            // First minute: staggered sentries teach dodging before the mixed waves.
            int seconds = (tick - 1) / 60;
            if (seconds > 0 && seconds < 60 && seconds % 12 == 0 && Enemies.Count < MaxEnemies)
            {
                var sentry = Spawn(3);
                sentry.AttackIn = .35f;
            }
            // Maintain 5–8 threats at each check. A fast build should always have targets.
            int phase = seconds / 30;
            int baseline = seconds % 2 == 0 ? phase + 1 : 0;
            // Daily waves use a fixed schedule and a separate RNG for enemy types.
            int count = waveRng == null ? Mathf.Max(baseline, 5 + phase - Enemies.Count)
                : seconds == 0 ? 5 : baseline;
            for (int i = 0; i < count; i++)
            {
                int roll = (waveRng ?? rng).Next(WeightTotals[phase]);
                if (Enemies.Count >= MaxEnemies) continue;
                int kind = roll < 50 ? 0 : roll < 70 ? 1 : roll < 80 ? 2 : roll < 90 ? 3 : 4;
                Spawn(kind);
            }
        }

        void StartBoss()
        {
            for (int i = Shots.Count - 1; i >= 0; --i)
                if (Shots[i].Hostile) RemoveShot(i);
            Boss = Spawn(5 + Stage);
            Effect?.Invoke(BattleEffect.BossEnter, Boss.Pos, Stage);
        }

        Enemy Spawn(int kind)
        {
            var e = enemyPool.Count == 0 ? new Enemy() : enemyPool.Pop();
            e.Id = ++nextId;
            e.Kind = kind;
            e.Radius = EnemyRadius[kind];
            e.Hp = e.MaxHp = kind >= 5 ? BaseHealth[kind] : Mathf.RoundToInt(BaseHealth[kind] * (1f + .2f * Stage));
            e.Spawn = kind >= 5 ? 1f : .6f;
            e.AttackIn = kind >= 5 ? 1.5f : 1.2f + (float)rng.NextDouble();
            e.Warn = e.WarnDuration = e.Dash = e.HitFlash = 0;
            e.Pattern = 0;
            System.Array.Clear(e.NextGuardHit, 0, 3);
            for (int attempt = 0; ; ++attempt)
            {
                if (attempt == 10)
                {
                    e.Pos = new Vector2(Player.x < 240 ? 444 : 36, Player.y < 145 ? 233 : 57);
                    break;
                }
                int side = rng.Next(kind == 1 ? 2 : 4);
                e.Pos = side < 2
                    ? new Vector2(side == 0 ? 20 : 460, rng.Next(45, 246))
                    : new Vector2(rng.Next(28, 453), side == 2 ? 44 : 246);
                if ((Player - e.Pos).sqrMagnitude < 80 * 80) continue;
                bool clear = true;
                foreach (var other in Enemies)
                    if ((other.Pos - e.Pos).sqrMagnitude < 36 * 36) clear = false;
                if (clear) break;
            }
            e.Aim = (Player - e.Pos).normalized;
            e.Target = Player;
            Enemies.Add(e);
            return e;
        }

        void UpdateEnemies()
        {
            for (int i = 0; i < Enemies.Count; ++i)
            {
                var e = Enemies[i];
                e.HitFlash = Mathf.Max(0, e.HitFlash - StepSeconds);
                if (e.Spawn > 0)
                {
                    e.Spawn = Mathf.Max(0, e.Spawn - StepSeconds);
                    continue;
                }
                if (e.Dash > 0)
                {
                    e.Dash = Mathf.Max(0, e.Dash - StepSeconds);
                    e.Pos = Vector2.MoveTowards(e.Pos, e.Target, 235 * StepSeconds);
                    if ((e.Pos - e.Target).sqrMagnitude < .1f) e.Dash = 0;
                }
                else if (e.Warn > 0)
                {
                    e.Warn = Mathf.Max(0, e.Warn - StepSeconds);
                    if (e.Warn == 0) ResolveAttack(e);
                }
                else
                {
                    Pursue(e);
                    Separate(e, i);
                }
                if ((Player - e.Pos).sqrMagnitude <= Square(PlayerRadius + e.Radius)) Hurt(ContactDamage[e.Kind]);
            }
        }

        void Pursue(Enemy e)
        {
            Vector2 delta = Player - e.Pos;
            e.Aim = delta.sqrMagnitude > .001f ? delta.normalized : Vector2.right;
            bool ranged = e.Kind == 3 || e.Kind >= 6;
            if (!ranged || delta.sqrMagnitude > 100 * 100)
                e.Pos += e.Aim * (EnemySpeed[e.Kind] * StepSeconds);
            if (e.Kind < 3) return;
            e.AttackIn -= StepSeconds;
            if (e.AttackIn > 0) return;
            e.Target = Player;
            switch (e.Kind)
            {
                case 3:
                    EmitShot(e.Pos, e.Aim * 88, true, 12, 3);
                    e.AttackIn = 3;
                    return;
                case 4:
                case 5:
                    e.Target = ClampPosition(e.Pos + e.Aim * (delta.magnitude + 60));
                    e.Warn = e.Kind == 4 ? .8f : 1;
                    e.AttackIn = e.Kind == 4 ? 4 : 3;
                    break;
                case 6:
                    e.Pattern = 1;
                    e.Warn = .7f;
                    e.AttackIn = 3;
                    break;
                case 7:
                    e.Pattern = e.Pattern == 2 ? 3 : 2;
                    e.Warn = .85f;
                    e.AttackIn = e.Hp * 2 < e.MaxHp ? 1.7f : 2.5f;
                    break;
            }
            e.WarnDuration = e.Warn;
            Effect?.Invoke(BattleEffect.Warn, e.Pos, e.Pattern);
        }

        void ResolveAttack(Enemy e)
        {
            switch (e.Pattern)
            {
                case 0:
                    e.Dash = (e.Target - e.Pos).magnitude / 235f;
                    break;
                case 1:
                    for (int a = -54; a <= 54; a += 18)
                        EmitShot(e.Pos, Rotate(e.Aim, a) * 100, true, 20, 4);
                    break;
                case 2:
                    Effect?.Invoke(BattleEffect.Bomb, e.Target, 26);
                    if ((Player - e.Target).sqrMagnitude <= Square(26 + PlayerRadius)) Hurt(20);
                    break;
                case 3:
                    for (int a = 0; a < 360; a += 24)
                        EmitShot(e.Pos, Rotate(e.Aim, a) * 88, true, 20, 4);
                    break;
            }
        }

        // Keep swarms readable. Boss telegraphs and charging enemies must not drift.
        void Separate(Enemy e, int index)
        {
            if (e.Kind < 5)
            {
                for (int j = 0; j < index; j++)
                {
                    var other = Enemies[j];
                    if (other.Spawn > 0) continue;
                    Vector2 delta = e.Pos - other.Pos;
                    float gap = (e.Radius + other.Radius) * .92f;
                    if (delta.sqrMagnitude >= gap * gap) continue;
                    var axis = delta.sqrMagnitude > .01f ? delta.normalized : Vector2.up;
                    e.Pos += axis * ((gap - delta.magnitude) * .4f);
                }
            }
            e.Pos = ClampPosition(e.Pos);
        }

        void Hurt(int amount)
        {
            if (tick < invincibleUntil || Hp == 0) return;
            Hp = Mathf.Max(0, Hp - amount);
            HitFlash = .15f;
            invincibleUntil = tick + 39;
            Effect?.Invoke(BattleEffect.Hurt, Player, amount);
        }
    }
}
