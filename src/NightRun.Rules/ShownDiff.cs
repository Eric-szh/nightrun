using System;
using System.Collections.Generic;
using System.Globalization;

namespace NightRun.Rules
{




    public sealed class ShownDiff
    {

        public sealed class Change
        {
            public string Section;

            public string[] Path;
            public object Was, Now;


            public int UnitId { get { return UnitOf(Section); } }
            public override string ToString() { return Section + "/" + string.Join("/", Path) + "：" + Text(Was) + " → " + Text(Now); }
        }


        private static readonly HashSet<string> Skipped = new HashSet<string>
        {
            "RecordEvents", "GruntsPlaced", "TonightRemoved", "TonightGunsAdded", "TonightGunsRemoved", "_undo", "_actingUnitId", "_missedUnaware",
            "_lastWalk", "_lastWalkSkip", "_burstDepth", "DevAlarmIgnoreDanger", "DevReturnNext"
        };

        private readonly Battle _a, _b;
        public readonly List<Change> List = new List<Change>();

        public readonly List<int> Came = new List<int>(), Went = new List<int>();

        private ShownDiff(Battle a, Battle b) { _a = a; _b = b; }

        public static ShownDiff Between(Battle a, Battle b) { return Between(a, a.RecordSections(), b, b.RecordSections()); }


        public static ShownDiff Between(Battle a, List<KeyValuePair<string, string>> ta, Battle b, List<KeyValuePair<string, string>> tb)
        {
            var d = new ShownDiff(a, b);
            var was = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> kv in ta) was[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, string> kv in tb)
            {
                string old;
                bool had = was.TryGetValue(kv.Key, out old);
                was.Remove(kv.Key);
                if (kv.Key == "rng" || kv.Key == "ids") continue;
                if (!had) d.Came.Add(UnitOf(kv.Key));
                else if (old != kv.Value) d.Walk(kv.Key, new List<string>(), RecJson.Parse(old), RecJson.Parse(kv.Value));
            }
            foreach (string gone in was.Keys) d.Went.Add(UnitOf(gone));
            return d;
        }

