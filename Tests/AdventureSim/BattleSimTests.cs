using System;
using System.Collections.Generic;
using ComboAdventure;
using UnityEngine;

internal static class BattleSimTests
{
    static int checks;

    static void Check(bool condition, string context)
    {
        if (!condition) throw new Exception(context);
        ++checks;
    }

    static BattleSim NewRun(int stage = 0, int hero = 0, int seed = 1)
    {
        return new BattleSim(stage, hero, 0, 0, seed);
    }

    static void Step(BattleSim sim, int count)
    {
        for (int i = 0; i < count; ++i) sim.Step(Vector2.zero);
    }

    static void ArenaAndMovement()
    {
        var sim = NewRun();
        Check(sim.Player == new Vector2(240, 145) && sim.Hp == 100, "spawn");
        var origin = sim.Player;
        sim.Step(new Vector2(1, 1));
        Check(Math.Abs((sim.Player - origin).magnitude - 1.5f) < .001f, "diagonal speed");
        Check(sim.Enemies.Count == 5 && sim.Enemies[0].Spawn > 0, "first wave warns");
        Check((sim.Player - sim.Enemies[0].Pos).magnitude >= 80, "spawn distance");
        Step(sim, 30);
        Check(sim.Shots.Count == 0, "cannot shoot unspawned enemy");
        Step(sim, 8);
        Check(sim.Shots.Count == 1, "fires without input");
        for (int i = 0; i < 260; ++i) sim.Step(new Vector2(1, 1));
        Check(sim.Player == new Vector2(466, 252), "arena max bounds");
        for (int i = 0; i < 500; ++i) sim.Step(new Vector2(-1, -1));
        Check(sim.Player == new Vector2(14, 38), "arena min bounds");
        Check(new BattleSim(0, 1, 0, 5, 1).MaxHp == 96, "hull level");
        Check(new BattleSim(0, 2, 0, 99, 1).MaxHp == 168, "hull cap");
    }

    static void DailyWaves()
    {
        var a = new BattleSim(1,1,0,0,2401,true);
        var b = new BattleSim(1,1,0,0,2401,true);
        var c = new BattleSim(1,1,0,0,2410,true);
        bool different = false;
        for (int n=0;n<120*60;n++)
        {
            // Preserve the spawn schedule but vary the player route, skill RNG and surviving enemies.
            if (a.State==BattleState.Choosing) a.Choose(a.Choices[0]);
            if (b.State==BattleState.Choosing) b.Choose(b.Choices[b.Choices.Count-1]);
            if (c.State==BattleState.Choosing) c.Choose(c.Choices[0]);
            a.Enemies.Clear(); c.Enemies.Clear();
            if (n%10==0) b.Enemies.Clear();
            if (n%500==0) b.Pickups.Add(new Pickup { Pos=b.Player, Value=6 });
            if (b.State==BattleState.Choosing) b.Choose(b.Choices[0]);
            a.Step(Vector2.zero);
            b.Step(new Vector2(Mathf.Sin(n),1));
            c.Step(Vector2.zero);
            if(n%60!=0) continue;
            Check(a.Enemies.Count==b.Enemies.Count, "daily wave size");
            for (int i=0;i<a.Enemies.Count;i++)
            {
                Check(a.Enemies[i].Kind==b.Enemies[i].Kind, "daily wave type");
                different |= a.Enemies[i].Kind!=c.Enemies[i].Kind;
            }
        }
        Check(different && a.Boss!=null && b.Boss!=null && b.Level>1, "daily seed and boss");
    }

    static void LevelsAndPicking()
    {
        var sim = NewRun();
        sim.Pickups.Add(new Pickup { Pos = sim.Player, Value = 14 });
        Step(sim, 1);
        Check(sim.State == BattleState.Choosing && sim.Level == 2 && sim.Xp == 9, "overflow retained");
        float frozen = sim.Elapsed;
        Step(sim, 500);
        Check(sim.Elapsed == frozen, "time frozen when choosing");
        Check(!sim.Choose(-1) && sim.Choices.Count == 3, "invalid card rejected");
        Check(new HashSet<int>(sim.Choices).Count == 3, "no duplicate cards");
        int id = sim.Choices[0];
        Check(sim.Choose(id) && sim.Skills[id] == 1, "selected skill applied");
        Check(sim.State == BattleState.Choosing && sim.Level == 3 && sim.Xp == 2, "queued level");
        sim.Choose(sim.Choices[0]);
        Check(sim.State == BattleState.Running && sim.Choices.Count == 0, "resume after last level");
        for (int i = 0; i < 22; ++i)
        {
            sim.DebugLevel();
            id = sim.Choices[0];
            Check(sim.Skills[id] < 3 && sim.Choose(id), "only skills below cap offered");
        }
        foreach (int rank in sim.Skills) Check(rank == 3, "every skill can max");
        Check(sim.IsDebug && sim.MaxHp == 145 && sim.Hp == 145, "repair increases cap and hp");
        sim.DebugLevel();
        Check(sim.State == BattleState.Running && sim.Choices.Count == 0, "all skills maxed");
        Step(sim, 1);
        Check(sim.Guards.Count == 3, "guard cap");
        sim.DebugWin();
        Check(sim.Parts == 0, "debug excluded from payout");
    }

