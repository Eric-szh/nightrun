using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal sealed class HurtTold
    {
        internal int Points;
        internal bool Gone;
        internal bool Hides;

        internal int Drain;

        internal Row Marks;
        internal AllyText Says;
        internal string Sound;

        internal int By;
        internal HitFrom From;
    }


    public sealed class HurtNote
    {
        public readonly string Source, Sound;

        public readonly string Look;
        public readonly AllyText Says;

        public readonly GiveAsk Give;

        public readonly string Motion;
        internal HurtNote(string source, AllyText says, string sound, string look = null, GiveAsk give = null, string motion = null) { Source = source; Says = says; Sound = sound; Look = look; Give = give; Motion = motion; }
        public override string ToString() { return Source + "/" + (Says != null ? Says.Key + "(" + string.Join(",", Says.Args) + ")" : "") + "/" + Sound + (Motion != null ? "/" + Motion : ""); }
    }


    internal sealed class OwnHurtAsk
    {
        internal const string Field = "on_hit";
        private const int Most = 2000;
        internal readonly Func<Row, Row> Fn;
        private readonly Dictionary<ulong, HurtTold> _known = new Dictionary<ulong, HurtTold>();

        internal OwnHurtAsk(Func<Row, Row> fn) { Fn = fn; }


        internal bool Known(ulong key, out HurtTold hit) { lock (_known) return _known.TryGetValue(key, out hit); }
        internal void Keep(ulong key, HurtTold hit)
        {
            lock (_known)
            {
                if (_known.Count >= Most) _known.Clear();
                _known[key] = hit;
            }
        }
    }





    internal static class OwnHurt
    {
        private const int MostPoints = 1000000;


        internal static bool Asks(Battle b, Unit t)
        {
            if (t == null || !t.IsAlly || t.Id == Battle.HeroId || b.IsOver) return false;
            AllyDef d = AllyRules.Of(b, t);
            return d != null && d.OnHit != null && !b.Guns.IsOff(d.OnHit) && (d.OnHitWhen == null || Equals(d.OnHitWhen.Now(d, b, t), true));
        }





        internal static HurtTold Ask(Battle b, Unit t, int points, in HitSource from, bool heal, bool real)
        {
            if (!Asks(b, t)) return null;
            AllyDef d = AllyRules.Of(b, t);
            Row facts = Facts(d, b, t, points, from, heal);
            ulong key = FireKey.Of(d.Source, d.Name, facts);
            HurtTold told;
            if (!real && d.OnHit.Known(key, out told)) return told;
            Row back;
            AuthorCalls.Enter();
            try { back = d.OnHit.Fn(facts); }
            catch (Exception e) { b.Guns.Failed(d.OnHit, d.What + "（" + OwnHurtAsk.Field + "）", e); return null; }
            finally { AuthorCalls.Leave(); }
            told = Read(d, b, t, back, heal);
            if (real && told != null) { told.By = from.By != null ? from.By.Id : 0; told.From = from.From; }
            if (!real) d.OnHit.Keep(key, told);
            return told;
        }

        private static Row Facts(AllyDef d, Battle b, Unit t, int points, in HitSource from, bool heal)
        {
            Row r = AllyRules.Facts(d, b, t);
            ((Row)r["who"])["hp"] = Ghosts.HpOf(t);
            var hits = new int[Math.Max(1, from.Pellets)];
            for (int i = 0; i < hits.Length; i++) hits[i] = Battle.Share(points, hits.Length, i);
            r["hits"] = hits;
            r["heal"] = heal;
            r["area"] = from.Area;
            r["pellets"] = from.Pellets > 0;
            r["from"] = ModStats.Snake(from.From.ToString());
            if (from.By != null) r["by"] = ModFacts.Person(b.Guns.Mods, d.Source, from.By);
            return r;
        }

        private static HurtTold Read(AllyDef d, Battle b, Unit t, Row back, bool heal)
        {
            if (back == null) return null;
            string what = d.What + "（" + OwnHurtAsk.Field + "）", points = heal ? "gain" : "lose";
            object v;
            int? n = back.TryGetValue(points, out v) ? ModRegistry.Whole(v) : null;
            if (n == null)
            {
                if (ModRegistry.First(what + points)) ModRegistry.Say(what, "交回的要写 " + points + "，一个整数；这一次照没写算");
                return null;
            }
            var h = new HurtTold { Points = Math.Max(0, Math.Min(MostPoints, n.Value)) };
            foreach (KeyValuePair<string, object> kv in back)
                switch (kv.Key)
                {
                    case "lose": case "gain": break;
                    case "gone":
                        h.Hides = !heal && kv.Value as string == "room";
                        h.Gone = h.Hides || !heal && kv.Value is bool && (bool)kv.Value;
                        break;
                    case "say": h.Says = kv.Value != null ? AllyFields.Line(kv.Value) : null; break;
                    case "sound": h.Sound = kv.Value as string; break;
                    case "drain":
                        if (Trials.Open(Trials.Options, "on_hit 的 drain", d.Source)) h.Drain = Math.Max(0, ModRegistry.Whole(kv.Value) ?? 0);
                        else if (ModRegistry.First(what + "drain")) ModRegistry.Say(what, Trials.Why("on_hit 的 drain") + "，不扣");
                        break;
                    case "states": h.Marks = MarksOf(d, b, what, kv.Value); break;
                    default: if (ModRegistry.First(what + kv.Key)) ModRegistry.Say(what, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            return h;
        }


        private static Row MarksOf(AllyDef d, Battle b, string what, object v)
        {
            Row all = ModRegistry.Table(v);
            if (all == null) return null;
            var r = new Row();
            foreach (KeyValuePair<string, object> kv in all)
            {
                ModStateDef s = b.Guns.Mods.StateOf(d.Source, kv.Key);
                if (s != null && s.On == StateOn.Unit) { Row vars = ModRegistry.Table(kv.Value); r[kv.Key] = vars != null ? new Row(vars) : null; }
                else if (ModRegistry.First(what + "状态" + kv.Key)) ModRegistry.Say(what, "states 里 " + kv.Key + " 不是你登记过的、挂在人身上的状态，不写");
            }
            return r;
        }


        internal static void Put(Battle b, Unit t, HurtTold h)
        {
            if (h == null || h.Marks == null) return;
            string source = AllyRules.Of(b, t).Source;
            foreach (KeyValuePair<string, object> kv in h.Marks)
            {
                ModStateDef d = b.Guns.Mods.StateOf(source, kv.Key);
                if (kv.Value == null) t.States.Drop(d.Id); else ModState.Write(t.States, d, (Row)kv.Value);
            }
        }


        internal static string MarksKey(Battle b, Unit t)
        {
            if (!Asks(b, t)) return null;
            AllyDef d = AllyRules.Of(b, t);
            return FireKey.Of(d.Source, d.Name, ModFacts.States(b.Guns.Mods, d.Source, t.States)).ToString("x");
        }


        internal static bool Leaves(Battle b, Unit by, Unit t, int toHp, int k)
        {
            HurtTold h = Ask(b, t, toHp, new HitSource(by, HitFrom.Gun, false, k), false, false);
            return h != null && h.Gone && h.Points < t.Hp;
        }


        internal static void Settle(Battle b, Unit t, HurtTold h)
        {
            if (h == null) return;
            Put(b, t, h);
            if (h.Drain > 0) { AllyPack p = AllyItems.PackOf(b, t); if (p != null) AllyItems.Drain(p, h.Drain); }
            if (h.Marks != null) RatTraitBattle.Struck(b, t, h.By, h.From);
            if (h.Says != null || h.Sound != null) b.EmitSaid(t, new HurtNote(AllyRules.Of(b, t).Source, h.Says, h.Sound));
            if (!h.Gone) return;
            if (h.Hides) AllyItems.Hide(b, t);
            AllyRules.GoHome(b, t);
        }


        internal static int Shown(Battle b, Unit t, int n, in HitSource from) { HurtTold h = Ask(b, t, n, from, false, false); return h != null ? h.Points : n; }


        internal static void Struck(Unit t, Unit credit, GunRef gun) { if (!t.IsAlly) StruckState.Note(t, credit, gun); }
    }
}
