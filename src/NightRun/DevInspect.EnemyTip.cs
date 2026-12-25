#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal static partial class DevInspect
    {
        private static readonly LayoutEntry EtRoom = new LayoutEntry
        {
            Site = LayoutCatalog.DenSite, Name = "敌人说明框", Slug = "et-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "..............",
                "..............",
                "......t.......",
                "......Pt......",
                "......g...g...",
                "..............",
                "..............")
        };

        private static Unit _etU;


        private static bool TipStrikes(string tip)
        {
            foreach (string k in new[] { "nightrun.battle.et_melee", "nightrun.battle.et_shot", "nightrun.battle.et_volley", "nightrun.battle.et_grenade" })
                if (tip.Contains(Loc.T(k))) return true;
            return false;
        }


        private static Unit EtPut(Battle b, Pos at, Func<int, Pos, Unit> make)
        {
            Unit nu = null;
            for (int i = 0; i < b.Units.Count; i++)
            {
                Unit u = b.Units[i];
                if (u.IsAlly) continue;
                if (nu == null) { nu = make(u.Id, at); nu.Mood = Mood.Hostile; b.Units[i] = nu; }
                else { u.Pos = new Pos(13, i % 7); u.Mood = Mood.Unaware; u.Cards = null; u.StunTurns = 99; u.Intent = new Intent(); }
            }
            b.EnemyHitBonus = 0; b.EnemyDamagePct = 100; b.Player.Luck = 0;
            b.Grid.Set(new Pos(7, 3), Terrain.Floor);
            b.Player.Kit = ArmorKit.Of(new[] { ArmorDefs.New(ArmorDefs.PlateStandard, b.Cfg) });
            Teleport(b, new Pos(6, 3));
            return nu;
        }

        private static void EtWear(Battle b, Unit u, params string[] ids)
        {
            var ps = new List<ArmorPiece>();
            foreach (string id in ids) ps.Add(ArmorDefs.New(id, b.Cfg));
            u.Kit = ArmorKit.Of(ps.ToArray());
        }

        private static void EtGun(Battle b, Unit u, string gun, params string[] mods)
        {
            WeaponSpec w = GunMods.Spec(gun, mods, b.Cfg);
            u.Gun = new HeldItem { Weapon = w, Loaded = w.Magazine };
            u.GunMods = mods.Length > 0 ? mods : null;
            u.SpareMags = 2;
        }


        private static void EtStep(string slug, string name, Func<Battle, Unit> setup, params string[] want)
        {
            foreach (bool open in new[] { false, true })
            {
                bool full = open;
                _steps.Add(new Step
                {
                    Slug = slug + (full ? "-full" : ""), Name = name + (full ? "（按住明细键）" : ""), Look = "说明框的字不压、不出框，左右两半对齐，厉害的装备是黄字；明细红绿对",
                    Stage = () =>
                    {
                        Battle b = Cur();
                        if (b == null || !Ready(b)) return false;
                        Learn.DevReset(true, false);
                        BattleView.DevReset();
                        if (!full) { _etU = setup(b); BattleView.DevRedraw(); }
                        if (_etU == null) return Fail("没摆出人来");
                        BattleView.DevFold = !full;
                        BattleView.DevHover(_etU.Pos.X, _etU.Pos.Y);
                        _note = _etU.Intent.Kind + " " + _etU.Intent.Card + "；说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'";
                        ProbeLog.Line("[巡检] " + slug + (full ? "-full " : " ") + _note);
                        return true;
                    },
                    Check = () =>
                    {
                        string tip = Plain(BattleView.DevHoverInfo), bad = "";
                        foreach (string k in want)
                        {
                            string s = k.StartsWith("nightrun.") ? Plain(Loc.T(k)).Trim() : k;
                            if (!tip.Contains(s)) bad += "；缺 '" + s + "'";
                        }
                        foreach (string k in new[] { "nightrun.card.tip_hits", "nightrun.card.tip_safe", "nightrun.card.tip_next_hits", "nightrun.card.tip_next_safe" })
                            if (tip.Contains(Plain(Loc.T(k)))) bad += "；和意图卡重复 '" + Loc.T(k) + "'";
                        if (_etU.Intent.Card != CardKind.None && !full && tip.Contains(BattleView.CardName(_etU.Intent.Card))) bad += "；写了卡名";
                        if (full) bad += EtSums(tip);
                        foreach (string l in BattleView.DevTipWraps) if (l.StartsWith("掉字") || l.StartsWith("拆词")) bad += "；" + l;
                        ProbeLog.Line("[巡检] " + slug + " 折行：" + string.Join(" | ", BattleView.DevTipWraps.ToArray()));
                        Rect? r = BattleView.DevHoverBoxRect;
                        if (!r.HasValue) bad += "；没画框";
                        else if (!BattleView.DevTipInside(r.Value)) bad += "；框出了战斗画面 " + r.Value;
                        BattleView.DevFold = false;
                        return (bad.Length == 0 ? "对：" : "不对：" + bad.Substring(1) + "；") + _note;
                    }
                });
            }
        }


        private static string EtSums(string tip)
        {
            string hit = Plain(Loc.T("nightrun.battle.et_hit")), dmg = Plain(Loc.T("nightrun.battle.et_damage")), bad = "";
            string[] rows = tip.Split('\n');
            for (int i = 0; i < rows.Length; i++)
            {
                Match head = Regex.Match(rows[i], "^(" + hit + "|" + dmg + ") (\\d+)(%?)");
                if (!head.Success) continue;
                int want = int.Parse(head.Groups[2].Value), sum = 0, n = 0;
                for (int j = i + 1; j < rows.Length; j++)
                {
                    if (rows[j].StartsWith(Plain(Loc.T("nightrun.battle.et_all_hit")))) continue;

                    if (rows[j].StartsWith(Plain(Loc.T("nightrun.battle.et_armor_tear"))) || rows[j].StartsWith(Plain(Loc.T("nightrun.battle.et_armor_all"))) || rows[j].StartsWith(Plain(Loc.T("nightrun.battle.et_grenade_mid")))) break;
                    Match part = Regex.Match(rows[j], " ([+-]?\\d+)$");
                    if (!part.Success || Regex.IsMatch(rows[j], "^(" + hit + "|" + dmg + ") \\d+%?( |$)") || (n > 0 && !Regex.IsMatch(part.Groups[1].Value, "^[+-]"))) break;
                    sum += int.Parse(part.Groups[1].Value);
                    n++;
                }
                if (n > 0 && sum != want) bad += "；" + head.Value + " 各项加起来是 " + sum;
            }
            return bad;
        }


        private static readonly string[] EtRowKeys =
        {
            "nightrun.battle.desc_rat_meat", "nightrun.battle.desc_scav_raider", "nightrun.battle.desc_carrier", "nightrun.rep.tip_faction",
            "nightrun.battle.et_rep_lower", "nightrun.battle.et_rep_faction", "nightrun.rep.tip_witness", "nightrun.rep.tip_witness_noowner", "nightrun.rep.tip_witness_masked",
            "nightrun.cartel.tip_cartel_full", "nightrun.cartel.tip_cartel_gifts", "nightrun.cartel.tip_reporter", "nightrun.skill.tip_dazzled",
            "nightrun.battle.trait_patrol", "nightrun.battle.trait_look", "nightrun.battle.trait_wander", "nightrun.battle.trait_wander_stay",
            "nightrun.battle.trait_wander_idle", "nightrun.battle.trait_erratic", "nightrun.battle.trait_erratic_away", "nightrun.battle.trait_watch_look",
            "nightrun.battle.trait_watch_away", "nightrun.battle.trait_check", "nightrun.battle.trait_check_none", "nightrun.battle.tip_out_of_ammo",
            "nightrun.battle.tip_challenging", "nightrun.battle.tip_pacified", "nightrun.battle.tip_pacified_patrol", "nightrun.battle.tip_pursue_reach",
            "nightrun.battle.tip_pursue_safe", "nightrun.battle.tip_sweep_reach", "nightrun.battle.tip_sweep_safe", "nightrun.battle.tip_dash",
            "nightrun.battle.tip_dash_stay", "nightrun.battle.tip_devour", "nightrun.battle.tip_devour_stay", "nightrun.battle.tip_your_melee",
            "nightrun.battle.tip_haul", "nightrun.battle.tip_haul_stuck", "nightrun.skill.intent_throw_flash", "nightrun.skill.intent_throw_smoke",
            "nightrun.battle.intent_alarm_run", "nightrun.battle.intent_alarm_pull", "nightrun.battle.intent_reload", "nightrun.battle.intent_clearjam"
        };

        private static void EtWrapStep()
        {
            _steps.Add(new Step
            {
                Slug = "et-wraps", Name = "说明框里别的整句，两种宽各排一遍", Look = "只看核对",
                Stage = () => { Battle b = Cur(); return b != null && Ready(b); },
                Check = () =>
                {
                    var rows = new List<string>();
                    foreach (string k in EtRowKeys) rows.AddRange(Loc.T(k, 2, 2).Split('\n'));
                    foreach (string k in new[] { "shields", "ratking", "waylays" }) rows.Add(Loc.T("nightrun.battle.tip_" + k + "_label") + Loc.T("nightrun.battle.tip_" + k));
                    foreach (string k in new[] { "guard", "numb" }) rows.Add(Loc.T("nightrun.card.tip_" + k + "_label") + Loc.T("nightrun.card.tip_" + k, 10));
                    BattleView.DevWrapCheck(rows);
                    int bad = 0;
                    foreach (string l in BattleView.DevTipWraps) { if (l.StartsWith("掉字") || l.StartsWith("拆词")) bad++; ProbeLog.Line("[巡检] 折行 " + l); }
                    return (bad == 0 ? "对：" : "不对：") + rows.Count + " 句，折了行的 " + BattleView.DevTipWraps.Count + " 处，掉字、拆词 " + bad + " 处";
                }
            });
        }

        private static void AddEnemyTipSteps()
        {
            PeekEnter(EtRoom, "敌人说明框");
            EtWrapStep();
            EtStep("et-rat", "老鼠亮撕咬，挑战下手更狠（命中 +25、伤害 150%），你穿标准板", b =>
            {
                Unit u = EtPut(b, new Pos(8, 3), (id, p) => Enemies.Rat(id, p, b.Cfg));
                b.EnemyHitBonus = 25; b.EnemyDamagePct = 150;
                ForceCard(b, u, CardKind.RatTear);
                return u;
            }, "nightrun.battle.et_melee", "nightrun.battle.et_hit", "nightrun.battle.et_damage");
            EtStep("et-thief", "拿铅管的小偷：疼痛 60、头和手受伤、被晃眼、流血", b =>
            {
                Unit u = EtPut(b, new Pos(8, 3), (id, p) => Enemies.Thief(id, p, b.Cfg));
                u.Pain = 60; u.States.Put(new DazzledState(true, b.Round)); u.States.Put(new BleedState(true, 0));
                u.Wounds = new Wounds { Head = 1, Arm = 1, Leg = 1 };
                ForceCard(b, u, CardKind.Pursue);
                return u;
            }, "nightrun.battle.weapon_pipe", "nightrun.battle.tag_legit", "nightrun.battle.et_pain", "nightrun.battle.et_composure");
            EtStep("et-boss", "账房头目：重型板、哨兵3带配件、闪光弹、25 毫米榴弹（这一下打榴弹）", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Cartel.Soldier(id, p, b.Cfg, true, new Rng(3)));
                EtGun(b, u, "smg", "grip", "stock", "laser");
                u.Grenade = (int)ItemKind.Flashbang; u.UnderLoaded = 1;
                EtWear(b, u, ArmorDefs.PlateHeavy);
                ForceCard(b, u, CardKind.GrenadeShot);
                return u;
            }, "nightrun.battle.et_grenade", "nightrun.item.plate_heavy_name", "nightrun.item.grenade25_name", "nightrun.battle.tag_faction");
            EtStep("et-smg", "同样的士兵没带榴弹，普通枪口火力打你；特种板撕掉一半，外面套背心", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Cartel.Soldier(id, p, b.Cfg, true, new Rng(3)));
                EtGun(b, u, "smg", "grip", "stock");
                EtWear(b, u, ArmorDefs.Vest, ArmorDefs.PlateSpecial);
                ForceCard(b, u, CardKind.SteadyFire);
                return u;
            }, "nightrun.item.plate_special_name", "nightrun.battle.et_shot");
            EtStep("et-gunthief", "拿巢火的小偷，疼痛 30，远处", b =>
            {
                Unit u = EtPut(b, new Pos(11, 4), (id, p) => Enemies.GunThief(id, p, b.Cfg, Enemies.Nestfire(b.Cfg), new Rng(5)));
                u.Pain = 30;
                ForceCard(b, u, CardKind.RunFire);
                return u;
            }, "nightrun.battle.et_shot");
            EtStep("et-shotgun", "拿霰弹枪的卡特尔士兵亮定点轰击", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Enemies.CartelGunman(id, p, b.Cfg, new Rng(1)));
                EtGun(b, u, "shotgun");
                ForceCard(b, u, CardKind.ShotgunBlast);
                return u;
            }, "nightrun.battle.et_shot");
            EtStep("et-campboss", "营地头儿：双枪齐射、挡枪", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Enemies.CampBoss(id, p, b.Cfg));
                u.Intent = new Intent { Kind = IntentKind.Fire, Dest = u.Pos, TargetId = b.Player.Id };
                return u;
            }, "nightrun.battle.tip_shields", "nightrun.battle.et_volley");
            EtStep("et-worst", "字最多的：头目双枪带下挂、穿背心加重型板，疼、四处伤、晃眼、护身、麻木，你有掩体，下手更狠", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Enemies.CampBoss(id, p, b.Cfg));
                EtGun(b, u, "heavy_handmade_pistol", "pistol_switch", "laser", "match_barrel", "ammo_display", "grip_gel");
                u.Gun2 = new HeldItem { Weapon = GunMods.Spec("handmade_pistol", null, b.Cfg), Loaded = 3 };
                u.Pain = 60; u.States.Put(new DazzledState(true, b.Round)); u.Grenade = (int)ItemKind.Flashbang;
                u.Wounds = new Wounds { Head = 1, Arm = 1, Leg = 1 };
                EtWear(b, u, ArmorDefs.Vest, ArmorDefs.PlateHeavy);
                b.EnemyHitBonus = 25; b.EnemyDamagePct = 150;
                ForceCard(b, u, CardKind.SteadyFire);
                b.Player.Luck = 100; b.Grid.Set(new Pos(7, 3), Terrain.HalfCover);
                if (u.Cards != null) { u.Cards.Shielded = true; u.Cards.NumbUntil = b.Round + 3; }
                return u;
            }, "nightrun.item.plate_heavy_name");
            EtStep("et-raider", "打劫的拾荒者拿撬棍、穿轻型板", b =>
            {
                Unit u = EtPut(b, new Pos(7, 3), (id, p) => Enemies.ScavRaider(id, p, b.Cfg, "crowbar", 0));
                EtWear(b, u, ArmorDefs.PlateLight);
                ForceCard(b, u, CardKind.ScavSwing);
                return u;
            }, "nightrun.item.plate_light_name");
            EtStep("et-safe", "小偷离得远，打不到你：这一段整段灰", b =>
            {
                Unit u = EtPut(b, new Pos(0, 0), (id, p) => Enemies.KnifeThief(id, p, b.Cfg));
                ForceCard(b, u, CardKind.Slash);
                return u;
            }, "nightrun.battle.weapon_cleaver", "nightrun.battle.et_melee");
            EtStep("et-calm", "没发现你的拾荒客（平民），带烟雾弹", b =>
            {
                Unit u = EtPut(b, new Pos(8, 3), (id, p) => Enemies.Scavenger(id, p, b.Cfg, false));
                u.Mood = Mood.Unaware; u.Grenade = (int)ItemKind.Smoke; u.Intent = new Intent();
                return u;
            }, "nightrun.battle.tag_bystander");
            EtStep("et-challenge", "卡特尔士兵喝问你", b =>
            {
                Unit u = EtPut(b, new Pos(8, 3), (id, p) => Cartel.Soldier(id, p, b.Cfg, false, new Rng(3)));
                u.Mood = Mood.Challenging; u.ChallengeLeft = 2; u.Intent = new Intent();
                return u;
            }, "nightrun.battle.tag_faction");
            EtStep("et-stunned", "眩晕的小偷，卡壳的枪", b =>
            {
                Unit u = EtPut(b, new Pos(8, 3), (id, p) => Enemies.GunThief(id, p, b.Cfg, Enemies.Ironcraft(b.Cfg), new Rng(5)));
                u.Gun.Jammed = true; u.Intent = new Intent { Kind = IntentKind.Stunned };
                return u;
            }, "nightrun.battle.intent_stunned", "nightrun.battle.et_jammed");
            AddMateSteps();
        }
    }
}
#endif
