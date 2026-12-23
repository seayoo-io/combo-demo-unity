using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class BattleSim
    {
        readonly Stack<Shot> shotPool = new Stack<Shot>(MaxPlayerShots + MaxHostileShots);
        readonly Stack<Pickup> pickupPool = new Stack<Pickup>(MaxDrops);
        int hostileShots;
        float fireIn, missileIn, pulseIn;

        void UpdateWeapons()
        {
            Guards.Clear();
            for (int i = 0; i < Skills[4]; ++i)
            {
                float angle = Elapsed * 200 + i * 360f / Skills[4];
                Vector2 pos = Player + Rotate(Vector2.right, angle) * 32;
                Guards.Add(pos);
                foreach (Enemy e in Enemies)
                {
                    if (e.Spawn > 0 || e.Hp <= 0 || tick < e.NextGuardHit[i]) continue;
                    if ((e.Pos - pos).sqrMagnitude > Square(e.Radius + 5)) continue;
                    DamageEnemy(e, 8);
                    e.NextGuardHit[i] = tick + 30;
                }
            }

            fireIn -= StepSeconds;
            missileIn -= StepSeconds;
            pulseIn -= StepSeconds;
            var target = Nearest(Player);
            if (target == null) return;
            Vector2 delta = target.Pos - Player;
            if (delta.sqrMagnitude > .001f) Aim = delta.normalized;
            if (fireIn <= 0)
            {
                int damage = Mathf.Max(1, Mathf.FloorToInt(Damage[Hero] * (1 + attackLevel * .04f + Skills[0] * .2f) + .5f));
                int spread = Hero == 2 ? 1 : 0;
                for (int i = -spread; i <= spread; i++)
                    EmitShot(Player, Rotate(Aim, 12 * i) * ShotSpeed[Hero], false, damage, 3);
                Recoil = .10f;
                Effect?.Invoke(BattleEffect.Fire, Player, Hero);
                fireIn = Mathf.Max(-StepSeconds, fireIn) + Interval[Hero] / (1 + .15f * Skills[1]);
            }
            if (Skills[3] > 0 && missileIn <= 0)
            {
                for (int i = 0; i < Skills[3]; i++)
                {
                    Vector2 velocity = Rotate(Aim, (2 * i - Skills[3] + 1) * 35f) * 175;
                    EmitShot(Player, velocity, false, 24, 5, target.Id);
                }
                missileIn = 2.5f;
                Effect?.Invoke(BattleEffect.Missile, Player, Skills[3]);
            }
            if (Skills[5] > 0 && pulseIn <= 0 && delta.sqrMagnitude <= Square(60 + target.Radius))
            {
                pulseIn = 4;
                Effect?.Invoke(BattleEffect.Blast, Player, 60);
                foreach (var e in Enemies)
                    if (e.Hp > 0 && e.Spawn <= 0 && (e.Pos - Player).sqrMagnitude <= Square(60 + e.Radius))
                        DamageEnemy(e, 15 * Skills[5]);
            }
        }

        Enemy Nearest(Vector2 pos, int preferred = 0)
        {
            float best = float.MaxValue;
            Enemy selected = null;
            foreach (Enemy e in Enemies)
            {
                if (e.Spawn > 0 || e.Hp <= 0) continue;
                if (e.Id == preferred) return e;
                float d = (e.Pos - pos).sqrMagnitude;
                // The list preserves spawn order for equal-distance targets.
                if (d >= best) continue;
                selected = e;
                best = d;
            }
            return selected;
        }

        void EmitShot(Vector2 pos, Vector2 velocity, bool hostile, int damage, float radius, int targetId = 0)
        {
            if (hostile ? hostileShots >= MaxHostileShots : Shots.Count - hostileShots >= MaxPlayerShots) return;
            Shot s = shotPool.Count > 0 ? shotPool.Pop() : new Shot();
            s.Hostile = hostile;
            s.Missile = targetId > 0;
            s.TargetId = targetId;
            s.Velocity = velocity;
            s.Damage = damage;
            s.Radius = radius;
            s.Pos = pos;
            s.HitsLeft = hostile || s.Missile ? 1 : 1 + Skills[2];
            System.Array.Clear(s.HitIds, 0, 4);
            if (hostile) ++hostileShots;
            Shots.Add(s);
        }

        void UpdateShots()
        {
            for (int i = Shots.Count - 1; i >= 0; --i)
            {
                Shot s = Shots[i];
                if (s.Missile)
                {
                    Enemy target = Nearest(s.Pos, s.TargetId);
                    if (target != null)
                    {
                        s.TargetId = target.Id;
                        Vector2 aim = (target.Pos - s.Pos).normalized;
                        s.Velocity = Vector2.MoveTowards(s.Velocity, aim * 175, 1300 * StepSeconds);
                    }
                }
                Vector2 start = s.Pos;
                s.Pos += s.Velocity * StepSeconds;
                if (s.Hostile)
                {
                    if (Intersects(start, s.Pos, Player, s.Radius + PlayerRadius))
                    {
                        Hurt(s.Damage);
                        s.HitsLeft = 0;
                    }
                }
                else
                {
                    foreach (Enemy e in Enemies)
                    {
                        if (e.Spawn > 0 || e.Hp <= 0) continue;
                        if (!Intersects(start, s.Pos, e.Pos, s.Radius + e.Radius)) continue;
                        if (System.Array.IndexOf(s.HitIds, e.Id) >= 0) continue;
                        DamageEnemy(e, s.Damage);
                        s.HitIds[--s.HitsLeft] = e.Id;
                        if (s.HitsLeft == 0) break;
                    }
                }
                if (s.HitsLeft <= 0 || s.Pos.x < 0 || s.Pos.x > 480 || s.Pos.y < 25 || s.Pos.y > 270)
                    RemoveShot(i);
            }
            for (int i = Enemies.Count - 1; i >= 0; --i)
            {
                Enemy e = Enemies[i];
                if (e.Hp > 0) continue;
                Enemies.RemoveAt(i);
                if (e != Boss) enemyPool.Push(e);
            }
        }

        void RemoveShot(int index)
        {
            Shot s = Shots[index];
            if (s.Hostile) --hostileShots;
            shotPool.Push(s);
            Shots.RemoveAt(index);
        }

        void DamageEnemy(Enemy e, int amount)
        {
            e.Hp = Mathf.Max(0, e.Hp - amount);
            e.HitFlash = .1f;
            Effect?.Invoke(BattleEffect.Hit, e.Pos, amount);
            if (e.Hp != 0) return;
            ++Kills;
            BestCombo = Mathf.Max(BestCombo, ++Combo);
            lastKillTick = tick;
            Effect?.Invoke(BattleEffect.Kill, e.Pos, e.Kind);
            if (e == Boss) return;
            int value = e.Kind == 2 ? 3 : 1;
            // Merge nearby drops and preserve all XP when the arena is crowded.
            Pickup nearest = null;
            float distance = float.MaxValue;
            foreach (Pickup p in Pickups)
            {
                float d = (p.Pos - e.Pos).sqrMagnitude;
                if (d >= distance) continue;
                distance = d;
                nearest = p;
            }
            if (nearest != null && (Pickups.Count >= MaxDrops || distance < Square(25)))
            {
                nearest.Value += value;
                return;
            }
            Pickup drop = pickupPool.Count == 0 ? new Pickup() : pickupPool.Pop();
            drop.Pos = e.Pos;
            drop.Magnetic = false;
            drop.Value = value;
            Pickups.Add(drop);
        }

        void CollectDrops()
        {
            for (int i = Pickups.Count - 1; i >= 0; --i)
            {
                Pickup p = Pickups[i];
                if ((Player - p.Pos).sqrMagnitude <= Square(30 + Skills[7] * 20)) p.Magnetic = true;
                if (!p.Magnetic) continue;
                p.Pos = Vector2.MoveTowards(p.Pos, Player, 220 * StepSeconds);
                if ((Player - p.Pos).sqrMagnitude > Square(9)) continue;
                Xp += p.Value;
                Effect?.Invoke(BattleEffect.Collect, p.Pos, p.Value);
                Pickups.RemoveAt(i);
                pickupPool.Push(p);
            }
        }

        static bool Intersects(Vector2 start, Vector2 end, Vector2 center, float radius)
        {
            Vector2 path = end - start;
            float t = path.sqrMagnitude < .0001f ? 0 : Mathf.Clamp01(Vector2.Dot(center - start, path) / path.sqrMagnitude);
            return (center - (start + path * t)).sqrMagnitude <= radius * radius;
        }

        static float Square(float v) => v * v;

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float angle = Mathf.Deg2Rad * degrees;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
