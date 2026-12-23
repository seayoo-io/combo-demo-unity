using System;
using UnityEngine;
using UnityEngine.UI;
using Combo;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        Game host;
        bool online => host != null;
        CanvasGroup original;
        Button returnButton;
        QuitGameController quit;
        HttpDnsTest dns;
        Reporter reporter;
        int circles;
        string roleTitle;

        public static void Attach(Game game, string account, Role role)
        {
            if (PlayerPrefs.GetInt(Pref+"disabled")==1 || game.GetComponent<AdventureRoot>()!=null) return;
            if (string.IsNullOrEmpty(account) || role==null || string.IsNullOrEmpty(role.roleId))
            {
                Debug.LogWarning("[Demo] Adventure skipped, missing identity");
                return;
            }
            var root = game.gameObject.AddComponent<AdventureRoot>();
            root.host=game;
            root.roleTitle=role.roleName;
            root.store=new MechStore(account,role);
            string partition=string.Join("|",GameClient.GetClientEndPoint(),ComboSDK.GetGameId(),account,
                role.zoneId.ToString(),role.serverId.ToString(),role.roleId);
            root.Bind(partition);
        }

        void Bind(string partition)
        {
            original=gameObject.AddComponent<CanvasGroup>();
            quit=GetComponent<QuitGameController>();
            dns=FindObjectOfType<HttpDnsTest>();
            reporter=FindObjectOfType<Reporter>();
            if (reporter) circles=reporter.numOfCircleToShow;
            if(online)
            {
                // A child of the original canvas, so legacy popups cover the return button.
                var obj=new GameObject("ReturnToAdventure",typeof(RectTransform),typeof(Image),typeof(Button));
                var rt=(RectTransform)obj.transform;
                rt.SetParent(transform,false);
                rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,1);
                rt.anchoredPosition=new Vector2(0,-8);
                rt.sizeDelta=new Vector2(132,36);
                obj.GetComponent<Image>().color=new Color32(19,39,78,245);
                returnButton=obj.GetComponent<Button>();
                returnButton.targetGraphic=obj.GetComponent<Image>();
                var label=new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                label.rectTransform.SetParent(rt,false);
                label.rectTransform.sizeDelta=rt.sizeDelta;
                label.font=Resources.Load<Font>("Fonts/RoundFonts");
                label.fontSize=18;
                label.alignment=TextAnchor.MiddleCenter;
                label.text="返回冒险";
                label.raycastTarget=false;
                returnButton.onClick.AddListener(()=>SetClassic(false));
            }
            try
            {
                Setup(partition);
                if (store?.Enabled==true) store.Refresh();
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                RestoreHost();
                Destroy(this);
            }
        }

#if COMBO_ADVENTURE_MAC
        void FocusClassicAction()
        {
            var settings = FindObjectOfType<SettingView>();
            if (settings)
            {
                bool logout = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                (logout ? settings.logoutBtn : settings.cancelBtn).FocusIfVisible();
                return;
            }
            var results = FindObjectOfType<APIStatusView>();
            if (results) { results.backBtn.FocusIfVisible(); return; }
            var status = FindObjectOfType<StatusView>();
            if (status)
            {
                var close = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                (close ? status.closeBtn : status.apiStatusBtn).FocusIfVisible();
                return;
            }
            returnButton.FocusIfVisible();
        }
#endif

        void SetClassic(bool visible)
        {
            if (classic && !visible) reloadLetters = true;
            if (classic && !visible && store?.Enabled==true && !store.Loading) store.Refresh();
#if COMBO_ADVENTURE_MAC
            if (classic && !visible) returnedFromClassicFrame = Time.frameCount;
#endif
            classic=visible;
            original.alpha=visible?1:0;
            original.blocksRaycasts=original.interactable=visible;
            if(quit) quit.enabled=visible;
            if(dns) dns.enabled=visible;
            if(reporter) reporter.numOfCircleToShow=visible ? circles : int.MaxValue;
            if(returnButton) returnButton.gameObject.SetActive(visible);
            var es=UnityEngine.EventSystems.EventSystem.current;
            if(es) es.SetSelectedGameObject(null);
            if(visible) Track("进入经典 SDK 面板");
            Go(HasBattle ? Page.Pause : Page.Lobby);
        }

        void RestoreHost()
        {
            if(reporter) reporter.numOfCircleToShow=circles;
            if(quit) quit.enabled=true;
            if(dns) dns.enabled=true;
            if(original)
            {
                original.alpha=1;
                original.blocksRaycasts=original.interactable=true;
                Destroy(original);
            }
            if(returnButton) Destroy(returnButton.gameObject);
        }

        static readonly string[] Modules =
        {
            "个人中心", "商城与支付", "广告任务", "分享", "公告网页", "获取公告", "本地公告",
            "排行榜", "自定义举报", "礼包码", "邮件", "API 状态", "异常跟踪", "设置与上报"
        };
        static readonly string[] Keywords =
        {
            "账号 角色 等级 客服 ManageAccount ChangePassword DeleteAccount ContactSupport",
            "内购 兑换 Purchase OfferCode", "PreloadAd ShowAd", "Share", "OpenAnnouncements",
            "GetAnnouncements", "Mock", "排行举报 Complain", "Complain context", "RedeemGiftCode",
            "WebSocket Mail", "GetLoginInfo GetGameId GetDeviceId GetVersion GetVersionNative GetDownloadUrl CheckAnnouncements GetDistro GetVariant GetAvailableShareTargets",
            "Sentry Crash Capture", "Logout ResetGuest OpenAppSettings OpenGameUrl LanguagePreference OpenShortLink PromoPseudoPurchase role_login role_activity_points round_end battle_result card_draw draw_card"
        };

        void OpenModule(int index)
        {
            if (!online)
            {
                Track("SDK 入口已失效");
                return;
            }
            if (index == 3 && !SharePlatformViewController.HasTargets)
            {
                Track("当前平台没有可用的分享渠道");
                Tip("当前平台没有可用的分享渠道");
                return;
            }
            var config=GameManager.Instance.sdkConfig;
            if(index==2 && config?.supportAds!=true)
            {
                Track("广告任务不可用，发行配置就绪=" + (config != null));
                Tip(config==null?"发行配置尚未就绪，请重试":"当前发行版本未开启此功能");
                return;
            }
            SetClassic(true);
            Track("测试入口  " + Modules[index]);
            switch(index)
            {
                case 0: host.OnPlayerInfo(); break;
                case 1: host.OnShop(); break;
                case 2: host.OnTask(); break;
                case 3: host.OnShare(); break;
                case 4: host.OpenAnnouncement(); break;
                case 5: host.GetAnnouncementsMock(); break;
                case 6: host.GetAnnouncementsWithMockData(); break;
                case 7: host.OnRank(); break;
                case 8: host.OnComplain(); break;
                case 9: host.OnRedeemGiftCode(); break;
                case 10: host.OpenMailView(); break;
                case 11: host.OpenStatusView(); break;
                case 12: host.OnErrorTrack(); break;
                case 13: host.OnSetting(); break;
            }
        }
    }
}
