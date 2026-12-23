using System;
using System.IO;
using UnityEngine;

namespace ComboAdventure
{
    [Serializable]
    public sealed class RunRecord
    {
        public string id, day, roleId, name, outcome;
        public int stage, hero, score, kills, combo, seconds, attack, hull, rank;
        public bool revived;
    }

    [Serializable]
    internal sealed class ProgressData
    {
        public int version = 1;
        public int revision, parts, attack, hull, victories, runs, kills, longest, unlocked;
        public int[] records = new int[3];
        public int[] sorties = new int[3];
        public RunRecord[] best = new RunRecord[3];
        public RunRecord recent, today;
        public int dailyBest, dailyAttempts, skin, frame, title, cosmetics;
        public string dailyDate = "";
        public string[] received = new string[0];
        public string lastRun = "";
        public bool doubled;
        public int claimed;

        public bool Valid => version == 1 && records != null && records.Length == 3
            && records[0] >= 0 && records[1] >= 0 && records[2] >= 0
            && runs >= victories && victories >= 0 && kills >= 0 && longest >= 0 && revision >= 0
            && unlocked >= 0 && unlocked <= 3 && attack >= 0 && attack <= 5 && hull >= 0 && hull <= 5 && parts >= 0;

        public int Goal(int n) => n == 0 ? runs : n == 1 ? kills : victories;
        public static readonly int[] Targets = { 1, 100, 3 };
        public static readonly int[] Prizes = { 50, 100, 150 };

        public bool Settle(string run, BattleSim s, bool daily = false)
        {
            if (s.IsDebug || string.IsNullOrEmpty(run) || run == lastRun) return false;
            if (s.State != BattleState.Won && s.State != BattleState.Lost && s.State != BattleState.Timeout) return false;
            lastRun = run;
            doubled = false;
            parts += s.Parts;
            kills += s.Kills;
            runs++;
            longest = Math.Max(longest, s.BestCombo);
            sorties[s.Hero]++;
            if (!daily) records[s.Stage] = Math.Max(records[s.Stage], s.Score);
            if (s.State == BattleState.Won)
            {
                victories++;
                if (!daily) unlocked = Math.Max(unlocked, s.Stage + 1);
            }
            return true;
        }
    }

    // Two alternating copies. A failed write never overwrites the last good revision.
    internal sealed class AdventureSave
    {
        readonly string path;
        bool protectedVersion;
        public ProgressData Data { get; private set; } = new ProgressData();
        public bool Dirty { get; private set; }
        public string Error { get; private set; } = "";

        public AdventureSave(string partition)
        {
            path = Path.Combine(Application.persistentDataPath, "Adventure", Hash128.Compute(partition).ToString());
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    string file = path + "." + i;
                    if (!File.Exists(file)) continue;
                    var data = JsonUtility.FromJson<ProgressData>(File.ReadAllText(file));
                    if (data != null && data.version > 1) { protectedVersion = true; continue; }
                    if (data == null || !data.Valid) throw new InvalidDataException();
                    if (data.revision > Data.revision) Data = data;
                }
                catch (Exception ex)
                {
                    Error = "存档异常，已使用可用的进度";
                    Debug.LogWarning("[Demo] Adventure save load failed " + ex.GetType().Name);
                }
            }
            // JsonUtility leaves new fields empty when reading version 1 saves.
            if (Data.best == null || Data.best.Length != 3) Data.best = new RunRecord[3];
            if (Data.sorties == null || Data.sorties.Length != 3) Data.sorties = new int[3];
            if (Data.received == null) Data.received = new string[0];
            if (protectedVersion) Error = "存档版本较新，本次进度只保留在内存";
            Debug.Log("[Demo] Adventure save loaded, revision=" + Data.revision);
        }

        public void Reset()
        {
            int revision = Data.revision;
            Data = new ProgressData { revision = revision, received = Data.received };
            if (Save()) Save();
        }

        public bool Save()
        {
            if (protectedVersion) return false;
            Dirty = true;
            int oldRevision = Data.revision;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                Data.revision++;
                string file = path + "." + (Data.revision % 2);
                string json = JsonUtility.ToJson(Data);
                File.WriteAllText(file, json);
                if (File.ReadAllText(file) != json) throw new IOException();
                Error = "";
                Dirty = false;
                Debug.Log("[Demo] Adventure save complete, revision=" + Data.revision);
                return true;
            }
            catch (Exception ex)
            {
                Data.revision = oldRevision;
                Error = "保存失败，请在设置中重试";
                Debug.LogWarning("[Demo] Adventure save failed " + ex.GetType().Name);
                return false;
            }
        }
    }
}
