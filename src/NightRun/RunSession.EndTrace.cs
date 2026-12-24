using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class RunSession
    {

        static partial void EndBegin(string part, string why);

        static partial void EndMark(string step);

        static partial void RemainsWould(string what, string why);

        static partial void RecWrote(string key, string value);

        static partial void DevDropMark(GameItem it, GameItem top, ref string mark);

        static partial void DisarmedDid(GameItem it, string what);

#if !NR_RELEASE
        static partial void EndOpen(EndRule rule)
        {
            EndBegin("结算", rule.Way == EndWay.DownInsured ? "倒下投保" : rule.Way == EndWay.DownBare ? "倒下没投保" : rule.Way == EndWay.Abandon ? "放弃" : rule.Way == EndWay.Shed ? "脱壳" : "撤离");
        }

        static partial void EndDid(EndStep s) { string n = EndRules.Name(s); if (n != null) EndMark(n); }
        static partial void HomeDid(HomeStep s) { string n = HomeRules.Name(s); if (n != null) EndMark(n); }


        internal static System.Reflection.MethodInfo DevFinishMethod() { return HarmonyLib.AccessTools.Method(typeof(TripEnd), "Finish"); }


        internal static readonly List<string> DevFailAt = new List<string>();
        static partial void DevFail(string where)
        {
            if (DevFailAt.Count > 0 && DevFailAt.Remove(where)) throw new System.InvalidOperationException("故意出错：" + where + "（无人测试预期）");
        }


        internal static void DevFailMid(string where) { DevFail(where); }


        internal static GameItem DevFailOn;
        static partial void DevFailItem(GameItem item) { if (item != null && item == DevFailOn) throw new System.InvalidOperationException("故意出错：销毁 " + item.identifier + "（无人测试预期）"); }





        internal static void DevHomeDirect() { DevInspect.DirectTrip = _trip; ModHelper.ReturnFromAfterhour(false); }
        static partial void DevDirectMark(ref string mark) { if (DevInspect.DirectTrip == _trip) mark = "（看板 1085 没结算就回店，无人测试预期）"; }

        private static bool _etOn;
        private static int _etLines;
        private static string _etPart = "-";
        private static string _etLast = "-";


        private static string _etSum = "这趟没结算";


        internal static void DevEndTraceStart(string suite)
        {
            _etOn = true;
            _etLines = 0;
            _etPart = "-";
            _etLast = "-";
            EtLine("组|" + suite);
        }


        internal static void DevEndTraceTrip(string id)
        {
            _etPart = "-";
            _etLast = "-";
            EtLine("趟|" + id);
            _etSum = "这趟没结算";
            DevInspect.EsRemains = null;
            DevInspect.EtReset();
        }


        internal static void DevEndTraceOff() { _etOn = false; DevFailAt.Clear(); DevFailOn = null; }


        internal static void DevEndTraceEnd()
        {
            if (!_etOn) return;
            ProbeLog.Line("[收尾步骤] 完|" + _etLines);
            _etOn = false;
        }

        internal static bool DevEndTraceOn { get { return _etOn; } }


        internal static string DevEndWhere { get { return _etPart + "|" + _etLast; } }

        internal static void EtLine(string s)
        {
            if (!_etOn) return;
            _etLines++;
            ProbeLog.Line("[收尾步骤] " + s.Replace("\r", " ").Replace("\n", "／"));
        }

        static partial void EndBegin(string part, string why)
        {
            if (!_etOn) return;
            _etPart = part;
            _etLast = "开头";
            if (part == "结算") _etSum = why.StartsWith("倒下") ? "这趟结算倒下" : "这趟结算没倒下";

            try
            {
                if (part == "结算") EtFacts(why);
                else EtHome(why);
                DevInspect.EtMoved("开头");
            }
            catch (System.Exception e) { ProbeLog.Line("!! [收尾步骤] 记号出错 " + part + "|开头：" + e); }
        }

        static partial void EndMark(string step)
        {
            if (!_etOn) return;
            _etLast = step;
            try
            {
                EtLine("步|" + _etPart + "|" + step + "|货 " + _loot.All.Count + "|热 " + _loot.Hot + "|偷 " + _loot.Stolen + "|" + (Active ? "夜行中" : "不在夜行")
                    + "|" + (_awaitLeave ? "等回店" : "不等回店"));
                if (step.StartsWith("Care")) EtLine("保养|" + _end.CareGuns.Count + " 把|" + string.Join("，", _end.CareGuns.Select(o => o == null ? "空" : DevInspect.EtName(o.Item)).ToArray()));
                if (_etPart != "丢下") DevInspect.EtMoved(step);
                DevInspect.EsAfterStep(_etPart + "|" + step);
            }
            catch (System.Exception e) { ProbeLog.Line("!! [收尾步骤] 记号出错 " + _etPart + "|" + step + "：" + e); }
        }

        static partial void RecWrote(string key, string value)
        {
            if (_etOn) EtLine("记录|" + key + "|" + value);
        }

        static partial void DisarmedDid(GameItem it, string what)
        {
            if (_etOn) EtLine("夺走的|" + (it == null ? "空" : DevInspect.EtName(it)) + "|" + what);
        }

        static partial void DevDropMark(GameItem it, GameItem top, ref string mark)
        {

            GameItem d = DevInspect.EsDroppedItem;
            if (d != null && (it == d || top == d)) mark = "（看板 719 故意落地，无人测试预期）";
        }

        static partial void RemainsWould(string what, string why)
        {
            DevInspect.EsRemains = what;
            if (_etOn) EtLine("遗骸|" + what + "|" + why + "|" + (RemainsLive() ? "照写" : "无人测试不写"));
        }


        private static void EtFacts(string why)
        {
            EtLine("实|结算|" + why + "|" + (_trip.Insured ? "投保" : "没投保") + "|" + (Perks.Has(Perks.Cut) ? "有人抽成" : "没有抽成") + "|"
                + (_route == null ? "没有路线" : "当前 " + _route.Current) + "|" + (why == "放弃" ? "放弃记号" : "-") + "|" + (why == "脱壳" ? "脱壳记号" : "-"));

            var more = new List<GameItem>();
            Dictionary<string, List<GameItem>> lists = EtLists();
            more.AddRange(TakenItems.Book.Items().Where(x => x != null));
            foreach (List<GameItem> l in lists.Values) more.AddRange(l.Where(x => x != null));
            foreach (KeyValuePair<string, string> kv in DevInspect.DevFcRows(DevInspect.EtName, more)) EtLine("实|" + kv.Key + "|" + kv.Value);
            foreach (KeyValuePair<string, List<GameItem>> kv in lists)
                EtLine("实|序 " + kv.Key + "|" + string.Join(",", kv.Value.Select(x => x == null ? "空" : DevInspect.EtName(x)).ToArray()));
            var hot = new List<string>();
            foreach (KeyValuePair<GameItem, Theft> kv in _loot.Thefts)
                if (kv.Key != null) hot.Add(DevInspect.EtName(kv.Key) + "=" + kv.Value.Worth + (kv.Value.Hot > 0 ? "/热" + kv.Value.Hot : ""));
            hot.Sort(System.StringComparer.Ordinal);
            EtLine("实|偷来的|" + _loot.Stolen + "|" + _loot.Hot + "|" + string.Join(",", hot.ToArray()));
        }


        private static Dictionary<string, List<GameItem>> EtLists()
        {
            var d = new Dictionary<string, List<GameItem>>();
            d["货"] = _loot.All.ToList();
            var kept = new List<GameItem>();
            if (_route != null)
                foreach (RouteNode n in _route.Nodes)
                    if (n.Boxes != null)
                        foreach (List<BoxItem> box in n.Boxes)
                            foreach (BoxItem b in box) if (b.Kept as GameItem != null) kept.Add((GameItem)b.Kept);
            d["箱子留着的"] = kept;
            d["换来放不下的"] = _barterHeld.ToList();
            d["各房间地上"] = DevFcStashed();
            d["手术工具"] = _carried != null ? _carried.Book.Of(ItemKind.SurgeryKit).ToList() : new List<GameItem>();
            d["带着的枪"] = CarriedGuns().Select(o => o.Item).ToList();
            return d;
        }


        private static void EtHome(string why)
        {
            EtLine("店|" + _etPart + "|" + why + "|" + (BackHome ? "人在店里" : "人不在店里") + "|" + (_route != null ? "有路线" : "没有路线") + "|"
                + (_awaitLeave ? "结算过没回店" : "不等回店") + "|" + _etSum + "|" + (Active ? "夜行中" : "不在夜行")
                + "|" + (SummaryView.IsOpen ? "结算窗口开着" : "结算窗口没开") + "|" + (DevStaleNow() ? "有没收尾的" : "没有没收尾的"));
        }


        private static bool DevStaleNow()
        {
            return Active || _battle != null || _route != null || GearWindow.DevWindow != null || TrashWindow.Window != null || LootWindow.IsOpen || CaptureWindow.IsOpen || StoreShelf.IsOpen;
        }
#endif
    }
}
