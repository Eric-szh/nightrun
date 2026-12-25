using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    internal sealed class HurtTold
    {
        internal int Points;
        internal bool Gone;

        internal Row Marks;
        internal AllyText Says;
        internal string Sound;
    }


    public sealed class HurtNote
    {
        public readonly string Source, Sound;

        public readonly string Look;
        public readonly AllyText Says;
        internal HurtNote(string source, AllyText says, string sound, string look = null) { Source = source; Says = says; Sound = sound; Look = look; }
        public override string ToString() { return Source + "/" + (Says != null ? Says.Key + "(" + string.Join(",", Says.Args) + ")" : "") + "/" + Sound; }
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
            return d != null && d.OnHit != null && !b.Guns.IsOff(d.OnHit);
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
                    case "gone": h.Gone = !heal && kv.Value is bool && (bool)kv.Value; break;
                    case "say": h.Says = kv.Value != null ? AllyFields.Line(kv.Value) : null; break;
                    case "sound": h.Sound = kv.Value as string; break;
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
                if (s != null && !s.Room) { Row vars = ModRegistry.Table(kv.Value); r[kv.Key] = vars != null ? new Row(vars) : null; }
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


        internal static bool Fells(Battle b, Unit by, Unit t, int cut, int shots)
        {
            Unit g = t;
            for (int i = 0; i < shots && g.Hp > 0; i++) g = AttackResolver.GhostAfter(b, by, g, cut, 0, false, 0);
            return g.Hp <= 0;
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
            if (h.Says != null || h.Sound != null) b.EmitSaid(t, new HurtNote(AllyRules.Of(b, t).Source, h.Says, h.Sound));
            if (!h.Gone) return;
            AllyRules.TakeBack(b, t);
            b.Emit(EventType.AllyTaken, t.Id, Battle.RoomUnit, 0, t.Pos, t.Pos);
        }


        internal static int Shown(Battle b, Unit t, int n, in HitSource from) { HurtTold h = Ask(b, t, n, from, false, false); return h != null ? h.Points : n; }


        internal static void Struck(Unit t, Unit credit) { if (!t.IsAlly) StruckState.Note(t, credit); }




        internal static int Shown(Battle b, Unit by, Unit t, int hurt, HitFrom from, bool area, int pellets)
        {
            if (!Asks(b, t)) return hurt;
            int lose = b.PelletLifeLoss(by != null && by.IsAlly ? by : null, t, hurt);
            HurtTold h = Ask(b, t, lose, new HitSource(by, from, area, pellets), false, false);
            return h != null ? h.Points : lose;
        }
    }
}
