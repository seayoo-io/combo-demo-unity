using System;
using System.Globalization;
using UnityEngine;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        bool liveLeague, submitted, submitting;
        bool DailyRun => !string.IsNullOrEmpty(runDay);
        bool IsBasePage => page == Page.Profile || page == Page.News || page == Page.Support ||
            page == Page.Wardrobe || page == Page.Supply;
        string runDay = "", dayKey, rankingNote;
        RunRecord currentRun;
        int dayNumber, targetScore;
        int DailyStage => dayNumber % 3;
        int DailyHero => dayNumber / 3 % 3;
        float dayCheck;

        void DrawPilot(int pilot, float x, float y, float h, float t, int skin)
        {
            art.DrawHero(pilot, x, y, h, t, skin);
        }

        void TickLeague()
        {
            if (Time.unscaledTime < dayCheck || HasBattle) return;
            dayCheck = Time.unscaledTime + 1;
            RefreshDay();
        }

        void RefreshDay()
        {
            var date = DateTime.UtcNow.AddHours(8).Date;
            string next = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (dayKey == next && progress.dailyDate == next) return;
            dayKey = next;
            dayNumber = (date - new DateTime(2020, 1, 1)).Days;
            if (progress.dailyDate == next) return;
            bool persist = progress.dailyAttempts != 0;
            progress.dailyDate = next;
            progress.dailyAttempts = progress.dailyBest = 0;
            progress.today = null;
            if (persist && !save.Save()) Tip(save.Error);
            if (page == Page.Board && boardDay != "") LoadBoard(DailyStage, dayKey);
            Track("每日挑战更新 " + dayKey);
        }

        void StartChallenge(int stageIndex, int targetScore, string day)
        {
            if (stageIndex < 0 || stageIndex > 2 || targetScore < 0 || HasBattle || trial || sdk.Busy)
            {
                Tip("当前无法开始挑战");
                Track("挑战参数或对局状态无效");
                return;
            }
            RefreshDay();
            if (!string.IsNullOrEmpty(day))
            {
                if (day != dayKey || stageIndex != DailyStage)
                {
                    Tip("挑战已刷新，请查看今天的赛程");
                    Track("每日挑战已过期");
                    return;
                }
                BeginAdventure(DailyStage, DailyHero, dayKey, targetScore);
                return;
            }
            if (stageIndex > progress.unlocked || !HasHero(hero))
            {
                Track("挑战关卡或机体尚未开放");
                Tip(stageIndex > progress.unlocked ? "先通关 " + BattleSim.StageNames[stageIndex-1] : "请在大厅选择已解锁机体");
                return;
            }
            stage = stageIndex;
            BeginAdventure(stage, hero, "", targetScore);
        }

        void BeginAdventure(int arena, int pilot, string day, int target)
        {
            runDay = day;
            runId = Guid.NewGuid().ToString("N");
            previousBest = DailyRun ? progress.dailyBest : progress.records[arena];
            targetScore = target;
            currentRun = null;
            submitted = submitting = false;
            rankingNote = "";
            sdk.BeginRun(runId, !DailyRun && liveLeague, liveLeague);
            EnterBattle(arena, pilot, DailyRun ? dayNumber : runId.GetHashCode());
            Track((DailyRun ? "每日挑战 " : "开始战斗 ") + BattleSim.StageNames[arena] + " · " + BattleSim.HeroNames[pilot]);
        }

        void FinishAdventure()
        {
            Track("结算 " + sim.State + " · " + sim.Score + (sim.IsDebug ? " 调试" : ""));
            currentRun = new RunRecord {
                id = runId, day = runDay, stage = sim.Stage, hero = sim.Hero, score = sim.Score,
                kills = sim.Kills, combo = sim.BestCombo, seconds = (int)sim.Elapsed, outcome = sim.State.ToString(),
                revived = sim.Revived, attack = DailyRun ? 0 : progress.attack, hull = DailyRun ? 0 : progress.hull
            };
            if (progress.Settle(runId,sim,DailyRun))
            {
                progress.recent = currentRun;
                if (DailyRun)
                {
                    progress.dailyAttempts++;
                    if (progress.dailyAttempts == 1 || sim.Score > progress.dailyBest) progress.today = currentRun;
                    progress.dailyBest = Math.Max(progress.dailyBest, sim.Score);
                }
                else if (sim.Score >= previousBest) progress.best[sim.Stage] = currentRun;
                RefreshDay();
                if (DailyRun && runDay != dayKey) rankingNote = "昨日挑战已结束，今天可重新挑战";
                if (!save.Save()) Tip(save.Error);
                if (liveLeague && (!DailyRun || runDay == dayKey)) SubmitScore();
            }
            sdk.Finish(sim.Stage+1, sim.Score, sim.State == BattleState.Won, sim.IsDebug);
        }

        void SubmitScore()
        {
            if (submitting || submitted || sim.IsDebug || !liveLeague || currentRun == null) return;
            var run = currentRun;
            submitting = true;
            rankingNote = "正在提交战绩";
            Track(rankingNote);
            AdventureService.Submit(run, reply => {
                if (!this || currentRun != run) return;
                submitting = false;
                submitted = true;
                ShowRank(reply);
                if (page == Page.Board && boardStage == run.stage && boardDay == run.day) LoadBoard(boardStage,boardDay);
                Track("战绩已提交");
            }, error => {
                if (!this || currentRun != run) return;
                submitting = false;
                rankingNote = "战绩未提交，已保留本机纪录";
                Track(rankingNote);
            });
        }

        void ShowRank(BoardReply reply)
        {
            if (reply?.me == null) { rankingNote = "暂无名次"; return; }
            if (currentRun != null && currentRun.id == reply.me.id)
            {
                currentRun.rank = reply.me.rank;
                if (liveLeague && !save.Save()) Tip(save.Error);
            }
            int delta = reply.previousRank - reply.me.rank;
            rankingNote = "本服榜第 " + reply.me.rank + " 名" +
                (delta > 0 ? "  上升 " + delta + " 名" : Gap(reply));
        }

        bool CanRevive => !DailyRun && !trial && !sim.IsDebug && !sim.Revived && sim.State == BattleState.Down &&
            sdk.CanRevive;
        bool CanDouble => !sim.IsDebug && !trial && !progress.doubled && progress.lastRun == runId &&
            sim.Parts > 0 && submitted && sdk.CanDouble;

        void WatchAd(bool revive)
        {
            if (sim == null || (revive ? page != Page.Battle || !CanRevive : page != Page.Result || !CanDouble))
            {
                Track("忽略无效广告操作");
                return;
            }
            Track("激励广告 " + (revive ? "复活" : "双倍"));
            string run = runId;
            if (revive) sdk.Revive(() => ApplyReward(run,true));
            else sdk.DoubleReward(() => ApplyReward(run,false));
        }

        void ApplyReward(string run, bool revive)
        {
            if (!liveLeague || run != runId || sim == null || trial || sim.IsDebug)
            {
                Track("忽略未启用验奖服务或对局已失效的奖励");
                return;
            }
            if (revive)
            {
                if (page != Page.Battle || DailyRun || !sim.Revive()) return;
                Go(Page.Pause);
                Track("复活成功");
                Tip("已恢复半血，继续战斗后保护 3 秒");
                return;
            }
            if (progress.lastRun != run || progress.doubled || sim.Parts <= 0) return;
            // The SDK callback and the next inbox sync refer to one server receipt.
            ApplyParcel(Channel.Service + ":double-" + run,sim.Parts,true);
        }
    }
}
