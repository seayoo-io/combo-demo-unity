using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ComboAdventure;

namespace Types { public abstract class Serializable {} }
namespace UnityEngine
{
    public static class PlayerPrefs
    {
        public static int Value;
        public static int GetInt(string key, int fallback) =>
            key == "combo.adventure.service|endpoint|demo|windows" ? Value : fallback;
    }
    public static class Debug
    {
        public static void Log(string msg) { if (msg.Contains("ad-token")) throw new Exception("secret logged"); }
        public static void LogWarning(string msg) => Log(msg);
    }
}
namespace Combo
{
    class ComboSDK
    {
        public static ComboSDK Instance = new ComboSDK();
        public string comboId = "account";
        public static string GetGameId() => "demo";
        public static string GetDistro() => "windows";
        public static ComboSDK GetLoginInfo() => Instance;
    }
}
class PlayerController
{
    static readonly PlayerController Player = new PlayerController();
    public Role role = new Role {roleId = "123"};
    public static PlayerController GetPlayer() => Player;
}
class HttpResponse
{
    public bool IsSuccess => StatusCode==200;
    public int StatusCode=200;
    public string Json;
    public HttpResponse Body => this;
    public T ToJson<T>() => JsonConvert.DeserializeObject<T>(Json);
}
static class GameClient
{
    public static bool HasSession = true;
    public static int SessionVersion;
    public static string GetClientEndPoint() => "endpoint";
    public static string Op;
    public static JObject Body;
    public static Action<HttpResponse> Complete;
    public static void PostAdventure(string operation, Types.Serializable body, Action<HttpResponse> done)
    {
        Op = operation;
        Body = JObject.FromObject(body);
        Complete = done;
    }
}
class Test
{
    static int count;
    static void Check(bool success)
    {
        if (!success) throw new Exception("failure at check " + (count+1));
        count++;
    }
    static void Reply(string json) => GameClient.Complete(new HttpResponse{Json=json});
    static void Error(string message) => throw new Exception(message);
    static void Main()
    {
        Check(!AdventureService.Enabled);
        UnityEngine.PlayerPrefs.Value = 1;
        Check(AdventureService.Enabled);
        AdventureService.Board(2, "", b=>Check(b.rows.Length==0), Error);
        Check(GameClient.Op=="board" && (int)GameClient.Body["version"]==1 &&
              (string)GameClient.Body["roleId"]=="123" && (int)GameClient.Body["stage"]==2);
        Reply("{\"rows\":[]}");
        AdventureService.Submit(new RunRecord{id="run"}, b=>Check(b.me.rank==3), Error);
        Check(GameClient.Op=="submit" && (string)GameClient.Body["run"]["id"]=="run");
        Reply("{\"rows\":[],\"me\":{\"rank\":3}}");
        AdventureService.VerifyAd("run","revive","ad-token", ok=>Check(ok));
        Check(GameClient.Op=="verify-ad" && (string)GameClient.Body["token"]=="ad-token");
        Reply("{\"granted\":true}");
        AdventureService.VerifyAd("run","revive","ad-token", ok=>Check(!ok));
        Reply("{}");
        AdventureService.Inbox(m=>Check(m.Length==1 && m[0].parts==60), Error);
        Reply("[{\"id\":\"m\",\"parts\":60}]");
        AdventureService.Claim("m", m=>Check(m.claimed), Error);
        Reply("{\"id\":\"m\",\"parts\":60,\"claimed\":true}");
        AdventureService.Claim("m", m=>Check(false), message=>Check(true));
        Reply("{\"id\":\"wrong\",\"parts\":60,\"claimed\":true}");
        AdventureService.Inbox(m=>Check(false), Error);
        GameClient.SessionVersion++;
        Reply("[]");
        AdventureService.Inbox(m=>Check(false), Error);
        PlayerController.GetPlayer().role = new Role{roleId="456"};
        Reply("[]");
        AdventureService.Inbox(m=>Check(false), Error);
        Combo.ComboSDK.Instance.comboId="changed";
        Reply("[]");
        Check(count==12);
        AdventureService.VerifyAd("run","double","ad-token",ok=>Check(ok));
        var first=GameClient.Complete;
        first(new HttpResponse{StatusCode=503});
        Check(first!=GameClient.Complete);
        Reply("{\"granted\":true}");
        AdventureService.VerifyAd("run","double","ad-token",ok=>Check(!ok));
        GameClient.Complete(null);
        GameClient.Complete(new HttpResponse{StatusCode=503});
        AdventureService.VerifyAd("run","double","ad-token",ok=>Check(!ok));
        GameClient.Complete(new HttpResponse{StatusCode=400});
        Check(count==17);
        Console.WriteLine("AdventureService passed " + count + " assertions with stale callback checks");
    }
}
