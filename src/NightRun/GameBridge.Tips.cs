using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {






        public static void Tooltip(RichTextBuilder b, GameItem item)
        {
            try
            {
                if (b == null || item == null) return;
                DescribeCarton(item);
                var night = new TipSink();
                NightTip(night, item);
                night.Flush(b, TipFolded);
                var turret = new TipSink();
                TurretItem.Tip(turret, item);
                RatPackItem.Tip(turret, item);
                SlotTip(turret, item, RunSession.Config);
                turret.Flush(b, false);
                var knifeMod = new TipSink();
                KnifeModTip(knifeMod, item);
                knifeMod.Flush(b, false);
                var gift = new TipSink();
                CartelGiftTip(gift, item, RunSession.Config);
                gift.Flush(b, false);
                if (RunSession.HeldInRoom(item))
                {
                    var held = new TipSink();
                    held.AddLine(Loc.T("nightrun.log.send_home", item.name));
                    held.Flush(b, false);
                }
            }
            catch (Exception e)
            {
                if (_tipFailed) return;
                _tipFailed = true;
                ProbeLog.Line("[提示框] 出错（只记这一次）：" + e);
                ProbeLog.Flush();
            }
        }

        private static void NightTip(TipSink b, GameItem item)
        {
                RulesConfig cfg = RunSession.Config;
                string id = item.identifier;
                WeaponClass cls;
                int ammoKeyTip;
                WeaponSpec gun = GunSpec(item, cfg);
                if (gun != null)
                {



                    b.AddEmptyLine(4);


                    b.Add(Loc.T("nightrun.tip.gun_head") + " ");
                    TipLine(b, GunTipValues(gun, cfg));

                    foreach (string line in ApLines(AttackWays.Gun(cfg, gun))) TipLine(b, line, true);
                    if (gun.Barrels > 0) TipNote(b, Loc.T("nightrun.tip.ap_barrel_next", cfg.BarrelNextCost), true);

                    string ammo = gun.Cell ? CellName(0) : AmmoNamesOf(gun.Caliber);
                    if (ammo != null) TipLine(b, ammo.Length > 0 ? Loc.T("nightrun.tip.gun_ammo", ammo) : Loc.T("nightrun.tip.gun_ammo_none"), true);

                    if (gun.CaliberUnadapted) TipNote(b, Loc.T("nightrun.tip.gun_caliber_fallback"));

                    if (gun.Grenade)
                    {
                        int pct = gun.DamagePctOf(cfg);
                        TipLine(b, Loc.T("nightrun.tip.gun_grenade", RingDamage(AmmoKind.Standard, 0, cfg, pct), RingDamage(AmmoKind.Standard, 1, cfg, pct), 2 * cfg.GrenadeHeRadius + 1, RingDamage(AmmoKind.Standard, 2, cfg, pct)));
                    }

                    if (gun.CanUnder) TipLine(b, Loc.T("nightrun.tip.gun_under", RingDamage(AmmoKind.Standard, 0, cfg), RingDamage(AmmoKind.Standard, 1, cfg), 2 * cfg.GrenadeHeRadius + 1, RingDamage(AmmoKind.Standard, 2, cfg)));

                    if (gun.Caliber != Tag(item, "GUN_CALIBER_TAG")) TipNote(b, Loc.T("nightrun.tip.gun_caliber_override", CaliberName(gun.Caliber)));

                    if (gun.Runaway) TipLine(b, Loc.T("nightrun.tip.gun_runaway", GunPanel.Pct1(Weapons.JamChance(gun, cfg))));

                    if (gun.Barrels > 0) TipLine(b, Loc.T("nightrun.tip.gun_barrels", gun.Barrels));

                    if (gun.RevolverFeed && gun.Barrels == 0) TipLine(b, Loc.T("nightrun.tip.gun_revolver_feed"));
                    foreach (string line in PierceLines(gun, cfg)) TipLine(b, line);

                    b.AddEmptyLine(4);
                }
                else if (TryMeleeClass(item, out cls))
                {
                    WeaponSpec w = OreUse.ReadSpec(item, cfg);
                    string head = MeleeTipHead(w.Zap == ZapKind.Baton ? WeaponClass.Blunt : cls, w.Damage);
                    if (w.ConditionPct != 0) head += Loc.T("nightrun.tip.melee_condition", MeleeConditionName(item), (w.ConditionPct > 0 ? "+" : "") + w.ConditionPct);
                    b.AddLine(head);
                    foreach (string line in ApLines(AttackWays.Melee(cfg, w))) TipLine(b, line, true);
                    MeleeFxTip(b, w);
                    if (w.Zap != ZapKind.None) ZapTip(b, w, cfg);

                    if (w.Style > 0)
                    {
                        TipLine(b, Loc.T("nightrun.tip.melee_style", w.Style));
                        TipNote(b, Loc.T("nightrun.tip.melee_style_note", GunPanel.Pct1(cfg.CritPermillePer10Style)));
                    }

                    TipLine(b, Loc.T("nightrun.tip.melee_aim", Battle.AimHitMulText(cfg, 1), Battle.AimDamageMulText(cfg, 1)));
                    if (cfg.AimStamina > 0) TipNote(b, Loc.T("nightrun.tip.gun_aim_stamina", cfg.AimStamina));
                    if (id == "crowbar")
                    {

                        TipLine(b, Loc.T("nightrun.tip.crowbar_lock"));
                        TipLine(b, Loc.T("nightrun.skill.tip_pry", cfg.PryCost, cfg.PryStamina));
                        TipNote(b, Loc.T("nightrun.skill.tip_pry_how"));
                        TipNote(b, Loc.T("nightrun.skill.tip_pry_crash", cfg.PryCrashPain));
                        StackNote(b, false);
                    }

                    if (Abilities.IsPipe(id))
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_guard", cfg.GuardCost));
                        TipNote(b, Loc.T("nightrun.skill.tip_guard_how", cfg.GuardStaminaPerHit, cfg.GuardBlockPct));
                        TipNote(b, Loc.T("nightrun.skill.tip_guard_slot"));
                        StackNote(b, false);
                    }

                    if (w.Counter)
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_counter", cfg.RetaliateCost, cfg.RetaliateStamina));
                        TipNote(b, Loc.T("nightrun.skill.tip_counter_how"));
                        TipNote(b, Loc.T("nightrun.skill.tip_counter_lost"));

                        if (Abilities.IsUtility(id))
                        {
                            TipLine(b, Loc.T("nightrun.skill.tip_blade_slot"));
                            TipNote(b, Loc.T("nightrun.skill.tip_blade_slot_how"));
                            StackNote(b, false);
                        }
                    }

                    if (id == Abilities.WaylayKnifeId) TipLine(b, Loc.T("nightrun.tip.waylay_knife"));
                    OreUse.BladeTip(b, item, cfg);
                    RubbleTip(b, id, cfg);

                    ItemKind also;
                    int key, units;
                    if (CountOf(item, out also, out key, out units) && also == ItemKind.Food)
                    {
                        b.AddEmptyLine(4);
                        Provisions.FoodTip(b, item, cfg);
                    }
                }
                else if (item.IsTag("GUN_CALIBER_TAG") && item.IsTag("GUN_CURRENT_FIREPOWER_TAG"))
                {

                    b.AddLine(Loc.T("nightrun.tip.gun_unsupported"));
                }
                else if (id == Abilities.RiotShieldId) RiotShieldTip(b, cfg);
                else if (MaterialId(item) == "wire")
                {
                    b.AddEmptyLine(4);
                    b.AddLine(Loc.T("nightrun.tip.wire_head"));
                    TipLine(b, Loc.T("nightrun.tip.wire_lock", cfg.LockWireChance));
                }
                else if (id == "flashlight")
                {
                    b.AddLine(Loc.T("nightrun.tip.flashlight_head"));

                    TipLine(b, Loc.T("nightrun.tip.flashlight_rubble"));

                    TipLine(b, Loc.TN("nightrun.skill.tip_light_seen", cfg.LightVisionBonus, cfg.LightVisionBonus));
                    TipNote(b, Loc.T("nightrun.skill.tip_light_on"));

                    if (Abilities.IsUtility(id))
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_light_slot", cfg.DazzleCost, cfg.DazzleStamina));
                        TipNote(b, Loc.T("nightrun.skill.tip_light_slot_how", cfg.DazzleRange, cfg.DazzleHitPenalty));
                        TipNote(b, Loc.T("nightrun.skill.tip_light_slot_bonus", cfg.DazzleYourHitBonus));
                        TipNote(b, Loc.T("nightrun.skill.tip_light_slot_limit"));
                        StackNote(b, false);
                    }
                }
                else if (id == Alarms.WireCutterId)
                {

                    b.AddEmptyLine(4);
                    b.AddLine(Loc.T("nightrun.tip.cutter_head"));
                    TipLine(b, Loc.T("nightrun.tip.cutter_cost", Battle.AlarmCutApWith(cfg)));
                    RubbleTip(b, id, cfg);
                }
                else if (IsGrenade25(item))
                {

                    b.AddEmptyLine(4);
                    b.Add(Loc.T("nightrun.tip.gun_head") + " ");
                    int heSide = 2 * cfg.GrenadeHeRadius + 1;
                    switch (Grenade25Kind(item))
                    {
                        case AmmoKind.Airburst: TipLine(b, Loc.T("nightrun.tip.grenade_airburst", RingDamage(AmmoKind.Airburst, 0, cfg))); break;
                        case AmmoKind.Piercing: TipLine(b, Loc.T("nightrun.tip.grenade_piercing", RingDamage(AmmoKind.Piercing, 0, cfg), RingDamage(AmmoKind.Piercing, 1, cfg))); break;
                        case AmmoKind.NonLethal: TipLine(b, Loc.T("nightrun.tip.grenade_nl", cfg.NonLethalDamagePct)); break;
                        default: TipLine(b, Loc.T("nightrun.tip.grenade_he", heSide, RingDamage(AmmoKind.Standard, 0, cfg), RingDamage(AmmoKind.Standard, 1, cfg), RingDamage(AmmoKind.Standard, 2, cfg), cfg.GrenadeDodgeKeepPct)); break;
                    }
                }
                else if (AmmoKeyOf(item, out ammoKeyTip))
                {


                    LearnCaliber(item, cfg);
                    AmmoKind k = AmmoKeys.Kind(ammoKeyTip);
                    b.AddEmptyLine(4);


                    int per = PerItemOf(item), left, max, rounds = AmmoRounds(item);
                    bool uneven = RoundsLeft(item, out left, out max) && max != per && rounds < per;
                    b.AddLine(Loc.T(uneven ? "nightrun.tip.ammo_left" : "nightrun.tip.ammo_head", AmmoKeys.Name(k), per, rounds));
                    if (k == AmmoKind.Piercing)
                    {
                        TipLine(b, Loc.T("nightrun.tip.ammo_piercing", ArmorDefs.PierceOfAmmo(AmmoKeys.Caliber(ammoKeyTip), cfg)));
                        TipLine(b, Loc.T("nightrun.tip.ammo_overpen", cfg.ArmorOverPenPct));

                        if (UtilityDefs.Fx(PassiveOfItem(item)).Pierce)
                        {
                            UtilityDef its = SlotDefOf(item);
                            bool told = its.Source != ModApi.Id && its.Fx.Pierce;
                            if (!told)
                            {
                                TipLine(b, Loc.T("nightrun.skill.tip_pierce_slot"));
                                TipNote(b, Loc.T("nightrun.skill.tip_pierce_how", cfg.PierceCells, cfg.PierceHitPenalty));
                            }
                            TipNote(b, Loc.T("nightrun.skill.tip_pierce_stock"));
                            if (!told) StackNote(b, false);
                        }
                    }
                    else if (k == AmmoKind.NonLethal)
                    {
                        TipLine(b, Loc.T("nightrun.tip.ammo_nl_damage", cfg.NonLethalDamagePct));
                        TipNote(b, Loc.T("nightrun.tip.ammo_nl_knock"));
                    }
                }
                else if (id == XrayScannerId)
                {

                    b.AddLine(Loc.T("nightrun.tip.xray_head"));
                    TipNote(b, Loc.T("nightrun.tip.xray_note"));
                }
                else NightUseTip(b, item, cfg);
        }






        private static void ZapTip(TipSink b, WeaponSpec w, RulesConfig cfg)
        {
            if (w.Zap == ZapKind.StunGun) TipLine(b, Loc.T("nightrun.tip.zap_range", w.RangeMax));
            TipLine(b, Loc.T(w.Zap == ZapKind.Baton ? "nightrun.tip.zap_on_baton" : "nightrun.tip.zap_on", cfg.ShockPain));
            if (w.Zap == ZapKind.Tazer) TipNote(b, Loc.T("nightrun.tip.zap_cost_tazer", w.CellUse, Math.Max(0, cfg.TazerAttackCost)));
            else TipNote(b, Loc.T("nightrun.tip.zap_cost", w.CellUse));
            TipLine(b, Loc.T(w.Zap == ZapKind.Baton ? "nightrun.tip.zap_off_baton" : "nightrun.tip.zap_off"));
            TipNote(b, Loc.T("nightrun.tip.zap_wake"));
        }


        internal static string GunDamageText(WeaponSpec gun, RulesConfig cfg)
        {
            if (gun.Grenade) return DamageCalc.GrenadeCentre(cfg, gun).ToString();
            return gun.Shotgun ? Weapons.PelletDamageOf(cfg, gun) + "×" + gun.Pellets + (gun.ModeNow == FireMode.AllBarrels ? "×" + gun.Barrels : "") : gun.Damage.ToString();
        }


        internal static string GunTipValues(WeaponSpec gun, RulesConfig cfg)
        {
            return gun.Shotgun
                ? Loc.T("nightrun.tip.gun_line_shotgun", Battle.ShownHit(cfg, gun), Battle.ShownHitCells(gun), GunDamageText(gun, cfg))
                : Loc.T("nightrun.tip.gun_line", gun.HitPct, gun.ShotsPerAction, GunDamageText(gun, cfg));
        }





        private static void CartelGiftTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            if (item == null || BattleView.CartelGiftTarget() == null) return;
            ItemKind kind;
            int key, units;
            bool chem = CountOf(item, out kind, out key, out units) && key < 0 && Cartel.IsChemical(kind);
            double pur = Drugs.Purity(item);
            b.AddEmptyLine(4);
            if (!chem || pur < 0) { b.AddLine(Loc.T("nightrun.cartel.item_notchem"), color: RenderHandler.ColorPalette.Red); return; }

            if (Math.Floor(pur) < cfg.CartelGiftPurityMin) b.AddLine(Loc.T("nightrun.cartel.item_impure", cfg.CartelGiftPurityMin), color: RenderHandler.ColorPalette.Red);
            else TipLine(b, Loc.T("nightrun.cartel.item_ok"));
        }


        internal static string AlertTip(int source, int amount) { Battle now = RunSession.Current; return now != null ? now.AlertRateShown(source, amount) : amount.ToString(); }

        internal static void TipNote(TipSink b, string text, bool keep = false) { b.AddLine("　" + text, color: RenderHandler.ColorPalette.Gray, keep: keep); }


        private const Passive SpareMags = Passive.Mag22 | Passive.Mag10 | Passive.MagSmg | Passive.Mag762;


        private static void SlotTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            UtilityDef d = SlotDefOf(item);
            if (d == null || d.Source == ModApi.Id) return;
            b.AddEmptyLine(4);
            b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
            TipLine(b, ModText.Of(d.Source, new AllyText(d.DescKey, d.NumsNow(cfg))));
            StackNote(b, false);
            TipNote(b, ModText.FromLine(d.Source));
        }


        internal static void StackNote(TipSink b, bool stacks) { TipNote(b, Loc.T(stacks ? "nightrun.tip.stack_yes" : "nightrun.tip.stack_no")); }


        private static bool IsArmorTipItem(GameItem item)
        {
            return ArmorDefs.IsLining(item.identifier) || item.identifier == Abilities.RatGuardId || item.identifier == Abilities.FirstAidVestId || GearWindow.IsPlate(item) || GearWindow.IsVest(item);
        }


        private static int RingDamage(AmmoKind k, int ring, RulesConfig cfg, int pct = 100) { return Battle.GrenadeRingRaw(k, ring, cfg).Pct(pct).Ceil(); }


        private static string ThrowCostText(ItemKind k, RulesConfig cfg) { return Loc.T("nightrun.tip.throw_cost", Throwables.ApOf(k, cfg), Throwables.RangeOf(k, cfg)); }


        internal static bool HasNightArmorTip(GameItem item, RulesConfig cfg)
        {
            return item != null && IsArmorTipItem(item) && PieceOf(item, cfg) != null;
        }






        private static void ArmorTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            ArmorPiece p = PieceOf(item, cfg);
            if (p == null) return;
            b.AddLine(Loc.T("nightrun.tip.armor_head", p.Prot, (p.Eff / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)));
            TipLine(b, Loc.T("nightrun.tip.armor_dur", p.Dur, p.Max), true);
            p.FillTemp();
            TipLine(b, Loc.T("nightrun.tip.armor_temp", p.Temp), true);
            int medium = MediumTempShown(item, p, cfg);
            if (medium > 0) TipLine(b, Loc.T("nightrun.tip.armor_medium_temp", medium), true);
            TipNote(b, Loc.T("nightrun.tip.armor_how"));
            TipNote(b, Loc.T("nightrun.tip.armor_temp_note"));
            if (ArmorDefs.IsLining(item.identifier)) TipLine(b, Loc.T("nightrun.tip.armor_liner_pain"), true);
            TipNote(b, Loc.T("nightrun.tip.armor_scale"));
            if (p.Dodge < 0) TipNote(b, Loc.T("nightrun.tip.armor_dodge", p.Dodge), true);
            if (p.Dodge < 0) TipNote(b, Loc.T("nightrun.tip.armor_owed"));
            if (p.Acc < 0) TipNote(b, Loc.T("nightrun.tip.armor_hit", p.Acc), true);
            if (p.Fixable) TipNote(b, Loc.T("nightrun.tip.armor_fixed"));
            else if (item.identifier == Abilities.RatGuardId) TipNote(b, Loc.T("nightrun.tip.armor_guard_nofix"));
            else if (item.identifier == Abilities.FirstAidVestId)
            {
                TipNote(b, Loc.T("nightrun.item.first_aid_vest_tip"));
                TipNote(b, Loc.T("nightrun.item.first_aid_vest_tip_grid"));
            }
            else TipNote(b, Loc.T("nightrun.tip.armor_plate_one"));
        }


        private static int MediumTempShown(GameItem item, ArmorPiece p, RulesConfig cfg)
        {
            List<GameItem> worn = GearWindow.ArmorPieceItems();
            int at = worn.IndexOf(item);
            if (at < 0) return ArmorKit.MediumTempOf(new[] { p }, 0, cfg);
            var kit = new List<ArmorPiece>();
            int mine = -1;
            for (int i = 0; i < worn.Count; i++)
            {
                ArmorPiece one = PieceOf(worn[i], cfg);
                if (one == null) continue;
                if (i == at) mine = kit.Count;
                kit.Add(one);
            }
            return ArmorKit.MediumTempOf(kit.ToArray(), mine, cfg);
        }


        private static void RiotShieldTip(TipSink b, RulesConfig cfg)
        {
            b.AddLine(Loc.T("nightrun.item.riot_shield_tip_head", cfg.ShieldProt, (cfg.ShieldEffPermille / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)));
            TipLine(b, Loc.T("nightrun.item.riot_shield_tip_slow", cfg.ShieldMoveCut), true);
            TipNote(b, Loc.T("nightrun.item.riot_shield_tip_front"));
            TipNote(b, Loc.T("nightrun.tip.armor_how"));
        }


        internal static string BodyPartText(BodyPart p, RulesConfig c)
        {
            string key = BodyParts.Of(p).TipKey;
            if (p == BodyPart.Head) return Loc.T(key, c.PartHeadHitCost, (c.PartHeadDamagePct / 100f).ToString("0.#"), c.PartHeadAimLoss);
            if (p == BodyPart.Arm) return Loc.T(key, c.PartArmHitCost, c.PartArmDamageLossPct);
            if (p == BodyPart.Leg) return Loc.T(key, c.PartLegHitCost, c.PartLegCellLoss);
            return Loc.T(key);
        }


        internal static List<string> PierceLines(WeaponSpec gun, RulesConfig cfg)
        {
            var l = new List<string>();
            if (gun.GunPierce == null) return l;
            PierceRule p = gun.GunPierce.Full(cfg);
            l.Add(p.People == 0 ? Loc.T("nightrun.tip.gun_pierce_all", p.Cells) : Loc.TN("nightrun.tip.gun_pierce", p.People, p.People, p.Cells));
            l.Add(Loc.T("nightrun.tip.gun_pierce_cost", p.HitLoss, p.DamagePct));
            return l;
        }

        internal static void TipLine(TipSink b, string text, bool keep = false) { b.AddLine(text, color: RenderHandler.ColorPalette.LightBlue, keep: keep); }





        private static bool FittedTip(TipSink b, string id, GunPart fx, RulesConfig cfg)
        {
            bool head = false;
            foreach (GunPartDef pd in GunParts.All)
            {
                if ((fx & pd.Part) == 0 || pd.Fx.Snipe) continue;
                if (!head)
                {
                    head = true;
                    b.AddEmptyLine(4);
                    b.AddLine(Loc.T("nightrun.skill.tip_gel_head"));
                }
                TipLine(b, GunPanel.PartLine(pd, id, cfg), true);
                if (pd.NoteKey != null) TipNote(b, Loc.T(pd.NoteKey));
                string range = GunPanel.PartRangeLine(pd, id);
                if (range != null) TipLine(b, range);
            }
            return head;
        }


        private static void RubbleTip(TipSink b, string id, RulesConfig cfg)
        {
            if (Array.IndexOf(Rules.Rubble.Tools, id) < 0) return;
            TipLine(b, Loc.T("nightrun.tip.rubble_break", Rules.Rubble.BreakChance(id, cfg)));
            TipNote(b, Loc.T("nightrun.tip.rubble_place"));
        }









        private static string AidRoomLine(RulesConfig cfg) { return Shown.Line("nightrun.tip.in_room", ShownItem.Ap, RunSession.MedicalRoomAp(cfg)); }

        private static void NightUseTip(TipSink b, GameItem item, RulesConfig cfg)
        {
            string id = item.identifier;
            ItemKind kind;
            int key, units;
            string inRoom = Loc.T("nightrun.tip.in_room", cfg.CostOther);
            string between = Loc.T("nightrun.tip.between");
            string rescue = Loc.T("nightrun.tip.rescue");
            if (CountOf(item, out kind, out key, out units) && key < 0)
            {
                b.AddEmptyLine(4);
                switch (kind)
                {

                    case ItemKind.HemoBandage:
                        b.AddLine(Loc.T("nightrun.tip.bandage_temp", Rules.Loadout.TempHpOf(kind, cfg, RunSession.HealPctNow)));
                        b.AddLine(Loc.T("nightrun.tip.bandage_temp_bleed"));
                        TipLine(b, AidRoomLine(cfg));
                        TipNote(b, rescue);
                        break;
                    case ItemKind.OintmentBandage:
                    {
                        int turns = ItemKinds.RegenTurns(kind, cfg);
                        b.AddLine(Loc.T("nightrun.tip.bandage_regen", Rules.Loadout.RegenOf(kind, cfg, RunSession.HealPctNow)));
                        b.AddLine(Loc.TN("nightrun.tip.bandage_regen_turns", turns, turns));
                        TipLine(b, AidRoomLine(cfg));
                        TipNote(b, rescue);
                        break;
                    }
                    case ItemKind.BasicBandage:
                    case ItemKind.SkinGraft:
                    case ItemKind.MedicalRoe:
                    case ItemKind.CommonMedical:
                    case ItemKind.RestrictedMedical:

                        b.AddLine(Loc.T("nightrun.tip.bandage_hemo", Rules.Loadout.HealOf(kind, cfg, RunSession.HealPctNow)));
                        TipLine(b, AidRoomLine(cfg));
                        TipNote(b, rescue);
                        break;
                    case ItemKind.SmellingSalts:
                        b.AddLine(Loc.T("nightrun.tip.salts_head"));
                        TipLine(b, Loc.T("nightrun.tip.salts_rule", cfg.SaltsHp));
                        break;
                    case ItemKind.BloodBag:
                        b.AddLine(Loc.T("nightrun.tip.blood_bag", Rules.Loadout.HealOf(kind, cfg, RunSession.HealPctNow)));
                        TipLine(b, between);
                        break;
                    case ItemKind.Caffeine:

                        Drugs.CaffeineTip(b, item, cfg);
                        TipLine(b, cfg.CaffeineCost <= 0 ? Loc.T("nightrun.tip.caffeine_free") : Loc.T("nightrun.tip.caffeine_cost", cfg.CaffeineCost));
                        TipNote(b, Loc.T("nightrun.tip.caffeine_room"));
                        break;
                    case ItemKind.RubbingAlcohol:
                        b.AddLine(Loc.T("nightrun.tip.rubbing_alcohol"));
                        TipLine(b, Loc.T("nightrun.tip.rubbing_alcohol_pain", cfg.AlcoholPourPain));
                        TipLine(b, Loc.T("nightrun.tip.rubbing_alcohol_cost", cfg.CostOther));
                        int pours = UsesLeft(item, kind, cfg);
                        TipLine(b, Loc.TN("nightrun.tip.uses_left", pours, pours));
                        break;
                    case ItemKind.Salve:
                        b.AddLine(Loc.T("nightrun.tip.salve", Rules.Loadout.HealOf(kind, cfg, RunSession.HealPctNow)));
                        TipLine(b, between);
                        int uses = UsesLeft(item, kind, cfg);
                        TipLine(b, Loc.TN("nightrun.tip.uses_left", uses, uses));
                        break;
                    case ItemKind.SurgeryKit:
                        b.AddLine(Loc.T("nightrun.tip.surgery_head"));
                        TipLine(b, Loc.T("nightrun.tip.surgery_heal", Rules.Loadout.SurgeryHealOf(cfg, RunSession.HealPctNow)));
                        TipLine(b, Loc.T("nightrun.tip.surgery_cut", cfg.SurgeryCutPain));
                        TipLine(b, between);
                        TipNote(b, Loc.T("nightrun.tip.surgery_keep"));


                        TipLine(b, Loc.T("nightrun.tip.surgery_rescue"));
                        TipNote(b, Loc.T("nightrun.tip.surgery_bandage"));
                        TipLine(b, Loc.T("nightrun.tip.surgery_stable"));
                        TipNote(b, Loc.T("nightrun.tip.surgery_minor"));
                        break;
                    case ItemKind.Flashbang:
                        b.AddLine(Loc.T("nightrun.tip.flash_head"));
                        TipLine(b, ThrowCostText(ItemKind.Flashbang, cfg));
                        TipLine(b, cfg.FlashStunTurns == 1 ? Loc.T("nightrun.tip.flash_stun_one") : Loc.T("nightrun.tip.flash_stun", cfg.FlashStunTurns));
                        TipNote(b, Loc.T("nightrun.tip.flash_noise", cfg.NoiseRadius(cfg.FlashNoise)));
                        break;
                    case ItemKind.Smoke:
                        b.AddLine(Loc.T("nightrun.tip.smoke_head"));
                        TipLine(b, ThrowCostText(ItemKind.Smoke, cfg));
                        TipLine(b, Loc.TN("nightrun.tip.smoke_rounds", cfg.SmokeRounds, cfg.SmokeRounds));
                        TipNote(b, Loc.T("nightrun.tip.smoke_note"));
                        TipNote(b, Loc.T("nightrun.tip.smoke_seen", AlertTip(AlertSource.Smoke, cfg.SmokeSeenLo), AlertTip(AlertSource.Smoke, cfg.SmokeSeenHi)));
                        break;
                    case ItemKind.Popper:
                        b.AddLine(Loc.T("nightrun.tip.popper_head"));
                        TipLine(b, Loc.T("nightrun.tip.popper_push", cfg.PopperPush));
                        TipLine(b, cfg.PopperStun == 1 ? Loc.T("nightrun.tip.flash_stun_one") : Loc.T("nightrun.tip.flash_stun", cfg.PopperStun));
                        TipLine(b, Loc.T("nightrun.tip.popper_crash", cfg.PopperPain));
                        TipLine(b, Loc.T("nightrun.tip.popper_cost", Popper.Ap(cfg)));
                        TipNote(b, Loc.T("nightrun.tip.popper_noise"));
                        break;
                    case ItemKind.EmptyGift:
                        b.AddLine(Loc.T("nightrun.tip.gift_head"));
                        TipLine(b, ThrowCostText(ItemKind.EmptyGift, cfg));
                        TipLine(b, Loc.T("nightrun.tip.gift_who"));
                        TipLine(b, Loc.T("nightrun.tip.gift_open", cfg.GiftStay));
                        TipNote(b, Loc.T("nightrun.tip.casing_alert", AlertTip(AlertSource.Gift, Battle.CasingAlertMin), AlertTip(AlertSource.Gift, Battle.CasingAlertMax)));
                        break;
                    case ItemKind.CandyCane:
                        b.AddLine(Loc.T("nightrun.tip.cane_head"));
                        TipLine(b, Loc.T("nightrun.tip.cane_range", cfg.CaneRange));
                        TipLine(b, cfg.CaneStun == 1 ? Loc.T("nightrun.tip.flash_stun_one") : Loc.T("nightrun.tip.flash_stun", cfg.CaneStun));
                        TipLine(b, Loc.T("nightrun.tip.cane_shield"));
                        TipLine(b, Loc.T("nightrun.tip.cane_cost", CandyCane.Ap(cfg)));
                        TipNote(b, Loc.T("nightrun.tip.cane_immune"));
                        break;

                    case ItemKind.Junk:
                        b.AddLine(Loc.T("nightrun.tip.junk_head"));
                        TipLine(b, ThrowCostText(ItemKind.Junk, cfg));
                        TipLine(b, Loc.T("nightrun.tip.junk_who", cfg.JunkHearRadius));
                        TipNote(b, Loc.T("nightrun.tip.junk_alert", AlertTip(AlertSource.Junk, cfg.JunkAlertLo), AlertTip(AlertSource.Junk, cfg.JunkAlertHi)));
                        break;

                    case ItemKind.Food: Provisions.FoodTip(b, item, cfg); break;
                    case ItemKind.Water: Provisions.WaterTip(b, item, cfg); break;

                    case ItemKind.Naloxone:
                        b.AddLine(Loc.T("nightrun.tip.naloxone_head"));
                        TipLine(b, Loc.T("nightrun.tip.naloxone_effect"));
                        TipNote(b, Shown.Line("nightrun.tip.naloxone_cost", ShownItem.Ap, RunSession.NaloxoneRoomAp(cfg)));
                        break;
                    case ItemKind.BlueBlood:
                        b.AddLine(Loc.T("nightrun.tip.blue_blood_head", Rules.Loadout.BlueBloodOf(cfg, RunSession.HealPctNow)));
                        TipLine(b, Loc.T("nightrun.tip.blue_blood_until"));
                        TipNote(b, Loc.T("nightrun.tip.route_only"));
                        break;
                    case ItemKind.Immunivax:
                        b.AddLine(Loc.T("nightrun.tip.immunivax_head"));
                        TipLine(b, Loc.T("nightrun.tip.route_only"));
                        TipNote(b, Loc.T("nightrun.tip.immunivax_note"));
                        break;
                    case ItemKind.Phagimycin:
                        b.AddLine(Loc.T("nightrun.tip.phagimycin_head"));
                        TipLine(b, between);
                        TipNote(b, Loc.T("nightrun.tip.phagimycin_note"));
                        break;

                    case ItemKind.ZeroChew:
                        b.AddLine(Loc.T("nightrun.tip.zerochew_head"));
                        TipLine(b, Loc.TN("nightrun.tip.zerochew_rooms", cfg.ZeroChewRooms, cfg.ZeroChewRooms));
                        TipLine(b, inRoom);
                        TipNote(b, Loc.T("nightrun.tip.zerochew_fed"));
                        TipNote(b, Loc.T("nightrun.tip.zerochew_again"));
                        TipNote(b, Loc.T("nightrun.tip.give_note"));

                        TipLine(b, Loc.T("nightrun.skill.tip_chew_slot", cfg.ZeroChewSlotFedPct, cfg.ZeroChewSlotStaminaLoss));
                        TipNote(b, Loc.T("nightrun.skill.tip_chew_slot_note", cfg.ZeroChewSlotFedPct, cfg.ZeroChewSlotStaminaLoss));
                        StackNote(b, false);
                        break;

                    case ItemKind.Liquid: Drugs.LiquidTip(b, item, cfg); break;
                    default:
                        if (ItemKinds.ModThrowSlot(kind) >= 0) ModThrowTip(b, Throwables.Of(kind), cfg);
                        else if (Substances.Is(kind)) Drugs.Tip(b, kind, item, cfg);
                        break;
                }
                return;
            }
            GunPart fx = PartFxOf(item);
            bool fitted = FittedTip(b, id, fx, cfg);
            if (id == GunPartId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.gun_part_head"));
                TipNote(b, Loc.T("nightrun.tip.gun_part_where"));
            }
            else if (id == TacticalLightId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.tactical_light_head"));
            }

            else if (Abilities.IsWatchSight(id, fx))
            {

                if (!fitted)
                {
                    b.AddEmptyLine(4);
                    b.AddLine(Loc.T("nightrun.skill.tip_sight_head"));
                }
                if (GunParts.Fx(fx).Snipe)
                {

                    TipLine(b, Loc.T("nightrun.skill.tip_watch_head", cfg.WatchCost));
                    TipNote(b, Loc.T("nightrun.skill.tip_watch_8x"));
                    TipNote(b, Loc.T("nightrun.skill.tip_watch_8x_more", cfg.SnipeStaminaExtra));
                    TipNote(b, Loc.T("nightrun.skill.tip_watch_1x"));
                    TipNote(b, Loc.T("nightrun.skill.tip_watch_1x_more"));
                }
                else TipLine(b, Loc.T("nightrun.skill.tip_watch", cfg.WatchCost));
                TipNote(b, Loc.T("nightrun.skill.tip_watch_hit", cfg.WatchHitPenalty));
                TipNote(b, Loc.T("nightrun.skill.tip_watch_lost"));
            }


            else if (id == Abilities.GripGelId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_gel_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_gel", cfg.GripGelStamina));
                TipNote(b, Loc.T("nightrun.skill.tip_gel_stack"));
            }
            else if (id == Abilities.NightOwlId)
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_gel_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_owl", Battle.RangedSneakMulOf(cfg)));
                TipNote(b, Loc.T("nightrun.skill.tip_owl_how"));
            }
            else if ((Abilities.PassiveOf(id) & SpareMags) != 0)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                int less = Battle.SpareMagSaves(cfg);
                TipLine(b, Loc.T("nightrun.skill.tip_mag", less));
                TipNote(b, Loc.T("nightrun.skill.tip_mag_hit", cfg.SpareMagHitPenalty));
                StackNote(b, false);
            }
            else if (id == Abilities.StockId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_stock", cfg.StockBurstPct));
                StackNote(b, false);
            }
            else if (id == Abilities.GripId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_grip"));
                StackNote(b, false);
            }

            else if ((Abilities.PassiveOf(id) & Passive.PartAim) != 0)
            {
                int t1 = BodyParts.TierNeed(cfg, 1), t2 = BodyParts.TierNeed(cfg, 2), t3 = BodyParts.TierNeed(cfg, 3);
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.part.tip_slot"));
                foreach (BodyPartDef part in BodyParts.All)
                    if (part.Part != BodyPart.None) TipLine(b, BodyPartText(part.Part, cfg));
                TipLine(b, Loc.T("nightrun.part.tip_tiers", t1, t2, t3));
            }
            else if (id == Abilities.BipodId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.TN("nightrun.skill.tip_bipod_range", cfg.BipodRangeBonus, cfg.BipodRangeBonus));
                TipLine(b, Loc.T("nightrun.skill.tip_bipod_close"));
                StackNote(b, false);
            }
            else if (id == Abilities.LaserId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.TN("nightrun.skill.tip_laser_layers", cfg.AimStackMax, cfg.AimStackMax));
                TipNote(b, Loc.T("nightrun.skill.tip_laser_each", Battle.AimHitMulText(cfg, 1), Battle.AimDamageMulText(cfg, 1)));
                TipNote(b, Loc.T("nightrun.skill.tip_laser_stack"));
                TipNote(b, Loc.T("nightrun.tip.stack_no_device"));
            }

            else if (id == Abilities.LaserToyId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_laser_toy_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_laser_toy", cfg.LaserCost, cfg.LaserStamina));
                TipLine(b, Loc.T("nightrun.skill.tip_laser_toy_how", cfg.LaserRange));
                TipNote(b, Loc.T("nightrun.skill.tip_laser_toy_alert", AlertTip(AlertSource.Laser, cfg.LaserAlert)));
            }

            else if (id == Abilities.CasingId || IsLureCasing(item))
            {
                int h = Abilities.HandfulsPerThrow(cfg);
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.casing_head"));
                TipLine(b, ThrowCostText(ItemKind.Casing, cfg));
                TipLine(b, Loc.T("nightrun.tip.junk_who", cfg.CasingHearRadius));
                TipNote(b, Loc.TN("nightrun.tip.casing_uses", h, h));
                TipNote(b, Loc.T("nightrun.tip.casing_alert", AlertTip(AlertSource.Casing, Battle.CasingAlertMin), AlertTip(AlertSource.Casing, Battle.CasingAlertMax)));
            }
            else if (id == Festival.GiftId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.festival_head"));
                TipLine(b, Loc.T("nightrun.battle.cost_ap", cfg.CostOther));
                TipNote(b, Loc.T("nightrun.tip.festival_home"));
            }
            else if (id == "magnifier")
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_magnifier", UtilityDefs.Find(id).CoverSearch));
                StackNote(b, false);
            }
            else if (id == Abilities.FabricId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_fabric"));
                TipNote(b, Loc.T("nightrun.skill.tip_fabric_note"));
                StackNote(b, false);
            }
            else if (id == Abilities.CartelPillboxId)
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_pillbox"));
                TipNote(b, Loc.T("nightrun.skill.tip_pillbox_note"));
                TipLine(b, Loc.T("nightrun.skill.tip_pillbox_dep", Math.Max(1, cfg.PillboxDependMul)));
                StackNote(b, false);
            }
            else if (IsHand(item))
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                HandFx hf = HandFxOf(item, cfg);
                if (!hf.Known) TipLine(b, Loc.T("nightrun.skill.tip_hand_unknown"));
                else if (!hf.Any) TipLine(b, Loc.T("nightrun.skill.tip_hand_none"));
                else
                {

                    if (hf.Hit != 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_hit", Ui.Signed(hf.Hit)));
                    if (hf.PainPct != 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_pain", Ui.Signed(hf.PainPct)));
                    if (hf.GunHit != 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_gunhit", Ui.Signed(hf.GunHit)));
                    if (hf.FocusStep > 0)
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_focus", hf.FocusStep, hf.FocusCrit));
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_focus_keep"));
                    }
                    if (hf.MeleePct > 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_melee", hf.MeleePct));
                    if (hf.Cut > 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_cut", hf.Cut));
                    if (hf.WatchFree)
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_watch"));
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_watch_move"));
                        if (hf.WatchEase > 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_watch_ease", hf.WatchEase));
                    }
                    if (hf.BladeDmg > 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_blade", hf.BladeDmg, hf.BladeBleed));
                    if (hf.ThornDmg > 0) TipLine(b, Loc.T("nightrun.skill.tip_hand_thorn", hf.ThornDmg, hf.ThornBleed));
                    if (hf.ShotDmg > 0)
                    {
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_shot", hf.ShotDmg, hf.ShotBleed));
                        TipLine(b, Loc.T("nightrun.skill.tip_hand_shot_range", cfg.HandShotRange));
                    }
                }
                if (MyArm.LevelLine(item) != null) TipLine(b, MyArm.LevelLine(item));
                if (MyArm.ProgressLine(item) != null) TipLine(b, MyArm.ProgressLine(item));
                StackNote(b, false);
                if (!item.IsTag(MyArm.Tag)) TipNote(b, Loc.T("nightrun.skill.tip_hand_source", Loc.T("nightrun.site.cartel_stash_name")));
                b.AddEmptyLine(24);
            }
            else if (id == Abilities.ToolboxId && Abilities.IsUtility(id))
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_toolbox"));
                TipNote(b, Loc.T("nightrun.skill.tip_toolbox_free"));
                TipNote(b, Loc.T("nightrun.skill.tip_utility_locked"));
            }
            else if (id == Abilities.RatTrapId && Abilities.IsUtility(id))
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.skill.tip_utility_head"));
                TipLine(b, Loc.T("nightrun.skill.tip_trap_set", cfg.TrapCost));
                TipNote(b, Loc.T("nightrun.skill.tip_trap_rat"));
                TipLine(b, Loc.T("nightrun.skill.tip_trap_take", cfg.TrapTakeCost));
                TipNote(b, Loc.T("nightrun.skill.tip_trap_leave"));
                TipNote(b, Loc.T("nightrun.skill.tip_utility_locked"));
            }
            else if (id == OreUse.OreId)
            {

                b.AddEmptyLine(4);
                TipLine(b, Loc.T("nightrun.tip.ore_hone", cfg.HoneDamagePct));
            }
            else if (IsArmorTipItem(item))
            {

                b.AddEmptyLine(4);
                ArmorTip(b, item, cfg);
                LiningRepair.Tip(b, item);
                IngotRepair.Tip(b, item);
                OreUse.ArmorTip(b, item);
            }
            else if (id == Rules.Repute.HeadscarfId)
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.headscarf_head"));
                TipNote(b, Loc.T("nightrun.tip.headscarf_wear", cfg.HeadscarfWitnessDur));
                TipNote(b, Loc.T("nightrun.tip.headscarf_hit", cfg.HeadscarfHitDur));
                TipNote(b, Loc.T("nightrun.tip.armor_guard_nofix"));
                TipLine(b, Loc.T("nightrun.rep.headscarf_effect"), true);
                TipLine(b, Loc.T("nightrun.tip.armor_dur", ArmorNow(item, cfg), ArmorMax(item, cfg)), true);
                LiningRepair.Tip(b, item);
            }
            else if (id == MenluItem.Id)
            {
                MenluItem.Tip(b, item);
            }
            else if (id == SantaHatState.ItemId)
            {
                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.santa_hat_head"));
                TipNote(b, Loc.T("nightrun.tip.santa_hat_effect"));
            }
            else if (id == Guarantee.Id)
            {
                Guarantee.Tip(b, item);
            }
            else if (Array.IndexOf(Rules.Rubble.Tools, id) >= 0)
            {

                b.AddEmptyLine(4);
                b.AddLine(Loc.T("nightrun.tip.plasma_head"));
                TipLine(b, Loc.T("nightrun.tip.plasma_break", Rules.Rubble.BreakChance(id, cfg)));
                TipNote(b, Loc.T("nightrun.tip.rubble_place"));
            }
        }





        public static string DevTooltipText(GameItem item) { return DevTooltipText(item, false); }
    }
}
