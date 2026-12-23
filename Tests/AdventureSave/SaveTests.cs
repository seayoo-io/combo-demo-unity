using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using ComboAdventure;
using UnityEngine;

// Keep the real save code and filesystem. Substitute native Unity calls and battle results
// so this suite can run in a disposable directory without an Editor or an SDK session.
namespace UnityEngine
{
    static class Application { public static string persistentDataPath => AppDomain.CurrentDomain.BaseDirectory; }
    static class Debug { public static void Log(string s) {} public static void LogWarning(string s) {} }
    static class Hash128
    {
        public static string Compute(string s) => BitConverter.ToString(Encoding.UTF8.GetBytes(s));
    }
    static class JsonUtility
    {
        public static string ToJson(object data)
        {
            using (var stream = new MemoryStream())
            {
                new DataContractJsonSerializer(data.GetType()).WriteObject(stream, data);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static T FromJson<T>(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }
    }
}

namespace ComboAdventure
{
    internal enum BattleState { Running, Choosing, Down, Won, Lost, Timeout }
    internal class BattleSim
    {
        public bool IsDebug;
        public int Hero, Stage, Kills, BestCombo, Score, Parts;
        public BattleState State;
    }
}

static class SaveTests
{
    static int checks;
    static readonly BattleSim Win = new BattleSim
    {
        Stage = 1, Kills = 110, BestCombo = 23, Score = 1750, Parts = 81, State = BattleState.Won
    };

    static void Check(bool pass, string message)
    {
        if (!pass) throw new Exception(message);
        checks++;
    }

    static string Slot(string key, int index) =>
        Path.Combine(Application.persistentDataPath, "Adventure", Hash128.Compute(key) + "." + index);

    static void Settlement()
    {
        var save = new AdventureSave("settlement");
        var d = save.Data;
        Check(d.Settle("first", Win), "first result");
        Check(d.parts == 81 && d.runs == 1 && d.victories == 1 && d.kills == 110, "totals");
        Check(d.longest == 23 && d.records[1] == 1750 && d.unlocked == 2, "best and unlock");
        d.doubled = true;
        d.claimed = 3;
        string before = JsonUtility.ToJson(d);
        Check(!d.Settle("first", Win), "duplicate ignored");
        Check(!d.Settle("active", new BattleSim { State = BattleState.Running }), "unresolved battle");
        Check(!new ProgressData { records = new [] { 1, -1, 0 } }.Valid, "negative record");
        Check(!new ProgressData { runs = -1 }.Valid, "negative runs");
        Check(!d.Settle("debug", new BattleSim { State = BattleState.Won, IsDebug = true, Parts = 999 }), "debug ignored");
        Check(before == JsonUtility.ToJson(d), "rejected results leave all fields unchanged");
        Check(save.Save(), "save settlement");
        d = new AdventureSave("settlement").Data;
        Check(!d.Settle("first", Win) && d.parts == 81 && d.doubled && d.claimed == 3, "duplicate after reload");
        Check(d.Settle("second", new BattleSim { Stage = 1, State = BattleState.Lost, Parts = 5 }), "new run");
        Check(!d.doubled && d.runs == 2 && d.parts == 86 && d.victories == 1 && d.records[1] == 1750, "loss preserves best");
    }

