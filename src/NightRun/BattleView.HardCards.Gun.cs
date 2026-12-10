using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static partial class BattleView
    {

        private static bool FollowsYou(CardDef c)
        {
            return c != null && (c.Kind == CardKind.CartelGunDrug || c.Kind == CardKind.GunHeadshot || (c.Kind == CardKind.CartelBinge && c.IsGun));
        }


        private static bool HardGunHead(Unit u, CardDef c, string walk, ref string icon, ref string icon2, ref string num, ref Color color)
        {
            IntentKind k = u.Intent.Kind;
            switch (c.Kind)
            {
                case CardKind.GunSuppress:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_suppress"; num = walk; return true;
                case CardKind.GunCross:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_aim"; num = walk; return true;
                case CardKind.ShotgunBreach:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_act_pry"; num = walk; return true;
                case CardKind.GunFlash:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_throw"; icon2 = "nr_icon_stun"; return true;
                case CardKind.CartelPowder:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_throw"; icon2 = "nr_icon_pill"; return true;
                case CardKind.CartelInject:
                    if (k != IntentKind.Shutter) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_pill"; num = walk; return true;
                case CardKind.CartelWeld:
                    if (k != IntentKind.Shutter) return false;
                    icon = "nr_icon_switch"; icon2 = "nr_icon_guard"; num = walk; return true;
            }
            return false;
        }


        private static void HardGunEffects(Unit u, CardDef c, List<string> f)
        {
            switch (c.Kind)
            {
                case CardKind.GunSuppress: f.Add(Loc.T("nightrun.card.fx_suppress", Battle.SuppressApLoss)); break;
                case CardKind.GunCross: f.Add(Loc.T("nightrun.card.fx_cross")); break;
                case CardKind.GunHeadshot: f.Add(Loc.T("nightrun.card.tip_follow_one")); f.Add(Loc.T("nightrun.card.fx_double_damage")); break;
                case CardKind.GunFlash: f.Add(Loc.T("nightrun.card.fx_flash", Battle.FlashApLoss)); break;
                case CardKind.ShotgunBreach: f.Add(Loc.T("nightrun.card.fx_breach")); break;
                case CardKind.ShotgunSlug: f.Add(Loc.T("nightrun.card.fx_slug", Battle.SlugCells)); f.Add(Loc.T("nightrun.card.fx_double_damage")); break;
                case CardKind.CartelPowder: f.Add(Loc.T("nightrun.card.fx_powder", Battle.PowderRounds, Substances.DazeHit(Battle.PowderDazeLevel, _b.Cfg))); break;
                case CardKind.CartelInject:
                {
                    f.Add(Loc.T("nightrun.card.fx_inject", _b.Cfg.CardNumbRounds));
                    Unit t = null;
                    foreach (Unit o in _b.Units) if (o.Id == u.Intent.TargetId && !o.IsAlly) t = o;
                    if (t != null) f.Add(Loc.T("nightrun.card.fx_inject_who", Name(t.Id)));
                    break;
                }
                case CardKind.CartelWeld: f.Add(Loc.T("nightrun.card.fx_weld")); break;
                case CardKind.CartelBinge:
                    if (c.IsGun) f.Add(Loc.T("nightrun.card.tip_follow"));
                    f.Add(Loc.T("nightrun.card.fx_binge", _b.Cfg.CardNumbRounds));
                    break;
            }
        }


        internal static string HardCardLog(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.GunSuppress: return Loc.T("nightrun.card.log_suppress", Name(e.UnitId), Battle.SuppressApLoss);
                case CardKind.GunFlash: return Loc.T("nightrun.card.log_flash", Name(e.UnitId), Battle.FlashApLoss);
                case CardKind.ShotgunBreach: return Loc.T("nightrun.card.log_breach", Name(e.UnitId));
                case CardKind.CartelPowder:
                    return e.TargetId >= 0 ? Loc.T("nightrun.card.log_powder", Name(e.UnitId), Battle.PowderRounds, Substances.DazeHit(Battle.PowderDazeLevel, _b.Cfg))
                                           : Loc.T("nightrun.card.log_powder_void", Name(e.UnitId));
                case CardKind.CartelInject: return Loc.T("nightrun.card.log_inject", Name(e.UnitId), Name(e.TargetId), _b.Cfg.CardNumbRounds);
                case CardKind.CartelWeld: return e.TargetId >= 0 ? Loc.T("nightrun.card.log_weld", Name(e.UnitId)) : Loc.T("nightrun.card.log_weld_press");
                case CardKind.CartelBinge: return Loc.T("nightrun.card.log_binge", Name(e.UnitId), _b.Cfg.CardNumbRounds);
            }
            return null;
        }


        internal static string HardCardFloat(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.GunSuppress: return Loc.T("nightrun.card.float_suppress");
                case CardKind.GunFlash: return Loc.T("nightrun.card.float_flash");
                case CardKind.ShotgunBreach: return Loc.T("nightrun.card.float_breach");
                case CardKind.CartelPowder: return e.TargetId >= 0 ? Loc.T("nightrun.card.float_powder") : Loc.T("nightrun.battle.float_miss");
                case CardKind.CartelInject: return Loc.T("nightrun.card.float_inject");
                case CardKind.CartelWeld: return Loc.T("nightrun.card.float_weld");
                case CardKind.CartelBinge: return Loc.T("nightrun.card.float_binge");
            }
            return null;
        }
    }
}
