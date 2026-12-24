using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class BattleView
    {

        private static string SpecialBoxTip(Container box)
        {
            var help = new List<string> { Loc.T("nightrun.battle.tip_box_help", _b.ChoreCost) };
            if (_b.CaptainCardRoom && !box.Remains)
            {
                if (box.Emptied) return Loc.T("nightrun.security.prize_name") + "\n" + Loc.T("nightrun.security.box_empty");
                if (box.CardLocked) return WithHelp(Loc.T("nightrun.security.prize_name") + "\n" + Loc.T("nightrun.security.prize_locked"), help);
                return WithHelp(Loc.T("nightrun.security.prize_name") + XrayLine(box.Id), help);
            }
            Route r = RunSession.RouteNow;
            RouteNode n = RunSession.RoomNode;
            if (r == null || n == null || !GateTrip.On(r) || n.Id != GateTrip.SecurityRoomOf(r) || box.Id != UpperSecurity.BoxIndex(r) || box.Remains) return null;
            if (box.Emptied) return Loc.T("nightrun.boxkind.security") + "\n" + Loc.T(GateTrip.DroppedOf(r) ? "nightrun.security.box_empty" : "nightrun.security.box_sealed");
            return WithHelp(Loc.T("nightrun.boxkind.security") + XrayLine(box.Id), help);
        }
    }
}
