#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static class DevScenario
    {

        public static void Snapshot(string when)
        {
            ProbeLog.Try("记状态", () =>
            {
                PlayerStore store = PlayerStore.Instance;
                string cash = store != null ? store.GetCash().ToString() : "?";
                string wound = store != null && store.healthData != null
                    ? store.healthData.woundState + (store.healthData.isWoundStable ? "（已稳定）" : "（未稳定）") + (store.healthData.isWoundedFresh ? "（今晚新伤）" : "")
                    : "?";
                var reps = new List<string>();
                foreach (string f in new[] { Factions.Lower, Factions.Upper, Factions.Security, Factions.BlackMarket, Factions.Revolution })
                {
                    string c = f == Factions.Lower ? StoreReputation.FACTION_LOWER_LEVEL : f == Factions.Upper ? StoreReputation.FACTION_UPPER_LEVEL
                             : f == Factions.Security ? StoreReputation.FACTION_SECURITY : f == Factions.BlackMarket ? StoreReputation.FACTION_BLACK_MARKET
                             : StoreReputation.FACTION_REVOLUTION;
                    StoreReputation r = StoreReputation.GetStoreReputation(c);
                    reps.Add(Aftermath.FactionName(f) + " " + (r != null ? r.GetReputation().ToString() : "无"));
                }
                EmporiumEntry entry = EmporiumEntry.Instance;
                List<GameItem> owned = entry != null ? entry.GetAllOwnedItems(false, true) : null;
                List<GameItem> out_ = entry != null ? entry.GetAllAfterhourOwnedItems() : null;
                ProbeLog.Line("[状态·" + when + "] 现金 " + cash + "；伤势 " + wound + "；声望 " + string.Join("、", reps.ToArray())
                    + "；店里的物品 " + (owned != null ? owned.Count : -1) + " 件；带出门的 " + (out_ != null ? out_.Count : -1) + " 件；"
                    + "夜行保险" + (Aftermath.InsuranceUnlocked() ? "已开通" : "未开通"));
            });
            ProbeLog.Flush();
        }

        private static LayoutEntry Layout(string slug)
        {
            return LayoutCatalog.BySlug(slug);
        }


        public static void Down()
        {
            Snapshot("倒下之前");
            if (!RunSession.DevJump(Layout("rat-clear1-1"), true)) return;
            ModHelper.Delay(NightRunMod.Id, 1f, () => { ProbeLog.Try("开发倒下", RunSession.DevDown); ProbeLog.Flush(); });
        }


        public static void HurtAndLeave()
        {
            Snapshot("受伤之前");
            if (!RunSession.DevJump(Layout("rat-clear1-1"), true)) return;
            Battle b = RunSession.Current;
            if (b == null) return;
            b.Player.Hp = 20;
            b.Player.LightInjury = true;
            b.Player.HeavyInjury = true;
            BattleView.DevRedraw();
            ProbeLog.Line("[开发] 血调到 2，记一次轻伤和一次重伤，在入口离开");
            ModHelper.Delay(NightRunMod.Id, 1f, () => ProbeLog.Try("开发离开", () =>
            {
                string why;
                if (!b.CanApply(BattleAction.Leave(), out why)) { ProbeLog.Line("!! [开发] 离不开：" + why); return; }
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                ModHelper.Delay(NightRunMod.Id, 1f, () => { ProbeLog.Try("开发撤出", RunSession.DevFinish); ProbeLog.Flush(); });
            }));
        }


        public static void StealAndLeave()
        {
            Snapshot("盗窃之前");
            if (!RunSession.DevJump(Layout("scav-stash-1"), true)) return;
            Battle b = RunSession.Current;
            if (b == null) return;
            Container target = null;
            foreach (Container c in b.Containers) if (c.Marked) target = c;
            if (target == null) { ProbeLog.Line("!! [开发] 这间房没有目标箱子"); return; }
            Pos stand = default(Pos);
            bool found = false;
            foreach (Pos step in b.Grid.Steps)
            {
                Pos p = target.Pos + step;
                if (!b.Grid.Walkable(p) || b.UnitAt(p) != null || !b.Grid.Adjacent(p, target.Pos)) continue;
                bool door = false;
                foreach (Door d in b.Doors) if (d.Pos == p) door = true;
                if (door) continue;
                stand = p; found = true; break;
            }
            if (!found) { ProbeLog.Line("!! [开发] 目标箱子旁边没有能站的格子"); return; }
            Container box = target;
            ModHelper.Delay(NightRunMod.Id, 1f, () => ProbeLog.Try("开发盗窃", () =>
            {
                b.Player.Pos = stand;
                b.Player.AP = b.Cfg.ActionPoints;
                BattleView.DevRedraw();
                BattleView.DevDo(BattleAction.Search(box.Id));
                BattleView.DevSettle();

                int took = LootWindow.DevTakeAll();
                LootWindow.Close();
                ProbeLog.Line("[开发] 翻了目标箱子，拿走 " + took + " 件，任务做完=" + b.ObjectiveDone);
                string why;
                b.Player.AP = b.Cfg.ActionPoints;
                if (!b.CanApply(BattleAction.Leave(), out why)) { ProbeLog.Line("!! [开发] 离不开：" + why); ProbeLog.Flush(); return; }
                BattleView.DevDo(BattleAction.Leave());
                BattleView.DevSettle();
                ModHelper.Delay(NightRunMod.Id, 1f, () => { ProbeLog.Try("开发撤出", RunSession.DevFinish); ProbeLog.Flush(); });
            }));
        }
    }
}
#endif
