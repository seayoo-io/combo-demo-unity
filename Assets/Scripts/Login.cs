using System;
using System.Collections.Generic;
using System.Linq;
using Combo;
using ThinkingData.Analytics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Login : MonoBehaviour
{
    private static readonly int MAX_LOGIN_RETRY = 3;
    private static bool isFirstStart = true;
    public Button enterGameBtn;
    public Button loginBtn;
    public Button logoutBtn;
    public Button contactSupportBtn;
    public Button switchAccountBtn;
    public Button openAnnouncementsBtn;
    public Button getAnnouncementsBtn;
    public Button openShortLinkBtn;
    public Button smallBtn;
    public Button middleBtn;
    public Button bigBtn;

    private int loginRetryCount = 0;
    private string lastError = "";
    private bool autoLoginOnStart;
    private bool logoutPending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    public static void SetupByAfterAssembliesLoaded()
    {
        // Reset even when the editor enters play mode without reloading the domain.
        isFirstStart = true;
        ComboSDK.OnKickOut(result =>
        {
            if (result.IsSuccess)
            {
                if (result.Data.shouldExit)
                {
                    Log.W("[Login] SDK 要求退出游戏");
                    Application.Quit();
                }
                else
                {
                    Log.W("[Login] 登录状态失效，返回登录页");
                    GameClient.Logout();
                    ClearPlayerSession();
                    SceneManager.LoadScene("Login");
                }
            }
            else
            {
                Log.E(result.Error.DetailMessage);
                Application.Quit();
            }
        });
    }

    void Awake()
    {
        EventSystem.Register(this);

        if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
        {
            smallBtn.interactable = false;
            middleBtn.interactable = false;
            bigBtn.interactable = false;
        }


    }
    void Start()
    {
        // Login can be revisited after logout or a kick. Auto-login only on cold start.
        autoLoginOnStart = isFirstStart;
        isFirstStart = false;
        Log.I($"[Login] 启动 SDK 登录流程，首次启动={autoLoginOnStart}");
        BeginLogin();
    }

#if COMBO_ADVENTURE_MAC
    void Update()
    {
        if (!Input.anyKeyDown) return;
        if (!enterGameBtn.isActiveAndEnabled)
        {
            if (!Input.GetKeyDown(KeyCode.Tab)) return;
            var recent = FindObjectOfType<Seayoo.ComboSDK.Windows.Account.View.SeayooAccountTokenLoginView>();
            if (recent) recent.enterGameBtn.FocusIfVisible();
            else loginBtn.FocusIfVisible();
            return;
        }
        var servers = FindObjectOfType<ServerView>();
        if (servers)
        {
            if (Input.GetKeyDown(KeyCode.Tab)) servers.enterCreateRoleBtn.FocusIfVisible();
            // Zone tabs listen for pointer clicks only. Use the same tab selection
            // handler for numeric shortcuts on desktop.
            for (int i = 0; i < Mathf.Min(9, servers.zoneParentTransform.childCount); ++i)
            {
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) continue;
                var zone = servers.zoneParentTransform.GetChild(i).GetComponent<TabButtonView>();
                if (zone && zone.GetComponent<Button>().FocusIfVisible())
                    servers.tabGroup.OnTabSelected(zone.button);
            }
            return;
        }
        if (!Input.GetKeyDown(KeyCode.Tab)) return;
        var create = FindObjectOfType<RoleSelectView>();
        if (create)
        {
            if (string.IsNullOrEmpty(create.nameInputField.text))
                create.nameInputField.FocusIfVisible();
            else
                create.confirmBtn.FocusIfVisible();
            return;
        }
        var roles = FindObjectOfType<SelectView>();
        if (roles)
        {
            if (roles.enterGameBtn.IsInteractable()) roles.enterGameBtn.FocusIfVisible();
            else if (roles.parentTransform.childCount > 0)
            {
                var slot = roles.parentTransform.GetChild(0).GetComponent<SlotView>();
                if (slot && slot.slotType == SlotType.ADD) slot.clickBtn.FocusIfVisible();
            }
            return;
        }
        enterGameBtn.FocusIfVisible();
    }
