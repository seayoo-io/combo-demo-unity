using System;
using System.Collections.Generic;
using UnityEngine;

namespace ComboAdventure
{
    public enum BattleState { Running, Choosing, Down, Won, Lost, Timeout }
    public enum BattleEffect
    {
        Fire, Hit, Kill, Hurt, Collect, LevelUp, Blast, Bomb, Revive, BossEnter,
        Missile, Warn, Win, Lose
    }

    // Positions in logical pixels, origin at top-left. All timers count down in seconds.
    public sealed class Enemy
    {
        public int Id, Kind, Hp, MaxHp, Pattern;
        public Vector2 Pos, Aim, Target;
        public float Radius, Spawn, HitFlash, Dash, Warn, WarnDuration;
        internal float AttackIn;
        internal readonly int[] NextGuardHit = new int[3];
    }

    public sealed class Shot
    {
        public Vector2 Pos, Velocity;
        public bool Hostile, Missile;
        public float Radius;
        internal int Damage, HitsLeft, TargetId;
        internal readonly int[] HitIds = new int[4];
    }

    public sealed class Pickup
    {
        public Vector2 Pos;
        public int Value;
        public bool Magnetic;
    }

    /// <summary>One isolated, seeded run. Only Step advances simulation time.</summary>
    public sealed partial class BattleSim
    {
        public const float StepSeconds = 1f / 60f;
        public const float PlayerRadius = 7f;
        public const int Duration = 180, BossTime = 120;
        const int MaxEnemies = 80, MaxPlayerShots = 160, MaxHostileShots = 120, MaxDrops = 28;

        public static readonly string[] SkillNames =
            { "强化弹头", "快速装填", "弹体穿透", "追踪导弹", "环绕护卫", "电磁脉冲", "紧急修复", "磁力牵引" };
        public static readonly string[] SkillDescriptions =
        {
            "基础伤害 +20%", "射击频率 +15%", "额外穿透 1 个目标", "每 2.5 秒多射 1 枚导弹",
            "增加 1 架环绕护卫", "每 4 秒范围伤害 +15", "生命上限和当前生命 +15", "拾取范围 +20"
        };
        public static readonly string[] StageNames = { "晨光基地", "风暴峡谷", "星环核心" };
        public static readonly string[] BossNames = { "破城者", "风眼", "守门人" };
        public static readonly string[] HeroNames = { "蓝星", "迅翼", "铁甲" };

        internal static readonly int[] HeroHealth = { 100, 80, 140 };
        internal static readonly float[] Speed = { 90f, 106f, 76f };
        static readonly int[] Damage = { 14, 8, 14 };
        static readonly float[] ShotSpeed = { 280f, 320f, 260f };
        static readonly float[] Interval = { .35f, .18f, .65f };

