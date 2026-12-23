using Networking;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using Types;
using UnityEngine;
using UnityEngine.UIElements;

class ErrorResponse : Serializable
{
    [JsonProperty("error")]
    public string error;

    [JsonProperty("message")]
    public string message;
}

[System.Serializable]
class LoginRequest : Serializable
{
    public string token;
}

[System.Serializable]
class LoginResponse : Serializable
{
    [JsonProperty("session_token")]
    public string sessionToken;
    [JsonProperty("granted_limit_products")]
    public string[] grantedLimitProduct;
}

[System.Serializable]
public class CreateOrderRequest : Serializable
{
    [JsonProperty("product_id")]
    public string productId;
    public string platform;
    [JsonProperty("quantity")]
    public int quantity;
    // 订单扩展信息，仅兑换订单传入，普通订单不序列化该字段
    [JsonProperty("meta", NullValueHandling = NullValueHandling.Ignore)]
    public CreateOrderMeta meta;
}

// 创建订单的扩展信息
[System.Serializable]
public class CreateOrderMeta : Serializable
{
    // 是否为 App Store Offer Code 兑换订单
    [JsonProperty("redeem_app_store_offer_code")]
    public bool redeemAppStoreOfferCode;
}

[System.Serializable]
public class CreateOrderResponse : Serializable
{
    [JsonProperty("order_token")]
    public string orderToken;
}

[System.Serializable]
class GetPlayerItemsRequest : Serializable
{
}

[System.Serializable]
public class PlayerItems : Serializable
{
    [JsonProperty("item_id")]
    public string itemId;
    [JsonProperty("item_count")]
    public int itemCount;
}

[System.Serializable]
public class ListProduct : Serializable
{

    [JsonProperty("product_id")]
    public string productId;
    [JsonProperty("product_name")]
    public string productName;
    [JsonProperty("price")]
    public double price;
    [JsonProperty("currency")]
    public string currency;
    [JsonProperty("iap_available")]
    public bool iapAvailable;
    [JsonProperty("icon_url")]
    public string iconUrl;
}

[Serializable]
public class GameData
{
    [JsonProperty("game_id")]
    public string gameId;
    public Zone zone;
    public List<Server> servers;
    [JsonProperty("created_at")]
    public long createdAt;
    [JsonProperty("updated_at")]
    public long updatedAt;
}

[Serializable]
public class ComplainTargetInfo
{
    [JsonProperty("target_type")]
    public string targetType;
    [JsonProperty("display_name")]
    public string displayName;
}
[Serializable]
public class Zone
{
    [JsonProperty("zone_id")]
    public int zoneId;
    [JsonProperty("zone_name")]
    public string zoneName;
}
[Serializable]
public class Server
{
    [JsonProperty("server_id")]
    public int serverId;
    [JsonProperty("server_name")]
    public string serverName;
    [JsonProperty("zone_id")]
    public int zoneId;
    public int visibility;
    public int status;
}

[Serializable]
public class CreateRoleRequest : Serializable
{
    [JsonProperty("role_name")]
    public string roleName;
    public int gender;
    public int type;
    [JsonProperty("zone_id")]
    public int zoneId;
    [JsonProperty("server_id")]
    public int serverId;
    [JsonProperty("created_at")]
    public long roleCreateTime;
}

[Serializable]
public class CreateRoleResponest : Serializable
{
    [JsonProperty("role_id")]
    public string roleId;
}

[Serializable]
public class GetRolesListRequest : Serializable
{
    [JsonProperty("zone_id")]
    public int zoneId;
    [JsonProperty("server_id")]
    public int serverId;
}


[Serializable]
public class GetRolesListResponse : Serializable
{
    [JsonProperty("role_id")]
    public string roleId;
    [JsonProperty("role_name")]
    public string roleName;
    [JsonProperty("role_level")]
    public int roleLevel;
    public int type;
    public int gender;
    [JsonProperty("zone_id")]
    public int zoneId;
    [JsonProperty("server_id")]
    public int serverId;
    [JsonProperty("created_at")]
    public long roleCreateTime;

}

[Serializable]
public class DeleteRole : Serializable
{
    [JsonProperty("role_id")]
    public string roleId;
}

[Serializable]
public class UpdateRoleLevel : Serializable
{
    [JsonProperty("role_id")]
    public string roleId;
    [JsonProperty("role_level")]
    public int roleLevel;
}

