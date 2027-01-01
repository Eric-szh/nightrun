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


        private static bool HardGunHead(Unit u, CardDef c, ref string icon, ref string icon2, ref string num, ref Color color)
        {
            IntentKind k = u.Intent.Kind;
            switch (c.Kind)
            {
                case CardKind.GunSuppress:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_suppress"; return true;
                case CardKind.GunCross:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_aim"; return true;
                case CardKind.ShotgunBreach:
                    if (k != IntentKind.Reposition) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_act_pry"; return true;
                case CardKind.GunBand:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_fire"; icon2 = "nr_icon_band"; return true;
                case CardKind.MercGuard:
                case CardKind.MercGuardTwo:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_aim"; icon2 = "nr_icon_guard"; return true;
                case CardKind.MercSmoke:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_throw"; icon2 = "nr_icon_move"; return true;
                case CardKind.MercWatch:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_aim"; icon2 = "nr_icon_fire"; return true;
                case CardKind.GunFlash:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_throw"; icon2 = "nr_icon_stun"; return true;
                case CardKind.CartelPowder:
                    if (k != IntentKind.Zone) return false;
                    icon = "nr_icon_throw"; icon2 = "nr_icon_pill"; return true;
                case CardKind.CartelInject:
                    if (k != IntentKind.Shutter) return false;
                    icon = "nr_icon_move"; icon2 = "nr_icon_pill"; return true;
                case CardKind.CartelWeld:
                    if (k != IntentKind.Shutter) return false;
                    icon = "nr_icon_switch"; icon2 = "nr_icon_guard"; return true;
            }
            return false;
        }


        private static void HardGunEffects(Unit u, CardDef c, List<string> f)
        {
            Unit to = _b.TargetFor(u);
            switch (c.Kind)
            {
                case CardKind.GunSuppress: f.Add(Whom(to, "nightrun.card.fx_suppress", Battle.SuppressApLoss)); break;
                case CardKind.GunCross: f.Add(Whom(to, "nightrun.card.fx_cross")); break;
                case CardKind.GunBand: f.Add(Whom(to, "nightrun.card.fx_gun_band", Battle.SuppressApLoss)); break;
                case CardKind.GunHeadshot: f.Add(Whom(to, Now(u, "nightrun.card.tip_follow_one"))); f.Add(Loc.T("nightrun.card.fx_double_damage")); break;
                case CardKind.MercGuard: f.Add(Loc.T("nightrun.card.fx_merc_guard")); break;
                case CardKind.MercGuardTwo: f.Add(Loc.T("nightrun.card.fx_merc_guard_two")); break;
                case CardKind.MercWatch: f.Add(Loc.T("nightrun.card.fx_merc_watch")); break;
                case CardKind.MercSmoke:
                {
                    ThrowableDef smoke = Throwables.Of(ItemKind.Smoke);
                    if (smoke != null) f.Add(Loc.T("nightrun.card.fx_merc_smoke", smoke.Radius * 2 + 1, _b.SmokeRoundsOf(ItemKind.Smoke)));
                    break;
                }
                case CardKind.GunFlash: f.Add(Whom(to, "nightrun.card.fx_flash", Battle.FlashApLoss)); break;
                case CardKind.ShotgunBreach: f.Add(Whom(to, "nightrun.card.fx_breach")); break;
                case CardKind.ShotgunSlug: f.Add(Loc.T("nightrun.card.fx_slug", Battle.SlugCells)); f.Add(Loc.T("nightrun.card.fx_double_damage")); break;
                case CardKind.CartelPowder: f.Add(Whom(to, "nightrun.card.fx_powder", Battle.PowderRounds, _b.PowderDazeHitShown)); break;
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
                    if (c.IsGun) f.Add(Whom(to, Now(u, "nightrun.card.tip_follow")));
                    f.Add(Loc.T(Now(u, "nightrun.card.fx_binge"), _b.Cfg.CardNumbRounds));
                    break;
            }
        }


        internal static string HardCardLog(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.GunSuppress: return Whom(_b.Find(e.TargetId), "nightrun.card.log_suppress", Name(e.UnitId), Battle.SuppressApLoss);
                case CardKind.GunFlash: return Whom(_b.Find(e.TargetId), "nightrun.card.log_flash", Name(e.UnitId), Battle.FlashApLoss);
                case CardKind.GunBand: return Loc.T("nightrun.card.log_gun_band", Name(e.UnitId), Obj(e.TargetId), Battle.SuppressApLoss);
                case CardKind.ShotgunBreach: return Loc.T(_b.Find(e.UnitId).IsAlly ? "nightrun.battle.log_ram_smash" : "nightrun.card.log_breach", Name(e.UnitId));
                case CardKind.CartelPowder:
                    return e.TargetId >= 0 ? Whom(_b.Find(e.TargetId), "nightrun.card.log_powder", Name(e.UnitId), Battle.PowderRounds, _b.PowderDazeHitShown)
                                           : Loc.T("nightrun.card.log_powder_void", Name(e.UnitId));
                case CardKind.CartelInject: return Loc.T("nightrun.card.log_inject", Name(e.UnitId), Name(e.TargetId), _b.Cfg.CardNumbRounds);
                case CardKind.CartelWeld: return e.TargetId >= 0 ? Loc.T("nightrun.card.log_weld", Name(e.UnitId)) : Loc.T("nightrun.card.log_weld_press");
                case CardKind.CartelBinge: return Loc.T("nightrun.card.log_binge", Name(e.UnitId), _b.Cfg.CardNumbRounds);
                case CardKind.UseItem:
                    switch ((CarryKind)e.TargetId)
                    {
                        case CarryKind.Bandage: return Loc.T("nightrun.card.log_use_bandage", Name(e.UnitId), _b.Cfg.UseBandageTemp);
                        case CarryKind.Oxymo: return Loc.T("nightrun.card.log_use_oxymo", Name(e.UnitId), _b.Cfg.UseOxymoCut, _b.Cfg.UseOxymoRounds);
                        case CarryKind.Nudka: return Loc.T("nightrun.card.log_use_nudka", Name(e.UnitId), _b.Cfg.UseNudkaCut, _b.Cfg.UseNudkaDamage, _b.Cfg.UseNudkaHit);
                        case CarryKind.Energy: return Loc.T("nightrun.card.log_use_energy", Name(e.UnitId), _b.Cfg.UseEnergyRounds, _b.Cfg.UseEnergyCells);
                    }
                    return null;
            }
            return null;
        }


        internal static string HardCardFloat(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.GunSuppress:
                case CardKind.GunBand: return Loc.T("nightrun.card.float_suppress");
                case CardKind.GunFlash: return Loc.T("nightrun.card.float_flash");
                case CardKind.ShotgunBreach: return Loc.T("nightrun.card.float_breach");
                case CardKind.CartelPowder: return e.TargetId >= 0 ? Loc.T("nightrun.card.float_powder") : HitWord.Miss(e).Text;
                case CardKind.CartelInject: return Loc.T("nightrun.card.float_inject");
                case CardKind.CartelWeld: return Loc.T("nightrun.card.float_weld");
                case CardKind.CartelBinge: return Loc.T("nightrun.card.float_binge");
                case CardKind.UseItem: return Loc.T("nightrun.card.float_use_" + MercZones.IdOf((CarryKind)e.TargetId));
            }
            return null;
        }
    }
}
