using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class WhyText
    {
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static string Of(ActionQuote q, BattleAction a)
        {
            if (q.Allowed || string.IsNullOrEmpty(q.Why)) return "";
            return Of(q.Why, a.Type, q.Need);
        }


        public static string Short(ActionQuote q, BattleAction a)
        {
            if (q.Allowed || string.IsNullOrEmpty(q.Why)) return "";
            object[] args = WhyCodes.Has(q.Why) && WhyCodes.Number(q.Why) != WhyNumber.None ? new object[] { q.Need } : new object[0];
            string key = "nightrun.why.badge." + q.Why;
            string s = Loc.T(key, args);
            if (s == key) return Of(q, a);
            Told(q.Why, args.Length > 0, q.Need);
            return s;
        }


        private static void Told(string why, bool hasNumber, int need)
        {
            Shown.Put(ShownItem.Why, 0, "", why);
            if (!hasNumber) return;
            WhyNumber n = WhyCodes.Number(why);
            Shown.Put(n == WhyNumber.Stamina ? ShownItem.Stamina : n == WhyNumber.Ap ? ShownItem.Ap : n == WhyNumber.Cells ? ShownItem.Cells : ShownItem.Count, need, tag: "need");
        }


        public static string Plain(string why, int need)
        {
            if (string.IsNullOrEmpty(why)) return "";
            object[] args = WhyCodes.Has(why) && WhyCodes.Number(why) != WhyNumber.None ? new object[] { need } : new object[0];
            string all = "nightrun.why." + why;
            string s = Loc.T(all, args);
            if (s == all && Warned.Add(all)) ProbeLog.Line("!! [原因] 没有字：" + all + "，WhyCodes 登记了就要在 zh、en 两份字表里写");
            Told(why, args.Length > 0, need);
            return s;
        }


        public static string Of(string why, ActionType type, int need)
        {
            if (string.IsNullOrEmpty(why)) return "";
            object[] args = WhyCodes.Has(why) && WhyCodes.Number(why) != WhyNumber.None ? new object[] { need } : new object[0];
            Told(why, args.Length > 0, need);
            string own = "nightrun.why." + why + "." + type.ToString().ToLowerInvariant();
            string s = Loc.T(own, args);
            if (s != own) return s;
            string all = "nightrun.why." + why;
            s = Loc.T(all, args);
            if (s != all) return s;
            if (Warned.Add(all)) ProbeLog.Line("!! [原因] 没有字：" + all + "（" + type + "），WhyCodes 登记了就要在 zh、en 两份字表里写");
            return all;
        }








        public static string Say(WhySay where, string why, params object[] args)
        {
            Dictionary<string, Func<object[], string>> table;
            Func<object[], string> say;
            if (string.IsNullOrEmpty(why) || !Says.TryGetValue(where, out table) || !table.TryGetValue(why, out say)) return null;
            return say(args ?? new object[0]);
        }


        private static object V(object[] a, int i)
        {
            if (i >= a.Length) return null;
            object o = a[i];
            if (o is Func<object> f) return f();
            if (o is Func<int> n) return n();
            return o;
        }

        private static int N(object[] a, int i) { return (int)V(a, i); }
        private static bool B(object[] a, int i) { return (bool)V(a, i); }

        private static readonly Dictionary<WhySay, Dictionary<string, Func<object[], string>>> Says = BuildSays();

        private static void Add(Dictionary<WhySay, Dictionary<string, Func<object[], string>>> d, WhySay where, string why, Func<object[], string> say)
        {
            Dictionary<string, Func<object[], string>> t;
            if (!d.TryGetValue(where, out t)) d[where] = t = new Dictionary<string, Func<object[], string>>(StringComparer.Ordinal);
            t.Add(why, say);
        }

        private static string Gunshy(object[] a) { return Loc.T("nightrun.perk.gunshy_why"); }

        private static Dictionary<WhySay, Dictionary<string, Func<object[], string>>> BuildSays()
        {
            var d = new Dictionary<WhySay, Dictionary<string, Func<object[], string>>>();


            Add(d, WhySay.ZapBadge, "nocell", a => Loc.T("nightrun.battle.badge_no_cell"));
            Add(d, WhySay.ZapBadge, "range", a => Loc.T("nightrun.battle.badge_zap_far", V(a, 0)));
            Add(d, WhySay.ZapBadge, "sight", a => Loc.T("nightrun.battle.badge_zap_sight"));
            Add(d, WhySay.MeleeBadge, "nocell", a => Loc.T("nightrun.battle.badge_no_cell"));
            Add(d, WhySay.ShotBadge, "gunshy", Gunshy);


            Add(d, WhySay.BandBadge, "gunshy", Gunshy);
            Add(d, WhySay.BandBadge, "walked", a => Loc.T("nightrun.battle.badge_band_walked"));
            Add(d, WhySay.BandBadge, "long", a => Loc.T("nightrun.battle.badge_band_long"));
            Add(d, WhySay.BandBadge, "short", a => Loc.T("nightrun.battle.badge_band_short"));
            Add(d, WhySay.BandBadge, "target", a => Loc.T("nightrun.battle.badge_band_target"));
            Add(d, WhySay.BandBadge, "jammed", a => Loc.T("nightrun.battle.badge_jammed"));
            Add(d, WhySay.BandBadge, "empty", a => Loc.T("nightrun.battle.badge_empty"));
            Add(d, WhySay.BandBadge, "sight", a => Loc.T("nightrun.battle.los_blocked"));


            Add(d, WhySay.GrenadeBadge, "gunshy", Gunshy);
            Add(d, WhySay.GrenadeBadge, "close", a => Loc.T("nightrun.battle.badge_grenade_close"));
            Add(d, WhySay.GrenadeBadge, "far", a => Loc.T("nightrun.battle.badge_grenade_far", V(a, 0)));
            Add(d, WhySay.GrenadeBadge, "target", a => Loc.T("nightrun.battle.badge_grenade_target"));
            Add(d, WhySay.GrenadeBadge, "underempty", a => Loc.T("nightrun.battle.badge_grenade_underempty"));


            Add(d, WhySay.CartelRefuse, "notchem", a => Loc.T("nightrun.cartel.cartel_refuse_notchem"));
            Add(d, WhySay.CartelRefuse, "full", a => Loc.T("nightrun.cartel.cartel_refuse_full"));
            Add(d, WhySay.CartelRefuse, "impure", a => Loc.T("nightrun.cartel.cartel_refuse_impure", V(a, 0)));


            Add(d, WhySay.Give, "target", a => Loc.T("nightrun.battle.give_refused"));
            Add(d, WhySay.Give, "useless", a => Loc.T("nightrun.battle.give_refused"));
            Add(d, WhySay.Give, "notchem", a => Loc.T("nightrun.cartel.cartel_refuse_notchem"));
            Add(d, WhySay.Give, "full", a => Loc.T("nightrun.cartel.cartel_refuse_full"));
            Add(d, WhySay.Give, "reach", a => Loc.T("nightrun.battle.give_too_far"));
            Add(d, WhySay.Give, "ap", a => Loc.T("nightrun.battle.give_ap", V(a, 0)));

            Add(d, WhySay.Rescue, "reach", a => Loc.T("nightrun.battle.rescue_too_far"));
            Add(d, WhySay.Rescue, "ap", a => Loc.T("nightrun.battle.bandage_ap", V(a, 0)));


            Add(d, WhySay.CellReloadTip, "full", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip_cell", V(a, 0)), Loc.T("nightrun.battle.reload_tip_cell_full")));
            Add(d, WhySay.CellReloadTip, "noammo", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip_cell", V(a, 0)), Loc.T("nightrun.battle.reload_tip_cell_noammo")));
            Add(d, WhySay.CellReloadTip, "ap", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip_cell", V(a, 0)), Loc.T("nightrun.battle.reload_tip_short", V(a, 1))));


            Add(d, WhySay.ReloadTip, "full", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip", V(a, 0)), Loc.T("nightrun.battle.reload_tip_full")));
            Add(d, WhySay.ReloadTip, "noammo", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip", V(a, 0)), Loc.T("nightrun.battle.reload_tip_noammo")));
            Add(d, WhySay.ReloadTip, "ap", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip", V(a, 0)), Loc.T("nightrun.battle.reload_tip_short", V(a, 1))));

            Add(d, WhySay.RouteReloadTip, "full", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip", V(a, 0)), Loc.T("nightrun.battle.reload_tip_full")));
            Add(d, WhySay.RouteReloadTip, "noammo", a => BattleView.BtnTip(Loc.T("nightrun.battle.reload_tip", V(a, 0)), Loc.T("nightrun.battle.reload_tip_noammo")));


            Add(d, WhySay.ReloadRow, "ap", a => Loc.T("nightrun.battle.reload_ap", V(a, 0), V(a, 1)));


            Add(d, WhySay.Caffeine, "again", a => Loc.T("nightrun.battle.caffeine_again"));
            Add(d, WhySay.ZeroChew, "ap", a => Loc.T("nightrun.battle.zerochew_ap", V(a, 0)));
            Add(d, WhySay.ZeroChew, "off", a => Loc.T("nightrun.battle.zerochew_off"));
            Add(d, WhySay.ZeroChew, "already", a => { if (!B(a, 1)) return null; int n = N(a, 2); return Loc.TN("nightrun.battle.zerochew_full", n, n); });
            Add(d, WhySay.Naloxone, "ap", a => Loc.T("nightrun.battle.naloxone_ap", V(a, 0)));

            Add(d, WhySay.Ingest, "between", a => Loc.T("nightrun.battle.between_rooms_only", V(a, 0)));
            Add(d, WhySay.Ingest, "again", a => Loc.T("nightrun.battle.caffeine_again"));
            Add(d, WhySay.Ingest, "ap", a => Loc.T("nightrun.battle.use_ap", V(a, 1)));
            Add(d, WhySay.Ingest, "full", a => Loc.T("nightrun.battle.water_full"));

            Add(d, WhySay.Consume, "ap", a => B(a, 0) ? Loc.T("nightrun.battle.eat_ap", V(a, 1)) : Loc.T("nightrun.battle.drink_ap", V(a, 1)));
            Add(d, WhySay.Consume, "full", a => B(a, 0) ? Loc.T("nightrun.battle.fed_full") : Loc.T("nightrun.battle.water_full"));
            Add(d, WhySay.Consume, "empty", a => Loc.T("nightrun.battle.container_empty"));


            Add(d, WhySay.Equip, "twohand", a => Loc.T("nightrun.battle.gear_two_hand", V(a, 0)));
            Add(d, WhySay.Equip, "thinking", a => BattleView.ThinkingWhy);
            Add(d, WhySay.Equip, "ap", a => Loc.T("nightrun.battle.equip_ap", V(a, 1)));

            Add(d, WhySay.Bolt, "ap", a => Loc.T("nightrun.battle.ap_need", V(a, 0)));

            Add(d, WhySay.Barrel, "onebarrel", a => Loc.T("nightrun.battle.mode_one_barrel"));
            Add(d, WhySay.Barrel, "stamina", a => Loc.T("nightrun.battle.need_stamina", V(a, 0)));


            Add(d, WhySay.Laser, "nolaser", a => Loc.T("nightrun.skill.why_laser_none"));
            Add(d, WhySay.Laser, "far", a => Loc.T("nightrun.skill.why_laser_far", V(a, 0)));
            Add(d, WhySay.Laser, "sight", a => Loc.T("nightrun.skill.why_laser_sight"));
            Add(d, WhySay.Laser, "ap", a => Loc.T("nightrun.skill.why_ap", Loc.T("nightrun.skill.laser"), V(a, 1)));
            Add(d, WhySay.Laser, "stamina", a => Loc.T("nightrun.skill.why_stamina", Loc.T("nightrun.skill.laser"), V(a, 2), V(a, 3)));


            Add(d, WhySay.PourPick, "whole", a => Loc.T("nightrun.skill.pour_whole"));
            Add(d, WhySay.PourPick, "numb", a => Loc.T("nightrun.skill.pour_numb"));
            Add(d, WhySay.PourPick, "reach", a => Loc.T("nightrun.skill.pour_reach"));
            Add(d, WhySay.PourPick, "ap", a => Loc.T("nightrun.skill.pour_ap", V(a, 0)));


            foreach (WhySay w in new[] { WhySay.ChargeCost, WhySay.ChargePick })
            {
                Add(d, w, "used", a => Loc.T("nightrun.skill.why_used_charge"));
                Add(d, w, "held", a => Plain("held", N(a, 0)));
                Add(d, w, "ap", a => Loc.T("nightrun.skill.why_ap", Loc.T("nightrun.battle.btn_charge"), V(a, 1)));
                Add(d, w, "stamina", a => Loc.T("nightrun.skill.why_stamina", Loc.T("nightrun.battle.btn_charge"), V(a, 2), V(a, 3)));
            }
            Add(d, WhySay.ChargePick, "twohand", a => Loc.T("nightrun.battle.charge_twohand"));


            Add(d, WhySay.Dazzle, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 1), V(a, 2)));
            Add(d, WhySay.Dazzle, "held", a => Plain("held", N(a, 3)));
            Add(d, WhySay.Dazzle, "stamina", a => (string)V(a, 4));
            Add(d, WhySay.Dazzle, "nolight", a => Loc.T("nightrun.skill.why_nolight"));
            Add(d, WhySay.Dazzle, "already", a => Loc.T("nightrun.skill.why_dazzle_already", V(a, 0)));
            Add(d, WhySay.Dazzle, "far", a => Loc.T("nightrun.skill.why_dazzle_far", V(a, 5)));
            Add(d, WhySay.Dazzle, "sight", a => Loc.T("nightrun.skill.why_dazzle_sight"));
            Add(d, WhySay.Dazzle, "facing", a => Loc.T("nightrun.skill.why_dazzle_facing", V(a, 0)));
            Add(d, WhySay.Dazzle, "tired", a => Loc.T("nightrun.skill.why_dazzle_tired", V(a, 0)));


            Add(d, WhySay.Sprint, "armor", a => Loc.T(B(a, 0) ? "nightrun.skill.why_sprint_reinforced" : "nightrun.skill.why_sprint_armor"));
            Add(d, WhySay.Sprint, "already", a => { int n = N(a, 1); return Loc.TN("nightrun.skill.why_sprint_already", n, n); });
            Add(d, WhySay.Repair, "nofabric", a => Loc.T("nightrun.skill.why_repair_nofabric"));
            Add(d, WhySay.Repair, "nothing", a => Loc.T("nightrun.skill.why_repair_nothing"));




            Add(d, WhySay.Dual, "gunshy", Gunshy);
            Add(d, WhySay.Dual, "nocell", a => Loc.T("nightrun.skill.why_power_cell", V(a, 6)));
            Add(d, WhySay.Dual, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 1), V(a, 2)));
            Add(d, WhySay.Dual, "stamina", a => (string)V(a, 3));
            Add(d, WhySay.Dual, "held", a => Plain("held", N(a, 4)));
            Add(d, WhySay.Dual, "used", a => Loc.T((string)V(a, 7)));
            Add(d, WhySay.Dual, "far", a => Loc.T("nightrun.skill.why_hand_shot_far", V(a, 5)));
            Add(d, WhySay.Dual, "nodual", a => Loc.T((string)V(a, 8)));
            Add(d, WhySay.Dual, "jammed", a => Loc.T("nightrun.skill.why_gun_jammed", V(a, 1)));
            Add(d, WhySay.Dual, "empty", a => Loc.T("nightrun.skill.why_gun_empty", V(a, 1)));
            Add(d, WhySay.Dual, "sight", a => (string)V(a, 0) != "" ? Loc.T((string)V(a, 9), V(a, 0)) : Loc.T("nightrun.skill.why_no_target"));
            Add(d, WhySay.Dual, "reach", a => (string)V(a, 0) != "" ? Loc.T("nightrun.skill.why_reach", V(a, 0)) : Loc.T("nightrun.skill.why_reach_row"));
            Add(d, WhySay.Dual, "notool", a => Loc.T("nightrun.skill.why_notool"));
            Add(d, WhySay.Dual, "twohand", a => Loc.T("nightrun.skill.why_twohand_pry"));
            Add(d, WhySay.Dual, "already", a => Loc.T("nightrun.skill.why_pried", V(a, 0)));
            Add(d, WhySay.Dual, "full", a => Loc.T("nightrun.skill.why_stamina_full"));
            Add(d, WhySay.Dual, "spent", a => Loc.T("nightrun.skill.why_spent"));
            Add(d, WhySay.Dual, "zero", a => Loc.T("nightrun.skill.why_breathe_zero") + (string)V(a, 10));
            Add(d, WhySay.Dual, "target", a => Loc.T("nightrun.skill.why_no_target"));
            Add(d, WhySay.Dual, "bipod", a => Loc.T("nightrun.skill.why_bipod"));
            Add(d, WhySay.Dual, "tripped", a => Loc.T("nightrun.skill.why_tripped"));


            Add(d, WhySay.Stance, "gunshy", Gunshy);
            Add(d, WhySay.Stance, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 1), V(a, 2)));
            Add(d, WhySay.Stance, "stamina", a => (string)V(a, 3));
            Add(d, WhySay.Stance, "nosight", a => Loc.T("nightrun.skill.why_nosight"));
            Add(d, WhySay.Stance, "jammed", a => Loc.T("nightrun.skill.why_jammed"));
            Add(d, WhySay.Stance, "empty", a => Loc.T("nightrun.skill.why_empty"));
            Add(d, WhySay.Stance, "bolt", a => Loc.T("nightrun.skill.why_bolt"));
            Add(d, WhySay.Stance, "underempty", a => Loc.T("nightrun.skill.why_underempty"));
            Add(d, WhySay.Stance, "already", a => Loc.T(B(a, 0) ? "nightrun.skill.why_already_watch" : "nightrun.skill.why_already_retaliate"));
            Add(d, WhySay.Stance, "attacked", a => Loc.T(B(a, 0) ? "nightrun.skill.why_attacked_watch" : "nightrun.skill.why_attacked_retaliate"));
            Add(d, WhySay.Stance, "nocounter", a => Loc.T("nightrun.skill.why_nocounter"));
            Add(d, WhySay.Stance, "twohand", a => Loc.T("nightrun.skill.why_twohand"));
            Add(d, WhySay.Guard, "gunshy", Gunshy);
            Add(d, WhySay.Guard, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 1), V(a, 2)));
            Add(d, WhySay.Guard, "nopipe", a => Loc.T("nightrun.skill.why_nopipe"));
            Add(d, WhySay.Guard, "twohand", a => Loc.T("nightrun.skill.why_twohand_guard"));
            Add(d, WhySay.Guard, "already", a => Loc.T("nightrun.skill.why_already_guard"));
            Add(d, WhySay.Guard, "attacked", a => Loc.T("nightrun.skill.why_attacked_guard"));

            Add(d, WhySay.SnipePick, "target", a => Loc.T("nightrun.skill.why_snipe_target", V(a, 0)));

            Add(d, WhySay.TrapPick, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 0), V(a, 1)));


            Add(d, WhySay.ThrowStart, "ap", a => Loc.T("nightrun.battle.throw_ap", V(a, 0)));
            Add(d, WhySay.ThrowStart, "stamina", a => Loc.T("nightrun.skill.why_stamina", V(a, 1), V(a, 0), V(a, 2)));
            Add(d, WhySay.ThrowStart, "few", a => (string)V(a, 3));

            Add(d, WhySay.ThrowAt, "close", a => B(a, 0) ? Loc.T("nightrun.battle.throw_close_item", V(a, 1)) : null);
            Add(d, WhySay.ThrowAt, "few", a => (string)V(a, 2));


            Add(d, WhySay.Aim, "ap", a => Loc.T("nightrun.skill.why_ap", V(a, 0), V(a, 1)));
            Add(d, WhySay.Aim, "stamina", a => Loc.T("nightrun.skill.why_stamina", V(a, 0), V(a, 2), V(a, 3)));
            Add(d, WhySay.Aim, "stackmax", a => { int n = N(a, 4); return Loc.TN("nightrun.skill.why_aim_stackmax", n, n); });
            Add(d, WhySay.Aim, "already", a => Loc.T("nightrun.battle.aim_already"));
            Add(d, WhySay.Aim, "weapon", a => (string)V(a, 5));


            Add(d, WhySay.AimGun, "jammed", a => Loc.T("nightrun.skill.why_gun_jammed", V(a, 0)));
            Add(d, WhySay.AimGun, "empty", a => Loc.T("nightrun.skill.why_gun_empty", V(a, 0)));


            Add(d, WhySay.RouteEat, "full", a => Loc.T("nightrun.run.fed_full"));
            Add(d, WhySay.RouteDrink, "full", a => Loc.T("nightrun.run.water_full"));
            Add(d, WhySay.RouteDrink, "empty", a => Loc.T("nightrun.run.water_empty"));
            Add(d, WhySay.RouteIngest, "full", a => Loc.T("nightrun.run.water_full"));
            Add(d, WhySay.RouteReload, "weapon", a => Loc.T("nightrun.run.no_gun"));
            return d;
        }
    }


    internal enum WhySay
    {
        ZapBadge, MeleeBadge, ShotBadge, BandBadge, GrenadeBadge, CartelRefuse, Give, Rescue,
        CellReloadTip, ReloadTip, RouteReloadTip, ReloadRow,
        Caffeine, ZeroChew, Naloxone, Ingest, Consume, Equip, Bolt, Barrel,
        Laser, PourPick, ChargeCost, ChargePick, Dazzle, Sprint, Repair, Dual, Stance, Guard, SnipePick, TrapPick,
        ThrowStart, ThrowAt, Aim, AimGun,
        RouteEat, RouteDrink, RouteIngest, RouteReload
    }
}
