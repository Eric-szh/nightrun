#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {
        private static int _ltLines;

        internal static void DevLootTraceStart(string suite) { _ltLines = 0; LtLine("组|" + suite); }
        internal static void DevLootTraceEnd() { ProbeLog.Line("[出发记录] 完|" + _ltLines); }
        internal static void DevLootTraceTrip(string id) { LtLine("趟|" + id); }

        private static void LtLine(string s)
        {
            _ltLines++;
            ProbeLog.Line("[出发记录] " + s);
        }


        internal static void DevLootTraceRng(string where)
        {
            LtLine("数|" + where + "|" + (_rng != null ? _rng.State.ToString("x16") : "-") + "|" + (_route != null ? RouteNet.AmbushRng(_route).State.ToString("x16") : "-"));
        }


        internal static void DevLootTraceRoute(string where)
        {
            if (_route == null) { LtLine("线|" + where + "|没有路线"); return; }
            LtLine("线|" + where + "|" + _route.SiteId + "|" + _route.MapId + "|戒备 " + _alert + "|挑战 " + Challenge.Encode(_route.Challenge) + "|上限 " + _route.ChallengeCap);
            foreach (string box in LootPlan.BoxText(_route).Split(';')) LtLine("箱|" + where + "|" + box);
            foreach (RouteNode n in _route.Nodes)
                if (n.NoBoxes != null) LtLine("不摆|" + where + "|" + n.Id + "|" + string.Join(",", Array.ConvertAll(n.NoBoxes, i => i.ToString())));
            LootReport p = Loots.Report;
            LtLine("清空|" + where + "|厄运 " + string.Join(",", p.UnluckyBoxes.ToArray()) + "|今晚 " + string.Join(",", p.TonightBoxes.ToArray()));
            DevLootTraceLuck(where);
        }

        internal static void DevLootTraceLuck(string where)
        {
            LootReport t = Loots.Report;
            LtLine("账|" + where + "|保底 " + t.Guarantee + "|给过 " + t.GuaranteeUsed + "|见过 " + t.SawHot + "|头彩 " + t.Jackpots + "|搜过 " + t.Searched
                + "|倍数 " + t.LuckPct + "|运气 " + t.PlayerLuck + "|货值 " + t.ValuePct + "|件数 " + t.CountPct);
        }


        internal static void DevLootTraceRoom(string where, RouteNode n)
        {
            if (n == null || n.Boxes == null) { LtLine("房|" + where + "|没有箱子"); return; }
            for (int i = 0; i < n.Boxes.Count; i++)
                LtLine("房|" + where + "|" + i + "|" + string.Join(",", n.Boxes[i].ConvertAll(x => x.Id + "*" + x.Units + "*" + x.Tier + "*" + (x.Filler ? 1 : 0) + "*" + x.Condition + "*" + x.Purity).ToArray()));
        }

        internal static void DevLootTraceItems(string where, IEnumerable<GameItem> items)
        {
            var l = new List<string>();
            foreach (GameItem it in items) if (it != null) l.Add(it.identifier);
            LtLine("件|" + where + "|" + string.Join(",", l.ToArray()));
        }


        internal static void DevScoutFixed(LocationCard card, ulong seed)
        {
            ModHelper.SetModData(NightRunMod.Id, ScoutSeedKey(card), Scouting.SeedText(seed));
            ModHelper.SetModData(NightRunMod.Id, ScoutBoxesKey(card), "");
            _previewKey = null;
            SetScouted(card, true);
        }

        internal static void DevLootTraceStored(LocationCard card) { LtLine("踩点串|" + ModHelper.GetModData(NightRunMod.Id, ScoutBoxesKey(card), "")); }
    }
}
#endif
