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
            if (IsMate(u)) return AllyName(u);
            AuthorFoe theirs = u.Def.Theirs;
            if (theirs != null && theirs.NameKey != null) return Loc.T(theirs.NameKey);
            return u.Brain == CaptainBrain.Instance ? Loc.T("nightrun.captain.name")
                 : u.Grudge ? Loc.T("nightrun.perk.grudge_unit")
                 : u.Def.Basis == EnemyDefs.Rat ? Loc.T("nightrun.battle.unit_rat") : u.Def.Basis == EnemyDefs.MeatRat ? Loc.T("nightrun.battle.unit_rat_meat")
                 : u.Def.Carrier ? Loc.T("nightrun.battle.unit_carrier")
                 : u.Waylays ? Loc.T("nightrun.battle.unit_thug")
                 : u.Def.IsThief ? Loc.T("nightrun.battle.unit_thief")
                 : u.Def.Basis == EnemyDefs.Scavenger ? Loc.T("nightrun.battle.unit_scav") : u.Def.Basis == EnemyDefs.ScavRaider ? Loc.T("nightrun.battle.unit_scav_raider")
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
            AuthorFoe theirs = u.Def.Theirs;
            if (theirs != null && (theirs.DescKey != null || theirs.NameKey != null)) return theirs.DescKey != null ? Loc.T(theirs.DescKey) : null;
            return u.Def.Basis == EnemyDefs.MeatRat ? Loc.T("nightrun.battle.desc_rat_meat")
                 : u.Def.Basis == EnemyDefs.ScavRaider ? Loc.T("nightrun.battle.desc_scav_raider")
                 : u.Def.Carrier ? Loc.T("nightrun.battle.desc_carrier") : null;
        }


        private static bool IsRat(Unit u) { return u.Def.Family == EnemyFamily.Rat; }


        private static bool IsScav(Unit u) { return u.Def.Family == EnemyFamily.Scav; }


        internal const string MeatRatKey = "nr_rat_meat";


        internal const string ScavDualKey = "nr_scav_dual";


        private static string FoePicture(Unit u)
        {
            if (IsMate(u)) return AllyPicture(u);
            string key = u.Def.Theirs != null ? u.Def.Theirs.Picture : null;
            if (key == null) return null;
            Sprite s = Art.Get(key);
            if (_picturesTold.Add(key))
            {
                if (s == null) ProbeLog.Line("[敌人登记] " + u.Def.Theirs.Id + "：没有 " + key + " 这张图，照抄的那种人画");
                else if (s.rect.width > 288f || s.rect.height > 354f) ProbeLog.Line("[敌人登记] " + u.Def.Theirs.Id + "：图 " + key + " 是 " + s.rect.width + "×" + s.rect.height + "，超过 288×354，会盖住旁边的格子");
            }
            return s != null ? key : null;
        }
        private static readonly HashSet<string> _picturesTold = new HashSet<string>();


        private static float BodyFrac(Unit u) { return BodyFrac(u, PostureOf(u)); }

        private static float BodyFrac(Unit u, FigurePosture posture)
        {
            FigureLook figure = FigureOf(u);
            if (figure != null)
            {

                int dx, dy;
                posture.Offset(true, out dx, out dy);
                return (figure.TallAs(posture) - dy * figure.Scale / FigureLook.CellPixels) * GrowScale(u) * (1.02f / 1.23f);
            }
            string own = FoePicture(u);
            if (own != null) return Art.Get(own).rect.height / (48f * 3f) * (1.02f / 1.23f);
            if (!IsRat(u)) return 1.02f;
            return (u.Def.Basis == EnemyDefs.MeatRat && Art.Get(MeatRatKey) != null ? 0.42f * NativeScale(MeatRatKey) : 0.42f) * GrowScale(u);
        }


        internal static float GrowScale(Unit u) { return (float)BodySize.Grows(u); }


        internal static string DevGunName(string id) { return GameBridge.GunName(id, null); }


        private static string GunName(WeaponSpec w) { return GameBridge.GunName(w.Id, _b != null ? _b.Guns.Table : null); }


        private static string WeaponOf(Unit u)
        {
            if (u.ThrewDown) return "";
            if (u.Gun != null && u.Gun.Weapon != null)
            {
                return GunName(u.Gun.Weapon);
            }
            if (u.Def.Carrier) return CrateName(u.CarriedCrate);
            if (u.Def.Theirs != null && u.Def.Theirs.BareHands) return "";
            if (u.Def.Theirs != null && u.Def.Theirs.Weapon != null) return GameBridge.VanillaItemName(u.MeleeId);
            return u.Def.Basis == EnemyDefs.Thief ? Loc.T("nightrun.battle.weapon_pipe") : u.Def.Basis == EnemyDefs.KnifeThief ? Loc.T("nightrun.battle.weapon_cleaver") : null;
        }


        internal static string CaptainCardNames(int mask)
        {
            var names = new List<string>();
            foreach (CaptainCard c in Battle.CaptainCardsOf(mask)) names.Add(Loc.T("nightrun.captain.card" + (int)c));
            return string.Join(Loc.T("nightrun.captain.sep"), names.ToArray());
        }


        internal static string Name(int unitId)
        {
            Unit u = _b.Find(unitId);
            if (u == null) return Loc.T("nightrun.log.unit_unknown");
            if (u == _b.Hero) return Loc.T("nightrun.log.you");

            return Shown.Name(u.LedgerBoss || _b.IsCaptain(u) || u.Def.Theirs != null && u.Def.Theirs.Single ? KindName(u) : Loc.T("nightrun.log.unit_label", KindName(u), IsMate(u) ? MateNo(u) : u.Id));
        }


        internal static string UnitLabels(List<Unit> units)
        {
            return Join(units.ConvertAll(u => Name(u.Id)));
        }


        private static string ArmorHitLine(BattleEvent e)
        {
            Unit u = _b.Find(e.UnitId);
            if (u != null && u == _b.Hero)
                return e.TargetId > 0 ? Loc.T("nightrun.log.armor_hit_you", e.Amount, e.TargetId) : Loc.T("nightrun.log.armor_hit_out_you", e.Amount);
            return e.TargetId > 0 ? Loc.T("nightrun.log.armor_hit", Name(e.UnitId), e.Amount, e.TargetId) : Loc.T("nightrun.log.armor_hit_out", Name(e.UnitId), e.Amount);
        }

        private static string TempSoakLine(BattleEvent e)
        {
            Unit u = _b.Find(e.UnitId);
            if (u != null && u == _b.Hero)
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
            return u != null && u == _b.Hero ? Loc.T("nightrun.log.you_obj") : Name(unitId);
        }



        private const int RoomUnit = 0;

        private static bool IsYou(int unitId)
        {
            Unit u = _b.Find(unitId);
            return u != null && u == _b.Hero;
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
                     : e.TargetId == AlertSource.Bash ? Loc.T("nightrun.cartel.log_alert_rose_bash", e.Amount, now, max)
                     : e.TargetId == AlertSource.Switch ? Loc.T("nightrun.cartel.log_alert_rose_switch", e.Amount, now, max)
                     : e.TargetId == AlertSource.Smoke ? Loc.T("nightrun.log.smoke_seen", Name(e.UnitId), e.Amount, now, max)
                     : e.TargetId == AlertSource.Miss ? Loc.T("nightrun.log.alert_rose_miss", e.Amount, now, max)
                     : e.TargetId == AlertSource.Mate ? Loc.T("nightrun.log.alert_rose_mate", e.Amount, now, max)
                     : e.TargetId == AlertSource.Sniper ? Loc.T("nightrun.log.alert_rose_sniper", e.Amount, now, max)
                     : e.TargetId == AlertSource.Author ? Loc.T("nightrun.log.alert_rose_author", e.Amount, now, max)
                     : e.TargetId == AlertSource.Gift ? Loc.T("nightrun.log.alert_rose_gift", Name(e.UnitId), e.Amount, now, max)
                     : e.TargetId == AlertSource.Clock ?Loc.T("nightrun.log.alert_rose_clock", e.Amount, now, max)
                     : e.UnitId != RoomUnit && _b.Find(e.UnitId) != null ? Loc.T("nightrun.log.alert_rose_stop", Name(e.UnitId), e.Amount, now, max)
                     : Loc.T("nightrun.log.alert_rose_pass", e.Amount, now, max);
            return _b.AlertEnteredSuspect(now - e.Amount, now) ? Loc.T("nightrun.run.join2", s, Loc.T("nightrun.log.alert_to_suspect")) : s;
        }





        private static string TakenLine(BattleEvent e, BattleEvent? next)
        {
            if (next == null || next.Value.Type != EventType.Shielded) return null;
            Unit saved = _b.Find(next.Value.UnitId);
            return saved != null && saved.IsAlly ? Loc.T("nightrun.log.shot_taken", Name(e.UnitId), Whom(saved, "nightrun.log.taken", Name(next.Value.TargetId))) : null;
        }


        private static string GroundKindName(string kind)
        {
            string key = GroundKinds.Of(_b, kind).Name;
            return key == null ? "" : Loc.T(key);
        }


        private static string TheftLines()
        {
            return (_b.Private ? "\n" + Loc.T("nightrun.battle.tip_box_private") : "")
                + (_b.TheftWitnesses().Count > 0 ? "\n" + Loc.T("nightrun.battle.tip_box_watched") : "");
        }


        private static string ThingInfo(Pos c)
        {
            PoolsState.Pool? on = PoolsState.Thing(_b, c);
            if (on == null) return null;
            PoolsState.Pool p = on.Value;
            var lines = new List<string> { "<b>" + GroundKindName(p.KindId) + "</b>" };
            if (p.Kind.Form == GroundForm.Cover) lines.Add(Loc.T("nightrun.battle.tip_cover_body"));
            if (p.Kind.Form == GroundForm.Tall) lines.Add(Loc.T("nightrun.battle.tip_shelf_help"));
            if (p.Kind.Desc != null) lines.Add(Loc.T(p.Kind.Desc));
            if (p.Kind.Topple != null) ToppleInfo(p.Kind.Topple, lines);
            if (p.Damage > 0 || p.Pain > 0)
                lines.Add(Loc.T(p.Kind.Side == GroundSide.Foe ? "nightrun.battle.tip_thing_foe" : p.Kind.Side == GroundSide.Ours ? "nightrun.battle.tip_thing_ours" : "nightrun.battle.tip_thing_any", PoolHurts(p.Damage, p.Pain)));
            if (p.Left > 0) lines.Add(Loc.TN("nightrun.battle.tip_thing_left", p.Left, p.Left));
            return string.Join("\n", lines.ToArray());
        }


        private static void ToppleInfo(Topple t, List<string> lines)
        {
            lines.Add(Loc.T("nightrun.battle.tip_topple", t.Ap));
            var hurts = new List<string>();
            if (t.Pain > 0) hurts.Add(PoolHurts(0, t.Pain));
            if (t.Stun > 0) hurts.Add(Loc.T("nightrun.battle.gives_stun", t.Stun));
            if (hurts.Count > 0) lines.Add(Loc.TN("nightrun.battle.tip_topple_hurts", t.Cells, t.Cells, Join(hurts)));
            if (t.Hit) lines.Add(Loc.T("nightrun.battle.tip_topple_hit"));
        }


        private static string Describe(BattleEvent e, BattleEvent? next = null)
        {
            switch (e.Type)
            {

                case EventType.RoundStart: return Loc.T("nightrun.log.round_start", e.Amount);
                case EventType.MeleeHit: return Loc.T("nightrun.log.melee_hit", Obj(e.TargetId));
                case EventType.MeleeMiss: return Loc.T("nightrun.log.melee_miss", Obj(e.TargetId));
                case EventType.ZapHit: return Loc.T("nightrun.log.zap_hit", Obj(e.TargetId));
                case EventType.ZapMiss: return Loc.T("nightrun.log.zap_miss", Obj(e.TargetId));
                case EventType.ArcShocked: return Loc.T("nightrun.log.arc_shocked", Name(e.UnitId));

                case EventType.AllyTaken: return e.TargetId == RoomUnit && _b.Cleared ? Loc.T("nightrun.log.ally_back", Name(e.UnitId)) : null;
                case EventType.AllySaid: return ModText.Said(e.Note);
                case EventType.FeatureFx: return ModText.Log(_b, e, Name, Obj);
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
                case EventType.BandDone when EnemyActor(e.UnitId): return null;
                case EventType.BandDone: return Loc.TN("nightrun.log.band", e.Amount, e.Amount);
                case EventType.Reloaded: return e.TargetId == Battle.ReloadedCell ? Loc.T("nightrun.log.reloaded_cell") : e.TargetId == (int)AmmoKind.Standard ? Loc.T("nightrun.log.reloaded") : Loc.T("nightrun.log.reloaded_kind", AmmoKeys.Name((AmmoKind)e.TargetId));

                case EventType.Aimed when e.Amount >= 2: return Loc.T("nightrun.skill.log_aim_layer", e.Amount, _b.AimHitTextOf(null, 1), _b.AimDamageTextOf(null, 1));
                case EventType.Aimed:
                {
                    WeaponSpec aw = _b.AimedWeaponOf(_b.Find(e.UnitId));
                    string ah = _b.AimHitTextOf(aw, 1), ad = _b.AimDamageTextOf(aw, 1);
                    return aw != null && !aw.IsGun ? Loc.T("nightrun.log.aimed_melee", ah, ad) : Loc.T("nightrun.log.aimed", ah, ad);
                }
                case EventType.AimLost: return Loc.T("nightrun.log.aim_lost");
                case EventType.AimKept: return Loc.T(e.Amount > 0 ? "nightrun.log.aim_kept_kill" : "nightrun.log.aim_kept_alive");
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
                case EventType.KickedBack: return KickLine(e);
                case EventType.Pushed: return Whom(_b.Find(e.TargetId), e.Amount == 0 ? "nightrun.card.log_pushed" : "nightrun.card.log_pushed_blocked", Name(e.UnitId));
                case EventType.Hobbled: return Whom(_b.Find(e.TargetId), "nightrun.card.log_hobbled", Name(e.UnitId), e.Amount);
                case EventType.WindUpBroken:
                {

                    string card = CardName(_b.Find(e.UnitId), (CardKind)e.Amount);
                    return e.TargetId == 1 ? Loc.T("nightrun.card.log_windup_void", Name(e.UnitId), card) : Loc.T("nightrun.card.log_windup_broken", Name(e.UnitId), card);
                }
                case EventType.AttackBroken: return e.Amount == 0 ? Loc.T("nightrun.card.log_attack_broken", Name(e.UnitId)) : null;
                case EventType.Junk: return e.Amount == 1 ? Loc.T("nightrun.card.log_junk", Name(e.UnitId)) : Loc.T("nightrun.card.log_junk_void", Name(e.UnitId));
                case EventType.Rallied: return Loc.T("nightrun.card.log_rallied", Name(e.UnitId));

                case EventType.FleeShuffled: return _b.Find(e.UnitId).Down ? null : Loc.T("nightrun.card.log_flee_shuffled", Name(e.UnitId));
                case EventType.Shielded:
                {
                    Unit saved = _b.Find(e.UnitId);
                    return saved != null && saved.IsAlly ? null : Loc.T("nightrun.log.shielded", Name(e.TargetId));
                }
                case EventType.Healed: return Loc.T("nightrun.log.healed", e.Amount);
                case EventType.Stunned: return IsYou(e.UnitId) ? Loc.T("nightrun.log.stunned_you") : Loc.T("nightrun.log.stunned", Name(e.UnitId));
                case EventType.PainSkip: return IsYou(e.UnitId) ? Loc.T("nightrun.log.pain_skip") : Loc.T("nightrun.log.pain_skip_other", Name(e.UnitId));
                case EventType.LightInjury: return Loc.T("nightrun.log.light_injury");
                case EventType.HeavyInjury: return Loc.T("nightrun.log.heavy_injury");
                case EventType.Revived: return Loc.T("nightrun.log.revived");
                case EventType.LuckSaved: return RunSession.MechText("mech_scav_luck_saved");

                case EventType.ItemUsed:

                    return e.Amount == (int)ItemKind.Caffeine ? (e.TargetId > 0 ? Loc.T("nightrun.log.caffeine_used", _b.CaffeineApOf(e.TargetId), _b.Cfg.CaffeineHitPenalty)
                                : e.TargetId < 0 ? Loc.T("nightrun.log.caffeine_clean", _b.CaffeineApOf(-e.TargetId)) : Loc.T("nightrun.log.caffeine_void"))
                         : e.Amount == (int)ItemKind.ZeroChew ? Loc.TN("nightrun.log.zerochew_used", _b.Cfg.ZeroChewRooms, _b.Cfg.ZeroChewRooms)
                         : Loc.T("nightrun.log.item_used", ItemKinds.Name((ItemKind)e.Amount));

                case EventType.Ate: return Loc.T("nightrun.log.ate", e.Amount);
                case EventType.Flavored: return FoodText.Line((FoodWord)e.TargetId, e.Amount, _b.Cfg);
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

                case EventType.MissingFound:
                    return e.Amount > 0 ? Loc.T("nightrun.log.missing_found", Name(e.UnitId), Name(e.TargetId), e.Amount, e.From.X, _b.Cfg.AlertBarMax)
                                        : Loc.T("nightrun.log.missing_found_flat", Name(e.UnitId), Name(e.TargetId));

                case EventType.Lured:
                    if (e.TargetId == 1) return e.UnitId != RoomUnit ? Loc.T("nightrun.log.laser_lured", Name(e.UnitId)) : Loc.T("nightrun.log.laser_none");
                    if (e.TargetId == 2) return e.UnitId != RoomUnit ? Loc.T("nightrun.log.casing_lured", Name(e.UnitId)) : Loc.T("nightrun.log.casing_thrown");
                    if (e.TargetId == 3) return Loc.T("nightrun.log.author_lured", Name(e.UnitId));
                    if (e.TargetId == 5) return Loc.T("nightrun.log.gift_lured", Name(e.UnitId));
                    if (e.TargetId == 4) return Loc.T("nightrun.log.friend_lured", Name(e.UnitId), Name(e.Amount));
                    if (e.TargetId == 6) return Loc.T("nightrun.log.fallen_lured", Name(e.UnitId), Name(e.Amount));
                    return e.UnitId != RoomUnit ? Loc.T("nightrun.log.junk_lured",JunkThrownName(), Name(e.UnitId)) : Loc.T("nightrun.log.junk_thrown", JunkThrownName());
                case EventType.AlertGraceOver: return Loc.T("nightrun.log.alert_grace_over", _b.AlertRateShown(AlertSource.Clock, e.Amount));
                case EventType.SmokeSeen: return null;
                case EventType.Thrown:
                    {

                        ThrowLook l = LookOf((ItemKind)e.Amount);
                        return l == null ? Loc.T("nightrun.log.thrown_flash") : l.Log == null ? null : l.Log();
                    }

                case EventType.Flashed:
                    if (e.Amount > 1) return IsYou(e.UnitId) ? Loc.T("nightrun.log.flashed_you_turns", e.Amount) : Loc.T("nightrun.log.flashed_turns", Name(e.UnitId), e.Amount);
                    return IsYou(e.UnitId) ? Loc.T("nightrun.log.flashed_you") : Loc.T("nightrun.log.flashed", Name(e.UnitId));
                case EventType.PopperFired: return Loc.T("nightrun.log.popper_fired", e.Amount);
                case EventType.Linked: return Loc.T("nightrun.log.linked", Name(e.UnitId), Name(e.TargetId));
                case EventType.CaneHooked: return Loc.T("nightrun.log.cane_hooked", Obj(e.TargetId), e.Amount);

                case EventType.Shattered:
                    string broke = null;
                    if (IsYou(e.UnitId)) ProbeLog.Try("易碎：从手上拿走碎掉的那件", () => broke = RunSession.Shatter(e.Amount));
                    return Loc.T("nightrun.log.shattered", broke ?? Loc.T("nightrun.battle.this_weapon"));
                case EventType.SmokeGone: return Loc.T("nightrun.log.smoke_gone");

                case EventType.GrenadeBlast:
                    if (IsYou(e.UnitId)) return e.Amount > 0 ? Loc.T("nightrun.log.grenade_you", e.Amount) : Loc.T("nightrun.log.grenade_you_none");
                    return Loc.T("nightrun.log.grenade_enemy", Name(e.UnitId));
                case EventType.GrenadeDodged: return Loc.T("nightrun.log.grenade_dodged", Name(e.UnitId), _b.GrenadeDodgeKeepPctNow);
                case EventType.UnderLoaded: return Loc.T("nightrun.log.under_loaded");
                case EventType.UnitDown:
                    {
                        Unit d = _b.Find(e.UnitId);
                        return d != null && (!d.Pest || d.Eaten) ? null : Loc.T("nightrun.log.unit_down", Name(e.UnitId));
                    }
                case EventType.PlayerDown: return IsMate(_b.Find(e.UnitId)) ? Loc.T("nightrun.log.unit_down", Name(e.UnitId)) : Loc.T("nightrun.log.player_down");
                case EventType.LockLayerOpen: case EventType.LockPryFailed: return LockDescribe(e);
                case EventType.Searched: return Loc.T(IsRemains(e.TargetId) ? "nightrun.remains.log_searched" : e.TargetId >= 0 && e.TargetId < _b.Containers.Count && _b.Containers[e.TargetId].Cover ? "nightrun.log.searched_cover" : "nightrun.log.searched");
                case EventType.EnemyHit: return AllyHit(e) ? Loc.T("nightrun.log.ally_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_hit", Name(e.UnitId), Obj(e.TargetId));
                case EventType.EnemyMiss: return Loc.T("nightrun.log.enemy_miss", Name(e.UnitId));
                case EventType.Cleared: return Loc.T("nightrun.log.cleared");

                case EventType.BossCleared:
                    return _b.Difficulty == RunDifficulty.Normal ? Loc.T("nightrun.log.boss_cleared")
                        : Loc.T("nightrun.run.join2", Loc.T("nightrun.log.boss_cleared"), Loc.T(_b.Difficulty == RunDifficulty.Master ? "nightrun.log.boss_cleared_master" : "nightrun.log.boss_cleared_expert"));
                case EventType.HardCardFx: return HardCardLog(e);

                case EventType.BossPrize: return Loc.T("nightrun.log.boss_prize", ModItems.NameOf(_b.BossPrizeId) ?? GameBridge.VanillaItemName(_b.BossPrizeId) ?? "");

                case EventType.ArmorFixed: return Loc.T("nightrun.log.armor_fixed");
                case EventType.GateCardTaken: return Loc.T(_b.CaptainCardRoom ? "nightrun.security.log_card_taken" : "nightrun.gate.log_card_taken");
                case EventType.CaptainWatch: return Loc.T("nightrun.captain.log_watch", CaptainCardNames(e.Amount));
                case EventType.CaptainRespond: return e.Amount == 2 ? Loc.T("nightrun.captain.log_resp2") : Whom(_b.Find(e.TargetId), "nightrun.captain.log_resp" + e.Amount);
                case EventType.CardSwiped: return Loc.T("nightrun.log.card_swiped", Loc.T("nightrun.keycard." + e.Amount));
                case EventType.Gripped: return Whom(_b.Find(e.TargetId), "nightrun.log.gripped", Name(e.UnitId));
                case EventType.GripBroken: return Loc.T("nightrun.log.grip_broken", e.Amount);
                case EventType.ColdChill: return Loc.T("nightrun.log.cold_chill", Name(e.UnitId), e.Amount);
                case EventType.ShelfTipped: return e.Item != null ? Loc.T("nightrun.log.thing_tipped", Obj(e.UnitId), e.Amount, GroundKindName(e.Item)) : Loc.T("nightrun.log.shelf_tipped", Name(e.UnitId), e.Amount);

                case EventType.Runaway: return Loc.TN("nightrun.log.runaway", e.Amount, ModItems.NameOf(Abilities.DivvyPistolId), e.Amount);

                case EventType.Waylaid: return Whom(_b.Find(e.TargetId), "nightrun.log.waylaid", Name(e.UnitId));
                case EventType.Waylay: return Loc.T("nightrun.log.waylay", Name(e.TargetId));
                case EventType.CarrierLeft: return Loc.T("nightrun.log.carrier_left", Name(e.UnitId));
                case EventType.ObjectiveDone: return Loc.T("nightrun.log.objective_done");
                case EventType.Left: return Loc.T("nightrun.log.left");
                case EventType.HoleWarn: return Loc.T("nightrun.log.hole_warn");
                case EventType.Emerged: return Loc.T("nightrun.log.emerged", Name(e.UnitId));
                case EventType.HoleBlocked: return e.From == _b.Hero.Pos ? Loc.T("nightrun.log.hole_blocked_you") : e.TargetId > 0 ? Loc.T("nightrun.log.hole_blocked_bit", Name(e.TargetId)) : Loc.T("nightrun.log.hole_blocked");
                case EventType.DoorOpened: return Loc.T("nightrun.log.door_opened");

                case EventType.Unlocked: return ShutterEvent(e) ? CartelDescribe(e) : e.Amount == 1 ? Loc.T("nightrun.log.unlocked_crowbar") : Loc.T("nightrun.log.unlocked");
                case EventType.UnlockFailed: return ShutterEvent(e) ? CartelDescribe(e) : Loc.T("nightrun.log.unlock_failed");
                case EventType.Challenged: return Loc.TN("nightrun.log.challenged", e.Amount, Name(e.UnitId), e.Amount);
                case EventType.TurnedHostile: return Loc.T("nightrun.log.turned_hostile", Name(e.UnitId));
                case EventType.CaughtStealing: return Loc.T("nightrun.log.caught_stealing", Name(e.UnitId));
                case EventType.CalmedDown: return Loc.T("nightrun.log.calmed_down", Name(e.UnitId));
                case EventType.Gave: return Loc.T("nightrun.log.gave", Obj(e.TargetId));
                case EventType.Poured: return Loc.T("nightrun.log.poured", Name(e.TargetId), e.Amount);
                case EventType.CutAche: return Loc.T("nightrun.log.cut_ache", e.Amount);
                case EventType.Pacified: return Loc.T(e.Amount == Battle.LetGoMark ? "nightrun.log.let_go" : "nightrun.log.pacified", Name(e.UnitId));
                case EventType.SneakAttack: return e.Amount == 1 ? Loc.T("nightrun.skill.log_sneak_ranged", _b.RangedSneakMul) : Loc.T("nightrun.log.sneak_attack");

                case EventType.Critical: return Loc.T("nightrun.log.critical", _b.CritMul);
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
                case EventType.LinerSoak: return Loc.T("nightrun.log.liner_soak", e.Amount);
                case EventType.Dressed:
                    return IsYou(e.UnitId) ? Loc.T("nightrun.log.dressed_you", e.TargetId + e.Amount) : Loc.T("nightrun.log.dressed", Name(e.UnitId), e.TargetId + e.Amount);

                case EventType.EnemyShotHit: return TakenLine(e, next) ?? (AllyHit(e) ? Loc.T("nightrun.log.ally_shot_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_shot_hit", Name(e.UnitId), Obj(e.TargetId)));

                case EventType.EnemyShotMiss: return e.TargetId != _b.Hero.Id && _b.Find(e.TargetId) != null ? Loc.T("nightrun.log.enemy_shot_miss_on", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.enemy_shot_miss", Name(e.UnitId));

                case EventType.StrayHit: return e.UnitId == _b.Hero.Id ? Loc.T("nightrun.log.stray_hit_yours", Obj(e.TargetId)) : AllyHit(e) ? Loc.T("nightrun.log.ally_stray_hit", Name(e.UnitId), Obj(e.TargetId)) : Loc.T("nightrun.log.stray_hit", Name(e.UnitId), Obj(e.TargetId));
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
                case EventType.SiteAlerted: return e.TargetId == 5 ? Loc.T("nightrun.log.room_wary") : e.TargetId == 4 ? Loc.T("nightrun.log.swipe_alerted") : e.TargetId == 3 ? Loc.T("nightrun.log.ambush_wary") : e.TargetId == 2 ? Loc.T("nightrun.log.lookout_wary") : e.TargetId == 1 ? Loc.T("nightrun.log.tonight_wary") : Loc.T("nightrun.log.site_alerted");
                case EventType.EnemyFirst: return Loc.T("nightrun.log.enemy_first", Name(e.UnitId));

                case EventType.CartelWatching: return Loc.T("nightrun.cartel.log_watching", Name(e.UnitId));

                case EventType.Returned: return Loc.T("nightrun.log.returned", Name(e.UnitId));
                case EventType.AllyDrop: return _airLine;

                case EventType.GroundLaid: return Loc.T("nightrun.log.ground_laid", GroundKindName(e.Item));
                case EventType.GroundLifted: return Loc.T("nightrun.log.ground_lifted", GroundKindName(e.Item));
                case EventType.GroundHit: return Loc.T("nightrun.log.ground_hit", GroundKindName(e.Item), Obj(e.UnitId));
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


        private static string WoundLines(Unit u)
        {
            if (u.Wounds == null) return "";
            string s = "";
            if (u.Wounds.Head > 0) s += Loc.T("nightrun.part.tip_wound_head", _b.WoundHitLoss(u)) + "\n";
            if (u.Wounds.Arm > 0) s += Loc.T("nightrun.part.tip_wound_arm", _b.WoundDamageCutPct(u)) + "\n";
            if (u.Wounds.Leg > 0) s += Loc.T("nightrun.part.tip_wound_leg", _b.WoundCellLoss(u)) + "\n";
            return s;
        }


        private static string GateCardTip()
        {
            return Loc.T(_b.CaptainCardRoom ? "nightrun.security.tip_card" : "nightrun.gate.tip_card");
        }


        private static string HoverInfo()
        {
            HoverTags = null;
            string info = HoverOn();
            if (HoverTags != null && PonderHold.Offers(HoverTags)) info += "\n<color=" + TipGray + ">" + PonderHold.Hint + "</color>";
            if (_hoverX < 0 || _b.IsOver) return info;

            Pos p = new Pos(_hoverX, _hoverY);
            foreach (ActDef d in ThingsAt(p)) info = (info == null ? "" : info + "\n") + ActTip(d, p, ThingQuote(d, p));
            return info;
        }


        internal static string[] HoverTags;
        private static readonly string[] BoxTags = { "cell:box" }, WallTags = { "cell:wall" }, CrateTags = { "cell:crate" }, DoorTags = { "cell:door" }, AlarmTags = { "state:alarm" };


        private static string[] FoeTags(Unit u)
        {
            var l = new List<string>();
            if (u.Intent.Kind == IntentKind.WindUp) l.Add("state:windup");
            if (SuppressedState.LayersOn(u) > 0) l.Add("state:suppressed");
            if (u.Mood == Mood.Unaware) l.Add("state:unaware");
            if (u.Mood == Mood.Challenging) l.Add("state:challenge");
            for (int i = 0; i < u.States.Count; i++) if (u.States[i] is ModState) l.Add("state:" + u.States[i].Id);
            if (u.Mood == Mood.Hostile && !u.Pest)
            {
                ModCard theirs = ModCards.Of(u.Intent.Card);
                if (u.Intent.Card != CardKind.None) l.Add("card:" + (theirs != null ? theirs.Id : CardTables.IdOf(u.Intent.Card)));
                l.Add("intent");
            }
            else if (_b.AcceptsGift(u)) l.Add("state:peaceful");
            string foe = MapFoes.CalledOf(u);
            if (foe != null) l.Add("foe:" + foe);
            return l.ToArray();
        }

        private static string HoverOn()
        {
            if (_hoverX < 0 || _b.IsOver) return null;
            if (_trapMode == SkillPickPopper || _trapMode == SkillPickCane) return null;
            Pos c = new Pos(_hoverX, _hoverY);
            Unit u = _b.UnitAt(c);
            if (IsMate(u)) return AllyTip(u);
            if (u != null && u.IsAlly && u != _b.Player && SquadAt(c) == u)
                return TableTip + Sized(Bold(Name(u.Id)), 18) + "\n" + Lb(Loc.T("nightrun.battle.tip_control"));
            if (u != null && !u.IsAlly) { HoverTags = FoeTags(u); return EnemyTip(u); }
            Unit lying = _b.BodyAt(c);
            string crateTip = DroppedCrateTip(c);
            if (lying != null)
            {
                string bodyTip;
                if (IsMate(lying)) bodyTip = Loc.T("nightrun.log.unit_down", Bold(Name(lying.Id)));
                else if (lying.Body == BodyState.Bleeding)
                    bodyTip = Loc.TN("nightrun.battle.tip_body_bleeding", lying.BleedOutLeft, Name(lying.Id), lying.BleedOutLeft);
                else bodyTip = lying.Body == BodyState.Dead ? Loc.T("nightrun.battle.tip_body_dead", Name(lying.Id))
                     : lying.Rescued ? Loc.T("nightrun.battle.tip_body_rescued", Name(lying.Id)) : Loc.T("nightrun.battle.tip_body_ko", Name(lying.Id));
                string wit = WitnessTipLine(lying);
                if (wit != "") bodyTip += "\n" + wit.TrimEnd('\n');
                if (_b.GateCardAt(c)) bodyTip += "\n" + GateCardTip();
                return crateTip != null ? bodyTip + "\n" + crateTip : bodyTip;
            }
            if (_b.GateCardAt(c)) return GateCardTip();
            if (crateTip != null) return crateTip;
            foreach (Container box in _b.Containers)
            {
                if (box != _b.ContainerAt(c)) continue;
                if (box.Cover)
                {
                    string cover = ThingInfo(c) ?? Loc.T("nightrun.battle.tip_half_cover");
                    HoverTags = BoxTags;
                    return WithHelp(cover + TheftLines() + XrayLine(box.Id), new List<string> { Loc.T("nightrun.battle.tip_cover_search", _b.ChoreCost) });
                }
                HoverTags = CrateTags;

                if (StillLocked(box)) return LockTip(box);
                string special = SpecialBoxTip(box);
                if (special != null) return special;
                string kindName = BoxKindName(box);
                if (box.Emptied) return kindName != null ? Loc.T("nightrun.battle.tip_kind_emptied", kindName) : Loc.T(box.Remains ? "nightrun.remains.tip_emptied" : "nightrun.battle.tip_box_emptied");
                string xray = XrayLine(box.Id);
                if (box.Searched) return (kindName != null ? Loc.T("nightrun.battle.tip_kind_searched_left", kindName) : Loc.T(box.Remains ? "nightrun.remains.tip_searched_left" : "nightrun.battle.tip_box_searched_left")) + xray;

                if (box.Remains) return WithHelp(Loc.T("nightrun.remains.tip_title") + xray, new List<string> { Loc.T("nightrun.battle.tip_box_help", _b.ChoreCost) });

                return WithHelp((box.Marked ? Loc.T("nightrun.battle.tip_box_marked_title") : kindName != null ? Loc.T("nightrun.battle.tip_kind_title", kindName) : Loc.T("nightrun.battle.tip_box_title"))
                    + (box.Marked ? "\n" + Loc.T("nightrun.battle.tip_box_marked") : "")
                    + TheftLines()
                    + xray,
                    new List<string> { Loc.T("nightrun.battle.tip_box_help", _b.ChoreCost) });
            }
            string cartelInfo = CartelInfo(c);
            if (cartelInfo != null) return cartelInfo;

            if (_b.IsShelf(c))
                return WithHelp(Loc.T("nightrun.battle.tip_shelf_title") + "\n" + Loc.T("nightrun.battle.tip_shelf", _b.ToppleAt(c).Ap, _b.ToppleAt(c).Pain, _b.ToppleAt(c).Stun),
                    new List<string> { Loc.T("nightrun.battle.tip_shelf_help") });
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != c) continue;
                HoverTags = DoorTags;
                if (d.CardDept == KeyCards.PassDept && !d.Open)
                    return WithHelp(Loc.T("nightrun.gate.tip_door_title") + "\n" + Loc.T(KeyCards.PassMissing(_b, d) ? "nightrun.security.door_locked" : "nightrun.security.tip_door",_b.SwipeCost(KeyCards.PassCard)),
                        new List<string> { Loc.T("nightrun.security.tip_door_help") });
                if (d.CardDept == KeyCards.AnyDept && !d.Open)
                    return WithHelp(Loc.T("nightrun.gate.tip_door_title") + "\n" + Loc.T("nightrun.gate.tip_door", _b.ChoreCost),
                        new List<string> { Loc.T("nightrun.gate.tip_door_help") });
                if (d.CardDept > 0 && !d.Open)
                    return WithHelp(Loc.T("nightrun.battle.tip_card_door_title") + "\n"
                        + Loc.T("nightrun.battle.tip_card_door", _b.ChoreCost, Loc.T(
"nightrun.keycard." + d.CardDept), Loc.T("nightrun.keycard.0")),
                        new List<string> { Loc.T("nightrun.battle.tip_card_door_help") });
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
                    : WithHelp(rats ? Loc.T("nightrun.battle.tip_door_closed_rats") : Loc.T("nightrun.battle.tip_door_closed"), new List<string> { Loc.T("nightrun.battle.tip_door_help", _b.ChoreCost) });
            }
            string pool = PoolInfo(c), thing = ThingInfo(c);
            if (thing != null) return pool == null ? thing : thing + "\n" + pool;
            if (pool != null) return pool;

            string trapInfo = TrapInfo(c);
            if (trapInfo != null) return trapInfo;
            foreach (Hole h in _b.Holes)
            {
                if (h.Pos != c) continue;
                return h.Pending ? Loc.T("nightrun.battle.tip_hole_pending") : Loc.T("nightrun.battle.tip_hole");
            }
            if (_b.Alarm != null && c == _b.Alarm.Cell) { HoverTags = AlarmTags; return AlarmInfo(); }
            Terrain t = _b.Grid.Get(c);

            if (t == Terrain.HalfCover) { HoverTags = BoxTags; return Loc.T("nightrun.battle.tip_half_cover"); }
            if (_b.HasBackDoor && c == _b.BackDoor) return Loc.T("nightrun.battle.tip_back_door");
            if (t == Terrain.FullCover) { HoverTags = WallTags; return Loc.T("nightrun.battle.tip_wall"); }

            if (_b.Corridor && c == _b.Entry) return Loc.T("nightrun.battle.tip_corridor_back");
            if (_b.Corridor && _b.HasExit && c == _b.Exit) return Loc.T("nightrun.battle.tip_corridor_on");
            if (c == _b.Entry) return Loc.T("nightrun.battle.tip_entry");

            if (_b.HasExit && c == _b.Exit) return _b.Objective == RoomObjective.Sneak ? Loc.T("nightrun.battle.tip_exit") : Loc.T("nightrun.battle.tip_exit_task");
            return null;
        }
    }
}
