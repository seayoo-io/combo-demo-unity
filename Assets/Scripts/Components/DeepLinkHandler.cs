using System.Collections;
using ComboAdventure;
using UnityEngine;

// 深链处理器：监听 iOS/Android 自定义 URL scheme 等深链唤起，并以 Toast 显示链接
// 通过 RuntimeInitializeOnLoadMethod + DontDestroyOnLoad 常驻，跨场景持续生效
public class DeepLinkHandler : MonoBehaviour
{
    // 单例实例
    public static DeepLinkHandler Instance { get; private set; }
    SocialChallenge pending;

    internal SocialChallenge TakeChallenge()
    {
        var value = pending;
        pending = null;
        return value;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnBeforeSceneLoad()
    {
        if (Instance == null)
        {
            GameObject handlerObject = new GameObject("DeepLinkHandler");
            Instance = handlerObject.AddComponent<DeepLinkHandler>();
            DontDestroyOnLoad(handlerObject); // 保证在切换场景时不会被销毁
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // 确保只有一个实例存在
            return;
        }

        // 订阅深链唤起事件：App 已在运行时被深链唤起会回调
        Application.deepLinkActivated += OnDeepLinkActivated;

        // 冷启动：App 被深链直接拉起时，deepLinkActivated 不会再回调，需在启动时主动读取 absoluteURL
        if (!string.IsNullOrEmpty(Application.absoluteURL))
        {
            // 延后一帧，待首个场景加载完成后再弹 Toast
            StartCoroutine(ShowColdStartLink(Application.absoluteURL));
        }
    }

    void OnDestroy()
    {
        Application.deepLinkActivated -= OnDeepLinkActivated;
    }

    // 登录、选角或战斗时只暂存最近一条邀请，由大厅取出并再次检查日期和关卡。
    private void OnDeepLinkActivated(string url)
    {
        if (url != null && url.StartsWith("combo-adventure://challenge", System.StringComparison.Ordinal))
        {
            if (url.TryReadChallenge(out var challenge))
            {
                pending = challenge;
                Log.I($"[冒险] 收到好友挑战 stage={challenge.Stage + 1}");
                Toast.Show("收到挑战，返回冒险大厅后查看");
            }
            else
            {
                Log.W("[冒险] 无效的挑战链接");
                Toast.Show("挑战链接无效");
            }
            return;
        }
        // 经典深链测试仍显示原文，避免把可能含有登录凭证的 URL 写进日志。
        Log.I("DeepLink activated");
        Toast.Show($"DeepLink: {url}");
    }

    // 冷启动场景下延后一帧再处理，避免首个场景尚未加载完成
    private IEnumerator ShowColdStartLink(string url)
    {
        yield return null;
        OnDeepLinkActivated(url);
    }
}
