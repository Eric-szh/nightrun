using System;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class BattleView
    {

        internal static string BtnTip(string tip, string why)
        {
            return string.IsNullOrEmpty(why) ? tip : tip + "\n<color=#" + UnityEngine.ColorUtility.ToHtmlStringRGB(Ui.Warn) + ">" + why + "</color>";
        }


        private static bool IsWhyIcon(string icon)
        {
            return icon == "nr_icon_move" || icon == "nr_icon_fire" || icon == "nr_icon_aim" || icon == "nr_icon_undo" || icon == "nr_icon_leave" || icon == "nr_icon_shed";
        }


        private static string BarWhy(string icon)
        {
            if (_b == null || _b.IsOver || _b.Player == null) return null;
            switch (icon)
            {
                case "nr_icon_move":
                    { string moveWhy = _b.MoveWhyNow(out int need); return moveWhy == null ? null : WhyText.Of(moveWhy, ActionType.Move, need); }
                case "nr_icon_fire":
                    return BoltBlocksFire() ? Loc.T("nightrun.battle.attack_needs_bolt") : BandBlocksFire() ? Loc.T("nightrun.battle.band_walked")
                         : ShotgunHandNow() || AnyFoeInSights() ? null : Loc.T("nightrun.battle.fire_none");
                case "nr_icon_aim":
                    return AimWhy();
                case "nr_icon_undo":
                    return !_playing && !_b.CanUndoMove ? Loc.T("nightrun.battle.undo_fail") : null;
                case "nr_icon_shed":
                    string shedWhy;
                    return CanDo(BattleAction.Shed(), out shedWhy) ? null : RefusedText(BattleAction.Shed(), false);
                case "nr_icon_leave":
                    string why;
                    return CanDo(BattleAction.Leave(), out why) ? null : Loc.T(_b.Corridor ? "nightrun.battle.leave_fail_corridor" : "nightrun.battle.leave_fail");
            }
            return null;
        }


        private static bool AnyFoeInSights()
        {
            Unit p = _b.Player;
            foreach (Unit u in _b.Units) if (IsButtonFoe(u) && InSights(p, u)) return true;
            return false;
        }





        private static string AimWhy()
        {
            string why;
            if (CanDo(BattleAction.Aim(_hand), out why)) return null;
            string aim = Loc.T("nightrun.battle.btn_aim");
            return WhyText.Say(WhySay.Aim, why, aim, (Func<int>)(() => _b.AimCost(_hand)), (Func<int>)(() => _b.AimStaminaCost),
                       (Func<int>)(() => _b.MyStaminaLack(_b.AimStaminaCost)), (Func<int>)(() => _b.AimMaxLayers), (Func<object>)(() => AimNoWeapon(aim)))
                   ?? Loc.T("nightrun.battle.aim_fail");
        }


        private static string AimNoWeapon(string aim)
        {
            return WhyText.Say(WhySay.AimGun, _b.AimBlockedBy(_hand), aim) ?? Loc.T("nightrun.battle.aim_noweapon");
        }


        internal static string DevBarWhy(string icon) { return BarWhy(icon); }

        private static readonly System.Collections.Generic.Dictionary<string, Func<string>> _devBarTips = new System.Collections.Generic.Dictionary<string, Func<string>>();

        private static UiButton DevBarButton(string icon)
        {
            switch (icon)
            {
                case "nr_icon_move": return _btnMove;
                case "nr_icon_fire": return _btnFire;
                case "nr_icon_aim": return _btnAim;
                case "nr_icon_undo": return _btnUndo;
                case "nr_icon_leave": return _btnLeave;
                case "nr_icon_shed": return _btnShed;
                case "nr_icon_breathe": return _btnBreathe;
                case "nr_icon_act_charge": return _btnCharge;
                case "nr_icon_intent": return _btnIntent;
            }
            return null;
        }


        internal static bool DevPressBar(string icon)
        {
            if (_playing) FinishPlayback();
            UiButton b = DevBarButton(icon);
            if (b == null || b.OnClick == null) return false;
            _btnTip = null;
            b.OnClick();
            return true;
        }


        internal static int DevPendTargetId { get { return _pendTargetId; } }


        internal static bool DevBarUsable(string icon) { UiButton b = DevBarButton(icon); return b != null && b.Usable; }


        internal static string DevHoverBar(string icon)
        {
            Func<string> tip;
            if (_b == null || !_devBarTips.TryGetValue(icon, out tip)) return "";
            _btnTip = tip;
            _btnTipAt = DevBarButton(icon);
            PaintNow(false);
            return DevHintLine;
        }
    }
}