    static Enemy AddTarget(BattleSim sim, int offset, int id)
    {
        var e = new Enemy
        {
            Id = id,
            Pos = sim.Player + Vector2.right * offset,
            Hp = 100,
            Radius = 8
        };
        sim.Enemies.Add(e);
        return e;
    }

    static void WeaponsAndPickup()
    {
        var sim = NewRun();
        Enemy near = AddTarget(sim, 36, 10);
        Enemy far = AddTarget(sim, 75, 11);
        sim.Skills[2] = 1;
        Step(sim, 20);
        Check(near.Hp == 86 && far.Hp == 86, "single piercing shot hits each target once");
        sim = NewRun();
        sim.Skills[5] = 1;
        near = AddTarget(sim, 45, 10);
        far = AddTarget(sim, 95, 11);
        Step(sim, 1);
        Check(near.Hp == 85 && far.Hp == 100, "pulse radius");
        sim = NewRun();
        sim.Skills[4] = 1;
        near = AddTarget(sim, 32, 10);
        Step(sim, 3);
        Check(near.Hp == 92, "guard hit cooldown");
        sim = NewRun();
        sim.Skills[3] = 1;
        near = AddTarget(sim, 60, 10);
        far = AddTarget(sim, 120, 11);
        near.Hp = 1;
        Step(sim, 45);
        Check(sim.Kills == 1 && far.Hp <= 76, "missile retargets");
        sim = NewRun();
        sim.Pickups.Add(new Pickup { Pos = sim.Player + Vector2.right * 48, Value = 3 });
        Step(sim, 1);
        Check(sim.Xp == 0 && !sim.Pickups[0].Magnetic, "outside base range");
        sim.Skills[7] = 1;
        Step(sim, 12);
        Check(sim.Xp == 3 && sim.Pickups.Count == 0, "expanded magnet collects only once");
    }

    static void DeathAndRevive()
    {
        var sim = NewRun();
        Check(!sim.GiveUp() && !sim.Revive(), "no invalid transitions");
        var e = AddTarget(sim, 0, 10);
        e.Hp = 100000;
        Step(sim, 39);
        Check(sim.Hp == 90, "contact invulnerability");
        Step(sim, 1);
        Check(sim.Hp == 80, "next contact");
        Step(sim, 400);
        Check(sim.State == BattleState.Down && sim.Hp == 0 && !sim.Revived, "first death");
        float t = sim.Elapsed;
        Step(sim, 60);
        Check(sim.Elapsed == t && sim.Revive(), "revive keeps elapsed time");
        Check(sim.Revived && sim.Invincible == 3 && sim.Hp == 50 && !sim.Revive(), "revive once");
        sim.DebugDeath();
        Check(sim.State == BattleState.Lost && !sim.Revive(), "second death ends run");
        sim = NewRun();
        sim.DebugDeath();
        Check(sim.GiveUp() && !sim.GiveUp() && !sim.Revive() && sim.State == BattleState.Lost, "decline revive");
    }

    // At 180 seconds a lethal contact and optional lethal shot arrive on the same tick.
    static void OutcomePriority(bool killBoss)
    {
        var sim = NewRun();
        sim.DebugBoss();
        sim.Boss.Spawn = 61;
        Step(sim, 3600 - 157);
        sim.Boss.Spawn = 0;
        sim.Boss.AttackIn = 20;
        sim.Boss.Pos = sim.Player;
        Step(sim, 156);
        Check(sim.Hp == 20, "lethal tick setup");
        if (killBoss)
            sim.Shots.Add(new Shot { Pos = sim.Player, Damage = 900, HitsLeft = 1, Radius = 3 });
        int results = 0;
        sim.Effect += (effect, pos, n) =>
        {
            if (effect == BattleEffect.Win || effect == BattleEffect.Lose) results++;
        };
        Step(sim, 1);
        Check(sim.Hp == 0 && sim.Remaining == 0, "simultaneous death and timeout");
        Check(sim.State == (killBoss ? BattleState.Won : BattleState.Timeout), "win > timeout > down");
        Step(sim, 400);
        Check(results == 1 && !sim.Revive(), "settles once");
    }

    static void BossPatterns()
    {
        for (int stage = 0; stage < 3; ++stage)
        {
            var sim = NewRun(stage);
            var warnings = new HashSet<int>();
            bool bomb = false, shot = false, dash = false;
            sim.Effect += (effect, pos, n) =>
            {
                if (effect == BattleEffect.Warn) warnings.Add(n);
                if (effect == BattleEffect.Bomb) bomb = true;
            };
            sim.DebugBoss();
            Check(sim.Elapsed == 120 && sim.Boss.Kind == 5 + stage, "boss spawn");
            for (int i = 0; i < 600; ++i)
            {
                sim.Step(Vector2.zero);
                dash |= sim.Boss.Dash > 0;
                foreach (var projectile in sim.Shots) shot |= projectile.Hostile;
            }
            if (stage == 0) Check(warnings.Contains(0) && dash, "boss charge");
            if (stage == 1) Check(warnings.Contains(1) && shot, "boss fan");
            if (stage == 2) Check(warnings.Contains(2) && warnings.Contains(3) && bomb && shot, "boss bomb and ring");
        }
    }

