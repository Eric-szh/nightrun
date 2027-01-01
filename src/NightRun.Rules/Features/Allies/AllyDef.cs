using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public enum AllyControl { None, Player, Self }

    public enum AllyDown { Stay, Gone }

    public enum AllyUnseen { You, Look, Ignore }

    public enum AllyLeave { Gone, Follow, Stay }


    public sealed class ItemArg
    {
        public readonly string Id;
        private ItemArg(string id) { Id = id; }
        internal static ItemArg Of(object v)
        {
            object id;
            var r = v as System.Collections.Generic.Dictionary<string, object>;
            return r != null && r.Count == 1 && r.TryGetValue("item", out id) && id is string ? new ItemArg((string)id) : null;
        }
    }


    public sealed class AllyText
    {
        public readonly string Key;
        public readonly object[] Args;
        internal AllyText(string key, object[] args) { Key = key; Args = args; }
    }


    internal sealed class AllyPiece
    {
        internal string Id;
        internal int Prot, EffPct, Dur, Max, Temp;

        internal ArmorPiece Make(string owner, RulesConfig c)
        {
            if (Id != null) return ArmorDefs.New(Id, c);
            return new ArmorPiece { Id = owner, Prot = Prot, Eff = EffPct * 10, Dur = Dur, Max = Max, TempHp = Temp };
        }
    }





    internal sealed class AllyValue
    {
        private readonly string _field;
        private readonly Func<object, object> _read;
        private readonly object _fixed;
        private readonly Func<Row, object> _ask;


        internal AllyValue(string field, object v, Func<object, object> read)
        {
            _field = field; _read = read;
            _ask = v as Func<Row, object>;
            var n = v as Func<Row, int>;
            var b = v as Func<Row, bool>;
            if (n != null) _ask = at => n(at);
            if (b != null) _ask = at => b(at);
            if (_ask == null) _fixed = read(v);
        }

        internal string Field { get { return _field; } }

        internal bool Asks { get { return _ask != null; } }
        internal object Fixed { get { return _fixed; } }
        internal object Read(object v) { return _read(v); }
        internal object Ask(Row facts) { return _ask(facts); }


        internal bool Bad { get { return _ask == null && _fixed == null; } }


        internal object Now(AllyDef d, Battle b, Unit u) { return Now(d.What, b, () => AllyRules.Facts(d, b, u)); }


        internal object Now(string whose, Battle b, Func<Row> facts)
        {
            if (_ask == null) return _fixed;
            if (b.Guns.IsOff(this)) return null;
            string what = whose + "（" + _field + "）";
            object r, got = null;
            AuthorCalls.Enter();
            try { r = _ask(facts()); if (r != null) got = _read(r); }
            catch (Exception e) { b.Guns.Failed(this, what, e); return null; }
            finally { AuthorCalls.Leave(); }
            if (r == null) return null;
            if (got == null && ModRegistry.First(what + "坏值")) ModRegistry.Say(what, "函数交回 " + SiteFields.Show(r) + "，不能用，照没写算");
            return got;
        }
    }





    public sealed class AllyDef
    {

        public readonly string Id;
        public readonly string Source, Name;
        internal string What { get { return Source + " 的 " + Name; } }

        public string NameKey { get; internal set; }

        internal AllyValue Desc, DownHead, OnHitWhen, OpensDoors;

        public string Icon { get; internal set; }

        public bool ArmorPlain { get; internal set; }

        public bool StunKeeps { get; internal set; }

        public string PinNameKey { get; internal set; }
        public string PinDescKey { get; internal set; }
        public string PinIcon { get; internal set; }
        public string PinPicture { get; internal set; }

        internal readonly Dictionary<string, string> Sounds = new Dictionary<string, string>(StringComparer.Ordinal);
        public string SoundOf(string when) { string s; return Sounds.TryGetValue(when, out s) ? s : null; }

        public bool Robbable { get; internal set; }
        public AllyDown WhenDown { get; internal set; }
        public AllyUnseen Unseen { get; internal set; }
        public AllyLeave Leave { get; internal set; }



        internal int? BodyWidth, BodyHeight;
        internal AllyValue Picture, Body, Head, Tip, Hp, Armor, Dodge, Ap, ApKeep, ApMax, ApStart, Move, Control;

        internal string[] Listed = new string[0];
        internal bool ButThese;

        internal OwnHurtAsk OnHit;

        internal Func<Row, object> Brain, Plan;

        internal readonly object BrainLine = new object(), PlanLine = new object();

        internal AllyDef(string source, string name) { Id = Key(source, name); Source = source; Name = name; }

        internal static string Key(string source, string name) { return source + ":" + name; }

        internal static string Full(string source, string kind) { return kind.IndexOf(':') >= 0 ? kind : Key(source, kind); }


        internal bool Takes(string state)
        {
            if (state.StartsWith(Source + ":", StringComparison.Ordinal)) return true;
            return Array.IndexOf(Listed, state) >= 0 != ButThese;
        }
    }
}
