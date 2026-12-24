using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class RunSession
    {

        private static RouteNode NowNode { get { return _rooms.Now != null ? _rooms.Now.Node : null; } }


        private static RouteNode OldNode { get { return _rooms.Old != null ? _rooms.Old.Node : null; } }


        private static void Step(string s) { if (ProbeLog.FlushEach) ProbeLog.Line("[步] " + s); }


        private static bool _luckEnded;










        private static string OnBartered(int unitId)
        {
            string[] goods = LootGone.Keep(Tonight.BarterGoods);
            BattleView.BarterHeld = false;
            if (goods.Length == 0) { ProbeLog.Line("!! [今晚] 换吃喝的人给的东西游戏里一样都没有"); return null; }
            string want = goods[_rng.Next(goods.Length)];
            int lost;
            List<GameItem> got = DevBarterGroundFull ? new List<GameItem>() : GameBridge.SpawnLootIds(new List<string> { want }, "nightrun.barter", out lost);
            if (got.Count > 0)
            {
                ProbeLog.Line("[今晚] #" + unitId + " 收了吃喝，换给你 " + want + "（已放到地面）");
                Made(got);
                _loot.Take(got);
                ProbeLog.Try("登记换来的物品", () => BookIn(got, BookRules.Bartered));
                DevLastBarter = want;
                return got[0].name;
            }
            GameItem held = GameBridge.SpawnById(want);
            if (held == null)
            {
                ProbeLog.Line("!! [今晚] #" + unitId + " 收了吃喝，换给你的 " + want + " 地面放不下，另生成也生成不了");
                return null;
            }
            Made(held);
            _barterHeld.Add(held);
            BattleView.BarterHeld = true;
            DevLastBarter = want;
            ProbeLog.Line("[今晚] #" + unitId + " 收了吃喝，换给你 " + want + "（地面已满" + (DevBarterGroundFull ? "，开发强制" : "") + "，留着，离开这间房后放进缴获窗口）");
            return held.name;
        }


        private static readonly List<GameItem> _barterHeld = new List<GameItem>();


        private static void DropBarterHeld()
        {
            foreach (GameItem it in _barterHeld) if (it != null) ProbeLog.Try("销毁留着的换来的物品", it.Destroy);
            _barterHeld.Clear();
        }


        internal static string DevLastBarter;

        internal static bool DevBarterGroundFull;

        internal static int DevBarterHeldCount { get { return _barterHeld.Count; } }

        private static void OnSearched(int containerId)
        {


            RouteNode here = NowNode;
            if (here != null && here.Boxes != null) { ProbeLog.Try("打开箱子", () => OpenBox(containerId)); return; }
            OnSearchedOld(containerId);
        }

        private static void OnSearchedOld(int containerId)
        {
            bool marked = _battle != null && _battle.Containers[containerId].Marked;
            RouteNode here = NowNode;
            bool core = here != null && here.Core;
            int count = Loots.CountFor(here, marked, _rng);
            ProbeLog.Try("生成战利品", () =>
            {

                bool theft = TheftHere;

                string table = here != null && here.Goods != null ? here.Goods : null;
                SiteLootTable site = SiteLoot.For(table);
                int lost;
                List<GameItem> got;
                if (site != null)
                {
                    LootReport was = Loots.Report;
                    List<BoxItem> items = Loots.Loose(LootSource.Fallback, new LooseAsk { Node = here, Count = count, Target = marked }, _rng);
                    List<string> ids = items.ConvertAll(x => x.Id);
                    DevLastLoot = ids;
                    ProbeLog.Line("[掉落] " + table + " 抽 " + count + " 件（戒备 " + _alert + "，抢手货倍数 " + was.LuckPct + "%"
                        + (was.Guarantee && !was.SawHot && marked && core ? "，保底这一箱给一件抢手货" : "") + "）：" + string.Join("、", ids.ToArray())
                        + " → 档 " + string.Join(",", items.ConvertAll(x => x.Tier.ToString()).ToArray()));
                    got = GameBridge.SpawnLootIds(ids, table, out lost);
                }
                else got = GameBridge.SpawnLoot(_rng, count, out lost, table != null ? new[] { table } : null);
                Made(got);
                BattleView.SearchLost = lost;
                _loot.Take(got);

                ProbeLog.Try("登记搜到的物品", () => BookIn(got, BookRules.BoxTaken));
                if (!theft) return;


                foreach (GameItem item in got)
                    if (item != null) _loot.StoleLoose((long)item.GetBaseValue(), 0);
                ProbeLog.Line("[盗窃] 这一趟拿走的货累计价值 " + _loot.Stolen);

                ProbeLog.Try("打热度", () => _loot.StoleLoose(0, GameBridge.MarkStolen(got, Cfg.TheftHeatBonus)));
            });
        }





        private static void BookIn(List<GameItem> got, BookRule how)
        {
            if (_carried != null && _state != null) _carried.Book.Enter(got, how);
        }


        private static bool BookOut(GameItem item, BookRule how, string word = null) { return _carried != null && _carried.Book.Leave(item, how, word); }
    }
}
