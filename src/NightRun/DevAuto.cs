using NightRun.Rules;

namespace NightRun
{





    internal static class DevAuto
    {
        private static bool _running;
        private static int _steps;

        private static bool _oneRoom;


        public static void Start(bool oneRoom)
        {
            if (_running) return;
            _running = true;
            _oneRoom = oneRoom;
            _steps = 0;
            _same = 0; _lastBattle = null; _lastRound = -1; _hist.Clear(); _stuckStop = false;
            ProbeLog.Line("[自动] 开始自动走（开发：每间房给 5 点护甲）");
            Tick();
        }

        private static void Tick()
        {
            bool again = false;
            ProbeLog.Try("自动走", () =>
            {
                if (++_steps > 800 || !RunSession.Active) return;

                if (_steps % 10 == 0) ProbeLog.Flush();

                Battle live = RunSession.Current;
                if (live != null && live.Round > 60)
                {
                    ProbeLog.Line("!! [自动] 这间房已经 " + live.Round + " 回合了，停手。多半是自动走法自己绕不出来。");
                    return;
                }
                Battle b = RunSession.Current;
                if (b != null && !b.IsOver && BattleView.IsOpen)
                {


                    b.Player.Armor = 5;
                    b.Player.ArmorDur = -1;
                    Step(b);
                    if (_stuckStop) return;
                }
                else if (_oneRoom || !RunSession.AutoRouteStep()) return;
                again = RunSession.Active;
            });
            if (again) ModHelper.Delay(NightRunMod.Id, 0.25f, Tick);
            else
            {
                _running = false;
                ProbeLog.Line("[自动] 停了，一共 " + _steps + " 步");
                ProbeLog.Flush();
            }
        }

        private static void Step(Battle b)
        {


            BattleAction a = AutoPilot.Next(b);



            if (a.Type == ActionType.EndTurn)
            {
                BattleAction? u = Unstick(b);
                if (u != null) a = u.Value;


                else if (b.Player.AP >= RunSession.Config.ActionPoints && AdjacentFoe(b))
                {

                    ProbeLog.Line("!! [自动] 停手。原因：没子弹也打不了近战，敌人已贴身，行动点还有 " + b.Player.AP + "，开枪、换弹、近战都不行。");
                    _stuckStop = true;
                    return;
                }
            }


            if (!ReferenceEquals(b, _lastBattle)) { _lastBattle = b; _lastRound = -1; _hist.Clear(); _same = 0; }
            if (b.Round != _lastRound)
            {
                _lastRound = b.Round;
                _hist.Add(StateKey(b));
                int n = _hist.Count;
                if (n >= 3 && _hist[n - 1] == _hist[n - 3]) _same++;
                else _same = 0;
                if (_same >= StuckLimit)
                {
                    ProbeLog.Line("!! [自动] 局面和两回合前一模一样，已经连续 " + _same + " 个回合（" + _hist[n - 1] + "），停手。原因：没有可打的目标、也走不动。");
                    _stuckStop = true;
                    return;
                }
            }
            BattleView.DevDo(a);
        }

        private const int StuckLimit = 4;
        private static int _same;
        private static bool _stuckStop;
        private static Battle _lastBattle;
        private static int _lastRound;
        private static readonly System.Collections.Generic.List<string> _hist = new System.Collections.Generic.List<string>();

        private static bool AdjacentFoe(Battle b)
        {
            foreach (Unit u in b.Units)
                if (!u.IsAlly && !u.Down && b.Grid.Distance(b.Player.Pos, u.Pos) <= 1) return true;
            return false;
        }


        private static string StateKey(Battle b)
        {
            var sb = new System.Text.StringBuilder();
            Unit p = b.Player;
            sb.Append(p.Pos.X).Append(',').Append(p.Pos.Y).Append(" hp").Append(p.Hp).Append(" ammo");
            for (int h = 0; h < 2; h++) sb.Append(p.Hands != null && p.Hands[h] != null ? p.Hands[h].Loaded : -1).Append('/');
            foreach (Unit u in b.Units) if (!u.IsAlly) sb.Append('|').Append(u.Pos.X).Append(',').Append(u.Pos.Y).Append(' ').Append(u.Hp).Append(u.Down ? "d" : "").Append(u.Mood);
            foreach (Container c in b.Containers) sb.Append(c.Searched ? 'S' : 's');
            foreach (Door d in b.Doors) sb.Append(d.Open ? 'O' : 'c');
            return sb.ToString();
        }





        private static BattleAction? Unstick(Battle b)
        {
            Unit p = b.Player, t = null;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                if (t == null || (u.IsThreat && !t.IsThreat) || (u.IsThreat == t.IsThreat && b.Grid.Distance(p.Pos, u.Pos) < b.Grid.Distance(p.Pos, t.Pos))) t = u;
            }
            string why;
            BattleAction a;
            if (t != null)
            {
                for (int h = 0; h < 2; h++)
                {
                    WeaponSpec w = b.WeaponInHand(h);
                    if (w == null || w.IsMelee) continue;
                    a = BattleAction.ClearJam(h);
                    if (b.CanApply(a, out why)) return a;
                    a = BattleAction.Reload(h);
                    if (p.Hands[h].Loaded <= 0 && b.CanApply(a, out why)) return a;
                    a = BattleAction.Shoot(h, t.Id);
                    if (b.CanApply(a, out why)) return a;
                }
                a = BattleAction.Melee(-1, t.Id);
                if (b.CanApply(a, out why)) return a;

                Pos step;
                if (b.Grid.Distance(p.Pos, t.Pos) > 1 && b.StepToward(t.Pos, 1, out step))
                {
                    a = BattleAction.Move(step);
                    if (b.CanApply(a, out why)) return a;
                }
                return null;
            }

            foreach (Pos c in b.ReachableCells(1))
            {
                a = BattleAction.Move(c);
                if (c != p.Pos && b.CanApply(a, out why)) return a;
            }
            return null;
        }
    }
}
