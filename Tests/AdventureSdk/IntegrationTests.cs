using System;
using Combo;
using ComboAdventure;
using UnityEngine;

static class IntegrationTests
{
    static int count;
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        count++;
    }

    static Result<ShowAdResult> ResultFor(ShowAdStatus status) => new Result<ShowAdResult>
        { IsSuccess = true, Data = new ShowAdResult { status = status, token = "test-ad" } };

    static void Emit(ShowAdStatus status) => ComboSDK.Callback(ResultFor(status));

    public static void Main()
    {
        var invite = new SocialChallenge(2, 8000, "2026-12-22");
        Check(invite.Link.TryReadChallenge(out var choice) && choice.Day == invite.Day &&
            choice.Stage == 2 && choice.Score == 8000, "daily link roundtrip");
        Check(("我的战绩\n" + invite.Link + "\n").TryReadChallenge(out _, true), "pasted invite");
        Check(!("other://link?url=" + invite.Link).TryReadChallenge(out _), "no embedded challenge links");
        foreach (string bad in new[] { "", "0/0", "4/0", "01/0", "1/-1", "2/2147483648", "1/22?unlock",
            "3/44/2026-02-30", "1/44/", "1/44/2026-11-30/2", "3/0#grant", "1/0%00", "1/00" })
            Check(!(SocialChallenge.Prefix + bad).TryReadChallenge(out _), "reject " + bad);
        Check(new SocialChallenge(0, 0, null).Link.TryReadChallenge(out _), "plain invite");
        var config = new AdventureSdkSettings
        {
            gameId = "game", distro = "test", reportEndpoint = "test",
            revivePlacement = "revive", doublePlacement = "double", doubleScenario = "loot"
        };
        var unconfigured = new AdventureSdk(true);
        Check(!unconfigured.CanRevive && !unconfigured.CanDouble, "manual ad history is never used");
        Resources.Config = config;
        var offline = new AdventureSdk(false);
        offline.BeginRun("trial");
        offline.Finish(1, 1, false, false);
        Check(!offline.CanShare && !offline.CanDouble && !offline.CanRevive, "offline session");
        config.gameId = "other";
        var mismatch = new AdventureSdk(true);
        mismatch.BeginRun("wrong-game");
        Check(!mismatch.CanRevive, "game isolation");
        config.gameId = "game";
        var sdk = new AdventureSdk(true);
        var manual = new AdManager();
        ComboSDK.Delay = true;
        AdPreload.TryWarm(new PreloadAdOptions { placementId = "warm" });
        var oldWarmup = ComboSDK.FinishWarmup;
        manual.OnPreloadAd("manual", "m");
        Check(ComboSDK.Warmed == "warm", "manual preload waits for native callback");
        oldWarmup();
        Check(ComboSDK.Warmed == "manual", "manual preload starts after warmup");
        oldWarmup();
        AdPreload.TryWarm(new PreloadAdOptions { placementId = "another" });
        Check(ComboSDK.Warmed == "manual", "stale callback cannot replace manual preload");
        ComboSDK.FinishWarmup();
        AdPreload.TryWarm(new PreloadAdOptions { placementId = "expired" });
        manual.OnPreloadAd("recovered", "m");
        Time.realtimeSinceStartup += 21;
        sdk.Tick();
        Check(ComboSDK.Warmed == "recovered", "preload timeout releases queue");
        ComboSDK.WarmCallback(new Result<PreloadAdResult> { IsSuccess = true,
            Data = new PreloadAdResult { placementId = "expired" } });
        AdPreload.TryWarm(new PreloadAdOptions { placementId = "other" });
        Check(ComboSDK.Warmed == "recovered", "native stale warmup with wrong placement ignored");
        ComboSDK.FinishWarmup();
        ComboSDK.Delay = false;
        manual.OnPreloadAd("manual", "m");
        manual.OnShowAd("manual", "m");
        Emit(ShowAdStatus.START);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        Check(RequestUpdateCoinEvent.Coins == 500, "manual reward exactly once");
        Check(AdventureService.Calls == 0, "no verification for manual rewards");
        AdventureService.Enabled = false;
        sdk.BeginRun("disabled");
        Check(!sdk.CanRevive && ComboSDK.Warmed == "manual", "no ad without verifier");
        AdventureService.Enabled = true;
        sdk.BeginRun("fair", false, false);
        sdk.Finish(1, 1, true, false);
        Check(!sdk.CanDouble && ComboSDK.Warmed == "manual", "fair mode suppresses ads");
        sdk.BeginRun("one");
#if UNITY_STANDALONE
        Check(!sdk.CanRevive, "desktop ad capability");
#else
        int rewards = 0;
        Action grant = () => rewards++;
        GameManager.Instance.supportAds = false;
        Check(!sdk.CanRevive, "ad domain disabled");
        GameManager.Instance.supportAds = true;
        Check(sdk.CanRevive && !sdk.CanDouble && ComboSDK.Warmed == "revive", "initial capabilities");
        sdk.Revive(grant);
        var first = ComboSDK.Callback;
        manual.OnShowAd("manual", "m");
        Check(ComboSDK.Callback == first && ComboSDK.Shown.placementId == "revive", "single native callback");
        Emit(ShowAdStatus.START);
        Emit(ShowAdStatus.CLICKED);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.REWARDED);
        Check(rewards == 0 && sdk.Busy, "wait for close");
        Check(AdventureService.Calls == 1 && AdventureService.LastRequest == "one/revive/test-ad",
            "submit once before close");
        Emit(ShowAdStatus.CLOSED);
        Check(rewards == 1 && !sdk.Busy && !sdk.CanRevive, "revive once");
