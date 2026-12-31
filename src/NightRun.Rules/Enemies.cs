using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    public static partial class Enemies
    {

        public static Unit Rat(int id, Pos pos, RulesConfig c) { return EnemyDefs.Spawn(EnemyDefs.Rat, id, pos, c); }








        public static Unit Thief(int id, Pos pos, RulesConfig c) { return EnemyDefs.Spawn(EnemyDefs.Thief, id, pos, c); }





        public static Unit KnifeThief(int id, Pos pos, RulesConfig c) { return EnemyDefs.Spawn(EnemyDefs.KnifeThief, id, pos, c); }




        public static bool GivesSecurityRep(string kind)
        {
            return !EnemyDefs.Of(kind).NoSecurityRep;
        }


        public const string ScavRaiderKind = "scav_raider";


        public const string MeatRatKind = "rat_meat";





        public static Unit MeatRat(int id, Pos pos, RulesConfig c) { return EnemyDefs.Spawn(EnemyDefs.MeatRat, id, pos, c); }


        public static readonly string[] RaiderWeapons = { "pipe_weapon", "crowbar", "hatchet" };







        public static Unit ScavRaider(int id, Pos pos, RulesConfig c, string weapon, int armor)
        {
            bool hatchet = weapon == "hatchet";
            WeaponClass cls = hatchet ? WeaponClass.HeavyBlade : WeaponClass.Blunt;
            Unit u = EnemyDefs.Spawn(EnemyDefs.ScavRaider, id, pos, c);
            u.AttackClass = cls;
            u.AttackBleedChance = hatchet ? c.RaiderHatchetBleedChance : 0;
            u.MeleeStyle = Weapons.MeleeStyle(weapon, cls, c);
            u.MeleeId = weapon;
            if (armor > 0)
            {
                ArmorPiece plate = ArmorDefs.New(c.ArmoredPlateNormal, c);
                if (plate != null) { u.Kit = ArmorKit.Of(new[] { plate }); u.ArmorWeight = u.Kit.Weight(c); }
            }
            return u;
        }





        public static bool IsHuman(Unit u)
        {
            return u != null && !u.IsAlly && !u.Pest;
        }


        public static bool IsThief(string kind)
        {
            EnemyDef d = EnemyDefs.Of(kind);
            return d.IsThief && d.Theirs == null;
        }
    }












    public sealed class MeleeBrain : IEnemyBrain
    {
        public static readonly MeleeBrain Instance = new MeleeBrain();

        public void Plan(Battle b, Unit u, HashSet<int> claimed)
        {
            Grid g = b.Grid;
            Unit p = b.TargetFor(u);


            if (u.JustBit)
            {
                u.JustBit = false;

                if (u.DashesAfterBite && u.Def == EnemyDefs.MeatRat && b.Difficulty != RunDifficulty.Normal && u.Grown < b.Cfg.MeatRatGrowMax && PlanDevour(b, u, claimed)) return;
                if (u.DashesAfterBite) { PlanDash(b, u, claimed); return; }
            }


            b.PlanCard(u, claimed);
        }


        internal static List<int> DashCells(Battle b, Unit u, HashSet<int> claimed)
        {
            Grid g = b.Grid;
            Pos you = b.TargetFor(u).Pos;
            int move = b.MoveOf(u), now = g.Distance(u.Pos, you);
            int[] dist = g.Flood(u.Pos, b.WallsFor(u, b.IsOccupied), move, null);
            var l = new List<int>();
            for (int i = 0; i < dist.Length; i++)
                if (dist[i] > 0 && dist[i] <= move && !claimed.Contains(i) && g.Distance(g.At(i), you) > now) l.Add(i);
            return l;
        }


        internal struct Prey { public int Cell, Steps; public Unit Rat; }


        internal static List<Prey> DevourCells(Battle b, Unit u, HashSet<int> claimed)
        {
            Grid g = b.Grid;
            int move = b.MoveOf(u);
            int[] dist = g.Flood(u.Pos, b.WallsFor(u, b.IsOccupied), move, null);
            Pos[] steps = g.Steps;
            var l = new List<Prey>();
            foreach (Unit r in b.Units)
            {
                if (r == u || r.IsAlly || r.Down || r.Def.Basis != EnemyDefs.Rat || r.Body != BodyState.Up) continue;
                for (int k = 0; k < steps.Length; k++)
                {
                    Pos c = r.Pos + steps[k];
                    if (!g.InBounds(c)) continue;
                    int ci = g.Index(c);
                    int d = c == u.Pos ? 0 : dist[ci];
                    if (d < 0 || d > move || (d > 0 && claimed.Contains(ci))) continue;
                    l.Add(new Prey { Cell = ci, Steps = d, Rat = r });
                }
            }
            return l;
        }





        internal static void PlanDash(Battle b, Unit u, HashSet<int> claimed)
        {
            Grid g = b.Grid;
            Unit p = b.TargetFor(u);
            int bestCover = -1, coverD = -1, coverTies = 0;
            int bestAny = -1, anyD = -1, anyTies = 0;
            Pos[] steps = g.Steps;
            List<int> cells = DashCells(b, u, claimed);
            foreach (int i in cells)
            {
                Pos c = g.At(i);
                int d = g.Distance(c, p.Pos);
                bool cover = false;
                for (int k = 0; k < steps.Length && !cover; k++)
                {
                    Pos n = c + steps[k];
                    cover = g.InBounds(n) && g.Get(n) == Terrain.HalfCover;
                }
                if (cover)
                {
                    if (d > coverD) { bestCover = i; coverD = d; coverTies = 1; }
                    else if (d == coverD && b.Rng.Next(++coverTies) == 0) bestCover = i;
                }
                if (d > anyD) { bestAny = i; anyD = d; anyTies = 1; }
                else if (d == anyD && b.Rng.Next(++anyTies) == 0) bestAny = i;
            }
            int dest = FoeOrders.Dash(b, u, cells, bestCover >= 0 ? bestCover : bestAny >= 0 ? bestAny : g.Index(u.Pos));
            u.Intent = new Intent { Kind = IntentKind.Dash, Dest = g.At(dest), TargetId = -1 };
            claimed.Add(dest);
        }





        internal static bool PlanDevour(Battle b, Unit u, HashSet<int> claimed)
        {
            Grid g = b.Grid;
            int ties = 0;
            var best = new Prey { Steps = int.MaxValue };
            List<Prey> cells = DevourCells(b, u, claimed);
            foreach (Prey o in cells)
            {
                if (o.Steps < best.Steps) { best = o; ties = 1; }
                else if (o.Steps == best.Steps && b.Rng.Next(++ties) == 0) best = o;
            }
            if (best.Rat == null) return false;
            FoeOrders.Devour(b, u, cells, ref best);
            u.Intent = new Intent { Kind = IntentKind.Devour, Dest = g.At(best.Cell), TargetId = best.Rat.Id };
            claimed.Add(best.Cell);
            return true;
        }

        public void Act(Battle b, Unit u)
        {
            Unit p = b.TargetFor(u);
            if (u.Intent.Card != CardKind.None) { b.ActCard(u); return; }
            switch (u.Intent.Kind)
            {
                case IntentKind.Devour:

                    b.EnemyMoveToward(u, u.Intent.Dest, b.MoveOf(u));
                    int prey = u.Intent.TargetId;
                    b.Devour(u, b.Units.Find(r => r.Id == prey));
                    break;

                case IntentKind.Dash:

                    b.EnemyMoveToward(u, u.Intent.Dest, b.MoveOf(u));
                    b.Gnawed(u);
                    break;

                case IntentKind.Sweep:


                    u.Intent.Dir = b.SweepDir(u);
                    u.Facing = u.Intent.Dir;
                    foreach (Pos c in b.IntentCells(u))
                    {
                        Unit t = b.UnitAt(c);
                        if (t != null && t != u && !b.IsOver) b.EnemyAttack(u, t, 0, 0);
                    }
                    break;

                case IntentKind.Charge:
                    Unit hit = b.EnemyRun(u, u.Intent.Dir, b.ChargeOf(u));
                    if (hit != null && hit.IsAlly) b.EnemyAttack(u, hit, b.Cfg.ChargeHitBonus, b.Cfg.ChargeDamageBonus);
                    break;

                case IntentKind.Pursue:

                    b.EnemyMoveToward(u, u.Intent.Dest, b.MoveOf(u));
                    if (b.Grid.Adjacent(u.Pos, p.Pos)) b.EnemyAttack(u, p, 0, 0);
                    break;
            }
        }
    }
}
