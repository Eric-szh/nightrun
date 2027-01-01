using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static partial class BattleView
    {

        private static bool RamPicked { get { return _trapMode == SkillPickCharge && _trapPick.HasValue && _b.UnitAt(_trapPick.Value) == null; } }


        private static void RamCells(HashSet<Pos> set)
        {
            int hand = ChargeHand();
            for (int y = 0; y < _b.Grid.H; y++)
                for (int x = 0; x < _b.Grid.W; x++)
                {
                    var p = new Pos(x, y);
                    if (_b.UnitAt(p) == null && _b.RamActions(hand, p).Count > 0) set.Add(p);
                }
        }


        private static bool RamAny(out string shortWhy)
        {
            shortWhy = null;
            int hand = ChargeHand();
            for (int y = 0; y < _b.Grid.H; y++)
                for (int x = 0; x < _b.Grid.W; x++)
                    foreach (BattleAction a in _b.RamTries(hand, new Pos(x, y)))
                    {
                        ActionQuote q = PlayScreen.Asked.Quote(a);
                        string why;
                        if (CanDo(a, out why)) return true;
                        if (q.ShortOfPoints) shortWhy = q.Why;
                    }
            return false;
        }


        private static bool RamNearest(Pos at, out BattleAction best)
        {
            return NearestOf(_b.RamActions(ChargeHand(), at), out best);
        }


        private static Pos? RamShownAt()
        {
            if (_b == null || _trapMode != SkillPickCharge) return null;
            if (RamPicked) return _trapPick;
            if (_trapPick.HasValue || _hoverX < 0) return null;
            var p = new Pos(_hoverX, _hoverY);
            return _b.UnitAt(p) == null && TrapCells().Contains(p) ? p : (Pos?)null;
        }


        private static HashSet<Pos> RamConeShown()
        {
            var set = new HashSet<Pos>();
            Pos? at = RamShownAt();
            BattleAction a;
            if (!at.HasValue || !RamNearest(at.Value, out a)) return set;
            BattleAction hover;
            if (_hoverX >= 0 && LandingAt(new Pos(_hoverX, _hoverY), out hover)) a = hover;
            set.UnionWith(_b.RamCone(a.Cell, a.Cell2));
            return set;
        }


        private static bool RamClick(Pos p)
        {
            if (_trapMode != SkillPickCharge || _b.UnitAt(p) != null || !TrapCells().Contains(p)) return false;
            if (_trapPick.HasValue && _trapPick.Value == p) { RamGo(); return true; }
            _trapPick = p;
            _hint = Loc.T("nightrun.battle.charge_ram_picked", KeyBinds.Name(KeyBinds.Confirm));
            Refresh(false);
            return true;
        }

        private static void RamGo()
        {
            BattleAction a;
            if (!RamNearest(_trapPick.Value, out a)) return;
            ProbeLog.Line("[战斗] 冲锋撞 (" + a.Cell2.X + "," + a.Cell2.Y + ")：落脚格 (" + a.Cell.X + "," + a.Cell.Y + ")");
            Do(a, Loc.T("nightrun.skill.why_fail"));
        }


        private static bool DrawRam()
        {
            Pos? at = RamShownAt();
            if (!at.HasValue) return false;
            BattleAction a;
            if (!RamNearest(at.Value, out a)) return true;
            bool picked = RamPicked;
            bool chose = DrawLandings(picked ? _b.RamActions(ChargeHand(), at.Value) : null, ref a);
            foreach (Pos c in _b.RamCone(a.Cell, a.Cell2)) _badgeKeepMore.Add(new Rect(_ox + c.X * _cell, _oy + c.Y * _cell, _cell, _cell));
            WalkInPreview pv = _b.PreviewWalkIn(a);
            Shown.Open("charge", Mine(a));
            List<string> rows = WalkInRows(a, pv);
            string hint = ChargeHint(chose, false, picked);
            RamPreview ram = _b.PreviewRam(a);
            if (!pv.Ok || ram == null)
                Badge(at.Value, Loc.T("nightrun.battle.badge_cannot_attack"), hint, Ui.Dim, rows.ToArray());
            else
            {
                if (pv.Runup) rows.Add(RunupRow());
                RamRows(a, ram, rows);
                Badge(at.Value, Loc.T(ram.Tips ? "nightrun.battle.badge_ram_tip" : "nightrun.battle.badge_ram_smash"), hint, Ui.Good, rows.ToArray());
            }
            _badgeKeep = null;
            _badgeKeepMore.Clear();
            return true;
        }


        private static void RamRows(BattleAction a, RamPreview ram, List<string> rows)
        {
            ActionForecast f = PlayScreen.Asked.Forecast(Mine(a));
            var ids = new List<int>();
            foreach (HitForecast h in f.Hits) if (!ids.Contains(h.OnId)) ids.Add(h.OnId);
            if (ids.Count == 0) { rows.Add(Loc.T("nightrun.battle.ram_row_none")); return; }
            HpAim(a, ids.ToArray());
            foreach (int id in ids)
            {
                int damage = 0, pin = 0;
                foreach (HitForecast h in f.Hits)
                {
                    if (h.OnId != id) continue;
                    if (h.Rule == "Shelf") pin += h.Plain.Pain; else damage += h.Plain.Damage;
                }
                string row = Loc.T("nightrun.battle.ram_row", Name(id), Shown.Put(ShownItem.Damage, damage, on: id));
                if (pin > 0) row += Loc.T("nightrun.battle.ram_row_pin", pin);
                foreach (RamPush push in ram.Pushes)
                {
                    if (push.Id != id) continue;
                    if (push.Stuck) { row += Loc.T("nightrun.battle.ram_row_stuck", push.Pain); continue; }
                    row += Loc.T("nightrun.battle.ram_row_push");
                    Vector2 from = Center(push.From), to = Center(push.To);
                    Ui.Line(_aimLayer, from.x, from.y, to.x, to.y, 2f, new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.9f));
                }
                rows.Add(row);
            }
        }
    }
}
