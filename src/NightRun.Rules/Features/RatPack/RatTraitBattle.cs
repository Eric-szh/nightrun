using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;






    public static class RatTraitBattle
    {
        private const string Rats = "nightrun:rats", SumName = "rat_sum", SumId = "nightrun:" + SumName;


        internal static void Count(Battle b)
        {
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (AllyRules.IsFriend(u) && (!u.Escaped || Owes(u))) Count(b, u);
            }
        }


        public static int CountOf(Battle b, Unit u, TraitDef t)
        {
            ModState s = u.States.Find(b.Guns.Mods.StateOf(t.Source, t.Name).Id);
            return s != null ? s.Get("count") ?? 0 : 0;
        }


        private static bool Owes(Unit u) { ModState s = u.States.Find(SumId); return s != null && (s.Get("way") ?? 0) != 0; }

        private static void Count(Battle b, Unit u)
        {
            ModState rats = u.States.Find(Rats);
            int[] tr = rats != null ? rats.List("tr") : null;
            if (tr == null || tr.Length == 0) return;
            ModBook book = b.Guns.Mods;
            TraitDef[] traits = book.Traits;
            int[] hp = rats.List("hp");
            int alive = 0;
            foreach (int h in hp) if (h > 0) alive++;
            int[] counts = RatPackLink.Counts(traits.Length, tr, hp);

            ModState had = u.States.Find(SumId);
            int by = had != null ? had.Get("by") ?? 0 : 0, way = had != null ? had.Get("way") ?? 0 : 0;
            int[] lost = had != null ? had.List("lost") : null;

            for (int i = 0; i < traits.Length; i++)
            {
                ModStateDef d = book.StateOf(traits[i].Source, traits[i].Name);
                ModState s = u.States.Find(d.Id);
                int old = s != null ? s.Get("count") ?? 0 : 0, n = counts[i];
                if (n == old) continue;
                if (n == 0) u.States.Drop(d.Id); else ModState.Write(u.States, d, new Row(1) { { "count", n } });
            }

            AllyPack pack = AllyItems.PackOf(b, u);

            AllyPlacedState placed = (pack != null && AllyItems.IsPart(u) ? AllyItems.UnitOf(b, pack) ?? u : u).State<AllyPlacedState>();
            bool fresh = placed != null && placed.Round == b.Round && (pack == null || pack.ApRound == 0);
            int[] sum = RatPackLink.Sum(traits, counts, alive, fresh);
            ModStateDef def = book.StateOf("nightrun", SumName);
            ModState.Write(u.States, def, new Row { { "damage", sum[0] }, { "bleed", sum[1] }, { "turns", sum[2] }, { "cells", sum[3] }, { "fresh", fresh ? 1 : 0 }, { "by", 0 }, { "way", 0 }, { "lost", new int[0] } });


            if (way == 0) return;
            for (int i = 0; i < lost.Length && !b.IsOver; i++)
                if (lost[i] > 0 && traits[i].OnDeath != null) new TraitDeathCalls(b, traits[i], u, b.Find(by), lost[i], (HitFrom)(way - 1)).Run();
        }





        internal static void Struck(Battle b, Unit t, int by, HitFrom way)
        {
            ModState s = t.States.Find(SumId), rats = t.States.Find(Rats);
            if (s == null || rats == null) return;
            TraitDef[] traits = b.Guns.Mods.Traits;
            int[] now = RatPackLink.Counts(traits.Length, rats.List("tr"), rats.List("hp"));
            var lost = new int[traits.Length];
            for (int i = 0; i < traits.Length; i++) lost[i] = CountOf(b, t, traits[i]) - now[i];
            s.Note(by, (int)way + 1);
            ModState.Write(t.States, b.Guns.Mods.StateOf("nightrun", SumName), new Row(1) { { "lost", lost } });
        }


        internal static void Placed(Unit u)
        {
            ModState s = u.States.Find(SumId);
            if (s != null) s.Note(0, 0);
        }
    }


    internal sealed class TraitDeathCalls : UnitCalls
    {
        private readonly TraitDef _d;
        private readonly Unit _u, _by;
        private readonly int _dead;
        private readonly HitFrom _way;

        internal TraitDeathCalls(Battle b, TraitDef d, Unit u, Unit by, int dead, HitFrom way) : base(b) { _d = d; _u = u; _by = by; _dead = dead; _way = way; }

        protected override string Source { get { return _d.Source; } }
        protected override string Whose { get { return _d.What; } }
        protected override Unit Doer { get { return _u; } }
        protected override int TellNo { get { return 0; } }
        protected override void Acting() { }
        protected override bool LastBlow(Unit u) { return u == _u; }

        internal void Run()
        {
            ModBook book = B.Guns.Mods;
            var ctx = new Row
            {
                { "actor", ModFacts.Person(book, _d.Source, _u) }, { "round", B.Round }, { "room", ModFacts.States(book, _d.Source, B.States) },
                { "dead", _dead }, { "way", ModStats.Snake(_way.ToString()) }, { "near", _by != null && B.Grid.Adjacent(_u.Pos, _by.Pos) },
            };
            if (_by != null) ctx["by"] = ModFacts.Person(book, _d.Source, _by);
            Fill(ctx);
            Exception thrown = Guard(() => _d.OnDeath(ctx));
            if (Stopped) Say("动作调得太多，停在这里");
            else if (thrown != null) ModRegistry.Say(_d.What, "on_death 出错：" + thrown.GetType().Name + " " + thrown.Message);
        }
    }
}
