using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{











    internal static partial class BattleView
    {
        private const string Rule = "\u0003";
        private const char Head = '\u0001';
        private const char Faint = '\u0002';
        private const char Cell = '\t';

        private static bool _detailHeld;


        internal static bool DevFold;


        private static bool _devDetail;

        internal static string DevSetDetail(bool on)
        {
            _devDetail = on;
            GameBridge.DevTipFull = on;
            PaintNow(false);
            return on ? "明细常开（像按住明细键）" : "明细照常（按住明细键才展开）";
        }

        private static bool DetailOn { get { return _devDetail || (RealInputBlocked ? !DevFold || ModSettings.DetailPinned : _detailHeld); } }


        private static void DetailTick()
        {

            bool held = !RealInputBlocked && (ModSettings.DetailPinned || (!KeyBindHelper.SuppressHotkeys && KeyBinds.Held(KeyBinds.Detail)));
            if (held == _detailHeld) return;
            _detailHeld = held;
            Refresh(false);
        }


        private static string TableRow(string s)
        {
            int i = s.LastIndexOf(' ');
            return i <= 0 ? s : s.Substring(0, i) + Cell + s.Substring(i + 1);
        }


        private static void CalcRows(List<string> rows, string calc)
        {
            foreach (string part in calc.Split(new[] { "，", ", " }, System.StringSplitOptions.RemoveEmptyEntries))
                rows.Add(TableRow(char.ToUpperInvariant(part[0]) + part.Substring(1)));
        }


        private static string JamRow(HeldItem held, int permille)
        {
            string s = JamLine(held, permille);
            if (held != null && held.Weapon != null && held.Weapon.Runaway) return s;
            for (int i = 1; i < s.Length; i++)
                if (char.IsDigit(s[i])) return s.Substring(0, i).TrimEnd() + Cell + s.Substring(i);
            return s;
        }


        private static string CritRow(string s)
        {
            int i = s.LastIndexOf('：');
            if (i < 0) i = s.LastIndexOf(':');
            return i <= 0 ? s : s.Substring(0, i) + Cell + s.Substring(i + 1).TrimStart();
        }

        private static string CritShortRow(int permille) { return TableRow(Shown.T("nightrun.battle.row_crit_short", Shown.A(ShownItem.Crit, permille, GunPanel.Pct1(permille)))); }


        private static void StrayRows(List<string> rows, ShotPreview v)
        {
            if (v.Strays == null) return;
            for (int i = 0; i < v.Strays.Count && i < 3; i++)
                rows.Add(Loc.T("nightrun.battle.row_strays", Name(v.Strays[i].UnitId)) + Cell + Shown.Put(ShownItem.HitRow, v.Strays[i].Pct, tag: "stray", on: v.Strays[i].UnitId) + "%");
        }

        private static string PierceRow(ShotPreview v) { return TableRow(Shown.T("nightrun.skill.row_pierce", Name(v.PierceId), Shown.A(ShownItem.HitRow, v.PiercePct, tag: "pierce", on: v.PierceId))); }


        private static bool PierceUnlisted(ShotPreview v)
        {
            if (v.PierceId < 0) return false;
            if (v.Strays != null) foreach (StrayOdds o in v.Strays) if (o.UnitId == v.PierceId) return false;
            return true;
        }


        private static void AddDetailHint(List<string> rows) { if (!_forPonder) rows.Add(DetailHint()); }

        private static string DetailHint(){ return Faint + Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail)); }


        private static void ArmorRows(List<string> rows, List<StatRow> hit)
        {
            List<StatRow> armor = hit.FindAll(r => r.Row == StatLines.OwnArmorRow || r.Row == StatLines.TheirArmorRow);
            foreach (StatRow r in armor) Shown.Put(ShownItem.HitRow, System.Math.Abs(r.Value), tag: r.Id);
            CalcRows(rows, RestParts(new RowTake(armor)));
        }


        private static void GunBadge(Unit t, int gun, ShotPreview v, string damage, UnityEngine.Color color)
        {
            HeldItem held = _b.MyHand(gun);
            var rows = new List<string>();
            string kick = DrawKickPreview(gun, t.Pos), part = PartHitRow(v, t);
            if (!DetailOn)
            {
                if (part != null) rows.Add(part);
                if (v.ShieldId > 0) rows.Add(Loc.T("nightrun.battle.row_shielded", Name(v.ShieldId)));
                if (v.BlockPct > 0 && v.BlockerId >= 0) rows.Add(TableRow(BlockRow(v)));
                rows.Add(Rule);
                ArmorRows(rows, v.Rows);
                if (ShowsCrit(v)) rows.Add(CritShortRow(v.CritPermille));
                rows.Add(JamRow(held, v.JamPermille));
                ModeRows(rows, v);
                if (kick != null) rows.Add(kick);
                if (PierceUnlisted(v)) rows.Add(PierceRow(v));
                StrayRows(rows, v);
                AddDetailHint(rows);
                PartRows(rows, t, gun);
                Badge(t.Pos, Loc.T("nightrun.battle.badge_hit", v.Chance), damage, color, rows.ToArray());
                return;
            }

            CalcRows(rows, ShotCalc(v, false));
#if !NR_RELEASE
            DevRowsMatch("开枪牌子", rows, v.FirstPct);
#endif
            bool twoSections = v.DodgePct > 0;
            if (twoSections)
            {
                var dodge = new List<string>();
                DodgeRows(dodge, v);
                TwoSections(rows, v.FirstPct, v.DodgePct, dodge);
            }
            if (part != null) { rows.Insert(0, Rule); rows.Insert(0, part); }
            int calcEnd = rows.Count;
            if (v.BlockPct > 0 && v.BlockerId >= 0) rows.Add(TableRow(BlockRow(v)));
            if (v.Shots > 1 && v.ShotChances != null)
            {

                int rcSecond, rcLastNo, rcLast;
                if (Battle.RecoilCard(v.Recoil, out rcSecond, out rcLastNo, out rcLast))
                    rows.Add(rcLastNo > 2 ? Loc.T("nightrun.battle.row_recoil", rcSecond, rcLastNo, rcLast) : Loc.T("nightrun.battle.row_recoil_two", rcSecond));

                if (v.SweepIds != null)
                {
                    var order = new List<string>();
                    foreach (int sid in v.SweepIds) { string sn = Name(sid); if (!order.Contains(sn)) order.Add(sn); }
                    if (order.Count > 0) rows.Add(Loc.T("nightrun.battle.row_sweep", string.Join(Loc.T("nightrun.battle.list_sep"), order.ToArray())));
                }
            }
            if (v.PierceId >= 0) rows.Add(PierceRow(v));
            StrayRows(rows, v);

            if (twoSections && rows.Count > calcEnd) rows.Insert(calcEnd, Rule);

            rows.Add(Rule);
            rows.Add(Head + damage);
            if (v.ShieldId > 0) rows.Add(Loc.T("nightrun.battle.row_shielded", Name(v.ShieldId)));
            if (v.AimStacks > 0)
            {

                rows.Add(TableRow(AimDamageRow(v.AimStacks, _b.AimDamageTextOf(_b.WeaponInHand(gun), v.AimStacks))));
                if (v.AimOverflowBonus > 0) CalcRows(rows, Loc.T("nightrun.skill.row_aim_overflow", v.AimOverflowBonus));
                if (v.Shots > 1 && v.ShotChances != null) rows.Add(TableRow(Loc.T("nightrun.battle.row_burst_aim_first", v.LaterDamage)));
            }
            else if (v.AimOverflowBonus > 0) rows.Add(TableRow(Loc.T("nightrun.skill.row_hit_overflow", v.AimOverflowBonus)));
            if (v.OverPenCut > 0) rows.Add(TableRow(Loc.T("nightrun.skill.row_overpen", v.OverPenCut)));
            if (v.Sneak) rows.Add(TableRow(Loc.T("nightrun.skill.row_sneak", v.SneakDamage)));
            if (v.Rounds == AmmoKind.Piercing) rows.Add(TableRow(Loc.T("nightrun.battle.row_piercing", _b.RoundsPctOf(_b.WeaponInHand(gun), v.Rounds))));
            else if (v.Rounds == AmmoKind.NonLethal) rows.Add(Loc.T("nightrun.battle.row_nonlethal", _b.RoundsPctOf(_b.WeaponInHand(gun), v.Rounds)));
            if (ShowsCrit(v)) rows.Add(CritRow(CritLine(v.CritPermille, v.CritStyle, v.CritComposure)));

            rows.Add(Rule);
            if (v.Peek) rows.Add(Loc.T("nightrun.battle.row_peek"));
            rows.Add(JamRow(held, v.JamPermille));
            ModeRows(rows, v);
            if (kick != null) rows.Add(kick);
            PartRows(rows, t, gun);
            Badge(t.Pos, Loc.T("nightrun.battle.badge_hit", v.Chance), "", color, rows.ToArray());
        }


        private static void ModeRows(List<string> rows, ShotPreview v)
        {
            if (v.Gives != null)
            {
                var what = new List<string>();
                foreach (HitGives g in v.Gives)
                {
                    string s = g.State != null ? StateName(g.State) : g.Bleed ? Loc.T("nightrun.status.bleed") : Loc.TN("nightrun.battle.gives_stun", g.StunTurns, g.StunTurns);
                    if (s != null && !what.Contains(s)) what.Add(s);
                }
                if (what.Count > 0) rows.Add(TableRow(Loc.T("nightrun.battle.row_gives", string.Join(Loc.T("nightrun.battle.list_sep"), what.ToArray()))));
            }
            if (v.Again > 0) rows.Add(TableRow(Loc.T("nightrun.battle.row_again", v.Again)));
            if (v.Unsure) rows.Add(TableRow(Loc.T("nightrun.battle.row_unsure")));
            else if (v.Depends) rows.Add(TableRow(Loc.T("nightrun.battle.row_depends")));
            else if (v.Chancy) rows.Add(TableRow(Loc.T("nightrun.battle.row_chancy")));
        }


        private static string StateName(ModStateDef d)
        {
            if (d.Badge == null) return null;
            string s = GameText.OfMod(d.Source, d.Badge);
            try { return string.Format(s, d.ValuesOf(new ModState(d.Id))); }
            catch (System.FormatException) { return s; }
        }


        private static void TwoSections(List<string> rows, int first, int dodged, List<string> dodge)
        {
            rows.Insert(0, Head + Loc.T("nightrun.battle.sec_hit"));
            rows.Add(TableRow(Loc.T("nightrun.battle.sum_hit", first)));
            rows.Add(Rule);
            rows.Add(Head + Loc.T("nightrun.battle.sec_dodge"));
            rows.AddRange(dodge);
            rows.Add(TableRow(Loc.T("nightrun.battle.sum_dodge", dodged)));
            rows.Add(Rule);
            rows.Add(Head + Loc.T("nightrun.battle.sum_formula", first, 100 - dodged, HitOdds.Both(first, dodged)));
        }





        private static void MeleeBadge(Unit t, MeleeOdds mo, int hand, string big, string damage, UnityEngine.Color color, List<string> after, string sneakRow)
        {
            bool crit = mo.CritStyle > 0 && !mo.CritImmune;
            var rows = new List<string>();
            if (!DetailOn)
            {
                rows.Add(Rule);
                ArmorRows(rows, mo.Rows);
                if (crit) rows.Add(CritShortRow(mo.CritPermille));
                if (after != null) rows.AddRange(after);
                AddDetailHint(rows);
                Badge(t.Pos, big, damage, color, rows.ToArray());
                return;
            }
            CalcRows(rows, MeleeCalc(mo, false));
            if (mo.Odds.G > 0)
            {
                var dodge = new List<string>();
                DodgeRow(dodge, "nightrun.battle.dod_melee", mo.DodgePenalty);
                TwoSections(rows, mo.Odds.A, mo.Odds.G, dodge);
            }
            rows.Add(Rule);
            rows.Add(Head + damage);
            if (mo.Rows.Of("aim.melee") > 0) rows.Add(TableRow(AimDamageRow(1, _b.AimDamageTextOf(_b.WeaponInHand(hand), 1))));
            if (sneakRow != null) rows.Add(TableRow(sneakRow));
            if (crit) rows.Add(CritRow(CritLine(mo.CritPermille, mo.CritStyle, mo.CritComposure)));
            if (after != null && after.Count > 0) { rows.Add(Rule); rows.AddRange(after); }
            Badge(t.Pos, big, "", color, rows.ToArray());
        }
    }
}
