namespace NightRun.Rules
{












    public static class AutoPilot
    {
        public static BattleAction Next(Battle b)
        {
            Unit p = b.Player;
            Grid g = b.Grid;
            string why;
            BattleAction a;
            Pos step;


            if (b.Corridor && b.HasExit && p.Pos == b.Exit)
            {
                a = BattleAction.Leave();
                if (b.CanApply(a, out why)) return a;
            }

            Unit near = Nearest(b, true);

            if (near == null) near = b.Units.Find(Packs.Guarding);

            if (BleedState.Now(p.States) && (p.Hp <= 50 || near == null))
            {
                for (int k = 0; k < ItemKinds.Count; k++)
                {
                    if (!ItemKinds.Bandage((ItemKind)k)) continue;
                    a = BattleAction.Use((ItemKind)k);
                    if (b.CanApply(a, out why)) return a;
                }
            }

            if (near != null)
            {
                a = FightAny(b, near, true);
                if (a.Type != ActionType.EndTurn || g.Adjacent(p.Pos, near.Pos)) return a;

                if (b.LedgerRoom && LedgerStep(b, near.Pos, out step)) return BattleAction.Move(step);

            }
            else
            {

                foreach (Hole hole in b.Holes)
                {
                    if (hole.Pos != p.Pos) continue;
                    foreach (Pos c in b.ReachableCells(1))
                    {
                        bool onHole = false;
                        foreach (Hole other in b.Holes) if (other.Pos == c) onHole = true;
                        a = BattleAction.Move(c);
                        if (!onHole && b.CanApply(a, out why)) return a;
                    }
                }


                if (b.Objective == RoomObjective.Trade && !b.ObjectiveDone)
                {
                    Unit waiting = null;
                    foreach (Unit u in b.Units)
                        if (!u.IsAlly && !u.Down && u.Mood == Mood.Waiting && (waiting == null || g.Distance(p.Pos, u.Pos) < g.Distance(p.Pos, waiting.Pos))) waiting = u;
                    if (waiting != null && p.Items[(int)ItemKind.Food] + p.Items[(int)ItemKind.Water] > 0)
                    {
                        a = BattleAction.Give(waiting.Id, p.Items[(int)ItemKind.Food] > 0 ? ItemKind.Food : ItemKind.Water);
                        if (b.CanApply(a, out why)) return a;
                        if (g.Adjacent(p.Pos, waiting.Pos)) return BattleAction.EndTurn();
                        if (b.StepToward(waiting.Pos, 1, out step))
                        {
                            a = BattleAction.Move(step);
                            return b.CanApply(a, out why) ? a : BattleAction.EndTurn();
                        }
                    }
                    else if (waiting != null) return Fight(b, waiting);
                }


                if (b.Objective == RoomObjective.Sneak && !b.ObjectiveDone && b.HasExit)
                {
                    if (b.StepToward(b.Exit, 0, out step))
                    {
                        a = BattleAction.Move(step);
                        return b.CanApply(a, out why) ? a : BattleAction.EndTurn();
                    }
                }

                foreach (Container box in b.Containers)
                {
                    if (box.Searched) continue;
                    a = BattleAction.Search(box.Id);
                    if (b.CanApply(a, out why)) return a;
                    if (g.Adjacent(p.Pos, box.Pos)) return BattleAction.EndTurn();
                    if (b.StepToward(box.Pos, 1, out step))
                    {
                        a = BattleAction.Move(step);
                        return b.CanApply(a, out why) ? a : BattleAction.EndTurn();
                    }

                }
            }

            foreach (Door d in b.Doors)
            {
                if (d.Open || d.Locked || d.Shutter) continue;
                a = BattleAction.OpenDoor(d.Id);
                if (b.CanApply(a, out why)) return a;
                if (g.Adjacent(p.Pos, d.Pos)) return BattleAction.EndTurn();
                if (b.StepToward(d.Pos, 1, out step))
                {
                    a = BattleAction.Move(step);
                    return b.CanApply(a, out why) ? a : BattleAction.EndTurn();
                }
            }


            if (!b.ObjectiveDone || b.Containers.Exists(x => !x.Searched))
                foreach (ShutterSwitch sw in b.Switches)
                {
                    if (b.SwitchOn(sw)) continue;
                    a = BattleAction.PressSwitch(sw.Id);
                    if (b.CanApply(a, out why)) return a;
                    if (g.Adjacent(p.Pos, sw.Pos)) return BattleAction.EndTurn();
                    if (b.StepToward(sw.Pos, 1, out step))
                    {
                        a = BattleAction.Move(step);
                        return b.CanApply(a, out why) ? a : BattleAction.EndTurn();
                    }
                }


            if (near == null && BoxBlockedByUnits(b))
            {
                Unit blocker = Nearest(b, false);
                if (blocker != null)
                {
                    return FightAny(b, blocker, false);
                }
            }

            if (b.Cleared && b.ObjectiveDone)
            {
                a = BattleAction.Leave();
                if (b.CanApply(a, out why)) return a;
            }


            if (!b.ObjectiveDone || !b.Cleared)
            {
                Unit blocker = Nearest(b, false);
                if (blocker != null && near == null)
                {
                    a = FightAny(b, blocker, false);
                    if (a.Type != ActionType.EndTurn) return a;
                }
            }
            return BattleAction.EndTurn();
        }





