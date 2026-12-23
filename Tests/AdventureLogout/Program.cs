using System;
using System.Reflection;
using Combo;
using ComboAdventure;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

static class Program
{
    static int assertions;
    static void Check(bool pass, string name)
    {
        if (!pass) throw new Exception(name);
        assertions++;
    }

    static Login Load()
    {
        var login = new Login();
        foreach (var field in typeof(Login).GetFields())
            if (field.FieldType == typeof(Button)) field.SetValue(login, new Button());
        typeof(Login).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(login, null);
        return login;
    }

    static void SignedIn()
    {
        ComboSDK.info = new LoginInfo { comboId = "demo" };
        ComboSDK.finishLogin(new Result<LoginResult> { IsSuccess = true, Data = new LoginResult { loginInfo = ComboSDK.info } });
        PlayerController.player = new Player();
    }

    static void SignedOut(bool empty = false)
    {
        ComboSDK.info = null;
        ComboSDK.finishLogout(new Result<LogoutResult> { IsSuccess = true, Data = empty ? null : new LogoutResult { comboId = "demo" } });
    }

    static void CheckManualLogin(Login login)
    {
        Check(!GameManager.Instance.sdkIsLogin && !GameClient.active, "client and SDK state cleared");
        Check(PlayerController.GetPlayer() == null && PlayerController.player.role == null, "role cleared");
        Check(login.loginBtn.isActiveAndEnabled && login.loginBtn.interactable, "manual login ready");
        Check(!login.enterGameBtn.isActiveAndEnabled && !login.logoutBtn.isActiveAndEnabled &&
              !login.switchAccountBtn.isActiveAndEnabled, "no stale authenticated actions");
        Check(login.openAnnouncementsBtn.isActiveAndEnabled && login.getAnnouncementsBtn.isActiveAndEnabled &&
              login.openShortLinkBtn.isActiveAndEnabled && login.contactSupportBtn.isActiveAndEnabled == ComboSDK.support,
              "pre-login actions retained");
    }

    static void Main()
    {
        Login.SetupByAfterAssembliesLoaded();
        var login = Load();
        Check(AdventureRoot.previews == 0, "Mac and regular builds use SDK login only");
        int previews = AdventureRoot.previews;
        Check(ComboSDK.logins == 1 && LoadingBar.calls == 1, "initial auto-login");
        SignedIn();
        Check(login.enterGameBtn.isActiveAndEnabled && !login.loginBtn.isActiveAndEnabled, "entry after login");

        SettingViewController.ShowSettingView();
        SettingView.logout();
        Check(ComboSDK.logouts == 1 && SceneManager.loads == 0, "wait for asynchronous sign-out");
        ComboSDK.finishLogout(new Result<LogoutResult>());
        Check(SceneManager.loads == 0 && GameManager.Instance.sdkIsLogin && GameClient.active &&
              PlayerController.GetPlayer() != null, "failed sign-out keeps session");
        SettingView.logout();
        SignedOut();
        Check(SceneManager.loads == 1 && SettingView.logout == null, "settings sign-out returns to Login");
        login = Load();
        CheckManualLogin(login);
        Check(ComboSDK.logins == 1 && AdventureRoot.previews == previews && LoadingBar.calls == 1 &&
              ComboSDK.checks == 2, "no auto-login or new preview after settings sign-out");

        login.OnLogin();
        SignedIn();
        login = Load();
        Check(ComboSDK.logins == 2 && login.enterGameBtn.isActiveAndEnabled, "role selection return keeps session");
        login.OnSwitchAccount();
        login.OnSwitchAccount();
        Check(ComboSDK.logins == 2 && ComboSDK.logouts == 3 && !login.enterGameBtn.interactable, "switch serialized");
        ComboSDK.finishLogout(new Result<LogoutResult>());
        Check(ComboSDK.logins == 2 && login.enterGameBtn.interactable && login.switchAccountBtn.interactable,
              "failed switch allows retry without signing in");
        login.OnSwitchAccount();
        SignedOut();
        Check(ComboSDK.logins == 3 && !GameClient.active, "explicit switch starts one new login");
        SignedIn();
        login.OnLogout();
        SignedOut(true);
        CheckManualLogin(login);
        Check(ComboSDK.logins == 3 && SceneManager.loads == 1, "Login sign-out stays on Login");

        login.OnLogin();
        SignedIn();
        ComboSDK.support = false;
        ComboSDK.info = null;
        ComboSDK.kick(new Result<KickOutResult> { IsSuccess = true, Data = new KickOutResult() });
        Check(SceneManager.loads == 2 && !Application.quit, "non-exit kick returns to Login");
        login = Load();
        CheckManualLogin(login);
        Check(ComboSDK.logins == 4 && AdventureRoot.previews == previews, "kick cannot auto-login or enter preview");
        login.OnLogin();
        SignedIn();
        ComboSDK.info = null;
        CheckManualLogin(Load());
        Check(ComboSDK.logins == 5, "invalid SDK identity cannot restore game");
        ComboSDK.kick(new Result<KickOutResult> { IsSuccess = true, Data = new KickOutResult { shouldExit = true } });
        Check(Application.quit && SceneManager.loads == 2, "mandatory exit preserved");

        Login.SetupByAfterAssembliesLoaded();
        BuildParams.current.hotUpdate = true;
        login = Load();
        Check(UpdateGameViewController.calls == 1 && AdventureRoot.previews == previews &&
              ComboSDK.logins == 5, "update gate precedes preview and auto-login");
        var updated = typeof(Login).GetMethod("OnUpdateGame", BindingFlags.Instance | BindingFlags.NonPublic);
        updated.Invoke(login, new object[] { new UpdateGameFinishedEvent() });
        Check(ComboSDK.logins == 6, "first launch after update can sign in");
        SignedIn();
        SettingViewController.OnResetGuest();
        SignedOut(true);
        login = Load();
        updated.Invoke(login, new object[] { new UpdateGameFinishedEvent() });
        CheckManualLogin(login);
        Check(ComboSDK.logins == 6 && SceneManager.loads == 3 && AdventureRoot.previews == previews,
              "guest reset and delayed update leave manual login");

        BuildParams.current.hotUpdate = false;
        login.OnLogin();
        SignedIn();
        bool closed = false;
        MonoBehaviour.visibleLogin = login;
        Login.ShowExpiredSession(() => closed = true);
        Check(!closed && GameClient.active, "expired session waits for user confirmation");
        UIController.confirm();
        Check(closed && ComboSDK.logins == 7, "expire on Login closes role picker before switching");
        SignedOut();
        Check(ComboSDK.logins == 8 && SceneManager.loads == 3, "confirmed switch in Login does not reload scene");
        SignedIn();
        MonoBehaviour.visibleLogin = null;
        Login.ShowExpiredSession(() => throw new Exception("cannot close a Login window in Game"));
        UIController.confirm();
        SignedOut();
        CheckManualLogin(Load());
        Check(ComboSDK.logins == 8 && SceneManager.loads == 4 && AdventureRoot.previews == previews,
              "expired Game session returns to manual login");

        login = Load();
        login.OnLogin();
        GameManager.Instance.defer = true;
        SignedIn();
        ComboSDK.info = null;
        ComboSDK.kick(new Result<KickOutResult> { IsSuccess = true, Data = new KickOutResult() });
        GameManager.Instance.finishConfig();
        CheckManualLogin(login);
        Check(ComboSDK.logins == 9 && SceneManager.loads == 5, "late config after kick cannot restore entry");
        Console.WriteLine("Logout flow passed (" + assertions + " assertions)");
    }
}
