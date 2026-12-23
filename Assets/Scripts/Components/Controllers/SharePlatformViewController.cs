using System;
using Combo;
using UnityEngine;
using UnityEngine.UI;

public enum ShareType
{
    Image,
    Video,
    Link
}
public class SharePlatformViewController : MonoBehaviour
{
    public Button systemBtn;
    public Button taptapBtn;
    public Button agoraBtn;
    public Button weixinSessionBtn;
    public Button weixinTimelineBtn;
    public Button weixinFavoriteBtn;
    public Button weiboBtn;
    public Button douyinEditBtn;
    public Button douyinPublishBtn;
    public Button douyinContactsBtn;
    public Button qqBtn;
    public Button qzoneBtn;
    public Button[] buttons = new Button[] {};
    private ImageShareOptions imageShareOptions;
    private VideoShareOptions videoShareOptions;
    private LinkShareOptions linkShareOptions;
    private ShareType shareType = ShareType.Image;
    private ShareTarget[] targets;
    private Func<bool> cardSession;
    private bool waiting;

    // Ask the installed SDK. A distribution's domain list does not describe system share.
    internal static ShareTarget[] AvailableTargets
    {
        get
        {
            try
            {
                var available = ComboSDK.GetAvailableShareTargets() ?? Array.Empty<ShareTarget>();
                var known = Array.FindAll(available, target => Enum.IsDefined(typeof(ShareTarget), target));
                Log.I($"[分享] SDK 可用目标数={known.Length}");
                return known;
            }
            catch (Exception e)
            {
                Log.W($"[分享] 获取可用目标失败 {e.GetType().Name}");
                return Array.Empty<ShareTarget>();
            }
        }
    }

    public static bool HasTargets => AvailableTargets.Length != 0;

    internal void BindCard(ShareTarget[] available, Func<bool> isCurrent, ImgShareEvent content)
    {
        targets = available;
        cardSession = isCurrent;
        ImgShareContent(content);
    }

    void Awake()
    {
        EventSystem.Register(this);
    }

