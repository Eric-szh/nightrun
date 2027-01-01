using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;

namespace NightRun
{













    internal static class GunPanel
    {





        public const int BarMax = 120;


        private const float BaseW = 420f;
        private static readonly float[] Widths = { BaseW, 500f, 580f, 660f };

        private const float MaxH = 1072f;

        public static float PanelW { get; private set; } = BaseW;
        private const float Gap = 6f;
        private const float Pad = 12f;
        private const float BarH = 24f, BarInset = 4f;



        internal sealed class Row
        {
            public string Name;
            public int Value;
            public int Prev;
            public bool HasPrev;
            public int[] Ticks;

            public string[] TickTips;
            public string Note;
            public bool Grey;
        }

        internal sealed class Info
        {
            public GameItem Item;
            public WeaponSpec Gun;
            public Row[] Rows;

            public List<string> Details;
            public readonly List<int> DetailSec = new List<int>();
            public readonly List<bool> DetailDim = new List<bool>();

            public string ApLine;
            public readonly List<string> ApNotes = new List<string>();
            public void Add(int sec, string text, bool dim = false) { Details.Add(text); DetailSec.Add(sec); DetailDim.Add(dim); }
            public string Mods;
            public string Sig;

            public bool Burst;
            public int Water, Release;
            public bool HasBase;
            public int BaseWater, BaseRelease;

            public int[] Hit0, Hit1;
            public int HitRange;

            public int[] HitBase;
        }

        private const int SecShot = 0, SecAim = 1, SecCare = 2, SecStealth = 3, SecParts = 4, SecEffect = 5;
        private static readonly string[] SecKeys = { "nightrun.tip.panel_sec_shot", "nightrun.tip.panel_sec_aim", "nightrun.tip.panel_sec_care", "nightrun.tip.panel_sec_stealth", "nightrun.tip.panel_sec_parts", "nightrun.tip.panel_sec_effect" };


        internal static bool DevCurveAsLong;


        private const int CurveShots = 8;
        internal const float CurveH = 118f;

        internal const float HitCurveH = CurveH + 14f;


        private static readonly int[] StatOrder = { GunMods.Fp, GunMods.Style, GunMods.Rel, GunMods.Rec, GunMods.Ergo, GunMods.Acc };


        private static readonly string[] StatKeys = { "mech_gun_firepower", "mech_gun_style", "mech_gun_reliability", "mech_gun_recoil", "mech_gun_ergonomics", "mech_gun_accuracy" };
        private static readonly string[] StatFallback = { "火力", "风格", "可靠性", "后坐力控制", "人机工效", "精准度" };

        private static string StatName(int i)
        {
            string s = null;
            try { s = GameText.Mechanic(StatKeys[i]); } catch (Exception) { }
            return string.IsNullOrEmpty(s) || s == StatKeys[i] ? StatFallback[i] : s;
        }


        internal static string Pct1(int permille) { return (permille / 10f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture); }


        internal static string PartLine(GunPartDef pd, string id, RulesConfig cfg)
        {
            if (pd.Args != null) return Loc.T(pd.TipKey, pd.Args(cfg));
            return Loc.T(pd.Id != id && pd.NamedTipKey != null ? pd.NamedTipKey : pd.TipKey, Battle.OtherAp(cfg), cfg.BucklerStepsPerKill, cfg.CalibratedStepCells, cfg.CompactStepCells, cfg.SnipeStaminaExtra);
        }


        internal static string PartRangeLine(GunPartDef pd, string id)
        {
            if (pd.Id != id) return null;
            SignaturePartDef sig = SignatureGuns.Part(pd.Id);
            return sig != null && sig.Range10 > 0 ? Loc.T("nightrun.part.range10", sig.Range10) : null;
        }


        internal static int[] ReadValues(GameItem item)
        {
            int[] night = GameBridge.NightStats(item, RunSession.Config);
            var v = new int[6];
            for (int i = 0; i < 6; i++) v[i] = night[StatOrder[i]];
            return v;
        }





