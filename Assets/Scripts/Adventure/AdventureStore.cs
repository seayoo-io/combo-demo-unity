using System;
using System.Collections.Generic;
using UnityEngine;
using static ComboAdventure.PixelHud;

namespace ComboAdventure
{
    public sealed partial class AdventureRoot
    {
        const int TrialDuration=30;
        IMechStore store;
        Showroom showroom;
        Page storeOrigin;
        int offer;
        bool trial, catalogOpen, reviewingSupply;
        int shelf, shelfPage;
        const int ShelfSize=3;
        readonly List<ListProduct> visibleProducts=new List<ListProduct>();
        readonly string[] shelfNames={"全部商品","常规补给","限购专区","已购商品","1 元以内"};
        MechStore catalogStore => store as MechStore;
        ListProduct reviewed;

        bool HasHero(int index) => index<=progress.unlocked || store?.Owned(index)==true;
        bool CanOrder => !HasHero(offer) && store?.CanBuy(offer)==true;

        void OpenStore()
        {
            if (sim!=null) return;
            if (page == Page.Support && baseParents.Contains(Page.Store))
            {
                while (page != Page.Store) BaseBack();
                return;
            }
            catalogOpen=false;
            storeOrigin=page;
            offer=hero!=0 ? hero : HasHero(1) && !HasHero(2) ? 2 : 1;
            if (showroom==null) showroom=new Showroom();
            Go(Page.Store);
            Track("打开机体商店  "+BattleSim.HeroNames[offer]);
            if (store?.Enabled==true && !store.Loading) store.Refresh();
        }

        void Equip()
        {
            if (page!=Page.Store || !HasHero(offer))
            {
                Track("机体尚未解锁，无法装备");
                return;
            }
            hero=offer;
            Go(Page.Lobby);
            Track("装备机体  "+BattleSim.HeroNames[hero]);
            Tip("已装备 "+BattleSim.HeroNames[hero]);
        }

        // Trial battles share the real movement, weapons and enemies, but have no run ID,
        // SDK events, rewards or progress. The selected hero and stage stay unchanged.
        void StartTrial()
        {
            if (page!=Page.Store || sim!=null) return;
            trial=true;
            EnterBattle(0,offer,Guid.NewGuid().GetHashCode());
            Track("开始试驾  "+BattleSim.HeroNames[offer]);
        }

        void EndTrial()
        {
            if (!trial) return;
            int kills=sim.Kills;
            trial=false;
            art.Reset();
            sim=null;
            Go(Page.Store);
            Track("结束试驾  击毁 "+kills);
            Tip("试驾结束  ·  击毁 "+kills+" 架");
        }

        void ReviewPurchase()
        {
            if (page!=Page.Store || !CanOrder)
            {
                Track("机体已解锁或商品不可用");
                return;
            }
            reviewingSupply=false;
            reviewed=store.Product(offer);
            if (reviewed==null) return;
            Track("查看购买确认  "+reviewed.productId);
            Go(Page.Checkout);
        }

        void ConfirmPurchase()
        {
            if (page!=Page.Checkout || reviewingSupply) return;
            Go(Page.Store);
            var current=store.Product(offer);
            if (!CanOrder || current==null || current.productId!=reviewed.productId ||
                current.price!=reviewed.price || current.productName!=reviewed.productName)
            {
                Track("商品或解锁状态已变化，取消下单");
                Tip("购买条件已变化，请刷新后重新确认");
                return;
            }
            Track("确认购买  "+current.productId);
            store.Buy(offer);
        }

        void CloseStore()
        {
            if (!catalogOpen) { Go(storeOrigin); return; }
            catalogOpen=false;
            Go(Page.Store);
        }

