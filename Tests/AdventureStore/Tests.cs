using System;
using Combo;
using ComboAdventure;
using UnityEngine;
using Networking;

public static class Tests
{
    static int n;
    static void Check(bool ok) { n++; if(!ok) throw new Exception("assertion "+n); }
    static MechStore New() => new MechStore("A",PlayerController.player.role);
    static ListProduct P(int h) => new ListProduct { productId=h==1?"limit_01":"limit_06",
        productName=h==1?"限购商品":"限购6元", price=600,currency="CNY",iapAvailable=true };
    static void Items(params string[] ids) => HttpRequest.Reply("get-player-items",Array.ConvertAll(ids,id=>new PlayerItems{itemId=id}));
    static void Products(params ListProduct[] data) => HttpRequest.Reply("list-products",data);
    static void Token() => HttpRequest.Reply("create-order",new CreateOrderResponse { orderToken="stub" });
    static void Refresh(MechStore s) {s.Refresh(); Products(P(1),P(2)); Items();}
    static void Login() {
        GameClient.Login("",ok=>Check(ok));
        HttpRequest.Reply("login",new LoginResponse{sessionToken="test"});
    }
    static ListProduct Supply(string id, double price=1234) => new ListProduct {
        productId=id, productName="补给", currency="CNY", iapAvailable=true, price=price
    };
    static void Bag(int amount) =>
        HttpRequest.Reply("get-player-items",new[]{new PlayerItems{itemId="pack",itemCount=amount}});
    static void TestCatalog()
    {
        var shop=New();
        int orders=HttpRequest.orders;
        var pack=Supply("pack");
        var limit=Supply("limit_pack",300);
        var platform=Supply("platform");
        var other=Supply("other");
        other.productName="iOS_补给";
#if UNITY_IOS
        platform.productName="iOS_补给"; other.productName="Windows_补给";
#elif UNITY_ANDROID
        platform.productName="aNdRoId_补给";
#elif UNITY_WEBGL
        platform.productName="WebGL_补给";
#else
        platform.productName="Windows_补给";
#endif
        var unavailable=Supply("hide"); unavailable.iapAvailable=false;
        var wrongCurrency=Supply("hide2"); wrongCurrency.currency="USD";
        shop.RefreshCatalog();
        Products(null,pack,limit,platform,other,unavailable,wrongCurrency,Supply("dupe"),Supply("dupe"),
            Supply("",1),Supply("free",0),Supply("inf",double.PositiveInfinity),Supply("nan",double.NaN),
            Supply("fraction",1.2),Supply("negative",-1));
        Check(shop.Catalog.Count==3 && shop.Catalog[0]==limit && shop.Catalog[1]==pack);
        Check(shop.Catalog[2]==platform && pack.Yuan()=="12.34 元");
        Check(!shop.CanPurchase(pack) && !shop.InventoryReady && shop.Loading);
        Items("limit_pack");
        Check(shop.InventoryReady && !shop.CanPurchase(limit) && shop.CanPurchase(pack));
        shop.BuySupply(Supply("pack")); shop.BuySupply(other);
        Check(HttpRequest.orders==orders && HttpRequest.requests.Count==0);
        shop.RefreshCatalog(); Products(pack,limit); Bag(500);
        Check(shop.Balance("pack")==500 && shop.CanPurchase(pack) && shop.CanPurchase(limit));
        int calls=ComboSDK.calls;
        JWTParser.info=new JWTProductInfo{aud="demo",sub="A",currency="CNY",productId="pack",amount=1234};
        shop.BuySupply(pack); shop.BuySupply(pack);
        Check(HttpRequest.orders==++orders && HttpRequest.last.productId=="pack" && HttpRequest.last.quantity==1);
        Token();
        Check(ComboSDK.calls==calls+1 && shop.Busy && shop.Presenting);
        ComboSDK.finish(new Result<PurchaseResult>{Error=new Error{Code=ErrorCode.UserCancelled}});
        Check(!shop.Busy && shop.CanPurchase(pack) && shop.Status.Contains("取消"));
        JWTParser.info.productId="other";
        shop.BuySupply(pack); Token();
        Check(!shop.Busy && ComboSDK.calls==calls+1 && !shop.CanPurchase(pack));
        shop.RefreshCatalog(); Products(pack,limit); Bag(500);
        JWTParser.info.productId="pack";
        int updates=RequestUpdateCoinEvent.count;
        shop.BuySupply(pack); Token();
        ComboSDK.finish(new Result<PurchaseResult>());
        Check(!shop.CanPurchase(pack) && !shop.InventoryReady);
        Bag(500); Check(!shop.CanPurchase(pack) && updates==RequestUpdateCoinEvent.count);
        shop.Dispose(); shop=New(); shop.RefreshCatalog(); Bag(500); Products(pack,limit);
        Check(!shop.CanPurchase(pack) && shop.CanPurchase(limit));
        shop.RefreshCatalog(); Products(pack,limit); Bag(1734);
        Check(shop.CanPurchase(pack) && shop.Balance("pack")==1734 && RequestUpdateCoinEvent.count==updates+1);
        JWTParser.info.productId="limit_pack"; JWTParser.info.amount=300;
        shop.BuySupply(limit); Token();
        ComboSDK.finish(new Result<PurchaseResult>{Error=new Error{Code=ErrorCode.UserCancelled}});
        Check(!shop.CanPurchase(limit) && shop.CanPurchase(pack));
        Time.realtimeSinceStartup+=61;
        Check(shop.CanPurchase(limit));
        shop.RefreshCatalog(); Products(Supply("pack",400),limit); Items("limit_pack");
        Check(!shop.CanPurchase(pack) && !shop.CanPurchase(limit));
        shop.Dispose();
        Check(!shop.CanPurchase(shop.Catalog[1]));
    }