        private static void AddUtilityEffects(Info info, RulesConfig cfg)
        {
            foreach (GameItem it in GearWindow.UtilityItems())
            {
                if (it == null) continue;
                UtilityFx fx = UtilityDefs.Fx(GameBridge.PassiveOfItem(it));
                string n = it.name;
                if (fx.LongRange) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.TN("nightrun.skill.tip_bipod_range", cfg.BipodRangeBonus, cfg.BipodRangeBonus)));
                if (fx.NoPointBlank) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_bipod_close")));
                if (fx.AimStack)
                {
                    info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.TN("nightrun.skill.tip_laser_layers", cfg.AimStackMax, cfg.AimStackMax)));
                    info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_laser_each", Battle.AimHitMulText(cfg, 1), Battle.AimDamageMulText(cfg, 1))));
                }
                if (fx.SteadyBurst) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_stock", cfg.StockBurstPct)));
                if (fx.AimHoldsHurt) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_grip")));
                if (fx.SpareMag)
                {
                    info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_mag", Battle.SpareMagSaves(cfg))));
                    info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_mag_hit", cfg.SpareMagHitPenalty)));
                }
                if (fx.Pierce) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.skill.tip_pierce_slot")));
                if (fx.AimPart) info.Add(SecEffect, Loc.T("nightrun.part.named", n, Loc.T("nightrun.part.tip_slot")));
            }
        }





        private static void AddDodge(Info info, RulesConfig cfg, WeaponSpec gun)
        {
            if (gun.Shotgun) { info.Add(SecEffect, Loc.T("nightrun.tip.class_no_dodge")); return; }
            if (!Ballistics.Uses(gun)) return;
            string cells = null;
            for (int cell = 1; cell <= Ballistics.DodgeTable(cfg, gun).Length; cell++)
            {
                int g = (int)Ballistics.DodgeAt(cfg, gun, cell, 0);
                if (g <= 0) continue;
                string one = "<nobr>" + Loc.TN("nightrun.tip.gun_dodge_cell", cell, cell, g) + "</nobr>";
                cells = cells == null ? one : Loc.T("nightrun.tip.ap_join", cells, one);
            }
            if (cells == null) { info.Add(SecShot, Loc.T("nightrun.tip.gun_dodge_none"), true); return; }
            info.Add(SecShot, Loc.T("nightrun.tip.gun_dodge", cells));
            GunClassDef d = cfg.Class(gun.Kind);
            info.Add(SecShot, Loc.T(d.DodgeHalfAccuracy > 0 ? "nightrun.tip.gun_dodge_note_curve" : "nightrun.tip.gun_dodge_note", d.AimDodgeLess), true);
        }




        internal static Info Build(GameItem item, int[] prev)
        {
            RulesConfig cfg = RunSession.Config;
            WeaponSpec gun = GameBridge.GunSpec(item, cfg);
            if (gun == null) return null;
            int live = RunSession.LiveCare(item);
            if (live >= 0) gun.Care = live;
            int[] v = ReadValues(item);
            var info = new Info { Item = item, Gun = gun, Rows = new Row[6], Details = new List<string>() };
            for (int i = 0; i < 6; i++)
            {
                info.Rows[i] = new Row { Name = StatName(i), Value = v[i], Prev = prev != null ? prev[i] : v[i], HasPrev = prev != null && prev[i] != v[i] };
            }


            GunClassDef def = cfg.Class(gun.Kind);
            bool pellets = def.Firepower == FirepowerTo.Pellets;
            bool grows = def.Firepower != FirepowerTo.Nothing && !gun.Grenade;
            int count = pellets ? gun.Pellets : gun.ShotsPerAction;
            if (def.SemiAutoFirepower > 0 && gun.Magazine > 1)
            {
                int semi = GunGrowth.Written(cfg, def.SemiAutoFirepower, def.FireTier);
                info.Rows[0].Note = gun.BoltCost > 0 ? Loc.T("nightrun.tip.panel_fire_bolt", semi) : Loc.T("nightrun.tip.panel_fire_semi");
                info.Rows[0].Ticks = new[] { semi };
                info.Rows[0].TickTips = new[] { TickTip(Loc.T("nightrun.tip.panel_tick_semi", info.Rows[0].Name, semi), null, semi, v[0]) };
            }
            else if (!grows) info.Rows[0].Note = Loc.TN("nightrun.tip.panel_fire_fixed", count, count);
            else
            {
                int first = pellets ? def.BasePellets : Weapons.BaseShots(cfg, gun), level = count - first;
                info.Rows[0].Note = Loc.TN(pellets ? "nightrun.tip.panel_pellets" : "nightrun.tip.panel_fire", count, count)
                    + Loc.T(pellets ? "nightrun.tip.panel_pellets_next" : "nightrun.tip.panel_fire_next", GunGrowth.FireAt(cfg, def, level + 1), count + 1);
                var t = new List<int>();
                var tt = new List<string>();
                for (int n = 1; GunGrowth.FireAt(cfg, def, n) <= BarMax; n++)
                {
                    int at = GunGrowth.FireAt(cfg, def, n);
                    t.Add(at);
                    tt.Add(TickTip(Loc.T(pellets ? "nightrun.tip.panel_tick_pellets" : "nightrun.tip.panel_tick_fire", info.Rows[0].Name, at, first + n), null, at, v[0]));
                }
                info.Rows[0].Ticks = t.ToArray();
                info.Rows[0].TickTips = tt.ToArray();
                foreach (FireMode m in gun.ModesOf())
                {
                    string note = FireModeDef.Of(m).PanelNoteKey;
                    if (note != null) info.Rows[0].Note += Loc.T("nightrun.tip.panel_join") + Loc.T(note, MgBand.Shots(cfg, gun, gun.Magazine));
                }
            }

            info.Rows[1].Note = Loc.T("nightrun.tip.panel_style_crit", gun.Style, Pct1(Weapons.CritPermille(cfg, 10, def.StyleTier)));

            int jamZero = GunGrowth.Written(cfg, cfg.GunJamReliabilityZero, def.RelTier);
            info.Rows[2].Note = gun.JamPermille > 0
                ? Loc.T("nightrun.tip.panel_rel", (gun.JamPermille / 10f).ToString("0.#"), jamZero)
                : Loc.T("nightrun.tip.panel_rel_zero");

            int eject = Weapons.JamEject(gun, cfg);
            if (eject > 0) info.Rows[2].Note += Loc.T("nightrun.tip.panel_join") + Loc.TN("nightrun.tip.panel_rel_eject", eject, eject);
            info.Rows[2].Ticks = new[] { jamZero };
            info.Rows[2].TickTips = new[] { TickTip(Loc.T("nightrun.tip.panel_tick_rel", info.Rows[2].Name, jamZero), null, jamZero, v[2]) };
            if (!gun.Runaway && !gun.RevolverFeed)
            {
                info.Rows[2].Ticks = new[] { cfg.JamEjectBelowReliability, jamZero };
                info.Rows[2].TickTips = new[] { TickTip(Loc.T("nightrun.tip.panel_tick_eject", info.Rows[2].Name, cfg.JamEjectBelowReliability, cfg.JamEjectPerPoints, cfg.JamEjectMax), null, cfg.JamEjectBelowReliability, v[2]), info.Rows[2].TickTips[0] };
            }

            info.Burst = gun.ShotsPerAction > 1 && !gun.Shotgun;
            info.Water = gun.RecoilWater;
            info.Release = gun.RecoilReleasePermille;
            int cap = Weapons.RecoilCap(gun.RecoilWater, gun.RecoilReleasePermille);
            int single = Recoil.SingleCap(cfg, gun.RecoilWater, gun.RecoilReleasePermille);
            if (cap != int.MaxValue) cap = Math.Min(100, cap);
            single = Math.Min(100, single);
            info.Rows[3].Note = KickCells.Has(gun)
                ? KickNote(cfg, gun)
                : gun.Shotgun ? Loc.T("nightrun.tip.panel_recoil_single")
                : cap == int.MaxValue ? Loc.T("nightrun.tip.panel_recoil_nocap")
                : gun.ShotsPerAction > 1 ? Loc.T("nightrun.tip.panel_recoil", cap, single)
                : Loc.T("nightrun.tip.panel_recoil_one", single);
            if (gun.ShotsPerAction == 1 && def.Firepower == FirepowerTo.Shots) info.Rows[3].Note += Loc.T("nightrun.tip.panel_join") + Loc.T("nightrun.tip.gun_burst_from", GunGrowth.FireAt(cfg, def, 1));

            string aim = gun.FreeAims > 0 ? Loc.TN("nightrun.tip.gun_free_aims", gun.FreeAims, gun.FreeAims) : Loc.T("nightrun.tip.gun_aim_ap", cfg.CostOther);
            if (gun.FreeAimNextFrom > 0) aim += Loc.T("nightrun.tip.panel_join") + Loc.T("nightrun.tip.gun_free_aims_next", gun.FreeAimNextFrom, gun.FreeAims + 1);
            if (gun.FreeReloads > 0) aim += Loc.T("nightrun.tip.panel_join") + Loc.TN("nightrun.tip.gun_free_reloads", gun.FreeReloads, gun.FreeReloads);
            info.Rows[4].Note = aim;
            var et = new List<int>();
            var ett = new List<string>();
            for (int k = 0; k < Math.Max(1, cfg.AimStackMax); k++)
            {
                int at = Weapons.FreeAimAt(cfg, def, k + 1), n = k + 1;
                if (at > BarMax) break;
                et.Add(at);

                string extra = gun.ReloadFreeFrom == at ? Loc.T("nightrun.tip.panel_tick_reload") : null;
                ett.Add(TickTip(Loc.TN("nightrun.tip.panel_tick_aim", n, info.Rows[4].Name, at, n), extra, at, v[4]));
            }
            if (def.FreeReloadStep > 0)
            {
                int at = GunGrowth.Written(cfg, GunGrowth.FreeReloadFirst(cfg, def), def.ErgoTier);
                if (at <= BarMax) { et.Add(at); ett.Add(TickTip(Loc.T("nightrun.tip.panel_tick_free_reload", info.Rows[4].Name, at), null, at, v[4])); }
            }
            info.Rows[4].Ticks = et.ToArray();
            info.Rows[4].TickTips = ett.ToArray();

            int accNext = GunGrowth.AccAt(cfg, def, GunGrowth.AccSteps(cfg, def, v[5]) + 1);
            info.Rows[5].Note = Loc.T("nightrun.tip.panel_acc", gun.HitPct, accNext, cfg.AccStepHit);
            if (info.Rows[5].HasPrev && gun.Zap != ZapKind.StunGun)
            {

                int was = GunGrowth.Hit(cfg, def, info.Rows[5].Prev);
                if (was != gun.HitPct)
                {
                    Color hc = gun.HitPct > was ? MachineryStyle.PROGRESS_FILL : MachineryStyle.PROGRESS_FILL_WARNING;
                    info.Rows[5].Note = Loc.T("nightrun.tip.panel_acc_change", "<color=#" + ColorUtility.ToHtmlStringRGB(hc) + ">" + was + "% → " + gun.HitPct + "%</color>", accNext, cfg.AccStepHit);
                }
            }
            if (def.ConeAccPerDeg > 0)
            {
                int deg = GunGrowth.ConeShownDeg(cfg, gun), narrows = GunGrowth.ConeNarrowsAt(cfg, gun, v[5]);
                info.Rows[5].Note = Loc.T("nightrun.tip.panel_cone", deg) + (narrows > 0 ? Loc.T("nightrun.tip.panel_cone_next", narrows) : "");
            }

            bool bipod = UtilityDefs.Fx(RunSession.PassivesNow()).LongRange;
            bool wasTwo = gun.TwoHanded;
            GunKind wasKind = gun.Kind;
            if (DevCurveAsLong) { gun.TwoHanded = true; gun.Kind = GunKind.Rifle; }
            info.Hit0 = Ballistics.PanelCurve(cfg, gun, 0, bipod);
            info.Hit1 = Ballistics.PanelCurve(cfg, gun, 1, bipod);
            info.HitRange = Ballistics.PanelRange(cfg, gun, bipod);
            gun.TwoHanded = wasTwo;
            gun.Kind = wasKind;


            var ap = new List<string>();
            foreach (AttackWays.Way way in AttackWays.Gun(cfg, gun)) ap.Add(GameBridge.ApItem(way));
            ap.Add(GameBridge.ApItem("nightrun.tip.ap_reload", Battle.ReloadCostWith(gun, UtilityDefs.Fx(RunSession.PassivesNow()).SpareMag, cfg)));
            if (gun.BoltCost > 0) ap.Add(GameBridge.ApItem("nightrun.tip.ap_bolt", gun.BoltCost));
            if (gun.RedDot || gun.PartFx.Snipe) ap.Add(GameBridge.ApItem("nightrun.tip.ap_watch", Battle.WatchApFor(cfg, gun)));
            info.ApLine = "<nobr>" + ap[0] + "</nobr>";
            for (int i = 1; i < ap.Count; i++) info.ApLine = Loc.T("nightrun.tip.ap_join", info.ApLine, "<nobr>" + ap[i] + "</nobr>");
            if (gun.Barrels > 0) info.ApNotes.Add(Loc.T("nightrun.tip.ap_barrel_next", cfg.BarrelNextCost));
            if (v[4] < gun.ReloadFreeFrom) info.ApNotes.Add(Loc.T("nightrun.tip.gun_reload_from", gun.ReloadFreeFrom));


            if (gun.Shotgun)
            {
                info.Add(SecShot, Loc.T("nightrun.tip.ap_join", Loc.T("nightrun.tip.gun_range", gun.RangeMin, gun.RangeMax),
                    gun.Barrels > 0 ? Loc.T("nightrun.tip.gun_barrels", gun.Barrels) : Loc.T("nightrun.tip.gun_shotgun_mag", gun.Magazine)));
                info.Add(SecShot, Loc.T("nightrun.tip.gun_shotgun_falloff", gun.Pellets, Weapons.PelletDamageOf(cfg, gun)));
                info.Add(SecEffect, Loc.T("nightrun.tip.gun_shotgun_spread"));
                info.Add(SecEffect, Loc.T("nightrun.tip.gun_shotgun_widen"));
            }
            else
            {
                string mag;
                if (gun.Cell)
                {

                    GameItem cell = GameBridge.CellIn(item);
                    mag = cell == null ? Loc.T("nightrun.tip.panel_mag_nocell") : Loc.T("nightrun.tip.panel_mag_cell", EnergyCells.UsesFor(GameBridge.ChargeOf(cell, cfg), HeldItem.Of(gun)));
                }
                else mag = Loc.T("nightrun.tip.panel_mag", gun.Magazine);

                info.Add(SecShot, Loc.T("nightrun.tip.ap_join", Loc.T("nightrun.tip.gun_range", gun.RangeMin, Ballistics.Uses(gun) ? info.HitRange : gun.RangeMax), mag));
                if (gun.Smg) info.Add(SecEffect, Loc.T("nightrun.tip.gun_smg_min", Weapons.BaseShots(cfg, gun)));
            }
            AddDodge(info, cfg, gun);

            if (cfg.Class(gun.Kind).OverPenSixths.Length > 0) info.Add(SecEffect, Loc.T("nightrun.tip.gun_overpen", cfg.Class(gun.Kind).OverPenSixths.Length + 1));
            if (gun.CanSingle && gun.SuppressesOf(cfg)) info.Add(SecEffect, Loc.T("nightrun.skill.tip_gun_suppress", cfg.SuppressCellsPerLayer));
            if (gun.RevolverFeed && gun.Barrels == 0) info.Add(SecEffect, Loc.T("nightrun.tip.gun_revolver_feed"));
            foreach (string line in GameBridge.PierceLines(gun, cfg)) info.Add(SecEffect, line);

            if (gun.ShotsPerAction > 1 && !gun.Shotgun && !gun.Runaway && !gun.RevolverFeed && !gun.Grenade) info.Add(SecEffect, Loc.T("nightrun.tip.gun_burst_jam"));
            if ((gun.Special & GunSpecial.LastRound) != 0) info.Add(SecEffect, Loc.T("nightrun.fx.last_round"));
            if ((gun.Special & GunSpecial.Calibrate) != 0) info.Add(SecEffect, Loc.T("nightrun.fx.calibrate"));


            info.Add(SecAim, gun.Shotgun
                ? Loc.T("nightrun.tip.gun_accuracy_aim_shotgun", Battle.ShownHit(cfg, gun, 1), Battle.AimDamageMulText(cfg, 1), Battle.ShownHitCells(gun))
                : Loc.T("nightrun.tip.gun_accuracy_aim", Battle.ShownHit(cfg, gun, 1), Battle.AimDamageMulText(cfg, 1)));
            if (cfg.AimStamina > 0) info.Add(SecAim, Loc.T("nightrun.tip.gun_aim_stamina", cfg.AimStamina), true);

            int overPct = Weapons.OverflowPct(cfg, gun);
            if (overPct > 0 && !gun.Shotgun && Battle.AimedHit(cfg, gun.OverflowHitPct, 1) > cfg.YourHitMax)
                info.Add(SecEffect, gun.OverflowHitExtra > 0 ? Loc.T("nightrun.tip.gun_hit_over_own", cfg.YourHitMax, overPct, gun.OverflowHitPct)
                    : Loc.T(gun.OverflowUnaimedOf(cfg) ? "nightrun.tip.gun_hit_over_always" : "nightrun.tip.gun_hit_over", cfg.YourHitMax, overPct));
            if (RunSession.DevState != null ? UtilityDefs.Fx(RunSession.DevState.Passives).AimStack : false)
                info.Add(SecAim, gun.Shotgun
                    ? Loc.T("nightrun.tip.gun_accuracy_aim_max_shotgun", cfg.AimStackMax, Battle.ShownHit(cfg, gun, cfg.AimStackMax), Battle.AimDamageMulText(cfg, cfg.AimStackMax), Battle.ShownHitCells(gun))
                    : Loc.T("nightrun.tip.gun_accuracy_aim_max", cfg.AimStackMax, Battle.ShownHit(cfg, gun, cfg.AimStackMax), Battle.AimDamageMulText(cfg, cfg.AimStackMax)), true);


            int jamNow = Weapons.JamChance(gun, cfg);
            string tier = BattleView.CareTierName(gun.Care, cfg);
            info.Add(SecCare, jamNow > 0
                ? Loc.T("nightrun.tip.gun_care_jam", Weapons.CarePercent(gun.Care), tier, (jamNow / 10f).ToString("0.#"))
                : Loc.T("nightrun.tip.gun_care", Weapons.CarePercent(gun.Care), tier));
            info.Add(SecCare, Loc.T("nightrun.tip.gun_care_loss", (Weapons.CareLossPerShot(gun, cfg) / 10f).ToString("0.#")), true);

            info.Add(SecStealth, gun.Long ? Loc.T("nightrun.tip.gun_size_long", gun.Bulk) : Loc.T("nightrun.tip.gun_size", gun.Bulk));
            if (gun.Attachments > 0) info.Add(SecStealth, Loc.T("nightrun.tip.gun_size_parts", gun.Size, gun.Attachments), true);
            if (!gun.Long) info.Add(SecStealth, Loc.T("nightrun.tip.gun_size_limit", cfg.LongGunSize), true);


            if (gun.Suppressed > 0)
            {
                info.Add(SecEffect, Loc.T("nightrun.tip.gun_suppressor"));
                if (gun.NightOwl) info.Add(SecEffect, Loc.T("nightrun.tip.gun_owl"));
                int heard = cfg.NoiseRadius(gun.Noise);
                info.Add(SecEffect, heard <= 0 ? Loc.T("nightrun.tip.gun_silent") : Loc.T("nightrun.tip.gun_heard", heard));
            }
            if (gun.TacticalLight) info.Add(SecEffect, Loc.T("nightrun.tip.gun_light"));

            foreach (GunPartDef pd in GunParts.All)
            {
                if ((gun.Parts & pd.Part) == 0) continue;

                List<GameItem> givers = item.FindAllChildItems().FindAll(x => x != null && (GameBridge.PartFxOf(x) & pd.Part) != 0);
                GameItem from = givers.Find(x => x.identifier == pd.Id) ?? givers[0];
                info.Add(SecEffect, Loc.T("nightrun.part.named", from.name, PartLine(pd, from.identifier, cfg)));
                string range = PartRangeLine(pd, from.identifier);
                if (range != null) info.Add(SecEffect, range);
            }

            if (gun.RedDot && !gun.PartFx.Snipe) info.Add(SecEffect, Loc.T("nightrun.skill.tip_gun_reddot", Battle.WatchApFor(cfg, gun)));
            if (gun.GripGel) info.Add(SecEffect, Loc.T("nightrun.skill.tip_gun_gel", cfg.GripGelStamina));
            AddUtilityEffects(info, cfg);

            var names = new List<string>();
            var sig = new System.Text.StringBuilder();
            for (int i = 0; i < 6; i++) sig.Append(v[i]).Append(',');
            sig.Append(gun.Care).Append(',').Append(gun.Suppressed).Append(',').Append(gun.RecoilWater).Append(':').Append(gun.RecoilReleasePermille).Append(',');
            foreach (GameItem child in item.FindAllChildItems())
            {
                if (child == null || !child.IsTag("WEAPON_MOD_TAG")) continue;
                names.Add(child.name);
                sig.Append(child.identifier).Append('|');
            }
            sig.Append('k').Append((int)gun.Kind);
            if (RunSession.DevState != null) sig.Append(RunSession.DevState.Passives);
            foreach (GameItem u in GearWindow.UtilityItems()) if (u != null) sig.Append('u').Append(u.identifier);
            sig.Append("|h").Append(info.HitRange).Append(':').Append(string.Join(",", info.Hit0)).Append(':').Append(string.Join(",", info.Hit1));
            info.Mods = names.Count > 0 ? Loc.T("nightrun.tip.panel_mods", string.Join(Loc.T("nightrun.tip.panel_sep"), names.ToArray())) : Loc.T("nightrun.tip.panel_no_mods");
            string source = GunRegistry.For(cfg).SourceOf(item.identifier);
            if (source != null) info.Add(SecParts, Loc.T("nightrun.tip.panel_source", source), true);
            sig.Append("|a").Append(info.ApLine).Append(string.Join(",", info.ApNotes.ToArray()));
            sig.Append("|d").Append(string.Join(",", info.Details.ToArray()));
            info.Sig = sig.ToString();
            return info;
        }






        internal static string KickNote(RulesConfig cfg, WeaponSpec gun)
        {
            int n = KickCells.ShotsFit(cfg, gun);
            string key = "nightrun.tip.panel_recoil_cells" + (gun.Barrels > 0 ? "_barrel" : "") + (n > 0 ? "" : "_none");
            return Loc.T(key, n, n + 1, KickCells.ShotsFitAt(cfg, gun));
        }

        internal static string TickTip(string rule, string extra, int at, int cur)
        {
            bool met = cur >= at;
            string state = met ? Loc.T("nightrun.tip.panel_tick_met", cur) : Loc.TN("nightrun.tip.panel_tick_short", at - cur, cur, at - cur);
            Color c = met ? MachineryStyle.PROGRESS_FILL : Ui.Dim;
            return rule + (string.IsNullOrEmpty(extra) ? "" : "\n" + extra) + "\n<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + state + "</color>";
        }



        private static PixelWindow OpenWindowOf(GameItem it)
        {
            if (it == null || !GameBridge.IsGunItem(it)) return null;
            PixelWindow w = it.contentWindow;
            return w != null && w.IsVisible() ? w : null;
        }






        internal static GameItem FindOpen(out PixelWindow window)
        {
            GameItem best = null;
            window = null;
            WindowsHandler h = WindowsHandler.current;
            if (h == null) return null;
            List<PixelWindow> open = h.visibleWindows;
            if (open == null) return null;
            for (int i = 0; i < open.Count; i++)
            {
                PixelWindow w = open[i];
                if (w == null || !Visible(w) || (window != null && w.focusStamp <= window.focusStamp)) continue;

                try
                {
                    List<GameItem> owners = w.parentItems;
                    if (owners == null) continue;
                    foreach (GameItem it in owners)
                        if (OpenWindowOf(it) == w) { best = it; window = w; break; }
                }
                catch (Exception) { }
            }
            return best;
        }



        private static GameObject _watchGo;
        private static GameItem _item;
        private static PixelWindow _win;
        private static GameObject _holder;
        private static RectTransform _design, _panel, _fx;
        private static float _ph, _fxh;

        private const float FxW = 380f;
        private static string _sig;
        private static int[] _vals, _prev;
        private static int[] _curve, _curveBase;
        private static int[] _hit, _hitBase;
        private static float _nextScan;
        private static string _lastError;


        internal static Info DevInfo;
        internal static bool DevOpen { get { return _panel != null; } }
        internal static GameItem DevItem { get { return _panel != null ? _item : null; } }
        internal static int DevBuilds;


        internal static Rect DevPanelRect, DevWindowRect;

        internal static Rect DevFxRect;

        public static void Boot()
        {
            if (_watchGo != null) return;
            _watchGo = new GameObject("nightrun_gunpanel_watch");
            UnityEngine.Object.DontDestroyOnLoad(_watchGo);
            _watchGo.AddComponent<GunPanelWatcher>();
        }

        internal static void Tick()
        {
            try
            {


                if (EmporiumEntry.Instance == null && !PlayerStore.HasInstance)
                {
                    if (_panel != null || _win != null) Hide();
                    return;
                }

                if (_win != null && !Visible(_win)) Hide();

                for (int i = _flipped.Count - 1; i >= 0; i--) if (!Visible(_flipped[i])) _flipped.RemoveAt(i);

                float now = Time.unscaledTime;
                if (now >= _nextScan) { _nextScan = now + 0.25f; RunSession.WatchParts(); Rescan(); }


                if (_holder != null) _holder.SetActive(_holder.transform.parent != LetterboxManager.DockRoot || !GameBridge.VanillaModalOpen());

            }
            catch (Exception e) { Fail(e); }
        }







        internal static void LateTick()
        {
            try { if (_holder != null && _win != null) Place(); }
            catch (Exception e) { Fail(e); }
        }

        private static void Fail(Exception e)
        {
            string m = e.GetType().Name + ": " + e.Message;

            if (m != _lastError) { _lastError = m; ProbeLog.Line("!! 枪械属性面板出错：" + m + "｜" + (e.StackTrace ?? "").Replace("\r", "").Replace("\n", " ⏎ ")); ProbeLog.Flush(); }
            Hide();
        }


        internal static void DevScanNow() { _nextScan = 0f; Tick(); }

        private static bool Visible(PixelWindow w)
        {
            try { return w.IsVisible(); } catch (Exception) { return false; }
        }

        private static void Rescan()
        {
            PixelWindow w;
            long perf = PerfMeter.Now();
            GameItem it = FindOpen(out w);
            PerfMeter.Add("其中：找开着的改枪窗口", perf);
            if (it == null) { Hide(); return; }
            if (it != _item || _win == null) { Hide(); _item = it; _vals = null; _prev = null; }
            _win = w;
            if (_holder == null) DrawButton();
            int[] cur = ReadValues(it);

            if (_vals != null && !SameValues(_vals, cur)) _prev = _vals;

            if (_vals == null || !SameValues(_vals, cur)) RunSession.RefreshGun(it);
            _vals = cur;
            Info info = Build(it, _prev != null && !SameValues(_prev, cur) ? _prev : null);
            if (info == null) { Hide(); return; }

            if (info.Burst)
            {
                int[] now = { info.Water, info.Release };
                if (_curve != null && (_curve[0] != now[0] || _curve[1] != now[1])) _curveBase = _curve;
                _curve = now;
                if (_curveBase != null && (_curveBase[0] != now[0] || _curveBase[1] != now[1]))
                {
                    info.HasBase = true; info.BaseWater = _curveBase[0]; info.BaseRelease = _curveBase[1];
                    info.Sig += "|c" + info.BaseWater + ":" + info.BaseRelease;
                }
            }

            if (HasHitCurve(info))
            {
                if (_hit != null && !SameCurve(_hit, info.Hit0)) _hitBase = _hit;
                _hit = info.Hit0;
                if (_hitBase != null && !SameCurve(_hitBase, info.Hit0))
                {
                    info.HitBase = _hitBase;
                    info.Sig += "|hb" + string.Join(",", _hitBase);
                }
            }

            if (!Shown(w)) { ClearPanel(); return; }
            if (_panel != null && info.Sig == _sig) return;
            Draw(info);
        }

        private static bool SameValues(int[] a, int[] b)
        {
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private static bool SameCurve(int[] a, int[] b)
        {
            return a.Length == b.Length && SameValues(a, b);
        }





        private static bool Shown(PixelWindow w) { return ModSettings.GunPanelOpen != _flipped.Contains(w); }


        private static void Toggle()
        {
            if (_win == null) return;
            if (!_flipped.Remove(_win)) _flipped.Add(_win);
            ProbeLog.Line("[枪械面板] " + (Shown(_win) ? "打开" : "收起") + "：" + (_item != null ? _item.identifier : "?"));
            Rescan();
        }

        private static readonly List<PixelWindow> _flipped = new List<PixelWindow>();
        private static UiButton _close;
        private const float CloseSize = 24f;
        private static UiButton _open;
        private static float _openW;
        private const float OpenH = 34f, OpenSize = 15f;


        private static void DrawButton()
        {
            RectTransform design = Ui.Layer("nightrun_gunpanel", out _holder);
            if (design == null) return;
            _logStack = true;
            _design = design;
            string label = Loc.T("nightrun.tip.panel_title");
            _openW = Mathf.Ceil(Ui.TextW(label, OpenSize)) + 32f;
            _open = Ui.Button(design, 0f, 0f, _openW, OpenH, label, OpenSize, Toggle);
            Place();
        }


        private static void ClearPanel()
        {
            if (_panel != null) UnityEngine.Object.Destroy(_panel.gameObject);
            if (_fx != null) UnityEngine.Object.Destroy(_fx.gameObject);
            _panel = null;
            _fx = null;
            _close = null;
            _tipLayer = null;
            _tickHovers.Clear();
            _hitHovers.Clear();
            _sig = null;
            DevInfo = null;
            DevPanelRect = DevFxRect = new Rect();
            if (_open != null) _open.Set(null, true, false);
        }


        internal static void DevShow(GameItem gun)
        {
            gun.contentWindow.Show();
            gun.contentWindow.ToFront();
            DevScanNow();
            if (_panel == null && _open != null) _open.OnClick();
        }





        internal static string DevClickClose(out bool reachable)
        {
            reachable = false;
            if (_close == null || _close.OnClick == null) return null;
            var rt = (RectTransform)_close.transform;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(WindowArea.CamOf(rt.GetComponentInParent<Canvas>()), (c[0] + c[2]) / 2f);
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null) es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = sp }, hits);
            reachable = hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rt);
            string top = hits.Count > 0 ? hits[0].gameObject.name : "（什么都没有）";
            _close.OnClick();
            return "× 在屏幕 " + sp + "，最上面的是 " + top;
        }

        private static void Hide()
        {
            _open = null;
            ClearPanel();
            _win = null;
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _design = null;
            _item = null;
            _vals = null;
            _prev = null;
            _curve = null;
            _curveBase = null;
            _hit = null;
            _hitBase = null;
            DevWindowRect = new Rect();
        }




        private static Rect WindowRect(PixelWindow w, RectTransform design)
        {
            RectTransform rt = w.rectTransform;
            Vector3 tl = design.InverseTransformPoint(rt.TransformPoint(Vector3.zero));
            Vector3 br = design.InverseTransformPoint(rt.TransformPoint(new Vector3(w.widthPixels, -w.heightPixels, 0f)));
            float l = 960f + tl.x, t = 540f - tl.y, r = 960f + br.x, b = 540f - br.y;
            return new Rect(l, t, r - l, b - t);
        }






        private static void Restack()
        {
            if (_holder == null || _win == null) return;


            Transform anc = _win.rectTransform;
            Transform root = anc != null ? anc.parent : null;
            if (root == null) return;
            Canvas c = anc.GetComponentInParent<Canvas>();
            if (c == null) return;
            Transform h = _holder.transform;
            bool moved = false;




            if (h.parent != root) { h.SetParent(root, false); moved = true; }
            int ai = anc.GetSiblingIndex(), hi = h.GetSiblingIndex();
            if (hi != ai + 1) { h.SetSiblingIndex(hi < ai ? ai : ai + 1); moved = true; }
            AlignDesign(moved && _logStack);
            if (moved && _logStack)
            {
                _logStack = false;
                ProbeLog.Line("[枪械面板·层] 画布 " + c.rootCanvas.name + "（排序 " + c.rootCanvas.sortingOrder + "）；改枪窗口 " + anc.name + " 在 " + root.name + " 下是第 " + anc.GetSiblingIndex()
                              + " 个（共 " + root.childCount + " 个）；面板放在第 " + h.GetSiblingIndex() + " 个");
            }
        }
        private static bool _logStack;







        private static void AlignDesign(bool log)
        {
            if (_design == null || _holder == null) return;
            RectTransform host = Ui.Host();
            var hrt = _holder.transform as RectTransform;
            if (host == null || hrt == null) return;
            Canvas from = host.GetComponentInParent<Canvas>(), to = hrt.GetComponentInParent<Canvas>();
            if (from == null || to == null) return;
            Camera fc = WindowArea.CamOf(from), tc = WindowArea.CamOf(to);
            Vector2 s0 = RectTransformUtility.WorldToScreenPoint(fc, host.TransformPoint(Vector3.zero));
            Vector2 s1 = RectTransformUtility.WorldToScreenPoint(fc, host.TransformPoint(new Vector3(1000f, 0f, 0f)));
            Vector2 l0, l1;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hrt, s0, tc, out l0)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(hrt, s1, tc, out l1)) return;
            float k = (l1 - l0).magnitude / 1000f;
            if (k <= 0f || float.IsNaN(k)) return;
            Vector3 pos = new Vector3(l0.x, l0.y, 0f);
            if ((_design.localPosition - pos).sqrMagnitude > 0.0001f) _design.localPosition = pos;
            if (Mathf.Abs(_design.localScale.x - k) > 0.00001f || Mathf.Abs(_design.localScale.y - k) > 0.00001f) _design.localScale = new Vector3(k, k, 1f);
            if (_design.localRotation != Quaternion.identity) _design.localRotation = Quaternion.identity;
            if (log) ProbeLog.Line("[枪械面板·层] 设计框对齐：Host 相机 " + (fc != null ? fc.name : "无") + "，面板相机 " + (tc != null ? tc.name : "无") + "，缩放 " + k.ToString("0.#####") + "，中心 " + l0);
        }







        private static Rect ScreenInDesign()
        {
            return InDesign(null);
        }





        private static Rect GameAreaInDesign()
        {
            return InDesign(WindowArea.ScreenArea());
        }


        private static Rect InDesign(Rect? area)
        {
            var fallback = new Rect(0f, 0f, 1920f, 1080f);
            Canvas c = _design != null ? _design.GetComponentInParent<Canvas>() : null;
            if (c == null) return fallback;
            Camera cam = WindowArea.CamOf(c);
            Rect px = area ?? (cam != null ? cam.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height));
            Vector2 lo, hi;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_design, px.min, cam, out lo)) return fallback;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_design, px.max, cam, out hi)) return fallback;
            float l = 960f + lo.x, r = 960f + hi.x, t = 540f - hi.y, b = 540f - lo.y;
            if (float.IsNaN(l) || float.IsNaN(r) || r - l < PanelW || b - t < 100f) return fallback;
            return new Rect(l, t, r - l, b - t);
        }

        private static void Place()
        {
            if (_win == null || _design == null) return;
            Restack();
            Rect wr = WindowRect(_win, _design);
            Rect sb = ScreenInDesign(), ga = GameAreaInDesign();

            float left = sb.xMin + 4f, right = sb.xMax - 4f, top = Mathf.Max(sb.yMin, ga.yMin) + 4f, bottom = Mathf.Min(sb.yMax, ga.yMax) - 4f;
            DevWindowRect = wr;

            if (_open != null)
            {
                float by = wr.yMax + Gap + OpenH <= bottom ? wr.yMax + Gap : wr.yMin - Gap - OpenH;
                var bp = new Vector2(Mathf.Clamp(wr.xMin, left, Mathf.Max(left, right - _openW)), -by);
                var brt = (RectTransform)_open.transform;
                if (brt.anchoredPosition != bp) brt.anchoredPosition = bp;
            }
            if (_panel == null) return;
            float x = wr.xMax + Gap;
            if (x + PanelW > right)
            {
                x = wr.xMin - Gap - PanelW;
                if (x < left) x = Mathf.Max(left, right - PanelW);
            }
            float y = Mathf.Clamp(wr.yMin, top, Mathf.Max(top, bottom - _ph));
            Vector2 pos = new Vector2(x, -y);
            if (_panel.anchoredPosition != pos) _panel.anchoredPosition = pos;
            DevPanelRect = new Rect(x, y, PanelW, _ph);
            if (_fx != null)
            {

                bool mainRight = x >= wr.xMax;
                float fxx = mainRight ? x + PanelW + Gap : x - Gap - FxW;
                if (fxx + FxW > right || fxx < left)
                {
                    fxx = mainRight ? wr.xMin - Gap - FxW : wr.xMax + Gap;
                    if (fxx + FxW > right || fxx < left) fxx = mainRight ? Mathf.Max(left, right - FxW) : left;
                }
                float fxy = Mathf.Clamp(wr.yMin, top, Mathf.Max(top, bottom - _fxh));
                Vector2 fp = new Vector2(fxx, -fxy);
                if (_fx.anchoredPosition != fp) _fx.anchoredPosition = fp;
                DevFxRect = new Rect(fxx, fxy, FxW, _fxh);
            }
            else DevFxRect = new Rect();
        }



        private static void Draw(Info info)
        {
            ClearPanel();
            _sig = info.Sig;
            RectTransform design = _design;
            if (design == null) return;
            DevBuilds++;


            float nameW = 90f;
            foreach (Row r in info.Rows) nameW = Mathf.Max(nameW, Ui.TextW(r.Name, 16f) + 10f);
            nameW = Mathf.Max(nameW, Ui.TextW(Loc.T("nightrun.tip.ap_head"), 16f) + 10f);
            foreach (string key in SecKeys) nameW = Mathf.Max(nameW, Ui.TextW(Loc.T(key), 16f) + 10f);
            nameW = Mathf.Min(nameW, 150f);
            float barX = Pad + nameW + 8f;
            float valW = 78f;
            var blocks = new float[info.Rows.Length];


            var secText = new List<string>[SecKeys.Length];
            var secDim = new List<bool>[SecKeys.Length];
            var fxLines = new List<string>();
            float valX = 0f, barW = 0f, noteW = 0f, apH = 0f, detailsTop = 0f, h = float.MaxValue;
            for (int pass = 0; pass < 2 && h > MaxH; pass++)
            {
                for (int s = 0; s < SecKeys.Length; s++) { secText[s] = new List<string>(); secDim[s] = new List<bool>(); }
                secText[SecParts].Add(info.Mods);
                secDim[SecParts].Add(info.Mods == Loc.T("nightrun.tip.panel_no_mods"));
                for (int k = 0; k < info.Details.Count; k++)
                {
                    int s = info.DetailSec[k], last = secText[s].Count - 1;


                    if (s == SecEffect) { if (pass == 0) fxLines.Add(info.Details[k]); }
                    else if (pass == 1 && info.DetailDim[k] && last >= (s == SecParts ? 1 : 0) && secDim[s][last])
                        secText[s][last] += Loc.T("nightrun.tip.panel_join") + info.Details[k];
                    else { secText[s].Add(info.Details[k]); secDim[s].Add(info.DetailDim[k]); }
                }
                foreach (float width in Widths)
                {
                    PanelW = width;
                    valX = PanelW - Pad - valW;
                    barW = valX - 6f - barX;
                    noteW = PanelW - Pad - barX;
                    apH = Ui.NoteH(info.ApLine, noteW, 15f) + 10f;
                    foreach (string s in info.ApNotes) apH += Ui.NoteH(s, noteW, 13f);
                    float y = Ui.WinTop + apH;
                    for (int i = 0; i < blocks.Length; i++)
                    {
                        blocks[i] = 30f + Ui.NoteH(info.Rows[i].Note, noteW, 13f) + 6f + (i == 3 && info.Burst ? CurveH + 6f : 0f)
                                    + (i == 5 && HasHitCurve(info) ? HitCurveH + 6f : 0f);
                        y += blocks[i];
                    }
                    y += 10f;
                    detailsTop = y;

                    for (int s = 0; s < SecKeys.Length; s++)
                    {
                        if (secText[s].Count == 0) continue;
                        foreach (string line in secText[s]) y += Ui.NoteH(line, noteW, 13f);
                        y += SecGap;
                    }
                    h = y + Ui.WinPad;
                    if (h <= MaxH) break;
                }
            }
            _ph = h;

            RectTransform win = Ui.Window(design, "gunpanel", 0f, 0f, PanelW, h, Loc.T("nightrun.tip.panel_title"));
            _panel = win;
            _close = Ui.Button(win, PanelW - Ui.WinPad - CloseSize - 2f, Ui.WinPad + (Ui.TitleH - CloseSize) / 2f, CloseSize, CloseSize, "×", 15f, Toggle);

            float tagX = Ui.WinPad + 10f + Ui.TextW(Loc.T("nightrun.tip.panel_title"), 16f) + 12f;
            GunClassDef cls = RunSession.Config.Class(info.Gun.Kind);
            string clsName = Loc.T(cls.NameKey);
            if (info.Gun.Barrels > 0) clsName = Loc.T("nightrun.tip.class_barrels", clsName, Loc.T("nightrun.tip.gun_barrels_" + info.Gun.Barrels));
            float tagW = Ui.TextW(clsName, 14f) + 16f, tagY = Ui.WinPad + (Ui.TitleH - TagH) / 2f;
            UnityEngine.UI.Image tag = Ui.Box(win, tagX, tagY, tagW, TagH, Ui.Panel, true);
            Ui.Frame(win, tagX, tagY, tagW, TagH, 2f, Ui.CyanDim);
            Ui.Text(win, tagX, tagY, tagW, TagH, 14f, TextAlignmentOptions.Center, Ui.Ink, clsName).enableWordWrapping = false;


            _tipLayer = Ui.Rect(win, "gunpanel_tip", 0f, 0f, PanelW, h);
            _tickHovers.Clear();
            _hitHovers.Clear();
            _classHover = tag.gameObject.AddComponent<ChipHover>();
            _classHover.Tip = ClassTip(info);
            _classHover.Name = "class";
            _classHover.Layer = _tipLayer;
            _classHover.X = tagX; _classHover.Y = tagY; _classHover.W = tagW; _classHover.Hh = TagH;
            _classHover.BoundsW = PanelW; _classHover.BoundsH = h;
            _classHover.BesideX = TipBesideX;
            _classHover.Shown = Learn.MarkClassTipSeen;

            float qx = tagX + tagW - QSize / 2f, qy = tagY - QSize / 2f;
            UnityEngine.UI.Image q = Ui.Box(win, qx, qy, QSize, QSize, Ui.Panel, true);
            UnityEngine.UI.Image[] qf = Ui.Frame(q.transform, 0f, 0f, QSize, QSize, 2f, Ui.Cyan);
            Ui.Text(q.transform, 0f, 0f, QSize, QSize, 12f, TextAlignmentOptions.Center, Ui.Ink, "?").enableWordWrapping = false;
            ChipHover qh = q.gameObject.AddComponent<ChipHover>();
            qh.Tip = _classHover.Tip; qh.Name = "class"; qh.Layer = _tipLayer;
            qh.X = tagX; qh.Y = tagY; qh.W = tagW; qh.Hh = TagH; qh.BoundsW = PanelW; qh.BoundsH = h;
            qh.BesideX = TipBesideX;
            qh.Shown = Learn.MarkClassTipSeen;
            if (!Learn.ClassTipSeen) { ClassPulse pulse = q.gameObject.AddComponent<ClassPulse>(); pulse.Bg = q; pulse.Frame = qf; }



            Ui.Text(win, Pad, Ui.WinTop - 2f, nameW, 24f, 16f, TextAlignmentOptions.Left, Ui.White, Loc.T("nightrun.tip.ap_head")).enableWordWrapping = false;
            float ay = Ui.Note(win, barX, Ui.WinTop, noteW, info.ApLine, Ui.Cyan, 15f);
            foreach (string s in info.ApNotes) ay = Ui.Note(win, barX, ay, noteW, s, Ui.Dim, 13f);
            Ui.Box(win, Pad, Ui.WinTop + apH - 6f, PanelW - 2f * Pad, 2f, Ui.CyanDim);
            float cy = Ui.WinTop + apH;
            for (int i = 0; i < info.Rows.Length; i++)
            {
                Row r = info.Rows[i];
                TextMeshProUGUI n = Ui.Text(win, Pad, cy, nameW, 28f, 16f, TextAlignmentOptions.Left, r.Grey ? Ui.Dim : Ui.White, r.Name);
                n.enableWordWrapping = false;
                DrawBar(win, barX, cy + 2f, barW, r);
                string vt = r.Value.ToString();
                if (r.HasPrev)
                {
                    int dv = r.Value - r.Prev;
                    Color dc = dv > 0 ? MachineryStyle.PROGRESS_FILL : MachineryStyle.PROGRESS_FILL_WARNING;
                    vt += " <color=#" + ColorUtility.ToHtmlStringRGB(dc) + ">" + (dv > 0 ? "+" : "") + dv + "</color>";
                }
                TextMeshProUGUI v = Ui.Text(win, valX, cy, valW, 28f, 16f, TextAlignmentOptions.Right, r.Grey ? Ui.Dim : Ui.Ink, vt);
                v.enableWordWrapping = false;
                float noteBottom = Ui.Note(win, barX, cy + 30f, noteW, r.Note, Ui.Dim, 13f);
                if (i == 3 && info.Burst) DrawCurve(win, barX, cy + 30f + Ui.NoteH(r.Note, noteW, 13f) + 4f, noteW, info);
                if (i == 5 && HasHitCurve(info)) DrawHitCurve(win, barX, cy + 30f + Ui.NoteH(r.Note, noteW, 13f) + 4f, noteW, info);
                cy += blocks[i];
            }
            Ui.Box(win, Pad, detailsTop - 8f, PanelW - 2f * Pad, 2f, Ui.CyanDim);
            float dy = detailsTop;
            bool first = true;
            for (int s = 0; s < SecKeys.Length; s++)
            {
                if (secText[s].Count == 0) continue;
                if (!first) Ui.Box(win, Pad, dy - SecGap / 2f - 1f, PanelW - 2f * Pad, 1f, Ui.CyanDim);
                first = false;
                Ui.Text(win, Pad, dy - 2f, nameW, 22f, 16f, TextAlignmentOptions.Left, Ui.White, Loc.T(SecKeys[s])).enableWordWrapping = false;
                for (int k = 0; k < secText[s].Count; k++) dy = Ui.Note(win, barX, dy, noteW, secText[s][k], secDim[s][k] ? Ui.Dim : Ui.Ink, 13f);
                dy += SecGap;
            }

            _fx = null;
            _fxh = 0f;
            if (fxLines.Count > 0)
            {
                float fw = FxW - 2f * Pad, fy = Ui.WinTop;
                foreach (string line in fxLines) fy += Ui.NoteH(line, fw, 13f) + 8f;
                _fxh = Mathf.Min(fy - 8f + Ui.WinPad + 4f, MaxH);
                _fx = Ui.Window(design, "gunpanel_fx", 0f, 0f, FxW, _fxh, Loc.T("nightrun.tip.panel_sec_effect"));
                fy = Ui.WinTop;
                for (int k = 0; k < fxLines.Count; k++)
                {
                    if (k > 0) Ui.Box(_fx, Pad, fy - 5f, fw, 1f, Ui.CyanDim);
                    fy = Ui.Note(_fx, Pad, fy, fw, fxLines[k], Ui.Ink, 13f) + 8f;
                }
            }
            _tipLayer.SetAsLastSibling();

            if (_open != null) { _open.Set(null, true, true); _open.transform.SetAsLastSibling(); }
            DevInfo = info;
            _panel.anchoredPosition = new Vector2(0f, 0f);
            Place();
            ProbeLog.Line("[枪械面板] 画了 " + (_item != null ? _item.identifier : "?") + " 的属性面板：" + string.Join("、", ValueText(info)) + "；窗口 " + DevWindowRect + "，面板 " + DevPanelRect);
        }

        private static string[] ValueText(Info info)
        {
            var s = new string[info.Rows.Length];
            for (int i = 0; i < s.Length; i++) s[i] = info.Rows[i].Name + " " + info.Rows[i].Value + (info.Rows[i].HasPrev ? "（之前 " + info.Rows[i].Prev + "）" : "");
            return s;
        }





        private static void DrawCurve(RectTransform win, float x, float y, float w, Info info)
        {
            Func<int, int, int, int> at = (water, rel, i) => Weapons.RecoilAt(water, rel, i);
            int top = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                int wt = pass == 0 ? info.Water : info.BaseWater, rl = pass == 0 ? info.Release : info.BaseRelease;
                if (pass == 1 && !info.HasBase) break;
                top = Math.Max(top, at(wt, rl, CurveShots - 1));
                int cp = Weapons.RecoilCap(wt, rl);
                if (cp != int.MaxValue) top = Math.Max(top, cp);
            }
            int scale = Math.Max(40, (top + 19) / 20 * 20);
            Ui.Box(win, x, y, w, CurveH, new Color(0f, 0f, 0f, 0.35f));
            Ui.Frame(win, x, y, w, CurveH, 1f, Ui.CyanDim);
            TextMeshProUGUI title = Ui.Text(win, x + 6f, y + 2f, w - 12f, 16f, 13f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.tip.panel_curve_title"));
            title.enableWordWrapping = false;

            float widest = Mathf.Ceil(title.GetPreferredValues(Loc.T("nightrun.tip.panel_curve_axis", scale)).x);
            float lab = Mathf.Max(38f, widest + 12f), px0 = x + lab, px1 = x + w - 10f, py0 = y + 24f, py1 = y + CurveH - 20f;
            Func<int, float> vy = v => py0 + (py1 - py0) * Mathf.Clamp01((float)v / scale);
            Func<int, float> sx = i => px0 + 8f + i * (px1 - px0 - 16f) / (CurveShots - 1);

            for (int k = 0; k <= 2; k++)
            {
                int v = scale * k / 2;
                float ly = vy(v);
                Ui.Box(win, px0, ly, px1 - px0, 1f, new Color(0.93f, 0.90f, 0.84f, k == 0 ? 0.5f : 0.15f));
                Ui.Text(win, x + 2f, ly - 9f, lab - 6f, 16f, 12f, TextAlignmentOptions.Right, Ui.Dim, v == 0 ? "0" : Loc.T("nightrun.tip.panel_curve_axis", v)).enableWordWrapping = false;
            }

            for (int i = 0; i < CurveShots; i++)
                Ui.Text(win, sx(i) - 10f, py1 + 2f, 20f, 16f, 12f, TextAlignmentOptions.Center, Ui.Dim, (i + 1).ToString()).enableWordWrapping = false;

            if (info.HasBase)
            {
                for (float sxp = sx(0); sxp < sx(CurveShots - 1); sxp += 2f)
                {
                    float k = (sxp - sx(0)) / (sx(CurveShots - 1) - sx(0)) * (CurveShots - 1);
                    int i0 = Mathf.Min(CurveShots - 2, (int)k);
                    float f = k - i0;
                    float cur = Mathf.Lerp(at(info.Water, info.Release, i0), at(info.Water, info.Release, i0 + 1), f);
                    float old = Mathf.Lerp(at(info.BaseWater, info.BaseRelease, i0), at(info.BaseWater, info.BaseRelease, i0 + 1), f);
                    float yc = py0 + (py1 - py0) * Mathf.Clamp01(cur / scale), yo = py0 + (py1 - py0) * Mathf.Clamp01(old / scale);
                    if (Mathf.Abs(yc - yo) < 0.5f) continue;
                    Color fill = cur < old ? MachineryStyle.PROGRESS_FILL : MachineryStyle.PROGRESS_FILL_WARNING;
                    Ui.Box(win, Mathf.Round(sxp), Mathf.Min(yc, yo), 2f, Mathf.Abs(yc - yo), new Color(fill.r, fill.g, fill.b, 0.6f));
                }
                DrawCurveLine(win, info.BaseWater, info.BaseRelease, vy, sx, Ui.Dim, false);
            }

            int capNow = Weapons.RecoilCap(info.Water, info.Release);
            if (capNow != int.MaxValue)
            {
                float cy = Mathf.Round(vy(capNow));
                for (float dx = px0; dx < px1; dx += 8f) Ui.Box(win, dx, cy, 4f, 1f, new Color(0.93f, 0.90f, 0.84f, 0.6f));

                bool below = !info.HasBase && vy(Weapons.RecoilAt(info.Water, info.Release, CurveShots - 1)) > cy - 18f && cy + 16f <= py1 + 1f;
                Ui.Text(win, px1 - 100f, below ? cy + 1f : cy - 16f, 98f, 16f, 12f, TextAlignmentOptions.Right, Ui.Ink, Loc.T("nightrun.tip.panel_curve_cap", capNow)).enableWordWrapping = false;
            }
            if (info.HasBase)
            {
                int capOld = Weapons.RecoilCap(info.BaseWater, info.BaseRelease);
                if (capOld != int.MaxValue)
                    Ui.Text(win, px1 - 100f, vy(capOld) + 1f, 98f, 16f, 12f, TextAlignmentOptions.Right, Ui.Dim, Loc.T("nightrun.tip.panel_curve_old", capOld)).enableWordWrapping = false;
            }
            DrawCurveLine(win, info.Water, info.Release, vy, sx, Ui.Cyan, true);
        }


        private static void DrawCurveLine(RectTransform win, int water, int release, Func<int, float> vy, Func<int, float> sx, Color c, bool dots)
        {
            for (int i = 0; i < CurveShots; i++)
            {
                float xi = sx(i), yi = vy(Weapons.RecoilAt(water, release, i));
                if (i + 1 < CurveShots) Ui.Line(win, xi, yi, sx(i + 1), vy(Weapons.RecoilAt(water, release, i + 1)), 2f, c);
                if (dots) Ui.Box(win, Mathf.Round(xi) - 2f, Mathf.Round(yi) - 2f, 5f, 5f, c);
            }
        }

        private static bool HasHitCurve(Info info) { return info.Hit0 != null && info.Hit0.Length > 1 && info.Hit1 != null && info.Hit1.Length == info.Hit0.Length; }







        private static void DrawHitCurve(RectTransform win, float x, float y, float w, Info info)
        {
            int n = info.Hit0.Length;
            Color light = new Color(Ui.Cyan.r, Ui.Cyan.g, Ui.Cyan.b, 0.5f);
            Ui.Box(win, x, y, w, HitCurveH, new Color(0f, 0f, 0f, 0.35f));
            Ui.Frame(win, x, y, w, HitCurveH, 1f, Ui.CyanDim);
            TextMeshProUGUI title = Ui.Text(win, x + 6f, y + 2f, w - 12f, 16f, 13f, TextAlignmentOptions.Left, Ui.Dim, Loc.T("nightrun.tip.panel_hit_title"));
            title.enableWordWrapping = false;

            string aimed = Loc.T("nightrun.tip.panel_hit_aimed");
            float aw = Mathf.Ceil(title.GetPreferredValues(aimed).x);
            TextMeshProUGUI lg = Ui.Text(win, x + w - 8f - aw, y + 2f, aw + 2f, 16f, 12f, TextAlignmentOptions.Right, Ui.Dim, aimed);
            lg.enableWordWrapping = false;
            Ui.Box(win, x + w - 8f - aw - 20f, y + 10f, 14f, 2f, light);
            float widest = Mathf.Ceil(title.GetPreferredValues(Loc.T("nightrun.tip.panel_hit_axis", 100)).x);

            float lab = Mathf.Max(38f, widest + 12f), px0 = x + lab, px1 = x + w - 10f, py0 = y + 44f, py1 = y + HitCurveH - 20f;
            Func<int, float> vy = v => py1 - (py1 - py0) * Mathf.Clamp01(v / 100f);
            float step = (px1 - px0 - 16f) / (n - 1);
            Func<int, float> sx = i => px0 + 8f + i * step;

            for (int k = 0; k <= 2; k++)
            {
                int v = 50 * k;
                float ly = Mathf.Round(vy(v));
                Ui.Box(win, px0, ly, px1 - px0, 1f, new Color(0.93f, 0.90f, 0.84f, k == 0 ? 0.5f : 0.15f));
                Ui.Text(win, x + 2f, ly - 9f, lab - 6f, 16f, 12f, TextAlignmentOptions.Right, Ui.Dim, v == 0 ? "0" : Loc.T("nightrun.tip.panel_hit_axis", v)).enableWordWrapping = false;
            }

            for (int i = 0; i < n; i++)
            {
                int cell = i + 1;
                if (n > 12 && cell != 1 && cell % 2 != 0 && cell != info.HitRange) continue;

                if (n > 12 && info.HitRange % 2 != 0 && info.HitRange > 1 && Math.Abs(cell - info.HitRange) == 1) continue;
                Ui.Text(win, sx(i) - 10f, py1 + 2f, 20f, 16f, 12f, TextAlignmentOptions.Center, cell == info.HitRange ? Ui.Ink : Ui.Dim, cell.ToString()).enableWordWrapping = false;
            }

            int[] hb = info.HitBase;
            int m = hb != null ? Math.Min(n, hb.Length) : 0;
            if (m > 1)
            {
                for (float sxp = sx(0); sxp < sx(m - 1); sxp += 2f)
                {
                    float k = (sxp - sx(0)) / step;
                    int i0 = Mathf.Min(m - 2, (int)k);
                    float f = k - i0;
                    float cur = Mathf.Lerp(info.Hit0[i0], info.Hit0[i0 + 1], f), old = Mathf.Lerp(hb[i0], hb[i0 + 1], f);
                    float yc = py1 - (py1 - py0) * Mathf.Clamp01(cur / 100f), yo = py1 - (py1 - py0) * Mathf.Clamp01(old / 100f);
                    if (Mathf.Abs(yc - yo) < 0.5f) continue;
                    Color fill = cur > old ? MachineryStyle.PROGRESS_FILL : MachineryStyle.PROGRESS_FILL_WARNING;
                    Ui.Box(win, Mathf.Round(sxp), Mathf.Min(yc, yo), 2f, Mathf.Abs(yc - yo), new Color(fill.r, fill.g, fill.b, 0.6f));
                }
                for (int i = 0; i + 1 < m; i++) Ui.Line(win, sx(i), vy(hb[i]), sx(i + 1), vy(hb[i + 1]), 2f, Ui.Dim);
            }

            for (int i = 0; i + 1 < n; i++) Ui.Line(win, sx(i), vy(info.Hit1[i]), sx(i + 1), vy(info.Hit1[i + 1]), 2f, light);
            for (int i = 0; i + 1 < n; i++) Ui.Line(win, sx(i), vy(info.Hit0[i]), sx(i + 1), vy(info.Hit0[i + 1]), 2f, Ui.Cyan);

            int best = 0;
            for (int i = 1; i < n; i++) if (info.Hit0[i] > info.Hit0[best]) best = i;
            float bx = Mathf.Round(sx(best)), by = Mathf.Round(vy(info.Hit0[best]));
            Ui.Box(win, bx - 3f, by - 3f, 7f, 7f, Ui.Ink);


            string peak = Loc.T("nightrun.tip.panel_hit_peak", info.Hit0[best]);
            float pw = Mathf.Ceil(title.GetPreferredValues(peak).x * 12f / 13f) + 4f;
            float lx = Mathf.Clamp(bx - pw / 2f, px0 + 1f, px1 - pw);
            float rowTop = y + 22f;
            Func<float, bool> crossed = ty =>
            {
                for (int g = 1; g <= 2; g++) { float gy = Mathf.Round(vy(50 * g)); if (gy >= ty && gy <= ty + 15f) return true; }
                for (float qx = lx; qx <= lx + pw; qx += 2f)
                {
                    float k = Mathf.Clamp((qx - sx(0)) / step, 0f, n - 1);
                    int i0 = Mathf.Min(n - 2, (int)k);
                    float f = k - i0;
                    foreach (int[] line in new[] { info.Hit0, info.Hit1, m > i0 + 1 ? hb : null })
                    {
                        if (line == null) continue;
                        float ly = vy(Mathf.RoundToInt(Mathf.Lerp(line[i0], line[i0 + 1], f)));
                        if (ly >= ty - 1f && ly <= ty + 15f) return true;
                    }
                }
                return false;
            };
            float above = by - 5f - 15f;
            float ty0 = above >= rowTop && !crossed(above) ? above : rowTop;
            Ui.Text(win, lx, ty0 - 1f, pw, 16f, 12f, TextAlignmentOptions.Center, Ui.Ink, peak).enableWordWrapping = false;
            DevHitPeakCell = best + 1;
            DevHitPeakLabel = new Rect(lx - x, ty0 - 1f - y, pw, 16f);

            if (_tipLayer == null) return;
            for (int i = 0; i < n; i++)
            {
                int cell = i + 1;
                string tip = Loc.TN("nightrun.tip.panel_hit_cell", cell, cell, info.Hit0[i], info.Hit1[i]);
                if (i < m) tip += "\n<color=#" + ColorUtility.ToHtmlStringRGB(Ui.Dim) + ">" + Loc.T("nightrun.tip.panel_hit_old", hb[i]) + "</color>";
                if (cell == info.HitRange) tip += "\n" + Loc.T("nightrun.tip.panel_hit_best");
                float hx = sx(i) - step / 2f, hy = py0 - 4f, hw = step, hh = py1 - py0 + 8f;
                UnityEngine.UI.Image hit = Ui.Box(win, hx, hy, hw, hh, new Color(0f, 0f, 0f, 0f), true);
                ChipHover hv = hit.gameObject.AddComponent<ChipHover>();
                hv.Tip = tip;
                hv.Name = "hit " + cell;
                hv.Layer = _tipLayer;
                hv.X = hx; hv.Y = hy; hv.W = hw; hv.Hh = hh;
                hv.BoundsW = _tipLayer.sizeDelta.x; hv.BoundsH = _tipLayer.sizeDelta.y;
                hv.BesideX = TipBesideX;
                _hitHovers.Add(hv);
            }
        }

        private static readonly List<ChipHover> _hitHovers = new List<ChipHover>();


        internal static int DevHitPeakCell;
        internal static Rect DevHitPeakLabel;


        internal static string DevHoverHit(int cell)
        {
            if (_panel == null) return null;
            foreach (ChipHover hv in _hitHovers)
                if (hv != null && hv.Name == "hit " + cell) { hv.Show(); return hv.Tip; }
            return null;
        }


        internal static int DevHitCount { get { return _hitHovers.Count; } }





        private static void FillBar(RectTransform root, float ix, float iy, float iw, float ih, Row r, float from, float to, float white)
        {
            var cuts = new List<int>(r.Ticks ?? new int[0]);
            cuts.Sort();
            for (int k = cuts.Count - 1; k > 0; k--) if (cuts[k] == cuts[k - 1]) cuts.RemoveAt(k);
            for (int k = 0; k <= cuts.Count; k++)
            {
                float a = Mathf.Max(from, k == 0 ? 0f : Px(iw, cuts[k - 1])), b = Mathf.Min(to, k < cuts.Count ? Px(iw, cuts[k]) : iw);
                if (b <= a + 0.5f) continue;
                float t = cuts.Count == 0 ? 0f : (float)k / cuts.Count;
                Color c = r.Grey ? Ui.Dim : cuts.Count == 0 ? Ui.Cyan : t < 0.5f ? Color.Lerp(Ui.Bad, Ui.Warn, t * 2f) : Color.Lerp(Ui.Warn, MachineryStyle.PROGRESS_FILL, t * 2f - 1f);
                Ui.Box(root, ix + a, iy, b - a, ih, Color.Lerp(c, Color.white, white));
            }
        }


        private static void DrawBar(RectTransform root, float x, float y, float w, Row r)
        {
            UnityEngine.UI.Image frame = Ui.Box(root, x, y, w, BarH, Color.white);
            DevLayoutExport.MarkWhole(frame.rectTransform, "gunbar", r.Name, "value=" + r.Value);
            Sprite fs = null;
            try { fs = MachineryStyle.ProgressFrame; } catch (Exception) { }
            if (fs != null)
            {
                frame.sprite = fs;
                frame.type = UnityEngine.UI.Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 0.5f;
            }
            else
            {
                frame.color = Ui.Off;
                Ui.Frame(root, x, y, w, BarH, 2f, Ui.Dim);
            }
            float iw = w - 2f * BarInset, ih = BarH - 2f * BarInset, ix = x + BarInset, iy = y + BarInset;
            Ui.Box(root, ix, iy, iw, ih, new Color(0f, 0f, 0f, 0.35f));
            float full = Px(iw, r.Value), was = Px(iw, r.Prev);
            float common = r.HasPrev ? Mathf.Min(full, was) : full;
            FillBar(root, ix, iy, iw, ih, r, 0f, common, 0f);
            if (r.HasPrev) FillBar(root, ix, iy, iw, ih, r, was, full, 0.6f);
            if (r.HasPrev && full < was - 0.5f) Ui.Box(root, ix + full, iy, was - full, ih, new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.3f));
            if (r.Ticks != null)
                for (int k = 0; k < r.Ticks.Length; k++)
                {
                    float tx = ix + Px(iw, r.Ticks[k]);

                    Ui.Box(root, tx - 3f, y - 2f, 6f, BarH + 4f, Ui.PanelDark);
                    Ui.Box(root, tx - 2f, y - 1f, 4f, BarH + 2f, Ui.Ink);
                    string tip = r.TickTips != null && k < r.TickTips.Length ? r.TickTips[k] : null;
                    if (string.IsNullOrEmpty(tip) || _tipLayer == null) continue;

                    UnityEngine.UI.Image hit = Ui.Box(root, tx - TickHit, y, 2f * TickHit, BarH, new Color(0f, 0f, 0f, 0f), true);
                    ChipHover hv = hit.gameObject.AddComponent<ChipHover>();
                    hv.Tip = tip;
                    hv.Name = r.Name + " " + r.Ticks[k];
                    hv.Layer = _tipLayer;
                    hv.X = tx - TickHit; hv.Y = y; hv.W = 2f * TickHit; hv.Hh = BarH;
                    hv.BoundsW = _tipLayer.sizeDelta.x; hv.BoundsH = _tipLayer.sizeDelta.y;
                    hv.BesideX = TipBesideX;
                    _tickHovers.Add(hv);
                }
        }



        private const float TickHit = 6f;

        private const float TagH = 22f, QSize = 16f, SecGap = 9f;
        private static ChipHover _classHover;


        internal static string DevHoverClass()
        {
            if (_panel == null || _classHover == null) return null;
            _classHover.Show();
            return _classHover.Tip;
        }


        private static string ClassTip(Info info)
        {
            RulesConfig cfg = RunSession.Config;
            GunClassDef d = cfg.Class(info.Gun.Kind);
            var s = new System.Text.StringBuilder();
            s.Append(Loc.T(d.NameKey)).Append('\n').Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Ui.Dim)).Append('>')
             .Append(Loc.T("nightrun.tip.class_head")).Append("</color>");
            for (int k = 0; k < RowOfStat.Length; k++)
            {
                var stat = (GunClassGuide.Stat)k;
                s.Append('\n').Append(info.Rows[RowOfStat[k]].Name).Append("<pos=45%>").Append(GunClassGuide.Grade(d, stat));
                string note = GunClassGuide.GradeNoteKey(d, stat);
                if (note != null) s.Append(Loc.T(note));
            }
            List<GunClassGuide.Note> notes = GunClassGuide.Notes(cfg, d);
            if (notes.Count > 0) s.Append('\n');
            foreach (GunClassGuide.Note n in notes)
            {
                var args = new object[n.Args.Length];
                for (int i = 0; i < args.Length; i++) args[i] = n.Args[i];
                s.Append("\n· ").Append(Loc.T(n.Key, args));
            }
            return s.ToString();
        }


        private static readonly int[] RowOfStat = { 0, 5, 3, 2, 4, 1 };





        private static float TipBesideX()
        {
            Rect sb = ScreenInDesign();
            Rect pr = DevPanelRect;
            float w = TipBox.W, gap = 4f;
            if (pr.xMax + gap + w <= sb.xMax - 4f) return PanelW + gap;
            if (pr.xMin - gap - w >= sb.xMin + 4f) return -gap - w;
            return float.NaN;
        }
        private static RectTransform _tipLayer;
        private static readonly List<ChipHover> _tickHovers = new List<ChipHover>();


        internal static string DevHoverTick(int row, int at)
        {
            if (_panel == null || DevInfo == null || row < 0 || row >= DevInfo.Rows.Length) return null;
            string want = DevInfo.Rows[row].Name + " " + at;
            foreach (ChipHover hv in _tickHovers)
                if (hv != null && hv.Name == want) { hv.Show(); return hv.Tip; }
            return null;
        }

        internal static void DevTickLeave() { TipBox.Clear(_tipLayer); }


        internal static int DevTickCount { get { return _tickHovers.Count; } }

        private static float Px(float innerW, int value)
        {
            return innerW * Mathf.Clamp01((float)value / BarMax);
        }
    }


    internal sealed class GunPanelWatcher : MonoBehaviour
    {
        private void Update()
        {
            long perf = PerfMeter.Now(); GunPanel.Tick(); PerfMeter.Add("枪械属性面板", perf);
            perf = PerfMeter.Now(); ProbeLog.Try("刀改装窗口", KnifeSlots.Tick); PerfMeter.Add("刀改装窗口", perf);
        }
        private void LateUpdate() { long perf = PerfMeter.Now(); GunPanel.LateTick(); PerfMeter.Add("枪械属性面板：跟着窗口", perf); }
    }
}
