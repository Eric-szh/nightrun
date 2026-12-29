using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal sealed class FoeOrder
    {

        internal enum What { Card, Dash, Devour }


        internal const string Dash = "dash", Devour = "devour", Walk = "move";

        internal int Who;
        internal What Kind;

        internal CardKind Card;
        internal bool Hold;

        internal int[] Cells = new int[0];

        internal int Target = -1;

        internal const int Width = 3;
        internal bool Plain { get { return Kind == What.Card && Card == CardKind.None; } }


        internal static string Write(List<FoeOrder> orders)
        {
            return string.Join(";", orders.ConvertAll(o => o.Who + "," + (int)o.Kind + "," + (int)o.Card + "," + (o.Hold ? 1 : 0) + (o.Cells.Length == 0 ? "" : "," + string.Join(",", Array.ConvertAll(o.Cells, x => x.ToString()))) + (o.Target < 0 ? "" : "," + o.Target)).ToArray());
        }

        internal static List<FoeOrder> Parse(string s)
        {
            var l = new List<FoeOrder>();
            if (string.IsNullOrEmpty(s)) return l;
            foreach (string one in s.Split(';'))
            {
                int[] n = Array.ConvertAll(one.Split(','), int.Parse);
                var o = new FoeOrder { Who = n[0], Kind = (What)n[1], Card = (CardKind)n[2], Hold = n[3] != 0, Cells = new int[(n.Length - 4) / Width * Width] };
                if (n.Length - 4 > o.Cells.Length) o.Target = n[n.Length - 1];
                Array.Copy(n, 4, o.Cells, 0, o.Cells.Length);
                l.Add(o);
            }
            return l;
        }


        internal string Name { get { return Kind == What.Dash ? Dash : Kind == What.Devour ? Devour : Card == CardKind.None ? "" : FoeCards.NameOf(Card) ?? CardTables.IdOf(Card); } }
    }


    public sealed class OrderState : UnitState
    {
        internal int Round { get; private set; }
        private int _kind, _card;
        private bool _hold;
        private int[] _cells = new int[0];

        public OrderState() { }
        internal OrderState(int round, FoeOrder o) { Round = round; _kind = (int)o.Kind; _card = (int)o.Card; _hold = o.Hold; _cells = o.Cells; }

        public override string Id { get { return "order"; } }
        public override Ends Ends { get { return Ends.Acted; } }
        public override bool Blank { get { return Round == 0; } }
        public override BattleState Copy() { return new OrderState { Round = Round, _kind = _kind, _card = _card, _hold = _hold, _cells = (int[])_cells.Clone() }; }

        public override void Visit(RecVisitor v)
        {
            Round = v.I("Round", Round);
            _kind = v.I("Kind", _kind);
            _card = v.I("Card", _card);
            _hold = v.B("Hold", _hold);
            _cells = v.IA("Cells", _cells) ?? new int[0];
        }


        internal static FoeOrder Of(Battle b, Unit u)
        {
            OrderState s = u.State<OrderState>();
            return s == null || s.Round != b.Round ? null : new FoeOrder { Who = u.Id, Kind = (FoeOrder.What)s._kind, Card = (CardKind)s._card, Hold = s._hold, Cells = s._cells };
        }

        internal static void Give(Battle b, Unit u, FoeOrder o)
        {
            u.States.Put(new OrderState(b.Round, o));
            if (o.Target >= 0 && !FoeTargets.IsCalled(b, u)) FoeTargets.Set(b, u, b.Find(o.Target));
        }


        internal static void Narrow(Battle b, Unit u, FoeOrder o, int[] cells) { Give(b, u, new FoeOrder { Kind = o.Kind, Card = o.Card, Hold = o.Hold, Cells = cells }); }
    }





    internal static class FoeOrders
    {



        internal static CardKind Drawn(Battle b, Unit u, CardState s, CardKind k, int at, HashSet<int> claimed)
        {
            FoeChoices choices = b.Running.Choices;
            if (choices != null) { choices.Cards(b, u, s, k, at); return k; }
            FoeOrder o = OrderState.Of(b, u);
            if (o == null) return k;
            if (o.Kind != FoeOrder.What.Card) { Refuse(b, u, o, "这回合出的是牌，不能选它"); return k; }
            int[] cells = Free(b, u, o.Cells, claimed);
            if (o.Card == CardKind.Walk) return StartWalk(b, u, s, o, k, at, cells);
            if (o.Card != CardKind.None && !(o.Card == k && at >= 0))
            {
                if (at < 0) { if (o.Card != k) { Refuse(b, u, o, "这回合没有牌可换"); return k; } }
                else if (!Swap(b, u, s, o.Card, k, at)) { Refuse(b, u, o, "不在剩下的牌里，或者现在用不上"); return k; }
                else k = o.Card;
            }
            if (cells.Length != o.Cells.Length) OrderState.Narrow(b, u, o, cells);
            return k;
        }


        private static bool Swap(Battle b, Unit u, CardState s, CardKind want, CardKind k, int at)
        {
            s.Pile.Insert(at, (int)k);
            int i = s.Pile.IndexOf((int)want);
            bool ok = i >= 0 && b.CanDraw(u, want);
            s.Pile.RemoveAt(ok ? i : at);
            return ok;
        }


        private static int[] Free(Battle b, Unit u, int[] cells, HashSet<int> claimed)
        {
            var l = new List<int>(cells.Length);
            for (int i = 0; i < cells.Length; i += FoeOrder.Width)
            {
                var p = new Pos(cells[i], cells[i + 1]);
                if (p == u.Pos || !claimed.Contains(b.Grid.Index(p))) for (int k = 0; k < FoeOrder.Width; k++) l.Add(cells[i + k]);
            }
            return l.Count == cells.Length ? cells : l.ToArray();
        }


        internal static void Refuse(Battle b, Unit u, FoeOrder o, string why)
        {
            Commanders.Tell(b, u, o.Name, why);
        }




        internal static bool Lands(Battle b, Unit u, CardDef c)
        {
            if (c.Mode != CardMode.Semi && c.Mode != CardMode.Lock) return false;
            return Array.IndexOf(OwnWay, c.Kind) < 0 && !(c.IsGun && b.ShootsGrenades(u));
        }

        private static readonly CardKind[] OwnWay = { CardKind.MercBackShot, CardKind.MercRelocate, CardKind.CartelInject };





        internal static void Land(Battle b, Unit u, CardDef c, Pos playerAt, ref Pos at, ref bool hits)
        {
            FoeOrder o = OrderState.Of(b, u);
            if (o == null || o.Kind != FoeOrder.What.Card || o.Cells.Length == 0) return;

            if (u.Cards == null || u.Cards.DrawnRound != b.Round || u.Cards.Drawn != (int)c.Kind || o.Card != CardKind.None && o.Card != c.Kind || u.Intent.MinHit || !Lands(b, u, c)) return;
            StopArea stop = b.CardStops(u, c, u.Intent.From, u.Intent.HasPlanAt ? u.Intent.PlanAt : playerAt, playerAt);
            Func<Pos, bool> lands = b.CardHitsFrom(u, c, playerAt);
            Pos? first = null, hit = null;
            for (int i = 0; i < o.Cells.Length && hit == null; i += FoeOrder.Width)
            {
                var p = new Pos(o.Cells[i], o.Cells[i + 1]);
                if (!stop.Has(b.Grid.Index(p))) continue;
                if (first == null) first = p;
                if (o.Hold) break;
                if (lands(p)) hit = p;
            }
            Pos? pick = hit ?? (o.Hold || !hits ? first : null);
            if (pick == null) return;
            at = pick.Value;
            hits = lands(at);
        }




        internal static StopArea WalkStops(Battle b, Unit u)
        {
            Pos you = b.TargetFor(u).Pos;
            return b.StopCells(u, b.CardMove(u, b.CardDefOf(u.Cards.Deck, CardKind.Walk)), -1, u.Pos, you, you);
        }

        private static CardKind StartWalk(Battle b, Unit u, CardState s, FoeOrder o, CardKind k, int at, int[] cells)
        {
            if (at < 0) { Refuse(b, u, o, "这回合没有牌可换"); return k; }
            string rooted = Battle.RootedWhy(u);
            if (rooted != null) { Refuse(b, u, o, rooted); return k; }
            StopArea stop = WalkStops(b, u);
            for (int i = 0; i < cells.Length; i += FoeOrder.Width)
            {
                var p = new Pos(cells[i], cells[i + 1]);
                if (!stop.Has(b.Grid.Index(p))) continue;
                s.Pile.Insert(at, (int)k);
                OrderState.Narrow(b, u, o, new[] { p.X, p.Y, -1 });
                return CardKind.Walk;
            }
            Refuse(b, u, o, "写的格一个都去不了");
            return k;
        }


        internal static bool ShowWalk(Battle b, Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            if (k != CardKind.Walk) return false;
            FoeOrder o = OrderState.Of(b, u);
            Unit p = b.TargetFor(u);
            int steps;
            Pos to = o != null && o.Cells.Length > 0 ? b.BestToward(u, new Pos(o.Cells[0], o.Cells[1]), b.CardMove(u, c), out steps) : u.Pos;
            u.Intent = new Intent { Kind = IntentKind.Relocate, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = to };
            claimed.Add(b.Grid.Index(to));
            return true;
        }


        internal static bool DoWalk(Battle b, Unit u, CardDef c)
        {
            if (c.Kind != CardKind.Walk) return false;
            b.EnemyMoveToward(u, u.Intent.Dest, b.CardMove(u, c));
            if (!u.Down && !b.IsOver) u.Facing = DirUtil.Toward(u.Pos, b.TargetFor(u).Pos, u.Facing);
            return true;
        }




        internal static int Dash(Battle b, Unit u, List<int> cells, int dest)
        {
            FoeChoices choices = b.Running.Choices;
            if (choices != null) { choices.Dash(b, u, cells); return dest; }
            FoeOrder o = OrderState.Of(b, u);
            if (o == null) return dest;
            if (!o.Plain && o.Kind != FoeOrder.What.Dash) { Refuse(b, u, o, "这回合只能窜开"); return dest; }
            for (int i = 0; i < o.Cells.Length; i += FoeOrder.Width)
            {
                int c = b.Grid.Index(new Pos(o.Cells[i], o.Cells[i + 1]));
                if (cells.Contains(c)) return c;
            }
            if (o.Cells.Length > 0) Refuse(b, u, o, "写的格一个都去不了");
            return dest;
        }


        internal static void Devour(Battle b, Unit u, List<MeleeBrain.Prey> cells, ref MeleeBrain.Prey at)
        {
            FoeChoices choices = b.Running.Choices;
            if (choices != null) { choices.Devour(b, u, cells); return; }
            FoeOrder o = OrderState.Of(b, u);
            if (o == null) return;
            if (!o.Plain && o.Kind != FoeOrder.What.Devour) { Refuse(b, u, o, "这回合只能吞食"); return; }
            for (int i = 0; i < o.Cells.Length; i += FoeOrder.Width)
            {
                int c = b.Grid.Index(new Pos(o.Cells[i], o.Cells[i + 1])), who = o.Cells[i + 2];
                int n = cells.FindIndex(x => x.Cell == c && (who < 0 || x.Rat.Id == who));
                if (n < 0) continue;
                at = cells[n];
                return;
            }
            if (o.Cells.Length > 0) Refuse(b, u, o, "写的格一个都去不了");
        }
    }




    internal sealed class FoeChoices
    {

        private readonly HashSet<int> _who;

        internal readonly Dictionary<int, List<Dictionary<string, object>>> Of = new Dictionary<int, List<Dictionary<string, object>>>();

        private FoeChoices(HashSet<int> who) { _who = who; }


        internal static FoeChoices Read(Battle b, HashSet<int> who)
        {
            var c = new FoeChoices(who);
            Battle sim = b.PlanningCopy();
            sim.Running.Choices = c;
            sim.PlanFoes();
            return c;
        }

        internal void Cards(Battle b, Unit u, CardState s, CardKind k, int at)
        {
            if (!_who.Contains(u.Id)) return;
            var kinds = new List<CardKind> { k };
            if (at >= 0)
            {
                foreach (int x in s.Pile) if (!kinds.Contains((CardKind)x) && b.CanDraw(u, (CardKind)x)) kinds.Add((CardKind)x);
                kinds.Add(CardKind.Walk);
            }
            var spots = new Spots(b, u);
            foreach (CardKind x in kinds)
            {
                string name = FoeCards.NameOf(x);
                CardDef c = b.CardDefOf(s.Deck, x);
                if (name == null || c == null) continue;
                var cells = new List<Dictionary<string, object>>();
                if (x == CardKind.Walk) spots.Add(cells, FoeOrders.WalkStops(b, u), q => false);
                else if (FoeOrders.Lands(b, u, c)) spots.Add(cells, b.CardStops(u, c, u.Pos, spots.You, spots.You), b.CardHitsFrom(u, c, spots.You));
                Put(u, name, cells);
            }
        }

        internal void Dash(Battle b, Unit u, List<int> cells)
        {
            if (!_who.Contains(u.Id)) return;
            var spots = new Spots(b, u);
            int[] dist = b.Grid.Flood(u.Pos, b.WallsFor(u, b.IsOccupied), b.MoveOf(u), null);
            Put(u, FoeOrder.Dash, cells.ConvertAll(i => spots.At(i, dist[i], false)));
        }

        internal void Devour(Battle b, Unit u, List<MeleeBrain.Prey> cells)
        {
            if (!_who.Contains(u.Id)) return;
            var spots = new Spots(b, u);
            Put(u, FoeOrder.Devour, cells.ConvertAll(x =>
            {
                Dictionary<string, object> d = spots.At(x.Cell, x.Steps, false);
                d["target"] = x.Rat.Id;
                return d;
            }));
        }

        private void Put(Unit u, string card, List<Dictionary<string, object>> cells)
        {
            List<Dictionary<string, object>> l;
            if (!Of.TryGetValue(u.Id, out l)) Of[u.Id] = l = new List<Dictionary<string, object>>();
            l.Add(new Dictionary<string, object>(2) { { "card", card }, { "cells", cells.ToArray() } });
        }


        private sealed class Spots
        {
            private readonly Battle _b;
            private readonly Unit _u, _you;
            private readonly Dictionary<int, bool> _cover = new Dictionary<int, bool>(), _seen = new Dictionary<int, bool>();
            internal Pos You { get { return _you.Pos; } }

            internal Spots(Battle b, Unit u) { _b = b; _u = u; _you = b.TargetFor(u); }

            internal void Add(List<Dictionary<string, object>> into, StopArea stop, Func<Pos, bool> hits)
            {
                for (int i = 0; i < stop.Dist.Length; i++) if (stop.Has(i)) into.Add(At(i, stop.Dist[i], hits(_b.Grid.At(i))));
            }

            internal Dictionary<string, object> At(int i, int steps, bool hits)
            {
                Pos q = _b.Grid.At(i);
                bool cover, seen;
                if (!_cover.TryGetValue(i, out cover)) _cover[i] = cover = _b.ShotCover(_you, _you.Pos, q, _u) > 0;
                if (!_seen.TryGetValue(i, out seen)) _seen[i] = seen = _b.CanSee(_you.Pos, q);
                return new Dictionary<string, object>(7) { { "x", q.X }, { "y", q.Y }, { "steps", steps }, { "hits", hits }, { "cover", cover }, { "seen", seen } };
            }
        }
    }
}
