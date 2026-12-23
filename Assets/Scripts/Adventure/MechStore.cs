using System;
using System.Collections.Generic;
using Combo;
using UnityEngine;

namespace ComboAdventure
{
    internal interface IMechStore : IDisposable
    {
        bool Enabled { get; }
        bool Busy { get; }
        bool Presenting { get; }
        bool Loading { get; }
        string Status { get; }
        bool Owned(int hero);
        bool CanBuy(int hero);
        ListProduct Product(int hero);
        void Buy(int hero);
        void Refresh();
        void Tick();
    }

    internal sealed class MechStore : IMechStore
    {
        readonly string[] ids = { null, "limit_01", "limit_06" };
        readonly string[] names = { null, "限购商品", "限购6元" };
        readonly ListProduct[] products = new ListProduct[3];
        readonly bool[] owned = new bool[3];
        readonly float[] retryAt = new float[3];
        readonly string account, pendingKey, supplyKey;
        readonly Dictionary<string,int> inventory = new Dictionary<string,int>(StringComparer.Ordinal);
        readonly Dictionary<string,float> cooldowns = new Dictionary<string,float>(StringComparer.Ordinal);
        readonly List<ListProduct> catalog = new List<ListProduct>();
        readonly Dictionary<string,int> awaiting = new Dictionary<string,int>(StringComparer.Ordinal);
        bool catalogReady;
        public IReadOnlyList<ListProduct> Catalog => catalog;
        public bool InventoryReady => validInventory;
        public int Balance(string id) => inventory.TryGetValue(id, out var amount) ? amount : 0;
        public bool Purchased(string id) => inventory.ContainsKey(id);
        public int MechOffer(string id) => Enabled ? Array.IndexOf(ids,id) : -1;
        readonly Role role;
        readonly int session;
        bool validInventory, disposed, delivered;
        int revision, outstanding, pending, polls;
        float nextPoll, deadline;

        public bool Enabled { get; private set; }
        public bool Busy { get; private set; }
        public bool Presenting { get; private set; }
        public bool Loading => outstanding > 0;
        public string Status { get; private set; } = "当前环境未开放机体购买";

        public MechStore(string account, Role role)
        {
            this.account = account;
            this.role = role;
            session = GameClient.SessionVersion;
            pendingKey = "ComboAdventure.order." + Hash128.Compute(account ?? "");
#if UNITY_STANDALONE
            Enabled = GameClient.GetClientEndPoint() == "https://combo-demo.dev.seayoo.com" &&
                ComboSDK.GetGameId() == "demo" && ComboSDK.GetDistro() == "windows" && Current();
#endif
            supplyKey = "ComboAdventure.supply." + Hash128.Compute(
                string.Join("|",GameClient.GetClientEndPoint(),ComboSDK.GetGameId(),account));
            if (!Enabled) return;
            pending = PlayerPrefs.GetInt(pendingKey, 0);
            pending &= 3;
            Status = "请刷新商品和背包";
        }

        bool Current() => !disposed && GameClient.HasSession && session == GameClient.SessionVersion &&
            role != null && !string.IsNullOrEmpty(account) && PlayerController.GetPlayer()?.role == role &&
            ComboSDK.GetLoginInfo()?.comboId == account;

        public bool Owned(int hero) => Enabled && hero >= 1 && hero <= 2 && owned[hero] && session == GameClient.SessionVersion;
        public ListProduct Product(int hero) => Enabled && hero >= 1 && hero <= 2 ? products[hero] : null;
        public bool CanBuy(int hero) => Product(hero) != null && validInventory && !Owned(hero) &&
            !Busy && !Loading && (pending & hero) == 0 && Time.realtimeSinceStartup >= retryAt[hero] &&
            !StoreCheckout.Active && session == GameClient.SessionVersion;

        public void Refresh()
        {
            if (!Enabled || Busy || Loading || !Current()) return;
            Sync(true);
        }

        // 机体特权使用原桌面版的 SKU 约束。通用商城按登录环境动态加载，移动端也可使用。
        public void RefreshCatalog()
        {
            if (Busy || Loading || !Current()) { Log.W("[补给] 当前登录或商店状态不允许刷新"); return; }
            Log.I("[补给] 同步在售商品与背包");
            Sync(true);
        }

