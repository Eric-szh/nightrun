using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{








    internal static partial class BattleView
    {



        private static RectTransform _skillRoot;
        private static string _skillSig;
        private static readonly List<KeyValuePair<SkillRow, UiButton>> _skillBtns = new List<KeyValuePair<SkillRow, UiButton>>();
        private static readonly List<Func<string>> _skillTips = new List<Func<string>>();
        private const int BarRowMax = 5;
        private const float SkillAreaW = 386f;
        private const float BarRowStep = HandRowH + 8f;
        private static bool _heroTwoRows;
        private const float SkillGroupGap = 16f;
        private static float _skillRight, _skillStep, _skillW;
        private const float SkillGroupPad = 4f, GroupEdge = 2f + SkillGroupPad, BarStep = BarIconW + 8f;




        private const bool SkillIconRust = true;

        private static int _trapMode;
        private static Pos? _trapPick;

        private static int _reactGunHand = -1;

        private static readonly Color TintPick = new Color(0.42f, 0.80f, 0.95f, 0.30f);

        private static readonly Color TrapSprungTint = new Color(0.55f, 0.52f, 0.58f, 1f);

        private enum SkillRow { Watch, Retaliate, Dazzle, SetTrap, TakeTrap, Pry, Volley, TwinStrike, Cqb, Breathe, Guard, Sprint, Repair,

            Laser,

            HandShot,

            Light,

            Knock,

            PowerShock }


        private const int SkillPickPry = 4, SkillPickCqb = 5, SkillPickVolley = 6, SkillPickTwin = 7;

        private const int SkillPickCharge = 8;

        private const int SkillPickLight = 9;

        private const int SkillPickHandShot = 10;

        private const int SkillPickKnock = 11;

        private const int SkillPickSnipe = 12;

        private const int SkillPickPour = 13;

        private const int SkillPickPower = 14;
        private static Action _pourDone;
        internal static bool DevPouring { get { return _trapMode == SkillPickPour; } }


        internal static bool BeginPour(Action done)
        {
            if (!PlayScreen.Fighting) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(ItemKind.RubbingAlcohol))) return false;
            CloseMenu();
            ClearPending();
            _trapMode = SkillPickPour;
            _pourDone = done;
            _hint = Loc.T("nightrun.skill.pour_pick");
            ProbeLog.Line("[战斗] 酒精选人：能选 " + TrapCells().Count + " 人");
            Refresh(false);
            return true;
        }

        private static string PourWhy(string why)
        {
            string text = WhyText.Say(WhySay.PourPick, why, (Func<int>)(() => _b.PourAp)) ?? Loc.T("nightrun.skill.pour_target");
            return text + Loc.T("nightrun.skill.cancel_note");
        }







        private static int ChargeHand()
        {
            for (int k = 0; k < 2; k++)
            {
                int h = k == 0 ? _hand : 1 - _hand;
                WeaponSpec w = _b.WeaponInHand(h);
                if (w != null && w.IsMelee && !w.IsGun) return h;
            }
            return -1;
        }





        private static BattleAction ChargeActionFor(Unit u, out bool ok) { return NearestCharge(ChargeHand(), u, out ok); }


        private static BattleAction NearestCharge(int hand, Unit u, out bool ok)
        {
            string why;
            BattleAction best = default(BattleAction), first = default(BattleAction);
            bool have = false, haveFirst = false;
            int bestD = int.MaxValue;
            foreach (Pos c in _b.ChargeAround(u.Pos))
            {
                BattleAction a = BattleAction.Charge(hand, u.Id, c);
                if (!haveFirst) { first = a; haveFirst = true; }
                if (!CanDo(a, out why)) continue;
                int d = _b.Grid.Distance(_b.Player.Pos, a.Cell);
                if (!have || d < bestD) { best = a; bestD = d; have = true; }
            }
            ok = have;
            return have ? best : first;
        }








        private static List<BattleAction> ChargeLandings(int hand, Unit u)
        {
            var list = new List<BattleAction>();
            if (u == null || _b == null) return list;
            string why;
            foreach (BattleAction a in _b.ChargeActions(hand, u))
                if (CanDo(a, out why)) list.Add(a);
            return list;
        }




        private static Unit ChargeTarget(out int hand)
        {
            hand = -1;
            if (_b == null || _b.Player == null) return null;
            if (_trapMode == SkillPickCharge)
            {
                if (!_trapPick.HasValue) return null;
                Unit u = _b.UnitAt(_trapPick.Value);
                if (u == null || u.IsAlly || (u.Down && !u.Captive)) return null;
                hand = ChargeHand();
                return u;
            }
            if (_trapMode != 0 || _fanAim) return null;
            Unit t = PendingTarget();
            if (t == null || t.IsAlly || GunHand() >= 0 || ZapGunHand() >= 0 || _b.MyMeleeReaches(MeleeHand(), t)) return null;
            hand = MeleeHand();
            return t;
        }


        private static bool WouldCharge(Unit t)
        {
            return _b != null && t != null && GunHand() < 0 && ZapGunHand() < 0 && !_b.MyMeleeReaches(MeleeHand(), t);
        }


        private static bool ChargeLandingAt(Pos p, out BattleAction a)
        {
            a = default(BattleAction);
            int hand;
            Unit t = ChargeTarget(out hand);
            if (t == null) return false;
            foreach (BattleAction c in ChargeLandings(hand, t))
                if (c.Cell == p) { a = c; return true; }
            return false;
        }


        private static bool ChargeCellClick(Pos p)
        {
            BattleAction a;
            if (!ChargeLandingAt(p, out a)) return false;
            ProbeLog.Line("[战斗] " + Loc.T("nightrun.battle.btn_charge") + "：选的落脚格 (" + a.Cell.X + "," + a.Cell.Y + ")，" + Name(a.TargetId));
            CloseMenu();
            ClearPending();
            Do(a, Loc.T("nightrun.skill.why_fail"));
            return true;
        }






        private static bool IsChargeFoe(Unit u)
        {
            return IsButtonFoe(u) || (u != null && !u.IsAlly && !u.Down && u.Mood == Mood.Unaware);
        }


        private static string ChargeWhy()
        {
            if (_b == null || _b.Player == null) return Loc.T("nightrun.battle.charge_none");
            if (_b.BothHandsOnGun) return Loc.T("nightrun.battle.charge_twohand");
            if (_b.MySkillUsedUp(ActionType.Charge)) return ChargeCostWhy("used");
            string shortWhy = null;
            foreach (Unit u in _b.Units)
            {
                if (!IsChargeFoe(u)) continue;
                bool ok;
                BattleAction a = ChargeActionFor(u, out ok);
                if (ok) return null;
                ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
                if (q.ShortOfPoints) shortWhy = q.Why;
            }
            return ChargeCostWhy(shortWhy) ?? Loc.T("nightrun.battle.charge_none");
        }


        private static string ChargeCostWhy(string why)
        {
            return WhyText.Say(WhySay.ChargeCost, why, ChargeCostArgs());
        }


        private static object[] ChargeCostArgs()
        {
            return new object[] { (Func<int>)(() => _b.MyGripCost), (Func<int>)(() => _b.MyChargeAp),
                                  (Func<int>)(() => _b.CostOf(ActionType.Charge).Stamina), (Func<int>)(() => _b.MyStaminaLack(_b.CostOf(ActionType.Charge).Stamina)) };
        }


        private static string ChargeTip()
        {
            return Loc.T("nightrun.battle.charge_tip", _b.MyChargeAp, _b.ChargeCellsOf(_b.Player), KeyBinds.Name(KeyBinds.Charge), _b.CostOf(ActionType.Charge).Stamina, _b.Cfg.ChargeRunupCells, _b.Cfg.ChargeRunupPct);
        }


        private static string ChargeBtnTip()
        {
            return BtnTip(ChargeTip(), _trapMode == SkillPickCharge ? null : ChargeWhy());
        }


        private static void OnChargeButton()
        {
            if (_b == null || _b.IsOver || _playing) return;
            if (_trapMode == SkillPickCharge) { Cancel(); return; }
            string why = ChargeWhy();
            ProbeLog.Try("记冲锋选人", () => LogChargeWho(why));
            if (why != null) { _hint = why; Refresh(false); return; }
            CloseMenu();
            ClearPending();
            _trapMode = SkillPickCharge;
            _hint = Loc.T("nightrun.battle.charge_pick", _b.MyChargeAp, _b.ChargeCellsOf(_b.Player), _b.CostOf(ActionType.Charge).Stamina);
            ProbeLog.Line("[战斗] 冲锋选人：能冲 " + TrapCells().Count + " 人");
            Refresh(false);
        }


        private static string ChargePickWhy(Unit u, string why)
        {
            ProbeLog.Line("[判定] 冲锋选 " + Name(u.Id) + " 不成立：" + (!IsChargeFoe(u) ? "不是冲锋对象（" + u.Mood + "）" : "原因 " + why));
            if (!IsChargeFoe(u)) return Loc.T("nightrun.battle.charge_notfoe", Name(u.Id)) + Loc.T("nightrun.skill.cancel_note");
            string cost = WhyText.Say(WhySay.ChargePick, why, ChargeCostArgs());
            if (cost != null) return cost + Loc.T("nightrun.skill.cancel_note");
            return Loc.T("nightrun.battle.charge_unreachable", Name(u.Id)) + Loc.T("nightrun.skill.cancel_note");
        }


        private static void DrawChargePreview(Unit picked)
        {
            Unit t = picked;
            bool isPicked = t != null;
            if (t == null && _hoverX >= 0)
            {
                Unit h = _b.UnitAt(new Pos(_hoverX, _hoverY));
                if (h != null && TrapCells().Contains(h.Pos)) t = h;
            }
            if (t == null || t.IsAlly || t.Down) return;
            if (isPicked) Marker(t.Pos, "nr_icon_act_charge", 0.30f);
            DrawChargeAt(t, ChargeHand(), isPicked, false);
        }







        private static bool DrawChargeAt(Unit t, int hand, bool picked, bool menuAtk)
        {
            bool ok;
            BattleAction a = NearestCharge(hand, t, out ok);
            if (!ok) return false;
            float inset = Mathf.Round(_cell * 0.10f);
            Color col = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.9f);
            bool chose = false;
            int liveHand;
            if (ChargeTarget(out liveHand) == t)
            {
                BattleAction hv;
                if (_hoverX >= 0 && ChargeLandingAt(new Pos(_hoverX, _hoverY), out hv)) { a = hv; chose = true; }
                Color thin = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.45f);
                foreach (BattleAction c in ChargeLandings(liveHand, t))
                    if (c.Cell != a.Cell) Ui.Frame(_aimLayer, _ox + c.Cell.X * _cell + inset, _oy + c.Cell.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 1f, thin);
            }
            Vector2 from = Center(_b.Player.Pos), to = Center(a.Cell);
            Ui.Line(_aimLayer, from.x, from.y, to.x, to.y, 2f, col);
            Ui.Frame(_aimLayer, _ox + a.Cell.X * _cell + inset, _oy + a.Cell.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, chose ? 3f : 2f, col);

            ChargePreview pv = _b.PreviewCharge(a);
            MeleeOdds mo = pv.Odds;
            Shown.Open("charge", Mine(a));
            var rows = new List<string>();
            ChargeWaylayRow(a.Cell, t.Id, rows);
            if (pv.Ok)
            {
                if (pv.Spotted != null && pv.Spotted.Count > 0)
                {
                    var names = new List<string>();
                    foreach (int id in pv.Spotted) names.Add(Name(id));
                    rows.Add("<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Bad) + ">" + Loc.T("nightrun.battle.mp_spotted", Join(names)) + "</color>");
                }
                _alertPv = pv.Alert;
                foreach (KeyValuePair<string, Color> l in AlertPreviewLines(pv.Alert))
                    rows.Add("<color=#" + ColorUtility.ToHtmlStringRGB(l.Value) + ">" + l.Key + "</color>");
            }
            Shown.Arg cAp = Shown.A(ShownItem.Ap, _b.MyChargeAp), cSt = Shown.A(ShownItem.Stamina, _b.CostOf(ActionType.Charge).Stamina);
            string hint = chose ? Shown.T("nightrun.battle.badge_charge_cell", cAp, cSt) : menuAtk ? Shown.T("nightrun.battle.badge_menu_ap", cAp)
                    : picked ? Shown.T("nightrun.battle.badge_charge_confirm", cAp, cSt) : Shown.T("nightrun.battle.badge_charge_pick", cAp, cSt);

            _badgeKeep = new Rect(_ox + a.Cell.X * _cell, _oy + a.Cell.Y * _cell, _cell, _cell);

            _badgeKeepMore.Clear();
            if (ChargeTarget(out liveHand) == t)
                foreach (BattleAction c in ChargeLandings(liveHand, t))
                    if (c.Cell != a.Cell) _badgeKeepMore.Add(new Rect(_ox + c.Cell.X * _cell, _oy + c.Cell.Y * _cell, _cell, _cell));
            if (!pv.Ok)
                Badge(t.Pos, Loc.T("nightrun.battle.badge_cannot_attack"), hint, Ui.Dim, rows.ToArray());
            else
            {
                if (mo.Breaks) rows.Add(BrittleRow(mo));
                if (pv.Runup) rows.Add(Loc.T("nightrun.battle.charge_row_runup", Shown.Put(ShownItem.HitRow, _b.Cfg.ChargeRunupPct)));
                string small = Loc.T("nightrun.battle.badge_damage", Shown.Put(ShownItem.Damage, mo.Sneak ? mo.SneakDamage : mo.Damage, on: t.Id)) + Loc.T("nightrun.battle.badge_hint_part", hint);
                MeleeBadge(t, mo, a.Hand, Loc.T("nightrun.battle.badge_charge", Shown.Put(ShownItem.Hit, mo.Chance, on: t.Id)), small, ChanceColor(mo.Chance), rows,
                    mo.Sneak ? Loc.T("nightrun.battle.charge_row_sneak", (_b.MeleeSneakPct(_b.WeaponInHand(a.Hand)) / 100f).ToString("0.##")) : null);
            }
            _badgeKeep = null;
            _badgeKeepMore.Clear();
            return true;
        }

        private static int _dualFirst = -1;

        private static int _dualHand = -1;

        private static int _strikeHand = -1;






        private static List<SkillRow> SkillRows()
        {
            var rows = new List<SkillRow>();
            if (_b == null || _b.Player == null) return rows;
            if (_b.LightHand(_hand)) rows.Add(SkillRow.Light);
            if (_b.KnockHand(_hand)) rows.Add(SkillRow.Knock);
            if (MeleeMods.HasPowerShock(_b.WeaponInHand(_hand))) rows.Add(SkillRow.PowerShock);
            if (_b.WatchHandFor(_hand) >= 0) rows.Add(SkillRow.Watch);
            if (_b.CounterHandFor(_hand) >= 0) rows.Add(SkillRow.Retaliate);
            if (_b.GuardHandFor() >= 0) rows.Add(SkillRow.Guard);
            if (_b.MyLight) rows.Add(SkillRow.Dazzle);
            if (_b.PryTool() >= 0) rows.Add(SkillRow.Pry);
            if (_b.LaserReady) rows.Add(SkillRow.Laser);
            if (_b.VolleyHands()) rows.Add(SkillRow.Volley);
            if (_b.TwinHands()) rows.Add(SkillRow.TwinStrike);
            int g, k;
            if (_b.CqbHands(out g, out k)) rows.Add(SkillRow.Cqb);
            if (_b.NoArmorWorn || _b.SprintBlockedByReinforced) rows.Add(SkillRow.Sprint);
            if (_b.MyHandBlade) rows.Add(SkillRow.HandShot);

            if (_b.MyArmorFixable) rows.Add(SkillRow.Repair);
            rows.Add(SkillRow.Breathe);
            if (_b.MyTraps > 0) { rows.Add(SkillRow.SetTrap); rows.Add(SkillRow.TakeTrap); }
            return rows;
        }


        private static ActionType? SkillAction(SkillRow r)
        {
            switch (r)
            {
                case SkillRow.Watch: return ActionType.Watch;
                case SkillRow.Retaliate: return ActionType.Retaliate;
                case SkillRow.Dazzle: return ActionType.Dazzle;
                case SkillRow.Pry: return ActionType.Pry;
                case SkillRow.Volley: return ActionType.Volley;
                case SkillRow.TwinStrike: return ActionType.TwinStrike;
                case SkillRow.Cqb: return ActionType.Cqb;
                case SkillRow.Breathe: return ActionType.Breathe;
                case SkillRow.Guard: return ActionType.Guard;
                case SkillRow.Sprint: return ActionType.Sprint;
                case SkillRow.Laser: return ActionType.Laser;
                case SkillRow.HandShot: return ActionType.HandShot;
                case SkillRow.Light: return ActionType.LightMelee;
                case SkillRow.Knock: return ActionType.KnockMelee;
                case SkillRow.PowerShock: return ActionType.PowerShock;
            }
            return null;
        }


        private static SkillCost CostOfRow(SkillRow r)
        {
            ActionType? t = SkillAction(r);
            if (t.HasValue)
            {
                SkillCost sc = _b.CostOf(t.Value, _hand);
                if (r == SkillRow.Sprint) sc.Ap += _b.MyGripCost;
                return sc;
            }
            if (r == SkillRow.Repair) return new SkillCost { Ap = _b.FixArmorCost, Stamina = 0 };
            return new SkillCost { Ap = r == SkillRow.SetTrap ? _b.TrapSetCost : _b.TrapTakeCost, Stamina = 0 };
        }

        private static int SkillAp(SkillRow r) { return CostOfRow(r).Ap; }

        private static string SkillName(SkillRow r)
        {
            switch (r)
            {
                case SkillRow.Watch: return Loc.T("nightrun.skill.watch");
                case SkillRow.Retaliate: return Loc.T("nightrun.skill.retaliate");
                case SkillRow.Dazzle: return Loc.T("nightrun.skill.dazzle");
                case SkillRow.SetTrap: return Loc.T("nightrun.skill.set_trap");
                case SkillRow.TakeTrap: return Loc.T("nightrun.skill.take_trap");
                case SkillRow.Pry: return Loc.T("nightrun.skill.pry");
                case SkillRow.Volley: return Loc.T("nightrun.skill.volley");
                case SkillRow.TwinStrike: return Loc.T("nightrun.skill.twin");
                case SkillRow.Cqb: return Loc.T("nightrun.skill.cqb");
                case SkillRow.Guard: return Loc.T("nightrun.skill.guard");
                case SkillRow.Sprint: return Loc.T("nightrun.skill.sprint");
                case SkillRow.Repair: return Loc.T("nightrun.skill.repair");
                case SkillRow.Laser: return Loc.T("nightrun.skill.laser");
                case SkillRow.HandShot: return Loc.T("nightrun.skill.hand_shot");
                case SkillRow.Light: return Loc.T("nightrun.skill.light");
                case SkillRow.Knock: return Loc.T("nightrun.skill.knock");
                case SkillRow.PowerShock: return Loc.T("nightrun.skill.power");
                default: return Loc.T("nightrun.skill.breathe");
            }
        }


        private static string SkillLabel(SkillRow r)
        {
            SkillCost c = CostOfRow(r);
            switch (r)
            {
                case SkillRow.Watch: return Loc.T("nightrun.skill.row_watch", c.Ap, c.Stamina);
                case SkillRow.Retaliate: return Loc.T("nightrun.skill.row_retaliate", c.Ap, c.Stamina);
                case SkillRow.Dazzle: return Loc.T("nightrun.skill.row_dazzle", c.Ap, c.Stamina);
                case SkillRow.SetTrap: return Loc.T("nightrun.skill.row_set_trap", c.Ap, _b.TrapsInHand);
                case SkillRow.TakeTrap: return Loc.T("nightrun.skill.row_take_trap", c.Ap);
                case SkillRow.Pry: return Loc.T("nightrun.skill.row_pry", c.Ap, c.Stamina);
                case SkillRow.Volley: return Loc.T("nightrun.skill.row_volley", c.Ap, c.Stamina);
                case SkillRow.TwinStrike: return Loc.T("nightrun.skill.row_twin", c.Ap, c.Stamina);
                case SkillRow.Cqb: return Loc.T("nightrun.skill.row_cqb", c.Ap, c.Stamina);
                case SkillRow.Guard: return Loc.T("nightrun.skill.row_guard", c.Ap);
                case SkillRow.Sprint: return Loc.T("nightrun.skill.row_sprint", c.Ap, c.Stamina);
                case SkillRow.Repair: return Loc.T("nightrun.skill.row_repair", c.Ap);
                case SkillRow.Laser: return Loc.T("nightrun.skill.row_laser", c.Ap, c.Stamina);
                case SkillRow.HandShot: return Loc.T("nightrun.skill.row_hand_shot", c.Ap);
                case SkillRow.Light: return Loc.T("nightrun.skill.row_light", c.Ap, c.Stamina);
                case SkillRow.Knock: return Loc.T("nightrun.skill.row_knock", c.Ap, c.Stamina);
                case SkillRow.PowerShock: return Loc.T("nightrun.skill.row_power", c.Ap, c.Stamina);
                default: return Loc.T("nightrun.skill.row_breathe", c.Ap);
            }
        }


        private static string HandWord(int h) { return h == 0 ? Loc.T("nightrun.run.left_hand") : Loc.T("nightrun.run.right_hand"); }


        private static string UtilityBladeName()
        {
            WeaponSpec w = _b != null ? _b.MyUtilityBlade : null;
            if (w == null) return null;
            foreach (GameItem it in GearWindow.UtilityItems()) if (it != null && it.identifier == w.Id) return it.name;
            return null;
        }


        private static string DazzleWhy(string why, string name, int need = -1)
        {
            return WhyText.Say(WhySay.Dazzle, why, name, SkillName(SkillRow.Dazzle),
                       (Func<int>)(() => Shown.Put(ShownItem.Ap, need >= 0 ? need : SkillAp(SkillRow.Dazzle), tag: "need")),
                       (Func<int>)(() => need >= 0 ? need : _b.MyGripCost),
                       (Func<object>)(() => StaminaWhy(SkillRow.Dazzle)),
                       (Func<int>)(() => need > 0 ? need : _b.Cfg.DazzleRange))
                   ?? Loc.T("nightrun.skill.why_dazzle_target");
        }


        private static HashSet<Pos> DazzleCells()
        {
            var set = new HashSet<Pos>();
            if (_b == null || _b.IsOver) return set;
            string why;
            foreach (Unit u in _b.Units)
                if (!u.IsAlly && !u.Down && CanDo(BattleAction.Dazzle(u.Id), out why)) set.Add(u.Pos);
            return set;
        }





        private static string DazzleRowWhy()
        {
            if (DazzleCells().Count > 0) return null;
            if (!_b.MyLight) return DazzleWhy("nolight", "");
            Unit near;
            ActionQuote pay, nearQ;
            if (!RowQuotes(u => BattleAction.Dazzle(u.Id), out near, out nearQ, out pay)) return null;
            if (near == null) return DazzleWhy("target", "");
            if (!pay.Allowed && pay.Why != null) return DazzleWhy(pay.Why, "", pay.Need);
            return DazzleWhy(nearQ.Why, Name(near.Id), nearQ.Need);
        }





        private static bool RowQuotes(Func<Unit, BattleAction> make, out Unit near, out ActionQuote nearQ, out ActionQuote pay)
        {
            near = null; nearQ = default(ActionQuote); pay = default(ActionQuote);
            int best = int.MaxValue;
            foreach (Unit u in _b.Units)
            {
                if (u.IsAlly || u.Down) continue;
                ActionQuote q = PlayScreen.Asked.Quote(Mine(make(u)));
                if (q.Allowed) return false;
                if (pay.Why == null && q.ShortOfPoints) pay = q;
                int d = _b.Grid.RangeCells(_b.Player.Pos, u.Pos);
                if (d < best) { best = d; near = u; nearQ = q; }
            }
            return true;
        }


        private static string SkillWhy(SkillRow r)
        {
            if (_b == null || _b.IsOver) return Loc.T("nightrun.skill.why_fail");
            string why;
            int need;
            switch (r)
            {
                case SkillRow.Watch:
                    if (CanDo(BattleAction.Watch(_b.WatchHandFor(_hand)), out why)) return null;
                    return StanceWhy(why, SkillRow.Watch);
                case SkillRow.Retaliate:
                    if (CanDo(BattleAction.Retaliate(_b.CounterHandFor(_hand)), out why)) return null;
                    return StanceWhy(why, SkillRow.Retaliate);
                case SkillRow.Dazzle:
                    return DazzleRowWhy();
                case SkillRow.Laser:
                    {

                        if (!_b.LaserReady) return LaserWhy("nolaser", false);
                        string payWhy;
                        if (!_b.CanPay(ActionType.Laser, out payWhy)) return LaserWhy(payWhy, false);
                        return null;
                    }
                case SkillRow.Guard:
                    if (CanDo(BattleAction.Guard(), out why)) return null;
                    return StanceWhy(why, SkillRow.Guard);
                case SkillRow.Sprint:
                    if (CanDo(BattleAction.Sprint(), out why)) return null;
                    return WhyText.Say(WhySay.Sprint, why, (Func<object>)(() => _b.SprintBlockedByReinforced), (Func<int>)(() => _b.MySprintMoves))
                         ?? DualWhy(SkillRow.Sprint, why, "");
                case SkillRow.Repair:

                    if (CanDo(BattleAction.FixArmor(), out why)) return null;
                    return WhyText.Say(WhySay.Repair, why) ?? DualWhy(SkillRow.Repair, why, "");
                case SkillRow.Pry: return TargetRowWhy(r, u => BattleAction.Pry(u.Id));
                case SkillRow.Volley: return TargetRowWhy(r, u => BattleAction.Volley(_hand, u.Id, u.Id));
                case SkillRow.TwinStrike: return TargetRowWhy(r, u => BattleAction.TwinStrike(_hand, u.Id, u.Id));
                case SkillRow.Cqb: return TargetRowWhy(r, u => BattleAction.Cqb(u.Id));
                case SkillRow.HandShot: return TargetRowWhy(r, u => BattleAction.HandShot(u.Id));
                case SkillRow.Light: return TargetRowWhy(r, u => BattleAction.LightMelee(_hand, u.Id));
                case SkillRow.Knock: return TargetRowWhy(r, u => BattleAction.KnockMelee(_hand, u.Id));
                case SkillRow.PowerShock:

                    if (!_b.PowerShockReady(_hand)) return Loc.T("nightrun.skill.why_power_cell", Shown.Put(ShownItem.Rule, _b.Cfg.PowerShockCellPct));
                    return TargetRowWhy(r, u => BattleAction.PowerShock(_hand, u.Id));
                case SkillRow.Breathe:
                    if (CanDo(BattleAction.Breathe(), out why)) return null;
                    return DualWhy(r, why, "");
                case SkillRow.SetTrap:
                    if (_b.TrapsInHand <= 0) return Loc.T("nightrun.skill.why_notrap");
                    if (TrapCellsFor(1).Count > 0) return null;
                    if (TrapShortOfAp(1, out need)) return Loc.T("nightrun.skill.why_ap", SkillName(r), Shown.Put(ShownItem.Ap, need, tag: "need"));
                    return Loc.T("nightrun.skill.why_no_cell");
                default:
                    if (_b.Traps.Count == 0) return Loc.T("nightrun.skill.why_none_set");
                    if (TrapCellsFor(2).Count > 0) return null;
                    if (TrapShortOfAp(2, out need)) return Loc.T("nightrun.skill.why_ap", SkillName(r), Shown.Put(ShownItem.Ap, need, tag: "need"));
                    return Loc.T("nightrun.skill.why_none_near");
            }
        }


        private static string StaminaWhy(SkillRow r)
        {
            int need = CostOfRow(r).Stamina;
            return Shown.T("nightrun.skill.why_stamina", SkillName(r), Shown.A(ShownItem.Stamina, need, tag: "need"), Shown.A(ShownItem.Rule, _b.MyStaminaLack(need)));
        }






        private static string TargetRowWhy(SkillRow r, Func<Unit, BattleAction> make)
        {
            ActionType? t = SkillAction(r);
            if (t.HasValue && _b.MySkillUsedUp(t.Value)) return DualWhy(r, "used", "");
            Unit near;
            ActionQuote pay, nearQ;
            if (!RowQuotes(make, out near, out nearQ, out pay)) return null;
            if (near == null) return Loc.T("nightrun.skill.why_no_target");
            if (pay.Why != null) return DualWhy(r, pay.Why, "", pay.Need);

            return DualWhy(r, nearQ.Why, nearQ.OutOfReach ? "" : Name(near.Id), nearQ.Need);
        }





        private static string DualWhy(SkillRow r, string why, string name, int need = -1)
        {

            return WhyText.Say(WhySay.Dual, why, name, SkillName(r),
                       (Func<int>)(() => Shown.Put(ShownItem.Ap, need >= 0 ? need : SkillAp(r), tag: "need")),
                       (Func<object>)(() => StaminaWhy(r)),
                       (Func<int>)(() => need >= 0 ? need : _b.MyGripCost),
                       (Func<int>)(() => Shown.Put(ShownItem.Cells, need > 0 ? need : _b.Cfg.HandShotMaxRange, tag: "need")),
                       (Func<int>)(() => Shown.Put(ShownItem.Rule, _b.Cfg.PowerShockCellPct)),
                       r == SkillRow.Volley ? "nightrun.skill.why_used_volley" : r == SkillRow.HandShot ? "nightrun.skill.why_hand_shot_used" : "nightrun.skill.why_used_cqb",
                       r == SkillRow.Volley ? "nightrun.skill.why_nodual_volley" : r == SkillRow.TwinStrike ? "nightrun.skill.why_nodual_twin" : "nightrun.skill.why_nodual_cqb",
                       r == SkillRow.HandShot ? "nightrun.skill.why_hand_shot_sight" : "nightrun.skill.why_sight",
                       (Func<object>)BreatheReason)
                   ?? Loc.T("nightrun.skill.why_fail");
        }





        private static string BreatheTip(bool reason)
        {
            RulesConfig c = _b.Cfg;
            int gain = _b.BreatheGainNow(), ap = CostOfRow(SkillRow.Breathe).Ap;
            return (_b.MyHasNeeds ? Shown.T("nightrun.skill.breathe_tip", TipAp(ap), TipRule(gain), TipRule(c.BreatheFed), TipRule(c.BreatheWater))
                                            : Shown.T("nightrun.skill.breathe_tip_plain", TipAp(ap), TipRule(gain)))

                   + (reason ? BreatheReason() : "");
        }






        internal static string BreatheReason()
        {
            if (_b == null) return "";
            BreatheCut cut = _b.MyBreatheCut();
            if (!cut.Any) return "";
            string s = "";
            if (cut.Weakened)
            {
                string hn = Loc.T("nightrun.term.state_hungry"), tn = Loc.T("nightrun.term.state_thirsty");
                s += cut.Hungry && cut.Thirsty ? Loc.T("nightrun.skill.breathe_weak_both", hn, tn, Shown.Put(ShownItem.Rule, cut.Weak))
                                               : Loc.T("nightrun.skill.breathe_weak", cut.Hungry ? hn : tn, Shown.Put(ShownItem.Rule, cut.Weak));
            }
            if (cut.ChewLoss > 0) s += Loc.T("nightrun.skill.breathe_chew", Loc.T("nightrun.term.item_zerochew"), Shown.Put(ShownItem.Rule, cut.ChewLoss));
            return s;
        }


        private static string StanceWhy(string why, SkillRow r)
        {

            return WhyText.Say(r == SkillRow.Guard ? WhySay.Guard : WhySay.Stance, why, r == SkillRow.Watch, SkillName(r),
                       (Func<int>)(() => Shown.Put(ShownItem.Ap, SkillAp(r), tag: "need")),
                       (Func<object>)(() => StaminaWhy(r)))
                   ?? Loc.T("nightrun.skill.why_fail");
        }


        private static Shown.Arg TipAp(int v) { return Shown.A(ShownItem.Ap, v); }
        private static Shown.Arg TipSt(int v) { return Shown.A(ShownItem.Stamina, v); }
        private static Shown.Arg TipRule(int v) { return Shown.A(ShownItem.Rule, v); }


        private static string SkillTip(SkillRow r)
        {
            if (_b == null) return "";
            string why = SkillWhy(r);
            return BtnTip(r == SkillRow.Breathe ? BreatheTip(why == null) : SkillDoc(r), why);
        }


        private static string SkillDoc(SkillRow r)
        {
            RulesConfig c = _b.Cfg;
            switch (r)
            {
                case SkillRow.Watch:

                    if (_b.SnipeHandFor(_hand) >= 0 && _b.SnipeHandFor(_hand) == _b.WatchHandFor(_hand))
                        return WithFreeNote(Shown.T("nightrun.skill.watch_tip_8x", TipAp(CostOfRow(r).Ap), TipRule(_b.MyWatchPenalty), TipSt(CostOfRow(r).Stamina), TipSt(_b.CostOf(ActionType.Snipe, _hand).Stamina)));
                    return WithFreeNote(Shown.T("nightrun.skill.watch_tip", TipAp(CostOfRow(r).Ap), TipRule(_b.MyWatchPenalty), TipSt(CostOfRow(r).Stamina)));
                case SkillRow.Retaliate:

                    if (_b.CounterHandFor(_hand) == Abilities.SlotHand)
                        return Shown.T("nightrun.skill.retaliate_slot_tip", TipAp(CostOfRow(r).Ap), UtilityBladeName() ?? Loc.T("nightrun.skill.blade_default"), TipSt(CostOfRow(r).Stamina));
                    return Shown.T("nightrun.skill.retaliate_tip", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina));

                case SkillRow.Dazzle: return Shown.T("nightrun.skill.dazzle_tip", TipAp(CostOfRow(r).Ap), TipRule(c.DazzleRange), TipRule(c.DazzleHitPenalty), TipRule(c.DazzleYourHitBonus), TipSt(CostOfRow(r).Stamina));

                case SkillRow.Pry: return Shown.T("nightrun.skill.pry_tip", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina), TipRule(c.PryCrashPain), TipRule(c.PryBumpPain));

                case SkillRow.Volley:
                    return c.VolleyHitPenalty > 0 ? Shown.T("nightrun.skill.volley_tip", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina), TipRule(c.VolleyHitPenalty))
                                                  : Shown.T("nightrun.skill.volley_tip_plain", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina));
                case SkillRow.TwinStrike: return Shown.T("nightrun.skill.twin_tip", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina));
                case SkillRow.Cqb: return Shown.T("nightrun.skill.cqb_tip", TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina), TipRule(c.CqbShotBonus));
                case SkillRow.Breathe: return BreatheTip(true);
                case SkillRow.Sprint: return Shown.TN("nightrun.skill.sprint_tip", c.SprintFreeMoves, TipAp(CostOfRow(r).Ap), TipSt(CostOfRow(r).Stamina), TipRule(c.SprintFreeMoves));
                case SkillRow.Repair: return Shown.T("nightrun.skill.repair_tip", TipAp(_b.FixArmorCost));
                case SkillRow.HandShot: return Shown.T("nightrun.skill.hand_shot_tip", TipAp(CostOfRow(r).Ap), TipRule(_b.MyHandShotDamage), TipRule(c.HandShotRange));
                case SkillRow.Laser: { SkillCost lc = CostOfRow(r); return Shown.T("nightrun.skill.laser_tip", TipAp(lc.Ap), TipSt(lc.Stamina), TipRule(c.LaserRange), TipRule(c.LaserAlert)); }
                case SkillRow.Light: { SkillCost lc = CostOfRow(r); return Shown.T("nightrun.skill.light_tip", TipAp(lc.Ap), TipSt(lc.Stamina), TipRule(_b.LightPctOf(_hand)), TipRule(_b.MeleeCost(_b.WeaponInHand(_hand)))); }
                case SkillRow.Knock: { SkillCost kc = CostOfRow(r); return Shown.T("nightrun.skill.knock_tip", TipAp(kc.Ap), TipSt(kc.Stamina), TipRule(c.MeleeKnockCrashPain)); }
                case SkillRow.PowerShock: { SkillCost pc = CostOfRow(r); return Shown.T("nightrun.skill.power_tip", TipAp(pc.Ap), TipSt(pc.Stamina), TipRule(c.PowerShockStunTurns), TipRule(c.PowerShockCellPct)); }
                case SkillRow.Guard:
                    return _b.GuardHandFor() == Abilities.SlotHand ? Shown.T("nightrun.skill.guard_slot_tip", TipAp(CostOfRow(r).Ap), TipRule(c.GuardStaminaPerHit), TipRule(c.GuardBlockPct))
                                                                   : Shown.T("nightrun.skill.guard_tip", TipAp(CostOfRow(r).Ap), TipRule(c.GuardStaminaPerHit), TipRule(c.GuardBlockPct));
                case SkillRow.SetTrap: return Shown.T("nightrun.skill.set_trap_tip", TipAp(_b.TrapSetCost), TipRule(_b.TrapsInHand));
                default: return Shown.T("nightrun.skill.take_trap_tip", TipAp(_b.TrapTakeCost));
            }
        }


        private static List<SkillRow> GearSkillRows()
        {
            List<SkillRow> rows = SkillRows();
            rows.Remove(SkillRow.Breathe);
            return rows;
        }


        private static string SkillIcon(SkillRow r)
        {
            switch (r)
            {
                case SkillRow.Watch: return "nr_icon_act_watch";
                case SkillRow.Retaliate: return "nr_icon_act_retaliate";
                case SkillRow.Dazzle: return "nr_icon_act_dazzle";
                case SkillRow.Pry: return "nr_icon_act_pry";
                case SkillRow.Volley: return "nr_icon_act_volley";
                case SkillRow.TwinStrike: return "nr_icon_act_twin";
                case SkillRow.Cqb: return "nr_icon_act_cqb";
                case SkillRow.SetTrap: return "nr_icon_act_set_trap";
                case SkillRow.TakeTrap: return "nr_icon_act_take_trap";
                case SkillRow.Guard: return "nr_icon_act_guard";
                case SkillRow.Sprint: return "nr_icon_act_sprint";
                case SkillRow.Repair: return "nr_icon_act_guard";
                case SkillRow.Laser: return "nr_icon_act_laser";
                case SkillRow.PowerShock: return "nr_icon_act_powershock";
                case SkillRow.Knock: return "nr_icon_act_knock";
                case SkillRow.Light: return "nr_icon_act_light";
                case SkillRow.HandShot: return "nr_icon_act_handshot";
                default: return "nr_icon_breathe";
            }
        }


        private static float SkillGroupW(int n)
        {
            if (n <= 0) return 0f;
            return 2f * GroupEdge + n * BarStep - (BarStep - BarIconW);
        }







        private static Vector2 BarSlot(int i, float left)
        {
            float step = BarStep;
            return i < BarRowMax ? new Vector2(left + i * step, _barRowY)
                : new Vector2(left + (2 * BarRowMax - 1 - i) * step, _barRowY - BarRowStep);
        }




        private static float UpperBack(RectTransform root, float x0, float lowerW, int n, Color edge)
        {
            if (n <= BarRowMax) return x0;
            float w = SkillGroupW(n - BarRowMax), x = x0 + lowerW - w;
            float y = _barRowY - GroupEdge - BarRowStep, h = BarRowStep + 2f;
            GroupBox(root, x, y, w, h, edge, true);
            return x;
        }


        private static void GroupBox(RectTransform root, float x, float y, float w, float h, Color edge, bool raycast)
        {
            Ui.Box(root, x, y, w, h, Ui.PanelDark, raycast);
            Ui.Frame(root, x, y, w, h, 2f, edge);
        }


        private static float LeaveSlotX(int i) { return _hintX + i * BarStep; }




        private static bool SkillOn(SkillRow r)
        {
            if (_b == null || _b.Player == null) return false;
            switch (r)
            {
                case SkillRow.Watch: return _b.MyWatching || _trapMode == SkillPickSnipe;
                case SkillRow.Retaliate: return _b.MyRetaliating;
                case SkillRow.Guard: return _b.MyGuarding;
                case SkillRow.Sprint: return _b.MySprintMoves > 0;
                case SkillRow.Dazzle: return _trapMode == 3;
                case SkillRow.Laser: return _laserPick;
                case SkillRow.Pry: return _trapMode == SkillPickPry;
                case SkillRow.Cqb: return _trapMode == SkillPickCqb;
                case SkillRow.Light: return _trapMode == SkillPickLight;
                case SkillRow.Knock: return _trapMode == SkillPickKnock;
                case SkillRow.PowerShock: return _trapMode == SkillPickPower;
                case SkillRow.Volley: return _trapMode == SkillPickVolley;
                case SkillRow.TwinStrike: return _trapMode == SkillPickTwin;
                case SkillRow.HandShot: return _trapMode == SkillPickHandShot;
                case SkillRow.SetTrap: return _trapMode == 1;
                case SkillRow.TakeTrap: return _trapMode == 2;
            }
            return false;
        }






        private static void DrawSkillButtons()
        {
            if (_skillRoot == null || _b == null) return;
            List<SkillRow> rows = GearSkillRows();
            List<ActDef> acts = ActRules.Buttons(_b, _b.Hero);
            var keys = new List<string>();
            List<ActSlot> slots = ActRules.Slots(acts, ActRules.LeaveRoom, _b);
            List<ActSlot> here = slots.FindAll(s => !s.AtLeave), byLeave = slots.FindAll(s => s.AtLeave);
            foreach (SkillRow r in rows) keys.Add(r.ToString());
            foreach (ActDef d in acts) keys.Add(d.Id);
            string sig = string.Join(",", keys.ToArray());
            int total = rows.Count + here.Count;
            if (sig != _skillSig)
            {
                _skillSig = sig;

                if (_btnTip != null && _skillTips.Contains(_btnTip)) _btnTip = null;
                _skillTips.Clear();
                _skillBtns.Clear();
                ForgetSlotButtons(_skillRoot);
                Clear(_skillRoot);

                for (int i = 0; i < byLeave.Count; i++) AddSlotButton(_skillRoot, new Vector2(LeaveSlotX(i), _barRowY), BarIconW, byLeave[i]);
                _leaveSlots = byLeave.Count;
                _heroTwoRows = total > BarRowMax;
                PlaceHint(_leaveSlots);
                if (here.Exists(s => s.Spilled))
                    ProbeLog.Line("[模组] “离开”旁边最多放 " + ActRules.LeaveRoom + " 个按钮，多的排在装备技能那里");
                if (total > 0)
                {
                    float x0 = _barPermRight + SkillGroupGap;
                    float left = x0 + GroupEdge;
                    float gw = SkillGroupW(Math.Min(total, BarRowMax));
                    _skillRight = x0 + gw; _skillStep = BarStep; _skillW = BarIconW;
                    float gy = _barRowY - GroupEdge;
                    float ux = UpperBack(_skillRoot, x0, gw, total, Ui.Rust);
                    GroupBox(_skillRoot, x0, gy, gw, HandRowH + 2f * GroupEdge, Ui.Rust, false);
                    if (total > BarRowMax)
                    {

                        float sx = Mathf.Max(ux, x0) + 2f;
                        Ui.Box(_skillRoot, sx, gy, x0 + gw - 2f - sx, 2f, Ui.PanelDark);
                    }
                    for (int i = 0; i < rows.Count; i++)
                    {
                        SkillRow r = rows[i];
                        Func<string> tip = () => SkillTip(r);
                        _skillTips.Add(tip);
                        Vector2 at = BarSlot(i, left);
                        UiButton b = IconButton(_skillRoot, Mathf.Round(at.x), at.y, BarIconW, HandRowH, SkillIcon(r), SkillName(r),
                            () => PickSkill(r), tip);
                        b.EdgeOn = Ui.Rust;
                        b.EdgeOff = Ui.RustDim;
                        b.PrimaryBg = Ui.RustLight;
                        if (SkillIconRust) { b.IconOn = Ui.RustLight; b.IconOff = Ui.RustDim; }
                        _skillBtns.Add(new KeyValuePair<SkillRow, UiButton>(r, b));
                    }
                    for (int i = 0; i < here.Count; i++)
                    {
                        UiButton b = AddSlotButton(_skillRoot, BarSlot(rows.Count + i, left), BarIconW, here[i]);
                        b.EdgeOn = Ui.Rust;
                        b.EdgeOff = Ui.RustDim;
                        b.PrimaryBg = Ui.RustLight;
                        b.Apply();
                    }
                }
                ProbeLog.Line("[战斗] 装备技能按钮：" + (rows.Count == 0 ? "（无）" : DevSkillMenuRows));
            }
            foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns)
            {
                bool on = SkillOn(kv.Key);
                SetBtn(kv.Value, SkillName(kv.Key), !_b.IsOver && (on || SkillWhy(kv.Key) == null), on);
            }
        }


        private static void PickSkill(SkillRow r)
        {
            if (_b == null || _b.IsOver || _playing) return;

            if (_trapMode == SkillPickSnipe && r == SkillRow.Watch)
            {
                Cancel();
                Do(BattleAction.Watch(_b.WatchHandFor(_hand)), Loc.T("nightrun.skill.why_fail"));
                return;
            }

            if ((_trapMode != 0 || _laserPick) && SkillOn(r)) { Cancel(); return; }
            string why = SkillWhy(r);
            if (why != null) { _hint = why; Refresh(false); return; }
            switch (r)
            {
                case SkillRow.Watch:

                    if (_b.SnipeHandFor(_hand) >= 0 && _b.SnipeHandFor(_hand) == _b.WatchHandFor(_hand))
                    {
                        CloseMenu();
                        ClearPending();
                        _trapMode = SkillPickSnipe;
                        SkillCost one = _b.CostOf(ActionType.Watch, _hand), eight = _b.CostOf(ActionType.Snipe, _hand);
                        _hint = Loc.T("nightrun.skill.snipe_pick", eight.Stamina, one.Stamina);
                        string payWhy;
                        if (!_b.CanPay(ActionType.Snipe, _hand, out payWhy)) _hint = StanceWhy(payWhy, SkillRow.Watch);
                        ProbeLog.Line("[战斗] 8 倍监视选人：能选 " + TrapCells().Count + " 人");
                        Refresh(false);
                        return;
                    }
                    Do(BattleAction.Watch(_b.WatchHandFor(_hand)), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Retaliate:
                    Do(BattleAction.Retaliate(_b.CounterHandFor(_hand)), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Guard:
                    Do(BattleAction.Guard(), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Sprint:
                    Do(BattleAction.Sprint(), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Repair:

                    Do(BattleAction.FixArmor(), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Dazzle:

                    CloseMenu();
                    ClearPending();
                    _trapMode = 3;
                    _hint = Loc.T("nightrun.skill.dazzle_pick", SkillAp(SkillRow.Dazzle));
                    ProbeLog.Line("[战斗] 晃眼选人：能晃 " + DazzleCells().Count + " 人");
                    Refresh(false);
                    return;
                case SkillRow.Laser:
                    BeginLaser();
                    return;
                case SkillRow.Breathe:

                    Do(BattleAction.Breathe(), Loc.T("nightrun.skill.why_fail"));
                    return;
                case SkillRow.Pry: case SkillRow.Cqb: case SkillRow.Volley: case SkillRow.TwinStrike: case SkillRow.HandShot: case SkillRow.Light: case SkillRow.Knock: case SkillRow.PowerShock:
                    {

                        CloseMenu();
                        ClearPending();
                        SkillCost c = CostOfRow(r);
                        _trapMode = r == SkillRow.Pry ? SkillPickPry : r == SkillRow.Cqb ? SkillPickCqb : r == SkillRow.Volley ? SkillPickVolley : r == SkillRow.Light ? SkillPickLight : r == SkillRow.Knock ? SkillPickKnock : r == SkillRow.PowerShock ? SkillPickPower : r == SkillRow.HandShot ? SkillPickHandShot : SkillPickTwin;
                        _hint = r == SkillRow.HandShot ? Loc.T("nightrun.skill.hand_shot_pick", c.Ap)
                              : r == SkillRow.Pry ? Loc.T("nightrun.skill.pry_pick", c.Ap, c.Stamina)
                              : r == SkillRow.Light ? Loc.T("nightrun.skill.light_pick", c.Ap, c.Stamina)
                              : r == SkillRow.Knock ? Loc.T("nightrun.skill.knock_pick", c.Ap, c.Stamina)
                              : r == SkillRow.PowerShock ? Loc.T("nightrun.skill.power_pick", c.Ap, c.Stamina)
                              : r == SkillRow.Cqb ? Loc.T("nightrun.skill.cqb_pick", c.Ap, c.Stamina)
                              : r == SkillRow.Volley ? Loc.T("nightrun.skill.volley_pick", HandWord(_hand), c.Ap, c.Stamina)
                              : Loc.T("nightrun.skill.twin_pick", HandWord(_hand), c.Ap, c.Stamina);
                        ProbeLog.Line("[战斗] " + SkillLabel(r) + " 选人：能选 " + TrapCells().Count + " 人");
                        Refresh(false);
                        return;
                    }
                default:
                    CloseMenu();
                    ClearPending();
                    _trapMode = r == SkillRow.SetTrap ? 1 : 2;
                    _hint = _trapMode == 1 ? Loc.T("nightrun.skill.trap_pick_set", _b.TrapSetCost) : Loc.T("nightrun.skill.trap_pick_take", _b.TrapTakeCost);
                    ProbeLog.Line("[战斗] 捕鼠夹选格：" + (_trapMode == 1 ? "放置" : "收回") + "，能选 " + TrapCellsFor(_trapMode).Count + " 格");
                    Refresh(false);
                    return;
            }
        }




        private static HashSet<Pos> TrapCells() { return _trapMode == 0 || _b == null ? new HashSet<Pos>() : TrapCellsFor(_trapMode); }

        private static HashSet<Pos> TrapCellsFor(int mode)
        {
            if (mode == 3) return DazzleCells();
            if (mode == SkillPickPopper) return new HashSet<Pos>();
            if (mode >= SkillPickPry) return PickCells(mode);
            var set = new HashSet<Pos>();
            if (_b == null || _b.IsOver) return set;
            string why;
            foreach (BattleAction a in TrapTries(mode)) if (CanDo(a, out why)) set.Add(a.Cell);
            return set;
        }


        private static List<BattleAction> TrapTries(int mode)
        {
            var list = new List<BattleAction>();
            if (mode != 1)
            {
                foreach (Trap t in _b.Traps) list.Add(BattleAction.TakeTrap(t.Pos));
                return list;
            }
            Pos me = _b.Player.Pos;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    Pos c = new Pos(me.X + dx, me.Y + dy);
                    if (_b.Grid.InBounds(c)) list.Add(BattleAction.SetTrap(c));
                }
            return list;
        }


        private static bool TrapShortOfAp(int mode, out int need)
        {
            need = 0;
            foreach (BattleAction a in TrapTries(mode))
            {
                ActionQuote q = PlayScreen.Asked.Quote(Mine(a));
                if (!q.ShortOfAp) continue;
                need = q.Need;
                return true;
            }
            return false;
        }




        private static BattleAction PickAction(int mode, Unit u)
        {
            switch (mode)
            {
                case SkillPickPour: return BattleAction.Pour(u.Id);
                case SkillPickCane: return BattleAction.CandyCane(u.Id);
                case SkillPickPry: return BattleAction.Pry(u.Id);
                case SkillPickSnipe: return BattleAction.Snipe(_b.SnipeHandFor(_hand), u.Id);
                case SkillPickCqb: return BattleAction.Cqb(u.Id);
                case SkillPickHandShot: return BattleAction.HandShot(u.Id);
                case SkillPickLight: return BattleAction.LightMelee(_hand, u.Id);
                case SkillPickKnock: return BattleAction.KnockMelee(_hand, u.Id);
                case SkillPickPower: return BattleAction.PowerShock(_hand, u.Id);
                case SkillPickCharge: { bool ok; return ChargeActionFor(u, out ok); }
                case SkillPickVolley: return BattleAction.Volley(_hand, _dualFirst >= 0 ? _dualFirst : u.Id, u.Id);
                default: return BattleAction.TwinStrike(_hand, _dualFirst >= 0 ? _dualFirst : u.Id, u.Id);
            }
        }

        private static SkillRow PickRow(int mode)
        {
            return mode == SkillPickSnipe ? SkillRow.Watch : mode == SkillPickHandShot ? SkillRow.HandShot : mode == SkillPickPry ? SkillRow.Pry : mode == SkillPickCqb ? SkillRow.Cqb : mode == SkillPickVolley ? SkillRow.Volley : mode == SkillPickLight ? SkillRow.Light : mode == SkillPickKnock ? SkillRow.Knock : mode == SkillPickPower ? SkillRow.PowerShock : SkillRow.TwinStrike;
        }


        private static HashSet<Pos> PickCells(int mode)
        {
            var set = new HashSet<Pos>();
            if (_b == null || _b.IsOver) return set;
            string why;
            foreach (Unit u in _b.Units)
                if (!u.IsAlly && !u.Down && (mode != SkillPickCharge || IsChargeFoe(u)) && CanDo(PickAction(mode, u), out why)) set.Add(u.Pos);
            return set;
        }


        private static void SkillPickClick(Pos p)
        {

            if (_trapMode == SkillPickCharge && ChargeCellClick(p)) return;
            Unit u = _b.UnitAt(p);
            if (!TrapCells().Contains(p) || u == null)
            {
                _hint = PickBadWhy(p);
                Refresh(false);
                return;
            }
            bool dual = _trapMode == SkillPickVolley || _trapMode == SkillPickTwin;
            if (dual && _dualFirst < 0)
            {
                _dualFirst = u.Id;
                _hint = _trapMode == SkillPickVolley ? Loc.T("nightrun.skill.volley_pick2", HandWord(1 - _hand), Name(u.Id))
                                                     : Loc.T("nightrun.skill.twin_pick2", HandWord(1 - _hand), Name(u.Id));
                Refresh(false);
                return;
            }
            if (_trapPick.HasValue && _trapPick.Value == p) { ConfirmTrap(); return; }
            _trapPick = p;
            if (_trapMode == SkillPickPry)
            {
                Pos dest;
                Unit bumped;
                bool crash = _b.PryCrashes(u, out dest, out bumped);
                _hint = crash ? Loc.T("nightrun.skill.pry_picked_crash", Name(u.Id), CrashWhat(u, dest, bumped), PryPainShown(u, u.Id, _b.Cfg.PryCrashPain), KeyBinds.Name(KeyBinds.Confirm)) : Loc.T("nightrun.skill.pry_picked_push", Name(u.Id), KeyBinds.Name(KeyBinds.Confirm));
            }
            else if (_trapMode == SkillPickSnipe) _hint = Loc.T("nightrun.skill.snipe_picked", Name(u.Id), KeyBinds.Name(KeyBinds.Confirm));
            else if (_trapMode == SkillPickHandShot) _hint = Loc.T("nightrun.skill.hand_shot_picked", Name(u.Id), KeyBinds.Name(KeyBinds.Confirm));
            else if (_trapMode == SkillPickCharge) _hint = Loc.T("nightrun.battle.charge_picked", Name(u.Id), KeyBinds.Name(KeyBinds.Confirm));
            else if (_trapMode == SkillPickLight)
            {

                MeleeOdds o = _b.PreviewLightMelee(u, _hand);
                _hint = Loc.T("nightrun.skill.light_picked", Name(u.Id), o.Chance, o.Sneak ? o.SneakDamage : o.Damage, KeyBinds.Name(KeyBinds.Confirm));
            }
            else if (_trapMode == SkillPickKnock)
            {

                MeleeOdds ko = _b.PreviewMelee(u, _hand);
                _hint = Loc.T("nightrun.skill.knock_picked", Name(u.Id), ko.Chance, ko.Sneak ? ko.SneakDamage : ko.Damage, KeyBinds.Name(KeyBinds.Confirm));
            }
            else if (_trapMode == SkillPickPower)
            {

                MeleeOdds po = _b.PreviewMelee(u, _hand);
                _hint = Loc.T("nightrun.skill.power_picked", Name(u.Id), po.Chance, po.Sneak ? po.SneakDamage : po.Damage, KeyBinds.Name(KeyBinds.Confirm));
            }
            else _hint = Loc.T("nightrun.skill.trap_picked", KeyBinds.Name(KeyBinds.Confirm));
            Refresh(false);
        }


        private static string PickBadWhy(Pos p)
        {
            Unit u = _b.UnitAt(p);
            if (u == null || u.IsAlly || u.Down) return Loc.T("nightrun.skill.dazzle_bad");
            string why;
            CanDo(PickAction(_trapMode, u), out why);
            if (_trapMode == SkillPickPour) return PourWhy(why);
            if (_trapMode == SkillPickCane) return CaneWhy(u);
            if (_trapMode == SkillPickCharge) return ChargePickWhy(u, why);
            if (_trapMode == SkillPickSnipe) return (WhyText.Say(WhySay.SnipePick, why, (Func<object>)(() => Name(u.Id))) ?? StanceWhy(why, SkillRow.Watch)) + Loc.T("nightrun.skill.cancel_note");
            return DualWhy(PickRow(_trapMode), why, Name(u.Id)) + Loc.T("nightrun.skill.cancel_note");
        }





        private static int PryPainShown(Unit t, int id, int plain)
        {
            ActionForecast f = PlayScreen.Asked.Forecast(Mine(BattleAction.Pry(t.Id)));
            foreach (HitForecast h in f.Hits) if (h.OnId == id) return h.Plain.Pain;
            return plain;
        }


        private static string CrashWhat(Unit t, Pos dest, Unit bumped)
        {
            if (bumped != null) return Name(bumped.Id);
            if (Battle.IsHeavy(t)) return Loc.T("nightrun.skill.crash_heavy");
            if (!_b.Grid.InBounds(dest)) return Loc.T("nightrun.skill.crash_wall");
            if (_b.ClosedDoorAt(dest)) return Loc.T("nightrun.skill.crash_door");
            if (_b.AlarmBlocks(dest)) return Loc.T("nightrun.skill.crash_alarm");
            if (_b.Grid.Get(dest) == Terrain.HalfCover) return Loc.T("nightrun.skill.crash_cover");
            return Loc.T("nightrun.skill.crash_wall");
        }







        private static void DrawSkillPick(Unit p)
        {
            Unit picked = _trapPick.HasValue ? _b.UnitAt(_trapPick.Value) : null;
            Unit first = _dualFirst >= 0 ? _b.Find(_dualFirst) : null;
            if (picked != null && (picked.IsAlly || picked.Down)) picked = null;
            if (first != null && first.Down) first = null;
            switch (_trapMode)
            {
                case SkillPickPry:
                    if (picked != null) DrawPryPreview(picked);
                    return;
                case SkillPickCqb:
                    if (picked != null) DrawCqbBadge(picked);
                    return;
                case SkillPickHandShot:
                    if (picked != null) DrawHandShotBadge(picked);
                    return;
                case SkillPickSnipe:
                    DrawSnipePreview(p, picked ?? (DevHoverPos.HasValue ? _b.UnitAt(DevHoverPos.Value) : null));
                    return;
                case SkillPickCharge:
                    DrawChargePreview(picked);
                    return;
                case SkillPickPopper:
                    DrawPopperPreview();
                    return;
                case SkillPickCane:
                    DrawCanePreview(picked);
                    return;
                case SkillPickVolley:
                    if (first == null) return;
                    if (picked == first) VolleyBadgeBoth(p, first);
                    else
                    {
                        VolleyBadge(p, _hand, first);
                        if (picked != null) VolleyBadge(p, 1 - _hand, picked);
                    }
                    return;
                case SkillPickTwin:
                    if (first == null) return;
                    if (picked == first) TwinBadgeBoth(first);
                    else
                    {
                        TwinBadge(_hand, first);
                        if (picked != null) TwinBadge(1 - _hand, picked);
                    }
                    return;
            }
        }





        private static void DrawSnipePreview(Unit p, Unit t)
        {
            if (t == null || !Battle.SnipeCandidate(t)) return;
            Pos cell;
            ShotPreview v;
            if (!_b.PreviewSnipe(_hand, t, out cell, out v))
            {
                Badge(t.Pos, Loc.T("nightrun.skill.badge_snipe_none"), "", Ui.Bad);
                return;
            }
            float inset = Mathf.Round(_cell * 0.10f);
            Vector2 a = Center(p.Pos), z = Center(cell);
            Color col = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.9f);
            Ui.Line(_aimLayer, a.x, a.y, z.x, z.y, 2f, col);
            Ui.Frame(_aimLayer, _ox + cell.X * _cell + inset, _oy + cell.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, col);
            SkillCost c = _b.CostOf(ActionType.Snipe, _hand);
            _badgeKeep = new Rect(_ox + cell.X * _cell, _oy + cell.Y * _cell, _cell, _cell);
            string big = v.Shotgun ? Loc.T("nightrun.skill.badge_snipe_pellets", PelletsShown(_b.SnipeHandFor(_hand), v)) : Loc.T("nightrun.skill.badge_snipe", v.Chance);
            Badge(t.Pos, big, Loc.T("nightrun.skill.badge_confirm", c.Ap, c.Stamina), v.Shotgun ? Ui.Good : ChanceColor(v.Chance));
            _badgeKeep = null;
        }

        private static void DrawPryPreview(Unit t)
        {
            Pos dest;
            Unit bumped;
            bool crash = _b.PryCrashes(t, out dest, out bumped);
            float inset = Mathf.Round(_cell * 0.10f);
            SkillCost c = _b.CostOf(ActionType.Pry);
            string confirm = Loc.T("nightrun.skill.badge_confirm", c.Ap, c.Stamina);
            if (!crash)
            {
                Vector2 a = Center(t.Pos), z = Center(dest);
                Color col = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.9f);
                Ui.Line(_aimLayer, a.x, a.y, z.x, z.y, 2f, col);
                Ui.Frame(_aimLayer, _ox + dest.X * _cell + inset, _oy + dest.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, col);

                _badgeKeep = new Rect(_ox + dest.X * _cell, _oy + dest.Y * _cell, _cell, _cell);
                Badge(t.Pos, Loc.T("nightrun.skill.badge_push"), confirm, Ui.Good, Loc.T("nightrun.skill.badge_push_row"));
                _badgeKeep = null;
                return;
            }
            if (_b.Grid.InBounds(dest))
                Ui.Frame(_aimLayer, _ox + dest.X * _cell + inset, _oy + dest.Y * _cell + inset, _cell - 2f * inset, _cell - 2f * inset, 2f, new Color(Ui.Bad.r, Ui.Bad.g, Ui.Bad.b, 0.9f));
            var rows = new List<string> { Loc.T("nightrun.skill.badge_crash_row", CrashWhat(t, dest, bumped), PryPainShown(t, t.Id, _b.Cfg.PryCrashPain)) };
            if (bumped != null) rows.Add(Loc.T("nightrun.skill.badge_bump_row", Name(bumped.Id), PryPainShown(t, bumped.Id, _b.Cfg.PryBumpPain)));
            rows.Add(Loc.T("nightrun.skill.badge_thud_row", _b.PryThudCells(t.Pos)));
            if (_b.Grid.InBounds(dest)) _badgeKeep = new Rect(_ox + dest.X * _cell, _oy + dest.Y * _cell, _cell, _cell);
            Badge(t.Pos, Loc.T("nightrun.skill.badge_crash"), confirm, Ui.Bad, rows.ToArray());
            _badgeKeep = null;
        }


        private static void DrawHandShotBadge(Unit t)
        {
            HandShotOdds o = _b.PreviewHandShot(t);
            int night = o.Rows.Cut("nightblind.hand"), other = o.Other + night;
            string calc = Loc.T("nightrun.skill.hand_shot_base", o.Base)
                + (o.RangeCut > 0 ? Loc.T("nightrun.skill.hand_shot_range", o.RangeCut) : "")
                + (o.CoverCut > 0 ? Loc.T("nightrun.skill.hand_shot_cover", o.CoverCut) : "")
                + (night > 0 ? Loc.T("nightrun.perk.hit_nightblind", night) : "")
                + (other != 0 ? Loc.T("nightrun.skill.hand_shot_other", (other > 0 ? "+" : "") + other) : "");
            Badge(t.Pos, Loc.T("nightrun.skill.badge_hand_shot", o.Chance), Loc.T("nightrun.battle.badge_damage", o.Damage), ChanceColor(o.Chance), calc);
        }

        private static void DrawCqbBadge(Unit t)
        {
            int g, k;
            if (!_b.CqbHands(out g, out k)) return;
            MeleeOdds mo = _b.PreviewDualMelee(t, k);
            int knife = mo.Chance;
            ShotPreview hit = _b.PreviewCqbShot(g, t, true), miss = _b.PreviewCqbShot(g, t, false);
            SkillCost c = _b.CostOf(ActionType.Cqb);
            if (hit.Shotgun)
            {
                var gunRows = new List<string> { BrittleRow(mo), PelletRow(hit), Loc.T("nightrun.skill.badge_row_blade", MeleeCalc(mo)) };
                string kick = DrawKickPreview(g, t.Pos, c.Ap);
                if (kick != null) gunRows.Add(kick);
                Badge(t.Pos, Loc.T("nightrun.skill.badge_cqb_pellets", knife, PelletsShown(g, hit)),
                    Loc.T("nightrun.skill.badge_cqb_damage_pellets", MeleeShown(mo), hit.Damage) + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina), ChanceColor(knife), gunRows.ToArray());
                return;
            }

            string gunDmg = hit.Shots > 1 ? Loc.T("nightrun.skill.damage_shots", hit.Damage, hit.Shots) : (hit.Sneak ? hit.SneakDamage : hit.Damage).ToString();
            Badge(t.Pos, Loc.T("nightrun.skill.badge_cqb", knife, hit.Chance),
                Loc.T("nightrun.skill.badge_cqb_damage", MeleeShown(mo), gunDmg) + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina), ChanceColor(Math.Min(knife, hit.Chance)),
                BrittleRow(mo),
                Loc.T("nightrun.skill.badge_cqb_note", hit.CqbBonus, miss.Chance),
                Loc.T("nightrun.skill.badge_row_blade", MeleeCalc(mo)),
                Loc.T("nightrun.skill.badge_row_gun", ShotCalc(hit)));
        }


        private static void VolleyBadge(Unit p, int hand, Unit t)
        {
            ShotPreview v = _b.PreviewVolley(hand, t);
            VolleyLine(v, hand, t);
            SkillCost c = _b.CostOf(ActionType.Volley);
            string kick = hand != _hand ? VolleyKick(t, c) : null;
            if (v.Shotgun)
            {
                var pellets = new List<string> { PelletRow(v) };
                if (kick != null) pellets.Add(kick);
                Badge(t.Pos, VolleyWord(hand, v), Loc.T("nightrun.battle.badge_pellet_avg", v.Damage) + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina), ChanceColor(PelletAny(v)), pellets.ToArray());
                return;
            }
            var rows = new List<string> { ShotCalc(v) };
            if (v.BlockPct > 0 && v.BlockerId >= 0) rows.Add(BlockRow(v));
            if (kick != null) rows.Add(kick);
            Badge(t.Pos, VolleyWord(hand, v),
                (v.Shots > 1 ? Loc.T("nightrun.battle.badge_damage_shots", v.Damage, v.Shots) : Loc.T("nightrun.battle.badge_damage", v.Damage)) + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina),
                ChanceColor(v.Chance), rows.ToArray());
        }


        private static string VolleyWord(int hand, ShotPreview v)
        {
            return v.Shotgun ? Loc.T("nightrun.skill.badge_hand_pellets", HandWord(hand), PelletsShown(hand, v)) : Loc.T("nightrun.skill.badge_hand_hit", HandWord(hand), v.Chance);
        }


        private static int PelletsShown(int hand, ShotPreview v) { return _b.WeaponInHand(hand).Pellets * v.Shots; }


        private static int PelletAny(ShotPreview v)
        {
            if (v.Fan != null) foreach (FanHit f in v.Fan) if (f.Pos == v.Aim) return f.AnyHitPct;
            return 0;
        }

        private static string PelletRow(ShotPreview v) { return Loc.T("nightrun.battle.badge_pellet_any", PelletAny(v)); }


        private static string VolleyKick(Unit last, SkillCost c)
        {
            string a = DrawKickPreview(0, last.Pos, c.Ap), b = DrawKickPreview(1, last.Pos, c.Ap);
            if (_b.PreviewKick(0, last.Pos, c.Ap).Over) return a;
            return _b.PreviewKick(1, last.Pos, c.Ap).Over ? b : null;
        }


        private static void VolleyBadgeBoth(Unit p, Unit t)
        {
            ShotPreview v1 = _b.PreviewVolley(_hand, t), v2 = _b.PreviewVolley(1 - _hand, t);
            VolleyLine(v1, _hand, t);
            VolleyLine(v2, 1 - _hand, t);
            SkillCost c = _b.CostOf(ActionType.Volley);
            var rows = new List<string> { Loc.T("nightrun.skill.badge_row_hand", HandWord(_hand), v1.Shotgun ? PelletRow(v1) : ShotCalc(v1)), Loc.T("nightrun.skill.badge_row_hand", HandWord(1 - _hand), v2.Shotgun ? PelletRow(v2) : ShotCalc(v2)) };
            if (v1.BlockPct > 0 && v1.BlockerId >= 0) rows.Add(BlockRow(v1));
            string kick = VolleyKick(t, c);
            if (kick != null) rows.Add(kick);
            Badge(t.Pos, Loc.T("nightrun.skill.badge_two_parts", VolleyWord(_hand, v1), VolleyWord(1 - _hand, v2)),
                Loc.T("nightrun.skill.badge_confirm", c.Ap, c.Stamina), ChanceColor(Math.Min(v1.Shotgun ? PelletAny(v1) : v1.Chance, v2.Shotgun ? PelletAny(v2) : v2.Chance)), rows.ToArray());
        }

        private static void VolleyLine(ShotPreview v, int hand, Unit t)
        {
            Vector2 a = DualMuzzleFor(Chest(v.From), hand), b = Chest(t.Pos);
            Color line = v.Visible ? new Color(1f, 1f, 1f, 0.9f) : new Color(Ui.Bad.r, Ui.Bad.g, Ui.Bad.b, 0.9f);
            Ui.Line(_aimLayer, a.x, a.y, b.x, b.y, 2f, line);
            _aimSegs.Add(new KeyValuePair<Vector2, Vector2>(a, b));
            Ui.Box(_aimLayer, b.x - 4f, b.y - 4f, 8f, 8f, line);
        }


        private static void TwinBadge(int hand, Unit t)
        {
            int chance = _b.TwinStrikeChance(t, hand);
            SkillCost c = _b.CostOf(ActionType.TwinStrike);

            Badge(t.Pos, Loc.T("nightrun.skill.badge_hand_hit", HandWord(hand), chance),
                Loc.T("nightrun.battle.badge_damage", MeleeShown(_b.PreviewDualMelee(t, hand))) + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina), ChanceColor(chance),
                BrittleRow(_b.PreviewDualMelee(t, hand)), TwinCalc(t, hand));
        }

        private static void TwinBadgeBoth(Unit t)
        {
            int c1 = _b.TwinStrikeChance(t, _hand), c2 = _b.TwinStrikeChance(t, 1 - _hand);
            SkillCost c = _b.CostOf(ActionType.TwinStrike);
            int d1 = MeleeShown(_b.PreviewDualMelee(t, _hand)), d2 = MeleeShown(_b.PreviewDualMelee(t, 1 - _hand));
            string dmg = d1 == d2 ? Loc.T("nightrun.battle.badge_damage", d1) : Loc.T("nightrun.skill.badge_damage_two", d1, d2);
            Badge(t.Pos, Loc.T("nightrun.skill.badge_two_hits", HandWord(_hand), c1, HandWord(1 - _hand), c2), dmg + Loc.T("nightrun.skill.badge_cost_part", c.Ap, c.Stamina), ChanceColor(Math.Min(c1, c2)),
                BrittleRowTwo(_b.PreviewDualMelee(t, _hand), _b.PreviewDualMelee(t, 1 - _hand)), TwinCalc(t, _hand));
        }


        private static string TwinCalc(Unit t, int hand)
        {
            int cut = _b.TwinStrikePenalty;
            return MeleeCalc(_b.PreviewDualMelee(t, hand)) + (cut > 0 ? Loc.T("nightrun.skill.hit_twin", cut) : "");
        }


        private static int MeleeShown(MeleeOdds mo) { return mo.Sneak ? mo.SneakDamage : mo.Damage; }


        private static Vector2 DualMuzzleFor(Vector2 a, int hand) { return hand < 0 ? a : new Vector2(a.x + (hand == 0 ? -1f : 1f) * _cell * 0.18f, a.y); }


        private static Vector2 DualMuzzle(Vector2 a) { return DualMuzzleFor(a, _dualHand); }


        private static void TrapClick(Pos p)
        {
            if (_trapMode == SkillPickPopper) { PopperClick(p); return; }
            if (_trapMode >= SkillPickPry) { SkillPickClick(p); return; }
            if (!TrapCells().Contains(p))
            {
                _hint = _trapMode == 3 ? DazzleClickWhy(p) : _trapMode == 1 ? Loc.T("nightrun.skill.trap_bad_set") : Loc.T("nightrun.skill.trap_bad_take");
                Refresh(false);
                return;
            }
            if (_trapPick.HasValue && _trapPick.Value == p) { ConfirmTrap(); return; }
            _trapPick = p;
            Unit who = _trapMode == 3 ? _b.UnitAt(p) : null;
            _hint = who != null ? Loc.T("nightrun.skill.dazzle_picked", Name(who.Id), _b.Cfg.DazzleHitPenalty, _b.Cfg.DazzleYourHitBonus, KeyBinds.Name(KeyBinds.Confirm)) : Loc.T("nightrun.skill.trap_picked", KeyBinds.Name(KeyBinds.Confirm));
            Refresh(false);
        }


        private static string DazzleClickWhy(Pos p)
        {
            Unit u = _b.UnitAt(p);
            if (u == null || u.IsAlly) return Loc.T("nightrun.skill.dazzle_bad");
            ActionQuote q = PlayScreen.Asked.Quote(Mine(BattleAction.Dazzle(u.Id)));
            return DazzleWhy(q.Why, Name(u.Id), q.Need) + Loc.T("nightrun.skill.cancel_note");
        }


        private static void ConfirmTrap()
        {
            if (_trapMode == 0 || !_trapPick.HasValue || _b == null) return;
            Pos p = _trapPick.Value;
            string why;
            if (_trapMode >= SkillPickPry)
            {

                Unit who = _b.UnitAt(p);
                if (who == null || who.IsAlly) { _hint = PickBadWhy(p); Refresh(false); return; }
                BattleAction a2 = PickAction(_trapMode, who);
                if (_trapMode == SkillPickCharge && !IsChargeFoe(who)) { _hint = PickBadWhy(p); Refresh(false); return; }
                if (_trapMode == SkillPickCane) { CaneGo(who); return; }
                if (_trapMode == SkillPickPour)
                {
                    if (!CanDo(a2, out why)) { _hint = PourWhy(why); Refresh(false); return; }
                    ProbeLog.Line("[战斗] 倒酒精：" + Name(who.Id));
                    Action done = _pourDone;
                    _pourDone = null;
                    if (Do(a2, Loc.T("nightrun.skill.why_fail")) && done != null) ProbeLog.Try("倒酒精后记次数", done);
                    return;
                }
                if (!CanDo(a2, out why))
                {
                    _hint = _trapMode == SkillPickSnipe ? StanceWhy(why, SkillRow.Watch) : _trapMode == SkillPickCharge ? ChargePickWhy(who, why) : DualWhy(PickRow(_trapMode), why, Name(who.Id)) + Loc.T("nightrun.skill.cancel_note");
                    Refresh(false);
                    return;
                }
                ProbeLog.Line("[战斗] " + (_trapMode == SkillPickCharge ? Loc.T("nightrun.battle.btn_charge") + "：落脚格 (" + a2.Cell.X + "," + a2.Cell.Y + ")，" : SkillName(PickRow(_trapMode)) + "：") + (_dualFirst >= 0 ? Name(_dualFirst) + "、" : "") + Name(who.Id));
                Do(a2, Loc.T("nightrun.skill.why_fail"));
                return;
            }
            if (_trapMode == 3)
            {
                Unit who = _b.UnitAt(p);
                if (who == null || !CanDo(BattleAction.Dazzle(who.Id), out why)) { _hint = DazzleClickWhy(p); Refresh(false); return; }
                Do(BattleAction.Dazzle(who.Id), Loc.T("nightrun.skill.why_fail"));
                return;
            }
            BattleAction a = _trapMode == 1 ? BattleAction.SetTrap(p) : BattleAction.TakeTrap(p);
            if (!CanDo(a, out why))
            {
                _hint = WhyText.Say(WhySay.TrapPick, why, SkillName(_trapMode == 1 ? SkillRow.SetTrap : SkillRow.TakeTrap), (Func<int>)(() => _trapMode == 1 ? _b.TrapSetCost : _b.TrapTakeCost))
                      ?? (_trapMode == 1 ? Loc.T("nightrun.skill.trap_bad_set") : Loc.T("nightrun.skill.trap_bad_take"));
                Refresh(false);
                return;
            }
            Do(a, Loc.T("nightrun.skill.why_fail"));
        }


        private static Color? TrapTint(Pos c, HashSet<Pos> cells)
        {
            if (_trapMode == 0) return null;

            if (_dualFirst >= 0 && _b != null && PosOf(_dualFirst) == c) return TintTarget;
            if (!cells.Contains(c)) return null;
            return _trapPick.HasValue && _trapPick.Value == c ? TintTarget : TintPick;
        }








        private static void DrawTrapAt(Pos c, float px, float py)
        {
            if (_b == null) return;
            Trap t = _b.TrapAt(c) ?? _b.FoeTrapAt(c);
            if (t == null) return;
            bool sprung = t.Sprung;
            Color col = (sprung ? TrapSprungTint : Color.white) * Ambient;
            col.a = 1f;
            Sprite s = TrapSprite();
            if (s != null)
            {
                float unit = _cell / 48f;
                float w = s.rect.width * unit, h = s.rect.height * unit;
                int div = 1;
                while (w / div > _cell * 0.9f && div < 8) div++;
                w /= div; h /= div;
                Image img = Ui.Box(_objectLayer, Mathf.Round(px + (_cell - w) / 2f), Mathf.Round(py + _cell * 0.90f - h), w, h, col);
                img.sprite = s;
                return;
            }
            Ui.Box(_objectLayer, px + _cell * 0.22f, py + _cell * 0.58f, _cell * 0.56f, _cell * 0.28f, new Color(0.55f, 0.40f, 0.26f) * col);
            Ui.Box(_objectLayer, px + _cell * 0.26f, py + _cell * 0.62f, _cell * 0.48f, _cell * 0.05f, new Color(0.75f, 0.75f, 0.78f) * col);
        }

        private static Sprite _trapSprite;
        private static bool _trapSpriteTried;


        private static Sprite TrapSprite()
        {
            if (_trapSpriteTried) return _trapSprite;
            _trapSpriteTried = true;
            ProbeLog.Try("捕鼠夹贴图", () => _trapSprite = RenderHandler.TryLoadFromAtlas("Items/items_husbandry", "mouse_trap"));
            if (_trapSprite != null) _trapSprite.texture.filterMode = FilterMode.Point;
            ProbeLog.Line("[战斗] 捕鼠夹贴图：" + (_trapSprite != null ? "原版 mouse_trap " + _trapSprite.rect.width + "×" + _trapSprite.rect.height : "没拿到，画色块"));
            return _trapSprite;
        }


        private static string TrapInfo(Pos c)
        {
            Trap t = _b != null ? _b.TrapAt(c) : null;
            if (t != null) return t.Sprung ? Loc.T("nightrun.skill.tip_trap_cell_sprung") : Loc.T("nightrun.skill.tip_trap_cell");
            return _b != null && _b.FoeTrapAt(c) != null ? Loc.T("nightrun.skill.tip_foe_trap_cell", Battle.FoeTrapPain) : null;
        }







        private static string ThrowIntentText(Unit u)
        {
            int smoke = _b.SmokeRoundsOf(ItemKind.Smoke), stun = _b.Cfg.EnemyFlashStunPlayer;
            return u.Grenade == (int)ItemKind.Smoke ? Loc.TN("nightrun.skill.intent_throw_smoke", smoke, smoke)
                 : Loc.TN("nightrun.skill.intent_throw_flash", stun, stun);
        }




        private static string WithFreeNote(string tip)
        {
            return _b.MyWatchFree ? tip + "\n" + Loc.T("nightrun.skill.watch_tip_hand") : tip;
        }


        private static string SkillDescribe(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Watching: return Loc.T("nightrun.skill.log_watching");
                case EventType.Retaliating: return Loc.T("nightrun.skill.log_retaliating");
                case EventType.StanceLost:
                    {
                        if (e.Amount == 2)
                            return e.TargetId == 1 ? Loc.T("nightrun.skill.log_guard_lost_attack") : e.TargetId == 2 ? Loc.T("nightrun.skill.log_guard_lost_equip") : Loc.T("nightrun.skill.log_guard_lost_flash");
                        bool watch = e.Amount == 0;
                        switch (e.TargetId)
                        {
                            case 0: return watch ? Loc.T("nightrun.skill.log_watch_lost_hurt") : Loc.T("nightrun.skill.log_retaliate_lost_hurt");
                            case 1: return watch ? Loc.T("nightrun.skill.log_watch_lost_attack") : Loc.T("nightrun.skill.log_retaliate_lost_attack");
                            case 2: return watch ? Loc.T("nightrun.skill.log_watch_lost_equip") : Loc.T("nightrun.skill.log_retaliate_lost_equip");
                            default: return watch ? Loc.T("nightrun.skill.log_watch_lost_flash") : Loc.T("nightrun.skill.log_retaliate_lost_flash");
                        }
                    }
                case EventType.Reacted: return Loc.T("nightrun.skill.log_reacted", Obj(e.TargetId));

                case EventType.Countered:
                    return e.Amount == Abilities.SlotHand
                        ? Loc.T("nightrun.skill.log_countered_slot", Obj(e.TargetId), UtilityBladeName() ?? Loc.T("nightrun.skill.blade_default"))
                        : Loc.T("nightrun.skill.log_countered", Obj(e.TargetId));

                case EventType.Dazzled: return Loc.T("nightrun.skill.log_dazzled", Obj(e.TargetId), e.Amount, _b.Cfg.DazzleYourHitBonus);
                case EventType.DazzleWorn: return Loc.T("nightrun.skill.log_dazzle_worn", Name(e.UnitId));
                case EventType.EnemyThrown: return Loc.T("nightrun.skill.log_enemy_thrown", Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount));
                case EventType.EnemyThrowVoid: return Loc.T("nightrun.skill.log_enemy_throw_void", Name(e.UnitId), ItemKinds.Name((ItemKind)e.Amount));
                case EventType.TrapSet: return Loc.T("nightrun.skill.log_trap_set");
                case EventType.TrapTaken: return Loc.T("nightrun.skill.log_trap_taken");
                case EventType.TrapSprung: return Loc.T("nightrun.skill.log_trap_sprung", Name(e.UnitId));
                case EventType.ToolboxEquip: return Loc.T("nightrun.skill.log_toolbox_equip");

                case EventType.DualShot: return Loc.T("nightrun.skill.log_volley", HandWord(e.Amount), Obj(e.TargetId));
                case EventType.FiredAgain: return Loc.T("nightrun.skill.log_again", Name(e.UnitId), Obj(e.TargetId));
                case EventType.DualStrike: return Loc.T("nightrun.skill.log_twin", HandWord(e.Amount), Obj(e.TargetId));
                case EventType.CqbStep:
                    return e.Amount == 0 ? Loc.T("nightrun.skill.log_cqb_blade", Obj(e.TargetId))
                         : e.From.Y == 1 ? Loc.T("nightrun.skill.log_cqb_gun_bonus", Obj(e.TargetId), _b.Cfg.CqbShotBonus) : Loc.T("nightrun.skill.log_cqb_gun", Obj(e.TargetId));
                case EventType.HandShot: return Loc.T(e.Amount == 1 ? "nightrun.skill.log_hand_shot_hit" : "nightrun.skill.log_hand_shot_miss", Obj(e.TargetId));
                case EventType.HandBladeBack: return Loc.T("nightrun.skill.log_hand_blade_back");
                case EventType.HandThorn: return Loc.T("nightrun.skill.log_hand_thorn", Obj(e.TargetId));
                case EventType.Pried: return e.Amount == 0 ? Loc.T("nightrun.skill.log_pried_push", Obj(e.TargetId)) : Loc.T("nightrun.skill.log_pried_crash", Obj(e.TargetId));
                case EventType.Pinned: return Loc.T("nightrun.log.gripped_ally", Name(e.TargetId), Obj(e.UnitId));
                case EventType.Unpinned: return Loc.T("nightrun.ally.log_unpinned", Name(e.TargetId), Obj(e.UnitId));
                case EventType.Struggled: return e.Amount > 0 ? Loc.TN("nightrun.ally.log_struggled", e.Amount, Name(e.UnitId), e.Amount) : Loc.T("nightrun.ally.log_broke_free", Name(e.UnitId));
                case EventType.Shifted: return IsYou(e.UnitId) ? Loc.TN("nightrun.ally.log_shifted_you", e.Amount, e.Amount) : Loc.TN("nightrun.ally.log_shifted", e.Amount, Name(e.UnitId), e.Amount);
                case EventType.Knocked: return e.Amount == 0 ? Loc.T("nightrun.skill.log_knocked", Name(e.TargetId)) : Loc.T("nightrun.skill.log_knocked_crash", Name(e.TargetId));
                case EventType.Crashed:
                    return e.TargetId >= 0 ? Loc.T("nightrun.skill.log_crashed_into", Name(e.UnitId), Obj(e.TargetId), e.Amount) : Loc.T("nightrun.skill.log_crashed", Name(e.UnitId), e.Amount);
                case EventType.Ached: return Loc.T("nightrun.card.log_ache", Name(e.UnitId), e.Amount);
                case EventType.Breathed:
                    return e.TargetId > 0 || e.From.X > 0 ? Loc.T("nightrun.skill.log_breathed", e.Amount, e.TargetId, e.From.X) : Loc.T("nightrun.skill.log_breathed_plain", e.Amount);
                case EventType.Energized: return Loc.T("nightrun.skill.log_energized", e.Amount);

                case EventType.Guarding: return Loc.T("nightrun.skill.log_guarding");
                case EventType.Sprinted: return Loc.TN("nightrun.skill.log_sprinted", e.Amount, e.Amount);
                case EventType.Guarded: return Loc.T("nightrun.skill.log_guarded", e.Amount, e.TargetId);
                case EventType.Suppressed: return Loc.TN("nightrun.skill.log_suppressed", e.Amount, Name(e.TargetId), e.Amount);
                case EventType.Pierced: return e.Amount >= 1 ? Loc.T("nightrun.skill.log_pierced_hit", Obj(e.TargetId)) : Loc.T("nightrun.skill.log_pierced_miss", Obj(e.TargetId));
            }
            return null;
        }


        private static int _crashFloats;


        private static void SkillFloat(BattleEvent e)
        {
            if (_fxLayer == null || _b == null) return;
            switch (e.Type)
            {
                case EventType.Reacted: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.float_reacted"), Ui.Warn, _cell); break;
                case EventType.Countered: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.float_countered"), Ui.Warn, _cell); break;
                case EventType.TrapSprung: Floater.Spawn(_fxLayer, e.To, Chest(e.To), Loc.T("nightrun.skill.float_trapped"), Ui.Bad, _cell); break;
                case EventType.EnemyThrown: if (!FeelOn) Floater.Spawn(_fxLayer, e.To, Center(e.To), ItemKinds.Name((ItemKind)e.Amount), Ui.Warn, _cell); break;
                case EventType.Dazzled: Floater.Spawn(_fxLayer, PosOf(e.TargetId), Chest(PosOf(e.TargetId)), Loc.T("nightrun.skill.float_dazzled"), Ui.Warn, _cell); break;

                case EventType.Pried: case EventType.Knocked:
                    if (e.Amount == 1) { _crashFloats = 0; Floater.Spawn(_fxLayer, e.From, Chest(e.From), Loc.T("nightrun.skill.float_crash"), Ui.Warn, _cell); }
                    break;
                case EventType.Crashed:
                    {

                        if (e.Amount <= 0) break;
                        Pos pp = PosOf(e.UnitId);
                        string pain = Loc.T("nightrun.skill.float_pain", e.Amount);

                        After(0.35f + 0.45f * (_crashFloats++ % 2), () => Floater.Spawn(_fxLayer, pp, Chest(pp), pain, Ui.Bad, _cell));
                        break;
                    }
                case EventType.Ached:
                    {

                        Pos ap = PosOf(e.UnitId);
                        string ache = Loc.T("nightrun.skill.float_pain", e.Amount);
                        After(0.35f, () => Floater.Spawn(_fxLayer, ap, Chest(ap), ache, Ui.Bad, _cell));
                        break;
                    }
                case EventType.Breathed: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.float_stamina", e.Amount), Ui.Good, _cell); break;
                case EventType.Energized: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.float_stamina", e.Amount), Ui.Good, _cell); break;

                case EventType.Sprinted: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.sprint"), Ui.Good, _cell); break;
                case EventType.Guarded: Floater.Spawn(_fxLayer, PosOf(e.UnitId), Chest(PosOf(e.UnitId)), Loc.T("nightrun.skill.float_guarded", e.Amount), Ui.Good, _cell); break;

                case EventType.Suppressed: LandFloat(e.TargetId, Loc.T("nightrun.skill.float_suppressed"), Ui.Warn); break;


                case EventType.Pierced:
                    if (e.Amount >= 1)
                    {
                        Pos to = e.To;
                        After(0.4f, () => Floater.Spawn(_fxLayer, to, Chest(to), Loc.T("nightrun.skill.float_pierced"), Ui.Warn, _cell));
                    }
                    break;
            }
        }






        private static float SkillBeat(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.Reacted:
                    _reactGunHand = e.Amount;
                    return 0.30f;
                case EventType.Countered:
                    return 0.22f;
                case EventType.TrapSprung:
                    _beatShakeId = e.UnitId;
                    return 0.30f;
                case EventType.EnemyThrown:
                    _beatLungeId = e.UnitId;
                    _beatLungeAt = e.To;
                    return 0.40f;

                case EventType.DualShot:
                    _reactGunHand = e.Amount;
                    _dualHand = e.Amount;
                    return 0.06f;

                case EventType.FiredAgain:
                    _reactGunHand = e.Amount;
                    return 0.18f;

                case EventType.DualStrike:
                    _strikeHand = e.Amount;
                    return 0.05f;

                case EventType.CqbStep:
                    if (e.Amount == 0) { _strikeHand = e.From.X; return 0.05f; }
                    _reactGunHand = e.From.X;
                    _dualHand = -1;
                    return 0.12f;

                case EventType.Pried:
                    _beatLungeId = e.UnitId;
                    _beatLungeAt = e.From;
                    if (e.Amount == 0)
                    {
                        _beatMoveId = e.TargetId;
                        _beatMoveFrom = e.From;
                        _beatMoveCells = 1;
                        _beatMovePath = new List<Pos> { e.From, e.To };
                        return 0.30f;
                    }
                    _beatShakeId = e.TargetId;
                    return 0.35f;

                case EventType.AllyBeam:
                    if (e.From == e.To) return 0f;
                    return BeamBeat(e);

                case EventType.AllyBlast: return AirBlastBeat(e);
                case EventType.AllyDrop: return AirDropBeat(e);

                case EventType.Pinned:
                    _beatLungeId = e.TargetId;
                    _beatLungeAt = e.From;
                    _beatShakeId = e.UnitId;
                    return 0.35f;
                case EventType.Struggled:
                    _beatShakeId = e.UnitId;
                    return 0.35f;
                case EventType.Unpinned: return 0.15f;

                case EventType.Shifted:
                    bool first, last;
                    bool popped = InPopper(e.Type, out first, out last);
                    _beatMoveId = e.UnitId;
                    _beatMoveFrom = e.From;
                    _beatMoveCells = popped ? 2 : 1;
                    _beatMovePath = new List<Pos> { e.From, e.To };
                    return !popped ? 0.25f : last ? PopperFlight : PopperStep;
                case EventType.PopperFired: return PopperBeat(e);
                case EventType.CaneHooked: return CaneBeat(e);
                case EventType.Shattered: return ShatterBeat(e);

                case EventType.Knocked:
                    if (e.Amount == 0)
                    {
                        _beatMoveId = e.TargetId;
                        _beatMoveFrom = e.From;
                        _beatMoveCells = 1;
                        _beatMovePath = new List<Pos> { e.From, e.To };
                        return 0.25f;
                    }
                    _beatShakeId = e.TargetId;
                    return 0.25f;

                case EventType.Crashed: case EventType.Ached:
                    _beatShakeId = e.UnitId;
                    if (!InPopper(e.Type, out first, out last)) return 0.25f;
                    if (first) Shake(0.035f, 0.12f);
                    return last ? 0.25f : PopperStep;

                case EventType.HandThorn:
                    _beatShakeId = e.TargetId;
                    return 0.25f;

                case EventType.HandShot:
                    {
                        Vector2 a = Chest(e.From), b = Chest(e.To);
                        if (e.Amount == 0)
                        {
                            Vector2 d = (b - a).normalized;
                            b += d * _cell * 0.6f + new Vector2(-d.y, d.x) * _cell * 0.25f;
                            Floater.Spawn(_fxLayer, e.To, Chest(e.To), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                        }
                        return Tracer.Spawn(_fxLayer, a, b, _cell) + 0.15f;
                    }

                case EventType.Pierced:
                    {
                        if (e.Amount == 2) return 0f;
                        Vector2 a = Chest(e.From), b = Chest(e.To);
                        if (e.Amount == 0)
                        {
                            Vector2 d = (b - a).normalized;
                            b += d * _cell * 0.6f + new Vector2(-d.y, d.x) * _cell * 0.25f;
                            Floater.Spawn(_fxLayer, e.To, Chest(e.To), Loc.T("nightrun.battle.float_miss"), Ui.Dim, _cell);
                        }
                        return Tracer.Spawn(_fxLayer, a, b, _cell) + 0.05f;
                    }

                case EventType.Guarded:
                    _beatShakeId = e.UnitId;
                    return 0.15f;
            }
            return 0f;
        }


        private static WeaponSpec ShotGun()
        {
            if (_reactGunHand >= 0)
            {
                WeaponSpec w = _b.WeaponInHand(_reactGunHand);
                if (w != null && w.IsGun) return w;
            }
            return PlayerGun();
        }







        internal static string DevSkillMenuRows
        {
            get
            {
                if (_b == null) return "";
                var parts = new List<string>();
                foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns)
                    if (kv.Value != null) parts.Add(SkillLabel(kv.Key) + (kv.Value.Usable ? " 亮" : " 暗") + (kv.Value.Primary ? " 按下" : ""));

                return parts.Count == 0 ? "（无）" : string.Join("｜", parts.ToArray());
            }
        }


        internal static string DevBarLayout
        {
            get
            {
                string group = _skillBtns.Count == 0 ? "框 无" : "框 x " + Mathf.Round(_barPermRight + SkillGroupGap) + "–" + Mathf.Round(_skillRight) + "（" + _skillBtns.Count + " 个）";
                float hw = _hintText != null ? _hintText.rectTransform.sizeDelta.x : 0f;
                return group + "，常驻 x " + Mathf.Round(_barPermX) + "–" + Mathf.Round(_barPermRight) + "，底栏宽 " + CanvasW + "，讲解宽 " + Mathf.Round(hw)
                     + "，讲解字号 " + (_hintText != null ? _hintText.fontSize.ToString("0.#") : "?")
                     + (_skillBtns.Count == 0 ? "" : "，框实际右沿 " + Mathf.Round(_skillRight) + "，按钮宽 " + Mathf.Round(_skillW) + "、间距 " + _skillStep.ToString("0.#") + "，相邻按钮不相交 " + (_skillStep >= _skillW + 2f ? "是" : "否"));
            }
        }


        internal static string DevSkillTip(string prefix)
        {
            if (_b == null) return null;
            foreach (SkillRow r in SkillRows()) if (SkillLabel(r).StartsWith(prefix)) return SkillTip(r);
            return null;
        }


        internal static int DevSelectHand(int hand) { SelectHand(hand); return _hand; }


        internal static int DevDualFirst { get { return _dualFirst; } }


        internal static string DevHoverSkillRow(int i)
        {
            if (i < 0 || i >= _skillTips.Count) return null;
            _btnTip = _skillTips[i];
            Refresh(false);
            return _btnTip();
        }





        internal static bool DevPickSkill(string name)
        {
            if (_playing) FinishPlayback();
            if (name == "charge")
            {

                if (_btnCharge == null || _btnCharge.OnClick == null) return false;
                _btnTip = null;
                _btnCharge.OnClick();
                return true;
            }
            SkillRow want = name == "watch" ? SkillRow.Watch : name == "retaliate" ? SkillRow.Retaliate : name == "dazzle" ? SkillRow.Dazzle
                          : name == "pry" ? SkillRow.Pry : name == "volley" ? SkillRow.Volley : name == "twin" ? SkillRow.TwinStrike
                          : name == "cqb" ? SkillRow.Cqb : name == "breathe" ? SkillRow.Breathe : name == "guard" ? SkillRow.Guard : name == "sprint" ? SkillRow.Sprint : name == "repair" ? SkillRow.Repair
                          : name == "laser" ? SkillRow.Laser : name == "light" ? SkillRow.Light : name == "knock" ? SkillRow.Knock : name == "power" ? SkillRow.PowerShock : name == "handshot" ? SkillRow.HandShot
                          : name == "set" ? SkillRow.SetTrap : SkillRow.TakeTrap;
            UiButton btn = null;
            if (want == SkillRow.Breathe) btn = _btnBreathe;
            else
            {
                Refresh(false);
                foreach (KeyValuePair<SkillRow, UiButton> kv in _skillBtns) if (kv.Key == want) btn = kv.Value;
            }
            if (btn == null || btn.OnClick == null) return false;
            _btnTip = null;
            btn.OnClick();
            return true;
        }


        internal static string DevTrapCells
        {
            get
            {
                if (_trapMode == 0) return "";
                var parts = new List<string>();
                foreach (Pos c in TrapCells()) parts.Add("(" + c.X + "," + c.Y + ")" + (_trapPick.HasValue && _trapPick.Value == c ? "*" : ""));
                return string.Join(" ", parts.ToArray());
            }
        }


        internal static Pos DevFirstTrapCell()
        {
            foreach (Pos c in TrapCells()) return c;
            return new Pos(-1, -1);
        }


        internal static void DevConfirm() { Confirm(); }


        internal static bool DevChargeUsable { get { return _btnCharge != null && _btnCharge.Usable; } }
        internal static string DevChargeWhy { get { return _b == null ? "" : ChargeWhy(); } }
        internal static string DevChargeTip { get { return _b == null ? "" : ChargeBtnTip(); } }
        internal static bool DevChargeMode { get { return _trapMode == SkillPickCharge; } }
        internal static int DevChargePickable { get { return _trapMode == SkillPickCharge ? TrapCells().Count : 0; } }

        internal static string DevHoverCharge()
        {
            if (_btnCharge == null) return null;
            _btnTip = ChargeBtnTip;
            Refresh(false);
            return _btnTip();
        }


        internal static bool DevBreatheUsable { get { return _btnBreathe != null && _btnBreathe.Usable; } }


        internal static string DevSkillHint { get { return _btnTip != null ? _btnTip() : _hint; } }
    }
}