    public static void Main()
    {
        GameClient.Setup(); Login();
#if UNITY_STANDALONE
        ComboSDK.distro="other"; Check(!New().Enabled); ComboSDK.distro="windows";
        ComboSDK.game="other"; Check(!New().Enabled); ComboSDK.game="demo";
        BuildParams.url="other"; GameClient.Setup(); Check(!New().Enabled); BuildParams.url=null; GameClient.Setup();
        var s=New(); Check(s.Enabled && HttpRequest.requests.Count==0);
        Check(!s.CanBuy(0) && !s.CanBuy(1) && !s.Owned(3));
        foreach(var tweak in new Action<ListProduct>[] {p=>p.productId="limit_010",p=>p.productName+="x",p=>p.price++,p=>p.currency="USD",p=>p.iapAvailable=false}) {
            var p=P(1); tweak(p); s.Refresh(); s.Refresh(); Products(p,P(2)); Check(s.Loading); Items();
            s.Buy(1); Check(!s.CanBuy(1) && s.Product(1)==null && s.CanBuy(2) && HttpRequest.orders==0);
        }
        s.Refresh(); Products(P(1),P(1)); Items(); Check(!s.CanBuy(1));
        s.Refresh(); Products(P(1),P(2)); HttpRequest.Reply("get-player-items",null); Check(!s.CanBuy(1));
        Refresh(s); s.Buy(1); s.Buy(1); Check(HttpRequest.orders==1 && HttpRequest.last.productId=="limit_01" && HttpRequest.last.quantity==1);
        bool rejected=false;
        StoreCheckout.Start("other",3,"desc",true,(_,r)=>{},e=>rejected=true);
        Check(rejected && s.Busy && !s.Presenting); HttpRequest.Reply("create-order",null); Check(!s.Busy);
        Refresh(s); s.Buy(1); JWTParser.info=new JWTProductInfo {sub="A",aud="demo",currency="CNY",amount=500}; Token();
        Check(!s.Busy && !s.Presenting && ComboSDK.calls==0);
        JWTParser.info.amount=600; Time.realtimeSinceStartup+=61; Refresh(s); s.Buy(1); Token();
        ComboSDK.finish(new Result<PurchaseResult>{Error=new Error{Code=ErrorCode.UserCancelled}});
        Check(!s.Busy && !s.Presenting && !s.CanBuy(1) && s.Status.Contains("取消") && s.CanBuy(2));
        Time.realtimeSinceStartup+=61; Check(s.CanBuy(1));
        s.Buy(2); Token(); Check(HttpRequest.last.productId=="limit_06" && s.Busy && s.Presenting);
        var old=ComboSDK.finish; old(new Result<PurchaseResult>()); Items("limit_060");
        Check(!s.Owned(2) && !s.CanBuy(2)); s.Buy(2); Check(HttpRequest.orders==4);
        Time.realtimeSinceStartup+=4; s.Tick(); Items("limit_06"); Check(s.Owned(2) && !s.CanBuy(2) && RequestUpdateCoinEvent.count==1);
        old(new Result<PurchaseResult>()); Check(RequestUpdateCoinEvent.count==1);
        s.Refresh(); HttpRequest.Reply("list-products",null); Items("limit_06"); Check(s.Owned(2) && s.Product(2)==null);
        Refresh(s); s.Buy(1); Token(); ComboSDK.finish(new Result<PurchaseResult>{Error=new Error{Code=ErrorCode.Pending}}); Items();
        s.Dispose(); s=New(); Refresh(s); Check(!s.CanBuy(1)); s.Refresh(); Products(P(1),P(2)); Items("limit_01");
        Check(s.Owned(1) && s.CanBuy(2)); s.Buy(2); GameClient.Logout(); Token(); s.Tick(); Check(!s.Enabled && !StoreCheckout.Active);
        Login(); s=New(); Refresh(s); s.Buy(1); s.Dispose(); Token(); Check(!StoreCheckout.Active && !s.Owned(1));
        s=New(); Refresh(s);
        s.Buy(1); HttpRequest.Reply("create-order",new ErrorResponse {error="invalid headers"});
        Check(s.Status.Contains("登录已失效"));
        Refresh(s); s.Buy(1); HttpRequest.Reply("create-order",new ErrorResponse {message="limited products do not allow frequent purchase"});
        Check(s.Status.Contains("一分钟"));
        Refresh(s); s.Buy(1); HttpRequest.Reply("create-order",new ErrorResponse {message="you have already bought this product"});
        Check(s.Status.Contains("已购买"));
        Refresh(s); s.Buy(1); Token(); old=ComboSDK.finish; int count=HttpRequest.orders;
        Time.realtimeSinceStartup+=121; s.Tick();
        Check(!StoreCheckout.Active && !s.Busy && !s.Presenting && !s.Owned(1) && s.Loading); Items();
        Check(!s.CanBuy(1) && s.CanBuy(2) && HttpRequest.orders==count);
        s.Buy(2); Token(); old(new Result<PurchaseResult>());
        Check(s.Busy && !s.Owned(1));
        ComboSDK.finish(new Result<PurchaseResult>()); Items("limit_06");
        Check(s.Owned(2) && !s.Owned(1));
        Time.realtimeSinceStartup+=4; s.Tick(); Items("limit_06","limit_01");
        Check(s.Owned(1) && s.Owned(2));
        s.Refresh();
        var staleItems=HttpRequest.requests["get-player-items"];
        var staleList=HttpRequest.requests["list-products"];
        HttpRequest.requests.Clear(); Time.realtimeSinceStartup+=26; s.Tick();
        Check(!s.Loading && !s.CanBuy(1));
        Refresh(s);
        staleItems(new HttpResponse {IsSuccess=true,value=new PlayerItems[]{new PlayerItems{itemId="limit_01"}}});
        staleList(new HttpResponse {IsSuccess=true,value=Array.Empty<ListProduct>()});
        Check(!s.Owned(1) && s.Product(1)!=null);
        StoreCheckout.Start("w6",1,"offer",true,(_,r)=>{},e=>{throw new Exception(e);});
        Check(HttpRequest.last.meta.redeemAppStoreOfferCode); Token(); old(new Result<PurchaseResult>());
        Check(StoreCheckout.Active); ComboSDK.finish(new Result<PurchaseResult>()); Check(!StoreCheckout.Active);
        Time.realtimeSinceStartup+=61; ComboSDK.reject=true; s.Buy(1); Token();
        Check(!s.Busy && !s.Presenting && !StoreCheckout.Active);
        bool receive=false; GameClient.Login("",_=>receive=true); GameClient.Logout();
        HttpRequest.Reply("login",new LoginResponse{sessionToken="stale"}); Check(!receive && !GameClient.HasSession);
#else
        var s=New(); s.Refresh(); s.Buy(1); Check(!s.Enabled && HttpRequest.requests.Count==0);
#endif
        ComboSDK.reject=false;
        Login();
        TestCatalog();
        Console.WriteLine("MechStore OK: "+n);
    }
}
