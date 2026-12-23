using System;
using System.Collections.Generic;
using Combo;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public bool sdkIsLogin { get; set; }
    public int ZoneId { get; set; }
    public int ServerId { get; set; }
    public string ServerName { get; set; }
    public string ZoneName { get; set; }
    public int gold { get; set; }
    public Dictionary<int, Sprite> RoleDic = new Dictionary<int, Sprite>();
    public GameConfig config; // 游戏初始化配置
    public ComboSDKConfig sdkConfig { get; private set; } // ComboSDK 配置（domains）
    public bool IsSDKConfigLoading { get; private set; }
    public event Action SDKConfigLoaded;
    private int configRequest;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnBeforeSceneLoad()
    {
        if (Instance == null)
        {
            GameObject gameManagerObject = new GameObject("GameManager");
            Instance = gameManagerObject.AddComponent<GameManager>();
            DontDestroyOnLoad(gameManagerObject); // 保证在切换场景时不会被销毁
            Instance.RetrySDKConfig();
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // 确保只有一个实例存在
        }
    }

    // 默认角色头像
    public void SetupDefaultRole(Role role)
    {
        if (role == null)
        {
            Log.E("设置默认角色资源失败：角色信息为空");
            return;
        }

        var replacingExistingRole = RoleDic.ContainsKey(role.type);
        Log.I($"开始设置默认角色资源：roleType={role.type}, replacingExistingRole={replacingExistingRole}");
        Sprite sprite = Resources.Load<Sprite>("Textures/itemIcon/Character_Sample01");
        if (sprite == null)
        {
            Log.W($"默认角色头像加载失败：roleType={role.type}");
        }

        RoleDic[role.type] = sprite;
        Log.I($"默认角色资源设置成功：roleType={role.type}");
    }

    // 获取游戏初始化配置
    public void GetGameConfig(Action onSuccess, Action onFail)
    {
        Log.I("Start Get Game Config");
        GameClient.GetGameConfig((GameConfig cfg) =>
        {
            Log.I($"Get Game Success, create_role_enabled:{cfg.createRoleEnabled}");
            config = cfg;
            onSuccess.Invoke();
        }, (error) =>
        {
            Toast.Show($"获取参数失败: {error}");
            Log.E("Get Game Config Fail: " + error);
            onFail.Invoke();
        });
    }

    // 加载 SDK 配置（用于根据 Domains 控制 Demo 功能可用性）
    public void RetrySDKConfig()
    {
        if (sdkConfig != null || IsSDKConfigLoading)
        {
            Log.I("[SDK 配置] 已就绪或正在请求，忽略重复加载");
            return;
        }
        Log.I("[SDK 配置] 准备加载发行版本能力");
        var buildKey = BuildParams.GetBuildKey();
        if (string.IsNullOrWhiteSpace(buildKey))
        {
            Log.W("[SDK 配置] 缺少 Build Key");
            Toast.Show("请先设置 Build Key");
            return;
        }

        var request = ++configRequest;
        IsSDKConfigLoading = true;
        try
        {
            Log.I($"[SDK 配置] 开始请求 #{request}");
            GameClient.GetDomains(BuildParams.GetGameId(), buildKey, ComboSDK.GetDistro(),
                domains =>
                {
                    // 超时只开放重试。如尚未发起新请求，仍接受同一次请求的迟到结果。
                    if (this == null || request != configRequest || sdkConfig != null) return;
                    if (domains == null || domains.Count == 0)
                    {
                        FailSDKConfig(request, "域列表为空");
                        return;
                    }
                    sdkConfig = new ComboSDKConfig(domains);
                    IsSDKConfigLoading = false;
                    Log.I($"[SDK 配置] 加载成功 #{request} 分享={sdkConfig.supportShare} 广告={sdkConfig.supportAds}");
                    SDKConfigLoaded?.Invoke();
                },
                _ => FailSDKConfig(request, "请求失败"));
            if (IsSDKConfigLoading) StartCoroutine(WaitForSDKConfig(request));
        }
        catch (Exception ex)
        {
            FailSDKConfig(request, ex.GetType().Name);
        }
    }

    // GetDomains 在返回列表中没有当前发行版本时不会触发回调，不能一直禁止重试。
    private System.Collections.IEnumerator WaitForSDKConfig(int request)
    {
        yield return new WaitForSecondsRealtime(15f);
        FailSDKConfig(request, "等待超时");
    }

    private void FailSDKConfig(int request, string reason)
    {
        if (this == null || request != configRequest || !IsSDKConfigLoading) return;
        IsSDKConfigLoading = false;
        Log.W($"[SDK 配置] {reason} #{request}，可重试");
    }
}
