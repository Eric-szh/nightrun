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







        private static bool InSights(Unit p, Unit u)
        {
            return GunHand() >= 0 || ZapGunHand() >= 0 ? _b.CanShoot(p, p.Pos, u.Pos) : _b.CanSee(p.Pos, u.Pos);
        }

        private static int GunHand()
        {
            WeaponSpec w = _b.WeaponInHand(_hand);
            return w != null && w.IsGun ? _hand : -1;
        }


        private static int MeleeHand()
        {
            WeaponSpec w = _b.WeaponInHand(_hand);
            return w != null && !w.IsGun ? _hand : -1;
        }


        private static Vector2 Chest(Pos c)
        {
            return new Vector2(_ox + c.X * _cell + _cell * 0.5f, _oy + c.Y * _cell + _cell * 0.45f);
        }





        private static void DrawAim(Unit p)
        {
            if (!NRD.DirectorHost.Native)
            {
                DrawAimBase(p);
                return;
            }
            DrawAimBase(p);
            NRD.SelfDestructView.After(_b, _aimLayer, _cell, _ox, _oy);
        }

        private static void DrawAimBase(Unit p)
        {
            Clear(_aimLayer);
            Clear(_boxLayer);
            _aimSegs.Clear();
            _badgeRects.Clear();
            DevBadgeCount = 0;
            DevPartButtons = null;
            DevBadgeLeads = 0;
            _alertPv = default(Battle.AlertPreview);
            if (_b.IsOver || _playing) return;
            if (_pendMove) Marker(_pendMovePos, "nr_icon_move", 0.30f);

            if (FanOn()) { _badgeRect = null; DrawFanAim(p); return; }

            if ((_throwKind != null || _laserPick) && DrawLureAim()) { _badgeRect = null; return; }

            Pos spot;

            if (_trapMode == 0 && !PartCardUp() && HoverMoveSpot(out spot)) { DrawMovePreview(spot); return; }

            string hover = HoverInfo();
            DevHoverBoxRect = null;
            Pos hoverAt = new Pos(0, 0);
            Dictionary<Pos, float> hoverKeep = null;
            if (hover != null)
            {




                var keep = KeepScene();
                Pos here = new Pos(_hoverX, _hoverY);
                Keep(keep, here, WHovered);
                Keep(keep, new Pos(here.X, here.Y - 1), WHovered);
                Unit hu = _b.UnitAt(here);
                if (hu != null && !hu.IsAlly && !hu.Down)
                {
                    if (hu.Intent.Kind == IntentKind.Pursue || hu.Intent.Kind == IntentKind.LockOn || hu.Intent.Kind == IntentKind.Snatch || hu.Intent.Kind == IntentKind.Flee)
                    {


                        bool r = false;
                        Pos last = hu.Intent.Kind == IntentKind.Flee ? _b.FleeStep(hu)
                                 : hu.Intent.Card != CardKind.None ? _b.CardLanding(hu, p.Pos, out r) : _b.PursuePreview(hu, out r);
                        KeepLine(keep, hu.Pos, last, WHovered);
                        Keep(keep, last, WTag);
                        if (r) { Keep(keep, p.Pos, WTarget); Keep(keep, new Pos(p.Pos.X, p.Pos.Y - 1), WTarget); }
                    }
                    else if (hu.Intent.Kind == IntentKind.Dash)
                    {

                        if (hu.Intent.Dest != hu.Pos) { KeepLine(keep, hu.Pos, hu.Intent.Dest, WHovered); Keep(keep, hu.Intent.Dest, WTag); }
                    }
                    else if (hu.Intent.Kind == IntentKind.Devour)
                    {

                        Unit prey = _b.Units.Find(r => r.Id == hu.Intent.TargetId);
                        if (hu.Intent.Dest != hu.Pos) { KeepLine(keep, hu.Pos, hu.Intent.Dest, WHovered); Keep(keep, hu.Intent.Dest, WTag); }
                        if (prey != null && !prey.Down) { KeepLine(keep, hu.Intent.Dest, prey.Pos, WHovered); Keep(keep, prey.Pos, WTag); }
                    }
                    else if (hu.Intent.Ranged && Armed(hu))
                    {

                        ShotPreview sv = _b.PreviewEnemyShot(hu);
                        KeepLine(keep, hu.Pos, sv.Stand, WHovered);
                        KeepLine(keep, sv.Stand, sv.From, WHovered);
                        KeepLine(keep, sv.From, sv.Visible ? (hu.Intent.Card == CardKind.GrenadeShot ? sv.Aim : p.Pos) : sv.BlockedAt, WHovered);

                        if (sv.Visible) { Keep(keep, p.Pos, WTarget); Keep(keep, new Pos(p.Pos.X, p.Pos.Y - 1), WTarget); }
                        if (sv.Grenade && sv.FanCells != null) foreach (Pos fc in sv.FanCells) Keep(keep, fc, WTag);
                    }
                    else if ((hu.Intent.Kind == IntentKind.AlarmRun || hu.Intent.Kind == IntentKind.AlarmPull) && _b.Alarm != null)
                    {


                        Pos prev = hu.Pos;
                        foreach (Pos c in _b.AlarmRoute(hu)) { KeepLine(keep, prev, c, WHovered); prev = c; }
                        if (hu.Intent.Kind == IntentKind.AlarmRun) Keep(keep, hu.Intent.Dest, WTag);
                        Keep(keep, _b.Alarm.Cell, WHovered);
                    }
                    else foreach (Pos c in _b.IntentCells(hu)) Keep(keep, c, WHovered);

                    Pos np; Dir nf;
                    List<Pos> next = NextVisionOf(hu, out np, out nf);
                    if (next != null) { KeepLine(keep, hu.Pos, np, WHovered); foreach (Pos c in next) Keep(keep, c, WScene); }


                    if (hu.Mood == Mood.Unaware || hu.Mood == Mood.Pacified || hu.Mood == Mood.Challenging)
                        foreach (Pos c in _b.VisionOf(hu)) Keep(keep, c, WScene);
                }
                hoverAt = here;
                hoverKeep = keep;
            }

            _badgeRect = null;
            DrawPicked(p, hover);
            if (hover != null) HoverBox(hoverAt, hover, hoverKeep);
        }


        private static bool HoverMoveSpot(out Pos spot)
        {
            spot = new Pos(_hoverX, _hoverY);
            if (_hoverX < 0) return false;
            string no;
            return _b.UnitAt(spot) == null && CanDo(BattleAction.Move(spot), out no);
        }





        private static bool FanPreview(out ShotPreview v)
        {
            v = default(ShotPreview);
            if (_b == null || _b.IsOver || _playing) return false;

            if (!FanOn()) return false;
            Pos? c = FanAimCell();
            int gun = GunHand();
            if (!c.HasValue || gun < 0 || HoverUnaimableFoe()) return false;
            v = _b.PreviewShotAt(gun, c.Value);
            return v.Visible && (v.Shotgun || v.Grenade) && v.FanCells != null && v.FanCells.Count > 0;
        }


        internal static int DevFanShown { get; private set; }


        internal static int DevBurstMax;


        private static Rect? _badgeRect;
        private static readonly List<Rect> _badgeRects = new List<Rect>();

        private static Rect? _badgeKeep;




        private static readonly List<Rect> _badgeKeepMore = new List<Rect>();

        internal static bool DevBadgeCoversKeep { get; private set; }

        internal static int DevBadgeCoversMore { get; private set; }


        internal static string DevBadgeText { get; private set; }





        private static readonly Color ShieldCol = new Color(0.78f, 0.60f, 1.00f, 0.95f);


        internal static int DevShieldFramed { get; private set; }

        private static void ShieldFrame(int unitId)
        {
            Unit s = _b.Find(unitId);
            if (s == null) return;
            float inset = Mathf.Round(_cell * 0.06f);
            Ui.Frame(_aimLayer, _ox + s.Pos.X * _cell + inset, _oy + s.Pos.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 3f, ShieldCol);
            DevShieldFramed = unitId;
        }


        private static string MeleeCalc(MeleeOdds mo, bool mul = true)
        {
            return Loc.T("nightrun.battle.hit_melee", mo.Base)
                + (mo.PainPenalty > 0 ? Loc.T("nightrun.battle.hit_pain", mo.PainPenalty) : "")
                + (mo.JitterPenalty > 0 ? Loc.T("nightrun.battle.hit_caffeine", mo.JitterPenalty) : "")
                + (mo.NeedsPenalty > 0 ? NeedsParts() : "")
                + (mo.DazePenalty > 0 ? Loc.T("nightrun.battle.hit_daze", mo.DazePenalty) : "")
                + (mo.AimBonus > 0 ? Loc.T("nightrun.battle.hit_aim", mo.AimBonus, Battle.AimHitMulText(_b.Cfg, 1)) : "")
                + (mo.DazzleBonus > 0 ? Loc.T("nightrun.skill.hit_dazzle", mo.DazzleBonus) : "")
                + LuckPart(mo.Luck)
                + (mul ? DodgeMul(mo.Odds.G) : "");
        }


        private static string DodgeMul(int g) { return g > 0 ? Loc.T("nightrun.battle.hit_dodge_mul", 100 - g) : ""; }


        private static string LuckPart(int luck)
        {
            return luck > 0 ? Loc.T("nightrun.battle.hit_luck_up", luck) : luck < 0 ? Loc.T("nightrun.battle.hit_luck_down", -luck) : "";
        }





        private static string ShotCalc(ShotPreview v, bool mul = true)
        {

            string target = (v.CoverPenalty > 0 ? (v.CornerCover ? Loc.T("nightrun.battle.hit_corner", v.CoverPenalty) : Loc.T("nightrun.battle.hit_target_cover", v.CoverPenalty)) : "")
                + (v.DodgePenalty < 0 ? Loc.T("nightrun.battle.hit_dodge_accuracy_up", -v.DodgePenalty) : "")
                + (mul ? DodgeMul(v.DodgePct) : "");
            return Loc.T("nightrun.battle.hit_gun", v.Base)
                + (v.PainPenalty > 0 ? Loc.T("nightrun.battle.hit_pain", v.PainPenalty) : "")
                + (v.JitterPenalty > 0 ? Loc.T("nightrun.battle.hit_caffeine", v.JitterPenalty) : "")
                + NeedsParts()
                + (v.DazePenalty > 0 ? Loc.T("nightrun.battle.hit_daze", v.DazePenalty) : "")
                + (v.MagPenalty > 0 ? Loc.T("nightrun.skill.hit_mag", v.MagPenalty) : "")
                + (v.AimBonus > 0 ? Loc.T("nightrun.battle.hit_aim", v.AimBonus, Battle.AimHitMulText(_b.Cfg, Math.Max(1, v.AimStacks))) : "")
                + (v.PartPenalty > 0 ? Loc.T("nightrun.part.hit_part", Loc.T(BodyParts.Of(v.Part).NameKey), v.PartPenalty) : "")
                + (v.DazzleBonus > 0 ? Loc.T("nightrun.skill.hit_dazzle", v.DazzleBonus) : "")
                + LuckPart(v.Luck)
                + (v.NightBlind > 0 ? Loc.T("nightrun.perk.hit_nightblind", v.NightBlind) : "")
                + (v.HandBonus != 0 ? Loc.T("nightrun.skill.hit_hand", v.HandBonus > 0 ? "+" + v.HandBonus : v.HandBonus.ToString()) : "")
                + (v.SmokeBonus > 0 ? Loc.T("nightrun.battle.hit_smoke", v.SmokeBonus) : "")
                + (v.VolleyPenalty > 0 ? Loc.T("nightrun.skill.hit_volley", v.VolleyPenalty) : "")
                + (v.CqbBonus > 0 ? Loc.T("nightrun.skill.hit_cqb", v.CqbBonus) : "")
                + (v.RecoilNow > 0 ? Loc.T("nightrun.battle.hit_recoil", v.RecoilNow) : "")
                + (v.CapPenalty > 0 ? Loc.T("nightrun.battle.hit_cap", v.CapPenalty) : "")
                + RangePart(v)
                + target;
        }


        private static void DodgeRows(List<string> rows, ShotPreview v)
        {
            int table = v.DodgePenalty + v.DodgeAccuracy + v.DodgeAim;
            if (table == 0 && v.DodgeSum > 0) table = v.DodgeSum;
            DodgeRow(rows, "nightrun.battle.dod_close", table);
            DodgeRow(rows, "nightrun.battle.dod_accuracy", -v.DodgeAccuracy);
            DodgeRow(rows, "nightrun.battle.dod_aim", -v.DodgeAim);
        }


        private static void DodgeRow(List<string> rows, string key, int n)
        {
            if (n != 0) rows.Add(Loc.T(key) + Cell + "<color=" + (n > 0 ? "#D14742>+" : "#5CB870>-") + Math.Abs(n) + "</color>");
        }


        private static string RangePart(ShotPreview v)
        {
            if (v.RangeCapped && v.CapPenalty == 0) return Loc.T("nightrun.battle.hit_range_capped", v.Distance, -v.RangePenalty);
            if (v.RangePenalty > 0) return Loc.T("nightrun.battle.hit_range", v.Distance, v.RangePenalty);
            return v.RangePenalty < 0 ? Loc.T("nightrun.battle.hit_range_close", v.Distance, -v.RangePenalty) : "";
        }


        private static string BlockRow(ShotPreview v)
        {
            return Loc.T("nightrun.battle.row_blocked", Name(v.BlockerId), v.BlockPct);
        }


        private static void DrawPicked(Unit p, string hover)
        {

            if (_trapMode >= SkillPickPry) { DrawSkillPick(p); return; }

            Unit t = PendingTarget();


            bool menuAtk = false;
            if (t == null) { t = MenuAttackTarget(); menuAtk = t != null; }
            if (t == null || t.IsAlly)
            {
                if (_pendMove && hover == null) DrawMovePreview(_pendMovePos);
                return;
            }
            bool picked = menuAtk || t.Id == _pendTargetId;
            if (picked) Marker(t.Pos, "nr_icon_fire", 0.30f);



            if (!menuAtk && t.Id != _pendTargetId && t.Mood != Mood.Hostile && !t.Pest)
            {
                Badge(t.Pos, Loc.T("nightrun.battle.badge_not_hostile"), Loc.T("nightrun.battle.badge_menu_hint"), Ui.Dim);
                return;
            }


            int zgun = ZapGunHand();
            if (zgun >= 0)
            {
                ZapOdds zo = _b.PreviewZap(zgun, t);
                string zap = menuAtk ? Loc.T("nightrun.battle.badge_menu_ap", _b.Cfg.CostAttack) : picked ? Loc.T("nightrun.battle.badge_confirm_2ap") : Loc.T("nightrun.battle.badge_pick_2ap");
                if (_b.MyHand(zgun).Loaded <= 0) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_no_cell"), Ui.Dim);
                else if (!zo.InRange) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_zap_far", _b.MyHand(zgun).Weapon.RangeMax), Ui.Dim);
                else if (!zo.Visible) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_zap_sight"), Ui.Dim);
                else Badge(t.Pos, Loc.T("nightrun.battle.badge_zap", zo.Chance), zap, ChanceColor(zo.Chance));
                return;
            }
            int gun = GunHand();
            bool adjacent = _b.MyMeleeReaches(MeleeHand(), t);
            string why = null;
            bool canShoot = gun >= 0 && CanDo(BattleAction.Shoot(gun, t.Id), out why);




            MeleeOdds mo = _b.PreviewMelee(t, MeleeHand());
            if (adjacent && gun < 0)
            {

                string mwhy;
                if (!CanDo(BattleAction.Melee(MeleeHand(), t.Id), out mwhy) && mwhy == "nocell")
                {
                    Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_no_cell"), Ui.Dim);
                    return;
                }
                int mc = _b.MeleeCost(_b.WeaponInHand(MeleeHand()));
                string small = menuAtk ? Loc.T("nightrun.battle.badge_menu_ap", mc)
                    : mc == 2 ? (picked ? Loc.T("nightrun.battle.badge_confirm_2ap") : Loc.T("nightrun.battle.badge_pick_2ap"))
                    : (picked ? Loc.T("nightrun.battle.badge_confirm_ap", mc) : Loc.T("nightrun.battle.badge_pick_ap", mc));

                small = Loc.T("nightrun.battle.badge_damage", mo.Sneak ? mo.SneakDamage : mo.Damage) + Loc.T("nightrun.battle.badge_hint_part", small);
                MeleeBadge(t, mo, MeleeHand(), Loc.T("nightrun.battle.badge_melee", mo.Chance), small, ChanceColor(mo.Chance), null, null);
                return;
            }
            if (gun < 0)
            {




                if (!DrawChargeAt(t, MeleeHand(), picked, menuAtk)) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_cannot_attack_why"), Ui.Dim);
                return;
            }

            if (why == "gunshy")
            {
                Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_shoot"), Loc.T("nightrun.perk.gunshy_why"), Ui.Dim);
                return;
            }

            ShotPreview v = _b.PreviewShot(gun, t);
            Vector2 a = Chest(v.From);
            if (v.Peek)
            {

                Vector2 s0 = Center(p.Pos), s1 = Center(v.From);
                float inset = Mathf.Round(_cell * 0.10f);
                Color pc = new Color(1f, 1f, 1f, 0.6f);
                Ui.Line(_aimLayer, s0.x, s0.y, s1.x, s1.y, 2f, pc);
                _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(s0, s1));
                Ui.Frame(_aimLayer, _ox + v.From.X * _cell + inset, _oy + v.From.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, pc);
            }
            if (!v.Visible)
            {
                Vector2 wall = Chest(v.BlockedAt);
                Ui.Line(_aimLayer, a.x, a.y, wall.x, wall.y, 2f, new Color(Ui.Bad.r, Ui.Bad.g, Ui.Bad.b, 0.9f));
                _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, wall));
                Badge(v.BlockedAt, Loc.T("nightrun.battle.los_blocked"), Loc.T("nightrun.battle.badge_cannot_shoot"), Ui.Bad);
                return;
            }

            Vector2 b = Chest(t.Pos);
            Color line = canShoot ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.7f, 0.7f, 0.7f, 0.45f);
            Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, line);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));
            Ui.Box(_aimLayer, b.x - 4f, b.y - 4f, 8f, 8f, line);
            if (v.ShieldId > 0) ShieldFrame(v.ShieldId);

            string second;
            if (v.Jammed) second = Loc.T("nightrun.battle.badge_jammed");
            else if (!v.Loaded) second = Loc.T("nightrun.battle.badge_empty");
            else if (v.NeedsBolt) second = Loc.T("nightrun.battle.attack_needs_bolt");
            else if (v.BipodBlocked) second = Loc.T("nightrun.skill.badge_bipod");
            else if (why == "stamina") second = Loc.T("nightrun.battle.need_stamina", _b.ShotStamina(gun));
            else if (!canShoot) second = PourBlockedText(why) ?? Loc.T("nightrun.battle.badge_no_ap_2");
            else

                second = (v.Shots > 1 ? Loc.T("nightrun.battle.badge_damage_shots", v.Damage, v.Shots) : Loc.T("nightrun.battle.badge_damage", v.Sneak ? v.SneakDamage : v.Damage))
                    + (v.Rounds != AmmoKind.Standard ? Loc.T("nightrun.battle.badge_ammo", AmmoKeys.Name(v.Rounds)) : "");


            if (canShoot && !v.Jammed && v.Loaded && !v.NeedsBolt) GunBadge(t, gun, v, second, ChanceColor(v.Chance));
            else Badge(t.Pos, Loc.T("nightrun.battle.badge_hit", v.Chance), second, canShoot && !v.NeedsBolt ? ChanceColor(v.Chance) : Ui.Dim);
        }








        private static void DrawMovePreview(Pos dest)
        {
            NRD.RangeMesh mesh = null;
            Battle sim = _b.PreviewMove(Mine(BattleAction.Move(dest)));
            if (sim == null) return;
            _alertPv = _b.PreviewMoveAlert(dest);
            Unit sp = sim.Player;
            int gun = GunHand();
            var hit = new List<string>();
            var threat = new List<string>();
            var spotted = new List<string>();
            var shotAt = new List<string>();
            var covered = new List<string>();
            var cardMiss = new List<string>();
            int coverCut = 0;
            bool anyGun = false;
            bool anyFoe = false;


            bool canAttack = gun >= 0 ? sp.AP >= _b.ShotCost(_b.WeaponInHand(gun)) : _b.ApCoversAttack(sp.AP);
            for (int i = 0; i < sim.Units.Count && i < _b.Units.Count; i++)
            {
                Unit su = sim.Units[i], ou = _b.Units[i];
                if (su.IsAlly || su.Down) continue;
                string name = Name(su.Id);
                if (ou.Mood == Mood.Unaware && su.Mood != Mood.Unaware) spotted.Add(name);
                if (su.Mood != Mood.Hostile && !su.Pest) continue;
                anyFoe = true;
                if (gun >= 0 ? sim.CanShoot(sp, sp.Pos, su.Pos) : sim.CanSee(sp.Pos, su.Pos))
                {
                    if (gun >= 0)
                    {
                        ShotPreview v = sim.PreviewShot(gun, su);
                        if (v.Visible && v.Loaded && !v.Jammed)
                        {
                            hit.Add(Loc.T("nightrun.battle.name_pct", name, v.Chance));
                            Vector2 a = Chest(v.From), b = Chest(su.Pos);
                            NRD.RangeDrawing.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, new Color(1f, 1f, 1f, canAttack ? 0.35f : 0.15f), _b, ref mesh);
                        }
                    }
                    else if (sim.Grid.Adjacent(sp.Pos, su.Pos)) hit.Add(name);
                }
                bool reaches = false;
                if (su.Intent.Card != CardKind.None)
                {


                    if (sim.CardHitsYou(su)) threat.Add(CardThreatName(sim, su, name));
                    else if (CardAttacks(su)) cardMiss.Add(name);
                }
                else if (su.Intent.Kind == IntentKind.Pursue) sim.PursuePreview(su, out reaches);
                else if (su.Intent.Kind == IntentKind.Charge || su.Intent.Kind == IntentKind.Sweep) reaches = sim.IntentCells(su).Contains(dest);
                if (reaches) threat.Add(name);


                if (Armed(su) && (su.Gun.Loaded > 0 || su.SpareMags > 0))
                {
                    anyGun = true;
                    ShotPreview ev = sim.PreviewEnemyShot(su);
                    if (su.Intent.Ranged && su.Intent.Card == CardKind.None && ev.Visible && ev.Loaded && !ev.Jammed)
                    {
                        if (ev.Grenade) { if (ev.Chance > 0) shotAt.Add(Loc.T("nightrun.battle.name_grenade", name)); }
                        else shotAt.Add(Loc.T("nightrun.battle.name_pct", name, ev.Chance));
                    }
                    if (ev.Visible && ev.CoverPenalty > 0) { covered.Add(name); coverCut = ev.CoverPenalty; }
                }
            }
            foreach (Hole h in sim.Holes) if (h.Pending && h.Pos == dest) threat.Add(Loc.T("nightrun.battle.mp_hole"));

            var lines = new List<KeyValuePair<string, Color>>();
            lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_ap_left", sp.AP), Ui.Ink));
            lines.AddRange(AlertPreviewLines(_alertPv));
            string hood = HoodMoveLine(dest);
            if (hood != null) lines.Add(new KeyValuePair<string, Color>(hood, BeatOn));

            int extra = _b.MoveCostExtra;
            if (extra > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_disengage", extra), Ui.Warn));
            if (hit.Count > 0)
                lines.Add(new KeyValuePair<string, Color>(gun >= 0 ? (canAttack ? Loc.T("nightrun.battle.mp_can_shoot", Join(hit)) : Loc.T("nightrun.battle.mp_can_shoot_noap", Join(hit), _b.ShotCost(_b.WeaponInHand(gun))))
                    : (canAttack ? Loc.T("nightrun.battle.mp_can_melee", Join(hit)) : Loc.T("nightrun.battle.mp_can_melee_noap", Join(hit), _b.Cfg.CostAttack)), canAttack ? Ui.Cyan : Ui.Dim));
            else if (anyFoe)
                lines.Add(new KeyValuePair<string, Color>(gun >= 0 ? Loc.T("nightrun.battle.mp_no_shoot") : Loc.T("nightrun.battle.mp_no_adjacent"), Ui.Dim));
            if (threat.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_threat", Join(threat)), Ui.Bad));
            int waylaid = WaylayPreviewLines(dest, lines);
            if (cardMiss.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.card.mp_miss", Join(cardMiss)), Ui.Dim));
            if (shotAt.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_shot_at", Join(shotAt)), Ui.Bad));
            if (threat.Count == 0 && shotAt.Count == 0 && waylaid == 0 && anyFoe) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_safe"), Ui.Good));
            if (anyGun)
                lines.Add(covered.Count > 0
                    ? new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_cover", Join(covered), coverCut), Ui.Good)
                    : new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_no_cover"), Ui.Dim));
            if (spotted.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_spotted", Join(spotted)), Ui.Warn));
            var dev = new List<string>();
            foreach (KeyValuePair<string, Color> l in lines) dev.Add(l.Key);
            DevMovePreviewText = string.Join(" / ", dev.ToArray());

            var keep = KeepScene();
            KeepLine(keep, _b.Player.Pos, dest, WHovered);
            Keep(keep, new Pos(dest.X, dest.Y - 1), WScene);
            InfoBox(dest, lines, keep);
        }





        private static void HoverBox(Pos at, string text, Dictionary<Pos, float> keep)
        {
            if (EnemyTipBox(at, text, keep)) return;
            const float pad = 8f, size = 14f;



            float[] widths = { 340f, 280f, 220f };
            TextMeshProUGUI probe = Ui.Text(_boxLayer, 0f, 0f, widths[0] - 2f * pad, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, text);
            float w = widths[0], h = 0f, x = 0f, y = 0f, best = float.MaxValue;
            for (int i = 0; i < widths.Length; i++)
            {
                float tw = widths[i];
                float th = Mathf.Ceil(probe.GetPreferredValues(text, tw - 2f * pad, 0f).y) + 2f * pad;
                float tx, ty;
                float score = PlaceBoxScored(at, tw, th, keep, out tx, out ty) + i * 0.5f;
                if (score < best) { best = score; w = tw; h = th; x = tx; y = ty; }
            }
            probe.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(probe.gameObject);

            Image hoverBg = Ui.Box(_boxLayer, x, y, w, h, new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, 0.95f));
            DevLayoutExport.MarkWhole(hoverBg.rectTransform, "tooltip", "nightrun", text);
            Ui.Frame(_boxLayer, x, y, w, h, 2f, Ui.Cyan);
            Ui.Text(_boxLayer, x + pad, y + pad, w - 2f * pad, h - 2f * pad + 4f, size, TextAlignmentOptions.TopLeft, Ui.Ink, text);
            DevHoverBoxRect = new Rect(x, y, w, h);
        }


        internal static Rect? DevHoverBoxRect;


        internal static bool DevTipInside(Rect r) { return r.xMin >= VLeft && r.yMin >= VTop && r.xMax <= VLeft + AreaW && r.yMax <= VBar; }


        internal static float DevHoverBoxCovers(Pos c)
        {
            if (!DevHoverBoxRect.HasValue || _cell <= 0f) return 0f;
            Rect cell = new Rect(_ox + c.X * _cell, _oy + c.Y * _cell, _cell, _cell);
            return Overlap(DevHoverBoxRect.Value, cell) / (_cell * _cell);
        }













        private static void PlaceBox(Pos at, float w, float h, Dictionary<Pos, float> keep, out float x, out float y)
        {
            PlaceBoxScored(at, w, h, keep, out x, out y);
        }






        private static float PlaceBoxScored(Pos at, float w, float h, Dictionary<Pos, float> keep, out float x, out float y)
        {
            var cards = AllCardsOn ? _allCardRects : null;
            if (NRD.DirectorHost.Native)
            {
                float outcome = default;
                x = default;
                y = default;
                if (!NRD.TipPlacement.Allow(
                    at, w, h, keep, ref x,
                    ref y, ref outcome, _b, _playing, _cell,
                    _ox, _oy, _px, _py, AreaH,
                    _badgeRect, _menuRect, _menu, cards, _tagRects, _lineSegs,
                    _aimSegs)) return outcome;
            }
            const float gap = 8f;
            float cx = _ox + at.X * _cell, cy = _oy + at.Y * _cell;
            float minY = VTop + 2f, maxY = Mathf.Max(minY, VBar - h - 4f), maxX = Mathf.Max(VLeft + 2f, VLeft + AreaW - w - 2f);
            float c2 = _cell * _cell;
            float best = float.MaxValue, bx = 0f, by = 0f;
            Rect anchor = new Rect(cx, cy - _cell * PeopleHead, _cell, _cell * (1f + PeopleHead));
            var hard = new List<Rect>();
            foreach (Rect q in PeopleRects()) hard.Add(Grow(q, 3f));
            if (_badgeRect.HasValue) hard.Add(Grow(_badgeRect.Value, 3f));
            if (_menu != null && _menuRect.HasValue) hard.Add(Grow(_menuRect.Value, 3f));
            if (cards != null) foreach (Rect q in cards) hard.Add(Grow(q, 3f));
            var tags = new List<Rect>();
            foreach (Rect q in _tagRects) tags.Add(Grow(q, 2f));
            var segs = new List<KeyValuePair<Vector2, Vector2>>(_lineSegs);
            segs.AddRange(_aimSegs);
            float Score(float tx, float ty, float tie)
            {
                Rect box = new Rect(tx, ty, w, h);
                float pressed = 0f;
                foreach (Rect q in hard) pressed += Overlap(box, q);
                float soft = 0f;
                foreach (Rect q in tags) soft += Overlap(box, q) / c2 * WTag;
                foreach (KeyValuePair<Vector2, Vector2> s in segs) soft += SegInside(s.Key, s.Value, box) / _cell * WLine;
                float cover = soft * c2;
                if (keep != null)
                    foreach (KeyValuePair<Pos, float> kv in keep)
                    {
                        float kx = _ox + kv.Key.X * _cell, ky = _oy + kv.Key.Y * _cell;
                        float ox = Mathf.Min(tx + w, kx + _cell) - Mathf.Max(tx, kx), oy = Mathf.Min(ty + h, ky + _cell) - Mathf.Max(ty, ky);
                        if (ox <= 0f || oy <= 0f) continue;
                        cover += ox * oy * kv.Value;
                    }
                float dx = Mathf.Max(0f, Mathf.Max(anchor.xMin - box.xMax, box.xMin - anchor.xMax));
                float dy = Mathf.Max(0f, Mathf.Max(anchor.yMin - box.yMax, box.yMin - anchor.yMax));
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / _cell;
                return pressed / c2 * WPress + cover / c2 + dist * DistW + tie;
            }
            void Try(float tx, float ty, float tie)
            {
                tx = Mathf.Clamp(tx, VLeft + 2f, maxX); ty = Mathf.Clamp(ty, minY, maxY);
                float score = Score(tx, ty, tie);
                if (score < best) { best = score; bx = tx; by = ty; }
            }


            for (int ring = 0; ring < 2; ring++)
            {
                float s = ring * _cell;
                float[] xs = { cx + _cell + gap + s, cx - w - gap - s, cx, cx, cx + _cell + gap + s, cx - w - gap - s, cx + _cell + gap + s, cx - w - gap - s };
                float[] ys = { cy, cy, cy - h - gap - s, cy + _cell + gap + s, cy - h - gap - s, cy - h - gap - s, cy + _cell + gap + s, cy + _cell + gap + s };
                for (int i = 0; i < xs.Length; i++) Try(xs[i], ys[i], (ring * 8 + i) * 0.001f);
            }

            float stepS = Mathf.Max(16f, Mathf.Round(_cell * 0.5f));
            for (float ty = minY; ty <= maxY + stepS - 1f; ty += stepS)
                for (float tx = 2f; tx <= maxX + stepS - 1f; tx += stepS)
                    Try(Mathf.Min(tx, maxX), Mathf.Min(ty, maxY), 0.02f);


            var exs = new List<float> { anchor.xMax + gap, anchor.xMin - w - gap, cx, cx + _cell - w, VLeft + 2f, maxX };
            var eys = new List<float> { anchor.yMax + gap, anchor.yMin - h - gap, cy, cy + _cell - h, minY, maxY };
            foreach (Rect q in hard) { exs.Add(q.xMax); exs.Add(q.xMin - w); eys.Add(q.yMax); eys.Add(q.yMin - h); }
            foreach (float ex in exs)
                foreach (float ey in eys)
                    Try(ex, ey, 0.03f);
            x = bx; y = by;
            return best;
        }


        private const float WTarget = 12f;
        private const float WHovered = 5f;
        private const float WScene = 2f;
        private const float WPath = 1f;
        private const float WPress = 100000f;
        private const float DistW = 5f;
        private const float WTag = 40f;
        private const float WLine = 3f;

        private static void Keep(Dictionary<Pos, float> keep, Pos c, float w)
        {
            float old;
            if (!keep.TryGetValue(c, out old) || old < w) keep[c] = w;
        }


        private static void KeepLine(Dictionary<Pos, float> keep, Pos a, Pos b, float w)
        {
            int n = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
            for (int i = 0; i <= n; i++)
                Keep(keep, n == 0 ? a : new Pos(a.X + (int)Math.Round((b.X - a.X) * (double)i / n), a.Y + (int)Math.Round((b.Y - a.Y) * (double)i / n)), w);
        }





        private static Dictionary<Pos, float> KeepScene()
        {
            var keep = new Dictionary<Pos, float>();
            if (_b == null) return keep;

            Keep(keep, _b.Player.Pos, WHovered);
            Keep(keep, new Pos(_b.Player.Pos.X, _b.Player.Pos.Y - 1), WHovered);
            if (_pendMove) { Keep(keep, _pendMovePos, WHovered); Keep(keep, new Pos(_pendMovePos.X, _pendMovePos.Y - 1), WScene); }
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly) continue;
                if (u.Down && !u.Captive) { if (u.Body == BodyState.Bleeding) Keep(keep, u.Pos, WScene); continue; }
                Keep(keep, u.Pos, WScene);
                Keep(keep, new Pos(u.Pos.X, u.Pos.Y - 1), WScene);
                Pos np; Dir nf;
                if ((u.Mood == Mood.Unaware || u.Mood == Mood.Pacified) && u.Patrol != null && NextVisionOf(u, out np, out nf) != null)
                    KeepLine(keep, u.Pos, np, WPath);
                List<Pos> wander = u.Mood == Mood.Unaware ? _b.WanderPath(u) : null;
                if (wander != null) foreach (Pos c in wander) Keep(keep, c, WPath);
            }
            foreach (Container c in _b.Containers) if (!c.Absent) Keep(keep, c.Pos, WScene);
            if (_b.Alarm != null) Keep(keep, _b.Alarm.Cell, WScene);

            foreach (Door d in _b.Doors) { Keep(keep, d.Pos, WScene); Keep(keep, new Pos(d.Pos.X, d.Pos.Y - 1), WPath); }

            Grid g = _b.Grid;
            for (int gy = 0; gy < g.H; gy++)
                for (int gx = 0; gx < g.W; gx++)
                    if (g.Get(new Pos(gx, gy)) == Terrain.HalfCover) Keep(keep, new Pos(gx, gy), WScene);
            foreach (Hole h in _b.Holes) if (h.Pending) Keep(keep, h.Pos, WPath);
            Keep(keep, _b.Entry, WScene);
            if (_b.HasExit) Keep(keep, _b.Exit, WScene);
            return keep;
        }


        private static string Join(List<string> names)
        {
            string sep = Loc.T("nightrun.battle.list_sep");
            if (names.Count <= 3) return string.Join(sep, names.ToArray());
            return Loc.T("nightrun.battle.join_more", names[0] + sep + names[1] + sep + names[2], names.Count);
        }


        private static void InfoBox(Pos at, List<KeyValuePair<string, Color>> lines, Dictionary<Pos, float> keep)
        {


            const float minW = 330f, maxW = 480f, pad = 8f, lh = 22f, size = 15f;
            TextMeshProUGUI probe = Ui.Text(_boxLayer, 0f, 0f, maxW, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, "字");
            float need = 0f;
            for (int i = 0; i < lines.Count; i++) need = Mathf.Max(need, probe.GetPreferredValues(lines[i].Key, 10000f, 0f).x);
            float w = Mathf.Clamp(Mathf.Ceil(need) + 2f * pad + 4f, minW, maxW), tw = w - 2f * pad;
            float one = probe.GetPreferredValues("字", 10000f, 0f).y;
            var rowH = new float[lines.Count];
            float h = 2f * pad;
            for (int i = 0; i < lines.Count; i++)
            {
                bool wrap = probe.GetPreferredValues(lines[i].Key, 10000f, 0f).x > tw;
                rowH[i] = wrap ? lh + Mathf.Ceil(Ui.WrapH(probe, lines[i].Key, tw) - one) : lh;
                h += rowH[i];
            }
            probe.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(probe.gameObject);
            float x, y;
            PlaceBox(at, w, h, keep, out x, out y);
            Image linesBg = Ui.Box(_boxLayer, x, y, w, h, new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, 0.95f));
            DevLayoutExport.MarkWhole(linesBg.rectTransform, "tooltip", "nightrun", lines.Count > 0 ? lines[0].Key : "");
            Ui.Frame(_boxLayer, x, y, w, h, 2f, Ui.Cyan);
            float ty = y + pad;
            for (int i = 0; i < lines.Count; i++)
            {
                bool wrap = rowH[i] > lh;

                float top = wrap ? ty - 2f + Mathf.Max(0f, (lh + 2f - one) / 2f) : ty - 2f;
                TextMeshProUGUI t = Ui.Text(_boxLayer, x + pad, top, tw, rowH[i] + 2f, size, wrap ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Left, lines[i].Value, lines[i].Key);
                t.enableWordWrapping = wrap;
                ty += rowH[i];
            }
        }


        private static void Marker(Pos c, string icon, float dy)
        {
            Sprite sprite = Art.Get(icon);
            float size = Mathf.Round(_cell * 0.40f);
            Image img = Ui.Box(_aimLayer, Mathf.Round(_ox + c.X * _cell + (_cell - size) / 2f), Mathf.Round(_oy + c.Y * _cell + dy * _cell),
                size, size, sprite != null ? Color.white : TintTarget);
            if (sprite != null) img.sprite = sprite;
        }
    }
}
