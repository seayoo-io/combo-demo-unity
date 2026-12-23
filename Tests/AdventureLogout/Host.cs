// No Unity player, network, saved account or SDK is involved. Only the two
// production controllers are compiled against these minimal test doubles.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    public class MonoBehaviour
    {
        public static implicit operator bool(MonoBehaviour x) => x != null;
        public T GetComponent<T>() where T : new() => new T();
        protected static void Destroy(GameObject target) => target.destroyed = true;
        protected static void DontDestroyOnLoad(GameObject target) {}
        public static Login visibleLogin;
        protected static T FindObjectOfType<T>() where T : class => visibleLogin as T;
        protected void Invoke(string action, float delay) => throw new Exception("Unexpected retry " + action);
    }
    public class GameObject
    {
        public bool destroyed, activeSelf = true;
        public void SetActive(bool value) => activeSelf = value;
        public T GetComponent<T>() where T : new() => new T();
    }
    public class Transform : List<Transform>
    {
        public bool CompareTag(string tag) => false;
        public T GetComponent<T>() where T : new() => new T();
        public Transform GetChild(int index) => this[index];
        public int childCount => Count;
    }
    public enum RuntimePlatform { Android, IPhonePlayer, OSXPlayer }
    public enum RuntimeInitializeLoadType { BeforeSplashScreen }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) {} }
    public static class Application
    {
        public static string temporaryCachePath => throw new Exception("Unexpected cache access");
        public static RuntimePlatform platform = RuntimePlatform.OSXPlayer;
        public static bool quit;
        public static void Quit() => quit = true;
    }
    public enum FullScreenMode { Windowed, ExclusiveFullScreen }
    public static class Screen
    {
        public static FullScreenMode fullScreenMode;
        public static bool fullScreen;
        public static void SetResolution(int x, int y, bool full) {}
    }
    public enum KeyCode { Tab, Alpha1 }
    public static class Input { public static bool anyKeyDown; public static bool GetKeyDown(KeyCode k) => false; }
    public static class Mathf { public static int Min(int a, int b) => Math.Min(a,b); }
}
namespace UnityEngine.SceneManagement
{
    public static class SceneManager
    {
        public static int loads;
        public static void LoadScene(string name)
        {
            if (name != "Login" || GameManager.Instance.sdkIsLogin || GameClient.active || PlayerController.GetPlayer() != null)
                throw new Exception("Scene transition before session cleanup");
            loads++;
        }
    }
}
namespace UnityEngine.UI
{
    public class Button
    {
        public GameObject gameObject = new GameObject();
        public Transform transform = new Transform();
        public bool interactable = true;
        public bool isActiveAndEnabled => gameObject.activeSelf;
        public bool IsInteractable() => interactable;
        public T GetComponentInChildren<T>() where T : new() => new T();
        public bool FocusIfVisible() => false;
    }
    public class Text : Button { public string text; }
    public class Image : Button {}
}
namespace Combo
{
    public class LoginInfo { public string comboId, idp, identityToken; }
    public class LoginResult { public LoginInfo loginInfo; }
    public class LogoutResult { public string comboId; }
    public class KickOutResult { public bool shouldExit; }
    public class CheckAnnouncementsOptions { public string Profile; public int Level; }
    public class AnnouncementData { public string Id, Title, Subtitle, Content, Format, Lang, PublishedAt; }
    public class News { public bool newAnnouncementsAvailable; public List<AnnouncementData> Announcements = new List<AnnouncementData>(); }
    public enum Feature { CONTACT_SUPPORT }
    public enum GameUrl { USER_AGREEMENT, PRIVACY_POLICY, PRIVACY_CHILDREN, THIRD_PARTY, FANGCHENMI }
    public class GetAnnouncementsOptions {}
    public static class ErrorCode { public const string UserCancelled = "cancelled"; }
    public class Error { public string DetailMessage, Message, Code; }
    public class Result<T> { public bool IsSuccess; public T Data; public Error Error = new Error(); }
    public static class ComboSDK
    {
        public static int logins, logouts, checks;
        public static bool support = true;
        public static LoginInfo info;
        public static Action<Result<KickOutResult>> kick;
        public static Action<Result<LogoutResult>> finishLogout;
        public static Action<Result<LoginResult>> finishLogin;
        public static void OnKickOut(Action<Result<KickOutResult>> callback) => kick = callback;
        public static void Logout(Action<Result<LogoutResult>> callback) { logouts++; finishLogout = callback; }
        public static void Login(Action<Result<LoginResult>> callback) { logins++; finishLogin = callback; }
        public static LoginInfo GetLoginInfo() => info;
        public static void CheckAnnouncements(CheckAnnouncementsOptions options, Action<Result<News>> callback) => checks++;
        public static void GetAnnouncements(GetAnnouncementsOptions options, Action<Result<News>> callback) {}
        public static bool IsFeatureAvailable(Feature feature) => support;
        public static void UpdateApp(Action<Result<object>> callback) {}
        public static void ContactSupport() {}
        public static void OpenAppSettings() {}
        public static void OpenGameUrl(GameUrl url) {}
        public static bool ResetGuest() => true;
    }
}
namespace ComboAdventure { public static class AdventureRoot { public static int previews; public static void Preview(Login l) => previews++; } }
namespace _Core.Storage { public static class UserPrefs { public static void DeleteAll() => throw new Exception("Unexpected cache reset"); } }
namespace ThinkingData.Analytics { public static class TDAnalytics { public static void Track(string id, object args) {} } }
namespace Seayoo.ComboSDK.Windows.Account.View { public class SeayooAccountTokenLoginView : MonoBehaviour { public Button enterGameBtn; } }
public class Role {}
public class Player { public GameObject gameObject = new GameObject(); public Role role = new Role(); }
public static class PlayerController
{
    public static Player player;
    public static Player GetPlayer() => player != null && !player.gameObject.destroyed ? player : null;
    public static void ClearInfo(Player p) => p.role = null;
    public static Role GetDefaultRole() => new Role();
    public static GameObject SpawnPlayer(Role r) => new GameObject();
    public static void PlayerEnterGame(Player p) {}
}
public class GameManager
{
    public static GameManager Instance = new GameManager();
    public bool sdkIsLogin;
    public GameManager config => this;
    public bool createRoleEnabled;
    public void SetupDefaultRole(Role role) {}
    public bool defer;
    public Action finishConfig;
    public void GetGameConfig(Action ok, Action fail)
    {
        if (defer) finishConfig = ok;
        else ok();
    }
}
public static class GameClient
{
    public static bool active;
    public static void Logout() => active = false;
    public static void Login(string value, Action<bool> done) { active = true; done(true); }
}
public class BuildParams { public bool forceUpdate, hotUpdate; public static BuildParams current = new BuildParams(); public static BuildParams Load() => current; }
public class EventSystem { public class BindEvent : Attribute {} public static void Register(object owner) {} public static void UnRegister(object owner) {} }
public class UpdateGameFinishedEvent {}
public class OpenAnnouncementsEvent {}
public class GameLoadFinishedEvent {}
public static class UpdateGameViewController { public static int calls; public static void Show(bool force) => calls++; }
public static class Toast { public static void Show(string message) {} }
public static class LoadingBar { public static int calls; public static void Show() => calls++; }
public static class Log { public static void I(string s) {} public static void E(string s) {} public static void W(string s) {} public static void D(string s) {} }
public enum UIAlertType { Singleton }
public static class UIController
{
    public static Action confirm;
    public static void Alert(UIAlertType type, string title, string message, string label, Action ok) => confirm = ok;
    public static void ShowAnnouncementParameterView(bool b) {}
    public static void ShowShortLinkView() {}
    public static void ShowAnnouncementView(List<Combo.AnnouncementData> list) {}
    public static void ShowLoading() {}
    public static void HideLoading() {}
}
public class ServerView : MonoBehaviour
{
    public Button enterCreateRoleBtn;
    public Transform zoneParentTransform;
    public ServerView tabGroup;
    public void OnTabSelected(Button b) {}
    public static void Instantiate() {}
}
public class TabButtonView : MonoBehaviour { public Button button; }
public class RoleSelectView : MonoBehaviour { public Text nameInputField; public Button confirmBtn; }
public class SelectView : MonoBehaviour { public Transform parentTransform; public Button enterGameBtn; }
public enum SlotType { ADD }
public class SlotView : MonoBehaviour { public SlotType slotType; public Button clickBtn; }
public class SettingView
{
    public static Action logout;
    public static SettingView Instantiate() => new SettingView();
    public static void DestroyAll() => logout = null;
    public void SetLogoutCallback(Action action) => logout = action;
    public void SetClearCallback(Action a) {}
    public void SetCancelCallback(Action a) {}
    public void SetAppSettingsCallback(Action a) {}
    public void SetPlayerAgreementCallback(Action a) {}
    public void SetPrivacyPolicyCallback(Action a) {}
    public void SetPrivacyChildrenCallback(Action a) {}
    public void SetThirdPartyCallback(Action a) {}
    public void SetFangchenmiCallback(Action a) {}
    public void SetResetGuestCallback(Action a) {}
    public void Destroy() {}
    public void Show() {}
    public void DisableResetGuestBtn() {}
}
