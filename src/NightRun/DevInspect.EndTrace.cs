#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun
{




    internal static partial class DevInspect
    {

        internal static object DirectTrip;
        private static readonly Dictionary<GameItem, string> _etNames = new Dictionary<GameItem, string>();
        private static readonly HashSet<string> _etTaken = new HashSet<string>(StringComparer.Ordinal);
        private static Dictionary<GameItem, string> _etWas = new Dictionary<GameItem, string>();


        internal static void EtReset()
        {
            _etNames.Clear();
            _etTaken.Clear();
            _etWas = new Dictionary<GameItem, string>();
        }


        internal static string EtName(GameItem it)
        {
            if (it == null) return "空";
            foreach (KeyValuePair<string, GameItem> kv in _ft) if (kv.Value == it) return kv.Key;
            string n;
            if (_etNames.TryGetValue(it, out n)) return n;
            string id = "?";
            try { id = it.identifier; } catch (Exception) { }
            int i = 0;
            while (_etTaken.Contains("新-" + id + "#" + i)) i++;
            n = "新-" + id + "#" + i;
            _etTaken.Add(n);
            _etNames[it] = n;
            return n;
        }


        internal static void EtMoved(string step)
        {
            var now = new Dictionary<GameItem, string>();
            try
            {
                Dictionary<GameItem, string> hidden = RunSession.DevFateHidden();

                foreach (GameItem it in FtAll().Where(x => !_ftShop.Contains(x))
                    .Select(x => new KeyValuePair<GameItem, string>(x, FtWhere(x, hidden)))
                    .OrderBy(x => x.Key.identifier + "|" + x.Value + "|" + x.Key.unitCount.ToString("D6"), StringComparer.Ordinal).Select(x => x.Key))
                    now[it] = FtWhere(it, hidden) + "|" + it.unitCount;
            }
            catch (Exception e) { RunSession.EtLine("变|" + step + "|读不了|" + e.GetType().Name); return; }
            var rows = new List<string>();
            foreach (KeyValuePair<GameItem, string> kv in _etWas)
            {
                string to;
                if (!now.TryGetValue(kv.Key, out to)) rows.Add(EtName(kv.Key) + "|" + kv.Value + "|" + (FtDead(kv.Key) ? "没了" : "不见了"));
                else if (to != kv.Value) rows.Add(EtName(kv.Key) + "|" + kv.Value + "|" + to);
            }
            foreach (KeyValuePair<GameItem, string> kv in now)
                if (!_etWas.ContainsKey(kv.Key)) rows.Add(EtName(kv.Key) + "|新出现|" + kv.Value);
            rows.Sort(StringComparer.Ordinal);
            foreach (string r in rows) RunSession.EtLine("变|" + step + "|" + r);
            _etWas = now;
        }
    }
}
#endif