#endif

    void BeginLogin()
    {
        CheckAnnouncements();
        if (GameManager.Instance.sdkIsLogin)
        {
            if (!string.IsNullOrEmpty(ComboSDK.GetLoginInfo()?.comboId))
            {
                ShowEnterGameBtn();
                return;
            }
            Log.W("[Login] SDK 会话已失效，等待手动登录");
            GameClient.Logout();
            ClearPlayerSession();
            autoLoginOnStart = false;
        }
        var buildParams = BuildParams.Load();

        if (buildParams.hotUpdate || buildParams.forceUpdate)
        {
            UpdateGameViewController.Show(buildParams.forceUpdate);
        }
        else
        {
            LoginInit();
        }
        if (!ComboSDK.IsFeatureAvailable(Feature.CONTACT_SUPPORT))
        {
            contactSupportBtn.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        EventSystem.UnRegister(this);
    }

    [EventSystem.BindEvent]
    void OnUpdateGame(UpdateGameFinishedEvent evt)
    {

        LoginInit();
    }

    void LoginInit()
    {
        loginRetryCount = 0;
        ShowLoginBtn();
        if (!autoLoginOnStart)
        {
            Log.I("[Login] 登录页就绪，等待手动登录");
            return;
        }

        autoLoginOnStart = false;
        LoadingBar.Show();
        enterGameBtn.interactable = false;
        AutoLogin();
    }

    public void OnLogin()
    {
        LoginGame(() =>
        {
            ShowEnterGameBtn();
        }, () =>
        {
            ShowLoginBtn();
        });
    }

    public void OnEnterGame()
    {
        if (GameManager.Instance.config.createRoleEnabled)
        {
            ServerView.Instantiate();
        }
        else
        {
            Log.I("ServerList is not show");
            SceneManager.LoadScene("Game");
            Role role = PlayerController.GetDefaultRole();
            GameManager.Instance.SetupDefaultRole(role);
            var newPlayer = PlayerController.SpawnPlayer(role);
            PlayerController.PlayerEnterGame(newPlayer.GetComponent<Player>());
            DontDestroyOnLoad(newPlayer);
        }
    }

    public void OnLogout()
    {
        Logout(false);
    }

    internal static void ClearPlayerSession()
    {
        isFirstStart = false;
        if (GameManager.Instance != null) GameManager.Instance.sdkIsLogin = false;
        var player = PlayerController.GetPlayer();
        if (player == null) return;
        PlayerController.ClearInfo(player);
        Destroy(player.gameObject);
    }

    private void Logout(bool switchAccount)
    {
        if (logoutPending)
        {
            Log.W("[Login] 已在登出，忽略重复操作");
            return;
        }
        Log.I(switchAccount ? "[Login] 开始切换账号" : "[Login] 开始登出");
        logoutPending = true;
        enterGameBtn.interactable = logoutBtn.interactable = switchAccountBtn.interactable = false;
        ComboSDK.Logout(result =>
        {
            if (this == null) return;
            logoutPending = false;
            enterGameBtn.interactable = logoutBtn.interactable = switchAccountBtn.interactable = true;
            if (result.IsSuccess)
            {
                GameClient.Logout();
                ClearPlayerSession();
                CheckAnnouncements();
                Log.I("[Login] 登出成功");
                Toast.Show(string.IsNullOrEmpty(result.Data?.comboId) ? "用户未登录" : $"用户 {result.Data.comboId} 退出登录");
                ShowLoginBtn();
                if (switchAccount) OnLogin();
            }
            else
            {
                Toast.Show($"登出失败: {result.Error.Message}");
                Log.E("登出失败：" + result.Error.ToString());
            }
        });
    }

    private void CheckAndUpdateGame(Action OnCancel)
    {
#if UNITY_WEBGL
        Log.W("[Login] WebGL 无 UpdateApp 接口");
        Toast.Show("请关闭后重新打开游戏以获取更新");
        OnCancel?.Invoke();
#else
        // 使用聚合更新接口 UpdateApp，由 SDK 内部判断当前发行版本走渠道更新
        // 还是跳转浏览器/应用商店下载，不再自行判断 IsFeatureAvailable(UPDATE_GAME)
        ComboSDK.UpdateApp(result =>
        {
            if (result.IsSuccess)
            {
                Toast.Show("更新成功");
            }
            else
            {
                Toast.Show("更新失败：" + result.Error.ToString());
                OnCancel.Invoke();
            }
        });
#endif
    }

    public void OnContactSupport()
    {
        ComboSDK.ContactSupport();
    }

    public void OnSwitchAccount()
    {
        Logout(true);
    }

    internal static void ShowExpiredSession(Action closeLoginView)
    {
        Log.W("[Login] 游戏会话失效，提示重新登录");
        UIController.Alert(UIAlertType.Singleton, "提示", "登录状态失效，请重新登录", "切换账号", () =>
        {
            // Role windows can also be opened from Game, which has no Login component.
            var login = FindObjectOfType<Login>();
            if (login == null)
            {
                SettingViewController.OnLogout();
                return;
            }
            login.OnSwitchAccount();
            closeLoginView();
        });
    }

    public void OpenAnnouncement()
    {
        UIController.ShowAnnouncementParameterView(false);
    }

    // 使用 GetAnnouncements 方案打开公告（真实数据），供 Scene 中按钮直接绑定
    public void GetAnnouncementsMock()
    {
        var opts = new GetAnnouncementsOptions();
        UIController.ShowLoading();
        ComboSDK.GetAnnouncements(opts, result =>
        {
            UIController.HideLoading();
            if (result.IsSuccess)
            {
                var items = result.Data.Announcements;
                Log.D($"[GetAnnouncements] count={items.Count}");
                foreach (var a in items)
                    Log.D($"[GetAnnouncements] id={a.Id} title={a.Title} subtitle={a.Subtitle} format={a.Format} lang={a.Lang} publishedAt={a.PublishedAt} content={a.Content}");

                var announcements = items
                    .Select(a => new AnnouncementData
                    {
                        Id = a.Id,
                        Title = a.Title,
                        Subtitle = a.Subtitle,
                        Content = a.Content,
                        Format = a.Format,
                        Lang = a.Lang,
                        PublishedAt = a.PublishedAt,
                    })
                    .ToList();
                UIController.ShowAnnouncementView(announcements);
                var openAnnoImage = FindImageByTag(openAnnouncementsBtn.transform, "announcement");
                if (openAnnoImage != null) openAnnoImage.gameObject.SetActive(false);
                var getAnnoImage = FindImageByTag(getAnnouncementsBtn.transform, "announcement");
                if (getAnnoImage != null) getAnnoImage.gameObject.SetActive(false);
            }
            else
            {
                Toast.Show($"获取公告失败：{result.Error.Message}");
            }
        });
    }

    [EventSystem.BindEvent]
    void OpenAnnouncement(OpenAnnouncementsEvent evt)
    {
        var image = FindImageByTag(openAnnouncementsBtn.transform, "announcement");
        image.gameObject.SetActive(false);
        var getAnnoImage = FindImageByTag(getAnnouncementsBtn.transform, "announcement");
        if (getAnnoImage != null)
            getAnnoImage.gameObject.SetActive(false);
    }

    public void OpenShortLink()
    {
        UIController.ShowShortLinkView();
    }

    public void SmallWindow()
    {
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.SetResolution(600, 400, false);
    }

    public void MiddleWindow()
    {
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.SetResolution(1280, 720, false);
    }

    public void BigWindow()
    {
        Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
        Screen.fullScreen = true;
    }


    private void LoginGame(Action onSuccess, Action onFail)
    {
        void GameClientLogin(LoginResult result) =>
            GameClient.Login(
                result.loginInfo.identityToken,
                isSuccess =>
                {
                    if (this == null || !GameManager.Instance.sdkIsLogin) return;
                    UIController.HideLoading();
                    if (isSuccess)
                    {
                        Toast.Show($"游戏客户端登录成功");
                        Log.I("游戏客户端登录成功");
                        onSuccess.Invoke();
                    }
                    else
                    {
                        Toast.Show($"游戏客户端登录失败");
                        Log.E("游戏客户端登录失败");
                        onFail.Invoke();
                    }
                }
            );

        ComboSDK.Login(r =>
        {
            if (this == null) return;
            if (r.IsSuccess)
            {
                var result = r.Data;
                Log.I(
                    $"SDK 登录成功"
                );
                TDAnalytics.Track(
                    "sdk_login",
                    new Dictionary<string, object>() { { "role_name", "test_player" } }
                );
                GameManager.Instance.sdkIsLogin = true;
                UIController.ShowLoading();
                GameClientLogin(result);
            }
            else
            {
                UIController.HideLoading();
                var error = r.Error;
                if (error.Code == Combo.ErrorCode.UserCancelled)
                {
                    lastError = Combo.ErrorCode.UserCancelled;
                    Toast.Show("用户取消登录");
                }
                else
                {
                    lastError = "";
                    Toast.Show($"登录失败：{error.Message}");
                }
                Log.E("登录失败: " + error.DetailMessage);
                onFail.Invoke();
            }
        });
    }

    private void AutoLogin()
    {

        LoginGame(() =>
        {
            ShowEnterGameBtn();
        }, () =>
        {
            if (++loginRetryCount > MAX_LOGIN_RETRY)
            {
                ShowLoginBtn();
                return;
            }
            else
            {
                if (lastError == Combo.ErrorCode.UserCancelled)
                {
                    ShowLoginBtn();
                    Toast.Show("用户取消登录");
                    return;
                }
                Toast.Show($"登录失败，正在重试 ({loginRetryCount}/{MAX_LOGIN_RETRY})");
                Invoke(nameof(AutoLogin), 0.3f);
            }
        });
    }

    private void ShowLoginBtn()
    {
        enterGameBtn.gameObject.SetActive(false);
        loginBtn.gameObject.SetActive(true);
        logoutBtn.gameObject.SetActive(false);
        switchAccountBtn.gameObject.SetActive(false);

    }

    private void ShowEnterGameBtn()
    {
        GameManager.Instance.GetGameConfig(() =>
        {
            if (this == null || !GameManager.Instance.sdkIsLogin) return;
            var btnText = enterGameBtn.GetComponentInChildren<Text>();
            btnText.text = GameManager.Instance.config.createRoleEnabled ? "选择服务器" : "进入游戏";
            enterGameBtn.interactable = true;
            enterGameBtn.gameObject.SetActive(true);
            loginBtn.gameObject.SetActive(false);
            logoutBtn.gameObject.SetActive(true);
            switchAccountBtn.gameObject.SetActive(true);
        }, () =>
        {
            if (this == null || !GameManager.Instance.sdkIsLogin) return;
            enterGameBtn.interactable = false;
            enterGameBtn.gameObject.SetActive(false);
            loginBtn.gameObject.SetActive(true);
            logoutBtn.gameObject.SetActive(false);
            switchAccountBtn.gameObject.SetActive(false);
        });
    }

    [EventSystem.BindEvent]
    private void OnLoadGameFinished(GameLoadFinishedEvent evt)
    {
        if (logoutPending) return;
        loginBtn.interactable = true;
        enterGameBtn.interactable = true;
        logoutBtn.interactable = true;
        switchAccountBtn.interactable = true;
    }

    private void CheckAnnouncements(string profile = null, int? level = null)
    {
        var opts = new CheckAnnouncementsOptions();
        if (profile != null)
        {
            opts = new CheckAnnouncementsOptions()
            {
                Profile = profile,
                Level = (int)level
            };
        }
        ComboSDK.CheckAnnouncements(opts, res =>
        {
            if (this == null) return;
            if (res.IsSuccess)
            {
                var image = FindImageByTag(openAnnouncementsBtn.transform, "announcement");
                image.gameObject.SetActive(res.Data.newAnnouncementsAvailable);
                var getAnnoImage = FindImageByTag(getAnnouncementsBtn.transform, "announcement");
                if (getAnnoImage != null)
                    getAnnoImage.gameObject.SetActive(res.Data.newAnnouncementsAvailable);

                // if (!res.Data.newAnnouncementsAvailable)
                // {
                //     return;
                // }

                // var announcementOpts = new OpenAnnouncementsOptions()
                // {
                //     Width = 100,
                //     Height = 100,
                // };
                // Log.I($"OpenAnnouncementsOptions: 未登录状态");

                // ComboSDK.OpenAnnouncements(announcementOpts, result =>
                // {
                //     if (result.IsSuccess)
                //     {
                //         OpenAnnouncementsEvent.Invoke();
                //         Log.I("公告打开成功");
                //     }
                //     else
                //     {
                //         Toast.Show($"公告打开失败：{result.Error.Message}");
                //     }
                // });
            }
            else
            {
                Toast.Show($"检查公告信息失败：{res.Error.Message}");
            }
        });
    }


    private Image FindImageByTag(Transform parent, string tag)
    {
        foreach (Transform child in parent)
        {
            if (child.CompareTag(tag))
            {
                Image image = child.GetComponent<Image>();
                if (image != null)
                {
                    return image;
                }
            }
            Image foundImage = FindImageByTag(child, tag);
            if (foundImage != null)
            {
                return foundImage;
            }
        }
        return null;
    }

}
