using System;
using System.Collections.Generic;
using System.IO;
using Combo;
using UnityEngine;

namespace ComboAdventure
{
    /// <summary>Bound to the signed-in role in this Game scene.</summary>
    public sealed class AdventureSdk : IDisposable
    {
        readonly bool online;
        readonly AdventureSdkSettings settings;
        RewardedAd ad;
        SharePlatformView shareView;
        string runId, account;
        int sessionVersion;
        Role role;
        bool finished, revived, doubled, debugRun, disposed, allowRevive, allowDouble;

        public string Status { get; private set; } = "";
        int finalScore;
        string outcome, summary;
        public bool ReportRequested { get; private set; }
        public bool CanReport => finished && !debugRun && !ReportRequested && online && !disposed &&
            GameClient.HasSession && sessionVersion == GameClient.SessionVersion && role != null &&
            (settings == null || !settings.sendRoundEnd || settings.reportEndpoint == GameClient.GetClientEndPoint());
        public string ReportPreview { get; private set; } = "";
        public bool Busy => ad != null && ad.Pending;
        public bool Sharing => shareView != null;

        public AdventureSdk(bool online)
        {
            this.online = online;
            if (!online) return;
            // Lobby records can be shared before the first adventure of this session.
            sessionVersion = GameClient.SessionVersion;
            role = PlayerController.GetPlayer()?.role;
            account = ComboSDK.GetLoginInfo()?.comboId;
            var config = Resources.Load<AdventureSdkSettings>("Adventure/AdventureSdkSettings");
            if (config == null)
            {
                Log.I("[冒险] 未配置专用广告位与自动上报，保留手动测试");
                return;
            }
            if (string.IsNullOrWhiteSpace(config.gameId) || string.IsNullOrWhiteSpace(config.distro) ||
                config.gameId != ComboSDK.GetGameId() || config.distro != ComboSDK.GetDistro())
            {
                Log.W("[冒险] 游戏或发行版本与专用配置不匹配");
                return;
            }
            settings = config;
            Log.I("[冒险] 已加载专用 SDK 配置");
        }

        public void BeginRun(string runId, bool allowRevive = true, bool allowDouble = true)
        {
            if (disposed || string.IsNullOrEmpty(runId) || this.runId == runId)
            {
                Log.W("[冒险] 忽略无效或重复对局");
                return;
            }
            CancelAd();
            CloseShare();
            this.runId = runId;
            this.allowRevive = allowRevive;
            this.allowDouble = allowDouble;
            finished = revived = doubled = debugRun = false;
            Status = ReportPreview = "";
            ReportRequested = false;
            if (!online) return;
            sessionVersion = GameClient.SessionVersion;
            role = PlayerController.GetPlayer()?.role;
            account = ComboSDK.GetLoginInfo()?.comboId;
            Log.I($"[冒险] 绑定对局，角色就绪={role != null}");
            if (CanRevive) Preload(true);
        }

        bool SessionIsCurrent()
        {
            return online && !disposed && role != null && !string.IsNullOrEmpty(account) && GameClient.SessionVersion == sessionVersion &&
                PlayerController.GetPlayer()?.role == role && ComboSDK.GetLoginInfo()?.comboId == account;
        }