    enum Route { Still, Circle, Ellipse, Collect }

    static Vector2 InputFor(BattleSim sim, Route route)
    {
        if (route == Route.Still) return Vector2.zero;
        if (route == Route.Circle)
            return new Vector2(Mathf.Cos(sim.Elapsed * .68f), Mathf.Sin(sim.Elapsed * .68f));
        if (route == Route.Collect && sim.Elapsed < BattleSim.BossTime)
        {
            Pickup nearest = null;
            float best = float.MaxValue;
            foreach (var p in sim.Pickups)
            {
                float distance = (p.Pos - sim.Player).magnitude;
                if (p.Magnetic || distance >= best) continue;
                best = distance;
                nearest = p;
            }
            if (nearest != null) return (nearest.Pos - sim.Player).normalized;
        }
        float t = sim.Elapsed * .56f;
        var waypoint = new Vector2(240 + 194 * Mathf.Cos(t), 145 + 90 * Mathf.Sin(t));
        return (waypoint - sim.Player).normalized;
    }

    static BattleSim Run(int stage, int hero, int seed, Route route, int upgrade = 0)
    {
        var sim = new BattleSim(stage, hero, upgrade, upgrade, seed);
        bool limits = true;
        int dropped = 0, collected = 0;
        sim.Effect += (effect, pos, value) =>
        {
            if (effect == BattleEffect.Kill && value < 5) dropped += value == 2 ? 3 : 1;
            if (effect == BattleEffect.Collect) collected += value;
        };
        for (int i = 0; i < 11000; i++)
        {
            if (sim.State == BattleState.Choosing)
            {
                sim.Choose(sim.Choices[0]);
                continue;
            }
            if (sim.State != BattleState.Running) break;
            sim.Step(InputFor(sim, route));
            limits &= sim.Enemies.Count <= 81 && sim.Shots.Count <= 280 && sim.Pickups.Count <= 28;
        }
        if (sim.State == BattleState.Down) sim.GiveUp();
        Check(sim.State == BattleState.Won || sim.State == BattleState.Lost || sim.State == BattleState.Timeout, "run completed");
        Check(limits && sim.Elapsed <= 180, "entity and time bounds");
        int remaining = 0;
        foreach (var p in sim.Pickups) remaining += p.Value;
        Check(dropped == collected + remaining, "merging preserves XP");
        int seconds = (int)sim.Elapsed;
        bool won = sim.State == BattleState.Won;
        Check(sim.Score == sim.Kills * 10 + seconds * 2 + sim.BestCombo * 5 + (won ? 500 : 0), "score");
        Check(sim.Parts == sim.Kills / 3 + seconds / 10 + (won ? 30 : 0), "parts");
        return sim;
    }

    // Optional reproducible pacing survey. Fixed steering and first-card choices are
    // intentionally simple baselines, not a prediction of human completion rates.
    static void Survey()
    {
        const int runs = 20;
        for (int upgrade = 0; upgrade <= 5; upgrade += 5)
        for (int stage = 0; stage < 3; ++stage)
        for (int hero = 0; hero < 3; ++hero)
        foreach (Route route in Enum.GetValues(typeof(Route)))
        {
            int wins = 0, kills = 0;
            float time = 0;
            for (int seed = 0; seed < runs; ++seed)
            {
                var run = Run(stage, hero, seed, route, upgrade);
                if (run.State == BattleState.Won) ++wins;
                kills += run.Kills;
                time += run.Elapsed;
            }
            Console.WriteLine($"Stage {stage+1} hero {hero} upgrade {upgrade} {route}: {wins}/{runs} won, " +
                              $"mean {time / runs:F1}s, {kills / (float)runs:F1} kills");
        }
    }

    public static void Main(string[] args)
    {
        ArenaAndMovement();
        DailyWaves();
        LevelsAndPicking();
        WeaponsAndPickup();
        DeathAndRevive();
        OutcomePriority(false);
        OutcomePriority(true);
        BossPatterns();
        var first = Run(0, 0, 1, Route.Ellipse);
        var replay = Run(0, 0, 1, Route.Ellipse);
        Check(first.State == BattleState.Won && first.Boss != null, "starter can win without upgrades or ads");
        Check(first.Score == replay.Score && first.Elapsed == replay.Elapsed && first.Hp == replay.Hp, "seed replay");
        Check(Run(0, 0, 1, Route.Still).State == BattleState.Lost, "standing still is unsafe");
        for (int stage = 0; stage < 3; ++stage)
        for (int hero = 0; hero < 3; ++hero)
            Run(stage, hero, 12, Route.Ellipse);
        if (Array.IndexOf(args, "--balance") >= 0) Survey();
        Console.WriteLine("BattleSim: {0} checks passed", checks);
    }
}