        public int Stage { get; }
        public int Hero { get; }
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public int Kills { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int Score => Kills * 10 + tick / 60 * 2 + BestCombo * 5 + (State == BattleState.Won ? 500 : 0);
        public int Parts => IsDebug ? 0 : Kills / 3 + tick / 600 + (State == BattleState.Won ? 30 : 0);
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int NextXp => 5 + 2 * (Level - 1);
        public float Elapsed => tick / 60f;
        public float Remaining => Duration - Elapsed;
        public bool Revived { get; private set; }
        public bool IsDebug { get; private set; }
        public BattleState State { get; private set; }
        public Vector2 Player { get; private set; } = new Vector2(240, 145);
        public Vector2 Aim { get; private set; } = Vector2.right;
        public Vector2 Move { get; private set; }
        public float Invincible => Mathf.Max(0, invincibleUntil - tick) / 60f;
        public float HitFlash { get; private set; }
        public float Recoil { get; private set; }
        public Enemy Boss { get; private set; }

        public readonly List<Enemy> Enemies = new List<Enemy>(MaxEnemies + 1);
        public readonly List<Shot> Shots = new List<Shot>(MaxPlayerShots + MaxHostileShots);
        public readonly List<Pickup> Pickups = new List<Pickup>(MaxDrops);
        public readonly List<Vector2> Guards = new List<Vector2>(3);
        public readonly int[] Skills = new int[8];
        public readonly List<int> Choices = new List<int>(3);
        public event Action<BattleEffect, Vector2, int> Effect;

        // Keep RNG independent of engine rendering, UI animations and SDK code.
        readonly System.Random rng, waveRng;
        readonly int[] deck = new int[8];
        readonly int attackLevel;
        int tick, lastKillTick, invincibleUntil;

        public BattleSim(int stage, int hero, int attackLevel, int healthLevel, int seed, bool fixedWaves = false)
        {
            Stage = Mathf.Clamp(stage, 0, 2);
            Hero = Mathf.Clamp(hero, 0, 2);
            this.attackLevel = Mathf.Clamp(attackLevel, 0, 5);
            rng = new System.Random(seed);
            if (fixedWaves) waveRng = new System.Random(seed);
            MaxHp = Hp = Mathf.RoundToInt(HeroHealth[Hero] * (1 + .04f * Mathf.Clamp(healthLevel, 0, 5)));
        }

        public void Step(Vector2 move)
        {
            if (State != BattleState.Running) return;
            tick++;
            if (tick - lastKillTick > 120) Combo = 0;
            HitFlash = Mathf.Max(0, HitFlash - StepSeconds);
            Recoil = Mathf.Max(0, Recoil - StepSeconds);
            Move = Vector2.ClampMagnitude(move, 1);
            Player = ClampPosition(Player + Move * (Speed[Hero] * StepSeconds));
            SpawnWave();
            UpdateEnemies();
            UpdateWeapons();
            UpdateShots();
            CollectDrops();

            // All three outcomes can occur during one tick. Never settle more than once.
            if (Boss != null && Boss.Hp <= 0) Finish(BattleState.Won);
            else if (tick >= Duration * 60) Finish(BattleState.Timeout);
            else if (Hp <= 0) Down();
            else OfferSkills();
        }

        static Vector2 ClampPosition(Vector2 pos)
        {
            return new Vector2(Mathf.Clamp(pos.x, 14, 466), Mathf.Clamp(pos.y, 38, 252));
        }

        void Finish(BattleState result)
        {
            State = result;
            Choices.Clear();
            Effect?.Invoke(result == BattleState.Won ? BattleEffect.Win : BattleEffect.Lose, Player, 0);
        }

        void Down()
        {
            Hp = 0;
            if (Revived) Finish(BattleState.Lost);
            else State = BattleState.Down;
        }

        public bool GiveUp()
        {
            if (State != BattleState.Down) return false;
            Finish(BattleState.Lost);
            return true;
        }

        public bool Revive()
        {
            if (State != BattleState.Down || Revived) return false;
            Revived = true;
            float best = -1;
            for (int y = 65; y <= 225; y += 40)
            for (int x = 40; x <= 440; x += 40)
            {
                var pos = new Vector2(x, y);
                float separation = float.MaxValue;
                foreach (var enemy in Enemies)
                    separation = Mathf.Min(separation, (enemy.Pos - pos).magnitude - enemy.Radius);
                if (separation <= best) continue;
                best = separation;
                Player = pos;
            }
            for (int i = Shots.Count - 1; i >= 0; --i)
                if (Shots[i].Hostile && (Player - Shots[i].Pos).sqrMagnitude < 80 * 80) RemoveShot(i);
            Hp = (MaxHp + 1) / 2;
            invincibleUntil = tick + 180;
            HitFlash = 0;
            State = BattleState.Running;
            Effect?.Invoke(BattleEffect.Revive, Player, Hp);
            return true;
        }

        void OfferSkills()
        {
            while (Xp >= NextXp)
            {
                Xp -= NextXp;
                Level++;
                int count = 0;
                for (int i = 0; i < Skills.Length; ++i)
                    if (Skills[i] < 3) deck[count++] = i;
                if (count == 0)
                {
                    Hp = Mathf.Min(MaxHp, Hp + 10);
                    continue;
                }
                while (count > 0 && Choices.Count < 3)
                {
                    int pick = rng.Next(count);
                    Choices.Add(deck[pick]);
                    deck[pick] = deck[--count];
                }
                State = BattleState.Choosing;
                Effect?.Invoke(BattleEffect.LevelUp, Player, Level);
                break;
            }
        }

        public bool Choose(int skillId)
        {
            if (State != BattleState.Choosing || !Choices.Contains(skillId)) return false;
            Choices.Clear();
            Skills[skillId]++;
            if (skillId == 6)
            {
                Hp += 15;
                MaxHp += 15;
            }
            State = BattleState.Running;
            OfferSkills();
            return true;
        }

        // Debug operations always disqualify this run from persistence and reporting.
        public void DebugLevel()
        {
            if (State != BattleState.Running) return;
            IsDebug = true;
            Xp = NextXp;
            OfferSkills();
        }

        public void DebugBoss()
        {
            if (State != BattleState.Running || Boss != null) return;
            IsDebug = true;
            tick = BossTime * 60;
            StartBoss();
        }

        public void DebugDeath()
        {
            if (State != BattleState.Running) return;
            IsDebug = true;
            Down();
        }

        public void DebugWin()
        {
            if (State != BattleState.Running) return;
            IsDebug = true;
            Finish(BattleState.Won);
        }
    }
}
