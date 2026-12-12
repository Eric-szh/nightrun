using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class BattleView
    {

        private static bool NormalHead(Unit u, CardDef c, string walk, ref string icon, ref string icon2, ref string num)
        {
            switch (c.Kind)
            {
                case CardKind.Pounce:
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    icon = "nr_icon_sweep"; num = walk; return true;
                case CardKind.PinShot:
                    if (u.Intent.Kind != IntentKind.Zone) return false;
                    icon = "nr_icon_fire"; return true;
                case CardKind.Hesitate:
                    if (u.Intent.Kind != IntentKind.Wait) return false;
                    icon = "nr_icon_trade"; return true;
            }
            return false;
        }


        private static string NormalTip(Unit u, CardDef c)
        {
            if (c.Kind == CardKind.Hesitate && u.Intent.Kind == IntentKind.Wait) return Gray(Loc.T("nightrun.card.tip_still")) + "\n";
            return null;
        }


        private static void NormalEffects(Unit u, CardDef c, List<string> f)
        {
            switch (c.Kind)
            {
                case CardKind.Pounce: case CardKind.PinShot: f.Add(Loc.T("nightrun.card.fx_one_cell")); break;
                case CardKind.Haymaker: f.Add(Loc.TN("nightrun.card.fx_stab", 1, 1)); break;
                case CardKind.Hesitate: f.Add(Loc.T("nightrun.card.tip_still")); break;
            }
        }


        private static string NormalDescribe(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.Pounce: return Loc.T("nightrun.card.log_pounce_miss", Name(e.UnitId));
            }
            return null;
        }
    }
}
