using Combo;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;
#if UNITY_STANDALONE
using _Core.Storage;
#endif
using System.IO;

public class Game : MonoBehaviour
{
    public PlayerPanel playerPanel;
    public Button openAnnouncementsBtn;
    public Button getAnnouncementsBtn;
    public Image roleImage;
    public Transform leftControlPanel;
    public Transform rightControlPanel;
    public bool AdventureAnnouncementsUnread { get; private set; }
    int announcementRequest;

    void Start()
    {
        Log.I("[Game] 初始化大厅和 SDK 测试入口");
        EventSystem.Register(this);
        var info = ComboSDK.GetLoginInfo();
        if (info == null || string.IsNullOrEmpty(info.comboId))
        {
            Log.W("[Game] 缺少登录信息，返回登录");
            SceneManager.LoadScene("Login");
            return;
        }
        var role = PlayerController.GetPlayer()?.role;
        if (role == null)
        {
            Log.W("[Game] 缺少角色，返回登录");
            SceneManager.LoadScene("Login");
            return;
        }
        Sprite sprite;
        GameManager.Instance.RoleDic.TryGetValue(role.type, out sprite);
        roleImage.sprite = sprite;
        CheckAnnouncements(role.roleId, role.roleLevel);
        GameManager.Instance.SDKConfigLoaded += SetupBtnStatus;
        SetupBtnStatus();
        ComboAdventure.AdventureRoot.Attach(this, info.comboId, role);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SDKConfigLoaded -= SetupBtnStatus;
        EventSystem.UnRegister(this);
    }

    public void OnSetting()
    {
        SettingViewController.ShowSettingView();
    }

    public void OnShare()
    {
        ShareContentViewController.ShowShareContentView();
    }

    public void OnErrorTrack()
    {
        ErrorTrackViewController.ShowDataView();
    }

    public void OnShop()
    {
        UIController.ShowCategoryView();
    }

    public void OnRank()
    {
        UIController.ShowRankView();
    }

    public void OnTask()
    {
        UIController.ShowTaskView();
    }

    public void OnRedeemGiftCode()
    {
        UIController.ShowRedeemGiftCodeView();
    }

    public void OnComplain()
    {
        UIController.ShowComplainParameterView();
    }

    public void OnPlayerInfo()
    {
        PlayerInfoViewController.ShowPlayerInfoView();
    }

    public void OpenAnnouncement()
    {
        UIController.ShowAnnouncementParameterView(true);
    }

    // 使用 GetAnnouncements 方案打开公告（真实数据），供 Scene 中按钮直接绑定
    public void GetAnnouncementsMock()
    {
        var role = PlayerController.GetRoleInfo(PlayerController.GetPlayer());
        var opts = new GetAnnouncementsOptions
        {
            Profile = role.roleId,
            Level = role.roleLevel,
        };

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
                MarkAnnouncementsRead();
            }
            else
            {
                Toast.Show($"获取公告失败：{result.Error.Message}");
            }
        });
    }

    // 使用 Mock 数据打开公告，用于本地测试（保留，不删除）
    public void GetAnnouncementsWithMockData()
    {
        UIController.ShowAnnouncementView();
    }

    public void OpenStatusView()
    {
        StatusManager.OpenStatusView();
    }

    public void OpenMailView()
    {
        MailView.Instantiate();
    }

    [EventSystem.BindEvent]
    void OpenAnnouncement(OpenAnnouncementsEvent evt)
    {
        MarkAnnouncementsRead();
    }

    public void MarkAnnouncementsRead()
    {
        ++announcementRequest;
        SetAnnouncementBadge(false);
    }

    void SetAnnouncementBadge(bool unread)
    {
        AdventureAnnouncementsUnread = unread;
        var image = FindImageByTag(openAnnouncementsBtn.transform, "announcement");
        if (image != null) image.gameObject.SetActive(unread);
        var getAnnoImage = FindImageByTag(getAnnouncementsBtn.transform, "announcement");
        if (getAnnoImage != null)
            getAnnoImage.gameObject.SetActive(unread);
    }

    [EventSystem.BindEvent]
    void ChangeRole(ChangeRoleEvent evt)
    {
        Sprite sprite;
        GameManager.Instance.RoleDic.TryGetValue(evt.role.type, out sprite);
        roleImage.sprite = sprite;
        CheckAnnouncements(evt.role.roleId, evt.role.roleLevel);
    }

    internal void CheckAnnouncements(string profile = null, int? level = null, bool silent = false)
    {
        int request = ++announcementRequest;
        var opts = new CheckAnnouncementsOptions();
        if(profile != null)
        {
            opts = new CheckAnnouncementsOptions()
            {
                Profile = profile,
                Level = (int)level
            };
        }
        Log.D("[Game] 检查公告红点");
        ComboSDK.CheckAnnouncements(opts, res =>{
            if (!this || request != announcementRequest) return;
            if(res.IsSuccess)
            {
                SetAnnouncementBadge(res.Data.newAnnouncementsAvailable);
                Log.D($"[Game] 检查公告完成 unread={AdventureAnnouncementsUnread}");
            }
            else
            {
                Log.W("[Game] 检查公告失败");
                if (!silent) Toast.Show($"检查公告信息失败：{res.Error.Message}");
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

    private void SetupBtnStatus()
    {
        var config = GameManager.Instance.sdkConfig;
        Log.I($"[Game] 刷新 SDK 按钮，配置就绪={config != null}");
        Button shareBtn = leftControlPanel.Find("share_btn")?.GetComponent<Button>();
        if (shareBtn != null)
        {
            shareBtn.gameObject.SetActive(SharePlatformViewController.HasTargets);
        }
        Button taskBtn = rightControlPanel.Find("task_btn")?.GetComponent<Button>();
        if (taskBtn != null)
        {
            taskBtn.gameObject.SetActive(config?.supportAds == true);
        }
    }
}