        private static int UnitOf(string section)
        {
            int id;
            return section.Length > 1 && section[0] == 'u' && int.TryParse(section.Substring(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out id) ? id : -1;
        }

        private void Walk(string section, List<string> path, object a, object b)
        {
            var da = a as Dictionary<string, object>;
            var db = b as Dictionary<string, object>;
            List<object> la = a as List<object>, lb = b as List<object>;
            if ((ById(la) || a == null) && (ById(lb) || b == null) && (la ?? lb) != null) { da = Keyed(la); db = Keyed(lb); }
            if (da != null && db != null)
            {
                foreach (KeyValuePair<string, object> kv in da) Step(section, path, kv.Key, kv.Value, RecJson.Get(db, kv.Key));
                foreach (KeyValuePair<string, object> kv in db) if (!da.ContainsKey(kv.Key)) Step(section, path, kv.Key, null, kv.Value);
                return;
            }
            if (Paired(la, lb))
            {
                for (int i = 0; i < la.Count; i++) Step(section, path, i.ToString(CultureInfo.InvariantCulture), la[i], lb[i]);
                return;
            }
            if (Text(a) != Text(b)) List.Add(new Change { Section = section, Path = path.ToArray(), Was = a, Now = b });
        }

        private void Step(string section, List<string> path, string key, object a, object b)
        {
            if (section == "b" && path.Count == 0 && Skipped.Contains(key)) return;
            path.Add(key);
            Walk(section, path, a, b);
            path.RemoveAt(path.Count - 1);
        }


        private static bool ById(List<object> l)
        {
            if (l == null || l.Count == 0) return false;
            foreach (object o in l)
            {
                var d = o as Dictionary<string, object>;
                if (d == null || !(RecJson.Get(d, "id") is string)) return false;
            }
            return true;
        }

        private static Dictionary<string, object> Keyed(List<object> l)
        {
            var d = new Dictionary<string, object>();
            if (l != null) foreach (object o in l) d[(string)((Dictionary<string, object>)o)["id"]] = o;
            return d;
        }


        private static bool Paired(List<object> a, List<object> b)
        {
            if (a == null || b == null || a.Count != b.Count || a.Count == 0) return false;
            bool any = false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!(a[i] == null || a[i] is Dictionary<string, object>) || !(b[i] == null || b[i] is Dictionary<string, object>)) return false;
                any |= a[i] != null || b[i] != null;
            }
            return any;
        }

        private static string Text(object v)
        {
            if (v == null) return "没有";
            var sb = new System.Text.StringBuilder();
            RecJson.Write(sb, v);
            return sb.ToString();
        }







        public void Put(Battle onto, bool now, Func<Change, bool> only = null)
        {
            var trees = new Dictionary<string, object>();
            foreach (Change c in List)
            {
                if (only != null && !only(c)) continue;
                object tree;
                if (!trees.TryGetValue(c.Section, out tree))
                {
                    string text = onto.RecordSection(c.Section);
                    if (text == null) continue;
                    trees[c.Section] = tree = RecJson.Parse(text);
                }
                if (now || Text(At(tree, c.Path)) == Text(c.Now)) Set(tree, c.Path, Copy(now ? c.Now : c.Was));
            }
            foreach (string s in trees.Keys) if (UnitOf(s) >= 0) onto.Find(UnitOf(s)).Keys = new int[KeyCards.Slots];
            if (trees.Count > 0) onto.RestoreSections(trees);
            if (only != null) return;
            foreach (int id in now ? Went : Came) onto.Units.RemoveAll(u => u.Id == id);
            foreach (int id in now ? Came : Went) Bring(onto, now ? _b : _a, id);
        }


        internal static void Keep(Battle from, Battle onto, int id, params string[] keys)
        {
            string name = "u" + id, was = from.RecordSection(name), now = onto.RecordSection(name);
            if (was == null || now == null) return;
            object old = RecJson.Parse(was), tree = RecJson.Parse(now);
            foreach (string k in keys)
            {
                string[] path = { k };
                Set(tree, path, Copy(At(old, path)));
            }
            onto.Find(id).Keys = new int[KeyCards.Slots];
            onto.RestoreSections(new Dictionary<string, object> { { name, tree } });
        }


        private static void Bring(Battle onto, Battle from, int id)
        {
            if (onto.Find(id) != null) return;
            int at = from.Units.FindIndex(u => u.Id == id), into = 0;
            for (int i = 0; i < at; i++)
            {
                int before = from.Units[i].Id, k = onto.Units.FindIndex(u => u.Id == before);
                if (k >= into) into = k + 1;
            }
            Unit copy = from.Units[at].Clone();
            copy.OwnWeapons();
            ShownTape.Own(copy, from.Units[at]);
            onto.Units.Insert(into, copy);
        }


        private static object Copy(object v)
        {
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                var to = new Dictionary<string, object>(d.Count);
                foreach (KeyValuePair<string, object> kv in d) to[kv.Key] = Copy(kv.Value);
                return to;
            }
            var l = v as List<object>;
            return l != null ? l.ConvertAll(Copy) : v;
        }


        private static object At(object tree, string[] path)
        {
            object at = tree;
            foreach (string key in path)
            {
                var d = at as Dictionary<string, object>;
                var l = at as List<object>;
                bool byId;
                int k = -1;
                if (l != null) k = Slot(l, key, out byId);
                at = d != null ? RecJson.Get(d, key) : k < 0 ? null : l[k];
            }
            return at;
        }


        private static void Set(object tree, string[] path, object value)
        {
            object at = tree;
            for (int i = 0; i < path.Length; i++)
            {
                bool last = i == path.Length - 1;
                var d = at as Dictionary<string, object>;
                if (d != null)
                {
                    if (!last)
                    {
                        at = RecJson.Get(d, path[i]);
                        var put = value as Dictionary<string, object>;
                        if (at == null && i == path.Length - 2 && put != null && RecJson.Get(put, "id") as string == path[i + 1]) d[path[i]] = at = new List<object>();
                    }
                    else if (value == null) d.Remove(path[i]);
                    else d[path[i]] = value;
                    continue;
                }
                var l = at as List<object>;
                if (l == null) return;
                bool byId;
                int k = Slot(l, path[i], out byId);
                if (!last) at = k < 0 ? null : l[k];
                else if (value == null) { if (byId) l.RemoveAt(k); else if (k >= 0) l[k] = null; }
                else if (k >= 0) l[k] = value;
                else l.Add(value);
            }
        }

        private static int Slot(List<object> l, string key, out bool byId)
        {
            byId = true;
            for (int i = 0; i < l.Count; i++)
            {
                var d = l[i] as Dictionary<string, object>;
                if (d != null && RecJson.Get(d, "id") as string == key) return i;
            }
            byId = false;
            int n;
            return int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n < l.Count ? n : -1;
        }
    }
}
