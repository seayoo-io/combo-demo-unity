using ComboAdventure;
using Combo;
using UnityEngine;

public class AdManager : MonoBehaviour
{
    public PlayerPanel playerPanel;
    private int adReward = 500;
    private bool pendedReward = false;
    private RewardedAd manualAd;
    void Start()
    {
        EventSystem.Register(this);
    }

    void Update()
    {
        manualAd?.Tick();
        AdPreload.Tick();
    }

    void OnDestroy()
    {
        manualAd?.Cancel();
        EventSystem.UnRegister(this);
    }

    [EventSystem.BindEvent]
    void HandlePreloadAdEvent(PreloadAdEvent evt)
    {
        OnPreloadAd(evt.placementId, evt.scenarioId);
    }

    [EventSystem.BindEvent]
    void HandleShowAdEvent(ShowAdEvent evt)
    {
        OnShowAd(evt.placementId, evt.scenarioId);
    }

    public void OnPreloadAd(string placementId, string scenarioId)
    {
        if (string.IsNullOrEmpty(placementId))
        {
            Log.W("[广告] 预加载参数无效，未填写广告位");
            Toast.Show("广告位ID不能为空");
            return;
        }
        UIController.ShowLoading();
        var opts = new PreloadAdOptions
        {
            placementId = placementId,
            scenarioId = scenarioId
        };
        Log.I($"PreloadAd PlacementId: {opts.placementId} ScenarioId: {scenarioId}");
        AdPreload.Manual(placementId, done =>
        {
            if (this == null) { done(null); return; }
            ComboSDK.PreloadAd(opts, done);
        }, r =>
        {
            if (this == null) return;
            UIController.HideLoading();
            if (r == null || (r.IsSuccess && r.Data == null))
            {
                Log.W("[广告] 手测预加载无结果");
                Toast.Show("广告预加载未完成，请稍后重试");
            }
            else if (r.IsSuccess)
            {
                var result = r.Data;
                Toast.Show($"广告 {result.placementId} 预加载成功");
                Log.I("广告预加载成功: PlacementId - " + result.placementId);
            }
            else
            {
                var err = r.Error;
                Toast.Show($"广告 {opts.placementId} 预加载失败\n{err.Message}");
                Log.E("广告预加载失败: " + err.Code);
            }
        });
    }

    public void OnShowAd(string placementId, string scenarioId)
    {
        if (string.IsNullOrEmpty(placementId))
        {
            Log.W("[广告] 展示参数无效，未填写广告位");
            Toast.Show("广告位ID不能为空");
            return;
        }
        if (manualAd != null && manualAd.Pending)
        {
            Log.W("[广告] 测试广告仍在展示");
            Toast.Show("请等待上次广告结束");
            return;
        }

        var opts = new ShowAdOptions { placementId = placementId, scenarioId = scenarioId };
        var player = PlayerController.GetPlayer();
        var role = player?.role;
        var loading = LoadingView.Instantiate();
        loading.Show();
        manualAd = new RewardedAd("手动测试");
        manualAd.Show(opts, status =>
        {
            if (loading != null)
            {
                loading.Destroy();
                loading = null;
            }
            switch (status)
            {
                case ShowAdStatus.START:
                    Toast.Show("广告开始播放");
                    break;
                case ShowAdStatus.CLICKED:
                    Toast.Show("广告被点击");
                    break;
                case ShowAdStatus.CLOSED:
                    Toast.Show("广告被关闭");
                    break;
                case ShowAdStatus.REWARDED:
                    if (player == null || player != PlayerController.GetPlayer() || player.role != role)
                    {
                        Log.W("[广告] 测试角色已失效，忽略奖励");
                        return;
                    }
                    pendedReward = true;
                    RequestUpdateCoinEvent.Invoke(new RequestUpdateCoinEvent { coinOffset = adReward });
                    Toast.Show("广告播放完成，获得奖励");
                    break;
            }
        }, (granted, error) =>
        {
            if (loading != null) loading.Destroy();
            if (!granted) Toast.Show($"广告 {placementId}\n{error}");
        });
    }

    [EventSystem.BindEvent]
    private void OnCoinUpdated(CoinUpdatedEvent evt) {
        if (!pendedReward) {
            return;
        }

        pendedReward = false;
        UIController.Alert(UIAlertType.Stackable, "收到奖励", $"获得 {adReward} 金币，当前有 {evt.coin} 金币", "确定", ()=>{});
    }
}
