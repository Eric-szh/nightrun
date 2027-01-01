using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{








    internal static partial class BattleView
    {
        private const char TableTip = '\u0004';
        private const string TipHot = "#E6C24C";
        private const string TipDim = "#6C7074";
        private const int TipBody = 13, TipBig = 22;

        private static string Sized(string s, int size) { return "<size=" + size + ">" + s + "</size>"; }
        private static string Bold(string s) { return "<b>" + s + "</b>"; }
        private static string Small(string s) { return Sized(Gray(s), TipSmall); }
        private static string Hot(string s) { return "<color=" + TipHot + ">" + Bold(s) + "</color>"; }
        private static string TwoEnds(string left, string value) { return left + Cell + value; }


        private static string FoeLimitName(ShotPreview v)
        {
            bool up = Battle.FoeShotLimit(v) > 0;
            return v.Sure && up ? Loc.T("nightrun.report.sure") : Loc.T(up ? "nightrun.battle.et_floor" : "nightrun.battle.et_cap", v.FirstPct);
        }




        private sealed class GearLine
        {
            public string Name, Value, Note;
            public bool Scary;
        }




        private static readonly Action<Unit, List<GearLine>>[] Gear = { GearArmor, GearGuns, GearMelee, GearThrown, GearUnderGrenade, GearCarry };


        private static void GearArmor(Unit u, List<GearLine> to)
        {
            if (u.Kit == null) return;
            foreach (ArmorPiece p in u.Kit.Pieces)
                to.Add(new GearLine { Name = ModItems.ArmorName(p.Id) ?? GameBridge.VanillaItemName(p.Id), Value = p.Dur + "/" + p.Max, Scary = p.Plate && p.Prot > 0 && p.Guards });
        }

        private static void GearGuns(Unit u, List<GearLine> to)
        {
            if (u.ThrewDown) return;
            bool first = true;
            string last = null;
            foreach (HeldItem g in new[] { u.Gun, u.Gun2 })
            {
                if (g == null || g.Weapon == null) continue;
                var note = new List<string>();
                if (HeldItem.ServiceOf(g) == ServiceKind.ClearJam) note.Add(Red(Loc.T("nightrun.battle.et_jammed")));
                note.Add(Loc.T("nightrun.battle.et_jam", (_b.JamChance(g.Weapon) / 10f).ToString("0.#"))
                    + (DetailOn ? Loc.T("nightrun.battle.care_paren", Weapons.CarePercent(g.Weapon.Care), CareTierName(_b.CareTierOf(g.Weapon.Care))) : ""));
                if (u.GunMods != null) foreach (string id in u.GunMods) note.Add(GameBridge.VanillaItemName(id));
                string notes = string.Join(Loc.T("nightrun.battle.list_sep"), note.ToArray());
                to.Add(new GearLine
                {
                    Name = GunName(g.Weapon),
                    Value = Loc.T("nightrun.battle.et_mag", g.Loaded, g.Weapon.Magazine) + (first ? Loc.T("nightrun.battle.et_spare", u.SpareMags) : ""),
                    Note = notes == last ? null : notes,
                    Scary = u.Gun2 != null || _b.StrongGun(g.Weapon)
                });
                first = false;
                last = notes;
            }
            if (!first && !Battle.GunHasRounds(u)) to.Add(new GearLine { Name = Loc.T("nightrun.battle.tip_out_of_ammo") });
        }

        private static void GearMelee(Unit u, List<GearLine> to)
        {
            if (u.Gun != null && u.Gun.Weapon != null) return;

            string w = WeaponOf(u) ?? GameBridge.VanillaItemName(u.MeleeId ?? u.Def.MeleeWeapon);
            if (!string.IsNullOrEmpty(w)) to.Add(new GearLine { Name = w, Scary = u.AttackClass == WeaponClass.HeavyBlade });
        }


        private static void GearThrown(Unit u, List<GearLine> to)
        {
            if (u.Grenade < 0) return;
            ThrowableDef d = Throwables.Of((ItemKind)u.Grenade);
            to.Add(new GearLine { Name = ItemKinds.Name((ItemKind)u.Grenade), Scary = d != null && !d.EnemyVsWatchOnly });
        }


        private static void GearCarry(Unit u, List<GearLine> to)
        {
            CarryKind k = _b.CarryLeft(u);
            if (k == CarryKind.None) return;
            string name = k == CarryKind.Bandage ? ItemKinds.Name(ItemKind.HemoBandage) : k == CarryKind.Oxymo ? ItemKinds.Name(ItemKind.Oxymo)
                : k == CarryKind.Nudka ? ItemKinds.Name(ItemKind.Nudka) : k == CarryKind.Flash ? ItemKinds.Name(ItemKind.Flashbang) : Loc.T("nightrun.term.item_energy_drink");
            to.Add(new GearLine { Name = name, Scary = k == CarryKind.Flash });
        }

        private static void GearUnderGrenade(Unit u, List<GearLine> to)
        {
            if (u.UnderLoaded > 0) to.Add(new GearLine { Name = Loc.T("nightrun.item.grenade25_name"), Value = "×" + u.UnderLoaded, Scary = true });
        }

        private static List<string> GearRows(Unit u)
        {
            var list = new List<GearLine>();
            foreach (Action<Unit, List<GearLine>> read in Gear) read(u, list);
            var rows = new List<string>();
            foreach (GearLine g in list)
            {
                string name = g.Scary ? Hot(g.Name) : g.Name;
                rows.Add(string.IsNullOrEmpty(g.Value) ? name : TwoEnds(name, g.Value));
                if (!string.IsNullOrEmpty(g.Note)) rows.Add(Small(g.Note));
            }
            return rows;
        }



        private static string IdentityTag(Unit u)
        {
            return "<color=" + CardCyanHex + ">" + Loc.T(u.Identity == Identity.Bystander ? "nightrun.battle.tag_bystander"
                : u.Identity == Identity.Faction ? "nightrun.battle.tag_faction" : "nightrun.battle.tag_legit") + "</color>";
        }


        private static void AddLines(List<string> rows, string s)
        {
            foreach (string l in (s ?? "").Split('\n')) if (l.Length > 0) rows.Add(l);
        }

        private static List<string> WhoRows(Unit u)
        {
            var rows = new List<string> { TwoEnds(Sized(Bold(Name(u.Id)), 18), Lb(Loc.T("nightrun.battle.et_hp")) + Sized(Bold(u.Hp + "/" + u.MaxHp), 15)) };

            var stats = new List<string>();
            if (u.FeelsPain && u.Pain > 0) stats.Add(Lb(Loc.T("nightrun.battle.et_pain")) + u.Pain + "/" + _b.Cfg.PainMax);
            if (!_b.CritImmune(u)) stats.Add(Lb(Loc.T("nightrun.battle.et_composure")) + _b.Composure(u));
            string right = string.Join("  ", stats.ToArray());
            if (!u.Pest) rows.Add(TwoEnds(IdentityTag(u), right));
            else if (right.Length > 0) rows.Add(right);

            string kindDesc = KindDesc(u);
            if (kindDesc != null) rows.Add(Small(kindDesc));
            if (!u.Pest)
            {
                string rep = RepTipLine(u);
                if (rep.Length > 0) AddLines(rows, rep);
                else if (u.Identity == Identity.Bystander) rows.Add(Loc.T("nightrun.battle.et_rep_lower"));
                else if (u.Identity == Identity.Faction && !RunSession.RepLossFree) rows.Add(Loc.T("nightrun.battle.et_rep_faction"));
                AddLines(rows, WitnessTipLine(u));
                AddLines(rows, CartelGiftLine(u));
                if (_b.IsReporter(u)) rows.Add(Red(Loc.T("nightrun.cartel.tip_reporter")));
            }
            if (u.Grown > 0) rows.Add(Loc.T("nightrun.battle.tip_devoured", u.Grown));
            if (u.Def.Basis == EnemyDefs.MeatRat && _b.KingsAlive) rows.Add(Lb(Loc.T("nightrun.battle.tip_ratking_label")) + Loc.T("nightrun.battle.tip_ratking"));
            if (u.Shields) rows.Add(Lb(Loc.T("nightrun.battle.tip_shields_label")) + Loc.T("nightrun.battle.tip_shields"));
            if (u.Waylays) rows.Add(Lb(Loc.T("nightrun.battle.tip_waylays_label")) + Loc.T("nightrun.battle.tip_waylays"));
            if (_b.IsShielded(u)) rows.Add(Lb(Loc.T("nightrun.card.tip_guard_label")) + Loc.T("nightrun.card.tip_guard", _b.Cfg.CardGuardCut));
            if (_b.IsNumb(u)) rows.Add(Lb(Loc.T("nightrun.card.tip_numb_label")) + Loc.T("nightrun.card.tip_numb", _b.Cfg.CardNumbCut));
            if (DazzledState.Now(u)) rows.Add(Loc.T("nightrun.skill.tip_dazzled", -StatLines.One("dazzle.off", Stat.Hit, new StatAsk(_b, Ways.Gun, u, null))));
            if (FearState.LeftOn(u) > 0) rows.Add(Loc.T("nightrun.status.fear_tip", _b.FearPenalty(u)));
            AddLines(rows, WoundLines(u));
            return rows;
        }




        private static void Part(List<string> rows, string name, int v)
        {
            if (v == 0) return;
            rows.Add(TwoEnds(Gray(name), "<color=" + (v > 0 ? "#D14742>+" : "#5CB870>-") + Math.Abs(v) + "</color>"));
        }


        private static void RestRows(List<string> rows, RowTake r)
        {
            foreach (KeyValuePair<string, int> x in r.Rest()) Part(rows, ModText.Row(x.Key), x.Value);
        }

        private static string BigRow(int hit, int dmg, int shots, bool reach)
        {
            string s = Loc.T("nightrun.battle.et_hit") + " " + Sized(Bold(hit + "%"), TipBig) + "    " + BigDamage(dmg)
                + (shots > 1 ? Loc.T("nightrun.battle.et_shots", shots) : "");
            return reach ? s : Gray(s);
        }

        private static string SumRow(string name, string value, bool reach)
        {
            string l = Sized(Bold(name), 15), r = Sized(Bold(value), 18);
            return reach ? TwoEnds(l, r) : TwoEnds(Gray(l), Gray(r));
        }

        private static string AttackHead(string s, bool reach) { return reach ? Red(s) : Gray(s); }

        private static void CritPart(List<string> rows, int permille, int style, int composure, int lastShot = 0)
        {
            if (permille > 0) rows.Add(TwoEnds(Gray(DetailOn ? Loc.T("nightrun.battle.et_crit_detail", style, composure) : Loc.T("nightrun.battle.et_crit")), GunPanel.Pct1(permille) + "%"));

            if (lastShot > 1) rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_last_round", lastShot)), GunPanel.Pct1(1000) + "%"));
        }


        private static void TailParts(Unit t, List<string> rows, int crit, int style, int composure, int tear, int lastShot = 0)
        {
            if (crit <= 0 && tear <= 0 && lastShot <= 1) return;
            rows.Add(Rule);
            CritPart(rows, crit, style, composure, lastShot);
            if (tear > 0) rows.Add(TwoEnds(Gray(Whom(t, "nightrun.battle.et_armor_tear")), "<color=#D14742>-" + tear + "</color>"));
        }


        private static void YourDodgeRows(Unit t, List<string> rows, int first, int dodged, int sum)
        {
            if (dodged <= 0) return;
            rows.Add(TwoEnds(Loc.T("nightrun.battle.et_first"), first + "%"));
            rows.Add(Rule);
            rows.Add(TwoEnds(Gray(Whom(t, "nightrun.battle.et_your_dodge")), "<color=#5CB870>+" + sum + "</color>"));
            rows.Add(TwoEnds(Loc.T("nightrun.battle.et_dodge_sum"), dodged + "%"));
            rows.Add(Loc.T("nightrun.battle.sum_formula", first, 100 - dodged, HitOdds.Both(first, dodged)));
            rows.Add(Rule);
        }


        private static List<string> MeleeRows(Unit u, bool charge, bool reach)
        {
            Unit t = _b.TargetFor(u);
            FoeMeleeParts m = _b.FoeMelee(u, charge);
            if (_b.AttackBroken(u)) return new List<string> { Gray(Whom(t, "nightrun.battle.et_melee")), Struck(BigRow(m.Chance, m.Damage, 1, true)) };
            var rows = new List<string> { AttackHead(Whom(t, "nightrun.battle.et_melee"), reach) };
            int crit = _b.EnemyMeleeCrit(u, t), composure = _b.Composure(t);
            if (!DetailOn)
            {
                rows.Add(BigRow(m.Chance, m.Damage, 1, reach));
                CritPart(rows, crit, u.MeleeStyle, composure);
                return rows;
            }
            rows.Add(SumRow(Loc.T("nightrun.battle.et_hit"), m.Chance + "%", reach));
            rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_melee_base")), m.Base.ToString()));
            Part(rows, Loc.T("nightrun.battle.intent_charge_title"), m.Charge);
            var hit = new RowTake(m.Rows);
            Part(rows, Loc.T("nightrun.battle.et_fierce"), hit.Take("fierce"));
            Part(rows, Loc.T("nightrun.battle.et_card"), hit.Take("card"));
            Part(rows, Loc.T("nightrun.battle.et_their_pain"), hit.Take("pain"));
            Part(rows, Loc.T("nightrun.battle.et_their_head"), hit.Take("wound"));
            Part(rows, Loc.T("nightrun.battle.et_their_dazzle"), hit.Take("dazzle"));
            Part(rows, Whom(t, "nightrun.battle.et_your_dodge"), -Math.Min(0, m.Dodge));
            Part(rows, Whom(t, "nightrun.battle.et_your_armor"), hit.Take(StatLines.TheirArmorRow));
            Part(rows, Loc.T("nightrun.battle.et_your_luck"), hit.Take("luck.them"));
            RestRows(rows, hit);
            Part(rows, Loc.T(m.Limit < 0 ? "nightrun.battle.et_cap" : "nightrun.battle.et_floor", m.FirstPct), m.Limit);
            YourDodgeRows(t, rows, m.FirstPct, m.DodgePct, m.Dodge);
            rows.Add(SumRow(Loc.T("nightrun.battle.et_damage"), m.Damage.ToString(), reach));
            if (m.Damage != m.DamageBase) rows.Add(TwoEnds(Gray(_b.CurrentCard(u) != null ? CardName(u, u.Intent.Card) : Loc.T("nightrun.battle.et_melee_base")), m.DamageBase.ToString()));
            var dmg = new RowTake(m.DamageRows);
            int fierce = dmg.Take("fierce");
            Part(rows, Loc.T(fierce > 0 ? "nightrun.battle.et_fierce" : "nightrun.battle.et_easier"), fierce);
            Part(rows, Loc.T("nightrun.battle.et_their_arm"), dmg.Take("wound"));
            RestRows(rows, dmg);
            Part(rows, Whom(t, "nightrun.battle.et_your_armor"), -m.Blocked);
            Part(rows, Loc.T("nightrun.skill.guard"), -m.Guarded);
            Part(rows, Loc.T("nightrun.battle.et_own_ally", Name(t.Id)), m.OwnPart);
            TailParts(t, rows, crit, u.MeleeStyle, composure, m.Tear);
            return rows;
        }





        private static List<string> ShotRows(Unit u, bool reach)
        {
            List<string> rows = AimedRows(u, reach);
            if (_b.AttackBroken(u)) return rows;

            foreach (StrayOdds o in _b.FoePierces(u))
            {
                string row = TwoEnds(Loc.T("nightrun.battle.row_strays", Name(o.UnitId)), o.Pct + "%");
                rows.Add(_b.Find(o.UnitId).IsAlly ? Red(row) : row);
            }
            return rows;
        }


        private static List<string> AimedRows(Unit u, bool reach)
        {
            var rows = new List<string>();
            if (!Battle.GunHasRounds(u)) return rows;
            Unit t = _b.TargetFor(u);
            ShotPreview v = _b.PreviewEnemyShot(u);
            bool grenade = v.Visible && v.Grenade;
            string head = Whom(t, grenade ? "nightrun.battle.et_grenade" : v.Guns >= 2 ? "nightrun.battle.et_volley" : "nightrun.battle.et_shot")
                + (v.Peek ? Loc.T("nightrun.battle.et_from_peek") : v.From == u.Pos ? "" : Loc.T("nightrun.battle.et_from_frame"));
            bool broken = _b.AttackBroken(u);
            if (grenade && broken) return new List<string> { Gray(head), Struck(BigDamage(v.Damage)) };
            if (grenade) { GrenadeRows(rows, u, v, head); return rows; }
            if (!v.Visible)
            {
                rows.Add(Gray(head));
                rows.Add(Gray(Loc.T("nightrun.battle.et_blocked")));
                return rows;
            }
            int bandShots = _b.EnemyBandShotsAt(u, t.Pos);
            if (bandShots > 0) v.Shots = bandShots;
            if (broken) return new List<string> { Gray(head), Struck(BigRow(v.Chance, v.Damage, v.Shots, true)) };
            rows.Add(AttackHead(head, reach));
            ShotTaken taken = _b.TakenShots(u, v);
            if (taken.Id.HasValue) rows.Add(taken.All ? Loc.T("nightrun.battle.taken", Name(taken.Id.Value))
                : taken.Shared ? Whom(t, "nightrun.battle.taken_part", Name(taken.Id.Value)) : Loc.T("nightrun.battle.taken_first", Name(taken.Id.Value), taken.Shots));
            if (taken.All)
            {

                rows.Add(BigRow(v.Chance, taken.Damage, taken.Shots, reach));
                CritPart(rows, taken.CritPermille, v.CritStyle, taken.CritComposure, v.LastRoundShot);
                if (_b.EnemyWillKick(u)) rows.Add(Gray(Loc.T("nightrun.battle.enemy_kick")));
                return rows;
            }
            v = taken.Left(v);
            int all = _b.EnemyShotsAll(u, v);
            string allRow = all > 0 ? TwoEnds(Gray(Loc.T("nightrun.battle.et_all_hit")), all.ToString()) : null;
            if (!DetailOn)
            {
                rows.Add(BigRow(v.Chance, v.Damage, v.Shots, reach));
                if (allRow != null) rows.Add(allRow);
                CritPart(rows, v.CritPermille, v.CritStyle, v.CritComposure, v.LastRoundShot);
                if (_b.EnemyWillKick(u)) rows.Add(Gray(Loc.T("nightrun.battle.enemy_kick")));
                return rows;
            }
            int blocked, tear;
            _b.EnemyShotArmor(u, v, out blocked, out tear);
            int guarded = _b.EnemyShotGuarded(u, v);
            rows.Add(SumRow(Loc.T("nightrun.battle.et_hit"), v.Chance + "%", reach));

            if (v.Fan == null)
            {
                int first = rows.Count;
                rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_gun_base")), v.Base.ToString()));

                var hit = new RowTake(v.Rows);
                int wound = hit.Take("wound");
                hit.Take("kick"); hit.Take("mag");
                Part(rows, Loc.T("nightrun.battle.et_range", v.Distance), -wound - v.RangePenalty);
                Part(rows, v.CornerCover ? Loc.T("nightrun.battle.et_corner") : Whom(t, "nightrun.battle.et_your_cover"), -v.CoverPenalty);
                Part(rows, Loc.T("nightrun.battle.et_card"), hit.Take("card"));
                Part(rows, Loc.T("nightrun.battle.et_fierce"), hit.Take("fierce"));
                Part(rows, Loc.T("nightrun.battle.et_recoil"), -v.RecoilNow);
                Part(rows, Loc.T("nightrun.battle.et_their_pain"), hit.Take("pain"));
                Part(rows, Loc.T("nightrun.battle.et_their_head"), wound);
                Part(rows, Loc.T("nightrun.battle.et_their_dazzle"), hit.Take("dazzle"));
                Part(rows, Loc.T("nightrun.battle.et_your_luck"), hit.Take("luck.them"));
                Part(rows, Whom(t, "nightrun.battle.et_your_armor"), hit.Take(StatLines.TheirArmorRow));
                RestRows(rows, hit);
                Part(rows, FoeLimitName(v), Battle.FoeShotLimit(v));
#if !NR_RELEASE
                DevRowsMatch("敌人提示框（开枪）", rows.GetRange(first, rows.Count - first), v.FirstPct);
#endif
                YourDodgeRows(t, rows, v.FirstPct, v.DodgePct, v.DodgeSum);
                if (v.BlockPct > 0 && v.BlockerId >= 0) Part(rows, Loc.T("nightrun.battle.et_blocker", Name(v.BlockerId)), -v.BlockPct);
            }
            rows.Add(SumRow(Loc.T("nightrun.battle.et_damage"), v.Damage + (v.Shots > 1 ? Loc.T("nightrun.battle.et_shots", v.Shots) : ""), reach));
            if (allRow != null) rows.Add(allRow);

            if (blocked > 0 && v.Fan != null) rows.Add(TwoEnds(Gray(Whom(t, "nightrun.battle.et_armor_all")), blocked.ToString()));
            else if (blocked > 0 || guarded > 0 || v.OwnPart != 0)
            {

                rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_gun_base")), (v.Damage - v.OwnPart + blocked + guarded).ToString()));
                Part(rows, Whom(t, "nightrun.battle.et_your_armor"), -blocked);
                Part(rows, Loc.T("nightrun.skill.guard"), -guarded);
                Part(rows, Loc.T("nightrun.battle.et_own_ally", Name(t.Id)), v.OwnPart);
            }
            TailParts(t, rows, v.CritPermille, v.CritStyle, v.CritComposure, tear, v.LastRoundShot);
            if (_b.EnemyWillKick(u)) rows.Add(Gray(Loc.T("nightrun.battle.enemy_kick")));
            return rows;
        }





        private static void GrenadeRows(List<string> rows, Unit u, ShotPreview v, string head)
        {
            Unit t = _b.TargetFor(u);
            bool reach = v.Chance > 0 && v.Damage > 0;
            rows.Add(AttackHead(head, reach));
            if (v.Chance <= 0) { rows.Add(Gray(Whom(t, "nightrun.battle.et_grenade_miss"))); return; }
            int blocked = 0, tear = 0;
            if (reach) _b.EnemyShotArmor(u, v, out blocked, out tear);
            int guarded = reach ? _b.EnemyGrenadeGuarded(u, v) : 0;
            if (!DetailOn) rows.Add(reach ? BigDamage(v.Damage) : Gray(BigDamage(v.Damage)));
            else
            {
                rows.Add(SumRow(Loc.T("nightrun.battle.et_damage"), v.Damage.ToString(), reach));
                if (blocked > 0 || guarded > 0 || v.OwnPart != 0)
                {

                    rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_grenade_base")), (v.Damage - v.OwnPart + blocked + guarded).ToString()));
                    Part(rows, Whom(t, "nightrun.battle.et_your_armor"), -blocked);
                    Part(rows, Loc.T("nightrun.skill.guard"), -guarded);
                    Part(rows, Loc.T("nightrun.battle.et_own_ally", Name(t.Id)), v.OwnPart);
                }
                rows.Add(Rule);
            }

            rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_grenade_mid")), _b.EnemyGrenadeRing(u, v, true).ToString()));
            rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_grenade_round")), _b.EnemyGrenadeRing(u, v, false).ToString()));
            int size = _b.GrenadeRadius(v.GrenadeKind) * 2 + 1;
            rows.Add(TwoEnds(Gray(Loc.T("nightrun.battle.et_grenade_area")), Loc.T("nightrun.battle.et_grenade_size", size)));
            if (DetailOn && tear > 0) rows.Add(TwoEnds(Gray(Whom(t, "nightrun.battle.et_armor_tear")), "<color=#D14742>-" + tear + "</color>"));
        }

        private static string BigDamage(int dmg) { return Loc.T("nightrun.battle.et_damage") + " " + Sized(Bold(dmg.ToString()), TipBig); }


        private static List<string> CardAttackRows(Unit u, CardDef c)
        {
            var none = new List<string>();
            if (c == null) return none;
            IntentKind k = u.Intent.Kind;

            if (c.IsGun && Battle.GunHasRounds(u))
                return Battle.IntentShoots(k) ? AlsoYou(u, ShotRows(u, CardReaches(u, c))) : none;
            if (!c.IsGun && c.Damage > 0 && Battle.IntentSwings(k))
                return AlsoYou(u, MeleeRows(u, k == IntentKind.Charge, CardReaches(u, c)));
            return none;
        }




        private static List<string> PlainIntentRows(Unit u)
        {
            var rows = new List<string>();
            Unit t = _b.TargetFor(u);
            bool reach;
            switch (u.Intent.Kind)
            {
                case IntentKind.Pursue:
                    _b.PursuePreview(u, out reach);
                    reach &= !_b.AttackBroken(u);
                    rows.Add(Whom(t, reach ? "nightrun.battle.tip_pursue_reach" : "nightrun.battle.tip_pursue_safe"));
                    rows.AddRange(MeleeRows(u, false, reach));
                    break;
                case IntentKind.Charge:
                    rows.Add(Bold(Loc.T("nightrun.battle.intent_charge_title")));
                    rows.AddRange(MeleeRows(u, true, _b.IntentCells(u).Contains(t.Pos)));
                    break;
                case IntentKind.Sweep:

                    reach = _b.IntentCells(u).Contains(t.Pos);
                    rows.Add(Whom(t, reach ? "nightrun.battle.tip_sweep_reach" : "nightrun.battle.tip_sweep_safe"));
                    rows.AddRange(MeleeRows(u, false, reach));
                    break;
                case IntentKind.Stunned: rows.Add(GapeLine(u) ?? Loc.T("nightrun.battle.intent_stunned")); break;

                case IntentKind.Dash:
                    rows.Add(Bold(Loc.T("nightrun.battle.intent_dash_title")));
                    rows.Add(Loc.T(u.Intent.Dest == u.Pos ? "nightrun.battle.tip_dash_stay" : "nightrun.battle.tip_dash"));
                    break;
                case IntentKind.Devour:
                    rows.Add(Bold(Loc.T("nightrun.battle.intent_devour_title")));
                    rows.Add(Loc.T(u.Intent.Dest == u.Pos ? "nightrun.battle.tip_devour_stay" : "nightrun.battle.tip_devour"));
                    break;
                case IntentKind.Fire: rows.AddRange(ShotRows(u, true)); break;
                case IntentKind.Reposition:
                    rows.Add(Bold(Loc.T("nightrun.battle.intent_reposition_title")));
                    rows.AddRange(ShotRows(u, true));
                    break;
                case IntentKind.Reload: rows.Add(Loc.T("nightrun.battle.intent_reload")); break;
                case IntentKind.ClearJam: rows.Add(Loc.T("nightrun.battle.intent_clearjam")); break;
                case IntentKind.AlarmRun: rows.Add(Loc.T("nightrun.battle.intent_alarm_run")); break;
                case IntentKind.AlarmPull: rows.Add(Loc.T("nightrun.battle.intent_alarm_pull")); break;
                case IntentKind.Throw: if (_b.AttackBroken(u) && _b.IntentHarms(u)) rows.Add(Gray(Loc.T("nightrun.card.attack_broken"))); else AddLines(rows, ThrowIntentText(u)); break;
                case IntentKind.Struggle: rows.Add(StruggleText(u)); break;
                case IntentKind.Haul: AddLines(rows, HaulTipLines(u)); break;
            }
            return rows;
        }


        private static string CalmText(Unit u)
        {
            return Packs.Guarding(u) ? Loc.T("nightrun.battle.mood_guarding") : Packs.Neutral(u) ? Loc.T("nightrun.battle.mood_neutral") : null;
        }


        private static List<string> MoodRows(Unit u)
        {
            var rows = new List<string>();
            if (CalmText(u) != null) { rows.Add(CalmText(u)); return rows; }
            if (u.Pest) return rows;
            if (u.Surrendered) { AddLines(rows, Loc.T("nightrun.battle.tip_surrendered")); return rows; }
            switch (u.Mood)
            {
                case Mood.Unaware: AddLines(rows, UnawareLine(u) + TraitTail(u)); break;
                case Mood.Challenging: rows.Add(Loc.TN("nightrun.battle.tip_challenging", u.ChallengeLeft, u.ChallengeLeft)); break;
                case Mood.Waiting: rows.Add(Loc.T("nightrun.battle.mood_waiting")); break;
                case Mood.Pacified: rows.Add(u.Patrol == null ? Loc.T("nightrun.battle.tip_pacified", StillLook(u)) : Loc.T("nightrun.battle.tip_pacified_patrol")); break;
            }
            return rows;
        }


        private static string EnemyTip(Unit u)
        {
            List<string> rows = WhoRows(u), gear = GearRows(u), act = MoodRows(u);
            bool card = u.Intent.Card != CardKind.None && (u.Mood == Mood.Hostile || u.Pest);
            List<string> hit = FoesDeciding ? new List<string> { Loc.T("nightrun.battle.foes_thinking_tip") } : card ? CardAttackRows(u, _b.CurrentCard(u)) : PlainIntentRows(u);
            hit.AddRange(CaptainRows(u));
            bool more = Battle.HoldsGun(u) && !u.ThrewDown || hit.Exists(r => r.Contains("%"));
            act.AddRange(hit);

            if (u.Id == _pendTargetId && _b.MyMeleeReaches(MeleeHand(), u))
            {
                MeleeOdds tm = _b.PreviewMelee(u, MeleeHand());
                act.Add(Loc.T("nightrun.battle.tip_your_melee", tm.Chance, tm.Written));
            }
            if (gear.Count > 0) { rows.Add(Rule); rows.AddRange(gear); }
            if (act.Count > 0) { rows.Add(Rule); rows.AddRange(act); }
            if (more && !DetailOn) rows.Add(Sized("<color=" + TipDim + ">" + Loc.T("nightrun.battle.row_detail_hint", KeyBinds.Name(KeyBinds.Detail)) + "</color>", TipSmall));
            return TableTip + string.Join("\n", rows.ToArray());
        }

#if !NR_RELEASE

        internal static string DevEnemyTip(Unit u) { return _b == null ? "" : PlainTip(EnemyTip(u)); }
#endif


        private static string PlainTip(string s)
        {
            return string.IsNullOrEmpty(s) || s[0] != TableTip ? s : s.Substring(1).Replace(Rule + "\n", "").Replace(Cell, ' ');
        }



        private const float ETipPad = 10f, ETipGap = 10f, ETipRule = 11f;
        private static readonly float[] TipWidths = { 300f, 250f };

        private static bool HasHan(string s)
        {
            foreach (char c in s) if (c >= '一' && c <= '鿿') return true;
            return false;
        }


        private static List<int> BreakSpots(string s)
        {
            var at = new List<int>();
            int depth = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '<') { int z = s.IndexOf('>', i); if (z < 0) break; i = z; continue; }
                if (c == '（') { if (depth++ == 0 && i > 0) at.Add(i); }
                else if (c == '）') depth--;
                else if (depth == 0 && "，。；：、".IndexOf(c) >= 0 && i + 1 < s.Length) at.Add(i + 1);
            }
            return at;
        }


        private const float TipStub = 42f;

        private static int TipLines(TextMeshProUGUI t, string s, float w, out float last)
        {
            t.rectTransform.sizeDelta = new Vector2(w, 20f);
            t.text = s;
            t.ForceMeshUpdate();
            int n = t.textInfo.lineCount;
            last = n > 0 ? t.textInfo.lineInfo[n - 1].lineExtents.max.x - t.textInfo.lineInfo[n - 1].lineExtents.min.x : 0f;
            return n;
        }





        private static float WrapRow(TextMeshProUGUI t, ref string s, float w)
        {
            float last, l2;
            int n = TipLines(t, s, w, out last);
            if (n <= 1) return w;
            if (HasHan(s))
            {

                string done = s;
                int from = 0, line = 1;
                bool ok = true;
                while (ok && TipLines(t, done, w, out l2) > line)
                {
                    int best = -1;
                    foreach (int spot in BreakSpots(done))
                        if (spot > from && TipLines(t, done.Substring(0, spot), w, out l2) == line) best = spot;
                    ok = best > 0 && line <= n;
                    if (ok) { done = done.Substring(0, best) + "\n" + done.Substring(best); from = best + 1; line++; }
                }
                if (ok && TipLines(t, done, w, out l2) <= n + 1 && l2 >= TipStub) { s = done; return w; }
            }
            if (last < TipStub)
                for (float v = w - 6f; v >= w * 0.7f; v -= 6f)
                {
                    if (TipLines(t, s, v, out l2) > n) break;
                    if (l2 >= TipStub) return v;
                }
            TipLines(t, s, w, out last);
            return w;
        }


        public static readonly List<string> DevTipWraps = new List<string>();

        private static void DevNoteWrap(TextMeshProUGUI t, string s, float w)
        {
            float last;
            int n = TipLines(t, s, w, out last);
            if (n <= 1) return;
            var lines = new List<string>();
            for (int i = 0; i < n; i++)
            {
                var one = new System.Text.StringBuilder();
                for (int c = t.textInfo.lineInfo[i].firstCharacterIndex; c <= t.textInfo.lineInfo[i].lastCharacterIndex; c++) one.Append(t.textInfo.characterInfo[c].character);
                lines.Add(one.ToString().Trim());
            }
            bool split = false;
            for (int i = 0; HasHan(s) && i + 1 < n; i++)
                if (lines[i].Length > 0 && "，。；：、".IndexOf(lines[i][lines[i].Length - 1]) < 0 && !lines[i + 1].StartsWith("（")) split = true;
            DevTipWraps.Add((last < TipStub ? "掉字 " : split ? "拆词 " : "") + string.Join("／", lines.ToArray()));
        }


        public static void DevWrapCheck(List<string> rows)
        {
            DevTipWraps.Clear();
            foreach (float w in TipWidths) LayTip(TableTip + string.Join("\n", rows.ToArray()), 0f, 0f, w, false);
        }


        private static float LayTip(string text, float x, float y, float w, bool draw)
        {
            float inner = w - 2f * ETipPad, at = ETipPad - 2f;
            foreach (string row in text.Substring(1).Split('\n'))
            {
                if (row == Rule)
                {
                    if (draw) Ui.Box(_boxLayer, x + ETipPad, y + at + 5f, inner, 1f, new Color(1f, 1f, 1f, 0.16f));
                    at += ETipRule;
                    continue;
                }
                int tab = row.IndexOf(Cell);
                string left = TipBox.NoBreak(tab >= 0 ? row.Substring(0, tab) : row), value = tab >= 0 ? TipBox.NoBreak(row.Substring(tab + 1)) : "";
                TextMeshProUGUI lt = Ui.Text(_boxLayer, x + ETipPad, y + at, inner, 20f, TipBody, TextAlignmentOptions.BottomLeft, Ui.Ink, left), rt = null;
                Vector2 vs = Vector2.zero;
                if (value.Length > 0)
                {
                    rt = Ui.Text(_boxLayer, x + ETipPad, y + at, inner, 20f, TipBody, TextAlignmentOptions.BottomRight, Ui.Ink, value);
                    rt.enableWordWrapping = false;
                    vs = rt.GetPreferredValues(value, 10000f, 0f);
                }
                bool same = rt != null && lt.GetPreferredValues(left, 10000f, 0f).x + ETipGap + vs.x <= inner;
                float wrapW = WrapRow(lt, ref left, inner);
                DevNoteWrap(lt, left, wrapW);
                float vh = Mathf.Ceil(vs.y), lh = Ui.WrapH(lt, left, wrapW), h = same ? Mathf.Max(lh, vh) : lh;
                if (draw)
                {
                    lt.rectTransform.sizeDelta = new Vector2(wrapW, h);
                    if (rt != null)
                    {
                        if (!same) rt.rectTransform.anchoredPosition += new Vector2(0f, -h);
                        rt.rectTransform.sizeDelta = new Vector2(inner, same ? h : vh);
                    }
                }
                else
                {

                    foreach (TextMeshProUGUI t in new[] { lt, rt })
                        if (t != null) { t.gameObject.SetActive(false); UnityEngine.Object.Destroy(t.gameObject); }
                }
                at += h + (rt != null && !same ? vh : 0f);
            }
            return at + ETipPad - 2f;
        }


        private static bool EnemyTipBox(Pos at, string text, Dictionary<Pos, float> keep)
        {
            if (string.IsNullOrEmpty(text) || text[0] != TableTip) return false;
            float[] widths = TipWidths;
            float w = widths[0], h = 0f, x = 0f, y = 0f, best = float.MaxValue;
            for (int i = 0; i < widths.Length; i++)
            {
                float th = LayTip(text, 0f, 0f, widths[i], false), tx, ty;
                float score = PlaceBoxScored(at, widths[i], th, keep, out tx, out ty) + i * 0.5f;
                if (score < best) { best = score; w = widths[i]; h = th; x = tx; y = ty; }
            }
            Image bg = Ui.Box(_boxLayer, x, y, w, h, new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, 0.95f));
            DevLayoutExport.MarkWhole(bg.rectTransform, "tooltip", "nightrun", PlainTip(text));
            Ui.Frame(_boxLayer, x, y, w, h, 2f, Ui.Cyan);
            DevTipWraps.Clear();
            LayTip(text, x, y, w, true);
            DevHoverBoxRect = new Rect(x, y, w, h);
            return true;
        }
    }
}
