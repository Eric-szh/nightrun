using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NightRun.Rules
{





    public static class Scouting
    {

        public static ulong RoomSeed(ulong tripSeed, int nodeId)
        {
            return Placements.Mix(tripSeed ^ 0x5C0D7EA5UL, (ulong)(nodeId + 1));
        }


        public static string Encode(Route route)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return EncodeBase(route);
            string outcome = EncodeBase(route);
            NRD.HiveScoutWrite.After(route, ref outcome);
            return outcome;
        }

        private static string EncodeBase(Route route)
#endif
        {
            var sb = new StringBuilder();
            if (route == null) return "";
            foreach (RouteNode n in route.Nodes)
            {
                if (n.Boxes == null) continue;
                for (int b = 0; b < n.Boxes.Count; b++)
                {
                    if (sb.Length > 0) sb.Append(';');
                    sb.Append(n.Id).Append(':').Append(b).Append('=');
                    for (int k = 0; k < n.Boxes[b].Count; k++)
                    {
                        BoxItem x = n.Boxes[b][k];
                        if (k > 0) sb.Append(',');
                        sb.Append(x.Id).Append('*').Append(x.Units).Append('*').Append(x.Tier).Append('*').Append(x.Filler ? 1 : 0)
                          .Append('*').Append(x.Condition).Append('*').Append(x.Purity);
                    }
                }
            }
            return sb.ToString();
        }





        public static bool Decode(Route route, string s)
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return DecodeBase(route, s);
            NRD.HiveLoot.Trip hiveScoutReadState = default;
            bool outcome = default;
            bool runBase = NRD.HiveScoutRead.Allow(route, ref s, ref outcome, out hiveScoutReadState);
            if (runBase) outcome = DecodeBase(route, s);
            NRD.HiveScoutRead.After(route, hiveScoutReadState, ref outcome);
            return outcome;
        }

        private static bool DecodeBase(Route route, string s)
#endif
        {
            if (route == null || string.IsNullOrEmpty(s)) return false;
            var boxes = new Dictionary<int, SortedDictionary<int, List<BoxItem>>>();
            foreach (string part in s.Split(';'))
            {
                int eq = part.IndexOf('='), colon = part.IndexOf(':');
                if (eq < 0 || colon < 0 || colon > eq) return false;
                int node, box;
                if (!int.TryParse(part.Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out node)) return false;
                if (!int.TryParse(part.Substring(colon + 1, eq - colon - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out box)) return false;
                var items = new List<BoxItem>();
                string body = part.Substring(eq + 1);
                if (body.Length > 0)
                    foreach (string it in body.Split(','))
                    {
                        string[] f = it.Split('*');
                        if (f.Length != 6) return false;
                        int units, tier, filler, cond, pure;
                        if (!Int(f[1], out units) || !Int(f[2], out tier) || !Int(f[3], out filler) || !Int(f[4], out cond) || !Int(f[5], out pure)) return false;
                        items.Add(new BoxItem { Id = f[0], Units = units, Tier = tier, Filler = filler != 0, Condition = cond, Purity = pure });
                    }
                SortedDictionary<int, List<BoxItem>> m;
                if (!boxes.TryGetValue(node, out m)) boxes[node] = m = new SortedDictionary<int, List<BoxItem>>();
                m[box] = items;
            }

            foreach (RouteNode n in route.Nodes)
            {
                SortedDictionary<int, List<BoxItem>> m;
                int want = BoxLoot.Marks(n.Layout).Count;
                if (!boxes.TryGetValue(n.Id, out m)) { if (want > 0) return false; continue; }
                if (m.Count != want) return false;
                int i = 0;
                foreach (int k in m.Keys) if (k != i++) return false;
            }
            foreach (int id in boxes.Keys) if (id < 0 || id >= route.Nodes.Count) return false;
            foreach (RouteNode n in route.Nodes)
            {
                SortedDictionary<int, List<BoxItem>> m;
                if (!boxes.TryGetValue(n.Id, out m)) { n.Boxes = null; continue; }
                n.Boxes = new List<List<BoxItem>>(m.Values);
                BoxLoot.MarkNoBoxes(n);
            }
            return true;
        }

        private static bool Int(string s, out int v) { return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v); }


        public static string SeedText(ulong seed) { return seed.ToString(CultureInfo.InvariantCulture); }

        public static ulong? ParseSeed(string s)
        {
            ulong v;
            return !string.IsNullOrEmpty(s) && ulong.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : (ulong?)null;
        }
    }
}
