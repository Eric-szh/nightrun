using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    internal sealed partial class SitePerson
    {
        internal readonly string Id;
        internal string Source, Group, NameKey, Look, Piece;
        internal AllyValue Body;
        internal string[] Sites = new string[0];
        internal int Weight = 1;
        internal bool Always;
        internal Func<Row, bool> When;
        internal AuthorFoe Foe;

        internal object Hello, Again;

        internal Func<Row, object> Refuse;

        internal Row Options;

        internal object Trade, Swap;

        internal readonly ActDef Talk;

        internal SitePerson(string id, string source)
        {
            Id = id; Source = source;
            Talk = new ActDef(source, "talk." + id, Speak)
            {
                NameKey = "nightrun:nightrun.battle.menu_talk", Pick = ActPick.Thing, On = new[] { "unit" }, Side = ActSide.Foe, Person = this,
                Range = new AllyValue("range", ActFields.MostRange, x => x), ApCost = new AllyValue("ap", 0, x => x),
            };
        }

        internal bool At(string site) { return Sites.Length == 0 || Array.IndexOf(Sites, site) >= 0; }


        internal bool Is(Unit u) { return u.Kind == Id && Packs.Neutral(u); }

        private string MetKey { get { return "@met:" + Id; } }


        internal void Tell(Battle b, Row r)
        {
            TripNumbers t = b.Running.Trip;
            TripFacts f = t != null && t.Facts != null ? t.Facts : new TripFacts();
            r["first"] = t == null || t.Get(MetKey) == 0;
            r["standing"] = TripPorts.Standing(f);
            r["day"] = f.Day;
            Row jobs = SiteJobs.History(t != null ? t.Sheet : null, Id);
            jobs["any"] = t != null && SiteJobs.Between(t.Sheet, this).Count > 0;
            r["jobs"] = jobs;
            Unit me = b.Units.Find(u => u.Kind == Id);
            if (!r.ContainsKey("target") && me != null) r["target"] = ModFacts.Person(b.Guns.Mods, Source, me);
        }

        private void Speak(Row x)
        {
            UnitCalls calls = ((CallRow)x).Calls;
            object no = Refuse != null ? Refuse(x) : null;
            object choices = no != null ? null : Buttons(x);
            DialogDef d = Page(no ?? Say((bool)x["first"] ? Hello : Again ?? Hello, x), choices, x);
            if (d == null) return;
            if (no == null)
            {
                List<DialogChoice> first = FirstOf(choices, d);
                d.Choices.InsertRange(0, JobButtons(calls.TripSheet));
                DialogChoice trade = Counter(Trade, true, x), swap = Counter(Swap, false, x);
                if (swap != null) d.Choices.Insert(0, swap);
                if (trade != null) d.Choices.Insert(0, trade);
                foreach (DialogChoice c in first) d.Choices.Remove(c);
                d.Choices.InsertRange(0, first);
                calls.Number(MetKey, 1);
            }
            calls.Open(d);
        }


        private object Buttons(Row x)
        {
            object from = Options["choices"];
            var ask = from as Func<Row, object>;
            if (ask == null) return from;
            object got = null;

            if (!Try("options", () => got = Listed(ask(x))) || got == null) return null;
            return DialogDef.Read(Source, new Row { { "who", NameKey }, { "lines", "x" }, { "choices", got } }, why => Tell("options：" + why + "，不出这些按钮"), true) != null ? got : null;
        }


        private static object Listed(object got)
        {
            var seq = got as System.Collections.IEnumerable;
            if (seq == null || got is string || got is Row) return got;
            var l = new List<object>();
            foreach (object o in seq) l.Add(o);
            return l;
        }


        private static List<DialogChoice> FirstOf(object choices, DialogDef d)
        {
            var l = new List<DialogChoice>();
            object[] rows = choices == null ? null : AllyFields.Many(choices);
            for (int i = 0; rows != null && i < rows.Length; i++)
            {
                object v;
                var r = rows[i] as Row;
                if (r != null && r.TryGetValue("first", out v) && v is bool && (bool)v) l.Add(d.Choices[i]);
            }
            return l;
        }


        private DialogDef Page(object lines, object choices, Row x)
        {
            DialogDef d = DialogDef.Read(Source, new Row { { "who", NameKey }, { "look", Look }, { "lines", lines }, { "choices", choices } }, why => Tell(why + "，没弹"), true);
            return d == null ? null : d.Asked((i, can) => Ask(can, x));
        }

        private DialogDef.AskedCan Ask(Func<Row, string> can, Row x)
        {
            string why = null;
            return new DialogDef.AskedCan { Broken = !Try("options 的 can", () => why = can(x)), Why = why };
        }


        private bool Try(string what, Action ask)
        {
            try { ask(); return true; }
            catch (Exception e) { ModRegistry.Say(Id, what + " 出错，这个按钮用不了：" + e); return false; }
        }


        private Row AskRow(string what, object from, Row x)
        {
            object given = null;
            if (!Try(what, () => given = Say(from, x)) || given == null) return null;
            if (!(given is Row)) Tell(what + "：函数要交回一个字典，不出这个按钮");
            return given as Row;
        }


        private DialogChoice Counter(object what, bool trade, Row x)
        {
            string name = trade ? "trade" : "swap";
            Row row = AskRow(name, what, x);
            CounterDef d = row == null ? null : ReadCounter(row, trade, trade ? (Action<Row>)null : Swapped, why => Tell(name + "：" + why + "，不出这个按钮"));
            if (d == null) return null;
            object text;
            row.TryGetValue("text", out text);
            var c = new DialogChoice(text != null ? AllyFields.Line(text) : new AllyText("nightrun:nightrun.battle.btn_" + (trade ? "trade" : "swap"), new object[0])) { Act = y => ((CallRow)y).Calls.Open(d) };
            if (!trade && ((CallRow)x).Calls.NumberOf(SwapKey) >= AuthorCalls.Num(row, "times", 1))
            {
                c.Can = false;
                c.Why = new AllyText("nightrun:nightrun.battle.swap_done", new object[0]);
            }
            return c;
        }

        private string SwapKey { get { return "@swap:" + Id; } }


        internal void Swapped(Row y)
        {
            UnitCalls calls = ((CallRow)y).Calls;
            calls.Number(SwapKey, calls.NumberOf(SwapKey) + 1);
        }


        internal CounterDef ReadCounter(Row row, bool trade, Action<Row> done, Action<string> say, string source = null)
        {
            object text, act;
            if (row.TryGetValue("text", out text) && text != null && AllyFields.Line(text) == null) { say("text 要字表键，或 [字表键, 数…]"); return null; }
            if (!trade && AuthorCalls.Num(row, "times", 1) < 1) { say("times 要 1 以上"); return null; }
            var a = new Row(row);
            if (!a.ContainsKey("who")) a["who"] = NameKey;
            if (!a.ContainsKey("look")) a["look"] = Look;
            if (trade && !a.ContainsKey("name")) a["name"] = Id;
            a.TryGetValue("act", out act);
            var then = act as Action<Row>;
            if (done != null && (act == null || then != null)) a["act"] = done + then;
            return CounterDef.Read(source ?? Source, a, trade, say);
        }

        private static object Say(object line, Row x) { var f = line as Func<Row, object>; return f != null ? f(x) : line; }
    }


    internal sealed class CallRow : Dictionary<string, object>
    {
        internal UnitCalls Calls;
        internal CallRow(int n) : base(n) { }
    }

    internal abstract partial class UnitCalls
    {

        internal SiteTrip TripSheet { get { return Trip.Sheet; } }
        internal SiteTrip TripEdit { get { Did = true; return Trip.Sheet; } }
        internal RulesConfig Cfg { get { return B.Cfg; } }
        internal int NumberOf(string name) { return Trip.Get(name); }

        internal void Number(string name, int v) { Trip.Set(name, v); Did = true; }
    }
}
