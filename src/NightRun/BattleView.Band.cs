using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{




    internal static partial class BattleView
    {
        private static Pos? _bandFrom;


        private static bool BandHandNow()
        {
            if (_b == null) return false;
            int g = GunHand();
            WeaponSpec w = g >= 0 ? _b.WeaponInHand(g) : null;
            return w != null && w.IsGun && ModeOf(w).Ground;
        }


        private static bool BandBlocksFire() { return BandHandNow() && _b.BandWalked; }

        private static string BandHint()
        {
            int g = GunHand();
            WeaponSpec w = _b.WeaponInHand(g);
            return Loc.T("nightrun.battle.band_hint", _b.ShotCost(w), _b.BandMinCellsOf(w), _b.BandShotsOf(w, _b.MyHand(g).Loaded));
        }





        private static void EnterBand(Pos at)
        {
            EnterFan(at);
            Pos o;
            if (FanOn() && _b.CanAimAt(at, out o)) BandClick(at);
        }

        private static void BandClick(Pos? cell)
        {
            int gun = GunHand();
            if (!cell.HasValue || gun < 0) { _hint = Loc.T("nightrun.battle.attack_no_sight"); Refresh(false); return; }
            if (!_bandFrom.HasValue)
            {
                _bandFrom = cell;
                _hint = Loc.T("nightrun.battle.band_hint_second");
                Refresh(false);
                return;
            }
            BattleAction a = BattleAction.Band(gun, _bandFrom.Value, cell.Value);
            string why;
            if (CanDo(a, out why)) { _fanAim = false; _bandFrom = null; Do(a, ""); return; }
            _hint = RefusedText(a, true);
            Refresh(false);
        }

        private static void DrawBandAim(Unit p, int gun, Pos aim)
        {
            if (!_bandFrom.HasValue) return;
            BandPlan plan = _b.PreviewBand(gun, _bandFrom.Value, aim);
            string why;
            bool canFire = CanDo(BattleAction.Band(gun, _bandFrom.Value, aim), out why);
            Vector2 a = Center(_bandFrom.Value), b = Center(aim);
            bool start = aim == _bandFrom.Value;
            Color line = canFire || start ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.7f, 0.7f, 0.7f, 0.45f);
            Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, line);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));
            Ui.Box(_aimLayer, a.x - 4f, a.y - 4f, 8f, 8f, line);
            Ui.Box(_aimLayer, b.x - 4f, b.y - 4f, 8f, 8f, line);
            if (start) return;
            if (!canFire)
            {
                string reason = WhyText.Say(WhySay.BandBadge, why)
                    ?? RefusedShort(BattleAction.Band(gun, _bandFrom.Value, aim));
                Badge(aim, Loc.T("nightrun.battle.badge_cannot_shoot"), reason, Ui.Dim);
                return;
            }
            for (int i = 0; i < plan.Victims.Count; i++)
            {
                BandVictim v = plan.Victims[i];
                Unit u = _b.Find(v.UnitId);
                _badgeLead = plan.Victims.Count > 1;
                _badgeTight = i > 0;
                try { Badge(u.Pos, Loc.T("nightrun.battle.badge_hit", v.Hit), Loc.T("nightrun.battle.badge_band_shots", v.Shots), ChanceColor(v.Hit), BandPartRow(v, u, gun)); }
                finally { _badgeLead = false; _badgeTight = false; }
            }
        }


        private static string BandPartRow(BandVictim v, Unit u, int gun)
        {
            if (_b.MyAimPart == BodyPart.None || !_b.CanAimPart(gun, u)) return null;
            return Head + Loc.T("nightrun.part.row_hit_only", Loc.T(BodyParts.Of(_b.MyAimPart).NameKey), Shown.Put(ShownItem.HitRow, _b.PartChance(v), tag: "part", on: u.Id));
        }


        internal static void DevBandPoint(Pos p, bool click)
        {
            _hoverX = p.X; _hoverY = p.Y;
            if (click) FanClick(p.X, p.Y, false); else Refresh(false);
        }


        private static void BandTint(HashSet<Pos> cells, HashSet<Pos> people)
        {
            if (!FanOn() || !BandHandNow() || !_bandFrom.HasValue || _playing) return;
            Pos? c = FanAimCell();
            if (!c.HasValue) return;
            BandPlan plan = _b.PreviewBand(GunHand(), _bandFrom.Value, c.Value);
            if (plan.Why != null) return;
            foreach (Pos f in plan.Fed) cells.Add(f);
            foreach (BandVictim v in plan.Victims) people.Add(v.Cell);
        }


        private static int _bandBullets;


        private static FxPoint BandEnd(int index, FxPoint a, Pos at)
        {
            return FxAt(ShotPath.BandEnd(_b, a.Spot, at, index + 1 < _queue.Count ? _queue[index + 1].Type : EventType.BandDone, ++_bandBullets));
        }


        private static float PlayBandShot(BattleEvent e, int index)
        {
            if (_landEnd < 0) StartBandLand(e, index);
            WeaponSpec gun = ShooterGun(e.UnitId);
            FxPoint a = MuzzleAt(e.UnitId, e.From, Chest(e.To), -1), b = BandEnd(index, a, e.To);
            MuzzleFire(e.UnitId, gun, a, b, -1);
            GunSound(gun);
            if (_fxLayer != null) FxBullet(a, b);
            return Fly(a, b) + 0.03f;
        }





        private static void StartBandLand(BattleEvent e, int index)
        {
            var targets = new List<int>();
            int end = index;
            for (; end < _queue.Count - 1 && _queue[end].Type != EventType.BandDone; end++)
            {
                EventType t = _queue[end].Type;
                if (t == EventType.ShotHit || t == EventType.ShotMiss || t == EventType.Suppressed) targets.Add(_queue[end].TargetId);
            }
            StartLand(end);
            MarkSideColumns(targets, PosOf(e.UnitId));
        }

        private static bool EnemyActor(int id)
        {
            Unit u = _b.Find(id);
            return u != null && !u.IsAlly;
        }


        private static bool FromBand(int index)
        {
            for (int j = index - 1; j >= 0; j--)
            {
                EventType t = _queue[j].Type;
                if (t == EventType.BandShot) return true;
                if (t == EventType.BandDone || t == EventType.ShotgunBlast || t == EventType.Moved || t == EventType.RoundStart || t == EventType.Reacted) return false;
            }
            return false;
        }
    }
}