        bool CanUseAds
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                return runId != null && settings != null && SessionIsCurrent() &&
                    AdventureService.Enabled && GameManager.Instance?.sdkConfig?.supportAds == true;
#else
                return false;
#endif
            }
        }

        public bool CanRevive => allowRevive && !revived && !finished && CanUseAds && !string.IsNullOrWhiteSpace(settings.revivePlacement);
        public bool CanDouble => allowDouble && finished && !doubled && !debugRun && CanUseAds && !string.IsNullOrWhiteSpace(settings.doublePlacement);
        public bool CanShare => online && !disposed && SharePlatformViewController.HasTargets;

        public void Revive(Action onReward) => ShowAd(true, onReward);
        public void DoubleReward(Action onReward) => ShowAd(false, onReward);

        void Preload(bool revive)
        {
            var options = new PreloadAdOptions
            {
                placementId = revive ? settings.revivePlacement : settings.doublePlacement,
                scenarioId = (revive ? settings.reviveScenario : settings.doubleScenario) ?? ""
            };
            Log.I("[冒险] 预加载" + (revive ? "复活" : "双倍") + "广告");
            AdPreload.TryWarm(options);
        }

        void ShowAd(bool revive, Action onReward)
        {
            if (Busy || Sharing || !(revive ? CanRevive : CanDouble) || !SessionIsCurrent() || onReward == null)
            {
                Log.W("[冒险] 广告未就绪或对局已失效");
                Status = "广告暂不可用";
                return;
            }
            var requestRun = runId;
            var options = new ShowAdOptions
            {
                placementId = revive ? settings.revivePlacement : settings.doublePlacement,
                scenarioId = (revive ? settings.reviveScenario : settings.doubleScenario) ?? ""
            };
            Status = "等待广告";
            ad = new RewardedAd(revive ? "复活" : "双倍");
            ad.Show(options, state =>
            {
                if (state == ShowAdStatus.CLOSED) Status = "等待广告奖励";
                if (state == ShowAdStatus.REWARDED) Status = "等待验奖和广告关闭";
            }, (granted, error) =>
            {
                if (requestRun != runId || !SessionIsCurrent() || (revive ? finished : !finished))
                {
                    Log.W("[冒险] 广告回调已失效，忽略");
                    Status = "对局已失效";
                    return;
                }
                if (!granted)
                {
                    Status = error;
                    return;
                }
                // Only affects the local game. No SDK test coins or server-side entitlements.
                if (revive) revived = true;
                else doubled = true;
                Status = revive ? "已复活" : "零件奖励已翻倍";
                Log.I("[冒险] " + Status);
                onReward();
            }, (token, done) =>
            {
                if (requestRun != runId || !SessionIsCurrent() || !AdventureService.Enabled)
                {
                    Log.W("[冒险] 对局或验奖服务不可用");
                    done(false);
                    return;
                }
                Status = "正在验证广告奖励";
                AdventureService.VerifyAd(requestRun, revive ? "revive" : "double", token, done);
            });
        }

        public void Tick() { ad?.Tick(); AdPreload.Tick(); }

        public void CancelAd()
        {
            if (!Busy) return;
            ad.Cancel();
            Status = "已取消广告";
        }

        public void Share(string pngPath, int score, string content = null)
        {
            Log.I("[冒险] 请求分享战绩");
            if (Sharing || Busy || !SessionIsCurrent() || !File.Exists(pngPath))
            {
                Status = "暂无法分享战绩";
                Log.W("[冒险] 分享未就绪或缺少战绩卡");
                return;
            }
            try
            {
                var targets = SharePlatformViewController.AvailableTargets;
                if (targets.Length == 0)
                {
                    Status = "没有可用分享平台";
                    Log.W("[冒险] " + Status);
                    return;
                }
                // Configure only this instance. Don't broadcast into a manual test form.
                shareView = SharePlatformView.Instantiate();
                shareView.SetCloseCallback(CloseShare);
                shareView.Show();
                var selector = shareView.GetComponentInChildren<SharePlatformViewController>(true);
                selector.BindCard(targets, SessionIsCurrent, new ImgShareEvent
                {
                    title = "Combo Adventure",
                    text = content ?? $"我的冒险战绩：{score} 分",
                    imageUrl = pngPath,
                    hashtag = "ComboAdventure"
                });
                Log.I("[冒险] 已打开战绩分享平台列表");
                Status = "";
            }
            catch (Exception e)
            {
                CloseShare();
                Status = "无法打开分享面板";
                Log.E($"[冒险] 分享失败 {e.GetType().Name}");
            }
        }

        public void CloseShare()
        {
            if (shareView == null) return;
            shareView.Destroy();
            shareView = null;
            Log.I("[冒险] 已关闭战绩分享");
        }

        public void Finish(int stageNumber, int score, bool won, bool debug)
        {
            if (disposed || finished || string.IsNullOrEmpty(runId))
            {
                Log.W("[冒险] 跳过无效或重复结算");
                return;
            }
            CancelAd();
            finished = true;
            debugRun = debug;
            Status = "";
            finalScore = score;
            outcome = won ? "胜利" : "失败";
            summary = $"round_end · 第 {stageNumber} 关 · {outcome} · {score} 分";
            ReportPreview = summary + (debug ? " · 调试" : " · 未上报");
            Log.I($"[冒险] 本局结算 stage={stageNumber} score={score} won={won} debug={debug}");
            if (CanDouble) Preload(false);
            if (debug || settings == null || !settings.sendRoundEnd) return;
            if (string.IsNullOrWhiteSpace(settings.reportEndpoint) ||
                settings.reportEndpoint != GameClient.GetClientEndPoint() || !SessionIsCurrent())
            {
                Log.W("[冒险] 上报环境或角色不匹配，未自动上报");
                return;
            }

            SendReport();
        }

        // Manual reports use the same signed-in Demo game server as the original SDK panel.
        public void SendReport()
        {
            if (!CanReport || !SessionIsCurrent())
            {
                Log.W("[冒险] 跳过无效、已提交或会话已改变的战绩");
                return;
            }
            ReportRequested = true;
            var requestRun = runId;
            try
            {
                var report = new RoundEndReportEvent
                {
                    type = "round_end",
                    time = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture),
                    comboId = account,
                    accountId = account,
                    roleId = role.roleId,
                    roleName = role.roleName,
                    roleLevel = role.roleLevel,
                    serverId = role.serverId,
                    serverName = role.serverName,
                    os = SystemInfo.operatingSystem,
                    distro = ComboSDK.GetDistro(),
                    variant = ComboSDK.GetVariant(),
                    rankScore = finalScore,
                    roundUniqueId = requestRun,
                    roundResult = outcome,
                    roomHostComboId = account,
                    matchType = (settings?.matchType ?? 0).ToString(),
                    queuRoleIdList = new List<string> { role.roleId }
                };
                Log.I("[冒险] 提交 round_end");
                ReportPreview = summary + " · 上报中";
                GameClient.ReportEvent(report, _ =>
                {
                    if (runId != requestRun || !SessionIsCurrent()) return;
                    Log.W("[冒险] round_end 上报失败");
                    ReportPreview = summary + " · 失败";
                }, () =>
                {
                    if (runId != requestRun || !SessionIsCurrent()) return;
                    Log.I("[冒险] round_end 已由游戏服接收");
                    ReportPreview = summary + " · 游戏服已接收";
                });
            }
            catch (Exception e)
            {
                ReportPreview = summary + " · 失败";
                Log.E($"[冒险] 上报异常 {e.GetType().Name}");
            }
        }

        public void Dispose()
        {
            disposed = true;
            CancelAd();
            CloseShare();
            account = runId = null;
            role = null;
        }
    }
}
