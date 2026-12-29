using System.Collections.Generic;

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
}
