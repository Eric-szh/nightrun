using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;


    public static class LockedBoxes
    {

        public static LockedBox LockedBoxOf(this Battle b, int container)
        {
            LockedBoxState s = b.States.Get<LockedBoxState>();
            return s != null ? s.Find(container) : null;
        }


        public static LockedBoxKind KindOf(this Battle b, LockedBox x) { return b.Guns.Mods.LockedBoxOf(x.KindId); }


        public static bool StillLocked(this Battle b, LockedBox x) { LockedBoxKind k = b.KindOf(x); return k != null && x.Layer < k.Layers.Length; }


        public static bool HasToolFor(this Battle b, LockedBox x, LockPart part) { return b.States.Get<LockedBoxState>().Has(ToolFor(b.KindOf(x), part)); }


        public static string ToolFor(LockedBoxKind k, LockPart part)
        {
            switch (part.Kind)
            {
                case LockPartKind.Screw: case LockPartKind.Lock: return k.Screwdriver;
                case LockPartKind.Wire: return k.Cutter;
                default: return "";
            }
        }


        public static string WhyNotOpen(this Battle b, int container)
        {
            LockedBox x;
            return ActionDesk.LockedWhy(b, b.Player, container, out x);
        }


        public static Battle.AlertPreview PryAlert(this Battle b, LockedBox x)
        {
            LockedBoxKind k = b.KindOf(x);
            return b.HasCrowbar && b.Grid.Adjacent(b.Player.Pos, x.At) ? b.PreviewPryAlert(k.Noise) : new Battle.AlertPreview();
        }


        public static bool OutOfApToTakeApart(this Battle b) { return b.Hero.AP < b.ChoreCost; }


        internal static bool FreeStepLeft(Battle b, Unit u)
        {
            LockedBoxState s = b.States.Get<LockedBoxState>();
            if (s == null || !b.IsYou(u)) return false;
            foreach (LockedBox x in s.All) if (x.StepsLeft(b.Round) > 0 && b.StillLocked(x) && b.Grid.Adjacent(u.Pos, x.At)) return true;
            return false;
        }





        public static bool MayResumeTakingApart(this Battle b, int container, int since)
        {
            if (b.InvestigatorBusy() || b.WhyNotOpen(container) != null) return false;
            for (int i = since; i < b.Events.Count; i++)
            {
                BattleEvent e = b.Events[i];
                switch (e.Type)
                {
                    case EventType.Challenged: case EventType.TurnedHostile: case EventType.Witnessed: case EventType.HeardNoise:
                    case EventType.CaughtStealing: case EventType.InvestigateStart: case EventType.EnemyThrown: case EventType.Reinforced:
                        return false;
                    case EventType.Lured:
                        if (e.UnitId != Battle.RoomUnit) return false;
                        break;
                    case EventType.Damaged: case EventType.Flashed:
                        if (e.UnitId == Battle.HeroId) return false;
                        break;
                    case EventType.EnemyHit: case EventType.EnemyMiss: case EventType.EnemyShotHit: case EventType.EnemyShotMiss: case EventType.StrayHit:
                        if (e.TargetId == Battle.HeroId) return false;
                        break;
                }
            }
            return true;
        }

        public static int PryAp(this Battle b, LockedBoxKind k) { return k.PryAp * b.Cfg.CostOther; }


        public static bool ToolsDiffer(this Battle b, Func<string, bool> carried)
        {
            LockedBoxState s = b.States.Get<LockedBoxState>();
            return s != null && s.Differs(b.Guns.Mods, carried);
        }


        public static void CountTools(this Battle b, Func<string, bool> carried) { b.States.Get<LockedBoxState>().Carry(b.Guns.Mods, carried); }


        internal static void FromLayout(RouteNode n, RoomSetup s)
        {
            if (n == null || n.Layout == null || n.Layout.LockedBoxes == null) return;
            foreach (LayoutBox x in n.Layout.LockedBoxes)
            {
                LockedBoxKind k = ModRegistry.Now.LockedBoxOf(x.Kind);
                if (k == null) ModRegistry.Say(x.Kind, "没登记过这种上锁的箱子，那一格只是掩体");
                else LockedBoxState.Put(s, k, x.At, n.PlaceSeed);
            }
        }


        internal static string Place(TripCtx c, string kind, Pos? at, bool? free, bool? hired)
        {
            LockedBoxKind k = ModRegistry.Now.LockedBoxOf(kind);
            if (k == null) return "kind";
            if (c.Node == null || c.Node.Layout == null) return "cell";
            LockedBoxState all = c.Setup.States.Get<LockedBoxState>();
            LockedBox x = all == null ? null : at != null ? all.At(at.Value) : all.OfKind(k.Id);
            if (x != null && x.KindId != k.Id) return "cell";
            if (x == null)
            {
                if (at == null || !Fits(c, at.Value)) return "cell";
                x = LockedBoxState.Put(c.Setup, k, at.Value, c.Node.PlaceSeed);
            }
            if (free != null) x.Free = free.Value;
            if (hired != null) x.Hired = hired.Value;
            return null;
        }


        private static bool Fits(TripCtx c, Pos p)
        {
            string[] map = c.Node.Layout.Map;
            if (p.Y < 0 || p.Y >= map.Length || p.X < 0 || p.X >= map[0].Length) return false;
            var put = new List<Pos>();
            if (c.Setup.HasRemains) put.Add(c.Setup.RemainsAt);
            if (c.Setup.Alarm != null) put.Add(c.Setup.Alarm.Cell);
            LockedBoxState boxes = c.Setup.States.Get<LockedBoxState>();
            if (boxes != null) foreach (LockedBox x in boxes.All) put.Add(x.At);
            if (put.Contains(p)) return false;
            if (map[p.Y][p.X] == 'h') return true;
            var plan = new FloorPlan(c.Node.Layout, c.Cfg);
            foreach (Pos o in put) plan.Grid.Set(o, Terrain.HalfCover);
            return plan.Free(p) && !plan.MayStand(p) && plan.KeepsPaths(p);
        }



        internal static void Tell(Battle b, LockedBox x, Unit who, Action<Row> fn, Row more, bool looksOnly = false)
        {
            LockedBoxKind k = b.KindOf(x);
            if (fn != null && !b.Guns.IsOff(k)) new LockedBoxCalls(b, k, who).Run(fn, x, more, looksOnly);
        }


        public static void Took(this Battle b, int container, string item)
        {
            LockedBox x = b.LockedBoxOf(container);
            LockedBoxKind k = x != null ? b.KindOf(x) : null;
            if (k == null) return;
            b.Guns.Enter();
            try { Tell(b, x, b.Hero, k.OnTake, new Row { { "item", item } }, true); }
            finally { b.Guns.Leave(); }
        }
    }


    public sealed class LayoutBox
    {
        public readonly Pos At;
        public readonly string Kind;
        internal LayoutBox(Pos at, string kind) { At = at; Kind = kind; }
    }


    internal sealed class LockedBoxCalls : UnitCalls
    {
        private readonly LockedBoxKind _k;
        private readonly Unit _u;

        internal LockedBoxCalls(Battle b, LockedBoxKind k, Unit u) : base(b) { _k = k; _u = u; }

        protected override string Source { get { return _k.Source; } }
        protected override string Whose { get { return _k.What; } }
        protected override Unit Doer { get { return _u; } }
        protected override int TellNo { get { return B.Guns.Mods.NoOf(_k); } }

        internal void Run(Action<Row> fn, LockedBox x, Row ctx, bool looksOnly)
        {
            ctx["who"] = ModFacts.Person(B.Guns.Mods, Source, _u, true);
            ctx["box"] = new Row(7) { { "kind", x.KindId }, { "x", x.At.X }, { "y", x.At.Y }, { "opened", x.Layer }, { "layers", _k.Layers.Length }, { "not_theft", x.Free } };
            if (looksOnly) { FillLooks(ctx); FillTrip(ctx, false); } else Fill(ctx);
            Exception thrown = Guard(() => fn(ctx));
            if (Stopped) Say("动作调得太多，停在这里");
            else if (thrown != null) B.Guns.Failed(_k, _k.What, thrown);
        }
    }
}
