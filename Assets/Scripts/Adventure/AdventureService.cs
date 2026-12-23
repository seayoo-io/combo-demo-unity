using System;
using Combo;
using UnityEngine;
using Newtonsoft.Json;

namespace ComboAdventure
{
    [Serializable]
    public sealed class BoardReply
    {
        public RunRecord[] rows;
        public RunRecord me;
        public int previousRank;
    }

    [Serializable]
    public sealed class SupplyMail
    {
        public string id, title, body;
        public int parts;
        public bool claimed;
    }

    // Game services are opt-in per deployment. Never send preview runs to an unconfigured server.
    public static class AdventureService
    {
        [Serializable]
        sealed class Request : Types.Serializable
        {
            public string roleId, day, id, purpose, token;
            public int stage, version = 1;
            public RunRecord run;
        }

        [Serializable]
        sealed class Grant
        {
            [JsonProperty(Required = Required.Always)] public bool granted;
        }

        static string Deployment => string.Join("|", "combo.adventure.service", GameClient.GetClientEndPoint(),
            ComboSDK.GetGameId(), ComboSDK.GetDistro());

        public static bool Enabled => GameClient.HasSession && PlayerPrefs.GetInt(Deployment, 0) == 1 &&
            !string.IsNullOrEmpty(PlayerController.GetPlayer()?.role?.roleId) &&
            !string.IsNullOrEmpty(ComboSDK.GetLoginInfo()?.comboId);

        public static void Board(int stage, string day, Action<BoardReply> ok, Action<string> fail) =>
            Post("board", new Request { stage = stage, day = day }, ok, fail);

        public static void Submit(RunRecord run, Action<BoardReply> ok, Action<string> fail) =>
            Post("submit", new Request { run = run }, ok, fail);

        public static void VerifyAd(string runId, string purpose, string token, Action<bool> done) =>
            Post<Grant>("verify-ad", new Request { id = runId, purpose = purpose, token = token },
                result => done(result.granted), _ => done(false));

        public static void Inbox(Action<SupplyMail[]> ok, Action<string> fail) =>
            Post("inbox", new Request(), ok, fail);

        public static void Claim(string id, Action<SupplyMail> ok, Action<string> fail) =>
            Post("claim", new Request { id = id }, ok, fail);

        static void Post<T>(string operation, Request request, Action<T> ok, Action<string> fail, bool retried = false) where T : class
        {
            if (!Enabled)
            {
                Debug.LogWarning($"[Adventure] {operation} unavailable");
                fail("当前角色未启用冒险服务");
                return;
            }

            var role = PlayerController.GetPlayer().role;
            var account = ComboSDK.GetLoginInfo().comboId;
            var session = GameClient.SessionVersion;
            string deployment = Deployment;
            request.roleId = role.roleId;
            Debug.Log($"[Adventure] {operation} started");
            GameClient.PostAdventure(operation, request, response =>
            {
                if (GameClient.SessionVersion != session || !Enabled || Deployment != deployment ||
                    PlayerController.GetPlayer()?.role != role || role.roleId != request.roleId ||
                    ComboSDK.GetLoginInfo()?.comboId != account)
                {
                    Debug.LogWarning($"[Adventure] {operation} stale response ignored");
                    return;
                }
                if (response == null || !response.IsSuccess)
                {
                    Debug.LogWarning($"[Adventure] {operation} failed, status={response?.StatusCode}");
                    int status = response?.StatusCode ?? 0;
                    if (operation == "verify-ad" && !retried && (status == 0 || (status >= 500 && status < 600)))
                    {
                        Debug.Log("[Adventure] retrying ad verification");
                        Post(operation, request, ok, fail, true);
                        return;
                    }
                    fail(response?.StatusCode == 400 ? "数据校验失败，请刷新后重试" : "冒险服务暂不可用，请稍后重试");
                    return;
                }
                T result;
                try
                {
                    result = response.Body.ToJson<T>();
                    if (result == null || (result is BoardReply board && board.rows == null) ||
                        (result is SupplyMail mail && (mail.id != request.id || !mail.claimed || mail.parts <= 0)))
                        throw new JsonSerializationException("invalid response");
                }
                catch (JsonException)
                {
                    Debug.LogWarning($"[Adventure] {operation} invalid response");
                    fail("冒险服务返回数据异常");
                    return;
                }
                Debug.Log($"[Adventure] {operation} succeeded");
                ok(result);
            });
        }
    }
}
