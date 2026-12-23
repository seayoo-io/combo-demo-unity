using System;
using System.Collections.Generic;
namespace Newtonsoft.Json {
    public enum NullValueHandling { Ignore }
    public class JsonPropertyAttribute : Attribute {
        public NullValueHandling NullValueHandling;
        public JsonPropertyAttribute(string key) {}
    }
}
namespace Types { public class Serializable {} }
namespace UnityEngine.UIElements {}
namespace UnityEngine {
    public enum RuntimeInitializeLoadType { BeforeSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type){}
    }
    public static class Time { public static float realtimeSinceStartup; }
    public static class Hash128 { public static string Compute(string s) => s; }
    public static class PlayerPrefs {
        static Dictionary<string,int> map = new Dictionary<string,int>();
        public static int GetInt(string k,int d) => map.TryGetValue(k,out var v)?v:d;
        public static void SetInt(string k,int v) => map[k]=v;
        public static void Save() {}
    }
}
namespace Networking {
    public class HttpRequestOptions { public string url; public object body; public Dictionary<string,string> headers; }
    public class HttpResponse {
        public bool IsSuccess;
        public int StatusCode => IsSuccess ? 200 : 500;
        public object value;
        public HttpResponse Body => this;
        public string ToText() => "";
        public T ToJson<T>() => (T)value;
        public override string ToString() => throw new Exception("raw request logged");
    }
    public static class HttpRequest {
        public static Dictionary<string,Action<HttpResponse>> requests=new Dictionary<string,Action<HttpResponse>>();
        public static CreateOrderRequest last;
        public static int orders;
        public static void Get(HttpRequestOptions o, Action<HttpResponse> done) => requests.Add(o.url.Substring(o.url.LastIndexOf('/')+1),done);
        public static void Post(HttpRequestOptions o, Action<HttpResponse> done) {
            if(o.body is CreateOrderRequest) {last=(CreateOrderRequest)o.body; orders++;}
            Get(o,done);
        }
        public static void Reply(string path,object data) {
            var cb=requests[path]; requests.Remove(path);
            cb(new HttpResponse {IsSuccess=data!=null && !(data is ErrorResponse),value=data});
        }
    }
}
public class BuildParams { public static string url; public string demoEndpoint => url; public static BuildParams Load()=>new BuildParams(); }
public static class Toast { public static void Show(object s) {} }
public static class Log { public static void I(string s){} public static void E(string s){} public static void W(string s){} }
public class PlayerController {
    public static PlayerController player=new PlayerController();
    public Role role = new Role();
    public static PlayerController GetPlayer()=>player;
}
public class RequestUpdateCoinEvent { public static int count; public static void Invoke(RequestUpdateCoinEvent e) {count++;} }
public static class JWTParser {
    public static JWTProductInfo info;
    public static T Parse<T>(string s) where T: class => info as T;
}
namespace Combo {
    public class PurchaseOptions { public string orderToken,productDescription; }
    public class PurchaseResult {}
    public class Error {public string Code;}
    public class Result<T> { public Error Error; public bool IsSuccess => Error==null; }
    public class ErrorCode { public const string UserCancelled="USER_CANCELLED", Pending="PENDING"; }
    public class ComboSDK {
        public string comboId;
        public static string account="A", game="demo", distro="windows";
        public static ComboSDK GetLoginInfo()=>new ComboSDK{comboId=account};
        public static string GetGameId()=>game;
        public static string GetDistro()=>distro;
        public static int calls;
        public static bool reject;
        public static Action<Result<PurchaseResult>> finish;
        public static void Purchase(PurchaseOptions o, Action<Result<PurchaseResult>> done) {if(reject) throw new Exception(); calls++; finish=done;}
    }
}
