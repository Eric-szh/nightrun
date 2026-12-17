using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        internal const string UpperClearedKey = "nightrun.boss_cleared_upper";





        private static void SyncSecurityCabinet()
        {
            if (_route == null || _battle == null || _node == null || _node.Id != _route.SecurityRoom || !_route.GateRun) return;
            int i = UpperSecurity.BoxIndex(_route);
            if (i < 0 || _node.Boxes == null || i >= _node.Boxes.Count || LootWindow.IsOpen) return;
            bool empty = _node.Boxes[i].Count == 0;
            _battle.SetEmptied(i, empty);
            ProbeLog.Line("[安保室] #" + _node.Id + " 安保柜（箱子" + i + "）" + (empty ? "是空的" : "里面有门禁卡"));
        }

        internal static Route RouteNow { get { return _route; } }





        private static void SecurityToast()
        {
            int s = UpperSecurity.CardState(_route);
            if (s == 0) Notify(Loc.T("nightrun.security.toast_sealed"), false);
            else if (s == 1) Notify(Loc.T("nightrun.security.toast_need_pass", Loc.T("nightrun.gate." + _route.CaptainGate)), true);
        }

        private static void SecurityEntered()
        {
            if (_route == null || !_route.GateRun || _node == null || _node.Id != _route.SecurityRoom) return;
            SecurityToast();
        }


        private static void PlanPrizeBox(RouteNode cn, int gate)
        {
            if (_route == null || cn == null || cn.Layout == null || cn.Layout.GateCaptain == null || cn.Boxes != null) return;
            Cfg.OwnPrizes = ModSettings.OwnPrizes;
            ulong x = Placements.Mix(_route.Seed, 0x5052495A45424F58UL);
            string itemId = Cfg.OwnPrizes ? Abilities.GatePrizeFor(gate) : Abilities.PrizeFor(Cfg, Sites.UpperId, PrizeDifficulty, x >> 32);
            bool given = ModHelper.GetModDataInt(NightRunMod.Id, PrizeUpperKey, 0) > 0;
            int pct = given ? Cfg.BossPrizeRepeatPct : 100;
            int roll = (int)(x % 100UL);
            if (NightRunMod.Dev && DevPrizeRoll >= 0) { roll = Math.Min(99, DevPrizeRoll); DevPrizeRoll = -1; }
            BoxItem item = UpperSecurity.PrizeItem(gate, itemId, pct, roll, new Rng(x ^ 0x9E3779B97F4A7C15UL));
            var box = new List<BoxItem> { item };
            bool won = item.Id == itemId;
            if (won && (int)((x >> 8) % 100UL) < Cfg.BossVestPct) box.Add(new BoxItem { Id = ArmorDefs.Vest, Tier = 0 });
            cn.Boxes = new List<List<BoxItem>> { box };
            ProbeLog.Line("[头奖箱] 出口 " + gate + "：" + (given ? "给过第一件" : "第一次") + "，概率 " + pct + "%，掷数 " + roll + " → " + string.Join("、", box.ConvertAll(b => b.Id).ToArray()));
        }


        private static void NotePrizeBoxOpened(Container c, List<BoxItem> left)
        {
            if (_battle == null || !_battle.CaptainCardRoom || c == null || c.Remains || left == null) return;
            if (!left.Exists(b => b.Tier == (int)LootTier.Jackpot)) return;
            if (ModHelper.GetModDataInt(NightRunMod.Id, PrizeUpperKey, 0) > 0) return;
            if (_devRoute) { ProbeLog.Line("[头奖箱] 开发拼的路线，不写 " + PrizeUpperKey); return; }
            ModHelper.SetModDataInt(NightRunMod.Id, PrizeUpperKey, 1);
            ProbeLog.Line("[头奖箱] 刷开了，里面是头奖，存档键 " + PrizeUpperKey + " 写 1");
        }


        private static void NoteUpperCleared(Battle b)
        {
            if (b == null || !b.CaptainCardRoom || !b.BossCleared || _devRoute) return;
            if (ModHelper.GetModDataInt(NightRunMod.Id, UpperClearedKey, 0) > 0) return;
            ModHelper.SetModDataInt(NightRunMod.Id, UpperClearedKey, 1);
            ProbeLog.Line("[难关] 闸门队长倒下，存档键 " + UpperClearedKey + " 写 1");
        }


        private static void CollectGatePasses()
        {
            var found = new HashSet<GameItem>();
            foreach (GameItem it in _loot) if (it != null && it.identifier == KeyCards.PassId) found.Add(it);
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (owned != null) foreach (GameItem it in owned) if (it != null && it.identifier == KeyCards.PassId) found.Add(it);
            foreach (GameItem it in GroundStashedAll()) if (it != null && it.identifier == KeyCards.PassId) found.Add(it);
            foreach (GameItem it in found)
            {
                _loot.Remove(it);
                ForgetStashedLoot(it);
                it.Destroy();
            }
            if (found.Count > 0) ProbeLog.Line("[安保室] 一趟结束，收走门禁卡 " + found.Count + " 张");
        }
    }
}