        private static bool LedgerStep(Battle b, Pos target, out Pos step)
        {
            step = b.Player.Pos;
            int[] far = b.Grid.Flood(target, null, 999, null);
            int best = far[b.Grid.Index(b.Player.Pos)];
            if (best < 0) return false;
            bool found = false;
            foreach (Pos c in b.ReachableCells(b.MoveCellsOf(b.Player)))
            {
                int d = far[b.Grid.Index(c)];
                if (d < 0 || d >= best || !b.CanApply(BattleAction.Move(c), out _)) continue;
                best = d; step = c; found = true;
            }
            return found;
        }


        private static bool BoxBlockedByUnits(Battle b)
        {
            Grid g = b.Grid;
            int[] free = null;
            Pos step;
            foreach (Container box in b.Containers)
            {
                if (box.Searched || g.Adjacent(b.Player.Pos, box.Pos) || b.StepToward(box.Pos, 1, out step)) continue;
                if (free == null) free = g.Flood(b.Player.Pos, b.ClosedDoorAt, 999, null);
                for (int i = 0; i < free.Length; i++)
                    if (free[i] > 0 && g.Distance(g.At(i), box.Pos) == 1) return true;
            }
            return false;
        }


        private static Unit Nearest(Battle b, bool threatsOnly)
        {
            Unit best = null;
            foreach (Unit u in b.Units)
            {
                if (!Target(u, threatsOnly)) continue;
                if (best == null || b.Grid.Distance(b.Player.Pos, u.Pos) < b.Grid.Distance(b.Player.Pos, best.Pos)) best = u;
            }
            return best;
        }

        private static bool Target(Unit u, bool threatsOnly)
        {
            return !u.IsAlly && !u.Down && (threatsOnly ? u.IsThreat : u.Mood != Mood.Pacified);
        }


        private static BattleAction FightAny(Battle b, Unit first, bool threatsOnly)
        {
            BattleAction a = Fight(b, first);
            if (a.Type != ActionType.EndTurn || b.Grid.Adjacent(b.Player.Pos, first.Pos)) return a;
            foreach (Unit u in b.Units)
            {
                if (u == first || !Target(u, threatsOnly)) continue;
                BattleAction other = Fight(b, u);
                if (other.Type != ActionType.EndTurn) return other;
            }
            return a;
        }


        private static BattleAction Fight(Battle b, Unit t)
        {
            Unit p = b.Player;
            string why;
            BattleAction a;
            bool adjacent = b.Grid.Adjacent(p.Pos, t.Pos);
            int melee = -1, meleeDmg = b.WeaponInHand(-1).Damage;
            for (int h = 0; h < 2; h++)
            {
                WeaponSpec w = b.WeaponInHand(h);
                if (w == null) continue;
                if (w.IsMelee) { if (w.Damage > meleeDmg) { melee = h; meleeDmg = w.Damage; } continue; }
                a = BattleAction.ClearJam(h);
                if (b.CanApply(a, out why)) return a;
                a = BattleAction.Bolt(h);
                if (b.CanApply(a, out why)) return a;
                a = BattleAction.Reload(h);
                if (p.Hands[h].Loaded <= 0 && b.CanApply(a, out why)) return a;

                a = BattleAction.Shoot(h, t.Id);
                if (!adjacent && b.CanApply(a, out why)) return a;
            }
            a = BattleAction.Melee(melee, t.Id);
            if (b.CanApply(a, out why)) return a;
            if (adjacent) return BattleAction.EndTurn();
            Pos step;
            if (b.StepToward(t.Pos, 1, out step))
            {
                a = BattleAction.Move(step);
                if (b.CanApply(a, out why)) return a;
            }
            return BattleAction.EndTurn();
        }
    }
}
