using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public sealed class CounterWant
    {
        public readonly string Item;
        public readonly int Count;
        public readonly AllyText Name;
        internal CounterWant(string item, int count, AllyText name) { Item = item; Count = count; Name = name; }
    }




    public sealed class CounterDef : TalkDef
    {

        internal const int MostGoods = 24;
        private const int MostPct = 1000;

        internal static readonly string[] CountNames = { "rep", "crime", "return", "favor", "stats" };


        public readonly bool Trade;

        public string Name { get; private set; }

        public readonly List<GiveAsk> Goods = new List<GiveAsk>();

        public int SellPct { get; private set; } = 100;
        public int BuyPct { get; private set; } = 100;

        public int? Budget { get; private set; }

        public string[] Takes { get; private set; } = new string[0];
        public string[] Refuses { get; private set; } = new string[0];

        public readonly List<CounterWant> Wants = new List<CounterWant>();
        public int Worth { get; private set; }

        public int WorthPct { get; private set; }

        public StolenRule Stolen { get; private set; }
        private static readonly string[] StolenWords = { "any", "not_here", "none" };

        public AllyText Pays { get; private set; }

        public AllyText StolenLine { get; private set; }

        public string Back { get; private set; }
        public string Table { get; private set; }

        public string[] Counts { get; private set; } = new string[0];
        public string Faction { get; private set; }

        private Action<Row> _act;
        internal override Action<Row>[] Acts { get { return new[] { _act }; } }

        private CounterDef(string source, bool trade) : base(source) { Trade = trade; }

        public bool Records(string what) { return Array.IndexOf(Counts, what) >= 0; }


        internal static CounterDef Read(string source, Row a, bool trade, Action<string> say)
        {
            var d = new CounterDef(source, trade);
            string why = d.ReadHead(a) ?? d.ReadGoods(a, trade ? "goods" : "gives") ?? d.ReadTakes(a) ?? d.ReadLooks(a) ?? (trade ? d.ReadTrade(a) : d.ReadHandover(a));
            if (why == null) return d;
            say(why);
            return null;
        }

        private string ReadGoods(Row a, string key)
        {
            string why;
            List<object> l = Many(a, key, out why);
            if (l == null) return why;
            if (l.Count > MostGoods) return key + " 最多 " + MostGoods + " 样";
            foreach (object o in l)
            {
                GiveAsk g = GiveAsk.Read(Source, o, out why);
                if (g == null) return key + " 里第 " + (Goods.Count + 1) + " 样：" + why;
                Goods.Add(g);
            }
            return null;
        }

        private string ReadTakes(Row a)
        {
            string badTakes, badRefuses, badCounts;
            string[] takes = Words(a, "takes", out badTakes), refuses = Words(a, "refuses", out badRefuses), counts = Words(a, "counts", out badCounts);
            string bad = badTakes ?? badRefuses ?? badCounts;
            if (bad != null) return bad;
            if (Array.Exists(counts, c => Array.IndexOf(CountNames, c) < 0)) return "counts 只能写 " + string.Join("、", CountNames);
            Takes = takes; Refuses = refuses; Counts = counts;
            object v;
            if (a.TryGetValue("stolen", out v) && v != null)
            {
                int at = Array.IndexOf(StolenWords, v as string);
                if (at < 0) return "stolen 要写 " + string.Join("、", StolenWords) + " 里的一个";
                Stolen = (StolenRule)at;
            }
            if (a.TryGetValue("faction", out v) && v != null && Array.IndexOf(SiteFields.FactionIds, Faction = v as string) < 0) return "faction 要写 " + string.Join("、", SiteFields.FactionIds) + " 里的一个";
            if (Records("rep") && Faction == null) return "counts 写了 rep，要写 faction 是哪个派系";
            return null;
        }

        private string ReadLooks(Row a)
        {
            object v;
            if (a.TryGetValue("back", out v) && v != null && string.IsNullOrEmpty(Back = v as string)) return "back 要一张图的名字";
            if (a.TryGetValue("table", out v) && v != null && string.IsNullOrEmpty(Table = v as string)) return "table 要一张图的名字";
            if (a.TryGetValue("act", out v) && v != null && (_act = v as Action<Row>) == null) return "act 要 Action<Dictionary<string, object>>";
            return null;
        }

        private string ReadTrade(Row a)
        {
            object v;
            if (string.IsNullOrEmpty(Name = a.TryGetValue("name", out v) ? v as string : null)) return "name 要写这个摊的名字，剩的货和钱照它记";
            SellPct = AuthorCalls.Num(a, "sell", 100);
            BuyPct = AuthorCalls.Num(a, "buy", 100);
            if (SellPct < 1 || SellPct > MostPct || BuyPct < 1 || BuyPct > MostPct) return "sell、buy 是百分之几，1 到 " + MostPct;
            if (!a.ContainsKey("budget")) return null;
            int n = AuthorCalls.Num(a, "budget", -1);
            if (n < 0 || n > Deals.MostMoney) return "budget 要 0 到 " + Deals.MostMoney + " 的整数";
            Budget = n;
            return null;
        }


        internal static bool ReadWant(object one, out Row r, out string item, out int count)
        {
            r = one as Row ?? new Row { { "item", one } };
            object v;
            item = r.TryGetValue("item", out v) ? v as string : null;
            count = AuthorCalls.Num(r, "count", 1);
            return !string.IsNullOrEmpty(item) && count >= 1;
        }

        private string ReadHandover(Row a)
        {
            object v;
            if (a.TryGetValue("pays", out v) && v != null && (Pays = AllyFields.Line(v)) == null) return "pays 要字表键，或 [字表键, 数…]";
            if (a.TryGetValue("stolen_line", out v) && v != null && (StolenLine = AllyFields.Line(v)) == null) return "stolen_line 要字表键，或 [字表键, 数…]";
            string why;
            List<object> l = Many(a, "wants", out why);
            if (l == null) return why;
            foreach (object o in l)
            {
                Row r;
                string item;
                int n;
                bool read = ReadWant(o, out r, out item, out n);
                AllyText name = r.TryGetValue("name", out v) && v != null ? AllyFields.Line(v) : null;
                if (!read) return "wants 里每样写物品 id，或 item、count（1 以上）、name";
                Wants.Add(new CounterWant(item, n, name));
            }
            Worth = AuthorCalls.Num(a, "worth", 0);
            WorthPct = AuthorCalls.Num(a, "worth_pct", 0);
            if ((Wants.Count > 0 ? 1 : 0) + (Worth > 0 ? 1 : 0) + (WorthPct > 0 ? 1 : 0) != 1) return "wants（正好要哪几样）、worth（凑够多少信用点的东西）、worth_pct（凑够 gives 原价的百分之几）写一个，后两个要 1 以上";
            return WorthPct > MostPct ? "worth_pct 是百分之几，1 到 " + MostPct : null;
        }

        private static string[] Words(Row a, string key, out string why)
        {
            List<object> l = Many(a, key, out why);
            if (why != null) return null;
            if (l.Exists(o => string.IsNullOrEmpty(o as string))) { why = key + " 里要物品 id 或种类标签"; return null; }
            return l.ConvertAll(o => (string)o).ToArray();
        }


        public int NeedFor(int goods) { return WorthPct > 0 ? Math.Max(1, (goods * WorthPct + 99) / 100) : Worth; }


        public CounterVerdict Judge(IList<CounterPiece> have, int goods = 0)
        {
            int worth = 0;
            foreach (CounterPiece p in have)
            {
                if (p.Holds) return CounterVerdict.Holds;
                if (Refused(p.Is)) return CounterVerdict.Refused;
                worth += p.Worth;
            }
            if (Wants.Count == 0) return worth >= NeedFor(goods) ? CounterVerdict.Fine : CounterVerdict.Short;
            List<int> want = Wants.ConvertAll(w => w.Count), left = new List<int>();
            foreach (CounterPiece p in have) left.Add(p.Count);
            Share(have, left, want, (p, w) => p.Id == w);
            Share(have, left, want, (p, w) => p.Is(w));
            return left.Exists(n => n > 0) ? CounterVerdict.Extra : want.Exists(n => n > 0) ? CounterVerdict.Short : CounterVerdict.Fine;
        }

        private void Share(IList<CounterPiece> have, List<int> left, List<int> want, Func<CounterPiece, string, bool> fits)
        {
            for (int j = 0; j < have.Count; j++)
                for (int i = 0; i < want.Count; i++)
                    if (fits(have[j], Wants[i].Item)) { int m = Math.Min(left[j], want[i]); left[j] -= m; want[i] -= m; }
        }


        private bool Refused(Func<string, bool> isA)
        {
            return Array.Exists(Refuses, x => isA(x)) || (Wants.Count > 0 ? !Wants.Exists(w => isA(w.Item)) : Takes.Length > 0 && !Array.Exists(Takes, x => isA(x)));
        }


        public bool Accepts(Func<string, bool> isA) { return !Refused(isA); }
    }


    public enum StolenRule { Any, NotHere, None }


    public enum CounterVerdict { Fine, Short, Extra, Holds, Refused }


    public struct CounterPiece
    {
        public string Id;
        public Func<string, bool> Is;
        public int Count, Worth;

        public bool Holds;
    }
}
