using System;
using System.Collections.Generic;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{

    internal sealed class TargetRule
    {
        internal readonly string Source, Name;
        internal string What { get { return Source + " 的 " + Name; } }

        private string[] _foes;

        private FoeTier[] _tiers;

        private bool _led;

        internal int Order { get; private set; }
        internal readonly Func<Row, object> Pick;

        private TargetRule(string source, string name, Func<Row, object> pick) { Source = source; Name = name; Pick = pick; }

        internal static TargetRule Make(string source, string name, Row options, Func<Row, object> pick)
        {
            string what = source + " 的 " + name;
            if (pick == null) { ModRegistry.Say(what, "没给函数，不收"); return null; }
            var r = new TargetRule(source, name, pick);
            foreach (KeyValuePair<string, object> kv in options ?? new Row())
                switch (kv.Key)
                {
                    case "foes":
                        r._foes = Commander.ReadFoes(what, kv.Value);
                        if (r._foes.Length == 0) { ModRegistry.Say(what, "foes 写了却一种都不剩，不收"); return null; }
                        break;
                    case "tiers":
                        var tiers = new List<FoeTier>();
                        foreach (string s in Commander.Names(kv.Value))
                        {
                            FoeTier t = FoeTiers.Called(s);
                            if (t == null) ModRegistry.Say(what, "没有 " + s + " 这一档，丢掉；只有 " + string.Join("、", FoeTiers.Names()));
                            else tiers.Add(t);
                        }
                        if (tiers.Count == 0) { ModRegistry.Say(what, "tiers 写了却一档都不剩，不收"); return null; }
                        r._tiers = tiers.ToArray();
                        break;
                    case "led":
                        if (kv.Value is bool) r._led = (bool)kv.Value; else ModRegistry.Say(what, "led 要 true 或 false，不看它");
                        break;
                    case "order":
                        int? n = ModRegistry.Whole(kv.Value);
                        if (n == null) ModRegistry.Say(what, "order 要整数，不看它"); else r.Order = n.Value;
                        break;
                    default: ModRegistry.Say(what, "没有 " + kv.Key + " 这一项，不看它"); break;
                }
            return r;
        }

        internal bool Covers(Battle b, Unit u)
        {
            return (!_led || b.LeaderOf(u) != null) && (_foes == null || Array.IndexOf(_foes, MapFoes.CalledOf(u)) >= 0) && (_tiers == null || Array.IndexOf(_tiers, FoeTiers.Of(u)) >= 0);
        }
    }





    public sealed class AimState : UnitState
    {
        internal int Who { get; private set; }

        internal string Why { get; private set; }
        internal string By { get; private set; }

        public AimState() { Who = -1; }
        internal AimState(int who, string by, string why) { Who = who; By = by; Why = why; }

        public override string Id { get { return "aim_at"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Who < 0; } }
        public override BattleState Copy() { return new AimState(Who, By, Why); }
        public override void Visit(RecVisitor v)
        {
            Who = v.I("Who", Who);
            By = v.S("By", By);
            Why = v.S("Why", Why);
        }

        internal static void On(Unit u, AimState s) { u.States.Put(s); }
        internal static void Off(Unit u) { u.States.Drop<AimState>(); }
    }


    public sealed class CalledState : UnitState
    {
        internal int Who { get; private set; }
        internal int Until { get; private set; }
        internal string By { get; private set; }
        internal string Why { get; private set; }

        public CalledState() { Who = -1; }

        internal static void Forget(Unit u, Unit who)
        {
            CalledState s = u.State<CalledState>();
            if (s != null && s.Who == who.Id) Off(u);
        }

        internal static void On(Unit u, CalledState s) { u.States.Put(s); }
        internal static void Off(Unit u) { u.States.Drop<CalledState>(); }

        internal CalledState(int who, int until, string by, string why) { Who = who; Until = until; By = by; Why = why; }

        public override string Id { get { return "called_at"; } }
        public override Ends Ends { get { return Ends.Room; } }
        public override bool Blank { get { return Who < 0; } }
        public override BattleState Copy() { return new CalledState(Who, Until, By, Why); }
        public override void Visit(RecVisitor v)
        {
            Who = v.I("Who", Who);
            Until = v.I("Until", Until);
            By = v.S("By", By);
            Why = v.S("Why", Why);
        }
    }





    public static class FoeTargets
    {



        internal static Unit Of(Battle b, Unit u)
        {
            return Locked(b, u) ?? Nearest(b, u, null) ?? b.Hero;
        }

        private static Unit Locked(Battle b, Unit u)
        {
            AimState s = u != null ? u.State<AimState>() : null;
            Unit t = s != null ? b.Find(s.Who) : null;
            return t != null && Standing(t) ? t : null;
        }

        private static bool Standing(Unit t) { return t.IsAlly && !t.Down; }


        private static Unit Nearest(Battle b, Unit u, List<Unit> among)
        {
            Unit best = null;
            int bestD = int.MaxValue;
            List<Unit> from = among ?? b.Units;
            for (int i = 0; i < from.Count; i++)
            {
                Unit a = from[i];
                if (!Standing(a)) continue;
                int d = u != null ? b.Grid.Distance(u.Pos, a.Pos) : 0;
                if (d < bestD) { best = a; bestD = d; }
            }
            return best;
        }


        public static bool WhyOf(Battle b, Unit u, out string source, out string key)
        {
            AimState s = Locked(b, u) != null ? u.State<AimState>() : null;
            source = s != null ? s.By : null;
            key = s != null ? s.Why : null;
            return !string.IsNullOrEmpty(key);
        }




        internal static void ChooseAll(Battle b)
        {
            var sim = new Trial(b);
            List<Unit> lost = b.Units.FindAll(u => u.State<AimState>() != null && ToUnleash(b, u) && !Charging(b, u));
            foreach (Unit u in b.Units) if (!u.IsAlly && !Charging(b, u)) AimState.Off(u);
            foreach (bool leads in new[] { true, false })
                foreach (Unit u in b.Units) if (!u.IsAlly && FoeTiers.Of(u).Leads == leads && !Charging(b, u)) Choose(b, u, sim);
            foreach (Unit u in lost) Repoint(b, u);
        }


        private static bool Charging(Battle b, Unit u) { return ToUnleash(b, u) && Locked(b, u) != null; }

        private static bool ToUnleash(Battle b, Unit u) { return u.Cards != null && u.Cards.WindUp != 0 && u.Cards.WindUpRound == b.Round - 1; }


        internal static void BeforePlan(Battle b, Unit u, PlanWhen when)
        {
            if (when == PlanWhen.Extra) Choose(b, u);
            else if (when == PlanWhen.Rush || when == PlanWhen.Again && u.Id != b.AlarmRunnerId) Keep(b, u);
        }


        private static void Keep(Battle b, Unit u) { if (Locked(b, u) == null) Choose(b, u); }


        internal static void Choose(Battle b, Unit u)
        {
            int was = PinnedState.AimOf(u);
            Choose(b, u, new Trial(b));
            PinnedState.Rechosen(u, was);
        }


        internal static void Set(Battle b, Unit u, Unit at, string by = null, string why = null)
        {
            if (at != null && Picks(u) && Ours(b).Count > 1 && Can(b, u).Contains(at)) AimState.On(u, new AimState(at.Id, by, why));
        }





        internal static bool Call(Battle b, Unit u, Unit at, int rounds, string by, string why, out bool already)
        {
            already = at != null && Picks(u) && Locked(b, u) == at && !Longer(b, u, at, b.Round + rounds - 1);
            if (already) return false;
            Set(b, u, at, by, why);
            if (at == null || Locked(b, u) != at || !Picks(u)) return false;
            CalledState.On(u, new CalledState(at.Id, b.Round + rounds - 1, by, why));
            if (u.Intent.Kind == IntentKind.None) return true;
            if (Spent(u)) u.Intent.TargetId = at.Id; else Reaim(b, u);
            return true;
        }


        private static bool Longer(Battle b, Unit u, Unit at, int until)
        {
            CalledState s = u.State<CalledState>();
            if (s != null && s.Who == at.Id) return until > s.Until;
            return until > b.Round || s != null && s.Until > b.Round;
        }


        internal static bool IsCalled(Battle b, Unit u) { return Called(b, u, Can(b, u)) != null; }


        private static AimState Called(Battle b, Unit u, List<Unit> can)
        {
            CalledState s = u.State<CalledState>();
            if (s == null) return null;
            if (s.Until < b.Round) { CalledState.Off(u); return null; }
            if (can.Exists(t => t.Id == s.Who)) return new AimState(s.Who, s.By, s.Why);
            Unit at = b.Find(s.Who);
            if (at == null || at.Down || at.Escaped) CalledState.Off(u);
            return null;
        }





        internal static void Refresh(Battle b, Unit u, bool acting = false)
        {
            if (u.State<AimState>() == null || Locked(b, u) != null) return;
            IntentKind k = u.Intent.Kind;
            if (acting && !Follows(k)) return;
            Choose(b, u);
            if (acting) { b.Replan(u, true); return; }
            if (k == IntentKind.None) return;
            if (Spent(u)) { u.Intent.TargetId = Of(b, u).Id; return; }
            Reaim(b, u);
        }


        internal static bool Follows(IntentKind k) { return k == IntentKind.Pursue || k == IntentKind.LockOn || k == IntentKind.Snatch || k == IntentKind.Fire || k == IntentKind.Reposition; }


        internal static void Reaim(Battle b, Unit u)
        {
            CardState s = u.Cards;
            if (s != null)
            {
                if (s.GrenadeRound == b.Round) s.GrenadeRound = 0;
                if (s.WindUpRound == b.Round && s.WindUp != (int)CardKind.RatSwarm) { s.WindUp = 0; s.WindUpCells = null; }
            }
            Repoint(b, u);
            b.Replan(u);
        }


        private static void Repoint(Battle b, Unit u)
        {
            CardDef c = ToUnleash(b, u) ? b.CardDefOf(u.Cards.Deck, (CardKind)u.Cards.WindUp) : null;
            if (c == null || !Battle.FollowsAim(c)) return;
            u.Cards.WindUpAt = Of(b, u).Pos;
            u.Cards.WindUpCells = b.ComputeWindUp(u, c, u.Cards.WindUpAt);
        }


        private static bool Spent(Unit u)
        {
            CardKind k = u.Intent.Card;
            if (k != CardKind.MercWatch && k != CardKind.MercGuard && k != CardKind.MercGuardTwo) return false;
            CardState s = u.Cards;
            return u.Intent.Kind == IntentKind.Wait || k == CardKind.MercGuardTwo && s != null && (s.Line2 == null || s.WindUpCells == null || s.WindUpCells.Count == 0);
        }

        internal static void RefreshAll(Battle b)
        {
            for (int i = 0; i < b.Units.Count; i++) if (!b.Units[i].IsAlly) Refresh(b, b.Units[i]);
        }


        internal static void Hold(Battle b)
        {
            foreach (Unit u in b.Units)
                if (Picks(u) && u.Intent.Kind != IntentKind.None && u.State<AimState>() == null) AimState.On(u, new AimState(Of(b, u).Id, null, null));
        }




        private static bool Picks(Unit u)
        {
            return !u.IsAlly && !u.Down && (u.Mood == Mood.Hostile || u.Pest) && u.StunTurns <= 0 && !u.Panicked;
        }

        private static List<Unit> Ours(Battle b) { return b.Units.FindAll(Standing); }


        private static List<Unit> Can(Battle b, Unit u)
        {
            List<Unit> can = Ours(b);
            if (Battle.Rooted(u))
            {
                List<Unit> near = can.FindAll(t => PinRules.Reaches(b, u, t));
                return near.Count > 0 ? near : can;
            }
            if (OnlyRobs(b, u) && can.Exists(t => AllyRules.Robbable(b, t))) can.RemoveAll(t => !AllyRules.Robbable(b, t));
            return can;
        }

        private static void Choose(Battle b, Unit u, Trial sim)
        {
            AimState.Off(u);
            if (!Picks(u) || Ours(b).Count < 2) return;
            List<Unit> can = Can(b, u);
            AimState pick = Called(b, u, can);
            if (pick == null && can.Count > 1)
                foreach (TargetRule r in b.Guns.Mods.TargetRules)
                    if (r.Covers(b, u) && (pick = Ask(b, u, can, r, sim)) != null) break;
            AimState.On(u, pick ?? new AimState(Nearest(b, u, can).Id, null, null));
        }


        private static Unit Next(Battle b, Unit leader, Trial sim)
        {
            AimState was = leader.State<AimState>();
            if (was == null || Locked(b, leader) != null) return Of(b, leader);
            Choose(b, leader, sim);
            Unit t = Of(b, leader);
            AimState.On(leader, was);
            return t;
        }


        private static bool OnlyRobs(Battle b, Unit u)
        {
            CardState s = u.Cards;
            FoeOrder o = OrderState.Of(b, u);
            if (s != null && o != null && o.Card != CardKind.None) return Robs(b.CardDefOf(s.Deck, o.Card));
            if (s != null && s.DrawnRound == b.Round && s.Drawn != 0) return Robs(b.CardDefOf(s.Deck, (CardKind)s.Drawn));
            bool any = false;
            foreach (CardKind k in b.DeckList(u))
            {
                CardDef c = b.CardDefOf(u.Cards.Deck, k);
                if (Robs(c)) any = true;
                else if (c != null && c.Attacks) return false;
            }
            return any;
        }

        private static bool Robs(CardDef c) { return c != null && (c.Fx & (CardFx.Steal | CardFx.Disarm)) != 0; }


        private static AimState Ask(Battle b, Unit u, List<Unit> can, TargetRule r, Trial sim)
        {
            if (b.Guns.IsOff(r)) return null;
            object back;
            Row facts = Facts(b, u, can, r, sim);
            AuthorCalls.Enter();
            try { back = r.Pick(facts); }
            catch (Exception e) { b.Guns.Failed(r, r.What, e); return null; }
            finally { AuthorCalls.Leave(); }
            if (back == null) return null;
            var d = back as Row;
            object who = back, why = null;
            if (d != null) { d.TryGetValue("target", out who); d.TryGetValue("why", out why); }
            int? id = ModRegistry.Whole(who);
            if (id == null || !can.Exists(t => t.Id == id.Value))
            {
                if (ModRegistry.First(r.What + "打不了")) ModRegistry.Say(r.What, "交回的 target 要写 targets 里给的编号，这一次不算");
                return null;
            }
            if (why != null && !(why is string) && ModRegistry.First(r.What + "why")) ModRegistry.Say(r.What, "why 要字表键，不写它");
            return new AimState(id.Value, r.Source, why as string);
        }




        private static Row Facts(Battle b, Unit u, List<Unit> can, TargetRule r, Trial sim)
        {
            ModBook book = b.Guns.Mods;
            Row foe = FoeRow(b, u, r.Source);
            Unit leader = b.LeaderOf(u);
            foe["leader"] = leader != null ? leader.Id : -1;
            foe["leader_affix"] = leader != null && FoeTiers.Of(leader).Affixes ? leader.Affix : 0;
            foe["leader_target"] = leader != null ? Next(b, leader, sim).Id : -1;
            PinnedState pin = u.State<PinnedState>();
            var targets = new List<Row>();
            foreach (Unit t in can)
            {
                Row d = ModFacts.Person(book, r.Source, t);
                d["dist"] = b.Grid.Distance(u.Pos, t.Pos);
                FoeAimGuess o = sim.Of(u, t);
                d["kill"] = o.Kill;
                d["reach"] = o.Reach;
                d["hit"] = o.Hit;
                d["cover"] = o.Cover;
                d["holding"] = pin != null && pin.LeftOf(t.Id) > 0;
                targets.Add(d);
            }
            return new Row(4) { { "round", b.Round }, { "room", ModFacts.States(book, r.Source, b.States) }, { "foe", foe }, { "targets", targets.ToArray() } };
        }


        internal static Row FoeRow(Battle b, Unit u, string source)
        {
            Row foe = ModFacts.Person(b.Guns.Mods, source, u);
            WeaponSpec w = u.Gun != null ? u.Gun.Weapon : null;
            foe["foe"] = MapFoes.CalledOf(u) ?? "";
            foe["tier"] = FoeTiers.Of(u).Name;
            foe["affix"] = FoeTiers.Of(u).Affixes ? u.Affix : 0;
            foe["gun_class"] = w == null ? "" : b.Cfg.Class(w.Kind).Mark ?? "";
            foe["shots"] = w == null ? 0 : w.ShotsPerAction;
            foe["loaded"] = w == null ? 0 : u.Gun.Loaded;
            foe["fires"] = Battle.GunHasRounds(u);
            return foe;
        }


        private struct FoeAimGuess { internal bool Reach, Kill, Cover; internal int Hit; }


        private sealed class Trial
        {
            private readonly Battle _b;
            private Battle _sim;

            private readonly Dictionary<long, FoeAimGuess> _done = new Dictionary<long, FoeAimGuess>();
            internal Trial(Battle b) { _b = b; }

            internal FoeAimGuess Of(Unit u, Unit t)
            {
                long key = ((long)u.Id << 32) | (uint)t.Id;
                FoeAimGuess o;
                if (_done.TryGetValue(key, out o)) return o;
                o.Kill = Fells(u, t, ref o);
                return _done[key] = o;
            }






            private bool Fells(Unit u, Unit t, ref FoeAimGuess o)
            {
                if (_sim == null) _sim = _b.PlanningCopy();
                Unit me = _sim.Find(u.Id), him = _sim.Find(t.Id);
                AimState.On(me, new AimState(him.Id, null, null));
                me.Intent = new Intent();
                int hurt = 0;
                if (Battle.GunHasRounds(me))
                {
                    Pos was = me.Pos;
                    me.Pos = Stand(me, him, false);
                    ShotPreview v = _sim.PreviewEnemyShot(me);
                    if (v.Visible && v.Chance <= 0 && !v.Grenade)
                    {
                        me.Pos = was;
                        me.Pos = Stand(me, him, true);
                        v = _sim.PreviewEnemyShot(me);
                    }

                    o.Cover = v.Visible && v.Fan == null ? v.CoverPenalty > 0 : !Battle.HasAffix(me, EliteAffix.Pierce) && _sim.ShotCover(me, me.Pos, him.Pos, him) > 0;
                    me.Pos = was;
                    if (v.Visible && v.Loaded && !v.Jammed && v.Chance > 0)
                    {
                        o.Reach = true;
                        o.Hit = v.Chance;
                        if (v.Fan == null && !v.Grenade) return AttackMath.Fells(_sim, me, him, v.Damage - v.OwnPart, Math.Max(1, v.Shots));
                        hurt = v.Damage * Math.Max(1, v.Shots);
                    }
                }
                else if (!(me.JustBit && me.DashesAfterBite) && Near(me, him)) 
                {
                    o.Reach = true;
                    o.Hit = _sim.EnemyMeleeOdds(me, 0, him).P;
                    hurt = _sim.EnemyMeleeDamage(me, him);
                }
                return AttackMath.Fells(_sim, him, hurt);
            }


            private Pos Stand(Unit me, Unit him, bool close)
            {
                if (!close && _sim.CanShoot(me, me.Pos, him.Pos)) return me.Pos;
                int[] dist = _sim.Grid.Flood(me.Pos, _sim.IsOccupied, _sim.MoveOf(me), null);
                int best = -1;
                for (int i = 0; i < dist.Length; i++)
                    if (dist[i] > 0 && (best < 0 || (close ? _sim.Grid.Distance(_sim.Grid.At(i), him.Pos) < _sim.Grid.Distance(_sim.Grid.At(best), him.Pos) : dist[i] < dist[best])) && _sim.CanShoot(me, _sim.Grid.At(i), him.Pos)) best = i;
                return best < 0 ? me.Pos : _sim.Grid.At(best);
            }

            private bool Near(Unit me, Unit him)
            {
                if (_sim.Grid.Adjacent(me.Pos, him.Pos)) return true;
                int[] dist = _sim.Grid.Flood(me.Pos, _sim.IsOccupied, _sim.MoveOf(me), null);
                for (int i = 0; i < dist.Length; i++) if (dist[i] >= 0 && _sim.Grid.Adjacent(_sim.Grid.At(i), him.Pos)) return true;
                return false;
            }
        }
    }
}