        bool CatalogAction(string id)
        {
            if (id=="confirmSupply" && page==Page.Checkout && reviewingSupply)
            {
                Go(Page.Store);
                if (catalogStore?.CanPurchase(reviewed)!=true)
                {
                    Track("补给商品已变化，取消下单");
                    Tip("请刷新后重新确认");
                }
                else catalogStore.BuySupply(reviewed);
                return true;
            }
            if (page!=Page.Store) return false;
            if (id=="catalog")
            {
                if (catalogStore==null) { OpenModule(1); return true; }
                catalogOpen=true;
                shelf=shelfPage=0;
                Go(Page.Store);
                Track("打开补给商店");
                if (!store.Loading && (!store.Enabled || catalogStore.Catalog.Count==0))
                    catalogStore.RefreshCatalog();
                return true;
            }
            if (!catalogOpen) return false;
            switch (id)
            {
                case "catalogRefresh": catalogStore.RefreshCatalog(); return true;
                case "classicShop": OpenModule(1); return true;
                case "shelf0": case "shelf1": case "shelf2": case "shelf3": case "shelf4":
                    shelf=id[5]-'0';
                    shelfPage=0;
                    Track("补给商店  "+shelfNames[shelf]);
                    Go(Page.Store);
                    return true;
                case "shelfPrev": case "shelfNext":
                    shelfPage+=id=="shelfPrev"?-1:1;
                    Go(Page.Store);
                    return true;
                case "supply0": case "supply1": case "supply2":
                    int i=shelfPage*ShelfSize+id[6]-'0';
                    if (i<0 || i>=visibleProducts.Count) return true;
                    var product=visibleProducts[i];
                    int mech=catalogStore.MechOffer(product.productId);
                    if (mech>0)
                    {
                        offer=mech;
                        ReviewPurchase();
                    }
                    else if (catalogStore.CanPurchase(product))
                    {
                        reviewed=product;
                        reviewingSupply=true;
                        Track("查看补给确认  "+product.productId);
                        Go(Page.Checkout);
                    }
                    else Tip("商品状态已变化，请刷新");
                    return true;
            }
            return false;
        }

        void DrawCatalog()
        {
            var shop=catalogStore;
            Panel(24,7,432,256,"补给商店",true);
            Button(shop.Loading?null:"catalogRefresh",34,11,61,22,shop.Loading?"同步中":"刷新背包",0,9);
            Button("classicShop",338,11,64,22,"原商城",0,9,"shop");
            visibleProducts.Clear();
            foreach (var p in shop.Catalog)
            {
                if (shelf==1 && p.Limited() || shelf==2 && !p.Limited() ||
                    shelf==3 && (!shop.InventoryReady || !shop.Purchased(p.productId)) || shelf==4 && p.price > 100) continue;
                visibleProducts.Add(p);
            }
            for (int n=0; n<shelfNames.Length; n++)
                Button("shelf"+n,36+n*82,40,79,27,shelfNames[n],shelf==n?3:0);
            int pages=Math.Max(1,(visibleProducts.Count+ShelfSize-1)/ShelfSize);
            shelfPage=Mathf.Clamp(shelfPage,0,pages-1);
            for (int row=0; row<ShelfSize; row++)
            {
                int n=shelfPage*ShelfSize+row;
                if (n>=visibleProducts.Count) break;
                var product=visibleProducts[n];
                int y=72+row*42;
                string id=product.productId;
                int h=shop.MechOffer(id);
                bool owned=h>0 ? HasHero(h) : product.Limited() && shop.InventoryReady && shop.Purchased(id);
                bool enabled=h>0 ? !owned && shop.CanBuy(h) : shop.CanPurchase(product);
                ui.Fill(new Rect(36,y,408,39),Ink,.86f);
                if (h>0) art.DrawHero(h,57,y+19,28,Time.unscaledTime);
                else ui.Icon(product.Limited()?"gift":"shop",57,y+19,23);
                ui.Label(150,y+12,h>0 ? BattleSim.HeroNames[h]+"  ·  "+product.productName : product.productName,10,Snow,false,150);
                ui.Label(150,y+27,id,9,Ice,false,150);
                ui.Label(266,y+12,product.Limited()?"限购":"常规",9,Aqua);
                ui.Label(266,y+27,shop.InventoryReady?"背包 "+shop.Balance(id):"未同步",9,Ice,false,76);
                string label=owned?"已拥有":enabled?product.Yuan():"暂不可购买";
                Button(enabled?"supply"+row:null,310,y+3,128,32,label,enabled?1:4,11);
            }
            if (visibleProducts.Count==0)
                ui.Label(240,130,shop.Loading?"同步中…":"此分类暂无商品",12,Ice);
            Button(shelfPage>0?"shelfPrev":null,38,202,82,26,"上一页",shelfPage>0?0:4,10);
            Button(shelfPage+1<pages?"shelfNext":null,360,202,82,26,"下一页",shelfPage+1<pages?0:4,10);
            ui.Label(240,215,(shelfPage+1)+" / "+pages+"    ·    共 "+visibleProducts.Count+" 件",11);
            ui.Label(240,244,shop.Status,10,Aqua);
        }