[Serializable]
public class ReportEventBase : Serializable
{
    public string time;
    public string type;
    [JsonProperty("combo_id")]
    public string comboId;
    [JsonProperty("server_id")]
    public int serverId;
    [JsonProperty("role_id")]
    public string roleId;
}

[Serializable]
public class LoginReportEvent : ReportEventBase
{
    [JsonProperty("role_level")]
    public int roleLevel;
}

[Serializable]
public class RoundEndReportEvent : ReportEventBase
{
    [JsonProperty("role_name")]
    public string roleName;
    [JsonProperty("#account_id")]
    public string accountId;
    public string os;
    public string distro;
    public string variant;
    [JsonProperty("server_name")]
    public string serverName;
    [JsonProperty("role_level")]
    public int roleLevel;
    [JsonProperty("rank_score")]
    public int rankScore;
    [JsonProperty("game_gender")]
    public string gameGender;
    public GuildGroup guildGroup;
    [JsonProperty("round_unique_id")]
    public string roundUniqueId;
    [JsonProperty("room_host_combo_id")]
    public string roomHostComboId;
    [JsonProperty("match_type")]
    public string matchType;
    [JsonProperty("queue_role_id_list")]
    public List<string> queuRoleIdList;
    [JsonProperty("round_result")]
    public string roundResult;
}

[Serializable]
public class BattleResultReportEvent : ReportEventBase
{
    public string distro;
    public string variant;
    [JsonProperty("#account_id")]
    public string accountId;
    [JsonProperty("#event_name")]
    public string eventName;
    [JsonProperty("alliance_id")]
    public string allianceId;
    [JsonProperty("role_name")]
    public string roleName;
    public int diamond;
    public int gold;
    public double pay;
    [JsonProperty("current_stage_id")]
    public string currentStageId;
    [JsonProperty("unique_request_id")]
    public string uniqueRequestId;
    [JsonProperty("stage_id")]
    public int stageId;
    [JsonProperty("stage_type")]
    public int stageType;
    [JsonProperty("battle_result")]
    public string battleResult;
}

[Serializable]
public class CardDrawReportEvent : ReportEventBase
{
    public string distro;
    public string variant;
    [JsonProperty("#account_id")]
    public string accountId;
    [JsonProperty("event_name")]
    public string eventName;
    public string os;
    [JsonProperty("server_name")]
    public string serverName;
    [JsonProperty("role_name")]
    public string roleName;
    [JsonProperty("hero_cnt")]
    public int heroCnt;
}

[Serializable]
public class DrawCardReportEvent : ReportEventBase
{
    public string distro;
    public string variant;
    [JsonProperty("#account_id")]
    public string accountId;
    [JsonProperty("event_name")]
    public string eventName;
    public string os;
    [JsonProperty("server_name")]
    public string serverName;
    [JsonProperty("role_name")]
    public string roleName;
    [JsonProperty("card_pool_id")]
    public string cardPoolId;
    [JsonProperty("card_cnt")]
    public int cardCnt;
}


[Serializable]
public class GuildGroup : Serializable
{
    [JsonProperty("guild_id")]
    public string guildId;
    [JsonProperty("guild_name")]
    public string guildName;
    [JsonProperty("guild_member_cnt")]
    public int guildMemberCnt;
    [JsonProperty("guild_position")]
    public string guildPosition;
}

[Serializable]
public class ActiveValueReportEvent : ReportEventBase
{
    [JsonProperty("activity_points")]
    public int activityPoints;
    [JsonProperty("points_changed")]
    public int pointsChanged;
}

[Serializable]
public class GameConfig : Serializable
{
    [JsonProperty("create_role_enabled")]
    public bool createRoleEnabled;
    [JsonProperty("placement_ids")]
    public List<string> placementIds;
    [JsonProperty("scenario_ids")]
    public List<string> scenarioIds;
}

[Serializable]
public class Distro : Serializable
{
    public string distro;
    public List<string> domains;
}

public static class GameClient
{
    private static string session = "";
    private static int loginRequest;
    private static string gameId = "";
    private static string endpoint = "";
    private static string[] limitProduct = {};
    internal static int SessionVersion { get; private set; }
    internal static bool HasSession => !string.IsNullOrEmpty(session);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Setup()
    {
        var demoEndpoint = BuildParams.Load().demoEndpoint ?? "https://combo-demo.dev.seayoo.com";

        GameClient.gameId = Combo.ComboSDK.GetGameId();
        GameClient.endpoint = demoEndpoint;
    }
    
