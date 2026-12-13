using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{







    internal static partial class BattleView
    {

        private static bool _laserPick;

        private static string _throwName;

        private static string _thrownJunkName;

        private static int _noteLastLuredUnit;


        internal static int DevLurePreviewId = -1;
        internal static string DevLurePreviewText = "";

        private static string JunkThrownName() { return string.IsNullOrEmpty(_thrownJunkName) ? ItemKinds.Name(ItemKind.Junk) : _thrownJunkName; }


        internal static bool LaserPicking { get { return _laserPick; } }


        private static Unit LurePreview(out Pos at)
        {
            at = new Pos(_hoverX, _hoverY);
            if (_b == null || _b.IsOver || _playing || _hoverX < 0) return null;
            string why;
            if (_throwKind != null && _throwKind != ItemKind.Casing && Throwables.Of(_throwKind.Value).Lures) return CanDo(BattleAction.Throw(_throwKind.Value, at), out why) ? _b.JunkLureTarget(at) : null;
            if (_throwKind == ItemKind.Casing) return CanDo(BattleAction.Throw(ItemKind.Casing, at), out why) ? _b.CasingLureTarget(at) : null;
            if (_laserPick) return CanDo(BattleAction.Laser(at, _b.LaserHandFor(_hand)), out why) ? _b.LaserLureTarget(at) : null;
            return null;
        }





        private static bool DrawLureAim()
        {
            DevLurePreviewId = -1;
            DevLurePreviewText = "";
            if (_b == null || _hoverX < 0) return false;
            Pos c = new Pos(_hoverX, _hoverY);
            string why;
            var lines = new List<KeyValuePair<string, Color>>();
            Battle.AlertPreview pv = default(Battle.AlertPreview);
            bool lure = false;
            ThrowableDef def = _throwKind != null ? Throwables.Of(_throwKind.Value) : null;
            if (_laserPick || (def != null && def.Lures && _throwKind != ItemKind.Casing))
            {
                bool ok = _laserPick ? CanDo(BattleAction.Laser(c, _b.LaserHandFor(_hand)), out why) : CanDo(BattleAction.Throw(_throwKind.Value, c), out why);
                if (!ok) return false;
                lure = true;
                Pos at;
                Unit u = LurePreview(out at);
                DevLurePreviewId = u != null ? u.Id : 0;
                if (u != null)
                {
                    Marker(u.Pos, FaceIcon(DirUtil.Toward(u.Pos, c, u.Facing)), -0.45f);
                    lines.Add(new KeyValuePair<string, Color>(_laserPick ? Loc.T("nightrun.battle.lure_laser_who", Name(u.Id)) : Loc.T("nightrun.battle.lure_junk_who", Name(u.Id)), Ui.Cyan));
                }
                else lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.lure_none"), Ui.Dim));
                pv = _laserPick ? _b.PreviewLaserAlert() : _b.PreviewJunkAlert();
            }
            else if (_throwKind == ItemKind.Casing)
            {

                if (!CanDo(BattleAction.Throw(ItemKind.Casing, c), out why)) return false;
                lure = true;
                Pos at;
                Unit u = LurePreview(out at);
                DevLurePreviewId = u != null ? u.Id : 0;
                if (u != null)
                {
                    Marker(u.Pos, FaceIcon(DirUtil.Toward(u.Pos, c, u.Facing)), -0.45f);
                    lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.lure_casing_who", Name(u.Id)), Ui.Cyan));
                }
                else lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.lure_none"), Ui.Dim));
                pv = _b.PreviewCasingAlert();
            }
            else if (def != null && def.Smokes)
            {
                if (!CanDo(BattleAction.Throw(_throwKind.Value, c), out why)) return false;
                pv = _b.PreviewSmokeAlert(c, def.Radius);
                if (!pv.Shown) return false;
            }
            else return false;
            if (pv.Shown)
            {
                _alertPv = pv;
                lines.AddRange(AlertPreviewLines(pv));
            }
            if (!lure && lines.Count == 0) return false;
            var dev = new List<string>();
            foreach (KeyValuePair<string, Color> l in lines) dev.Add(l.Key);
            DevLurePreviewText = string.Join(" / ", dev.ToArray());
            var keep = KeepScene();
            KeepLine(keep, _b.Player.Pos, c, WHovered);
            Keep(keep, new Pos(c.X, c.Y - 1), WScene);
            InfoBox(c, lines, keep);
            return true;
        }




        private static void BeginLaser()
        {
            CloseMenu();
            ClearPending();
            _laserPick = true;
            SkillCost c = _b.CostOf(ActionType.Laser, _b.LaserHandFor(_hand));
            _hint = Loc.T("nightrun.skill.laser_pick", _b.Cfg.LaserRange, c.Ap, c.Stamina);
            ProbeLog.Line("[战斗] 激光点选格");
            Refresh(false);
        }


        private static void LaserAt(Pos p)
        {
            BattleAction a = BattleAction.Laser(p, _b.LaserHandFor(_hand));
            string why;
            if (!CanDo(a, out why))
            {
                _hint = LaserWhy(why, true);
                Refresh(false);
                return;
            }
            _laserPick = false;
            _hint = "";
            Do(a, Loc.T("nightrun.skill.why_fail"));
        }


        private static string LaserWhy(string why, bool picking)
        {
            RulesConfig c = _b.Cfg;
            switch (why)
            {
                case "nolaser": return Loc.T("nightrun.skill.why_laser_none");
                case "far": return Loc.T("nightrun.skill.why_laser_far", c.LaserRange);
                case "sight": return Loc.T("nightrun.skill.why_laser_sight");
                case "ap": return Loc.T("nightrun.skill.why_ap", Loc.T("nightrun.skill.laser"), _b.CostOf(ActionType.Laser, _b.LaserHandFor(_hand)).Ap);
                case "stamina":
                    {
                        int need = _b.CostOf(ActionType.Laser, _b.LaserHandFor(_hand)).Stamina;
                        return Loc.T("nightrun.skill.why_stamina", Loc.T("nightrun.skill.laser"), need, _b.MyStaminaLack(need));
                    }
            }
            return Loc.T("nightrun.skill.why_laser_target");
        }
    }
}
