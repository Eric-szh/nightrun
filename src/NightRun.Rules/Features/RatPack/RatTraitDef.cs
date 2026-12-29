using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    public sealed class TraitDef
    {
        public readonly string Source, Name;

        public string Id { get { return Source + ":" + Name; } }
        internal string What { get { return Source + " 的特性 " + Name; } }

        public string NameKey { get; internal set; }

        public int Chance { get; internal set; }
        public bool Filler { get; internal set; }

        public bool Fed { get { return FoodKind != null || FoodIs != null; } }
        public int FoodOrder { get; internal set; }
        public string[] NotWith { get; internal set; }
        public int LifePct { get; internal set; }
        public int Litter { get; internal set; }
        public int HungerPct { get; internal set; }
        public int ImmunityPct { get; internal set; }
        public int FertilityPct { get; internal set; }
        public int MaxHealthPct { get; internal set; }
        public bool Clean { get; internal set; }
        public bool Restless { get; internal set; }
        public bool Calls { get; internal set; }

        public int TakeOrder { get; internal set; }

        internal string FoodKind, LikesKind;
        internal Func<object, bool> FoodIs, LikesIs;
        internal AllyValue Tip, Grow, Weight;
        internal Action<Row> Night;
        internal Func<Row, Row> Pack;
        internal Action<Row> OnDeath;

        public bool HasNight { get { return Night != null; } }
        public bool HasLikes { get { return LikesKind != null || LikesIs != null; } }

        internal TraitDef(string source, string name) { Source = source; Name = name; NotWith = new string[0]; }


        public bool Clashes(TraitDef other) { return Array.IndexOf(NotWith, other.Id) >= 0 || Array.IndexOf(other.NotWith, Id) >= 0; }


        public bool IsFood(string[] kinds, object item) { return Match("food", FoodKind, FoodIs, kinds, item); }

        public bool IsLiked(string[] kinds, object item) { return Match("likes", LikesKind, LikesIs, kinds, item); }

        private bool Match(string field, string kind, Func<object, bool> fn, string[] kinds, object item)
        {
            if (kind != null) return Array.IndexOf(kinds, kind) >= 0;
            bool yes = false;
            if (fn != null) Guard(field, () => yes = fn(item));
            return yes;
        }


        public AllyText TipLine(Row facts) { return Value(Tip, facts) as AllyText; }

        public int GrowFixed { get { return Grow != null && !Grow.Asks && Grow.Fixed is int ? (int)Grow.Fixed : 0; } }
        public bool GrowAsks { get { return Grow != null && Grow.Asks; } }

        public int GrowNow(int age, int grams)
        {
            if (Grow == null || !Grow.Asks) return 0;
            object v = Value(Grow, new Row { { "age", age }, { "grams", grams } });
            return v is int ? (int)v : 0;
        }

        public int WeightPct(int age) { object v = Value(Weight, new Row { { "age", age } }); return v is int ? (int)v : 0; }

        public void RunNight(Row facts) { if (Night != null) Guard("night", () => Night(facts)); }


        internal Row AskPack(Row facts)
        {
            Row got = null;
            if (Pack != null) Guard("pack", () => got = SiteFields.Copy(Pack(facts)) as Row);
            return got;
        }

        private object Value(AllyValue v, Row facts)
        {
            if (v == null) return null;
            if (!v.Asks) return v.Fixed;
            object got = null;
            Guard(v.Field, () => { object raw = v.Ask(facts); if (raw != null) got = v.Read(raw); });
            return got;
        }

        private readonly HashSet<string> _broken = new HashSet<string>(StringComparer.Ordinal);


        private void Guard(string field, Action go)
        {
            if (_broken.Contains(field)) return;
            AuthorCalls.Enter();
            try { go(); }
            catch (Exception e) { _broken.Add(field); ModRegistry.Say(What, field + " 出错，不再叫它：" + e.GetType().Name + " " + e.Message); }
            finally { AuthorCalls.Leave(); }
        }
    }

    internal sealed class TraitField
    {
        internal string Name, Zh, En;
        internal bool Must;

        internal Func<TraitDef, object, string> Read;
    }


    internal static class TraitFields
    {
        private static readonly string[] Kinds = { "protein", "sweet", "greasy" };

        internal static readonly TraitField[] All =
        {
            F("name", true, "名字：字表键", "Name: a localization key", (d, v) => { d.NameKey = v as string; return string.IsNullOrEmpty(d.NameKey) ? "要一个字表键" : null; }),
            F("tip", true, "说明那一行：字表键、[字表键, 数…]，或交回这两样的函数", "One-line description: a key, [key, numbers...], or a function returning either",
                (d, v) => { d.Tip = new AllyValue("tip", v, x => AllyFields.Line(x)); return d.Tip.Bad ? "读不懂" : null; }),
            Int("chance", "多常见，只跟同一组的比（正经特性一组、填充一组）。和 food 只能写一样", "How common, relative to others in the same group (traits, fillers). Use either this or food", 1, 1000000, (d, n) => d.Chance = n),
            Flag("filler", "写 true：归填充那一组，另外掷，不算进少生一只", "true: in the filler group, rolled separately, not counted for smaller litters", (d, b) => d.Filler = b),
            F("food", false, "连着两顿吃这类长成它：protein、sweet、greasy，或收那件食物、交回是不是的 Func<object, bool>。和 chance 只能写一样",
                "Grown from two such meals in a row: protein, sweet, greasy, or Func<object, bool> given the food item. Use either this or chance",
                (d, v) => Food(v, out d.FoodKind, out d.FoodIs)),
            Int("food_order", "一件食物几种样子都算时，小的先", "When one food fits several, the lowest wins", -1000000, 1000000, (d, n) => d.FoodOrder = n),
            F("not_with", false, "不能同时有的特性名，一个或一串；一边写就算", "Traits it cannot be combined with, a name or a list; one side is enough", (d, v) =>
            {
                string[] l = v is string ? new[] { (string)v } : v as string[];
                if (l == null) return "要特性名，一个或一串";
                d.NotWith = Array.ConvertAll(l, x => x != null && x.IndexOf(':') >= 0 ? x : d.Source + ":" + x);
                return null;
            }),
            Int("life_pct", "寿命加减百分之几", "Lifespan change in percent", -90, 1000, (d, n) => d.LifePct = n),
            F("grow_pct", false, "每晚多长百分之几；能写成 Func<Dictionary<string, object>, int>，收 age、grams", "Growth per night, percent; or a function given age and grams",
                (d, v) => { d.Grow = new AllyValue("grow_pct", v, x => ModRegistry.Whole(x)); return d.Grow.Bad ? "要整数或函数" : null; }),
            Int("litter", "预期产仔数加减几只；一窝几只只看母鼠", "Expected litter size, plus or minus; only the mother counts", -10, 20, (d, n) => d.Litter = n),
            Int("hunger_pct", "饥饿速度加减百分之几", "Hunger rate change in percent", -90, 1000, (d, n) => d.HungerPct = n),
            Int("immunity_pct", "免疫力加减百分之几", "Immunity change in percent", -90, 1000, (d, n) => d.ImmunityPct = n),
            Int("fertility_pct", "繁殖力加减百分之几", "Fertility change in percent", -90, 1000, (d, n) => d.FertilityPct = n),
            Int("max_health_pct", "最大健康值加减百分之几；上场的血跟着变", "Max health change in percent; health in battle follows", -90, 1000, (d, n) => d.MaxHealthPct = n),
            F("likes", false, "同一块格子里先吃哪类，写法同 food", "Food eaten first from the same grid, written like food", (d, v) => Food(v, out d.LikesKind, out d.LikesIs)),
            Flag("clean", "写 true：不拉粪便", "true: leaves no droppings", (d, b) => d.Clean = b),
            Flag("restless", "写 true：散放过夜必换地方", "true: always moves to another spot overnight when loose", (d, b) => d.Restless = b),
            Flag("calls", "写 true：拿起、放出时多叫几声", "true: squeaks more when picked up or released", (d, b) => d.Calls = b),
            F("night", false, "每晚原版算完这只以后叫一次的 Action，收 item（那只老鼠）、age、grams、traits", "Action called each night after the game is done with this rat; gets item, age, grams, traits",
                (d, v) => { d.Night = v as Action<Row>; return d.Night == null ? "要一个 Action<Dictionary<string, object>>" : null; }),
            F("weight_pct", false, "咬和缠时这只的分量加减百分之几；能写成函数，收 age", "This rat's weight in bites and pins, percent; or a function given age",
                (d, v) => { d.Weight = new AllyValue("weight_pct", v, x => ModRegistry.Whole(x)); return d.Weight.Bad ? "要整数或函数" : null; }),
            Int("take_order", "都没受伤时先挨写 -1、最后挨写 1", "-1: hit first among unhurt rats; 1: hit last", -1, 1, (d, n) => d.TakeOrder = n),
            F("pack", false, "算咬、缠、走几格时问它的函数：收 count、alive、pct、fresh，交回 damage、bleed、turns、cells。只许看",
                "Function asked when bite, pin and movement are worked out: gets count, alive, pct, fresh; returns damage, bleed, turns, cells. Read-only",
                (d, v) => { d.Pack = v as Func<Row, Row>; return d.Pack == null ? "要一个 Func<Dictionary<string, object>, Dictionary<string, object>>" : null; }),
            F("on_death", false, "带着它的死了，打死它的那一手做完叫一次（整群因此没了也叫）的 Action：收 actor（鼠群）、by、dead、way、near，动作都能用",
                "Action called after the blow that killed rats with it (also when that wipes out the pack): gets actor (the pack), by, dead, way, near; all actions available",
                (d, v) => { d.OnDeath = v as Action<Row>; return d.OnDeath == null ? "要一个 Action<Dictionary<string, object>>" : null; }),
        };

        private static string Food(object v, out string kind, out Func<object, bool> fn)
        {
            kind = v as string;
            fn = v as Func<object, bool>;
            if (kind != null && Array.IndexOf(Kinds, kind) < 0) kind = null;
            return kind == null && fn == null ? "只收 " + string.Join("、", Kinds) + "，或一个 Func<object, bool>" : null;
        }

        private static TraitField F(string name, bool must, string zh, string en, Func<TraitDef, object, string> read) { return new TraitField { Name = name, Must = must, Zh = zh, En = en, Read = read }; }
        private static TraitField Flag(string name, string zh, string en, Action<TraitDef, bool> put) { return F(name, false, zh, en, (d, v) => { if (!(v is bool)) return "要 true 或 false"; put(d, (bool)v); return null; }); }
        private static TraitField Int(string name, string zh, string en, int lo, int hi, Action<TraitDef, int> put)
        {
            return F(name, false, zh, en, (d, v) =>
            {
                int? n = ModRegistry.Whole(v);
                if (n == null) return "要整数";
                put(d, ModRegistry.Keep(n.Value, lo, hi, name, why => ModRegistry.Say(d.What, why)));
                return null;
            });
        }


        internal static Dictionary<string, string> Help()
        {
            var d = new Dictionary<string, string>();
            foreach (TraitField f in All) d[f.Name] = (f.Must ? "（必填）" : "") + f.Zh + " | " + (f.Must ? "(required) " : "") + f.En;
            return d;
        }


        internal static TraitDef Read(string source, string name, Row row)
        {
            var d = new TraitDef(source, name);
            Action<string> say = why => ModRegistry.Say(d.What, why);
            row = row ?? new Row();
            foreach (string k in row.Keys) if (Array.Find(All, x => x.Name == k) == null) say("没有 " + k + " 这一栏，不看它");
            bool ok = true;
            foreach (TraitField f in All)
            {
                object v;
                string bad = row.TryGetValue(f.Name, out v) && v != null ? f.Read(d, v) : f.Must ? "没写" : null;
                if (bad == null) continue;
                say(f.Name + "：" + bad + (v != null ? "，给的是 " + SiteFields.Show(v) : "") + (f.Must ? "，整条不收" : "，这一栏不算"));
                ok &= !f.Must;
            }
            if (ok && d.Fed == d.Chance > 0) { say("chance 和 food 要写一样、只写一样，整条不收"); ok = false; }
            return ok ? d : null;
        }
    }
}
