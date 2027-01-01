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
            return GunHand() >= 0 || ZapGunHand() >= 0 ? _b.ShotSees(p, p.Pos, u.Pos) : _b.CanSee(p.Pos, u.Pos);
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
            return ChestAt(c.X, c.Y);
        }





        private static void DrawAim(Unit p)
        {
            p = _b.Player;
            Clear(_aimLayer);
            Clear(_boxLayer);
            Shown.Reset();
            HoverTags = null;
            _aimSegs.Clear();
            _badgeRects.Clear();
            HpAimClear();
            DevBadgeCount = 0;
            DevPartButtons = null;
            DevMovePreviewText = null;
            DevBadgeLeads = 0;
            _alertPv = default(Battle.AlertPreview);
            if (_b.IsOver || _playing) return;
            if (_pendMove) Marker(_pendMovePos, "nr_icon_move", 0.30f);
            DevRoute = null;
            Pos routeTo;
            if (RouteShown(out routeTo)) DrawRoute(routeTo);
            if (_drag != null && _dragged) { if (_drag.Length > 0) DrawMovePreview(routeTo); return; }

            if (FanOn()) { _badgeRect = null; DrawFanAim(p); return; }

            if ((_throwKind != null || _laserPick) && DrawLureAim()) { _badgeRect = null; return; }

            Pos spot;
            if (HoverLanding(out spot)) { DrawMovePreview(spot); return; }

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
                        Pos at = TargetPos(hu);
                        Pos last = hu.Intent.Kind == IntentKind.Flee ? _b.FleeStep(hu)
                                 : hu.Intent.Card != CardKind.None ? _b.CardLanding(hu, at, out r) : _b.PursuePreview(hu, out r);
                        KeepLine(keep, hu.Pos, last, WHovered);
                        Keep(keep, last, WTag);
                        if (r) { Keep(keep, at, WTarget); Keep(keep, new Pos(at.X, at.Y - 1), WTarget); }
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
                    else if (hu.Intent.Ranged && Battle.GunHasRounds(hu))
                    {

                        ShotPreview sv = _b.PreviewEnemyShot(hu);
                        Pos at = TargetPos(hu);
                        KeepLine(keep, hu.Pos, sv.Stand, WHovered);
                        KeepLine(keep, sv.Stand, sv.From, WHovered);
                        KeepLine(keep, sv.From, sv.Visible ? (hu.Intent.Card == CardKind.GrenadeShot ? sv.Aim : at) : sv.BlockedAt, WHovered);

                        if (sv.Visible) { Keep(keep, at, WTarget); Keep(keep, new Pos(at.X, at.Y - 1), WTarget); }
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
            if (hover != null && !_forPonder) HoverBox(hoverAt, hover, hoverKeep);
        }


        private static bool Picking { get { return _trapMode != 0 || _fanAim || _throwKind != null || _laserPick || _actPick != null; } }


        private static bool HoverMoveSpot(out Pos spot)
        {
            spot = new Pos(_hoverX, _hoverY);
            if (_hoverX < 0 || Picking) return false;
            string no;
            return _b.UnitAt(spot) == null && CanDo(BattleAction.Move(spot), out no);
        }


        private static ShotPreview _fanSeen;
        private static Pos? _fanSeenAt;
        private static int _fanSeenGun;





        private static bool FanPreview(out ShotPreview v)
        {
            v = default(ShotPreview);
            _fanSeenAt = null;
            if (_b == null || _b.IsOver || _playing) return false;

            if (!FanOn()) return false;
            Pos? c = FanAimCell();
            int gun = GunHand();
            if (!c.HasValue || gun < 0 || HoverUnaimableFoe()) return false;
            v = _b.PreviewShotAt(gun, c.Value);
            _fanSeen = v; _fanSeenAt = c; _fanSeenGun = gun;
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
            var r = new RowTake(mo.Rows);
            int pain = -r.Take("pain"), caffeine = -r.Take("caffeine"), ash = -r.Take("ash"), daze = -r.Take("daze"), aim = r.Take("aim"), dazzle = r.Take("dazzle"), luck = r.Take("luck");
            bool needs = r.Take("needs") != 0;
            int hand = r.Take("hand"), blade = r.Take("blade"), dodge = -Math.Min(0, mo.DodgePenalty);
            string s = Loc.T("nightrun.battle.hit_melee", mo.Base)
                + (pain > 0 ? Loc.T("nightrun.battle.hit_pain", pain) : "")
                + (caffeine > 0 ? Loc.T("nightrun.battle.hit_caffeine", caffeine) : "")
                + (ash > 0 ? Loc.T("nightrun.battle.hit_ash", ash) : "")
                + (needs ? NeedsParts() : "")
                + (daze > 0 ? Loc.T("nightrun.battle.hit_daze", daze) : "")
                + (aim > 0 ? Loc.T("nightrun.battle.hit_aim", aim, _b.MyMeleeAimHitText) : "")
                + (dazzle > 0 ? Loc.T("nightrun.skill.hit_dazzle", dazzle) : "")
                + LuckPart(luck)
                + (hand != 0 ? Loc.T("nightrun.skill.hit_hand", Ui.Signed(hand)) : "")
                + (blade != 0 ? Loc.T("nightrun.battle.hit_blade", Ui.Signed(blade)) : "")
                + RestParts(r)
                + (dodge > 0 ? Loc.T("nightrun.battle.hit_their_dodge", dodge) : "")
                + (mo.Limit < 0 ? Loc.T("nightrun.battle.hit_limit_cap", mo.Odds.A, -mo.Limit) : mo.Limit > 0 ? Loc.T("nightrun.battle.hit_limit_floor", mo.Odds.A, mo.Limit) : "");
#if !NR_RELEASE
            DevRowsMatch("近战牌子", s.Split(new[] { "，", ", " }, StringSplitOptions.RemoveEmptyEntries), mo.Odds.A);
#endif
            return s + (mul ? DodgeMul(mo.Odds.G) : "");
        }


        private static string DodgeMul(int g) { return g > 0 ? Loc.T("nightrun.battle.hit_dodge_mul", 100 - g) : ""; }


        private static string RestParts(RowTake r)
        {
            string s = "";
            foreach (KeyValuePair<string, int> x in r.Rest()) s += Loc.T("nightrun.battle.hit_other", ModText.Row(x.Key), Ui.Signed(x.Value));
            return s;
        }


        private static string LuckPart(int luck)
        {
            return luck > 0 ? Loc.T("nightrun.battle.hit_luck_up", luck) : luck < 0 ? Loc.T("nightrun.battle.hit_luck_down", -luck) : "";
        }





        private static string ShotCalc(ShotPreview v, bool mul = true)
        {

            string target = (v.CoverPenalty > 0 ? (v.CornerCover ? Loc.T("nightrun.battle.hit_corner", v.CoverPenalty) : Loc.T("nightrun.battle.hit_target_cover", v.CoverPenalty)) : "")
                + (v.DodgePenalty < 0 ? Loc.T("nightrun.battle.hit_dodge_accuracy_up", -v.DodgePenalty) : "")
                + (v.Limit < 0 ? Loc.T("nightrun.battle.hit_limit_cap", v.FirstPct, -v.Limit) : v.Limit > 0 ? Loc.T("nightrun.battle.hit_limit_floor", v.FirstPct, v.Limit) : "")
                + (mul ? DodgeMul(v.DodgePct) : "");
            var r = new RowTake(v.Rows);
            int pain = -r.Take("pain"), caffeine = -r.Take("caffeine"), ash = -r.Take("ash"), daze = -r.Take("daze"), mag = -r.Take("mag"), part = -r.Take("part"),
                dazzle = r.Take("dazzle"), luck = r.Take("luck"), night = -r.Take("nightblind"), handBonus = r.Take("hand"), smoke = r.Take("smoke");
            r.Take("needs");
            r.Take("kick");
            return Loc.T("nightrun.battle.hit_gun", v.Base)
                + (pain > 0 ? Loc.T("nightrun.battle.hit_pain", pain) : "")
                + (caffeine > 0 ? Loc.T("nightrun.battle.hit_caffeine", caffeine) : "")
                + (ash > 0 ? Loc.T("nightrun.battle.hit_ash", ash) : "")
                + NeedsParts()
                + (daze > 0 ? Loc.T("nightrun.battle.hit_daze", daze) : "")
                + (mag > 0 ? Loc.T("nightrun.skill.hit_mag", mag) : "")
                + (v.AimBonus > 0 ? Loc.T("nightrun.battle.hit_aim", v.AimBonus, _b.AimMulText(Math.Max(1, v.AimStacks))) : "")
                + (part > 0 ? Loc.T("nightrun.part.hit_part", Loc.T(BodyParts.Of(v.Part).NameKey), part) : "")
                + (dazzle > 0 ? Loc.T("nightrun.skill.hit_dazzle", dazzle) : "")
                + LuckPart(luck)
                + (night > 0 ? Loc.T("nightrun.perk.hit_nightblind", night) : "")
                + (handBonus != 0 ? Loc.T("nightrun.skill.hit_hand", Ui.Signed(handBonus)) : "")
                + (smoke > 0 ? Loc.T("nightrun.battle.hit_smoke", smoke) : "")
                + (v.VolleyPenalty > 0 ? Loc.T("nightrun.skill.hit_volley", v.VolleyPenalty) : "")
                + (v.WatchPenalty > 0 ? Loc.T("nightrun.skill.hit_watch", v.WatchPenalty) : "")
                + RestParts(r)
                + (v.RecoilNow > 0 ? Loc.T("nightrun.battle.hit_recoil", v.RecoilNow) : "")
                + (v.CapPenalty > 0 ? Loc.T("nightrun.battle.hit_cap", v.CapPenalty) : "")
                + RangePart(v)
                + (v.Spill > 0 ? Loc.T("nightrun.part.hit_spill", v.Spill) : "")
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
            if (v.RangeCapped && v.CapPenalty == 0) return Loc.T("nightrun.battle.hit_range_capped", v.Distance, -v.RangePenalty, _b.MyHitCap);
            if (v.RangePenalty > 0) return Loc.T("nightrun.battle.hit_range", v.Distance, v.RangePenalty);
            return v.RangePenalty < 0 ? Loc.T("nightrun.battle.hit_range_close", v.Distance, -v.RangePenalty) : "";
        }


        private static string BlockRow(ShotPreview v)
        {
            return Shown.T("nightrun.battle.row_blocked", Name(v.BlockerId), Shown.A(ShownItem.HitRow, v.BlockPct, tag: "block", on: v.BlockerId));
        }


        private static void DrawPeek(Unit p, ShotPreview v)
        {
            if (!v.Peek) return;
            Vector2 s0 = Center(p.Pos), s1 = Center(v.From);
            float inset = Mathf.Round(_cell * 0.10f);
            Color pc = new Color(1f, 1f, 1f, 0.6f);
            Ui.Line(_aimLayer, s0.x, s0.y, s1.x, s1.y, 2f, pc);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(s0, s1));
            Ui.Frame(_aimLayer, _ox + v.From.X * _cell + inset, _oy + v.From.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, pc);
        }


        private static void DrawAimLine(ShotPreview v, Pos at, bool canFire)
        {
            Vector2 a = Chest(v.From), b = Chest(at);
            Color line = canFire ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.7f, 0.7f, 0.7f, 0.45f);
            Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, line);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));
            Ui.Box(_aimLayer, b.x - 4f, b.y - 4f, 8f, 8f, line);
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


            AttackWay way = WayOf(t);
            int zgun = ZapGunHand();
            if (way == AttackWay.Zap)
            {

                AimNumber aim = OddsOn(t);
                ActionQuote zq = PlayScreen.Asked.Quote(Mine(BattleAction.Zap(zgun, t.Id)));
                int zc = zq.Allowed ? zq.Ap : zq.Need;
                Shown.Open("zap", Mine(BattleAction.Zap(zgun, t.Id)));
                string zno = WhyText.Say(WhySay.ZapBadge, zq.Why, (Func<int>)(() => Shown.Put(ShownItem.Distance, zq.Need)));
                if (zno != null) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), zno, Ui.Dim);
                else if (!zq.Allowed && !zq.ShortOfAp) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), WhyText.Short(zq, BattleAction.Zap(zgun, t.Id)), Ui.Dim);
                else
                {
                    Shown.Put(ShownItem.Ap, zc);
                    string zap = menuAtk ? Loc.T("nightrun.battle.badge_menu_ap", zc) : picked ? Loc.T("nightrun.battle.badge_confirm_ap", zc) : Loc.T("nightrun.battle.badge_pick_ap", zc);
                    HpAim(BattleAction.Zap(zgun, t.Id), t.Id);
                    Badge(t.Pos, Loc.T("nightrun.battle.badge_zap", Shown.Put(ShownItem.Hit, aim.Chance, on: t.Id)), zap, ChanceColor(aim.Chance));
                }
                return;
            }
            int gun = GunHand();
            string why = null;
            bool canShoot = gun >= 0 && CanDo(BattleAction.Shoot(gun, t.Id), out why);




            MeleeOdds mo = _b.PreviewMelee(t, MeleeHand());
            if (way == AttackWay.Melee)
            {

                string mwhy;
                string mno = CanDo(BattleAction.Melee(MeleeHand(), t.Id), out mwhy) ? null : WhyText.Say(WhySay.MeleeBadge, mwhy);
                if (mno != null)
                {
                    Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), mno, Ui.Dim);
                    return;
                }
                int mc = _b.MeleeCost(_b.WeaponInHand(MeleeHand()));
                Shown.Open("melee", Mine(BattleAction.Melee(MeleeHand(), t.Id)));
                Shown.Put(ShownItem.Ap, mc);
                string small = menuAtk ? Loc.T("nightrun.battle.badge_menu_ap", mc)
                    : (picked ? Loc.T("nightrun.battle.badge_confirm_ap", mc) : Loc.T("nightrun.battle.badge_pick_ap", mc));

                small = Loc.T("nightrun.battle.badge_damage", Shown.Put(ShownItem.Damage, mo.Written, on: t.Id)) + Loc.T("nightrun.battle.badge_hint_part", small);
                HpAim(BattleAction.Melee(MeleeHand(), t.Id), t.Id);
                MeleeBadge(t, mo, MeleeHand(), Loc.T("nightrun.battle.badge_melee", Shown.Put(ShownItem.Hit, mo.Chance, on: t.Id)), small, ChanceColor(mo.Chance), BrittleRows(mo), null);
                return;
            }
            if (way == AttackWay.Charge)
            {




                if (!DrawChargeAt(t, MeleeHand(), picked, menuAtk)) Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), Loc.T("nightrun.battle.badge_cannot_attack_why"), Ui.Dim);
                return;
            }

            string shotNo = WhyText.Say(WhySay.ShotBadge, why);
            if (shotNo != null)
            {
                Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_shoot"), shotNo, Ui.Dim);
                return;
            }

            ShotPreview v = OddsOn(t).Shot;
            Shown.Open("gun", Mine(BattleAction.Shoot(gun, t.Id)));
            DrawPeek(p, v);
            if (!v.Visible)
            {
                Vector2 a = Chest(v.From), wall = Chest(v.BlockedAt);
                Ui.Line(_aimLayer, a.x, a.y, wall.x, wall.y, 2f, new Color(Ui.Bad.r, Ui.Bad.g, Ui.Bad.b, 0.9f));
                _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, wall));
                Badge(v.BlockedAt, Loc.T("nightrun.battle.los_blocked"), Loc.T("nightrun.battle.badge_cannot_shoot"), Ui.Bad);
                return;
            }

            DrawAimLine(v, t.Pos, canShoot);
            if (v.ShieldId > 0) ShieldFrame(v.ShieldId);

            string second;
            if (!canShoot) second = RefusedShort(BattleAction.Shoot(gun, t.Id));
            else

                second = (v.Shots > 1 ? Shown.T("nightrun.battle.badge_damage_shots", Shown.A(ShownItem.Damage, v.Damage, on: t.Id), Shown.A(ShownItem.Shots, v.Shots))
                                      : Loc.T("nightrun.battle.badge_damage", Shown.Put(ShownItem.Damage, v.Written, on: t.Id)))
                    + (v.Rounds != AmmoKind.Standard ? Loc.T("nightrun.battle.badge_ammo", AmmoKeys.Name(v.Rounds)) : "");


            Shown.Put(ShownItem.Hit, v.Chance, on: t.Id);
            if (canShoot) HpAim(BattleAction.Shoot(gun, t.Id), t.Id);
            if (canShoot && v.Gun == GunState.Ready) GunBadge(t, gun, v, second, ChanceColor(v.Chance));
            else Badge(t.Pos, Loc.T("nightrun.battle.badge_hit", v.Chance), second, canShoot && !v.NeedsBolt ? ChanceColor(v.Chance) : Ui.Dim);
        }








        private static void DrawMovePreview(Pos dest)
        {

            BattleAction move = MoveTo(dest);
            WalkPreview w = PlayScreen.Asked.PreviewWalk(move, GunHand());
            if (!w.Quote.Allowed) return;
            _alertPv = w.Alert;
            int gun = w.Gun;

            Shown.Open("drop", move, gun >= 0 ? gun : MeleeHand());
            Shown.Put(ShownItem.Cells, w.Arrives ? 1 : 0, "", "arrive");

            var hit = new List<Func<string>>();
            var short_ = new List<Func<string>>();
            var hitZap = new List<Func<string>>();
            var shortZap = new List<Func<string>>();
            int needAp = 0, needZap = 0;
            var threat = new List<Func<string>>();
            var spotted = new List<string>();
            var looking = new List<string>();
            var goFirst = new List<string>();
            var shotAt = new List<Func<string>>();
            var covered = new List<string>();
            var cardMiss = new List<string>();
            int coverCut = 0;
            foreach (FoeAfterWalk f in w.Foes)
            {
                Unit u = _b.Find(f.UnitId);
                if (u == null) continue;
                string name = Name(f.UnitId);
                if (f.Spots) spotted.Add(name);
                if (f.Looks) looking.Add(name);
                if (f.GoesFirst) { goFirst.Add(name); continue; }
                if (!f.Hostile) continue;

                bool zap = gun < 0 && f.Zap;
                List<Func<string>> into = f.CanHit ? (zap ? hitZap : hit) : f.ApNeed > 0 ? (zap ? shortZap : short_) : null;
                if (f.ApNeed > 0 && zap) needZap = needZap == 0 ? f.ApNeed : Math.Min(needZap, f.ApNeed);
                else if (f.ApNeed > 0) needAp = needAp == 0 ? f.ApNeed : Math.Min(needAp, f.ApNeed);
                if (into != null && f.YourShot.HasValue)
                {
                    ShotPreview v = f.YourShot.Value;
                    int id = f.UnitId;
                    string tag = zap ? "zap" : "yours";
                    into.Add(() => Shown.T("nightrun.battle.name_pct", name, Shown.A(ShownItem.Hit, v.Chance, tag: tag, on: id)));
                    Vector2 a = Chest(v.From), b = Chest(u.Pos);
                    Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, new Color(1f, 1f, 1f, f.CanHit ? 0.35f : 0.15f));
                }
                else if (into != null) into.Add(() => name);
                if (f.Reaches)
                {
                    ShotPreview? his = f.HisShot;
                    ShotTaken taken = f.Taken;
                    threat.Add(u.Intent.Card != CardKind.None ? (Func<string>)(() => CardThreatLabel(u, name, his, taken)) : () => name);
                }
                else if (f.Misses) cardMiss.Add(name);
                if (f.Shoots && f.HisShot.HasValue)
                {
                    ShotPreview his = f.HisShot.Value;
                    int id = f.UnitId;
                    ShotTaken taken = f.Taken;
                    if (taken.All) shotAt.Add(() => Loc.T("nightrun.battle.name_taken", name, Name(taken.Id.Value)));
                    else shotAt.Add(() => his.Grenade ? Loc.T("nightrun.battle.name_grenade", name) : Shown.T("nightrun.battle.name_pct", name, Shown.A(ShownItem.Hit, his.Chance, tag: "his", on: id)));
                }
                if (f.CoverCut > 0) { covered.Add(name); coverCut = Math.Max(coverCut, f.CoverCut); }
            }
            if (w.InPool != null) threat.Add(() => GroundName(w.InPool.Value));
            if (w.HoleBites) threat.Add(() => Loc.T("nightrun.battle.mp_hole"));

            var lines = new List<KeyValuePair<string, Color>>();
            lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_ap_left", Shown.Put(ShownItem.ApLeft, w.ApLeft)), Ui.Ink));
            if (!w.Arrives) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_stop_short"), Ui.Warn));
            else if (w.MayFall) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_may_fall"), Ui.Bad));
            lines.AddRange(AlertPreviewLines(_alertPv));
            if (w.InHood) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.cartel.mp_hood"), BeatOn));

            if (w.DisengageAp > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_disengage", Shown.Put(ShownItem.Ap, w.DisengageAp, tag: "disengage")), Ui.Warn));
            if (hit.Count > 0)
                lines.Add(new KeyValuePair<string, Color>(Loc.T(gun >= 0 ? "nightrun.battle.mp_can_shoot" : "nightrun.battle.mp_can_melee", Join(hit)), Ui.Cyan));
            if (short_.Count > 0)
                lines.Add(new KeyValuePair<string, Color>(Shown.T(gun >= 0 ? "nightrun.battle.mp_can_shoot_noap" : "nightrun.battle.mp_can_melee_noap", Join(short_), Shown.A(ShownItem.Ap, needAp, tag: "after")), Ui.Dim));
            if (hitZap.Count > 0)
                lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_can_shoot", Join(hitZap)), Ui.Cyan));
            if (shortZap.Count > 0)
                lines.Add(new KeyValuePair<string, Color>(Shown.T("nightrun.battle.mp_can_shoot_noap", Join(shortZap), Shown.A(ShownItem.Ap, needZap, tag: "afterzap")), Ui.Dim));
            if (hit.Count == 0 && short_.Count == 0 && hitZap.Count == 0 && shortZap.Count == 0 && w.AnyFoe && !w.AnyGoesFirst && _b.MyFights)
                lines.Add(new KeyValuePair<string, Color>(gun >= 0 ? Loc.T("nightrun.battle.mp_no_shoot") : Loc.T("nightrun.battle.mp_no_adjacent"), Ui.Dim));
            if (goFirst.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_goes_first", Join(goFirst)), Ui.Warn));
            if (threat.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_threat", Join(threat)), Ui.Bad));
            TakenLines(w, lines);
            if (cardMiss.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.card.mp_miss", Join(cardMiss)), Ui.Dim));
            if (shotAt.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_shot_at", Join(shotAt)), Ui.Bad));
            if (w.Safe) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_safe"), Ui.Good));
            if (w.AnyGun)
                lines.Add(covered.Count > 0
                    ? new KeyValuePair<string, Color>(Shown.T("nightrun.battle.mp_cover", Join(covered), Shown.A(ShownItem.HitRow, coverCut)), Ui.Good)
                    : new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_no_cover"), Ui.Dim));
            if (spotted.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_spotted", Join(spotted)), Ui.Warn));
            if (looking.Count > 0) lines.Add(new KeyValuePair<string, Color>(Loc.T("nightrun.battle.mp_looking", Join(looking)), Ui.Warn));
            var dev = new List<string>();
            foreach (KeyValuePair<string, Color> l in lines) dev.Add(l.Key);
            DevMovePreviewText = string.Join(" / ", dev.ToArray());

            var keep = KeepScene();
            foreach (Pos c in PlayScreen.Asked.RouteOf(move)) Keep(keep, c, WHovered);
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
            if (HoverTags != null) _ponderBar = new HoldBar(_boxLayer, x, y + h, w);
        }

        private static HoldBar _ponderBar;


        internal static void PonderBar(float fill) { _ponderBar.Set(fill); }


        internal static Rect? DevHoverBoxRect;


        internal static bool DevTipInside(Rect r) { return r.xMin >= VLeft && r.yMin >= VTop && r.xMax <= VLeft + AreaW && r.yMax <= VBar; }













        private static void PlaceBox(Pos at, float w, float h, Dictionary<Pos, float> keep, out float x, out float y)
        {
            PlaceBoxScored(at, w, h, keep, out x, out y);
        }






        private static float PlaceBoxScored(Pos at, float w, float h, Dictionary<Pos, float> keep, out float x, out float y)
        {
            const float gap = 8f;
            float cell = OnCell, gx = On(_ox), gy = On(_oy);
            float cx = gx + at.X * cell, cy = gy + at.Y * cell;
            float minY = VTop + 2f, maxY = Mathf.Max(minY, VBar - h - 4f), maxX = Mathf.Max(VLeft + 2f, VLeft + AreaW - w - 2f);
            float c2 = cell * cell;
            float best = float.MaxValue, bx = 0f, by = 0f;
            Rect anchor = new Rect(cx, cy - cell * PeopleHead, cell, cell * (1f + PeopleHead));
            var hard = new List<Rect>();
            foreach (Rect q in PeopleRects()) hard.Add(Grow(On(q), 3f));
            if (_badgeRect.HasValue) hard.Add(Grow(_badgeRect.Value, 3f));
            if (_menu != null && _menuRect.HasValue) hard.Add(Grow(_menuRect.Value, 3f));

            foreach (Rect q in HudRectsOnMap()) hard.Add(Grow(q, 3f));
            var tags = new List<Rect>();
            foreach (Rect q in _tagRects) tags.Add(Grow(On(q), 2f));
            var segs = new List<KeyValuePair<Vector2, Vector2>>();
            foreach (KeyValuePair<Vector2, Vector2> s in _lineSegs) segs.Add(new KeyValuePair<Vector2, Vector2>(On(s.Key), On(s.Value)));
            foreach (KeyValuePair<Vector2, Vector2> s in _aimSegs) segs.Add(new KeyValuePair<Vector2, Vector2>(On(s.Key), On(s.Value)));
            float Score(float tx, float ty, float tie)
            {
                Rect box = new Rect(tx, ty, w, h);
                float dx = Mathf.Max(0f, Mathf.Max(anchor.xMin - box.xMax, box.xMin - anchor.xMax));
                float dy = Mathf.Max(0f, Mathf.Max(anchor.yMin - box.yMax, box.yMin - anchor.yMax));
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / cell;

                if (dist * DistW + tie >= best) return best;
                float pressed = 0f;
                foreach (Rect q in hard) pressed += Overlap(box, q);
                if (pressed / c2 * WPress + dist * DistW + tie >= best) return best;
                float soft = 0f;
                foreach (Rect q in tags) soft += Overlap(box, q) / c2 * WTag;
                foreach (KeyValuePair<Vector2, Vector2> s in segs) soft += SegInside(s.Key, s.Value, box) / cell * WLine;
                float cover = soft * c2;
                if (keep != null)
                    foreach (KeyValuePair<Pos, float> kv in keep)
                    {
                        float kx = gx + kv.Key.X * cell, ky = gy + kv.Key.Y * cell;
                        float ox = Mathf.Min(tx + w, kx + cell) - Mathf.Max(tx, kx), oy = Mathf.Min(ty + h, ky + cell) - Mathf.Max(ty, ky);
                        if (ox <= 0f || oy <= 0f) continue;
                        cover += ox * oy * kv.Value;
                    }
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
                float s = ring * cell;
                float[] xs = { cx + cell + gap + s, cx - w - gap - s, cx, cx, cx + cell + gap + s, cx - w - gap - s, cx + cell + gap + s, cx - w - gap - s };
                float[] ys = { cy, cy, cy - h - gap - s, cy + cell + gap + s, cy - h - gap - s, cy - h - gap - s, cy + cell + gap + s, cy + cell + gap + s };
                for (int i = 0; i < xs.Length; i++) Try(xs[i], ys[i], (ring * 8 + i) * 0.001f);
            }

            float stepS = Mathf.Max(16f, Mathf.Round(cell * 0.5f));
            for (float ty = minY; ty <= maxY + stepS - 1f; ty += stepS)
                for (float tx = 2f; tx <= maxX + stepS - 1f; tx += stepS)
                    Try(Mathf.Min(tx, maxX), Mathf.Min(ty, maxY), 0.02f);


            var exs = new List<float> { anchor.xMax + gap, anchor.xMin - w - gap, cx, cx + cell - w, VLeft + 2f, maxX };
            var eys = new List<float> { anchor.yMax + gap, anchor.yMin - h - gap, cy, cy + cell - h, minY, maxY };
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
                if (u == _b.Player || u.IsAlly && u.Down) continue;
                if (u.IsAlly) { Keep(keep, u.Pos, WScene); Keep(keep, new Pos(u.Pos.X, u.Pos.Y - 1), WScene); continue; }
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
                {
                    Pos c = new Pos(gx, gy);
                    DroppedCrate crate;
                    if (_b.IsShelf(c)) Keep(keep, new Pos(c.X, c.Y - 1), WScene);
                    if (g.Get(c) == Terrain.HalfCover || _b.IsShelf(c) || _b.GateCardAt(c) || DroppedCrateAt(c, out crate)) Keep(keep, c, WScene);
                }

            foreach (Trap t in _b.Traps) Keep(keep, t.Pos, WScene);
            foreach (Trap t in _b.FoeTraps) Keep(keep, t.Pos, WScene);
            foreach (PoolsState.Pool p in PoolsState.All(_b))
                if (p.Kind.Form != GroundForm.Patch) foreach (Pos c in p.Cells) Keep(keep, c, WScene);
            foreach (Hole h in _b.Holes) if (h.Pending) Keep(keep, h.Pos, WPath);
            Keep(keep, _b.Entry, WScene);
            if (_b.HasExit) Keep(keep, _b.Exit, WScene);
            if (_b.HasBackDoor) Keep(keep, _b.BackDoor, WScene);
            return keep;
        }


        private static string Join(List<string> names)
        {
            string sep = Loc.T("nightrun.battle.list_sep");
            if (names.Count <= 3) return string.Join(sep, names.ToArray());
            return Loc.T("nightrun.battle.join_more", names[0] + sep + names[1] + sep + names[2], Shown.Put(ShownItem.Count, names.Count));
        }





        private static string Join(List<Func<string>> items)
        {
            var names = new List<string>(items.Count);
            for (int i = 0; i < items.Count; i++) names.Add(items.Count <= 3 || i < 3 ? items[i]() : "");
            return Join(names);
        }


        private static Rect? _infoRect;



        private static void InfoBox(Pos at, List<KeyValuePair<string, Color>> lines, Dictionary<Pos, float> keep)
        {


            const float minW = 330f, maxW = 480f, pad = 8f, lh = 22f, size = 15f;
            int sealFrom = _boxLayer.childCount;
            TextMeshProUGUI probe = Ui.Text(_boxLayer, 0f, 0f, maxW, 600f, size, TextAlignmentOptions.TopLeft, Ui.Ink, "字");
            float need = 0f;
            for (int i = 0; i < lines.Count; i++) need = Mathf.Max(need, probe.GetPreferredValues(lines[i].Key, 10000f, 0f).x);

            float w = Mathf.Clamp(Mathf.Ceil(need) + 2f * pad + 4f, lines.Count > 1 ? minW : 0f, maxW), tw = w - 2f * pad;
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
            _infoRect = new Rect(x, y, w, h);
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
            Shown.Seal(_boxLayer, sealFrom);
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
