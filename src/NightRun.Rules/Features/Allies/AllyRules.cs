using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;





    public static class AllyRules
    {

        internal const string Any = "ally";

        internal const int FirstId = 100001;


        public static AllyDef Of(Battle b, Unit u) { return IsFriend(u) ? b.Guns.Mods.AllyOf(u.Kind) : null; }


        public static bool IsFriend(Unit u) { return u != null && u.IsAlly && u.Id != Battle.HeroId; }




        public static string Picture(Battle b, Unit u) { AllyDef d = Of(b, u); return d != null ? (string)d.Picture.Now(d, b, u) : null; }

        public static AllyText Head(Battle b, Unit u) { AllyText[] l = Text(b, u, d => d.Head); return l.Length > 0 ? l[0] : null; }

        public static AllyText DownHead(Battle b, Unit u) { AllyText[] l = Text(b, u, d => d.DownHead); return l.Length > 0 ? l[0] : null; }

        public static AllyText Desc(Battle b, Unit u) { AllyText[] l = Text(b, u, d => d.Desc); return l.Length > 0 ? l[0] : null; }

        public static AllyText[] Tip(Battle b, Unit u) { return Text(b, u, d => d.Tip); }


        public static AllyText Plan(Unit u) { AllyPlanState s = u.State<AllyPlanState>(); return s != null ? s.Text : null; }

        private static AllyText[] Text(Battle b, Unit u, Func<AllyDef, AllyValue> which)
        {
            AllyDef d = Of(b, u);
            AllyValue v = d != null ? which(d) : null;
            return (v != null ? (AllyText[])v.Now(d, b, u) : null) ?? new AllyText[0];
        }


        public static AllyControl ControlOf(Battle b, Unit u) { AllyDef d = Of(b, u); return d != null && d.Control != null ? (AllyControl)Kept(d.Control, d, b, u, (int)AllyControl.None) : AllyControl.None; }




        public static bool Controllable(Battle b, Unit u) { return u != null && Battle.InPlay(u) && (u.Id == Battle.HeroId || ControlOf(b, u) == AllyControl.Player); }


        public static List<Unit> Controllables(Battle b)
        {
            var list = new List<Unit> { b.Hero };
            foreach (Unit u in b.Units) if (IsFriend(u) && Controllable(b, u)) list.Add(u);
            return list;
        }


        public static bool Select(Battle b, int id)
        {
            Unit u = b.Find(id);
            if (b.IsOver || b.FoesThinking() || !Controllable(b, u)) return false;
            b.Player = u;
            return true;
        }


        internal static void AfterAct(Battle b)
        {

            RatTraitBattle.Count(b);
            RoomClearedState.Tell(b);
            AllyItems.AfterAct(b);
            if (b.Player.Id != Battle.HeroId && (b.IsOver || !Controllable(b, b.Player))) b.Player = b.Hero;
        }


        internal static bool Does(Battle b, Unit u, ActionType t)
        {
            AllyDef d = Of(b, u);
            ActBy by = ActionTraits.Of(t).By;
            return d == null || by == ActBy.Picked || by == ActBy.DoorPicked && d.OpensDoors != null && Equals(d.OpensDoors.Now(d, b, u), true);
        }




        internal static Row Facts(AllyDef d, Battle b, Unit u)
        {
            ModBook book = b.Guns.Mods;
            return ModFacts.Room(new Row(5) { { "who", ModFacts.Person(book, d.Source, u) }, { "hero", ModFacts.Person(book, d.Source, b.Hero) } }, b, d.Source);
        }


        internal static string KindFor(string source, Unit u)
        {
            string k = u.Kind ?? "";
            return IsFriend(u) && k.StartsWith(source + ":", StringComparison.Ordinal) ? k.Substring(source.Length + 1) : k;
        }


        internal static bool Fits(string who, Unit u) { return IsFriend(u) && (who == Any || u.Kind == who); }



        private static int Num(AllyValue v, AllyDef d, Battle b, Unit u, int none) { return v != null ? (int)(v.Now(d, b, u) ?? none) : none; }


        internal static BodySize? SizeOf(Battle b, Unit u)
        {
            AllyDef d = Of(b, u);
            if (d == null) return null;
            BodySize man = BodySize.Man(b.Cfg);
            return BodySize.Of(b.Cfg, d.BodyWidth / 200.0 ?? man.Half, d.BodyHeight / 100.0 ?? man.Stand);
        }

        internal static int DodgeOf(Battle b, Unit u) { AllyDef d = Of(b, u); return d != null ? Num(d.Dodge, d, b, u, 0) : 0; }


        private static int Kept(AllyValue v, AllyDef d, Battle b, Unit u, int none)
        {
            if (v == null || !v.Asks) return Num(v, d, b, u, none);
            Dictionary<ActMemo.MemoKey, object> known = ActMemo.For(b);
            var key = new ActMemo.MemoKey { Of = v, Actor = u.Id };
            object got;
            if (!known.TryGetValue(key, out got)) known[key] = got = v.Now(d, b, u);
            return (int)(got ?? none);
        }


        internal static int MoveOf(Battle b, Unit u) { AllyDef d = Of(b, u); return d != null ? Kept(d.Move, d, b, u, 0) : -1; }


        internal static int MostAp(Battle b, Unit u)
        {
            AllyDef d = Of(b, u);
            if (d == null) return GunFields.MaxAp;
            return Num(d.ApMax, d, b, u, Math.Max(GunFields.MaxAp, Num(d.Ap, d, b, u, 0)));
        }


        public static int ApBar(Battle b, Unit u)
        {
            AllyDef d = Of(b, u);
            int n = d == null ? b.Cfg.ActionPoints : Num(d.ApMax, d, b, u, Num(d.Ap, d, b, u, b.Cfg.ActionPoints));
            return Math.Max(u.AP, n);
        }


        internal static bool Takes(Battle b, Unit u, string state) { return b.Guns.Mods.AllyTakes(u, state); }

        internal static bool Robbable(Battle b, Unit u) { AllyDef d = Of(b, u); return d == null || d.Robbable; }


        internal static bool StunKeeps(Battle b, Unit u) { AllyDef d = Of(b, u); return d != null && d.StunKeeps; }


        internal static int ApAtStart(Battle b, Unit u)
        {
            AllyDef d = Of(b, u);
            if (d == null) return b.Cfg.ActionPoints;
            AllyPlacedState placed = u.State<AllyPlacedState>();
            if (placed != null && placed.Round == b.Round) return u.AP;
            if (d.StunKeeps && u.StunTurns > 0) return u.AP;
            bool keep = d.ApKeep != null && (bool)(d.ApKeep.Now(d, b, u) ?? false);
            return Math.Min(MostAp(b, u), (keep ? u.AP : 0) + Num(d.Ap, d, b, u, b.Cfg.ActionPoints));
        }




        public static bool CanPlace(Battle b, Pos at)
        {
            return b.Grid.InBounds(at) && b.Grid.Walkable(at) && b.UnitAt(at) == null && !b.ClosedDoorAt(at) && !b.AlarmBlocks(at);
        }


        public static Unit Place(Battle b, string id, Pos at, out string why, StateBag states = null, int hp = -1, int ap = -1)
        {
            AllyDef d = b.Guns.Mods.AllyOf(id);
            why = d == null ? "kind" : !CanPlace(b, at) ? "cell" : null;
            return why != null ? null : Put(b, d, at, new AllyStart { States = states ?? new StateBag(), Hp = hp }, ap, false);
        }


        internal static void Start(Battle b, RoomSetup setup)
        {
            foreach (AllyStart s in setup.Allies ?? new AllyStart[0])
            {
                AllyDef d = b.Guns.Mods.AllyOf(s.Kind);
                Pos? at = d != null ? Nearest(b, s.Pos) : null;
                if (at == null) { ModRegistry.Say(s.Kind ?? "null", d == null ? "没登记过这种友方，不摆" : "房里没有放得下的格子，不摆"); continue; }
                Put(b, d, at.Value, s, s.Ap, false);
            }
            AllyItems.Start(b, setup.Memory);
            RatTraitBattle.Count(b);
        }


        internal static Pos? Nearest(Battle b, Pos at)
        {
            Pos? best = null;
            int bestD = int.MaxValue;
            for (int i = 0; i < b.Grid.Count; i++)
            {
                Pos p = b.Grid.At(i);
                int dx = p.X - at.X, dy = p.Y - at.Y, d = dx * dx + dy * dy;
                if (d < bestD && CanPlace(b, p)) { best = p; bestD = d; }
            }
            return best;
        }


        internal static int FullHp(Battle b, AllyDef d, Unit u) { return Math.Max(1, Num(d.Hp, d, b, u, 10) + StatLines.Add(Stat.MaxHp, new StatAsk(b, Ways.None, u, null))); }


        internal static Unit Put(Battle b, AllyDef d, Pos at, AllyLeft left, int ap, bool again)
        {
            int id = FirstId;
            foreach (Unit x in b.Units) if (x.IsAlly && x.Id >= id) id = x.Id + 1;
            Unit u = Unit.Friend(id, d.Id, at, 1);
            u.FeelsPain = d.Takes(AllyFields.Pain);
            left.Give(b, d, u, ap, again);
            if (ap < 0) u.States.Put(new AllyPlacedState(Math.Max(1, b.Round)));
            FoeTargets.Hold(b);
            b.Join(u);
            return u;
        }


        internal static int ApOnPlace(Battle b, AllyDef d, Unit u, int ap) { return Math.Min(MostAp(b, u), ap >= 0 ? ap : Num(d.ApStart, d, b, u, Num(d.Ap, d, b, u, b.Cfg.ActionPoints))); }

        internal static void Dress(Battle b, AllyDef d, Unit u, ArmorPiece[] worn, bool again)
        {
            if (worn == null && d.Armor != null)
            {
                var made = (AllyPiece[])d.Armor.Now(d, b, u);
                if (made != null) worn = Array.ConvertAll(made, p => p.Make(d.Id, b.Cfg));
            }
            u.Kit = ArmorKit.Of(worn);
            if (u.Kit == null) return;
            if (d.ArmorPlain) foreach (ArmorPiece p in u.Kit.Pieces) { p.Acc = p.Dodge = 0; p.Reinforced = false; }
            if (!again)
            {
                u.Kit.FillTemp();
                u.Kit.FillMediumTemp(b.Cfg);
            }
            u.ArmorWeight = u.Kit.Weight(b.Cfg);
        }


        internal static void TakeBack(Battle b, Unit u)
        {
            AllyItems.Back(b, u);
            u.Down = u.Escaped = true;
            LetGo(u);
            foreach (Unit o in b.Units)
            {
                CalledState.Forget(o, u);
                StruckState.Gone(o, u);
            }
            b.ReleaseGrips();
        }


        internal static void GoHome(Battle b, Unit u)
        {
            TakeBack(b, u);
            b.Emit(EventType.AllyTaken, u.Id, Battle.RoomUnit, 0, u.Pos, u.Pos);
        }


        private static void LetGo(Unit u)
        {
            u.CalibratedId = 0;
            u.CalibratedGun = null;
            BleedState.Stop(u);
        }


        internal static void Fell(Battle b, Unit u)
        {
            LetGo(u);
            AllyDef d = Of(b, u);
            if (d != null && d.WhenDown == AllyDown.Gone)
            {
                AllyItems.Back(b, u);
                u.Escaped = true;
            }
        }
    }
}
