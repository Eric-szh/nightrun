#if !NR_RELEASE
using System.Collections.Generic;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{







    internal static class DevCmds
    {

        internal static string DownAll(bool objective)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            int n = objective ? 0 : b.DevDownAllEnemies();
            if (objective) b.DevCompleteObjective();
            BattleView.DevPump();
            string s = (objective ? "标记任务完成" : "放倒 " + n + " 人") + "：清场 " + b.Cleared + "，任务完成 " + b.ObjectiveDone;
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }





        internal static string SetAlert(int solid, int soft, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            if (solid < 0 || soft < 0 || solid + soft >= b.Cfg.AlertBarMax) return "要 0 ≤ 实色 + 浅色 < " + b.Cfg.AlertBarMax + "（满了要靠涨，不直接摆）";
            b.AlertSolid = solid;
            b.AlertSoft = soft;
            b.DevMarkMoved();
            ok = true;
            BattleView.DevRedraw();
            string s = "警觉条摆成 " + b.AlertLevel + " 格（实色 " + solid + "、浅色 " + soft + "），画不画 " + b.AlertShown + "，时钟这一档 +" + b.AlertClock + "，查看的人 " + b.InvestigatorId;
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static string ReturnNext(bool add = false)
        {
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            if (add) b.ReturnersLeft++;
            b.DevReturnNext = true;
            string s = "扒手下回合回来：还剩 " + b.ReturnersLeft + " 人没回来";
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static string BleedAt(int x, int y, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            Pos p = x == int.MinValue || y == int.MinValue ? b.Entry : new Pos(x, y);
            int id = b.DevBleedAt(p);
            BattleView.DevPump();
            ok = id >= 0;
            Unit u = id >= 0 ? b.Units.Find(v => v.Id == id) : null;
            string s = (ok ? "摆好了：人 " + id + " 躺在 " + p + "，" + (u != null ? u.Body + "，还剩 " + u.BleedOutLeft + " 回合" : "") : "没摆成（没有还站着的敌人，或那格不是空地、你站在那里）")
                + "；入口 " + b.Entry + "，你在 " + b.Player.Pos;
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static string CellClick(int x, int y, bool right, out bool ok)
        {
            ok = false;
            if (RunSession.Current == null) return "不在房间里";
            if (x == int.MinValue || y == int.MinValue) return "要 x= y=";
            BattleView.DevClick(x, y, right);
            ok = true;
            string s = "点了 (" + x + "," + y + ")" + (right ? "（右键）" : "") + "：菜单 [" + BattleView.DevMenuLabels() + "]";
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static string MenuPick(string label, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null) return "不在房间里";
            if (string.IsNullOrEmpty(label)) return "要 label=";
            ok = BattleView.DevMenuPick(label);
            BattleView.DevPump();
            string s = (ok ? "按了「" + label + "」" : "菜单里没有「" + label + "」（菜单 [" + BattleView.DevMenuLabels() + "]）") + "；你在 " + b.Player.Pos + "，行动点 " + b.Player.AP;
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }





        internal static string DismissCustomers()
        {
            return GameCmds.DismissCustomers(s => { ProbeLog.Line("[开发] " + s); ProbeLog.Flush(); });
        }


        internal static GameItem AmmoTarget(out string where)
        {
            where = "手上";
            ItemMouseDragHandler d = ItemMouseDragHandler.current;
            GameItem it = d != null && d.IsDraggingItem ? d.GetCurrentItem() : null;
            if (it != null && it.IsTag("USE_COUNT_ITEM_TAG")) return it;
            for (int pass = 0; pass < 2; pass++)
            {
                var all = new List<GameItem>(GameBridge.DevGroundItems());
                all.AddRange(GameBridge.DevPackItems());
                foreach (GameItem g in all)
                    if (g != null && g.IsTag("USE_COUNT_ITEM_TAG") && g.identifier != null && g.identifier.Contains("ammo")) { where = "地面或背包"; return g; }
                if (pass == 0) GameBridge.DevGive("small_pistol_ammo");
            }
            return null;
        }


        internal static string AmmoLeft(int n)
        {
            string where;
            GameItem it = AmmoTarget(out where);
            if (it == null) return "没找到按发计数的子弹（原版枪械拓展没启用？）";
            int max = it.GetTagReadonly("MAX_USE_COUNT_INT").GetInt();
            int want = n > max ? max : n;
            int before = it.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt();
            GameBridge.SetUseCountRaw(it, want);
            string s = "子弹改发数（" + where + "）：" + it.identifier + " uniqueId " + it.uniqueId + "，" + before + "/" + max + " → " + it.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt() + "/" + max;
            ProbeLog.Line("[开发] " + s);
            ProbeLog.Flush();
            return s;
        }




        internal static CardKind ParseCard(string name, out string all)
        {
            all = "";
            if (string.IsNullOrEmpty(name)) return CardKind.None;
            string n = name.Trim();
            CardKind part = CardKind.None;
            int partHits = 0;
            var names = new List<string>();
            foreach (CardKind k in System.Enum.GetValues(typeof(CardKind)))
            {
                string id = CardTables.IdOf(k);
                if (id == "none") continue;
                string shown = BattleView.CardName(k);
                names.Add(k + "/" + shown);
                if (string.Equals(k.ToString(), n, System.StringComparison.OrdinalIgnoreCase) || string.Equals(id, n, System.StringComparison.OrdinalIgnoreCase) || shown == n) return k;
                if (!string.IsNullOrEmpty(shown) && shown.Contains(n)) { part = k; partHits++; }
            }
            all = string.Join("、", names.ToArray());
            return partHits == 1 ? part : CardKind.None;
        }






        internal static string Card(Battle b, Unit u, string cardName, out bool ok, Unit at = null)
        {
            ok = false;
            string all;
            CardKind k = ParseCard(cardName, out all);
            if (k == CardKind.None) return "认不得卡名「" + cardName + "」：写枚举名、卡 id 或界面上的卡名。可用的：" + all;
            if (u.Down) return "人 " + u.Id + " 已经倒下";
            DevInspect.ForceCard(b, u, k, at);
            BattleView.DevDropCards();
            BattleView.DevRedraw();
            ok = u.Intent.Card == k;
            string s = "人 " + u.Id + "（" + (u.Kind ?? "unit") + "）" + (ok ? "这回合亮「" + BattleView.CardName(k) + "」（" + k + "），意图 " + u.Intent.Kind
                : "定「" + BattleView.CardName(k) + "」（" + k + "）没成：这回合用不上，照规则换成了 " + u.Intent.Card + "（意图 " + u.Intent.Kind + "）");
            if (ok && u.Intent.Kind == IntentKind.OpenDoor) s += "，下令开的门 " + u.Intent.Dest;
            if (at != null) s += "，冲着人 " + at.Id + "，朝 " + u.Intent.Dir;
            ProbeLog.Line("[开发] card " + s);
            ProbeLog.Flush();
            return s;
        }


        internal static int SpotFixOf(string mode)
        {
            switch ((mode ?? "").Trim().ToLowerInvariant())
            {
                case "seen": case "必发现": return 1;
                case "unseen": case "必不发现": return -1;
                case "off": case "关": return 0;
            }
            return int.MinValue;
        }

        internal static string SpotFixName(int v) { return v > 0 ? "seen" : v < 0 ? "unseen" : "off"; }





        internal static string StealthFix(string mode, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver) return "fix=off\n不在房间里（stealth fix 挂在这一间房上，进房后再设）";
            string was = SpotFixName(b.DevSpotFix);
            if (!string.IsNullOrEmpty(mode))
            {
                int v = SpotFixOf(mode);
                if (v == int.MinValue) return "fix=" + was + "\n用法：stealth fix seen|unseen|off（seen 必发现、unseen 必不发现、off 照规则）";
                b.DevSpotFix = v;
                BattleView.DevRedraw();
            }
            ok = true;
            string head = "fix=" + SpotFixName(b.DevSpotFix) + " alert=" + b.AlertLevel + "/" + b.Cfg.AlertBarMax;
            string s = string.IsNullOrEmpty(mode) ? head : head + "\n这一间房的发现判定：" + was + " → " + SpotFixName(b.DevSpotFix) + "（出房间就恢复照规则）";
            if (!string.IsNullOrEmpty(mode)) { ProbeLog.Line("[开发] stealth fix " + was + " → " + SpotFixName(b.DevSpotFix)); ProbeLog.Flush(); }
            return s;
        }
    }
}
#endif
