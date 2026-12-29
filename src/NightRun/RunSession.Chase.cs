using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{








    internal static partial class RunSession
    {

        internal static string DevChaseLast = "";







        private static ChasePlan PlanChase(ref int target, ref NetMove mv)
        {
            if (_route == null || GateTrip.SquadsOf(_route).Count == 0 || mv == null || mv.Path == null) return null;
            ChasePlan cp = null;
            for (int guard = 0; guard < 3; guard++)
            {
                cp = Chasers.Plan(_route, mv.Path);
                if (cp.Hit == null || cp.Hit.Corridor || cp.Path.Count >= mv.Path.Count) break;
                int b = cp.Hit.B;
                NetMove m2 = RouteNet.Move(_route, b, Cfg);
                if (m2.Path == null) break;
                ProbeLog.Line("[追兵] 路上 " + NetName(b) + " 有追兵，这一路只走到那间（原来去 " + NetName(target) + "）");
                target = b;
                mv = m2;
            }
            return cp;
        }





        private static void ChaseOverride(MovePlan p, ChasePlan cp)
        {
            if (cp == null) return;
            if (cp.Hit == null && p.Roll.Stop >= 0) return;
            if (cp.Hit != null && cp.Hit.Corridor)
            {
                int seg = cp.Hit.Step;
                if (p.Roll.Stop >= 0 && p.Roll.Stop < seg) return;
                p.Gate = -1;
                p.Roll.Stop = seg;
                if (!p.Roll.Segs.Contains(seg))
                {
                    p.Roll.Segs.Add(seg);
                    p.Roll.Scores.Add(RouteNet.Score(_route, p.Move.Path[seg], p.Move.Path[seg + 1], Cfg));
                    p.Roll.Rolls.Add(0);
                }
            }
            p.Chase = cp;
        }




        private static void ChaseCommit(ChasePlan cp)
        {
            GateTrip t = GateTrip.Of(_route);
            if (cp == null || t == null) return;
            Chasers.Commit(_route, cp);
            t.Fight = null;
            if (cp.Hit != null)
            {
                t.Fight = cp;
                ChaseHit h = cp.Hit;
                DevChaseLast = (h.Corridor ? "过道 " + NetName(h.A) + "—" + NetName(h.B) : "房间 " + NetName(h.B)) + "|已在 " + h.Placed.Count + "|进来 " + h.Arriving.Count;
                ProbeLog.Line("[追兵] 碰上了：" + DevChaseLast);
                if (!h.Corridor) Notify(Loc.T("nightrun.chase.run_enter"), true);
            }
            ChaseLog("走了一路");
        }

        private static void ChaseLog(string why)
        {
            if (_route == null || GateTrip.SquadsOf(_route).Count == 0) return;
            ProbeLog.Line("[追兵] " + why + "：" + Chasers.ToText(_route));
        }




        private static void ChaseHooks(Battle b, int anchor)
        {
            if (b == null || _route == null) return;
            Route route = _route;
            b.ChaseTick = () =>
            {
                List<ChaserSquad> came = Chasers.RoomTick(route, anchor);
                ChaseLog("房里满 " + Cfg.ChaserRoomRounds + " 回合，图上走一站");
                return ToBattle(came);
            };
            b.ChaseLeftFn = () => Chasers.StepsLeft(route, anchor);
            b.ChaseShoutsLeftFn = () => Chasers.ShoutsLeft(route, anchor);
            b.ChaseShout = () =>
            {
                List<ChaserSquad> came = Chasers.ShoutStep(route, anchor);
                ChaseLog("闸门队长喊了一声，最近的一队多走一站");
                return ToBattle(came);
            };
            b.RadioCall = () =>
            {
                List<ChaserSquad> made = Chasers.Spawn(route, Cfg, 1);
                var here = new List<ChaserSquad>();
                foreach (ChaserSquad s in made) if (s.At == anchor && s.Delay == 0) { s.Fight = true; here.Add(s); }
                ChaseLog("带对讲机的人叫来一队");
                if (BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.chase.radio_called"));
                return ToBattle(here);
            };
        }

        private static List<ChaserMan[]> ToBattle(List<ChaserSquad> squads)
        {
            var list = new List<ChaserMan[]>();
            foreach (ChaserSquad s in squads) list.Add(s.ForBattle(_route));
            return list;
        }






        private static void ChaseOnSwipe(Route route, int room)
        {
            if (route == null || !GateTrip.On(route)) return;
            int count = GateTrip.SwipedOf(route) <= 1 ? 2 : 1;
            List<ChaserSquad> made = Chasers.Spawn(route, Cfg, count);
            foreach (ChaserSquad s in made)
            {
                string at = "出口前的 #" + s.At;
                if (s.At == room && s.Delay == 0 && _battle != null)
                {
                    s.Fight = true;
                    _battle.ChaseJoin(s.ForBattle(route));
                    PlayScreen.Outside(OutsidePart.Chase);
                    at += "（就是这间，下一个敌人回合从门口进来）";
                }
                ProbeLog.Line("[追兵] 来了一队：" + (s.Fast ? "快的" : "慢的") + " " + s.Men.Count + " 人，" + at + (s.Delay > 0 ? "，晚一步到" : ""));
            }
            ChaseLog("刷开隔间后");
            if (made.Count > 0 && BattleView.IsOpen) BattleView.LogLine(Loc.T("nightrun.chase.log_come", made.Count));
        }




        internal static string DevChasers()
        {
            if (_route == null) return "";
            var parts = new List<string>();
            foreach (ChaserSquad s in GateTrip.SquadsOf(_route))
            {
                var hp = new List<string>();
                foreach (ChaserMan m in s.Men) hp.Add(m.Ch + ":" + (m.Hp < 0 ? "满" : m.Hp.ToString()));
                parts.Add("#" + s.Id + (s.Fast ? "快" : "慢") + "@" + s.At + (s.Delay > 0 ? "晚" + s.Delay : "") + (s.Fight ? "战" : "") + "[" + string.Join(",", hp.ToArray()) + "]");
            }
            return string.Join(" ", parts.ToArray());
        }
    }
}
