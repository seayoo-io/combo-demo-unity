using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Combo;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ProductManager : MonoBehaviour
{
    public Transform parentTransform;
    public PlayerPanel playerPanel;
    public static ProductManager productManager;
    // 发行平台前缀，为空表示不过滤（展示全部商品）；需要在 Start() 执行前由 UIController.ShowShopView 设置
    public string categoryFilter;
    private string[] limitProducts;
    // 支持 App Store Offer Code 兑换的商品 ID，与 iOS Native Demo 保持一致；点击时可选择内购或兑换
    private static readonly string[] RedeemableProductIds = { "w6", "w30", "w68", "w198" };

    void Start()
    {
        EventSystem.Register(this);
        limitProducts = GameClient.GetLimitProduct();
        GameClient.GetListProduct(data =>
        {
            // 商品名称以“平台前缀_”开头即归入该平台，大小写不敏感（如 ios_/iOS_ 均匹配 iOS）
            var filtered = string.IsNullOrEmpty(categoryFilter)
                ? data
                : data.Where(productInfo => productInfo.productName.StartsWith(categoryFilter + "_", StringComparison.OrdinalIgnoreCase)).ToArray();
            foreach (var productInfo in filtered)
            {
                AppendProductView(productInfo.productId,
                                productInfo.productName,
                                "￥" + (productInfo.price / 100).ToString(),
                                productInfo.iconUrl);
            }
        });
        productManager = this;
    }

    void Update() => ComboAdventure.StoreCheckout.Tick();

    void OnDestroy()
    {
        EventSystem.UnRegister(this);
    }

    public void AppendProductView(
        string productId,
        string productName,
        string productPrice,
        string productImageUrl
    )
    {
        var view = ProductView.Instantiate();
        view.SetProductId(productId);
        view.SetProductName(productName);
        view.SetProductPrice(productPrice);
        view.gameObject.transform.SetParent(parentTransform, false);
        if(limitProducts != null && limitProducts.Contains(productId))
        {
            view.SetLimitProductText();
        }
        if (!string.IsNullOrEmpty(productImageUrl)) {
            GameClient.GetProductImg(
                productImageUrl,
                data => view.SetProductImage(data)
            );
        }
        view.Show();
    }

    [EventSystem.BindEvent]
    void HandlePurchaseEvent(PurchaseEvent evt)
    {
        OnOpenPurchaseView(evt);
    }

    public void OnOpenPurchaseView(PurchaseEvent evt)
    {
#if UNITY_IOS
        // 支持兑换的商品先选择购买方式，其他商品直接走普通内购
        if (RedeemableProductIds.Contains(evt.productId))
        {
            ShowPurchaseTypeAlert(evt);
            return;
        }
#endif
        OpenNormalPurchaseView(evt);
    }

    // 选择购买方式：内购走普通内购流程，兑换创建兑换订单后拉起系统兑换页
    // 当前系统不支持 App 内兑换时仅在弹窗中提示，兑换按钮仍可点击，用于验证 SDK 回调 FEATURE_UNAVAILABLE
    private void ShowPurchaseTypeAlert(PurchaseEvent evt)
    {
        var message = $"商品：{evt.productId}";
        // 旧版 Unity SDK 尚未声明此枚举，仍然保留兑换下单与负向回调测试。
        if (!Enum.TryParse<Feature>("REDEEM_APP_STORE_OFFER_CODE", out var redeemFeature))
        {
            Log.W("[兑换] 当前 SDK 未声明兑换能力，仍允许发起测试");
            message += "\n当前 SDK 无法查询 App 内兑换能力";
        }
        else if (!ComboSDK.IsFeatureAvailable(redeemFeature))
        {
            Log.I("[兑换] 当前不可用，仍允许验证失败回调");
            message += "\n当前系统不支持 App 内兑换（需 iOS 16.3 及以上）";
        }
        UIController.Alert(UIAlertType.Singleton, "选择购买方式", message, "兑换", "内购",
            () => OnPurchase(evt.productId, evt.productName, 1, evt.productName, redeemOfferCode: true),
            () => OpenNormalPurchaseView(evt));
    }

    // 普通内购：支持选择商品数量时展示数量选择页，否则展示商品描述输入页
    private void OpenNormalPurchaseView(PurchaseEvent evt)
    {
        if(ComboSDK.IsFeatureAvailable(Feature.PRODUCT_QUANTITY))
        {
            ShowProductQuantityView(evt.productId, evt.productName, evt.productPrice, evt.productImg);
        }
        else
        {
            ShowProductDescView((text) =>
            {
                OnPurchase(evt.productId, evt.productName, 1, text);
            });
            
        }
    }

    // redeemOfferCode 为 true 时创建 App Store Offer Code 兑换订单
    public void OnPurchase(string productId, string productName, int quantity, string desc, bool redeemOfferCode = false)
    {
        if (string.IsNullOrEmpty(productId))
        {
            Toast.Show("商品 Id 为空");
            return;
        }
        UIController.ShowLoading();
        ComboAdventure.StoreCheckout.Start(productId, quantity, desc, redeemOfferCode,
            (orderToken, r) =>
            {
                UIController.HideLoading();
                if (r.IsSuccess)
                {
                    var result = r.Data;
                    var operation = redeemOfferCode ? "兑换完成" : "购买完成";
                    Toast.Show(operation + "：OrderId - " + result.orderId);
                    Log.I(operation + "：OrderId - " + result.orderId);
                    if(productId.Contains("limit_"))
                    {
                        PurchaseSuccessEvent.Invoke(new PurchaseSuccessEvent { productId = productId });
                    }
                    RequestUpdateCoinEvent.Invoke(new RequestUpdateCoinEvent());
                }
                else
                {
                    var err = r.Error;

                    if (err.Code == ErrorCode.UserCancelled)
                    {
                        Toast.Show(err.Message);
                        Log.I("用户取消购买：" + err.Code);
                    }
                    else if(err.Code == ErrorCode.Pending)
                    {
                        Toast.Show(err.Message);
                        Log.I("支付状态未知：" + err.Code);
                    }
                    else if(err.Code == "FEATURE_UNAVAILABLE")
                    {
                        Toast.Show(err.Message);
                        Log.I("功能不可用：" + err.Code);
                    }
                    else
                    {
                        var operation = redeemOfferCode ? "兑换失败：" : "购买失败：";
                        Toast.Show(operation + err.Message);
                        Log.E(operation + err.Code);
                    }
                    // 兑换不涉及付费，不上报抖音支付失败事件
                    if (redeemOfferCode)
                    {
                        return;
                    }
                    JWTProductInfo info = JWTParser.Parse<JWTProductInfo>(orderToken);
                    if(info != null && ComboSDK.IsFeatureAvailable(Feature.REPORT_DOUYIN_CUSTOM_EVENT))
                    {
                        ComboSDK.ReportDouyinCustomEvent("active_pay_failed", new Dictionary<string, string>()
                        {
                            {"game_user_id_define", ComboSDK.GetLoginInfo().comboId},
                            {"game_order_id", info.orderId},
                            {"total_amount", info.amount.ToString()},
                            {"product_id", productId},
                            {"product_name", productName},
                            {"product_desc", desc}
                        });
                    }
                }
            }, reason =>
            {
                UIController.HideLoading();
                Toast.Show(reason);
            });
    }

    private void ShowProductQuantityView(
        string productId, 
        string productName, 
        string productPrice,
        Image productImage
    )
    {
        var productQuantityView = ProductQuantityView.Instantiate();
        productQuantityView.SetProductId(productId);
        productQuantityView.SetProductName(productName);
        productQuantityView.SetProductPrice(productPrice);
        productQuantityView.SetProductImage(productImage);
        productQuantityView.SetCurrentPrice(productPrice, 1);
        productQuantityView.SetCancelCallback(() => productQuantityView.Destroy());
        productQuantityView.SetQuitCallback(() => productQuantityView.Destroy());
        productQuantityView.Show();
    }

    private void ShowProductDescView(Action<string> action)
    {
        var productDescView = ProductDescView.Instantiate();
        productDescView.confirmAction = action;
        productDescView.Show();
    }
}