    // 登录
    public static void Login(string token, Action<bool> action)
    {
        int request = ++loginRequest;
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/login",
            body = new LoginRequest { token = token },
            headers = Headers()
        }, resp =>
        {
            if (request != loginRequest)
            {
                Log.W("[登录] 忽略已失效的登录请求");
                return;
            }
            if (resp.IsSuccess)
            {
                try
                {
                    var data = resp.Body.ToJson<LoginResponse>();
                    session = data.sessionToken;
                    SessionVersion++;
                    limitProduct = data.grantedLimitProduct;
                    action.Invoke(true);
                }
                catch (Exception e)
                {
                    LogError("Login - ParseDataFailed: " + e.ToString());
                }
            } else
            {
                try {
                    var body = resp.Body.ToJson<ErrorResponse>();
                    LogErrorWithToast(body);
                } catch (Exception)
                {
                    LogErrorWithToast(resp.Body.ToText());
                }
                action.Invoke(false);
            }
        });
    }

    // 登出
    public static void Logout()
    {
        loginRequest++;
        session = "";
        SessionVersion++;
        limitProduct = Array.Empty<string>();
    }

    // 创建订单
    // redeemOfferCode 为 true 时创建 App Store Offer Code 兑换订单，在 meta 中声明 redeem_app_store_offer_code
    public static void CreateOrder(string productId, int quantity, Action<string> onOrderToken, Action onError, bool redeemOfferCode = false, Action<string> orderError = null)
    {
        if (string.IsNullOrEmpty(session))
        {
            LogErrorWithToast("用户未登录");
            onError.Invoke();
            return;
        }
        Log.I("[商店] 创建订单");
        int version = SessionVersion;
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/create-order",
            body = new CreateOrderRequest { 
                productId = productId,
                quantity = quantity,
                meta = redeemOfferCode ? new CreateOrderMeta { redeemAppStoreOfferCode = true } : null,
#if UNITY_STANDALONE
                platform = "windows",
#elif UNITY_ANDROID
                platform = "android",
#elif UNITY_IOS
                platform = "ios",
#elif UNITY_WEBGL
                platform = "webgl",
#endif
            },
            headers = Headers()
        }, resp =>
        {
            var data = StoreResponse<CreateOrderResponse>("创建订单", version, resp);
            if (string.IsNullOrEmpty(data?.orderToken))
            {
                Log.W("[商店] 未取得有效订单");
                string reason = version != SessionVersion ? "登录已失效，请重新登录" : StoreError(resp, "创建订单失败，请刷新");
                if (orderError != null) orderError(reason);
                else { Toast.Show(reason); onError.Invoke(); }
                return;
            }
            onOrderToken(data.orderToken);
        });
    }

    // 只展示已知的服务器拒单原因，不输出原始报文。
    private static string StoreError(HttpResponse response, string fallback)
    {
        if (response.IsSuccess) return fallback;
        try
        {
            var error = response.Body.ToJson<ErrorResponse>();
            if (error?.error == "invalid headers") return "登录已失效，请重新登录";
            if (error?.message == "you have already bought this product") return "商品已购买，请刷新背包";
            if (error?.message == "limited products do not allow frequent purchase") return "限购商品一分钟内请勿重复下单";
        }
        catch (Exception e) { Log.W("[商店] 无法识别错误 " + e.GetType().Name); }
        return fallback;
    }

    // 商店接口的请求头和响应中含有凭证，只记录操作和状态。业务回调在解析之外调用。
    private static T StoreResponse<T>(string operation, int version, HttpResponse response) where T : class
    {
        if (version != SessionVersion)
        {
            Log.W("[商店] 忽略过期会话 " + operation);
            return null;
        }
        try
        {
            if (response.IsSuccess)
            {
                var data = response.Body.ToJson<T>();
                if (data != null)
                {
                    Log.I("[商店] " + operation + "成功");
                    return data;
                }
            }
        }
        catch (Exception e)
        {
            Log.W("[商店] 响应解析异常 " + e.GetType().Name);
        }
        Log.W($"[商店] {operation}失败 status={response.StatusCode}");
        return null;
    }

    public static void GetPlayerItems(Action<PlayerItems[]> action, Action onError = null)
    {
        Log.I("[商店] 查询背包");
        int version = SessionVersion;
        HttpRequest.Get(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/get-player-items",
            body = new GetPlayerItemsRequest(),
            headers = Headers()
        }, resp =>
        {
            var items = StoreResponse<PlayerItems[]>("查询背包", version, resp);
            if (items == null)
            {
                if (onError != null) onError();
                else if (version == SessionVersion)
                {
                    Toast.Show(StoreError(resp, "获取物品失败，请稍后重试"));
                    action(Array.Empty<PlayerItems>());
                }
                return;
            }
            limitProduct = Array.ConvertAll(Array.FindAll(items,
                item => item?.itemId?.StartsWith("limit_", StringComparison.Ordinal) == true), item => item.itemId);
            action(items);
        });
    }

    public static void GetListProduct(Action<ListProduct[]> action, Action onError = null)
    {
        Log.I("[商店] 查询商品");
        int version = SessionVersion;
        HttpRequest.Get(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/list-products",
            headers = Headers()
        }, resp =>
        {
            var products = StoreResponse<ListProduct[]>("查询商品", version, resp);
            if (products != null) action(products);
            else if (onError != null) onError();
            else if (version == SessionVersion) Toast.Show(StoreError(resp, "获取商品失败，请稍后重试"));
        });
    }

    // 获取当前游戏的举报对象；错误通过回调交给表单展示，避免重复 Toast。
    public static void GetComplainTargets(Action<ComplainTargetInfo[]> onSuccess, Action<string> onError)
    {
        Log.I("[Complain] list targets started");
        HttpRequest.Get(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/list-complain-targets",
            headers = Headers()
        }, resp =>
        {
            if (!resp.IsSuccess)
            {
                var message = resp.IsNetworkError ? "网络异常，请检查网络后重试" : "获取举报类型失败，请重试";
                try
                {
                    var error = resp.Body.ToJson<ErrorResponse>();
                    if (error != null)
                    {
                        if (error.error == "invalid headers")
                            message = "登录状态失效，请重新登录";
                        else if (!string.IsNullOrEmpty(error.message))
                            message = error.message;
                    }
                }
                catch (JsonException) { }
                Log.E($"[Complain] list targets failed, status={resp.StatusCode}");
                onError(message);
                return;
            }

            ComplainTargetInfo[] targets;
            try
            {
                targets = resp.Body.ToJson<ComplainTargetInfo[]>();
                if (targets == null || Array.Exists(targets, target => target == null || string.IsNullOrWhiteSpace(target.targetType)))
                    throw new JsonSerializationException("Invalid complain targets response");
            }
            catch (JsonException)
            {
                Log.E("[Complain] list targets failed, invalid response");
                onError("举报类型数据格式错误，请重试");
                return;
            }
            Log.I($"[Complain] list targets succeeded, count={targets.Length}");
            onSuccess(targets);
        });
    }

    internal static void PostAdventure(string operation, Serializable body, Action<HttpResponse> done)
    {
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/adventure/{operation}",
            body = body,
            headers = Headers()
        }, done);
    }

    // 获取商品图片
    public static void GetProductImg(string url, Action<Texture2D> action){
        // CDN 图片走 UnityWebRequest（异步、不占 ThreadPool worker），不经 HttpDnsWebRequest。
        HttpRequest.GetImage(url, Headers(), action);
    }

    // 获取服务器列表
    public static void GetServerList(Action<GameData[]> action, Action<string> onError)
    {
        HttpRequest.Get(new HttpRequestOptions {
            url = $"{endpoint}/{gameId}/list-servers ",
            headers = Headers()
        }, resp => {
            Log.D(resp.ToString());
            if (resp.IsSuccess)
            {
                try
                {
                    var data = resp.Body.ToJson<GameData[]>();
                    action.Invoke(data);
                } catch(Exception error)
                {
                    Log.E(error);
                    onError.Invoke(error.Message);
                }
            }
            else
            {
                try
                {
                    LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                    onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                }
                catch (Exception)
                {
                    LogErrorWithToast(resp.Body.ToText());
                    onError.Invoke(resp.Body.ToText());
                }
            }

        });
    }
    // 获取初始化参数
    public static void GetGameConfig(Action<GameConfig> action, Action<string> onError)
    {
        HttpRequest.Get(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/config",
            headers = Headers()
        }, resp =>
        {
            Log.D(resp.ToString());
            if (resp.IsSuccess)
            {
                try
                {
                    var data = resp.Body.ToJson<GameConfig>();
                    action.Invoke(data);
                }
                catch (Exception error)
                {
                    Log.E(error);
                    onError.Invoke(error.Message);
                }
            }
            else
            {
                try
                {
                    LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                    onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                }
                catch (Exception)
                {
                    LogErrorWithToast(resp.Body.ToText());
                    onError.Invoke(resp.Body.ToText());
                }
            }
            
        });
    }

    public static void GetDomains(string gameId, string buildKey, string distro, Action<List<string>> action, Action<string> onError)
    {
        // 生成 Base64 编码的 Authorization Header
        var authKey = Crypto.Base64Encode($"{gameId}:{buildKey}");
        var auth = $"Basic {authKey}";
        var header = new Dictionary<string, string>
        {
            { "Authorization", auth }
        };
        HttpRequest.Get(
            new HttpRequestOptions
            {
                url = $"{BuildParams.GetComboSDKEndpoint()}/v1/build/distros",
                headers = header
            },
            resp =>
            {
                if (resp.IsSuccess)
                {
                    try
                    {
                        var data = resp.Body.ToJson<Dictionary<string, List<Distro>>>();
                        if (data.TryGetValue("distros", out List<Distro> distros))
                        {
                            foreach (var d in distros)
                            {
                                if (d.distro == distro)
                                {
                                    action.Invoke(d.domains);
                                }
                            }
                        }
                    }
                    catch (Exception error)
                    {
                        // 解析失败，回调错误信息
                        Log.E($"解析参数失败: {error.Message}");
                        onError.Invoke($"解析参数失败: {error.Message}");
                    }
                }
                else
                {
                    try
                    {
                        LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                        onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                    }
                    catch (Exception)
                    {
                        LogErrorWithToast(resp.Body.ToText());
                        onError.Invoke(resp.Body.ToText());
                    }
                }
            }
        );
    }

    // 创建角色
    public static void CreateRole(string roleName, int gender, long createRoleTime, int roleType, int zoneId, int serverId, Action<string> action, Action<string> onError)
    {
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/create-role",
            body = new CreateRoleRequest { roleName = roleName, gender = gender, roleCreateTime = createRoleTime, type = roleType, zoneId = zoneId, serverId = serverId},
            headers = Headers()
        }, resp =>
        {
            Log.D(resp.ToString());
            if (resp.IsSuccess)
            {
                var data = resp.Body.ToJson<CreateRoleResponest>();
                action.Invoke(data.roleId);
            }
            else
            {
                try
                {
                    LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                    onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                } catch (Exception)
                {
                    LogErrorWithToast(resp.Body.ToText());
                    onError.Invoke(resp.Body.ToText());
                }
            }
        });
    }

    // 获取角色列表
    public static void GetRolesList(int zoneId, int serverId, Action<List<Role>> action, Action<string> onError)
    {
         HttpRequest.Get(new HttpRequestOptions {
            url = $"{endpoint}/{gameId}/list-roles",
            body = new GetRolesListRequest { zoneId = zoneId, serverId = serverId },
            headers = Headers()
        }, resp => {
            Log.D(resp.ToString());
            try
            {
                if(resp.IsSuccess)
                {
                    var data = resp.Body.ToJson<GetRolesListResponse[]>();
                    if (data == null)
                    {
                        action.Invoke(null);
                        return;
                    }
                    List<Role> roles = new List<Role>();
                    foreach(var r in data)
                    {
                        var role = new Role
                        {
                            roleId = r.roleId,
                            roleName = r.roleName,
                            roleLevel = r.roleLevel,
                            serverId = r.serverId,
                            zoneId = r.zoneId,
                            gender = r.gender,
                            type = r.type,
                            roleCreateTime = r.roleCreateTime
                        };
                        roles.Add(role);
                    }
                    roles.Sort((r1, r2) => r1.roleCreateTime.CompareTo(r2.roleCreateTime));
                    action.Invoke(roles);
                }
                else{
                    try
                    {
                        LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                        onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                    } catch (Exception)
                    {
                        LogErrorWithToast(resp.Body.ToText());
                        onError.Invoke(resp.Body.ToText());
                    }
                }
            } catch(Exception error)
            {
                Log.I(error);
            }
        });
    }

    // 删除角色
    public static void DeleteRole(string roleId, Action<DeleteRole> action, Action<string> onError)
    {
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/delete-role",
            body = new DeleteRole { roleId = roleId},
            headers = Headers()
        }, resp =>
        {
            try
            {
                if(resp.IsSuccess)
                {
                    var data = resp.Body.ToJson<DeleteRole>();
                    action.Invoke(data);
                }
                else{
                    try
                    {
                        LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                        onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                    } catch (Exception)
                    {
                        LogErrorWithToast(resp.Body.ToText());
                        onError.Invoke(resp.Body.ToText());
                    }
                }
            } catch(Exception error)
            {
                Log.I(error);
            }
        });
    }

    // 修改角色等级
    public static void UpdateRoleLevel(string roleId, int roleLevel, Action<string> onError)
    {
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/update-role",
            body = new UpdateRoleLevel { roleId = roleId, roleLevel = roleLevel },
            headers = Headers()
        }, resp =>
        {
            try
            {
                Log.D(resp.ToString());
                if(resp.IsSuccess)
                {
                }
                else
                {
                    try
                    {
                        LogErrorWithToast(resp.Body.ToJson<ErrorResponse>());
                        onError.Invoke(resp.Body.ToJson<ErrorResponse>().error);
                    } catch (Exception)
                    {
                        LogErrorWithToast(resp.Body.ToText());
                        onError.Invoke(resp.Body.ToText());
                    }
                }
            } catch(Exception error)
            {
                Log.I(error);
            }
        });
    }

    public static void ReportEvent(ReportEventBase reportEventBase, Action<string> onError)
    {
        ReportEvent(reportEventBase, onError, null);
    }

    internal static void ReportEvent(ReportEventBase reportEventBase, Action<string> onError, Action onAccepted)
    {
        Serializable body = new ReportEventBase();
        if (reportEventBase is LoginReportEvent)
        {
            var loginReport = (LoginReportEvent)reportEventBase;
            body = new LoginReportEvent
            {
                time = loginReport.time,
                type = loginReport.type,
                comboId = loginReport.comboId,
                serverId = loginReport.serverId,
                roleId = loginReport.roleId,
                roleLevel = loginReport.roleLevel
            };
        }
        else if (reportEventBase is ActiveValueReportEvent)
        {
            var activeValue = (ActiveValueReportEvent)reportEventBase;
            body = new ActiveValueReportEvent
            {
                time = activeValue.time,
                type = activeValue.type,
                comboId = activeValue.comboId,
                serverId = activeValue.serverId,
                roleId = activeValue.roleId,
                activityPoints = activeValue.activityPoints,
                pointsChanged = activeValue.pointsChanged
            };
        }
        else if (reportEventBase is RoundEndReportEvent)
        {
            var roundEndValue = (RoundEndReportEvent)reportEventBase;
            body = new RoundEndReportEvent
            {
                time = roundEndValue.time,
                type = roundEndValue.type,
                comboId = roundEndValue.comboId,
                serverId = roundEndValue.serverId,
                roleId = roundEndValue.roleId,
                roleName = roundEndValue.roleName,
                accountId = roundEndValue.accountId,
                os = roundEndValue.os,
                distro = roundEndValue.distro,
                variant = roundEndValue.variant,
                serverName = roundEndValue.serverName,
                roleLevel = roundEndValue.roleLevel,
                rankScore = roundEndValue.rankScore,
                gameGender = roundEndValue.gameGender,
                guildGroup = roundEndValue.guildGroup,
                roundUniqueId = roundEndValue.roundUniqueId,
                roomHostComboId = roundEndValue.roomHostComboId,
                matchType = roundEndValue.matchType,
                queuRoleIdList = roundEndValue.queuRoleIdList,
                roundResult = roundEndValue.roundResult
            };
        }
        else if (reportEventBase is BattleResultReportEvent)
        {
            var battleResult = (BattleResultReportEvent)reportEventBase;
            body = new BattleResultReportEvent
            {
                time = battleResult.time,
                type = battleResult.type,
                eventName = battleResult.eventName,
                accountId = battleResult.accountId,
                comboId = battleResult.comboId,
                serverId = battleResult.serverId,
                roleId = battleResult.roleId,
                roleName = battleResult.roleName,
                distro = battleResult.distro,
                variant = battleResult.variant,
                allianceId = battleResult.allianceId,
                diamond = battleResult.diamond,
                gold = battleResult.gold,
                pay = battleResult.pay,
                currentStageId = battleResult.currentStageId,
                uniqueRequestId = battleResult.currentStageId,
                stageId = battleResult.stageId,
                stageType = battleResult.stageType,
                battleResult = battleResult.battleResult
            };
        }
        else if (reportEventBase is CardDrawReportEvent)
        {
            var cardDrawResule = (CardDrawReportEvent)reportEventBase;
            body = new CardDrawReportEvent
            {
                roleName = cardDrawResule.roleName,
                accountId = cardDrawResule.accountId,
                os = cardDrawResule.os,
                distro = cardDrawResule.distro,
                variant = cardDrawResule.variant,
                serverName = cardDrawResule.serverName,
                time = cardDrawResule.time,
                eventName = cardDrawResule.eventName,
                comboId = cardDrawResule.comboId,
                serverId = cardDrawResule.serverId,
                roleId = cardDrawResule.roleId,
                heroCnt = cardDrawResule.heroCnt
            };
        }
        else if (reportEventBase is DrawCardReportEvent)
        {
            var cardDrawResule = (DrawCardReportEvent)reportEventBase;
            body = new DrawCardReportEvent
            {
                roleName = cardDrawResule.roleName,
                accountId = cardDrawResule.accountId,
                os = cardDrawResule.os,
                distro = cardDrawResule.distro,
                variant = cardDrawResule.variant,
                serverName = cardDrawResule.serverName,
                time = cardDrawResule.time,
                eventName = cardDrawResule.eventName,
                comboId = cardDrawResule.comboId,
                serverId = cardDrawResule.serverId,
                roleId = cardDrawResule.roleId,
                cardPoolId = cardDrawResule.cardPoolId,
                cardCnt = cardDrawResule.cardCnt
            };
        }
        int version = SessionVersion;
        Log.I("[上报] 开始提交 " + reportEventBase.type);
        HttpRequest.Post(new HttpRequestOptions
        {
            url = $"{endpoint}/{gameId}/report-event",
            body = body,
            headers = Headers()
        }, resp =>
        {
            if (version != SessionVersion)
            {
                Log.W("[上报] 忽略旧会话回调");
                return;
            }
            if (resp != null && resp.IsSuccess)
            {
                Log.I("[上报] 游戏服已接收");
                if (onAccepted != null) onAccepted();
                else Toast.Show("上报成功");
                return;
            }
            ErrorResponse error = null;
            try { if (resp != null) error = resp.Body.ToJson<ErrorResponse>(); }
            catch (Exception e) { Log.W("[上报] 解析错误响应失败 " + e.GetType().Name); }
            Log.W("[上报] 游戏服未确认");
            if (onAccepted == null)
            {
                if (error != null) LogErrorWithToast(error);
                else Toast.Show("上报失败，请稍后再试");
            }
            onError?.Invoke(error?.error ?? "report_failed");
        });
    }

    public static string[] GetLimitProduct()
    {
        return limitProduct;
    }

    private static Dictionary<string, string> Headers()
    {
        return new Dictionary<string, string> { {
            "x-session-token", session
            } };
    }

    public static string GetClientEndPoint()
    {
        return endpoint;
    }

    private static void LogErrorWithToast(ErrorResponse resp)
    {
        if(resp.error == "invalid headers")
        {
            Toast.Show("登陆状态失效，请重新登陆");
        }
        else
        {
            Toast.Show(resp.message);
        }
        Log.E($"DemoServer: {resp.message}");
    }

    private static void LogErrorWithToast(object message)
    {
        if (message is string messageStr)
        {
            if (messageStr == "Cannot connect to destination host" || messageStr == "Cannot resolve destination host")
            {
                Toast.Show("网络异常，请检查网络");
                Log.E($"DemoServer: {message}");
                return;
            }
        }
        Toast.Show(message);
        Log.E($"DemoServer: {message}");
    }
    private static void LogError(object message)
    {
        Log.E($"DemoServer: {message}");
    }
}