#endif
        sdk.Finish(1, 1000, true, false);
        Check(GameClient.Sent == 0 && sdk.ReportPreview.Contains("1000"), "default to preview");
#if !UNITY_STANDALONE
        sdk.DoubleReward(grant);
        Check(ComboSDK.Shown.placementId == "double" && ComboSDK.Shown.scenarioId == "loot", "separate placement");
        first(ResultFor(ShowAdStatus.REWARDED));
        Emit(ShowAdStatus.CLOSED);
        Check(rewards == 1 && sdk.Busy, "ignore old delegate");
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.REWARDED);
        Check(rewards == 2 && !sdk.CanDouble && RequestUpdateCoinEvent.Coins == 500, "late reward, no coins");
        Check(AdventureService.Calls == 2 && AdventureService.LastRequest == "one/double/test-ad" &&
            ComboSDK.Warmed == "double", "double placement verified");
        sdk.BeginRun("two");
        sdk.Revive(grant);
        Emit(ShowAdStatus.CLOSED);
        Time.realtimeSinceStartup += 6;
        sdk.Tick();
        Emit(ShowAdStatus.REWARDED);
        Check(rewards == 2 && !sdk.Busy && sdk.CanRevive, "close timeout");
        sdk.Revive(grant);
        Emit(ShowAdStatus.CLOSED);
        Time.realtimeSinceStartup += 6;
        Emit(ShowAdStatus.REWARDED);
        Check(rewards == 2 && !sdk.Busy, "resume after expiry before Update");
        sdk.Revive(grant);
        sdk.BeginRun("replacement");
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        Check(rewards == 2 && !sdk.Busy, "new run invalidates old reward");
        sdk.Revive(grant);
        sdk.CancelAd();
        Check(!sdk.Busy, "cancel releases UI");
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        Check(rewards == 2, "cancel revokes reward");
        sdk.Revive(grant);
        ComboSDK.Callback(new Result<ShowAdResult> { Error = new Error { Message = "failure" } });
        Check(!sdk.Busy && sdk.Status == "failure", "ad failure");
        sdk.Revive(grant);
        Time.realtimeSinceStartup += 121;
        sdk.Tick();
        Check(!sdk.Busy, "missing native callback");
        sdk.Revive(grant);
        ComboSDK.Login.comboId = "changed";
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        Check(rewards == 2, "session invalidation");
        ComboSDK.Login.comboId = "test";
        Check(AdventureService.Calls == 2, "no credential sent on stale, cancelled or expired request");
        sdk.Revive(grant);
        var missing = ResultFor(ShowAdStatus.REWARDED);
        missing.Data.token = "";
        ComboSDK.Callback(missing);
        Emit(ShowAdStatus.CLOSED);
        Check(AdventureService.Calls == 2 && rewards == 2 && !sdk.Busy, "missing token");
        AdventureService.Delay = true;
        sdk.Revive(grant);
        Emit(ShowAdStatus.CLOSED);
        Emit(ShowAdStatus.REWARDED);
        var denied = AdventureService.Complete;
        denied(false);
        denied(true);
        Check(!sdk.Busy && rewards == 2, "server denial final");
        sdk.Revive(grant);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        Time.realtimeSinceStartup += 32;
        AdventureService.Complete(true);
        Check(!sdk.Busy && rewards == 2, "verification timeout before Update");
        sdk.Revive(grant);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        var stale = AdventureService.Complete;
        sdk.BeginRun("swap");
        sdk.Revive(grant);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        stale(true);
        Time.realtimeSinceStartup += 6;
        sdk.Tick();
        Check(sdk.Busy && rewards == 2, "verification time independent from late reward deadline");
        AdventureService.Complete(true);
        AdventureService.Complete(true);
        Check(!sdk.Busy && rewards == 3, "late verified callback once");
        sdk.BeginRun("same-user-relogin");
        sdk.Revive(grant);
        Emit(ShowAdStatus.REWARDED);
        Emit(ShowAdStatus.CLOSED);
        GameClient.SessionVersion++;
        AdventureService.Complete(true);
        Check(!sdk.Busy && rewards == 3 && !sdk.CanRevive, "same account new session invalidates old reward");
