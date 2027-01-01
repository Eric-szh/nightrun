using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{






    internal static class Counter
    {

        private sealed class Stand { internal readonly List<GameItem> Goods = new List<GameItem>(); internal int? Money; }

        private const string RateTag = "nightrun_counter_rate";
        private static readonly Dictionary<string, Stand> _stands = new Dictionary<string, Stand>();

        private static readonly List<GameItem> _mine = new List<GameItem>();
        private static CounterDef _def;
        private static Action<int> _done;
        private static StoreClient _client;
        private static Stand _stand;
        private static CounterView _view;
        private static Action _books;
        private static bool _closing;

        internal static bool IsOpen { get { return _def != null; } }

        internal static CounterDef Asking { get { return _def != null && !_def.Trade ? _def : null; } }



        internal static void Open(CounterDef def, Action<int> done)
        {
            _def = def; _done = done;
            try
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                PlayerStore ps = PlayerStore.Instance;
                _books = Snapshot(def);
                _view = CounterView.Build(def);
                BagDock.Hold("counter", true);
                MapUIManager.Instance.TransferBackInvToCounter();
                _client = Client(def);
                ps.currentClientInstance = StoreClientInstance.CreateClientInstance(_client);
                ps.isClientArrived = true;
                _client.isIntroduced = true;
                e.frontInvWindow.Show();
                e.backInvWindow.Show();
                NightRunMod.PlaceCounters(_view.HisAt, _view.MyAt);
                Lay(def);
                _client.StartMainDialogue();
                NegociationUIManager.Instance.OpenUI();
                _view.Settle();
                ProbeLog.Line("[柜台] 开：" + def.Source + (def.Trade ? " 买卖 " + def.Name : " 交东西") + "，他摆了 " + _stand.Goods.Count + " 件，他有 " + (_stand.Money.HasValue ? _stand.Money.Value + " 块" : "不限的钱"));
            }
            catch (Exception ex)
            {

                ProbeLog.Line("!! [柜台] " + def.Source + " 的柜台开不起来：" + ex);
                _done = null;
                Close("开到一半出错");
            }
        }


        private static void Lay(CounterDef def)
        {
            string key = def.Source + ":" + def.Name;
            if (def.Name == null || !_stands.TryGetValue(key, out _stand))
            {
                _stand = new Stand { Money = def.Budget };
                if (def.Name != null) _stands[key] = _stand;
                for (int i = 0; i < def.Goods.Count; i++) _stand.Goods.AddRange(RunSession.CounterGoods(def.Goods[i], key + "#" + i));
            }
            if (_stand.Money.HasValue) _client.SetClientBudget(_stand.Money.Value);
            foreach (GameItem it in _stand.Goods.ToList())
                if (PlayerStore.Instance.TryAddDirectSellingItemToTable(it, false, false, true, 0)) RunSession.AsideMark(it);
                else { _stand.Goods.Remove(it); ProbeLog.Line("!! [柜台] 他的 " + it.identifier + " 摆不下，不摆了"); }
        }

        private static StoreClient Client(CounterDef def)
        {
            string who = def.Who != null ? ModText.Of(def.Source, def.Who) : "";
            var c = new StoreClient
            {
                identifier = "nightrun_counter", displayName = who, clientFaction = Faction(def.Faction),
                clientIntent = def.Trade ? StoreClient.ClientIntent.SELLNBUY : StoreClient.ClientIntent.BARTER,
                isBargainAvailable = false, acceptRetailMarkup = false, dismissable = false, arrestable = false, AcceptingContrabandOverride = true,
                isNoContributeToEvidence = !def.Records("crime"), CanReturn = def.Records("return"), CanReturnAsBuyer = def.Records("return"),
            };
            if (!def.Records("rep")) { c.sellTradeRepMultiplierOverride = 0; c.buyTradeRepMultiplierOverride = 0; }
            c.willAcceptItem = it => def.Accepts(x => IsA(it, x)) && !TooHot(def, it);
            c.onItemAddedToCounters = Placed;
            c.onItemRemovedToCounters = Taken;
            if (def.Trade) c.onItemAddedToWeighted = Priced;
            c.onItemSold = (it, cost) => Drugs.Later(() => Bought(it));
            Dialogue d = c.mainDialogue;
            for (int i = 0; i < def.Lines.Length; i++) (i == 0 ? d : d = d.NextDialogue()).SetText(who, ModText.Of(def.Source, def.Lines[i]));
            if (!def.Trade)
            {
                string fine = Loc.T("nightrun.counter.fine");
                c.acceptDealDialogue = new Dialogue().SetText(who, fine);
                c.SetBarterOffer(new BarterOffer
                {
                    ownerClient = c, barterTextBody = "", onInstance = () => { },
                    getBarterResult = () => { string no = Refusal(def); return new BarterResult { isAccepted = no == null, response = no ?? fine }; },
                });
            }
            c.CompleteClientCreation(true);
            return c;
        }

        private static string Faction(string id) { return id == null ? "NONE" : Aftermath.FactionConst(id); }


        private static bool IsA(GameItem it, string word) { return it.identifier == word || GameBridge.MaterialId(it) == word || it.IsGameItemType(word) || it.IsTag(word); }


        internal static int UnitsFor(GameItem it, string word) { return IsA(it, word) ? GameBridge.UnitsAs(it, it.identifier == word ? word : GameBridge.MaterialId(it)) : 0; }


        private static bool TooHot(CounterDef def, GameItem it)
        {
            return GeneralHelper.IsItemOwned(it) && def.Stolen != StolenRule.Any && (RunSession.StolenHere(it) || def.Stolen == StolenRule.None && StolenHelper.IsStolenItem(it));
        }


        internal static int GoodsWorth { get { return _stand.Goods.Sum(x => (int)GameBridge.ShownValue(x)); } }




        private static string Refusal(CounterDef def)
        {
            var l = new List<CounterPiece>();
            foreach (GameItem it in EmporiumEntry.Instance.backInvinvElement.childItems)
            {
                GameItem x = it;
                if (TooHot(def, x)) return def.StolenLine != null && RunSession.StolenHere(x) ? ModText.Of(def.Source, def.StolenLine) : Loc.T("nightrun.counter.stolen");

                string id = def.Wants.Exists(w => w.Item == x.identifier) ? x.identifier : GameBridge.MaterialId(x);
                l.Add(new CounterPiece
                {
                    Id = id, Is = w => IsA(x, w), Count = GameBridge.UnitsAs(x, id), Worth = (int)GameBridge.ShownValue(x),
                    Holds = GameBridge.Kids(x, "柜台：里面有没有东西").Exists(GameBridge.InContainerGrid),
                });
            }
            CounterVerdict v = def.Judge(l, GoodsWorth);
            return v == CounterVerdict.Fine ? null : Loc.T("nightrun.counter." + v.ToString().ToLowerInvariant());
        }



        private static void Placed(GameItem it)
        {
            if (_closing || !GeneralHelper.IsItemOwned(it)) return;
            if (!_mine.Contains(it)) { _mine.Add(it); RunSession.AsideTook(it); }
        }


        private static void Priced(GameItem it)
        {
            bool mine = GeneralHelper.IsItemOwned(it);
            Rate(it, mine ? _def.BuyPct : _def.SellPct, mine ? "nightrun.counter.my_price" : "nightrun.counter.his_price");
        }


        private static void Taken(GameItem it)
        {
            if (_closing) return;
            Drugs.Later(() => { if (IsOpen && _mine.Contains(it) && GeneralHelper.IsItemOwned(it) && !OnCounter(it)) Back(it); });
        }


        private static void Bought(GameItem it)
        {
            if (IsOpen)
            {
                _stand.Goods.Remove(it);
                if (_def.Trade && GeneralHelper.IsItemOwned(it) && OnCounter(it)) { it.RemoveFeatureByCategory(RateTag); Priced(it); }
            }
            RunSession.CounterGot(it);
        }

        private static void Back(GameItem it) { _mine.Remove(it); RunSession.AsideGaveBack(it); }

        private static bool OnCounter(GameItem it)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return it.parentInventory == (GameInventory)e.frontInvinvElement || it.parentInventory == (GameInventory)e.backInvinvElement;
        }


        private static void Rate(GameItem it, int pct, string key)
        {
            if (pct == 100) return;
            var f = new ItemFeature(ItemFeature.FeatureType.ClientTemporary) { valueStage = ItemFeature.ValueStage.Final, isFeatureMatch = true };
            f.identifier = f.category = RateTag;
            string word = Loc.T(key, _client.displayName);
            it.AddItemFeature(f.SetPublicDisplay(word).SetActualDisplay(word).SetPreExposedValueMod(pct - 100, true));
        }




        private static bool Delivered { get { return !_def.Trade && _client.isBusinessComplete; } }


        internal static void Tick()
        {
            if (!IsOpen || !PlayerStore.HasInstance) return;
            _view.Tick();
            if (Delivered) Finish("交成了");
        }


        internal static void Leave() { Finish("玩家离开了"); }


        internal static void Esc()
        {
            if (BagDock.EscCollapse("Esc")) return;
            BattleView.MarkEscAte();
            Leave();
        }

        private static void Finish(string why)
        {
            Action<int> done = _def.Trade || Delivered ? _done : null;
            Close(why);
            if (done != null) ProbeLog.Try("柜台办完", () => done(0));
            AskQueue.Next();
        }


        internal static void Close(string why)
        {
            if (!IsOpen) return;
            _closing = true;
            var said = new List<string>();
            EmporiumEntry e = EmporiumEntry.Instance;
            GameGridInventory[] both = { e.frontInvinvElement, e.backInvinvElement };
            ProbeLog.Try("收摊：关价签", () => NegociationUIManager.Instance.CloseUI());
            ProbeLog.Try("收摊：停话", () => { DialogUIManager.Instance.EndConversation(); DialogUIManager.Instance.ClearPausedConversation(); });
            if (_stand != null && _stand.Money.HasValue) _stand.Money = _client.GetBudget();
            var over = new List<GameItem>();
            foreach (GameGridInventory inv in both)
                foreach (GameItem it in inv.childItems.ToList())
                    ProbeLog.Try("收摊：" + it.identifier, () =>
                    {
                        it.CloseContentWindow(true);
                        if (GeneralHelper.IsItemOwned(it))
                        {
                            if (!Home(it, inv)) { inv.Expel(it); over.Add(it); }
                            else said.Add(it.identifier);
                        }
                        else if (_def.Name != null) { inv.Expel(it); if (!_stand.Goods.Contains(it)) _stand.Goods.Add(it); }
                    });
            PlayerStore.Instance.currentClientInstance = null;
            foreach (GameItem it in _mine) if (!GeneralHelper.IsItemOwned(it)) RunSession.AsideGone(it);
            ProbeLog.Try("收摊：清他的货", () => { e.ClearFrontInv(); e.ClearBackInv(true); });
            ProbeLog.Try("收摊：店里的放回后台柜台", () => MapUIManager.Instance.TransferCounterToBackInv());

            foreach (GameItem it in over) { GraphUtils.EmporiumTryAdd(e.backInvWindow, it); said.Add(it.identifier + "（放不下，送回店里）"); }
            foreach (GameItem it in _mine) if (GeneralHelper.IsItemOwned(it)) RunSession.AsideGaveBack(it);
            _mine.Clear();
            if (_stand != null) foreach (GameItem it in _stand.Goods.ToList()) if (GeneralHelper.IsItemOwned(it)) Bought(it);
            ProbeLog.Try("收摊：顾客", () => { MapUIManager.Instance.DeactivateClientOutsideStore(); PlayerStore.Instance.currentNegociatedItem = null; });
            e.frontInvWindow.Hide();
            e.backInvWindow.Hide();
            NightRunMod.PlaceCounters(null, null);
            if (_books != null) ProbeLog.Try("收摊：账改回去", _books);
            if (_view != null) ProbeLog.Try("收摊：价签、气泡回原位", _view.GiveBack);
            Clear();
            BagDock.Hold("counter", false);
            ProbeLog.Line("[柜台] 收摊（" + why + "）：放回 " + said.Count + " 件 " + string.Join("、", said.ToArray()));
        }


        private static bool Home(GameItem it, GameInventory from)
        {
            if (!GameBridge.BackpackRefuses(it) && GameBridge.PutOnBody(it, rest => rest <= 0 && it.parentInventory != from) != BodySpot.None) return true;
            return GraphUtils.TryAcceptAll(EmporiumEntry.Instance.afterhourInventory, it, -1) <= 0 && it.parentInventory != from;
        }


        internal static void EndTrip(string why)
        {
            Close(why);
            foreach (Stand s in _stands.Values) foreach (GameItem it in s.Goods) ProbeLog.Try("收摊：销毁没卖掉的", it.Destroy);
            _stands.Clear();
        }


        internal static void Forget()
        {
            _stands.Clear();
            if (!IsOpen) return;
            Clear();
            NightRunMod.CounterSpots(null, null);
        }

        private static void Clear()
        {
            CounterView view = _view;
            _view = null; _def = null; _done = null; _client = null; _stand = null; _books = null; _closing = false;
            _mine.Clear();
            if (PlayerStore.HasInstance)
            {
                PlayerStore ps = PlayerStore.Instance;
                ps.currentClientInstance = null; ps.currentNegociatedItem = null; ps.isClientArrived = false;
            }
            if (view != null) view.Drop();
        }




        private static Action Snapshot(CounterDef def)
        {
            PlayerStore ps = PlayerStore.Instance;
            Action back = () => { };
            if (!def.Records("favor")) { int favor = ps.wildFavor; back += () => ps.wildFavor = favor; }
            if (!def.Records("return")) { int n = ps.soldItemsTracker.Count; back += () => { if (ps.soldItemsTracker.Count > n) ps.soldItemsTracker.RemoveRange(n, ps.soldItemsTracker.Count - n); }; }
            if (!def.Records("rep"))
                foreach (StoreReputation r in ps.storeReputations)
                {
                    StoreReputation x = r;
                    double was = r.GetReputationExact();
                    back += () => { double d = was - x.GetReputationExact(); if (d != 0) x.ModReputationRaw(d); };
                }
            if (!def.Records("crime"))
            {

                SecData s = ps.secData;
                int dirty = s.dirtyWaterTracker, water = s.mislabeledWaterTracker, ammo = s.badAmmoTracker, legal = s.badAmmoTrackerLegal;
                bool stolen = ps.soldStolenOrContrabandThisRun;
                back += () =>
                {
                    s.dirtyWaterTracker = dirty; s.mislabeledWaterTracker = water; s.badAmmoTracker = ammo; s.badAmmoTrackerLegal = legal;
                    ps.soldStolenOrContrabandThisRun = stolen;
                };
            }
            if (!def.Records("stats"))
            {
                RunStats t = RunStats.Current;
                int machines = ps.machineryBoughtCount, a = t.totalSales, b = t.itemsSold, c = t.salesToday, spent = t.stockSpent, fb = t.bestFlipBought, fs = t.bestFlipSold, fd = t.bestFlipDay, sv = t.biggestSaleValue, sd = t.biggestSaleDay;
                string fi = t.bestFlipItem, si = t.biggestSaleItem, sc = t.biggestSaleClient;
                back += () =>
                {
                    ps.machineryBoughtCount = machines;
                    t.totalSales = a; t.itemsSold = b; t.salesToday = c; t.stockSpent = spent;
                    t.bestFlipItem = fi; t.bestFlipBought = fb; t.bestFlipSold = fs; t.bestFlipDay = fd;
                    t.biggestSaleItem = si; t.biggestSaleClient = sc; t.biggestSaleValue = sv; t.biggestSaleDay = sd;
                };
            }
            return back;
        }
    }
}
