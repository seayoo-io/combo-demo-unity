using System;
using Combo;
using UnityEngine;

namespace ComboAdventure
{
    // The native bridges keep a single ShowAd delegate. Serialize manual and adventure
    // requests, even after a local cancellation, until the native ad ends or times out.
    internal sealed class RewardedAd
    {
        const float ShowTimeout = 120f;
        const float LateRewardWindow = 5f;
        const float VerificationTimeout = 30f;
        static RewardedAd active;
        static int serial;

        readonly int requestId = ++serial;
        readonly string purpose;
        Action<ShowAdStatus> progress;
        Action<bool, string> complete;
        Action<string, Action<bool>> verify;
        bool? verified;
        bool closed, rewarded;
        float deadline;

        public bool Pending => active == this && complete != null;

        public RewardedAd(string purpose)
        {
            this.purpose = purpose;
        }

        public void Show(ShowAdOptions options, Action<ShowAdStatus> onProgress, Action<bool, string> onComplete,
            Action<string, Action<bool>> verifyReward = null)
        {
            Log.I($"[广告] 请求 #{requestId} 用途={purpose}");
            active?.Tick();
            if (active != null)
            {
                Log.W("[广告] 上一展示尚未结束");
                onComplete(false, "请等待上次广告结束");
                return;
            }

            progress = onProgress;
            complete = onComplete;
            verify = verifyReward;
            deadline = Time.realtimeSinceStartup + ShowTimeout;
            active = this;
            try
            {
                ComboSDK.ShowAd(options, Handle);
            }
            catch (Exception e)
            {
                Log.E($"[广告] 调用异常 #{requestId} {e.GetType().Name}");
                End("无法打开广告");
            }
        }

        void Handle(Result<ShowAdResult> result)
        {
            // A native callback may be delivered on resume before the next frame.
            Tick();
            if (active != this)
            {
                Log.W($"[广告] 忽略失效回调 #{requestId}");
                return;
            }
            if (result == null || !result.IsSuccess || result.Data == null)
            {
                Log.W($"[广告] 展示失败 #{requestId} code={result?.Error?.Code}");
                End(result?.Error?.Message ?? "广告展示失败");
                return;
            }

            var status = result.Data.status;
            Log.I($"[广告] 回调 #{requestId} {status}");
            if (status == ShowAdStatus.CLOSED)
            {
                if (closed) return;
                closed = true;
                deadline = Time.realtimeSinceStartup + (rewarded ? VerificationTimeout : LateRewardWindow);
            }
            if (status == ShowAdStatus.REWARDED)
            {
                if (rewarded) return;
                rewarded = true;
            }
            progress?.Invoke(status);
            if (status == ShowAdStatus.REWARDED && Pending && verify != null)
            {
                if (closed) deadline = Time.realtimeSinceStartup + VerificationTimeout;
                if (string.IsNullOrWhiteSpace(result.Data.token))
                {
                    Log.W($"[广告] 缺少验奖凭证 #{requestId}");
                    OnVerified(false);
                    return;
                }
                try
                {
                    Log.I($"[广告] 提交验奖 #{requestId}");
                    verify(result.Data.token, OnVerified);
                }
                catch (Exception e)
                {
                    Log.E($"[广告] 验奖请求异常 #{requestId} {e.GetType().Name}");
                    OnVerified(false);
                }
                return;
            }
            TrySettle();
        }

        void OnVerified(bool ok)
        {
            Tick();
            if (!Pending || verified.HasValue)
            {
                Log.W($"[广告] 忽略已失效或重复的验奖结果 #{requestId}");
                return;
            }
            verified = ok;
            Log.I($"[广告] 验奖结束 #{requestId} 通过={ok}");
            TrySettle();
        }

        void TrySettle()
        {
            if (!closed || !rewarded) return;
            // The classic manual flow has its own 500-coin reward and no game verification.
            if (verify == null || !Pending) End(null);
            else if (verified.HasValue) End(verified.Value ? null : "广告奖励验证失败");
        }

        public void Tick()
        {
            if (active == this && Time.realtimeSinceStartup >= deadline)
                End(!closed ? "广告回调超时" : rewarded ? "广告验奖超时" : "广告未获得奖励");
        }

        public void Cancel()
        {
            if (!Pending) return;
            Log.I($"[广告] 取消等待 #{requestId}");
            complete = null;
            progress = null;
            verify = null;
            TrySettle();
        }

        void End(string error)
        {
            if (active != this) return;
            var callback = complete;
            active = null;
            complete = null;
            progress = null;
            verify = null;
            Log.I($"[广告] 结束 #{requestId} 已取消={callback == null} 已获奖={rewarded} 已关闭={closed}");
            callback?.Invoke(error == null && rewarded && closed, error);
        }
    }
}