#endif
        config.sendRoundEnd = true;
        config.reportEndpoint = "wrong";
        sdk.BeginRun("isolated");
        sdk.Finish(1, 10, false, false);
        config.reportEndpoint = "test";
        sdk.BeginRun("debug");
        sdk.Finish(1, 10, false, true);
        Check(GameClient.Sent == 0 && !sdk.CanDouble, "exclude wrong endpoint and debug runs");
        sdk.BeginRun("final");
        sdk.Finish(2, 1300, true, false);
        sdk.Finish(2, 100, false, false);
        Check(GameClient.Sent == 1 && GameClient.Latest.rankScore == 1300 &&
            GameClient.Latest.roundUniqueId == "final" && GameClient.Latest.roundResult == "胜利", "single report");
        const string cardPath = "Tests/AdventureSdk/test.sh";
        Check(!sdk.CanShare && !SharePlatformViewController.HasTargets, "no channels on desktop or empty SDK");
        sdk.Share(cardPath, 1300);
        Check(!sdk.Sharing && sdk.Status.Contains("没有可用") && ComboSDK.ShareRequests == 0, "no SDK targets");
        ComboSDK.Targets = null;
        Check(!sdk.CanShare, "null target response");
        ComboSDK.ThrowTargets = true;
        Check(!sdk.CanShare, "native share discovery unavailable");
        ComboSDK.ThrowTargets = false;
