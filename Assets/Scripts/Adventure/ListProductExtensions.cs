using System;
using System.Globalization;

namespace ComboAdventure
{
    internal static class ListProductExtensions
    {
        // Demo 发货服务按 ID 前缀判定限购，商品名的平台前缀与经典商城保持一致。
        public static bool Limited(this ListProduct p) => p.productId.StartsWith("limit_", StringComparison.Ordinal);

        public static string Yuan(this ListProduct p) =>
            (p.price / 100).ToString("0.00", CultureInfo.InvariantCulture) + " 元";

        public static bool OfferedHere(this ListProduct p)
        {
            // 游戏内只承接能明确展示 CNY 金额的 SKU，原参数测试入口保留所有商品。
            if (p == null || !p.iapAvailable || p.currency != "CNY" ||
                !(p.price > 0 && p.price <= int.MaxValue) || p.price != Math.Truncate(p.price) ||
                string.IsNullOrWhiteSpace(p.productId) || p.productId.Length > 64 ||
                string.IsNullOrWhiteSpace(p.productName)) return false;
#if UNITY_STANDALONE
            const string platform = "Windows";
#elif UNITY_ANDROID
            const string platform = "Android";
#elif UNITY_IOS
            const string platform = "iOS";
#elif UNITY_WEBGL
            const string platform = "WebGL";
#else
            const string platform = "";
#endif
            foreach (var prefix in CategoryManager.Categories)
                if (p.productName.StartsWith(prefix + "_", StringComparison.OrdinalIgnoreCase))
                    return prefix == platform;
            return platform.Length != 0;
        }
    }
}
