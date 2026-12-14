using System;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class BattleView
    {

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
                    return _b.MoveReachNow <= 0 ? Loc.T("nightrun.skill.why_ap", Loc.T("nightrun.battle.btn_move"), _b.MoveCost()) : null;
                case "nr_icon_fire":
                    return AnyFoeInSights() ? null : Loc.T("nightrun.battle.fire_none");
                case "nr_icon_aim":
                    return AimWhy();
                case "nr_icon_undo":
                    return !_playing && !_b.CanUndoMove ? Loc.T("nightrun.battle.undo_fail") : null;
                case "nr_icon_shed":
                    string shedWhy;
                    return CanDo(BattleAction.Shed(), out shedWhy) ? null : Loc.T("nightrun.battle.shed_why_ap");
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
            switch (why)
            {
                case "ap": return Loc.T("nightrun.skill.why_ap", aim, _b.AimCost(_hand));
                case "stamina": return Loc.T("nightrun.skill.why_stamina", aim, _b.AimStaminaCost, _b.MyStaminaLack(_b.AimStaminaCost));
                case "stackmax": return Loc.TN("nightrun.skill.why_aim_stackmax", _b.AimMaxLayers, _b.AimMaxLayers);
                case "already": return Loc.T("nightrun.battle.aim_already");
                case "weapon":

                    for (int k = 0; k < _b.MyHandCount; k++)
                    {
                        HeldItem held = _b.MyHand(k == 0 ? _hand : 1 - _hand);
                        if (held == null || held.Weapon == null || !held.Weapon.IsGun) continue;
                        if (held.Jammed) return Loc.T("nightrun.skill.why_gun_jammed", aim);
                        if (held.Loaded <= 0) return Loc.T("nightrun.skill.why_gun_empty", aim);
                    }
                    return Loc.T("nightrun.battle.aim_noweapon");
            }
            return Loc.T("nightrun.battle.aim_fail");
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
            Refresh(false);
            return DevHintLine;
        }
    }
}
