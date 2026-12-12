using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static partial class BattleView
    {

        private static bool HardHead(Unit u, CardDef c, ref string icon, ref string icon2, ref string num, ref Color color)
        {
            string walk = Loc.T("nightrun.card.head_move", _b.CardMove(u));
            switch (c.Kind)
            {
                case CardKind.RatScreech: icon = "nr_icon_rally"; num = Loc.T("nightrun.card.head_next"); return true;
                case CardKind.MeatCall: icon = "nr_icon_alarm"; num = Loc.T("nightrun.card.head_next"); return true;
                case CardKind.ScavCall: icon = "nr_icon_rally"; num = Loc.T("nightrun.card.head_next"); return true;
                case CardKind.RatBurrow: icon = "nr_icon_dash"; return true;
                case CardKind.ThiefAsh: icon = "nr_icon_throw"; icon2 = "nr_icon_dazzle"; return true;
                case CardKind.ScavTrap: icon = "nr_icon_act_set_trap"; return true;
                case CardKind.RatSwarm:
                    if (u.Intent.Kind != IntentKind.WindUp && u.Intent.Kind != IntentKind.Unleash) return false;
                    icon = "nr_icon_charge"; color = Ui.Bad;
                    if (u.Intent.Kind == IntentKind.WindUp) num = Loc.T("nightrun.card.head_next");
                    return true;
                case CardKind.ThiefHamstring:
                    if (u.Intent.Kind != IntentKind.WindUp && u.Intent.Kind != IntentKind.Unleash) return false;
                    icon = "nr_icon_stab"; icon2 = "nr_icon_hobble"; color = Ui.Bad;
                    if (u.Intent.Kind == IntentKind.WindUp) num = Loc.T("nightrun.card.head_next");
                    return true;
                case CardKind.ThiefDisarm:
                    if (u.Intent.Kind != IntentKind.Pursue) return false;
                    icon = "nr_icon_snatch"; num = walk; return true;
                case CardKind.RatFlank: case CardKind.ThiefTrip: case CardKind.ScavPilfer:
                    if (u.Intent.Kind != IntentKind.Pursue) return false;
                    icon = "nr_icon_pursue"; num = walk;
                    icon2 = c.Kind == CardKind.RatFlank ? "nr_icon_act_twin" : c.Kind == CardKind.ThiefTrip ? "nr_icon_act_sprint" : "nr_icon_snatch";
                    return true;
            }
            return false;
        }


        private static string HardTip(Unit u, CardDef c)
        {
            switch (u.Intent.Kind)
            {
                case IntentKind.Call: return Gray(Loc.T("nightrun.card.tip_still")) + "\n";
            }
            return null;
        }


        private static string HardTipExtra(Unit u, CardDef c)
        {
            var f = new List<string>();
            HardEffects(u, c, f);
            string s = "";
            foreach (string x in f) s += TipNote(x);
            return s;
        }


        private static void HardEffects(Unit u, CardDef c, List<string> f)
        {
            switch (c.Kind)
            {
                case CardKind.RatFlank: f.Add(Loc.T("nightrun.card.fx_flank", Battle.FlankBonus)); break;
                case CardKind.RatScreech: f.Add(Loc.T("nightrun.card.fx_screech", Battle.ScreechCells)); break;
                case CardKind.RatBurrow: f.Add(Loc.T("nightrun.card.fx_burrow")); break;
                case CardKind.RatSwarm: f.Add(Loc.T("nightrun.card.fx_swarm")); break;
                case CardKind.MeatCall: f.Add(Loc.T("nightrun.card.fx_meat_call")); break;
                case CardKind.ThiefTrip: f.Add(Loc.T("nightrun.card.fx_trip")); break;
                case CardKind.ThiefAsh: f.Add(Loc.T("nightrun.card.fx_ash", Battle.AshCells, Battle.AshHitPenalty)); break;
                case CardKind.ThiefDisarm:
                {
                    int h = _b.DisarmHand();
                    if (h >= 0) f.Add(Loc.T("nightrun.card.tip_disarm", HandName(h)));
                    break;
                }
                case CardKind.ThiefHamstring: f.Add(Loc.TN("nightrun.card.fx_stab", _b.Cfg.CardStabRings, _b.Cfg.CardStabRings)); break;
                case CardKind.ScavTrap: f.Add(Loc.T("nightrun.card.fx_scav_trap", Battle.FoeTrapPain)); break;
                case CardKind.ScavPilfer:
                {
                    int k = _b.PilferTarget();
                    f.Add(k >= 0 ? Loc.T("nightrun.card.tip_pilfer", ItemKinds.Name((ItemKind)k)) : Loc.T("nightrun.card.fx_pilfer"));
                    break;
                }
                case CardKind.ScavCall: f.Add(Loc.T("nightrun.card.fx_scav_call")); break;
            }
        }


        private static string HandName(int h)
        {
            string name = _carried == null ? null : h == 0 ? _carried.LeftName : _carried.RightName;
            return string.IsNullOrEmpty(name) ? Loc.T("nightrun.battle.this_weapon") : name;
        }


        private static bool HardTakes(Unit u)
        {
            return u.Intent.Card == CardKind.ThiefDisarm && _b.DisarmHand() >= 0;
        }


        private static string HardDescribe(BattleEvent e)
        {
            switch ((CardKind)e.Amount)
            {
                case CardKind.RatScreech: return Loc.T("nightrun.card.log_screech", Name(e.UnitId));
                case CardKind.MeatCall: return Loc.T("nightrun.card.log_meat_call", Name(e.UnitId));
                case CardKind.ScavCall: return e.TargetId > 0 ? Loc.T("nightrun.card.log_scav_call", Name(e.UnitId)) : null;
                case CardKind.RatBurrow: return Loc.T(e.TargetId == 1 ? "nightrun.card.log_burrow" : "nightrun.card.log_burrow_void", Name(e.UnitId));
                case CardKind.ThiefTrip: return Loc.T("nightrun.card.log_trip", Name(e.UnitId));
                case CardKind.ThiefAsh: return Loc.T(e.TargetId == 1 ? "nightrun.card.log_ash" : "nightrun.card.log_ash_void", Name(e.UnitId), Battle.AshHitPenalty);
                case CardKind.ThiefDisarm:

                    ProbeLog.Try("夺械：从手上拿走原版物品", () => RunSession.TakeDisarmed(e.UnitId, e.TargetId));
                    return Loc.T("nightrun.card.log_disarm", Name(e.UnitId));
                case CardKind.ScavTrap: return e.TargetId < 0 ? Loc.T("nightrun.card.log_scav_trap", Name(e.UnitId)) : Loc.T("nightrun.card.log_trap_caught", Name(e.TargetId), Battle.FoeTrapPain);
            }
            return null;
        }
    }
}
