using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public sealed class LootDraw
    {
        public readonly LootTier Tier;

        public readonly bool NoChallenge;
        private static readonly string[] Tiers = { "common", "good", "hot", "jackpot" };
        internal static readonly string TierWords = "tier 要写 " + string.Join("、", Tiers) + " 里的一个";
        private LootDraw(LootTier tier, bool noChallenge) { Tier = tier; NoChallenge = noChallenge; }


        internal static LootDraw Read(Row a)
        {
            object v;
            int at = a.TryGetValue("tier", out v) ? Array.IndexOf(Tiers, v as string) : -1;
            return at < 0 ? null : new LootDraw((LootTier)at, a.TryGetValue("challenge", out v) && v is bool && !(bool)v);
        }
    }


    public sealed class GiveAsk
    {
        public readonly string Source, Item;
        public readonly int Count;
        public readonly LootDraw Draw;

        public readonly bool Air;

        public readonly bool Stolen;

        public readonly JobReceipt Receipt = JobReceipt.Writing;
        public GiveAsk(string source, string item, int count, LootDraw draw, bool air = false, bool stolen = false) { Source = source; Item = item; Count = count; Draw = draw; Air = air; Stolen = stolen; }


        internal static GiveAsk Read(string source, object o, out string why)
        {
            object v;
            var r = o as Row ?? new Row { { "item", o } };
            string item = r.TryGetValue("item", out v) ? v as string : null;
            LootDraw draw = LootDraw.Read(r);
            why = "要物品 id，或 item 加 count，或 tier 加 challenge（" + LootDraw.TierWords + "）";
            return string.IsNullOrEmpty(item) && draw == null ? null : new GiveAsk(source, item, AuthorCalls.Clamp(AuthorCalls.Num(r, "count", 1), 1, Deals.MostGive), string.IsNullOrEmpty(item) ? draw : null);
        }
    }


    public interface ITripHost
    {

        void Money(int amount, bool stolen);
        void Use(PocketCut cut);

        string Give(GiveAsk g);
    }





    public sealed class Purse
    {

        public static Func<int> Host;
        internal static int Now { get { return Host != null ? Host() : 0; } }

        private int _due, _stolen;
        internal int Cash { get { return Now + _due; } }
        internal void Add(int n, bool stolen = false) { _due += n; if (stolen) _stolen += n; }
        internal Purse Copy() { return new Purse { _due = _due, _stolen = _stolen }; }

        public int Settle() { int hot; return Settle(out hot); }

        public int Settle(out int stolen) { int n = _due; stolen = _stolen; _due = _stolen = 0; return n; }
    }




    internal abstract class Deals
    {
        internal const int MostMoney = 1000000;
        internal const int MostGive = 10;

        protected readonly string Source;
        protected readonly Action<string> Say;
        protected Deals(string source, Action<string> say) { Source = source; Say = say; }

        protected abstract bool Over { get; }
        protected abstract int CashNow { get; }
        protected abstract void Money(int amount, bool stolen);

        protected abstract List<PocketThing> Things(bool ground);
        protected abstract void Use(PocketCut cut);

        protected abstract string Give(GiveAsk g);
        protected abstract void Show(TalkDef d);

        private static bool Hot(Row a) { object v; return a.TryGetValue("stolen", out v) && v is bool && (bool)v; }
        private static Row Ok { get { return new Row(1) { { "ok", true } }; } }
        internal static Row No(string why) { return new Row(2) { { "ok", false }, { "why", why } }; }

        internal Row Cash(Row a) { return new Row(1) { { "value", CashNow } }; }


        internal Row Pay(Row a)
        {
            int n;
            string why = Amount(a, "pay", out n);
            if (why == null && CashNow < n) why = "cash";
            if (why != null) return No(why);
            Money(-n, false);
            return Ok;
        }

        internal Row Earn(Row a)
        {
            int n;
            string why = Amount(a, "earn", out n);
            if (why != null) return No(why);
            Money(n, Hot(a));
            if (JobReceipt.Writing != null) JobReceipt.Writing.Money += n;
            return Ok;
        }

        private string Amount(Row a, string act, out int n)
        {
            n = AuthorCalls.Num(a, "amount", 0);
            if (Over) return "over";
            if (n >= 1 && n <= MostMoney) return null;
            Say(act + " 的 amount 要 1 到 " + MostMoney + " 的整数，没做");
            return "amount";
        }

        internal Row Carried(Row a) { return Listed(Things(false)); }
        internal static Row Listed(List<PocketThing> l) { return new Row(2) { { "ok", true }, { "items", l.ConvertAll(t => t.Told()).ToArray() } }; }

        internal Row GiveItem(Row a)
        {
            object v;
            string item = a.TryGetValue("item", out v) ? v as string : null;
            if (Over) return No("over");
            if (string.IsNullOrEmpty(item)) { Say("give_item 的 item 要写物品 id，没给"); return No("item"); }
            return Given(new GiveAsk(Source, item, AuthorCalls.Clamp(AuthorCalls.Num(a, "count", 1), 1, MostGive), null, false, Hot(a)));
        }


        internal Row DrawLoot(Row a)
        {
            LootDraw draw = LootDraw.Read(a);
            if (Over) return No("over");
            if (draw == null) { Say("draw_loot 的 " + LootDraw.TierWords + "，没抽"); return No("tier"); }
            return Given(new GiveAsk(Source, null, 1, draw, false, Hot(a)));
        }

        private Row Given(GiveAsk g) { string why = Give(g); return why == null ? Ok : No(why); }

        internal Row ShowDialog(Row a)
        {
            object v;
            return Talk("show_dialog", "dialog", say => a.TryGetValue("receipt", out v) && v is JobReceipt ? (TalkDef)new ReceiptDef((JobReceipt)v) : DialogDef.Read(Source, a, say));
        }

        internal Row OpenTrade(Row a) { return Talk("open_trade", "trade", say => CounterDef.Read(Source, a, true, say)); }
        internal Row OpenHandover(Row a) { return Talk("open_handover", "handover", say => CounterDef.Read(Source, a, false, say)); }

        private Row Talk(string act, string bad, Func<Action<string>, TalkDef> read)
        {
            if (Over) return No("over");
            TalkDef d = read(why => Say(act + " 的 " + why + "，没弹"));
            if (d == null) return No(bad);
            Show(d);
            return Ok;
        }






        internal Row Take(Row a)
        {
            if (Over) return No("over");
            object v, ground;
            long no;
            bool byUses = a.ContainsKey("uses");
            string key = byUses ? "uses" : "count";
            int n = AuthorCalls.Num(a, key, a.ContainsKey(key) ? 0 : 1);
            if (n < 1) { Say("use_item、take_item 的 count、uses 要写 1 以上的整数，没用"); return No("few"); }
            a.TryGetValue("item", out v);
            string id = v as string;
            List<PocketThing> all = Things(a.TryGetValue("ground", out ground) && Equals(ground, true));
            List<PocketThing> from = id != null ? all.FindAll(x => x.Id == id && x.Hand < 0) : UnitCalls.PackNo(v, out no) ? all.FindAll(x => x.No == no) : new List<PocketThing>();
            if (id != null) from.AddRange(all.FindAll(x => x.Id == id && x.Hand >= 0));
            if (from.Count == 0) return No("item");
            if (byUses && from.TrueForAll(t => t.Uses < 0)) return No("uses");
            var cuts = new List<PocketCut>();
            bool held = false;
            int count = 0, uses = -1, rest = n, have = 0;
            foreach (PocketThing t in from)
            {
                int here = Math.Max(0, byUses ? t.Uses : t.Count), m = Math.Min(rest, here);
                have += here;
                PocketThing left = t;
                if (m > 0)
                {
                    var cut = new PocketCut { Of = t, Count = byUses ? 0 : m, Uses = byUses ? m : 0 };
                    if (t.Why(cut) != null) held = true;
                    else { cuts.Add(cut); rest -= m; left = cut.Left(); }
                }
                count += left.Count;
                if (left.Uses >= 0) uses = Math.Max(0, uses) + left.Uses;
            }
            if (rest > 0) return No(held && have >= n ? "holds" : "few");
            foreach (PocketCut c in cuts) Use(c);
            return new Row(3) { { "ok", true }, { "count", count }, { "uses", uses } };
        }
    }

    internal abstract partial class UnitCalls
    {

        private sealed class BattleDeals : Deals
        {
            private readonly UnitCalls _c;
            internal BattleDeals(UnitCalls c) : base(c.Source, c.Say) { _c = c; }

            protected override bool Over { get { return _c.B.IsOver; } }
            protected override int CashNow { get { return _c.B.Guns.Purse.Cash; } }
            protected override void Money(int n, bool stolen) { _c.B.Guns.Purse.Add(n, stolen); _c.Note(n < 0 ? "pay" : "earn", null, Math.Abs(n)); }
            protected override List<PocketThing> Things(bool ground) { return _c.B.Guns.Pockets.Things(_c.B, ground); }
            protected override void Use(PocketCut cut) { _c.B.Guns.Pockets.Use(_c.B, cut); }
            protected override string Give(GiveAsk g) { _c.Drop(g, (_c.Doer ?? _c.B.Hero).Pos, null); return null; }
            protected override void Show(TalkDef d) { _c.Open(d); }
        }


        protected virtual SitePerson Speaker { get { return null; } }


        internal void Open(TalkDef d) { d.Person = Speaker; if (!B.IsCopy) (B.Running.Talks ?? (B.Running.Talks = new BattleTalks())).Add(d, TellNo); }

        private void FillDeals(Row ctx)
        {
            var d = new BattleDeals(this);
            ctx["carried"] = Act(d.Carried);
            ctx["use_item"] = Does(d.Take);
            ctx["cash"] = Act(d.Cash);
            ctx["pay"] = Does(d.Pay);
            ctx["earn"] = Does(d.Earn);
            ctx["take_item"] = Does(d.Take);
            ctx["give_item"] = Does(d.GiveItem);
            ctx["draw_loot"] = Does(d.DrawLoot);
            ctx["show_dialog"] = Does(d.ShowDialog);
            ctx["open_trade"] = Does(d.OpenTrade);
            ctx["open_handover"] = Does(d.OpenHandover);
        }


        private void Drop(GiveAsk g, Pos at, string sound)
        {
            if (B.Rehearsing) return;
            Unit who = Doer;
            B.Emit(EventType.AllyDrop, who != null ? who.Id : Battle.RoomUnit, -1, g.Count, who != null ? who.Pos : at, at);
            Tag(new HurtNote(Source, null, sound, give: g), item: g.Item);
        }
    }


    public sealed class TripTalk
    {
        public readonly TalkDef Def;
        internal readonly SiteStep Step;
        internal TripTalk(TalkDef def, SiteStep step) { Def = def; Step = step; }

        public void Answer(int i, TripCtx c) { SiteSteps.Answer(this, i, c); }
    }


    internal sealed class TripDeals : Deals
    {
        private readonly TripCtx _c;
        private readonly SiteStep _s;
        internal TripDeals(TripCtx c, SiteStep s, Action<string> say) : base(s.Source, say) { _c = c; _s = s; }

        protected override bool Over { get { return false; } }
        protected override int CashNow { get { return Purse.Now; } }
        protected override void Money(int n, bool stolen) { Do(h => h.Money(n, stolen)); }
        protected override List<PocketThing> Things(bool ground) { return PocketEye.Host != null ? PocketEye.Host().FindAll(x => ground || x.Where != Spot.Ground) : new List<PocketThing>(); }
        protected override void Use(PocketCut cut) { Do(h => h.Use(cut)); }
        protected override string Give(GiveAsk g) { string why = null; Do(h => why = h.Give(g)); return why; }
        protected override void Show(TalkDef d) { if (!_c.Preview) _c.Talks.Add(new TripTalk(d, _s)); }

        private void Do(Action<ITripHost> act)
        {
            if (_c.Preview) return;
            act(_c.Host);
            _c.Redraw = true;
        }
    }
}