        void PopulateCatalog(ListProduct[] list)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var duplicate = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in list)
                if (p != null && !seen.Add(p.productId)) duplicate.Add(p.productId);
            foreach (var p in list)
            {
                if (!p.OfferedHere() || duplicate.Contains(p.productId)) continue;
                int h = MechOffer(p.productId);
                if (h > 0 && products[h] == null) continue;
                catalog.Add(p);
                int before = PlayerPrefs.GetInt(supplyKey+"."+p.productId,-1);
                if (before >= 0) awaiting[p.productId] = before;
            }
            catalog.Sort((a,b) => a.price != b.price ? a.price.CompareTo(b.price) :
                string.CompareOrdinal(a.productId,b.productId));
            catalogReady = true;
            int limited = catalog.FindAll(p => p.Limited()).Count;
            Log.I($"[补给] 已同步商品 共 {list.Length} 项，当前可展示 {catalog.Count} 项，常规 {catalog.Count-limited} 项，限购 {limited} 项，重复 ID {duplicate.Count} 项");
        }

        void Sync(bool catalog)
        {
            int ticket = ++revision;
            outstanding = catalog ? 2 : 1;
            deadline = Time.realtimeSinceStartup + 25f;
            validInventory = delivered = false;
            if (catalog)
            {
                Status = "正在同步商品和背包";
                catalogReady = false;
                this.catalog.Clear();
                Array.Clear(products, 0, products.Length);
                GameClient.GetListProduct(list =>
                {
                    if (ticket != revision || !Current()) return;
                    for (int h = 1; Enabled && h <= 2; h++)
                    {
                        var matches = Array.FindAll(list, p => p?.productId == ids[h]);
                        if (matches.Length == 1 && Matches(matches[0], h)) products[h] = matches[0];
                        else Log.W("[机体] 商品缺失、重复或配置不符 " + ids[h]);
                    }
                    PopulateCatalog(list);
                    Synced();
                }, () => { if (ticket == revision && Current()) Synced(); });
            }
            GameClient.GetPlayerItems(items =>
            {
                if (ticket != revision || !Current()) return;
                inventory.Clear();
                foreach (var item in items)
                    if (!string.IsNullOrEmpty(item?.itemId)) inventory[item.itemId] = item.itemCount;
                validInventory = true;
                for (int h = 1; Enabled && h <= 2; h++)
                    owned[h] = Purchased(ids[h]);
                int arrived = pending & ((owned[1] ? 1 : 0) | (owned[2] ? 2 : 0));
                if (arrived != 0)
                {
                    delivered = true;
                    SetPending(pending & ~arrived);
                    Status = "已到账，机体已解锁";
                    Log.I("[机体] 服务端背包已确认到账");
                }
                Synced();
            }, () => { if (ticket == revision && Current()) Synced(); });
        }

        bool Matches(ListProduct product, int h) => product != null && product.productId == ids[h] &&
            product.productName == names[h] && product.currency == "CNY" && product.price == 600 && product.iapAvailable;

        void Synced()
        {
            if (--outstanding > 0) return;
            bool supplyDelivered = false;
            // 背包与商品请求可能乱序返回，等两边都结束后再核对各商品原有余额。
            if (validInventory && awaiting.Count > 0)
            {
                foreach (var item in inventory)
                {
                    if (!awaiting.TryGetValue(item.Key, out var before) || item.Value <= before) continue;
                    supplyDelivered = true;
                    MarkSupply(item.Key,-1);
                    Log.I("[补给] 服务端背包余额已增加");
                }
            }
            if (delivered || supplyDelivered) RequestUpdateCoinEvent.Invoke(new RequestUpdateCoinEvent());
            if (pending != 0 || awaiting.Count > 0)
            {
                Status = (awaiting.Count > 0?"部分补给":pending==1?"迅翼":pending==2?"铁甲":"机体") + "待核实，请刷新，勿重复支付";
                nextPoll = Time.realtimeSinceStartup + 3f;
            }
            else if (!validInventory) Status = "背包同步失败，请刷新";
            else if (!catalogReady) Status = "商品同步失败，请刷新";
            else if (supplyDelivered) Status = "账号背包已更新";
            else if (Enabled && (products[1] == null || products[2] == null)) Status = "部分商品不可用，请刷新";
            else Status = delivered ? "已到账，机体已解锁" : "商品和背包已同步";
        }

        // 只记待核实的请求，绝不用本地记录授权。中断重启后仍需向服务端恢复。
        // 两台机体分别使用位 1 和 2，某笔未到账不会锁住另一台。
        void SetPending(int mask)
        {
            pending = mask;
            PlayerPrefs.SetInt(pendingKey, mask);
            PlayerPrefs.Save();
        }

        void MarkSupply(string id, int balance)
        {
            if (balance < 0) awaiting.Remove(id);
            else awaiting[id] = balance;
            PlayerPrefs.SetInt(supplyKey+"."+id,balance);
            PlayerPrefs.Save();
        }

        public bool CanPurchase(ListProduct p) => p != null && catalog.Contains(p) &&
            MechOffer(p.productId) < 1 && validInventory && !Busy && !Loading && !StoreCheckout.Active &&
            !awaiting.ContainsKey(p.productId) && !disposed && session == GameClient.SessionVersion &&
            (!p.Limited() || (!Purchased(p.productId) && (!cooldowns.TryGetValue(p.productId,out var until) ||
                Time.realtimeSinceStartup >= until)));

        public void BuySupply(ListProduct p)
        {
            if (!CanPurchase(p) || !p.OfferedHere() || !Current())
            {
                Log.W("[补给] 商品或登录状态已变化，取消购买");
                return;
            }
            Checkout(p,0);
        }

        public void Buy(int hero)
        {
            if (!CanBuy(hero) || !Matches(Product(hero), hero) || !Current())
            {
                Log.W("[机体] 未满足购买条件");
                return;
            }
            Checkout(Product(hero),hero);
        }

        void Checkout(ListProduct p,int hero)
        {
            bool mech = hero > 0;
            string id = p.productId;
            double amount = p.price;
            Busy = true;
            Log.I($"[商店] 已确认购买 {id} 数量 1 金额 {amount} 分");
            Status = "正在创建订单";
            StoreCheckout.Start(id, 1, p.productName, false, (_, result) =>
            {
                Busy = Presenting = false;
                if (!Current()) { Dispose(); return; }
                if (!result.IsSuccess && result.Error != null && result.Error.Code != ErrorCode.Pending)
                {
                    if (mech) SetPending(pending & ~hero);
                    else MarkSupply(id,-1);
                    Status = result.Error.Code == ErrorCode.UserCancelled ?
                        (p.Limited() ? "已取消支付，限购商品稍后可重试" : "已取消支付") : "支付失败，请稍后重试";
                    return;
                }
                polls = 5;
                Status = "等待背包确认到账";
                Sync(false);
            }, reason =>
            {
                Busy = Presenting = false;
                if (!Current()) { Dispose(); return; }
                Status = reason;
                validInventory = false;
                if (mech ? (pending & hero) != 0 : awaiting.ContainsKey(id))
                {
                    polls = 5;
                    nextPoll = Time.realtimeSinceStartup;
                }
            }, token =>
            {
                if (!Busy || !Current()) return false;
                // 服务端从创建限购单起一分钟内拒绝同一商品的重复订单。
                if (mech) retryAt[hero] = Time.realtimeSinceStartup + 60f;
                else if (p.Limited()) cooldowns[id] = Time.realtimeSinceStartup + 60f;
                // 订单只做一致性检查，实际验单由 SDK 和服务端负责。
                // Demo 所用的 Go SDK 订单载荷包含 sub、aud、amount、currency，旧版没有 product_id。
                var info = JWTParser.Parse<JWTProductInfo>(token);
                if (info == null || info.sub != account || info.aud != ComboSDK.GetGameId() || info.amount != amount ||
                    info.currency != "CNY" || (!string.IsNullOrEmpty(info.productId) && info.productId != id))
                    return false;
                if (mech) SetPending(pending | hero);
                else MarkSupply(id,Math.Max(0,Balance(id)));
                Presenting = true;
                Status = "请在支付页完成操作";
                return true;
            });
        }

        public void Tick()
        {
            StoreCheckout.Tick();
            if (disposed) return;
            if (session != GameClient.SessionVersion) { Dispose(); return; }
            if (Loading && Time.realtimeSinceStartup >= deadline)
            {
                revision++;
                outstanding = 0;
                Busy = Presenting = false;
                validInventory = false;
                Status = "请求超时，请刷新核实";
                Log.W("[机体] 等待请求超时");
            }
            if ((pending != 0 || awaiting.Count > 0) && !Busy && !Loading && polls > 0 && Time.realtimeSinceStartup >= nextPoll && Current())
            {
                polls--;
                Sync(false);
            }
        }

        public void Dispose()
        {
            disposed = true;
            Enabled = Busy = Presenting = false;
            outstanding = 0;
            revision++;
        }
    }
}
