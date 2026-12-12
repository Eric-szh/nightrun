using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {



        private static string KindName(Unit u)
        {
            return u.Def == EnemyDefs.Rat ? Loc.T("nightrun.battle.unit_rat") : u.Def == EnemyDefs.MeatRat ? Loc.T("nightrun.battle.unit_rat_meat")
                 : u.Def.Carrier ? Loc.T("nightrun.battle.unit_carrier")
                 : u.Waylays ? Loc.T("nightrun.battle.unit_thug")
                 : u.Def.IsThief ? Loc.T("nightrun.battle.unit_thief")
                 : u.Def == EnemyDefs.Scavenger ? Loc.T("nightrun.battle.unit_scav") : u.Def == EnemyDefs.ScavRaider ? Loc.T("nightrun.battle.unit_scav_raider")
                 : u.LedgerBoss ? Loc.T("nightrun.cartel.unit_ledger_boss")
                 : u.Def.IsCartel ? Loc.T("nightrun.cartel.unit_cartel")
                 : Loc.T("nightrun.battle.unit_enemy");
        }


        internal static string ScoutName(Unit u)
        {
            string w = u.Def.Carrier ? null : WeaponOf(u);
            return string.IsNullOrEmpty(w) ? KindName(u) : Loc.T("nightrun.scout.who", KindName(u), w);
        }


        private static string KindDesc(Unit u)
        {
            return u.Def == EnemyDefs.MeatRat ? Loc.T("nightrun.battle.desc_rat_meat")
                 : u.Def == EnemyDefs.ScavRaider ? Loc.T("nightrun.battle.desc_scav_raider")
                 : u.Def.Carrier ? Loc.T("nightrun.battle.desc_carrier") : null;
        }


        private static bool IsRat(Unit u) { return u.Def.Family == EnemyFamily.Rat; }


        private static bool IsScav(Unit u) { return u.Def.Family == EnemyFamily.Scav; }


        internal const string MeatRatKey = "nr_rat_meat";


        internal const string ScavDualKey = "nr_scav_dual";


        private static float BodyFrac(Unit u)
        {
            if (!IsRat(u)) return 1.02f;
            return (u.Def == EnemyDefs.MeatRat && Art.Get(MeatRatKey) != null ? 0.42f * NativeScale(MeatRatKey) : 0.42f) * GrowScale(u);
        }


        internal static float GrowScale(Unit u) { return 1f + GrowStep * Mathf.Max(0, u.Grown); }
        internal const float GrowStep = 0.10f;


        private static string VanillaGunName(string id)
        {
            switch (id)
            {
                case "printed_gun": return Loc.T("nightrun.battle.weapon_liberator");
                case "handmade_pistol": return Loc.T("nightrun.battle.weapon_nestfire");
                case "heavy_handmade_pistol": return Loc.T("nightrun.battle.weapon_ironcraft");
                case "glock_receiver": return Loc.T("nightrun.battle.weapon_sentinel");
                case "smg": return Loc.T("nightrun.battle.weapon_peacemaker");
                case "shotgun": return Loc.T("nightrun.battle.weapon_rampart");
                case "revolver": return Loc.T("nightrun.battle.weapon_lancewell");
            }
            return null;
        }


        internal static string DevVanillaGunName(string id) { return VanillaGunName(id); }


        private static string WeaponOf(Unit u)
        {
            if (u.Gun != null && u.Gun.Weapon != null)
            {
                string id = u.Gun.Weapon.Id;
                string foreign = GameBridge.ForeignGunName(id);
                if (foreign != null) return foreign;
                return VanillaGunName(id) ?? Loc.T("nightrun.battle.weapon_pistol");
            }
            if (u.Def.Carrier) return CrateName(u.CarriedCrate);
            return u.Def == EnemyDefs.Thief ? Loc.T("nightrun.battle.weapon_pipe") : u.Def == EnemyDefs.KnifeThief ? Loc.T("nightrun.battle.weapon_cleaver") : null;
        }


        private static bool Armed(Unit u)
        {
            return u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.IsGun;
        }


        private static string Name(int unitId)
        {
            Unit u = _b.Find(unitId);
            if (u == null) return Loc.T("nightrun.log.unit_unknown");
            if (u == _b.Player) return Loc.T("nightrun.log.you");
            return u.LedgerBoss ? KindName(u) : Loc.T("nightrun.log.unit_label", KindName(u), u.Id);
        }


        private static string ArmorHitLine(BattleEvent e)
        {
            Unit u = _b.Find(e.UnitId);
            if (u != null && u == _b.Player)
                return e.TargetId > 0 ? Loc.T("nightrun.log.armor_hit_you", e.Amount, e.TargetId) : Loc.T("nightrun.log.armor_hit_out_you", e.Amount);
            return e.TargetId > 0 ? Loc.T("nightrun.log.armor_hit", Name(e.UnitId), e.Amount, e.TargetId) : Loc.T("nightrun.log.armor_hit_out", Name(e.UnitId), e.Amount);
        }

        private static string TempSoakLine(BattleEvent e)
        {
            Unit u = _b.Find(e.UnitId);
            if (u != null && u == _b.Player)
                return e.TargetId > 0 ? Loc.T("nightrun.log.temp_hit_you", e.Amount, e.TargetId) : Loc.T("nightrun.log.temp_hit_out_you", e.Amount);
            return e.TargetId > 0 ? Loc.T("nightrun.log.temp_hit", Name(e.UnitId), e.Amount, e.TargetId) : Loc.T("nightrun.log.temp_hit_out", Name(e.UnitId), e.Amount);
        }


        private static string DamagedLine(BattleEvent e)
        {
            int blocked = BlockedForUs(e);
            if (e.Amount > 0)
                return blocked > 0 ? Loc.T("nightrun.log.damaged_blocked", Name(e.UnitId), e.Amount, blocked) : Loc.T("nightrun.log.damaged", Name(e.UnitId), e.Amount);
            return blocked > 0 ? Loc.T("nightrun.log.unhurt_blocked", Name(e.UnitId), blocked) : Loc.T("nightrun.log.unhurt", Name(e.UnitId));
        }

        private static int BlockedForUs(BattleEvent e)
        {
            Unit u = _b.Find(e.UnitId);
            return u != null && u.IsAlly ? e.TargetId : 0;
        }


        private static string Obj(int unitId)
        {
            Unit u = _b.Find(unitId);
            return u != null && u == _b.Player ? Loc.T("nightrun.log.you_obj") : Name(unitId);
        }



        private const int RoomUnit = 0;

        private static bool IsYou(int unitId)
        {
            Unit u = _b.Find(unitId);
            return u != null && u == _b.Player;
        }





        private static string AlertLogLine(BattleEvent e)
        {
            if (e.Type == EventType.AlertRose && e.TargetId == AlertSource.Idle) return Loc.T("nightrun.log.alert_idle", e.From.X, _b.Cfg.AlertBarMax);
            if (e.Amount <= 0) return null;
            int max = _b.Cfg.AlertBarMax, now = e.From.X;
            if (e.Type == EventType.AlertFell)
            {
                string fell = Loc.T("nightrun.log.alert_fell", e.Amount, now, max);
                return _b.AlertLeftSuspect(now + e.Amount, now) ? Loc.T("nightrun.run.join2", fell, Loc.T("nightrun.log.alert_to_calm")) : fell;
            }

            if (e.TargetId == AlertSource.Missing || e.TargetId == AlertSource.Junk || e.TargetId == AlertSource.Laser || e.TargetId == AlertSource.Casing) return null;
            string s = e.TargetId == AlertSource.Crowbar ? Loc.T("nightrun.log.alert_rose_crowbar", e.Amount, now, max)
                     : e.TargetId == AlertSource.Switch ? Loc.T("nightrun.cartel.log_alert_rose_switch", e.Amount, now, max)
                     : e.TargetId == AlertSource.Smoke ? Loc.T("nightrun.log.smoke_seen", Name(e.UnitId), e.Amount, now, max)
                     : e.TargetId == AlertSource.Miss ? Loc.T("nightrun.log.alert_rose_miss", e.Amount, now, max)
                     : e.TargetId == AlertSource.Mate ? Loc.T("nightrun.log.alert_rose_mate", e.Amount, now, max)
                     : e.TargetId == AlertSource.Clock ?Loc.T("nightrun.log.alert_rose_clock", e.Amount, now, max)
                     : e.UnitId != RoomUnit && _b.Find(e.UnitId) != null ? Loc.T("nightrun.log.alert_rose_stop", Name(e.UnitId), e.Amount, now, max)
                     : Loc.T("nightrun.log.alert_rose_pass", e.Amount, now, max);
            return _b.AlertEnteredSuspect(now - e.Amount, now) ? Loc.T("nightrun.run.join2", s, Loc.T("nightrun.log.alert_to_suspect")) : s;
        }

        private static string Describe(BattleEvent e)
        {
            switch (e.Type)
            {

                case EventType.RoundStart: return Loc.T("nightrun.log.round_start", e.Amount);
                case EventType.MeleeHit: return Loc.T("nightrun.log.melee_hit", Obj(e.TargetId));
                case EventType.MeleeMiss: return Loc.T("nightrun.log.melee_miss", Obj(e.TargetId));
                case EventType.ZapHit: return Loc.T("nightrun.log.zap_hit", Obj(e.TargetId));
                case EventType.ZapMiss: return Loc.T("nightrun.log.zap_miss", Obj(e.TargetId));
                case EventType.StunShrugged: return IsYou(e.UnitId) ? Loc.T("nightrun.log.stun_shrugged_you") : Loc.T("nightrun.log.stun_shrugged", Name(e.UnitId));
                case EventType.ShotHit: return Loc.T("nightrun.log.shot_hit", Obj(e.TargetId));
                case EventType.ShotMiss: return Loc.T("nightrun.log.shot_miss", Obj(e.TargetId));
                case EventType.Jammed: return e.Amount > 0 ? Loc.TN("nightrun.log.jammed_eject", e.Amount, e.Amount) : Loc.T("nightrun.log.jammed");
                case EventType.Misfire: return Loc.T("nightrun.log.misfire");
                case EventType.EnemyMisfire: return Loc.T("nightrun.log.enemy_misfire", Name(e.UnitId));
                case EventType.JamCleared: return Loc.T("nightrun.log.jam_cleared");
                case EventType.Bolted: return Loc.T("nightrun.log.bolted");
                case EventType.FreeStep: return Loc.T("nightrun.part.log_free_step", e.Amount);
                case EventType.Wounded: return Loc.T("nightrun.part.log_wounded", Name(e.TargetId), Loc.T(BodyParts.Of((BodyPart)e.From.X).NameKey), e.Amount);
                case EventType.BandDone: return Loc.TN("nightrun.log.band", e.Amount, e.Amount);
                case EventType.Reloaded: return e.TargetId == Battle.ReloadedCell ? Loc.T("nightrun.log.reloaded_cell") : e.TargetId == (int)AmmoKind.Standard ? Loc.T("nightrun.log.reloaded") : Loc.T("nightrun.log.reloaded_kind", AmmoKeys.Name((AmmoKind)e.TargetId));

                case EventType.Aimed when e.Amount >= 2: return Loc.T("nightrun.skill.log_aim_layer", e.Amount, Battle.AimHitMulText(_b.Cfg, 1), Battle.AimDamageMulText(_b.Cfg, 1));
                case EventType.Aimed:
                {
                    WeaponSpec aw = _b.WeaponInHand(_b.MyAimedHand);
                    string ah = _b.AimHitTextOf(aw, 1), ad = _b.AimDamageTextOf(aw, 1);
                    return aw != null && !aw.IsGun ? Loc.T("nightrun.log.aimed_melee", ah, ad) : Loc.T("nightrun.log.aimed", ah, ad);
                }
                case EventType.AimLost: return Loc.T("nightrun.log.aim_lost");
                case EventType.Damaged: return DamagedLine(e);
                case EventType.BleedStart: return Loc.T("nightrun.log.bleed_start", Name(e.UnitId));
                case EventType.BleedTick: return Loc.T("nightrun.log.bleed_tick", Name(e.UnitId), e.Amount);
                case EventType.BleedStopped: return Loc.T("nightrun.log.bleed_stopped");
                case EventType.Gnawed: return null;
                case EventType.Devoured: return Loc.T("nightrun.log.devoured", Name(e.UnitId));
                case EventType.RatsRouted: return Loc.T("nightrun.log.rats_routed");

                case EventType.Stole: return Loc.T("nightrun.card.log_stole", Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount));
                case EventType.Escaped:
                {
                    string door = _b.HasExit && e.To == _b.Exit ? "_exit" : "";
                    return e.Amount >= 0 ? Loc.T("nightrun.card.log_escaped_with" + door, Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount)) : Loc.T("nightrun.card.log_escaped" + door, Name(e.UnitId));
                }
                case EventType.Pushed: return e.Amount == 0 ? Loc.T("nightrun.card.log_pushed", Name(e.UnitId)) : Loc.T("nightrun.card.log_pushed_blocked", Name(e.UnitId));
                case EventType.Hobbled: return Loc.T("nightrun.card.log_hobbled", Name(e.UnitId), e.Amount);
                case EventType.WindUpBroken:
                {

                    string card = CardName((CardKind)e.Amount);
                    return e.TargetId == 1 ? Loc.T("nightrun.card.log_windup_void", Name(e.UnitId), card) : Loc.T("nightrun.card.log_windup_broken", Name(e.UnitId), card);
                }
                case EventType.Junk: return e.Amount == 1 ? Loc.T("nightrun.card.log_junk", Name(e.UnitId)) : Loc.T("nightrun.card.log_junk_void", Name(e.UnitId));
                case EventType.Rallied: return Loc.T("nightrun.card.log_rallied", Name(e.UnitId));
                case EventType.FleeShuffled: return Loc.T("nightrun.card.log_flee_shuffled", Name(e.UnitId));
                case EventType.Shielded: return Loc.T("nightrun.log.shielded", Name(e.TargetId));
                case EventType.Healed: return Loc.T("nightrun.log.healed", e.Amount);
                case EventType.Stunned: return IsYou(e.UnitId) ? Loc.T("nightrun.log.stunned_you") : Loc.T("nightrun.log.stunned", Name(e.UnitId));
                case EventType.PainSkip: return IsYou(e.UnitId) ? Loc.T("nightrun.log.pain_skip") : Loc.T("nightrun.log.pain_skip_other", Name(e.UnitId));
                case EventType.LightInjury: return Loc.T("nightrun.log.light_injury");
                case EventType.HeavyInjury: return Loc.T("nightrun.log.heavy_injury");
                case EventType.Revived: return Loc.T("nightrun.log.revived");
                case EventType.LuckSaved: return RunSession.MechText("mech_scav_luck_saved");

                case EventType.ItemUsed:

                    return e.Amount == (int)ItemKind.Caffeine ? (e.TargetId > 0 ? Loc.T("nightrun.log.caffeine_used", e.TargetId * _b.Cfg.CaffeineAp, _b.Cfg.CaffeineHitPenalty)
                                : e.TargetId < 0 ? Loc.T("nightrun.log.caffeine_clean", -e.TargetId * _b.Cfg.CaffeineAp) : Loc.T("nightrun.log.caffeine_void"))
                         : e.Amount == (int)ItemKind.ZeroChew ? Loc.TN("nightrun.log.zerochew_used", _b.Cfg.ZeroChewRooms, _b.Cfg.ZeroChewRooms)
                         : Loc.T("nightrun.log.item_used", ItemKinds.Name((ItemKind)e.Amount));

                case EventType.Ate: return Loc.T("nightrun.log.ate", e.Amount);
                case EventType.Drank:
                    {
                        string grade = _drinkName != "" ? _drinkName : Provisions.GradeName((WaterGrade)e.From.X);
                        if (e.TargetId > 0)
                            return e.From.Y > 0 ? Loc.T("nightrun.log.drank_hurt", grade, e.Amount, e.TargetId, e.From.Y) : Loc.T("nightrun.log.drank", grade, e.Amount, e.TargetId);
                        return e.From.Y > 0 ? Loc.T("nightrun.log.drank_nothing_hurt", grade, e.Amount, e.From.Y) : Loc.T("nightrun.log.drank_nothing", grade, e.Amount);
                    }
                case EventType.FellSick: return Loc.T("nightrun.log.fell_sick", _b.Cfg.SickHitPenalty);


                case EventType.Dosed:
                    {
                        ItemKind k = (ItemKind)e.Amount;
                        string verb = Drugs.VerbKey(k), name = DoseName(e.Amount);
                        string what = k == ItemKind.Liquid ? Loc.T("nightrun.log.dose_drink_ml", name, e.From.X)
                                    : verb == "drink" ? Loc.T("nightrun.log.dose_drink", name)
                                    : verb == "take" ? Loc.T("nightrun.log.dose_take", name)
                                    : verb == "inject" ? Loc.T("nightrun.log.dose_inject", name)
                                    : Loc.T("nightrun.log.dose_use", name);
                        string result = e.From.Y == 2 ? Loc.T("nightrun.log.dose_low_purity") : e.From.Y == 1 ? Loc.T("nightrun.log.dose_pain_zero")
                                      : e.TargetId > 0 ? Loc.T("nightrun.log.dose_pain_down", e.TargetId) : Loc.T("nightrun.log.dose_pain_same");
                        return Loc.T("nightrun.log.dosed", what, result);
                    }
                case EventType.Tipsy: return Loc.T("nightrun.log.tipsy", e.TargetId);
                case EventType.PainLocked: return e.Amount > 0 ? Loc.TN("nightrun.log.pain_locked_rounds", e.Amount, e.Amount) : Loc.T("nightrun.log.pain_locked_room");

                case EventType.Dazed: return Loc.T("nightrun.log.dazed_layers", e.TargetId);
                case EventType.Caffeinated: return Loc.T("nightrun.log.caffeinated", e.Amount, _b.Cfg.CaffeineHitPenalty);
                case EventType.Hasted: return Loc.T("nightrun.log.hasted", e.TargetId, e.Amount);
                case EventType.Numbed: return Loc.T("nightrun.log.numbed", e.Amount, e.TargetId);
                case EventType.Holding: return Loc.T("nightrun.log.holding", e.Amount);
                case EventType.HeldOn: return Loc.T("nightrun.log.held_on");
                case EventType.OverSafe: return Loc.T("nightrun.log.over_safe_mild", e.Amount);
                case EventType.Nourished: return Loc.T("nightrun.log.nourished", e.Amount);
                case EventType.Overdosed: return Loc.T("nightrun.log.overdosed");
                case EventType.Poisoned: return Loc.T("nightrun.log.poisoned", _b.Cfg.PoisonHpPerRoom);

                case EventType.MissingFound: return Loc.T("nightrun.log.missing_found", Name(e.UnitId), Name(e.TargetId), e.Amount, e.From.X, _b.Cfg.AlertBarMax);

                case EventType.Lured:
                    if (e.TargetId == 1) return e.UnitId != RoomUnit ? Loc.T("nightrun.log.laser_lured", Name(e.UnitId)) : Loc.T("nightrun.log.laser_none");
                    if (e.TargetId == 2) return e.UnitId != RoomUnit ? Loc.T("nightrun.log.casing_lured", Name(e.UnitId)) : Loc.T("nightrun.log.casing_thrown");
                    return e.UnitId != RoomUnit ? Loc.T("nightrun.log.junk_lured", JunkThrownName(), Name(e.UnitId)) : Loc.T("nightrun.log.junk_thrown", JunkThrownName());
                case EventType.AlertGraceOver: return Loc.T("nightrun.log.alert_grace_over", e.Amount);
                case EventType.SmokeSeen: return null;
                case EventType.Thrown:
                    {

                        ThrowLook l = LookOf((ItemKind)e.Amount);
                        return l == null ? Loc.T("nightrun.log.thrown_flash") : l.Log == null ? null : l.Log();
                    }

                case EventType.Flashed:
                    if (e.Amount > 1) return IsYou(e.UnitId) ? Loc.T("nightrun.log.flashed_you_turns", e.Amount) : Loc.T("nightrun.log.flashed_turns", Name(e.UnitId), e.Amount);
                    return IsYou(e.UnitId) ? Loc.T("nightrun.log.flashed_you") : Loc.T("nightrun.log.flashed", Name(e.UnitId));
                case EventType.SmokeGone: return Loc.T("nightrun.log.smoke_gone");

                case EventType.GrenadeBlast:
                    if (IsYou(e.UnitId)) return e.Amount > 0 ? Loc.T("nightrun.log.grenade_you", e.Amount) : Loc.T("nightrun.log.grenade_you_none");
                    return Loc.T("nightrun.log.grenade_enemy", Name(e.UnitId));
                case EventType.GrenadeDodged: return Loc.T("nightrun.log.grenade_dodged", Name(e.UnitId));
                case EventType.UnderLoaded: return Loc.T("nightrun.log.under_loaded");
                case EventType.UnitDown:
                    {
                        Unit d = _b.Find(e.UnitId);
                        return d != null && (!d.Pest || d.Eaten) ? null : Loc.T("nightrun.log.unit_down", Name(e.UnitId));
                    }
                case EventType.PlayerDown: return Loc.T("nightrun.log.player_down");
                case EventType.Searched: return Loc.T(IsRemains(e.TargetId) ? "nightrun.remains.log_searched" : "nightrun.log.searched");
                case EventType.EnemyHit: return AllyHit(e) ? Loc.T("nightrun.log.ally_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_hit", Name(e.UnitId), Obj(e.TargetId));
                case EventType.EnemyMiss: return Loc.T("nightrun.log.enemy_miss", Name(e.UnitId));
                case EventType.Cleared: return Loc.T("nightrun.log.cleared");

                case EventType.BossCleared:
                    return _b.Difficulty == RunDifficulty.Normal ? Loc.T("nightrun.log.boss_cleared")
                        : Loc.T("nightrun.run.join2", Loc.T("nightrun.log.boss_cleared"), Loc.T(_b.Difficulty == RunDifficulty.Master ? "nightrun.log.boss_cleared_master" : "nightrun.log.boss_cleared_expert"));
                case EventType.HardCardFx: return HardCardLog(e);

                case EventType.BossPrize: return Loc.T("nightrun.log.boss_prize", ModItems.NameOf(_b.BossPrizeId) ?? GameBridge.VanillaItemName(_b.BossPrizeId) ?? "");

                case EventType.ArmorFixed: return Loc.T("nightrun.log.armor_fixed");

                case EventType.Runaway: return Loc.TN("nightrun.log.runaway", e.Amount, ModItems.NameOf(Abilities.DivvyPistolId), e.Amount);

                case EventType.Waylaid: return Loc.T("nightrun.log.waylaid", Name(e.UnitId));
                case EventType.Waylay: return Loc.T("nightrun.log.waylay", Name(e.TargetId));
                case EventType.CarrierLeft: return Loc.T("nightrun.log.carrier_left", Name(e.UnitId));
                case EventType.ObjectiveDone: return Loc.T("nightrun.log.objective_done");
                case EventType.Left: return Loc.T("nightrun.log.left");
                case EventType.HoleWarn: return Loc.T("nightrun.log.hole_warn");
                case EventType.Emerged: return Loc.T("nightrun.log.emerged", Name(e.UnitId));
                case EventType.HoleBlocked: return e.From == _b.Player.Pos ? Loc.T("nightrun.log.hole_blocked_you") : e.TargetId > 0 ? Loc.T("nightrun.log.hole_blocked_bit", Name(e.TargetId)) : Loc.T("nightrun.log.hole_blocked");
                case EventType.DoorOpened: return Loc.T("nightrun.log.door_opened");

                case EventType.Unlocked: return ShutterEvent(e) ? CartelDescribe(e) : e.Amount == 1 ? Loc.T("nightrun.log.unlocked_crowbar") : Loc.T("nightrun.log.unlocked");
                case EventType.UnlockFailed: return ShutterEvent(e) ? CartelDescribe(e) : Loc.T("nightrun.log.unlock_failed");
                case EventType.Challenged: return Loc.TN("nightrun.log.challenged", e.Amount, Name(e.UnitId), e.Amount);
                case EventType.TurnedHostile: return Loc.T("nightrun.log.turned_hostile", Name(e.UnitId));
                case EventType.CaughtStealing: return Loc.T("nightrun.log.caught_stealing", Name(e.UnitId));
                case EventType.CalmedDown: return Loc.T("nightrun.log.calmed_down", Name(e.UnitId));
                case EventType.Gave: return Loc.T("nightrun.log.gave", Obj(e.TargetId));
                case EventType.Pacified: return Loc.T("nightrun.log.pacified", Name(e.UnitId));
                case EventType.SneakAttack: return e.Amount == 1 ? Loc.T("nightrun.skill.log_sneak_ranged") : Loc.T("nightrun.log.sneak_attack");

                case EventType.Critical: return Loc.T("nightrun.log.critical", (_b.Cfg.CritDamagePct / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                case EventType.DownBleeding: return Loc.TN("nightrun.log.down_bleeding", e.Amount, Name(e.UnitId), e.Amount);

                case EventType.KnockedOut: return Loc.T("nightrun.log.knocked_out", Name(e.UnitId)) + RepLogTail(e);
                case EventType.BledOut: return Loc.T("nightrun.log.bled_out", Name(e.UnitId)) + RepLogTail(e);
                case EventType.Rescued: return Loc.T("nightrun.log.rescued", Obj(e.TargetId)) + RepLogTail(e);
                case EventType.Fled: return Loc.T("nightrun.log.fled", Name(e.UnitId)) + RepLogTail(e);
                case EventType.Surrendered: return Loc.T("nightrun.log.surrendered", Name(e.UnitId)) + RepLogTail(e);

                case EventType.ArmorWorn: return e.Amount > 0 ? Loc.T("nightrun.log.armor_layer_broken", e.Amount) : Loc.T("nightrun.log.armor_broken");
                case EventType.MaskBroken: return Loc.T("nightrun.rep.log_scarf_broken");
                case EventType.ArmorHit: return ArmorHitLine(e);
                case EventType.TempSoak: return TempSoakLine(e);

                case EventType.EnemyShotHit: return AllyHit(e) ? Loc.T("nightrun.log.ally_shot_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_shot_hit", Name(e.UnitId), Obj(e.TargetId));

                case EventType.EnemyShotMiss: return e.TargetId != _b.Player.Id && _b.Find(e.TargetId) != null ? Loc.T("nightrun.log.enemy_shot_miss_on", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_shot_miss", Name(e.UnitId));

                case EventType.StrayHit: return e.UnitId == _b.Player.Id ? Loc.T("nightrun.log.stray_hit_yours", Obj(e.TargetId)) : AllyHit(e) ? Loc.T("nightrun.log.ally_stray_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.stray_hit", Name(e.UnitId), Obj(e.TargetId));
                case EventType.EnemyShotVoid: return Loc.T("nightrun.log.enemy_shot_void", Name(e.UnitId));
                case EventType.Shouted: return Loc.T("nightrun.log.shouted", Name(e.UnitId));
                case EventType.Warned: return Loc.T("nightrun.log.warned", Name(e.UnitId));

                case EventType.AlertSpotted: return Loc.T("nightrun.log.alert_spotted", Name(e.UnitId), e.Amount, _b.Cfg.AlertBarMax);
                case EventType.InvestigateStart: return e.TargetId == 0 ? Loc.T("nightrun.log.investigate", Name(e.UnitId)) : null;

                case EventType.AlertRose: case EventType.AlertFell: return AlertLogLine(e);
                case EventType.InvestigateEnd: return null;
                case EventType.HeardNoise:
                    return e.Amount == NoiseKind.Shout ? Loc.T("nightrun.log.heard_shout", Name(e.UnitId))
                         : e.Amount == NoiseKind.Warn ? Loc.T("nightrun.log.heard_warn", Name(e.UnitId))
                         : e.Amount == NoiseKind.Crowbar ? Loc.T("nightrun.log.heard_crowbar", Name(e.UnitId))
                         : e.Amount == NoiseKind.Flash ? Loc.T("nightrun.log.saw_flash", Name(e.UnitId))
                         : e.Amount == NoiseKind.Bang ? Loc.T("nightrun.log.heard_bang", Name(e.UnitId))
                         : e.Amount == NoiseKind.Thud ? Loc.T("nightrun.skill.log_heard_thud", Name(e.UnitId))
                         : Loc.T("nightrun.log.heard_shot", Name(e.UnitId));

                case EventType.Witnessed: return e.Amount == 2 ? Loc.T("nightrun.log.witnessed_turned", Name(e.UnitId)) : e.Amount == 1 ?Loc.T("nightrun.log.witnessed_you", Name(e.UnitId)) : Loc.T("nightrun.log.witnessed", Name(e.UnitId), Obj(e.TargetId));
                case EventType.EnemyJammed: return e.Amount > 0 ? Loc.TN("nightrun.log.enemy_jammed_eject", e.Amount, Name(e.UnitId), e.Amount) : Loc.T("nightrun.log.enemy_jammed", Name(e.UnitId));
                case EventType.EnemyJamCleared: return Loc.T("nightrun.log.enemy_jam_cleared", Name(e.UnitId));
                case EventType.EnemyReloaded: return Loc.T("nightrun.log.enemy_reloaded", Name(e.UnitId));

                case EventType.AlarmRun: return Loc.T("nightrun.log.alarm_run", Name(e.UnitId));
                case EventType.AlarmRung: return Loc.T("nightrun.log.alarm_rung", Name(e.UnitId));
                case EventType.AlarmCut: return Loc.T("nightrun.log.alarm_cut");
                case EventType.AlarmCutSeen: return Loc.T("nightrun.log.alarm_cut_seen", Name(e.UnitId));
                case EventType.Reinforced: return Loc.T("nightrun.log.reinforced", Name(e.UnitId));
                case EventType.SiteAlerted: return e.TargetId == 3 ? Loc.T("nightrun.log.ambush_wary") : e.TargetId == 2 ? Loc.T("nightrun.log.lookout_wary") : e.TargetId == 1 ? Loc.T("nightrun.log.tonight_wary") : Loc.T("nightrun.log.site_alerted");
                case EventType.EnemyFirst: return Loc.T("nightrun.log.enemy_first", Name(e.UnitId));

                case EventType.CartelWatching: return Loc.T("nightrun.cartel.log_watching", Name(e.UnitId));

                case EventType.Returned: return Loc.T("nightrun.log.returned", Name(e.UnitId));
                case EventType.Bartered: return _barterGot == null ? Loc.T("nightrun.log.bartered_lost", Name(e.TargetId))
                        : BarterHeld ? Loc.T("nightrun.log.bartered_held", Name(e.TargetId), _barterGot)
                        : Loc.T("nightrun.log.bartered", Name(e.TargetId), _barterGot);
                default: return CartelDescribe(e) ?? SkillDescribe(e);
            }
        }





        private static readonly string TipBlue = "#" + ((int)RenderHandler.ColorPalette.LightBlue).ToString("x6");
        private static readonly string TipGray = "#" + ((int)RenderHandler.ColorPalette.Gray).ToString("x6");
        private const int TipSmall = 12;


        private static string Lb(string label) { return "<color=" + TipBlue + ">" + label + "</color>"; }


        private static string TipNote(string text) { return Loc.T("nightrun.battle.tip_note", TipSmall, TipGray, text) + "\n"; }


        internal static string WithHelp(string info, List<string> help)
        {
            info = (info ?? "").TrimEnd('\n');
            if (help == null || help.Count == 0) return info;
            return info + "\n<size=6> </size>\n<size=" + TipSmall + "><color=" + TipGray + ">" + string.Join("\n", help.ToArray()) + "</color></size>";
        }






        private static string EnemyShotLine(Unit u)
        {
            if (!Armed(u)) return "";
            ShotPreview v = _b.PreviewEnemyShot(u);



            int where = v.Peek ? 2 : v.From == u.Pos ? 0 : 1;
            if (!v.Visible)
                return (where == 2 ? Loc.T("nightrun.battle.es_blocked_peek") : where == 1 ? Loc.T("nightrun.battle.es_blocked_frame") : Loc.T("nightrun.battle.es_blocked"))
                    + "\n" + TipNote(Loc.T("nightrun.battle.es_at_your_pos"));

            if (v.Grenade)
            {
                if (v.Chance <= 0) return Loc.T("nightrun.battle.es_grenade_miss");
                DamageCalc edge = _b.GrenadeBlastRaw(false);
                string lob = (where == 2 ? Loc.T("nightrun.battle.es_grenade_peek") : where == 1 ? Loc.T("nightrun.battle.es_grenade_frame") : Loc.T("nightrun.battle.es_grenade"))
                    + "\n" + TipNote(Loc.T("nightrun.battle.es_grenade_blast", _b.ArmorCut(edge, _b.Player), _b.GrenadeRadius(v.GrenadeKind) * 2 + 1));
                return lob + ArmorRow(u, v);
            }

            string head = v.Guns >= 2
                ? (where == 2 ? Loc.T("nightrun.battle.es_volley_peek", v.Chance, v.Damage, v.Shots) : where == 1 ? Loc.T("nightrun.battle.es_volley_frame", v.Chance, v.Damage, v.Shots) : Loc.T("nightrun.battle.es_volley", v.Chance, v.Damage, v.Shots))
                : v.Shots > 1
                ? (where == 2 ? Loc.T("nightrun.battle.es_hit_shots_peek", v.Chance, v.Damage, v.Shots) : where == 1 ? Loc.T("nightrun.battle.es_hit_shots_frame", v.Chance, v.Damage, v.Shots) : Loc.T("nightrun.battle.es_hit_shots", v.Chance, v.Damage, v.Shots))
                : (where == 2 ? Loc.T("nightrun.battle.es_hit_peek", v.Chance, v.Damage) : where == 1 ? Loc.T("nightrun.battle.es_hit_frame", v.Chance, v.Damage) : Loc.T("nightrun.battle.es_hit", v.Chance, v.Damage));

            bool pellets = v.Fan != null;
            string s = head + "\n";
            if (!pellets) s += TipNote(Loc.T("nightrun.battle.es_calc", v.Base)
                    + (v.RangePenalty > 0 ? Loc.T("nightrun.battle.hit_range", v.Distance, v.RangePenalty) : "")
                    + (v.RangePenalty < 0 ? Loc.T("nightrun.battle.hit_range_close", v.Distance, -v.RangePenalty) : "")
                    + (v.CoverPenalty > 0 ? (v.CornerCover ? Loc.T("nightrun.battle.hit_corner", v.CoverPenalty) : Loc.T("nightrun.battle.es_your_cover", v.CoverPenalty)) : "")
                    + (v.PainPenalty > 0 ? Loc.T("nightrun.battle.their_pain", v.PainPenalty) : "")
                    + (v.WoundPenalty > 0 ? Loc.T("nightrun.part.their_wound", v.WoundPenalty) : "")
                    + (v.DazzlePenalty > 0 ? Loc.T("nightrun.skill.their_dazzle", v.DazzlePenalty) : "")
                    + FiercePart()
                    + LuckPart(v.Luck));
            s += HitLimitRows(_b.EnemyArmorCap(u), _b.ArmorFloorNow(_b.Player));
            if (v.BlockPct > 0 && v.BlockerId >= 0) s += TipNote(BlockRow(v));
            s += ArmorRow(u, v);
            if (v.CritPermille > 0) s += TipNote(CritLine(v.CritPermille, v.CritStyle, v.CritComposure));
            return s;
        }


        private static string ArmorNote(int blocked, int tear)
        {
            return blocked <= 0 && tear <= 0 ? "" : TipNote(Loc.T("nightrun.battle.es_armor", blocked, tear));
        }

        private static string ArmorRow(Unit u, ShotPreview v)
        {
            int blocked, tear;
            _b.EnemyShotArmor(u, v, out blocked, out tear);
            return ArmorNote(blocked, tear);
        }


        internal static string HitLimitRows(int cap, int floor)
        {
            string s = "";
            if (cap > 0) s += TipNote(Loc.T("nightrun.battle.hit_armor_cap", cap));
            if (floor > 0) s += TipNote(Loc.T("nightrun.battle.hit_armor_floor", floor));
            return s;
        }


        private static string WoundLines(Unit u)
        {
            if (u.Wounds == null) return "";
            string s = "";
            if (u.Wounds.Head > 0) s += Loc.T("nightrun.part.tip_wound_head", BodyParts.HitLoss(_b.Cfg, u)) + "\n";
            if (u.Wounds.Arm > 0) s += Loc.T("nightrun.part.tip_wound_arm", 100 - BodyParts.DamageKept(_b.Cfg, u)) + "\n";
            if (u.Wounds.Leg > 0) s += Loc.T("nightrun.part.tip_wound_leg", BodyParts.CellLoss(_b.Cfg, u)) + "\n";
            return s;
        }





        private static string EnemyMeleeLine(Unit u, bool charge)
        {
            RulesConfig cfg = _b.Cfg;
            int hitBonus = charge ? cfg.ChargeHitBonus : 0, dmgBonus = charge ? cfg.ChargeDamageBonus : 0;
            int hit = _b.EnemyMeleeChance(u, hitBonus), dmg = _b.EnemyMeleeDamage(u, _b.Player, dmgBonus), pain = _b.PainHitPenalty(u), dazzle = _b.DazzlePenalty(u);
            string s = Loc.T("nightrun.battle.em_line", hit, dmg) + "\n";

            int luck = -_b.LuckHit;
            if (charge || pain > 0 || dazzle > 0 || luck != 0 || _b.EnemyHitBonus > 0)
                s += TipNote(Loc.T("nightrun.battle.em_calc", u.AttackHit) + (charge ? Loc.T("nightrun.battle.em_charge", hitBonus) : "") + (pain > 0 ? Loc.T("nightrun.battle.their_pain", pain) : "")
                    + (dazzle > 0 ? Loc.T("nightrun.skill.their_dazzle", dazzle) : "") + FiercePart() + LuckPart(luck));
            s += HitLimitRows(_b.EnemyArmorCap(u), _b.ArmorFloorNow(_b.Player));
            int blocked, tear;
            _b.EnemyMeleeArmor(u, dmgBonus, out blocked, out tear);
            s += ArmorNote(blocked, tear);
            int crit = _b.EnemyMeleeCrit(u, _b.Player);
            if (crit > 0) s += TipNote(CritLine(crit, u.MeleeStyle, _b.Composure(_b.Player)));
            return s;
        }


        private static string HoverInfo()
        {
            if (_hoverX < 0 || _b.IsOver) return null;
            Pos c = new Pos(_hoverX, _hoverY);
            Unit u = _b.UnitAt(c);
            if (u != null && !u.IsAlly)
            {
                var help = new List<string>();



                string s = "<b>" + Name(u.Id) + "</b>" + Lb(Loc.T("nightrun.battle.tip_hp")) + u.Hp + "/" + u.MaxHp
                    + (u.FeelsPain && u.Pain > 0 ? Lb(Loc.T("nightrun.battle.tip_pain")) + u.Pain + "/" + _b.Cfg.PainMax : "")
                    + (_b.CritImmune(u) ? "" : Lb(Loc.T("nightrun.battle.tip_composure")) + _b.Composure(u)) + "\n";

                string kindDesc = KindDesc(u);
                if (kindDesc != null) s += TipNote(kindDesc);
                if (u.Grown > 0) s += Loc.T("nightrun.battle.tip_devoured", u.Grown) + "\n";

                if (u.Def == EnemyDefs.MeatRat && _b.KingsAlive) s += Lb(Loc.T("nightrun.battle.tip_ratking_label")) + Loc.T("nightrun.battle.tip_ratking") + "\n";

                if (u.Shields) s += Lb(Loc.T("nightrun.battle.tip_shields_label")) + Loc.T("nightrun.battle.tip_shields") + "\n";
                if (u.Waylays) s += Lb(Loc.T("nightrun.battle.tip_waylays_label")) + Loc.T("nightrun.battle.tip_waylays") + "\n";


                string weapon = WeaponOf(u);
                bool dual = Armed(u) && u.Gun2 != null && u.Gun2.Weapon != null;
                if (weapon != null) s += Lb(Loc.T("nightrun.battle.tip_holding")) + (dual ? Loc.T("nightrun.battle.tip_holding_dual", weapon, weapon) : weapon) + "\n";
                if (Armed(u))
                {
                    string mag = u.Gun.Loaded + "/" + u.Gun.Weapon.Magazine
                        + (dual ? Loc.T("nightrun.battle.list_sep") + u.Gun2.Loaded + "/" + u.Gun2.Weapon.Magazine : "");
                    bool jammed = u.Gun.Jammed || (dual && u.Gun2.Jammed);
                    s += Lb(Loc.T("nightrun.battle.tip_mag")) + mag + Lb(Loc.T("nightrun.battle.tip_spare")) + u.SpareMags
                        + "\n" + Lb(Loc.T("nightrun.battle.tip_jam").TrimStart()) + (_b.JamChance(u.Gun.Weapon) / 10f).ToString("0.#") + "%"
                        + Loc.T("nightrun.battle.care_paren", Weapons.CarePercent(u.Gun.Weapon.Care), CareTierName(u.Gun.Weapon.Care, _b.Cfg))
                        + (jammed ? Loc.T("nightrun.battle.tip_jammed") : "") + "\n";
                    if (u.Gun.Loaded <= 0 && (!dual || u.Gun2.Loaded <= 0) && u.SpareMags <= 0) s += Loc.T("nightrun.battle.tip_out_of_ammo") + "\n";
                }

                s += CarryLine(u);

                if (u.Dazzled) s += Loc.T("nightrun.skill.tip_dazzled", _b.DazzlePenalty(u)) + "\n";
                s += WoundLines(u);
                if (!u.Pest)
                {
                    s += (u.Identity == Identity.Bystander ? Loc.T("nightrun.battle.tip_bystander")
                       : u.Identity == Identity.Faction ? Loc.T("nightrun.battle.tip_faction") : Loc.T("nightrun.battle.tip_legit")) + "\n";
                    s += RepTipLine(u);
                    s += WitnessTipLine(u);
                    s += CartelGiftLine(u);
                    if (_b.IsReporter(u)) s += Red(Loc.T("nightrun.cartel.tip_reporter")) + "\n";
                    if (u.Mood == Mood.Unaware)
                    {
                        s += UnawareLine(u) + TraitTail(u) + "\n";
                    }
                    else if (u.Mood == Mood.Challenging)
                    {
                        s += Loc.TN("nightrun.battle.tip_challenging", u.ChallengeLeft, u.ChallengeLeft) + "\n";
                    }
                    else if (u.Mood == Mood.Waiting)
                    {
                        s += Loc.T("nightrun.battle.mood_waiting") + "\n";
                    }
                    else if (u.Mood == Mood.Pacified)
                    {
                        s += (u.Patrol == null ? Loc.T("nightrun.battle.tip_pacified", StillLook(u)) : Loc.T("nightrun.battle.tip_pacified_patrol")) + "\n";
                    }
                }

                if (u.Intent.Card != CardKind.None && (u.Mood == Mood.Hostile || u.Pest)) s += CardTip(u);
                else switch (u.Intent.Kind)
                {
                    case IntentKind.Pursue:
                        {
                            bool reaches;
                            _b.PursuePreview(u, out reaches);
                            s += (reaches ? Loc.T("nightrun.battle.tip_pursue_reach") : Loc.T("nightrun.battle.tip_pursue_safe")) + "\n"
                                + EnemyMeleeLine(u, false);

                            break;
                        }
                    case IntentKind.Charge: s += Loc.T("nightrun.battle.intent_charge_title") + "\n" + EnemyMeleeLine(u, true); break;
                    case IntentKind.Sweep:

                        s += (_b.IntentCells(u).Contains(_b.Player.Pos) ? Loc.T("nightrun.battle.tip_sweep_reach") : Loc.T("nightrun.battle.tip_sweep_safe")) + "\n"
                            + EnemyMeleeLine(u, false);
                        break;
                    case IntentKind.Stunned: s += Loc.T("nightrun.battle.intent_stunned") + "\n"; break;


                    case IntentKind.Dash:
                        s += Loc.T("nightrun.battle.intent_dash_title") + "\n" + (u.Intent.Dest == u.Pos ? Loc.T("nightrun.battle.tip_dash_stay") : Loc.T("nightrun.battle.tip_dash")) + "\n";
                        break;

                    case IntentKind.Devour:
                        s += Loc.T("nightrun.battle.intent_devour_title") + "\n" + (u.Intent.Dest == u.Pos ? Loc.T("nightrun.battle.tip_devour_stay") : Loc.T("nightrun.battle.tip_devour")) + "\n";
                        break;

                    case IntentKind.Fire:

                        s += (Armed(u) && _b.PreviewEnemyShot(u).Guns >= 2 ? Loc.T("nightrun.skill.volley") : Loc.T("nightrun.battle.intent_fire_title")) + "\n" + EnemyShotLine(u);
                        break;
                    case IntentKind.Reposition:
                        s += Loc.T("nightrun.battle.intent_reposition_title") + "\n" + EnemyShotLine(u);
                        break;
                    case IntentKind.Reload: s += Loc.T("nightrun.battle.intent_reload") + "\n"; break;
                    case IntentKind.ClearJam: s += Loc.T("nightrun.battle.intent_clearjam") + "\n"; break;

                    case IntentKind.AlarmRun:
                        s += Loc.T("nightrun.battle.intent_alarm_run") + "\n";
                        break;
                    case IntentKind.AlarmPull:
                        s += Loc.T("nightrun.battle.intent_alarm_pull") + "\n";
                        break;
                    case IntentKind.Throw:
                        s += ThrowIntentText(u) + "\n";
                        break;
                    case IntentKind.Haul:
                        s += HaulTipLines(u);
                        break;
                }


                if (u.Id == _pendTargetId && _b.MyMeleeReaches(MeleeHand(), u))
                {
                    MeleeOdds tm = _b.PreviewMelee(u, MeleeHand());
                    s += Loc.T("nightrun.battle.tip_your_melee", tm.Chance, tm.Sneak ? tm.SneakDamage : tm.Damage) + "\n";
                }
                return WithHelp(s, help);
            }
            Unit lying = _b.BodyAt(c);
            string crateTip = DroppedCrateTip(c);
            if (lying != null)
            {
                string bodyTip;
                if (lying.Body == BodyState.Bleeding)
                    bodyTip = Loc.TN("nightrun.battle.tip_body_bleeding", lying.BleedOutLeft, Name(lying.Id), lying.BleedOutLeft);
                else bodyTip = lying.Body == BodyState.Dead ? Loc.T("nightrun.battle.tip_body_dead", Name(lying.Id))
                     : lying.Rescued ? Loc.T("nightrun.battle.tip_body_rescued", Name(lying.Id)) : Loc.T("nightrun.battle.tip_body_ko", Name(lying.Id));
                string wit = WitnessTipLine(lying);
                if (wit != "") bodyTip += "\n" + wit.TrimEnd('\n');
                return crateTip != null ? bodyTip + "\n" + crateTip : bodyTip;
            }
            if (crateTip != null) return crateTip;
            foreach (Container box in _b.Containers)
            {
                if (box.Pos != c) continue;

                if (box.Emptied) return Loc.T(box.Remains ? "nightrun.remains.tip_emptied" : "nightrun.battle.tip_box_emptied");
                string xray = XrayLine(box.Id);
                if (box.Searched) return Loc.T(box.Remains ? "nightrun.remains.tip_searched_left" : "nightrun.battle.tip_box_searched_left") + xray;

                if (box.Remains) return WithHelp(Loc.T("nightrun.remains.tip_title") + xray, new List<string> { Loc.T("nightrun.battle.tip_box_help") });

                return WithHelp((box.Marked ? Loc.T("nightrun.battle.tip_box_marked_title") : Loc.T("nightrun.battle.tip_box_title"))
                    + (box.Marked ? "\n" + Loc.T("nightrun.battle.tip_box_marked") : "")
                    + (_b.Private ? "\n" + Loc.T("nightrun.battle.tip_box_private") : "")
                    + (_b.TheftWitnesses().Count > 0 ? "\n" + Loc.T("nightrun.battle.tip_box_watched") : "")
                    + xray,
                    new List<string> { Loc.T("nightrun.battle.tip_box_help") });
            }
            string cartelInfo = CartelInfo(c);
            if (cartelInfo != null) return cartelInfo;
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != c) continue;
                if (d.Locked && !d.Open)
                    return WithHelp(Loc.T("nightrun.battle.tip_door_locked_title") + "\n"
                        + Lb(Loc.T("nightrun.battle.tip_door_wire_label")) + Loc.T("nightrun.battle.tip_door_wire", _b.LockOpenCost(false), _b.Cfg.LockWireChance) + "\n"
                        + Lb(Loc.T("nightrun.battle.tip_door_crowbar_label")) + Loc.T("nightrun.battle.tip_door_crowbar", _b.LockOpenCost(true))
                        + CrowbarAlertText(d)
                        + (_b.HasWire || _b.HasCrowbar ? "" : "\n" + Loc.T("nightrun.battle.tip_door_no_tools"))
                        + (_b.TheftWitnesses().Count > 0 ? "\n" + Loc.T("nightrun.battle.tip_door_watched") : ""),
                        new List<string> { Loc.T("nightrun.battle.tip_door_locked_help") });

                bool rats = _b.Holes.Count > 0;
                foreach (Unit ru in _b.Units) if (ru.Pest) rats = true;
                return d.Open ? Loc.T("nightrun.battle.tip_door_open")
                    : WithHelp(rats ? Loc.T("nightrun.battle.tip_door_closed_rats") : Loc.T("nightrun.battle.tip_door_closed"), new List<string> { Loc.T("nightrun.battle.tip_door_help") });
            }

            string trapInfo = TrapInfo(c);
            if (trapInfo != null) return trapInfo;
            foreach (Hole h in _b.Holes)
            {
                if (h.Pos != c) continue;
                return h.Pending ? Loc.T("nightrun.battle.tip_hole_pending") : Loc.T("nightrun.battle.tip_hole");
            }
            if (_b.Alarm != null && c == _b.Alarm.Cell) return AlarmInfo();
            Terrain t = _b.Grid.Get(c);

            if (t == Terrain.HalfCover) return Loc.T("nightrun.battle.tip_half_cover");
            if (_b.HasBackDoor && c == _b.BackDoor) return Loc.T("nightrun.battle.tip_back_door");
            if (t == Terrain.FullCover) return Loc.T("nightrun.battle.tip_wall");

            if (_b.Corridor && c == _b.Entry) return Loc.T("nightrun.battle.tip_corridor_back");
            if (_b.Corridor && _b.HasExit && c == _b.Exit) return Loc.T("nightrun.battle.tip_corridor_on");
            if (c == _b.Entry) return Loc.T("nightrun.battle.tip_entry");

            if (_b.HasExit && c == _b.Exit) return _b.Objective == RoomObjective.Sneak ? Loc.T("nightrun.battle.tip_exit") : Loc.T("nightrun.battle.tip_exit_task");
            return null;
        }
    }
}
