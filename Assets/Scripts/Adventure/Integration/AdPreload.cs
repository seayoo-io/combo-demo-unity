using System;
using Combo;
using UnityEngine;

namespace ComboAdventure
{
    // The iOS and Android bridges each retain one PreloadAd callback. Warm-ups may
    // be skipped, while an explicit manual test must keep its own result.
    internal static class AdPreload
    {
        static Action<Result<PreloadAdResult>> current;
        static Action queued;
        static float deadline;

        public static void TryWarm(PreloadAdOptions options)
        {
            Tick();
            if (current != null)
            {
                Log.I("[广告] 预加载中，跳过后台请求");
                return;
            }
            Start(options.placementId, done => ComboSDK.PreloadAd(options, done), r =>
            {
                if (r?.IsSuccess == true && r.Data?.placementId == options.placementId)
                    Log.I("[冒险] 广告预加载成功");
                else Log.W("[冒险] 广告预加载失败");
            });
        }

        public static void Manual(string placement, Action<Action<Result<PreloadAdResult>>> request,
            Action<Result<PreloadAdResult>> callback)
        {
            Tick();
            if (current == null) Start(placement, request, callback);
            else if (queued == null)
            {
                Log.I("[广告] 等待上一预加载完成");
                queued = () => Start(placement, request, callback);
            }
            else
            {
                Log.W("[广告] 已有手测请求等待预加载");
                callback(null);
            }
        }

        static void Start(string placement, Action<Action<Result<PreloadAdResult>>> request,
            Action<Result<PreloadAdResult>> callback)
        {
            current = callback;
            deadline = Time.realtimeSinceStartup + 20f;
            try
            {
                request(result =>
                {
                    // A timed-out native load can report to the next registered delegate.
                    if (result?.IsSuccess == true && result.Data != null && result.Data.placementId != placement)
                    {
                        Log.W("[广告] 忽略其他广告位的预加载回调");
                        return;
                    }
                    Finish(callback, result);
                });
            }
            catch (Exception e)
            {
                Log.E($"[广告] 预加载异常 {e.GetType().Name}");
                Finish(callback, null);
            }
        }

        static void Finish(Action<Result<PreloadAdResult>> callback, Result<PreloadAdResult> result)
        {
            if (current != callback) return;
            current = null;
            var next = queued;
            queued = null;
            try { callback(result); }
            finally { next?.Invoke(); }
        }

        public static void Tick()
        {
            if (current == null || Time.realtimeSinceStartup < deadline) return;
            Log.W("[广告] 预加载超时");
            Finish(current, null);
        }
    }
}