    static void Daily()
    {
        const string key = "role-daily", previous = key + "|preview";
        var practice = new AdventureSave(previous);
        practice.Data.parts = 500;
        Check(practice.Save(), "previous practice save");
        var save = new AdventureSave(key);
        var d = save.Data;
        Check(d.parts == 0 && d.revision == 0, "never import practice rewards");
        d.parts = 20;
        Win.Hero = 2;
        Check(d.Settle("daily",Win,true) && !d.Settle("daily",Win,true), "single daily grant");
        Check(d.runs == 1 && d.sorties[2] == 1 && d.victories == 1 && d.parts == 101, "daily totals");
        Check(d.unlocked == 0 && d.records[1] == 0, "daily cannot unlock stages or change records");
        d.dailyDate = "2026-12-20";
        d.today = d.recent = new RunRecord { day = d.dailyDate, id = "daily", score = 1750, stage = 1, hero = 2 };
        d.dailyBest = 1750;
        d.dailyAttempts = 1;
        d.received = new[] {"Service:double-daily"};
        Check(save.Save(), "save daily");
        var restored = new AdventureSave(key);
        Check(restored.Data.today.score == 1750 && restored.Data.recent.hero == 2 && restored.Data.dailyAttempts == 1,
            "daily result survives reopening");
        Check(new AdventureSave(previous).Data.parts == 500 && restored.Data.parts == 101,
            "legacy practice and live balances remain separate");
        restored.Reset();
        Check(restored.Data.received.Length == 1 && restored.Data.parts == 0 && restored.Data.dailyBest == 0,
            "reset keeps grant receipts");
    }

    static void Isolation()
    {
        const string key = "dev|game|a|1|1|default";
        var original = new AdventureSave(key);
        original.Data.attack = 3;
        Check(original.Save(), "write account A");
        foreach (string other in new[] { "dev|game|b|1|1|default", "dev|game|a|1|2|default",
                                          "dev|game|a|1|1|role", "prod|game|a|1|1|default", "local-preview-v1" })
        {
            var save = new AdventureSave(other);
            Check(save.Data.attack == 0, "other partition starts empty");
            save.Data.hull = 1;
            Check(save.Save(), "write other partition");
            save.Reset();
            Check(new AdventureSave(other).Data.hull == 0, "reset persisted");
        }
        var restored = new AdventureSave(key).Data;
        Check(restored.attack == 3 && restored.hull == 0, "other writes and resets did not alter original");
    }

    static void Recovery()
    {
        const string key = "recover";
        var save = new AdventureSave(key);
        save.Data.parts = 15;
        Check(save.Save(), "first revision");
        save.Data.parts = 22;
        Check(save.Save() && new AdventureSave(key).Data.parts == 22, "newer revision wins");
        File.WriteAllText(Slot(key, 0), "{");
        save = new AdventureSave(key);
        Check(save.Data.parts == 15 && save.Error.Length > 0, "truncated newest copy");
        File.WriteAllText(Slot(key, 0), JsonUtility.ToJson(new ProgressData { revision = 2, parts = -1 }));
        Check(new AdventureSave(key).Data.parts == 15, "invalid payload discarded");

        // A directory on the alternate slot causes a real, deterministic write failure.
        File.Delete(Slot(key, 0));
        Directory.CreateDirectory(Slot(key, 0));
        Check(save.Data.Settle("won", Win), "before failed write");
        Check(!save.Save() && save.Dirty && save.Data.revision == 1, "rollback revision and retain dirty data");
        Check(new AdventureSave(key).Data.parts == 15, "last good copy preserved");
        Directory.Delete(Slot(key, 0));
        Check(save.Save() && !save.Dirty && save.Error.Length == 0, "retry");
        Check(new AdventureSave(key).Data.parts == 96, "retry pays only once");

        File.WriteAllText(Slot(key, 1), "invalid");
        File.WriteAllText(Slot(key, 0), "null");
        save = new AdventureSave(key);
        Check(save.Data.parts == 0 && save.Error.Length > 0, "both copies corrupt");
        string future = JsonUtility.ToJson(new ProgressData { version = 2, revision = 10 });
        File.WriteAllText(Slot(key, 1), future);
        save = new AdventureSave(key);
        Check(!save.Save() && File.ReadAllText(Slot(key, 1)) == future, "future schema not overwritten");
    }

    public static void Main()
    {
        Settlement();
        Daily();
        Isolation();
        Recovery();
        Console.WriteLine("AdventureSave: {0} checks passed", checks);
    }
}
