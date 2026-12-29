using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{















    internal static class SellerAmmo
    {

        private sealed class Watch
        {
            public StoreClient Client;
            public Dialogue End;
            public string Id;
            public HashSet<GameItem> Before;
        }

        private static readonly List<Watch> _watches = new List<Watch>();


        internal static bool DevNoRolls;

        internal static bool DevAllRolls;

        internal static bool? DevPermit;

        internal static Predicate<string> DevOnly;

        internal static List<string> DevLastNew = new List<string>();
        internal static int DevLastGuaranteed, DevLastRolled, DevLastSkipped;


        public static void OnGenerateCustomer(StoreClientManager mgr)
        {
            ProbeLog.Try("卖家卖弹药", () =>
            {
                _watches.Clear();
                if (mgr == null || mgr.clientStack == null) return;
                var who = new List<string>();
                foreach (StoreClient c in mgr.clientStack)
                    if (Track(c)) who.Add(c.identifier);
                if (who.Count > 0) ProbeLog.Line("[卖家] 今天来的 " + string.Join("、", who.ToArray()) + " 会另摆长夜的货");
            });
            ProbeLog.Flush();
        }


        public static bool Track(StoreClient client)
        {
            if (client == null || !SellerStock.Handles(client.identifier)) return false;
            foreach (Watch w in _watches) if (w.Client == client) return false;
            Dialogue d = EndDialogue(client.mainDialogue);
            if (d == null)
            {
                ProbeLog.Line("[卖家] " + client.identifier + "：对话里没找到带结束回调的那一句，不加（原版改了卖家的对话？）");
                return false;
            }
            if (d.isEndActionExecuted) return false;
            _watches.Add(new Watch { Client = client, End = d, Id = client.identifier, Before = CounterItems() });
            CustomerWatcher.Start();
            return true;
        }

        internal static bool IsTracked(StoreClient client)
        {
            foreach (Watch w in _watches) if (w.Client == client) return true;
            return false;
        }


        internal static void Tick()
        {
            if (_visit != null && PlayerStore.Instance.currentClientInstance?.GetClientBlueprint() != _visit.Client) ProbeLog.Try("卖家走时记一笔", Left);
            if (_watches.Count == 0) return;
            HashSet<GameItem> now = null;
            for (int i = _watches.Count - 1; i >= 0; i--)
            {
                Watch w = _watches[i];
                if (w.End == null) { _watches.RemoveAt(i); continue; }
                if (!w.End.isEndActionExecuted)
                {
                    if (now == null) now = CounterItems();
                    w.Before = now;
                    continue;
                }
                _watches.RemoveAt(i);
                ProbeLog.Try("卖家：摆长夜的货", () => PlaceOurs(w.Id, w.Before));
                _visit = new Visit { Client = w.Client, Goods = CounterItems(), Cash = PlayerStore.Instance.playerCash, Scene = EmporiumEntry.Instance };
                ProbeLog.Flush();
            }
        }


        private sealed class Visit { public StoreClient Client; public HashSet<GameItem> Goods; public int Cash; public EmporiumEntry Scene; }
        private static Visit _visit;

        private static void Left()
        {
            Visit v = _visit;
            _visit = null;
            if (v.Scene != EmporiumEntry.Instance) return;
            var got = new List<string>();
            foreach (GameItem it in v.Goods) if (GeneralHelper.IsItemOwned(it)) got.Add(it.identifier);
            ProbeLog.Line("[卖家] " + v.Client.identifier + " 走了：他摆的 " + v.Goods.Count + " 件里归了你 " + got.Count + " 件（" + string.Join("、", got.ToArray()) + "）；现金 " + v.Cash + " → " + PlayerStore.Instance.playerCash);
            ProbeLog.Flush();
        }


        private static Dialogue EndDialogue(Dialogue d)
        {
            for (int i = 0; d != null && i < 10; i++, d = d.nextDialogue)
                if (d.endAction != null) return d;
            return null;
        }


        internal static HashSet<GameItem> CounterItems()
        {
            var set = new HashSet<GameItem>();
            GameGridInventory front = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.frontInvinvElement : null;
            if (front == null || front.childItems == null) return set;
            foreach (GameItem it in front.childItems) if (it != null) set.Add(it);
            return set;
        }


        private static void PlaceOurs(string seller, HashSet<GameItem> before)
        {
            RulesConfig cfg = RunSession.Config;
            var placed = new List<string>();
            foreach (GameItem it in CounterItems())
                if (before == null || !before.Contains(it)) placed.Add(it.identifier);
            DevLastNew = placed;
            int given = 0, rolled = 0, skipped = 0;
            foreach (SellerGive g in SellerStock.Guaranteed(seller, placed, cfg))
                for (int i = 0; i < g.Count; i++)
                    if (Put(g.Item)) given++; else skipped++;
            bool permit = DevPermit ?? PermitHelper.IsGunPermitIII();
            foreach (SellerRoll r in SellerStock.Rolls(seller, permit, cfg))
                for (int i = 0; i < r.Rolls; i++)
                {
                    if (DevOnly != null && !DevOnly(r.Item)) break;
                    bool hit = DevAllRolls || (!DevNoRolls && RNG.Roll(r.Chance));
                    if (!hit) continue;
                    if (!Put(r.Item)) { skipped++; continue; }
                    rolled++;

                    if (OwnGuns.Find(r.Item) != null)
                        foreach (SellerGive g in SellerStock.Guaranteed(seller, new[] { r.Item }, cfg))
                            for (int k = 0; k < g.Count; k++)
                                if (Put(g.Item)) given++; else skipped++;
                }
            DevLastGuaranteed = given; DevLastRolled = rolled; DevLastSkipped = skipped;
            ProbeLog.Line("[卖家] " + seller + " 原版摆了 " + placed.Count + " 件（" + string.Join("、", placed.ToArray()) + "）；三级许可 " + permit
                + "；保底摆了 " + given + " 件、独立掷中摆了 " + rolled + " 件" + (skipped > 0 ? "、柜台放不下 " + skipped + " 件" : ""));
        }

#if !NR_RELEASE
        internal static bool DevPut(string id) { return Put(id); }
#endif

        private static bool Put(string id)
        {
            PlayerStore ps = PlayerStore.Instance;
            if (ps == null) return false;
            id = GameBridge.Fallback101(id);
            if (id != OwnGuns.Mg) return ps.TryAddDirectSellingItemToTable(id, false, false, false, 0);

            GameItem gun = DirectoryMaster.Item(id, true);
            ModItems.PreloadBelt(gun);
            return gun != null && ps.TryAddDirectSellingItemToTable(gun, false, false, false, 0);
        }
    }





    internal sealed class CustomerWatcher : UnityEngine.MonoBehaviour
    {
        private static UnityEngine.GameObject _go;
        private bool _sellerFailed, _mentorFailed;

        public static void Start()
        {
            if (_go != null) return;
            _go = new UnityEngine.GameObject("nightrun_customer_watch");
            UnityEngine.Object.DontDestroyOnLoad(_go);
            _go.AddComponent<CustomerWatcher>();
        }

        private void Update()
        {
            long perf = PerfMeter.Now();
            if (!_sellerFailed)
                try { SellerAmmo.Tick(); }
                catch (Exception e) { _sellerFailed = true; ProbeLog.Line("!! 卖家卖弹药出错，停用：" + e.Message); }
            if (!_mentorFailed)
                try { Mentor.Tick(); }
                catch (Exception e) { _mentorFailed = true; ProbeLog.Line("!! 导师对话出错，停用：" + e.Message); }
            PerfMeter.Add("盯顾客对话", perf);
        }
    }
}