        void DrawSupplyConfirmation()
        {
            Panel(42,18,396,234,"确认购买");
            ui.Label(240,67,reviewed.productName,reviewed.productName.Length>26?10:13,Gold,false,374);
            ui.Label(240,89,reviewed.productId,9,Ice,false,370);
            ui.Label(240,113,"数量 1    ·    "+reviewed.Yuan()+"    ·    "+(reviewed.Limited()?"限购":"常规"),12,Aqua);
            ui.Label(240,138,"当前角色  "+roleTitle,10,Ice,false,362);
            ui.Label(240,158,"发至账号背包，计入测试金币，不增加冒险零件",11);
            ui.Label(240,180,"将打开 SDK 支付，可能产生真实费用",10,Gold);
            Button("back",67,200,135,34,"取消");
            Button("confirmSupply",213,200,199,34,"去支付   "+reviewed.Yuan(),1,12);
        }

        void DrawStore()
        {
            string name=BattleSim.HeroNames[offer];
            if (store?.Busy==true)
            {
                Panel(112,82,256,106,reviewingSupply?"购买补给":"购买"+name);
                ui.Label(240,144,store.Status,12,Ice);
                return;
            }
            if (page==Page.Checkout)
            {
                if (reviewingSupply) { DrawSupplyConfirmation(); return; }
                Panel(66,23,348,224,"确认购买");
                art.DrawHero(offer,130,103,79,Time.unscaledTime);
                ui.Label(279,76,"提前解锁  "+name,15,Gold);
                ui.Label(279,100,reviewed.productName+"  × 1",12);
                ui.Label(279,121,reviewed.productId+"   /   "+reviewed.Yuan(),11,Aqua);
                ui.Label(240,151,"当前角色  "+roleTitle+"    ·    同一账号共享",10,Ice);
                ui.Label(240,174,"将打开 SDK 支付，商品到账后解锁机体",11);
                Button("back",85,196,134,33,"取消");
                Button("confirmOrder",228,196,166,33,"去支付  "+reviewed.Yuan(),1,12);
                return;
            }

            if (catalogOpen) { DrawCatalog(); return; }
            Panel(32,11,416,248,"机体商店",true);
            Button("catalog",302,15,92,22,"更多商品",1,10,"shop");
            Button("baseSupport",119,15,66,22,"购买帮助",0,9);
            bool enabled=store?.Enabled==true;
            if (enabled)
                Button(store.Loading?null:"refresh",43,15,71,22,store.Loading?"同步中":"恢复购买",0,9);
            showroom.Draw(ui,offer,Time.unscaledTime);
            art.DrawHero(offer,129,111,104,Time.unscaledTime);
            Button("offer1",225,50,99,30,BattleSim.HeroNames[1],offer==1?3:0,13);
            Button("offer2",331,50,101,30,BattleSim.HeroNames[2],offer==2?3:0,13);
            ui.Label(328,96,HeroNotes[offer],12,offer==1?Aqua:Gold);
            ui.Label(272,119,"生命  "+BattleSim.HeroHealth[offer],10,Ice);
            ui.Label(384,119,"移速  "+BattleSim.Speed[offer],10,Ice);
            Gauge(226,129,96,6,BattleSim.HeroHealth[offer]/140f,0x62E894);
            Gauge(335,129,96,6,BattleSim.Speed[offer]/106f,Aqua);
            bool owned=HasHero(offer);
            var product=store?.Product(offer);
            ui.Label(328,153,owned?(offer<=progress.unlocked?"通关已解锁":"账号已拥有"):
                "通关「"+BattleSim.StageNames[offer-1]+"」免费解锁",11,owned?Gold:Snow);
            string detail=owned?"可直接装备参加冒险":
                product!=null?"购买「"+product.productName+"」赠送机体":enabled && store.Loading?"正在同步商品":"当前暂无可购买的商品";
            ui.Label(328,174,detail,10,Ice);
            Button("trial",46,192,166,34,"免费试驾  "+TrialDuration+" 秒",0,12);
            if (owned) Button("equip",225,192,207,34,"装备"+name,1,13);
            else
            {
                bool available=CanOrder && product!=null;
                Button(available?"review":null,225,192,207,34,available?"提前解锁   "+product.Yuan():
                    store?.Loading==true?"正在同步":"暂不可购买",available?1:4,12);
            }
            ui.Label(240,240,enabled && !string.IsNullOrEmpty(store.Status)?store.Status:
                "试驾不计战绩   ·   机体解锁不改变关卡进度",10,Ice);
        }
    }
}