namespace ComboAdventure
{
    // 桌面 SDK 的 StoreManager 只保留一个 PurchaseFinishedAction。两个入口共用同一个请求槽。
    internal static class StoreCheckout
    {
        static object current;
        static float deadline;
        static Action timeout;
        public static bool Active => current != null;

        // 超时释放界面，不据此判断成功或失败。旧闭包不再拥有请求槽。
        public static void Tick()
        {
            if (Active && Time.realtimeSinceStartup >= deadline) timeout?.Invoke();
        }

        public static void Start(string id, int quantity, string description, bool redeem,
            Action<string, Result<PurchaseResult>> complete, Action<string> failed,
            Func<string, bool> approve = null)
        {
            Tick();
            if (Active)
            {
                Log.W("[商店] 已有支付请求");
                failed("请等待上一笔支付结束");
                return;
            }
            int session = GameClient.SessionVersion;
            var request = current = new object();
            bool submitted = false;
            Action<string> fail = reason =>
            {
                if (current != request) return;
                current = null;
                timeout = null;
                Log.W("[商店] " + reason);
                failed(reason);
            };
            deadline = Time.realtimeSinceStartup + 120f;
            timeout = () => fail("支付结果待核实，请刷新");
            try
            {
                GameClient.CreateOrder(id, quantity, token =>
                {
                    if (current != request || submitted) return;
                    if (session != GameClient.SessionVersion || !GameClient.HasSession)
                    {
                        fail("登录已失效，请重新登录");
                        return;
                    }
                    try
                    {
                        if (approve != null && !approve(token))
                        {
                            fail("订单信息已变化，请刷新");
                            return;
                        }
                        submitted = true;
                        Log.I("[商店] 调起支付");
                        ComboSDK.Purchase(new PurchaseOptions { orderToken = token, productDescription = description }, result =>
                        {
                            if (current != request) return;
                            if (session != GameClient.SessionVersion || result == null)
                            {
                                fail("支付结果待核实，请刷新");
                                return;
                            }
                            current = null;
                            timeout = null;
                            Log.I($"[商店] 支付回调 success={result.IsSuccess}");
                            complete(token, result);
                        });
                    }
                    catch (Exception e)
                    {
                        Log.W("[商店] 调用异常 " + e.GetType().Name);
                        fail("支付调用失败，请刷新");
                    }
                }, () => fail("创建订单失败，请刷新"), redeem, fail);
            }
            catch (Exception e)
            {
                Log.W("[商店] 下单异常 " + e.GetType().Name);
                fail("创建订单失败，请刷新");
            }
        }
    }
}
