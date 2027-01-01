using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {




        private static void SyncSecurityCabinet()
        {
            RouteNode node = NowNode;
            if (_route == null || _battle == null || node == null || node.Id != GateTrip.SecurityRoomOf(_route) || !GateTrip.On(_route)) return;
            int i = UpperSecurity.BoxIndex(_route);
            if (i < 0 || node.Boxes == null || i >= node.Boxes.Count || LootWindow.IsOpen) return;
            bool empty = node.Boxes[i].Count == 0;
            _battle.SetEmptied(i, empty);
            ProbeLog.Line("[安保室] #" + node.Id + " 安保柜（箱子" + i + "）" + (empty ? "是空的" : "里面有门禁卡"));
        }

        internal static Route RouteNow { get { return _route; } }





        private static void SecurityToast()
        {
            int s = UpperSecurity.CardState(_route);
            if (s == 0) Notify(Loc.T("nightrun.security.toast_sealed"), false);
            else if (s == 1) Notify(Loc.T("nightrun.security.toast_need_pass", Loc.T("nightrun.gate." + GateTrip.CaptainOf(_route))), true);
        }

        private static void SecurityEntered()
        {
            RouteNode node = NowNode;
            if (_route == null || !GateTrip.On(_route) || node == null || node.Id != GateTrip.SecurityRoomOf(_route)) return;
            SecurityToast();
        }


        private static string GatePrizeKey { get { return Sites.Find(_route != null && _route.SiteId != null ? _route.SiteId : UpperRules.Site).Boss.PrizeKey; } }


        private static void PlanPrizeBox(RouteNode cn, int gate)
        {
            if (_route != null && cn != null && cn.Cover == null) Loots.CoverGoods(cn, Placements.Mix(_route.Seed, 0x434F564552UL));
            if (_route == null || cn == null || cn.Layout == null || cn.Layout.GateCaptain == null || cn.Boxes != null) return;
            Cfg.OwnPrizes = ModSettings.OwnPrizes;
            ulong x = Placements.Mix(_route.Seed, 0x5052495A45424F58UL);
            string itemId = Cfg.OwnPrizes ? Abilities.GatePrizeFor(gate) : Abilities.PrizeFor(Cfg, _route.SiteId, PrizeDifficulty, x >> 32);
            bool given = ModHelper.GetModDataInt(NightRunMod.Id, GatePrizeKey, 0) > 0;
            int pct = given ? Cfg.BossPrizeRepeatPct : 100;
            int roll = (int)(x % 100UL);
            if (NightRunMod.Dev && DevPrizeRoll >= 0) { roll = Math.Min(99, DevPrizeRoll); DevPrizeRoll = -1; }
            List<BoxItem> box = Loots.GateBox(gate, itemId, pct, roll, x);
            cn.Boxes = new List<List<BoxItem>> { box };
            ProbeLog.Line("[头奖箱] 出口 " + gate + "：" + (given ? "给过第一件" : "第一次") + "，概率 " + pct + "%，掷数 " + roll + " → " + string.Join("、", box.ConvertAll(b => b.Id).ToArray()));
        }


        private static void NotePrizeBoxOpened(Container c, List<BoxItem> left)
        {
            if (_battle == null || !_battle.CaptainCardRoom || c == null || c.Remains || left == null) return;
            BoxItem prize = left.Find(b => b.Tier == (int)LootTier.Jackpot);
            if (prize == null) return;

            ProbeLog.Try("头奖消息", () => ModApi.BossPrize(NowNode, _route.SiteId ?? UpperRules.Site, GateTrip.CaptainOf(_route), prize.Id));
            if (ModHelper.GetModDataInt(NightRunMod.Id, GatePrizeKey, 0) > 0) return;
            if (_devRoute) { ProbeLog.Line("[头奖箱] 开发拼的路线，不写 " + GatePrizeKey); return; }
            ModHelper.SetModDataInt(NightRunMod.Id, GatePrizeKey, 1);
            ProbeLog.Line("[头奖箱] 刷开了，里面是头奖，存档键 " + GatePrizeKey + " 写 1");
        }

    }
}
