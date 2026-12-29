using System.Collections.Generic;
using static NightRun.Rules.Placements;

namespace NightRun.Rules
{








    public sealed class ResidentBrain : IEnemyBrain
    {
        public static readonly ResidentBrain Instance = new ResidentBrain();

        public void Plan(Battle b, Unit u, HashSet<int> claimed)
        {
            if (u.Panicked) { b.PlanPanic(u, claimed); return; }
            switch (u.Mood)
            {
                case Mood.Hostile:
                    MeleeBrain.Instance.Plan(b, u, claimed);
                    break;
                case Mood.Challenging:
                    u.Intent = new Intent { Kind = IntentKind.Challenge, Dest = u.Pos, TargetId = (ChallengedState.Of(b, u) ?? b.TargetFor(u)).Id };
                    break;
                case Mood.Waiting:
                    u.Intent = new Intent { Kind = IntentKind.Wait, Dest = u.Pos, TargetId = b.TargetFor(u).Id };
                    break;
                default:
                    u.Intent = new Intent();

                    if (u.Mood == Mood.Unaware && b.PlanTrait(u)) break;

                    if (u.Patrol == null && (u.Mood == Mood.Unaware || u.Mood == Mood.Pacified))
                    {
                        u.HasNextFacing = true;
                        u.NextFacing = !b.Flip(b.Cfg.LookTurnChance) ? u.Facing
                            : u.Facing == Dir.Up ? Dir.Right : u.Facing == Dir.Right ? Dir.Down : u.Facing == Dir.Down ? Dir.Left : Dir.Up;
                    }
                    break;
            }
        }

        public void Act(Battle b, Unit u)
        {
            Unit p = b.TargetFor(u);
            switch (u.Mood)
            {
                case Mood.Hostile:

                    if (b.PainBreaks(u) && !b.IsNumb(u)) { b.Flee(u); return; }
                    MeleeBrain.Instance.Act(b, u);
                    break;

                case Mood.Challenging:
                    p = ChallengedState.Of(b, u);
                    if (p == null)
                    {
                        u.Mood = Mood.Unaware;
                        b.Calm(u);
                        break;
                    }
                    u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                    if (b.Grid.Distance(p.Pos, b.Entry) > u.ChallengeDepth + b.Cfg.ChallengeSlack)
                    {

                        b.BecomeHostile(u, p);
                    }
                    else if (!b.SeesAlly(u, p, true))
                    {

                        u.Mood = Mood.Unaware;
                        b.Calm(u);
                    }
                    else if (--u.ChallengeLeft <= 0) b.BecomeHostile(u, p);
                    break;

                case Mood.Pacified:
                case Mood.Unaware:
                    if (u.Mood == Mood.Unaware && b.ActTrait(u)) break;
                    if (u.Patrol == null)
                    {


                        if (u.HasNextFacing) u.Facing = u.NextFacing;
                        u.HasNextFacing = false;
                        break;
                    }
                    if (u.PatrolOneWay) { b.ReturnWalk(u, b.Cfg.PatrolCells); break; }
                    Pos target = u.Patrol[u.PatrolIndex];
                    if (u.Pos == target)
                    {
                        u.PatrolIndex = 1 - u.PatrolIndex;
                        target = u.Patrol[u.PatrolIndex];
                    }

                    b.PatrolWalk(u, target, b.Cfg.PatrolCells);
                    break;
            }
        }
    }

    public static partial class Enemies
    {




        public static Unit Scavenger(int id, Pos pos, RulesConfig c, bool waiting)
        {
            Unit u = EnemyDefs.Spawn(EnemyDefs.Scavenger, id, pos, c);
            if (waiting) { u.Attitude = Attitude.Parley; u.Mood = Mood.Waiting; }
            return u;
        }
    }


    public static class ScavCamp
    {

        internal static readonly RoomLayout[] Stash =
        {





            new RoomLayout(0, new[] { new[] { 6, 2, 10, 2 } },
                "################",
                "#..........#.C.#",
                "#.....s....L...#",
                "#..........#####",
                "P......h.......#",
                "#..........#####",
                "#....s.....D.M.#",
                "#..........#...#",
                "################") { Private = true }
                .With(Who(6, 2, P | L | W, At(5, 1, Dir.Right, P | L | W, 9, 1), At(9, 3, Dir.Left, L | W)),
                      Who(5, 6, L | W, At(8, 7, Dir.Left, P | L | W, 8, 5), At(9, 6, Dir.Left, L | W))),




            new RoomLayout(0,
                "################",
                "#.......#......#",
                "#.......L...M..#",
                "P.......#......#",
                "#.......###..###",
                "#..h..........s#",
                "#.........s....#",
                "################") { Private = true }
                .With(Who(14, 5, L | W, At(13, 6, Dir.Left, L | W), At(12, 5, Dir.Up, L | W)),
                      Who(10, 6, L | W, At(7, 6, Dir.Right, P | L | W, 11, 6), At(9, 5, Dir.Right, L | W))),

            new RoomLayout(0, new[] { new[] { 9, 2, 9, 6 } },
                "################",
                "#.C.#..........#",
                "#...L....s.....#",
                "#####..........#",
                "P......h...#####",
                "#..........D.M.#",
                "#......s...#...#",
                "################") { Private = true }
                .With(Who(9, 2, P | L | W, At(13, 1, Dir.Left, P | L | W, 7, 1), At(10, 3, Dir.Down, L | W)),
                      Who(7, 6, L | W, At(10, 6, Dir.Left, L | W), At(5, 5, Dir.Right, L | W))),
        };






        internal static readonly RoomLayout[] Boss =
        {

            new RoomLayout(0,
                "................",
                "...hb..........C",
                "......hb........",
                "P.........B.....",
                "......hb.......C",
                "...hb...........",
                "................",
                "...............C")

                .Budget(RoomBudget.Spots(0, false, 4, 1, 7, 2, 7, 4, 4, 5, 9, 1, 9, 5, 5, 3, 12, 3)),

            new RoomLayout(0,
                "................",
                "...h.hb.##.....C",
                "........#.......",
                "P.......hb......",
                "..h.....#....B.C",
                "....hb..##......",
                "...h............",
                "......hb.......C")
                .Budget(RoomBudget.Spots(0, false, 6, 1, 9, 3, 5, 5, 7, 7, 4, 1, 4, 6, 3, 4, 11, 2, 11, 6)),
        };
    }
}
