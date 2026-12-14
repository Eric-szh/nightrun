using System;
using System.Collections.Generic;

namespace NightRun.Rules
{










    public sealed partial class Battle
    {

        private bool Lurable(Unit u)
        {
            return u != null && !u.IsAlly && !u.Down && !u.Pest && u.Mood == Mood.Unaware && !Examining(u.Id) && !Dazed(u);
        }


        private Unit NearestLurable(Pos c, Func<Unit, bool> ok)
        {
            Unit best = null;
            long bestD = long.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (!Lurable(u) || !ok(u)) continue;
                long dx = u.Pos.X - c.X, dy = u.Pos.Y - c.Y, d = dx * dx + dy * dy;
                if (d < bestD || d == bestD && best != null && u.Id < best.Id) { best = u; bestD = d; }
            }
            return best;
        }


        public Unit JunkLureTarget(Pos c) { return NearestLurable(c, u => Hears(c, Cfg.JunkHearRadius, u.Pos)); }


        public Unit LaserLureTarget(Pos c) { return NearestLurable(c, u => VisionOf(u).Contains(c)); }


        private void Lure(Unit u, Pos at, int kind)
        {
            u.LureRound = Round;
            u.LureAt = at;
            u.HasNextFacing = true;
            u.NextFacing = DirUtil.Toward(u.Pos, at, u.Facing);
            u.Intent = new Intent { Kind = IntentKind.None, Dest = u.Pos };
            Emit(EventType.Lured, u.Id, kind, 0, u.Pos, at);
        }


        internal void JunkLanded(Pos c)
        {
            Unit u = JunkLureTarget(c);
            if (u != null) Lure(u, c, 0);
            else Emit(EventType.Lured, RoomUnit, 0, 0, c, c);
            if (!AlertShown) return;
            int amount = _alert.Percent(Cfg.JunkAlertHiPct) ? Cfg.JunkAlertHi : Cfg.JunkAlertLo;
            RaiseAlert(amount, true, AlertSource.Junk, u != null ? u.Id : 0);
        }


        public AlertPreview PreviewJunkAlert()
        {
            long hiW = Math.Max(0, Math.Min(100, Cfg.JunkAlertHiPct));
            return PreviewWeighted(AlertSource.Junk, new[] { new KeyValuePair<int, long>(Cfg.JunkAlertLo, 100 - hiW), new KeyValuePair<int, long>(Cfg.JunkAlertHi, hiW) });
        }




        public bool LaserReady { get { return LaserReadyOf(Player); } }


        public bool LaserReadyOf(Unit a) { return a.LaserPen || LaserHandFor(a) >= 0; }


        public int LaserHandFor(int prefer = -1) { return LaserHandFor(Player, prefer); }


        public int LaserHandFor(Unit a, int prefer = -1)
        {
            if (HasLaser(a, prefer)) return prefer;
            for (int h = 0; h < a.Hands.Length; h++) if (HasLaser(a, h)) return h;
            return -1;
        }

        private bool HasLaser(Unit a, int hand)
        {
            if (hand < 0 || hand >= a.Hands.Length) return false;
            HeldItem held = a.Hands[hand];
            return held != null && held.Weapon != null && held.Weapon.IsGun && held.Weapon.LaserPointer;
        }





        private bool DoLaser(Unit actor, BattleAction a, bool dry, out string why)
        {
            if (!LaserReadyOf(actor)) { why = "nolaser"; return false; }
            int h = LaserHandFor(actor, a.Hand);
            Pos c = a.Cell;
            if (!Grid.InBounds(c)) { why = "target"; return false; }
            Terrain t = Grid.Get(c);
            if (t == Terrain.FullCover || t == Terrain.Void || ClosedDoorAt(c)) { why = "target"; return false; }
            if (!Grid.Within(actor.Pos, c, Cfg.LaserRange)) { why = "far"; return false; }
            if (c != actor.Pos && !CanSee(actor.Pos, c)) { why = "sight"; return false; }
            if (!CanPay(ActionType.Laser, h, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Laser, h);
            Unit u = LaserLureTarget(c);
            if (u != null) Lure(u, c, 1);
            else Emit(EventType.Lured, RoomUnit, 1, 0, c, c);
            if (AlertShown) RaiseAlert(Cfg.LaserAlert, true, AlertSource.Laser, u != null ? u.Id : 0);
            return true;
        }


        public AlertPreview PreviewLaserAlert()
        {
            if (!AlertShown) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.LaserAlert, Hi = Cfg.LaserAlert, Source = AlertSource.Laser } });
        }




        public List<Unit> SmokeSeers(Pos c, int radius = 1)
        {
            var list = new List<Unit>();
            List<Pos> cells = SmokeCells(c, radius);
            for (int i = 0; i < Units.Count; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Pest || u.Mood != Mood.Unaware) continue;
                List<Pos> sees = VisionOf(u);
                foreach (Pos p in cells) if (sees.Contains(p)) { list.Add(u); break; }
            }
            list.Sort((x, y) => x.Id.CompareTo(y.Id));
            return list;
        }


        internal void SmokeSeenAlert(List<Unit> seers)
        {
            if (seers == null || seers.Count == 0 || !AlertShown) return;
            Unit first = seers[0];
            Emit(EventType.SmokeSeen, first.Id, seers.Count, 0, first.Pos, first.Pos);
            RaiseAlert(RollAlert(Cfg.SmokeSeenLo, Cfg.SmokeSeenHi), true, AlertSource.Smoke, first.Id);
        }


        public AlertPreview PreviewSmokeAlert(Pos c, int radius = 1)
        {
            if (!AlertShown || SmokeSeers(c, radius).Count == 0) return new AlertPreview();
            return PreviewParts(new List<AlertPart> { new AlertPart { Lo = Cfg.SmokeSeenLo, Hi = Cfg.SmokeSeenHi, Source = AlertSource.Smoke } });
        }
    }
}