    void Start()
    {
        SetSharePlatformButtonActive();
        systemBtn.onClick.AddListener(() => Share(ShareTarget.SYSTEM));
        taptapBtn.onClick.AddListener(() => Share(ShareTarget.TAPTAP));
        agoraBtn.onClick.AddListener(() => Share(ShareTarget.AGORA));
        weixinSessionBtn.onClick.AddListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_SESSION));
        weixinTimelineBtn.onClick.AddListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_TIMELINE));
        weixinFavoriteBtn.onClick.AddListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_FAVORITE));
        weiboBtn.onClick.AddListener(() => Share(ShareTarget.WEIBO));
        douyinEditBtn.onClick.AddListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_EDIT));
        douyinPublishBtn.onClick.AddListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_PUBLISH));
        douyinContactsBtn.onClick.AddListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_CONTACTS));
        qqBtn.onClick.AddListener(() => Share(ShareTarget.QQ, ShareScene.QQ));
        qzoneBtn.onClick.AddListener(() => Share(ShareTarget.QQ, ShareScene.QZONE));
    }

    void OnDestroy()
    {
        systemBtn.onClick.RemoveListener(() => Share(ShareTarget.SYSTEM));
        taptapBtn.onClick.RemoveListener(() => Share(ShareTarget.TAPTAP));
        agoraBtn.onClick.RemoveListener(() => Share(ShareTarget.AGORA));
        weixinSessionBtn.onClick.RemoveListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_SESSION));
        weixinTimelineBtn.onClick.RemoveListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_TIMELINE));
        weixinFavoriteBtn.onClick.RemoveListener(() => Share(ShareTarget.WEIXIN, ShareScene.WEIXIN_FAVORITE));
        weiboBtn.onClick.RemoveListener(() => Share(ShareTarget.WEIBO));
        douyinEditBtn.onClick.RemoveListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_EDIT));
        douyinPublishBtn.onClick.RemoveListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_PUBLISH));
        douyinContactsBtn.onClick.RemoveListener(() => Share(ShareTarget.DOUYIN, ShareScene.DOUYIN_CONTACTS));
        qqBtn.onClick.RemoveListener(() => Share(ShareTarget.QQ, ShareScene.QQ));
        qzoneBtn.onClick.RemoveListener(() => Share(ShareTarget.QQ, ShareScene.QZONE));
        EventSystem.UnRegister(this);
    }

    [EventSystem.BindEvent]
    public void ImgShareContent(ImgShareEvent evt)
    {
        shareType = ShareType.Image;
        imageShareOptions = new ImageShareOptions {
            Title = evt.title,
            Text = evt.text,
            ImageUrl = evt.imageUrl,
            Hashtag = evt.hashtag,
        };
    }

    [EventSystem.BindEvent]
    public void VideoShareContent(VideoShareEvent evt)
    {
        shareType = ShareType.Video;
        videoShareOptions = new VideoShareOptions {
            Title = evt.title,
            Text = evt.text,
            VideoUrl = evt.videoUrl,
            VideoCoverUrl = evt.videoCoverUrl,
            Hashtag = evt.hashtag,
        };
    }

    [EventSystem.BindEvent]
    public void LinkShareContent(LinkShareEvent evt)
    {
        shareType = ShareType.Link;
        linkShareOptions = new LinkShareOptions {
            Title = evt.title,
            Text = evt.text,
            LinkUrl = evt.linkUrl,
            LinkCoverUrl = evt.linkCoverUrl,
        };
    }

    private void Share(ShareTarget shareTarget, ShareScene? shareScene = null)
    {
        Log.I($"[分享] 请求 {shareType} 目标={shareTarget} 场景={shareScene}");
        if (waiting)
        {
            Log.W("[分享] 等待上一次分享回调");
            Toast.Show("请等待上一次分享完成");
            return;
        }
        if (cardSession != null && !cardSession())
        {
            Log.W("[分享] 战绩所属角色已失效");
            Toast.Show("请重新打开战绩卡");
            return;
        }
        if (Array.IndexOf(targets, shareTarget) < 0)
        {
            Log.W("[分享] SDK 未提供该分享目标");
            Toast.Show("当前分享渠道不可用");
            return;
        }
        ShareOptions opts = null;
        switch (shareType)
        {
            case ShareType.Image:
                if(shareScene == null)
                {
                    opts = new ImageShareOptions { 
                        Target = shareTarget,
                        Title = imageShareOptions.Title,
                        Text = imageShareOptions.Text,
                        ImageUrl = imageShareOptions.ImageUrl,
                        Hashtag = imageShareOptions.Hashtag,
                    };
                }
                else
                {
                    opts = new ImageShareOptions { 
                        Target = shareTarget,
                        Title = imageShareOptions.Title,
                        Text = imageShareOptions.Text,
                        ImageUrl = imageShareOptions.ImageUrl,
                        Hashtag = imageShareOptions.Hashtag,
                        Scene = (ShareScene)shareScene,
                    };
                }
                break;
            case ShareType.Video:
                if(shareScene == null)
                {
                    opts = new VideoShareOptions { 
                        Target = shareTarget,
                        Title = videoShareOptions.Title,
                        Text = videoShareOptions.Text,
                        VideoUrl = videoShareOptions.VideoUrl,
                        VideoCoverUrl = videoShareOptions.VideoCoverUrl,
                        Hashtag = videoShareOptions.Hashtag,
                    };
                }
                else
                {
                    string videoUrl = videoShareOptions.VideoUrl;
                    if(shareTarget == ShareTarget.WEIXIN)
                    {
                        videoUrl = "https://media.w3.org/2010/05/sintel/trailer.mp4";
                    }
                    opts = new VideoShareOptions { 
                        Target = shareTarget,
                        Title = videoShareOptions.Title,
                        Text = videoShareOptions.Text,
                        VideoUrl = videoUrl,
                        VideoCoverUrl = videoShareOptions.VideoCoverUrl,
                        Hashtag = videoShareOptions.Hashtag,
                        Scene = (ShareScene)shareScene,
                    };
                }
                break;
            case ShareType.Link:
                if(shareScene == null)
                {
                    opts = new LinkShareOptions { 
                        Target = shareTarget,
                        Title = linkShareOptions.Title,
                        Text = linkShareOptions.Text,
                        LinkUrl = linkShareOptions.LinkUrl,
                        LinkCoverUrl = linkShareOptions.LinkCoverUrl,
                    };
                }
                else
                {
                    opts = new LinkShareOptions { 
                        Target = shareTarget,
                        Title = linkShareOptions.Title,
                        Text = linkShareOptions.Text,
                        LinkUrl = linkShareOptions.LinkUrl,
                        LinkCoverUrl = linkShareOptions.LinkCoverUrl,
                        Scene = (ShareScene)shareScene,
                    };
                }
                break;
            default:
                break;
        }
        
        if (opts == null) return;
        // Unity's native bridge keeps one callback slot for Share.
        waiting = true;
        try
        {
            Log.I($"[分享] 调用 SDK 目标={shareTarget} 场景={shareScene}");
            ComboSDK.Share(opts, result =>
            {
                waiting = false;
                if (cardSession != null && !cardSession())
                {
                    Log.W("[分享] 忽略已失效角色的分享回调");
                    return;
                }
                if (result?.IsSuccess == true)
                {
                    Toast.Show("分享成功");
                    Log.I($"[分享] SDK 返回成功 目标={shareTarget} 场景={shareScene}");
                    return;
                }
                var err = result?.Error;
                if (err?.Code == ErrorCode.UserCancelled)
                {
                    Toast.Show("已取消分享");
                    Log.I($"[分享] 已取消 目标={shareTarget} 场景={shareScene}");
                    return;
                }
                Toast.Show("分享失败：" + (err?.Message ?? "未收到有效结果"));
                Log.E($"[分享] SDK 返回失败 目标={shareTarget} 场景={shareScene} 错误码={err?.Code}");
            });
        }
        catch (Exception e)
        {
            waiting = false;
            Log.E($"[分享] 调用失败 目标={shareTarget} {e.GetType().Name}");
            Toast.Show("无法调起分享，请稍后重试");
        }
    }

    private void SetSharePlatformButtonActive()
    {
        targets = targets ?? AvailableTargets;
        var platforms = new[] {
            ShareTarget.SYSTEM, ShareTarget.TAPTAP, ShareTarget.AGORA, ShareTarget.WEIXIN,
            ShareTarget.WEIBO, ShareTarget.DOUYIN, ShareTarget.QQ
        };
        var tabs = buttons[0].GetComponent<TabButton>().tabGroup;
        bool selected = false;
        for (int i = 0; i < platforms.Length; i++)
        {
            bool available = Array.IndexOf(targets, platforms[i]) >= 0;
            buttons[i].gameObject.SetActive(available);
            tabs.tabPages[i].SetActive(available && !selected);
            selected |= available;
        }
        if (!selected)
        {
            Log.W("[分享] 未找到可用的分享目标");
            Toast.Show("没有可用分享平台");
        }
    }
}