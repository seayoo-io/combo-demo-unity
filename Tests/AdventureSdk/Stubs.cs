// Isolated host doubles. Never included in a Unity player.
using System;

namespace UnityEngine
{
    public class MonoBehaviour { }
    public class ScriptableObject { }
    public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(int min, int max) { } }
    public static class SystemInfo { public const string operatingSystem = "test"; }
    public static class Time { public static float realtimeSinceStartup; }
    public static class Resources
    {
        public static object Config;
        public static T Load<T>(string path) where T : class => Config as T;
    }
}

namespace Combo
{
    public class Serializable { }
    public class ShareResult { }
    public enum ShowAdStatus { START, CLICKED, CLOSED, REWARDED }
    public class ShowAdOptions { public string placementId, scenarioId; }
    public class PreloadAdOptions : ShowAdOptions { }
    public class ShowAdResult { public ShowAdStatus status; public string token; }
    public class PreloadAdResult { public string placementId; }
    public class Error { public string Code, Message; }
    public class Result<T> { public bool IsSuccess; public T Data; public Error Error; }
    public class LoginInfo { public string comboId = "test"; }
    public static class ComboSDK
    {
        public static readonly LoginInfo Login = new LoginInfo();
        public static LoginInfo GetLoginInfo() => Login;
        public static string GetDistro() => "test";
        public static string GetGameId() => "game";
        public static string GetVariant() => "test";
        public static ShareTarget[] Targets = new ShareTarget[0];
        public static bool ThrowTargets;
        public static ShareTarget[] GetAvailableShareTargets()
        {
            if (ThrowTargets) throw new InvalidOperationException();
            return Targets;
        }
        public static ShareOptions Shared;
        public static int ShareRequests;
        public static Action<Result<ShareResult>> ShareCallback;
        public static void Share(ShareOptions opts, Action<Result<ShareResult>> cb)
        {
            ShareRequests++;
            Shared = opts;
            ShareCallback = cb;
        }
        public static ShowAdOptions Shown;
        public static Action<Result<ShowAdResult>> Callback;
        public static void ShowAd(ShowAdOptions opts, Action<Result<ShowAdResult>> callback)
        {
            Shown = opts;
            Callback = callback;
        }
        public static string Warmed;
        public static bool Delay;
        public static Action<Result<PreloadAdResult>> WarmCallback;
        public static Action FinishWarmup;
        public static void PreloadAd(PreloadAdOptions opts, Action<Result<PreloadAdResult>> callback)
        {
            Warmed = opts.placementId;
            WarmCallback = callback;
            FinishWarmup = () => callback(new Result<PreloadAdResult> { IsSuccess = true,
                Data = new PreloadAdResult { placementId = opts.placementId } });
            if (!Delay) FinishWarmup();
        }
    }
}

public static class AdventureService
{
    public static bool Enabled = true, Delay;
    public static int Calls;
    public static string LastRequest;
    public static Action<bool> Complete;
    public static void VerifyAd(string id, string purpose, string token, Action<bool> done)
    {
        Calls++;
        LastRequest = id + "/" + purpose + "/" + token;
        Complete = done;
        if (!Delay) done(true);
    }
}

public class GameManager
{
    public static readonly GameManager Instance = new GameManager();
    public GameManager sdkConfig => this;
    public bool supportAds = true, supportShare = true;
}
public class Player { public Role role = new Role { roleId = "role" }; }
public static class PlayerController
{
    public static readonly Player Current = new Player();
    public static Player GetPlayer() => Current;
}
public class RoundEndReportEvent
{
    public string type, time, comboId, accountId, roleId, roleName, serverName, os, distro, variant;
    public string roundUniqueId, roundResult, roomHostComboId, matchType;
    public int roleLevel, serverId, rankScore;
    public System.Collections.Generic.List<string> queuRoleIdList;
}
public static class GameClient
{
    public static int SessionVersion;
    public static string GetClientEndPoint() => "test";
    public static int Sent;
    public static RoundEndReportEvent Latest;
    public static Action<string> Error;
    public static bool HasSession = true;
    public static Action Accepted;
    public static void ReportEvent(RoundEndReportEvent data, Action<string> onError, Action onAccepted)
    {
        Latest = data;
        Sent++;
        Error = onError;
        Accepted = onAccepted;
    }
}
public class Event<T> { }
namespace UnityEngine.UI
{
    public class Button
    {
        public class Click
        {
            private Action callback;
            public void AddListener(Action action) => callback += action;
            public void RemoveListener(Action action) => callback -= action;
            public void Invoke() => callback();
        }
        public Click onClick = new Click();
        public class Node
        {
            public bool active;
            public void SetActive(bool value) => active = value;
        }
        public Node gameObject = new Node();
        public T GetComponent<T>() where T : new() => new T();
    }
}
public class TabButton
{
    public class TabGroup
    {
        public UnityEngine.UI.Button.Node[] tabPages = Array.ConvertAll(new int[7], _ => new UnityEngine.UI.Button.Node());
    }
    public TabGroup tabGroup = new TabGroup();
}

public class SharePlatformView
{
    public static SharePlatformViewController Panel;
    public static SharePlatformView Instantiate() => new SharePlatformView();
    public void Show() { }
    public void Destroy() { }
    public void SetCloseCallback(Action close) { }
    public T GetComponentInChildren<T>(bool includeInactive) where T : new()
    {
        Panel = new SharePlatformViewController();
        var fields = Panel.GetType().GetFields();
        foreach (var field in fields)
            if (field.FieldType == typeof(UnityEngine.UI.Button)) field.SetValue(Panel, new UnityEngine.UI.Button());
        Panel.buttons = Array.ConvertAll(new int[7], _ => new UnityEngine.UI.Button());
        return (T)(object)Panel;
    }
    public static void StartPanel()
    {
        Panel.GetType().GetMethod("Start", System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic).Invoke(Panel, null);
    }
}
public class PlayerPanel { }
public class PreloadAdEvent { public string placementId, scenarioId; }
public class ShowAdEvent : PreloadAdEvent { }
public class CoinUpdatedEvent { public int coin; }
public class RequestUpdateCoinEvent
{
    public int coinOffset;
    public static int Coins;
    public static void Invoke(RequestUpdateCoinEvent e) => Coins += e.coinOffset;
}
public static class EventSystem
{
    public class BindEvent : Attribute { }
    public static void Register(object o) { }
    public static void UnRegister(object o) { }
}
public class LoadingView
{
    public static LoadingView Instantiate() => new LoadingView();
    public void Show() { }
    public void Destroy() { }
}
public enum UIAlertType { Stackable }
public static class UIController
{
    public static void ShowLoading() { }
    public static void HideLoading() { }
    public static void Alert(UIAlertType type, string title, string text, string ok, Action action) { }
}
public static class Log
{
    public static void I(string text) { }
    public static void E(string text) { }
    public static void W(string text) { }
}
public static class Toast { public static string Last; public static void Show(string text) => Last = text; }