#if !UNITY_STANDALONE
        ComboSDK.Targets = new[] { ShareTarget.WEIXIN, ShareTarget.DOUYIN };
        Check(sdk.CanShare && SharePlatformViewController.HasTargets, "available targets from native SDK");
        sdk.Share(cardPath, 1300);
        SharePlatformView.StartPanel();
        var selector = SharePlatformView.Panel;
        Check(sdk.Sharing && !selector.buttons[0].gameObject.active && selector.buttons[3].gameObject.active &&
            selector.buttons[5].gameObject.active && !selector.buttons[6].gameObject.active, "only SDK targets shown");
        selector.systemBtn.onClick.Invoke();
        Check(ComboSDK.ShareRequests == 0, "unavailable target never dispatched");
        var buttons = new[] {selector.weixinSessionBtn, selector.weixinTimelineBtn, selector.weixinFavoriteBtn,
            selector.douyinEditBtn, selector.douyinPublishBtn, selector.douyinContactsBtn};
        var scenes = new[] {ShareScene.WEIXIN_SESSION, ShareScene.WEIXIN_TIMELINE, ShareScene.WEIXIN_FAVORITE,
            ShareScene.DOUYIN_EDIT, ShareScene.DOUYIN_PUBLISH, ShareScene.DOUYIN_CONTACTS};
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].onClick.Invoke();
            var card = ComboSDK.Shared as ImageShareOptions;
            Check(card != null && card.Text.Contains("1300") && card.ImageUrl == cardPath &&
                card.Target == (i < 3 ? ShareTarget.WEIXIN : ShareTarget.DOUYIN) &&
                card.Scene == scenes[i], "SDK image parameters " + scenes[i]);
            selector.douyinEditBtn.onClick.Invoke();
            Check(ComboSDK.ShareRequests == i + 1, "do not replace pending native callback");
            if (i == 0)
            {
                ComboSDK.ShareCallback(new Result<ShareResult> { Error = new Error { Code = ErrorCode.UserCancelled } });
                Check(Toast.Last == "已取消分享", "cancellation is not success");
            }
            else if (i == 1)
            {
                ComboSDK.ShareCallback(null);
                Check(Toast.Last.Contains("失败"), "null callback fails");
            }
            else ComboSDK.ShareCallback(new Result<ShareResult> { IsSuccess = true });
        }
        Check(Toast.Last == "分享成功", "successful native result");
        sdk.CloseShare();
        Check(!sdk.Sharing, "share closed");
        Resources.Config = null;
        var lobby = new AdventureSdk(true);
        lobby.Share(cardPath, 1300, invite.Link);
        SharePlatformView.StartPanel();
        SharePlatformView.Panel.weixinSessionBtn.onClick.Invoke();
        Check(lobby.Sharing && ((ImageShareOptions)ComboSDK.Shared).Text == invite.Link,
            "share lobby best without ad config");
        GameClient.SessionVersion++;
        Toast.Last = "";
        ComboSDK.ShareCallback(new Result<ShareResult> { IsSuccess = true });
        Check(Toast.Last == "", "ignore a late share callback after logout");
        SharePlatformView.Panel.douyinPublishBtn.onClick.Invoke();
        Check(ComboSDK.ShareRequests == 7, "no dispatch after role change");
        lobby.CloseShare();
#endif
        sdk.BeginRun("another");
        GameClient.Error("late");
        Check(sdk.ReportPreview == "", "late report error");
        unconfigured.BeginRun("manual");
        unconfigured.Finish(3, 240, false, false);
        Check(unconfigured.CanReport && !unconfigured.ReportRequested, "manual requires a normal result");
        GameClient.HasSession=false;
        unconfigured.SendReport();
        Check(GameClient.Sent==1, "no report on expired session");
        GameClient.HasSession=true;
        unconfigured.SendReport();
        unconfigured.SendReport();
        Check(GameClient.Sent==2 && GameClient.Latest.rankScore==240 && GameClient.Latest.roundUniqueId=="manual" &&
            !unconfigured.CanReport && unconfigured.ReportPreview.Contains("上报中"), "manual once with actual score");
        GameClient.Accepted();
        Check(unconfigured.ReportPreview.Contains("已接收"), "report acknowledged");
        unconfigured.BeginRun("next");
        GameClient.Accepted();
        Check(unconfigured.ReportPreview=="", "ignore stale acknowledgement");
        unconfigured.Finish(1,1,true,true);
        Check(!unconfigured.CanReport, "debug runs unavailable");
        sdk.Dispose();
        Check(!sdk.CanRevive && !sdk.CanShare && !sdk.Busy, "disposed session");
        Console.WriteLine($"AdventureSdk: {count} checks passed");
    }
}
