
using System;
using System.Collections.Generic;
using NightRun.Rules;

#if !NR_RELEASE
namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string Db = "double_barrel_shotgun", DbStock = "double_barrel_stock";
        private static Unit _bkT;
        private static Pos _bkFrom;
        private static int _bkEvents;

        private static string BkVerdict(bool ok, string d) { return (ok ? "对：" : "不对：") + d; }


        private static bool BkStand(string id, string mod, int dist, bool all)
        {
            Battle b = Cur();
            if (b == null || !DuReady(b)) return false;
            BattleView.DevReset();
            if (!HoldGun(b, id, id)) return false;
            if (mod != null)
            {
                string fit = RunSession.DevLoadoutFitMod(1, mod);
                GameItem it = GearWindow.ItemIn(1);
                if (it == null || !GameBridge.HasChild(it, mod)) return Fail("装不上 " + mod + "：" + fit);
            }
            foreach (HeldItem x in b.Player.Hands) if (x != null) x.ClearRecoil();
            DuGunsReady(b);
            HeldItem h = b.Player.Hands[1];
            b.Player.AP = b.Cfg.ActionPoints;
            if (h.Weapon.Barrels > 0 && (h.Weapon.ModeNow == FireMode.AllBarrels) != all) BattleView.DevSwitchMode(1);
            Pos s;
            if (!StandAt(b, dist, out _bkT, out s)) return Fail("找不到离木人 " + dist + " 格的站位");
            Teleport(b, s);
            BattleView.DevReset();
            BattleView.DevClick(_bkT.Pos.X, _bkT.Pos.Y, false);
            BattleView.DevHover(_bkT.Pos.X, _bkT.Pos.Y);
            return true;
        }

        private static string BkHand(Battle b)
        {
            WeaponSpec w = b.Player.Hands[1].Weapon;
            return w.Id + " " + w.Barrels + " 管，装 " + b.Player.Hands[1].Loaded + "，一枪 " + KickCells.PerShot(b.Cfg, w) + " 格、能装 " + KickCells.Cap(b.Cfg, w) + " 格，按钮 " + BattleView.DevHandMode(1);
        }

        private static void BkPreview(string slug, string name, string look, string id, string mod, int dist, bool all, int cap, bool kicks)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Pause = 0.5f,
                Stage = () => BkStand(id, mod, dist, all),
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    string badge = Plain(BattleView.DevBadgeText ?? "");
                    bool says = false;
                    foreach (string k in new[] { "", "_stuck", "_next", "_next_stuck" }) says |= badge.Contains(Loc.T("nightrun.battle.kick_badge" + k));
                    WeaponSpec w = b.Player.Hands[1].Weapon;
                    bool ok = KickCells.Cap(b.Cfg, w) == cap && says == kicks && (w.Barrels == 0 || (w.ModeNow == FireMode.AllBarrels) == all);
                    return BkVerdict(ok, BkHand(b) + "（要能装 " + cap + "）；牌子写顶退 " + says + "（要 " + kicks + "）；牌子 '" + badge.Replace("\n", " / ") + "'");
                }
            });
        }


        private static void BkFire(string slug, string name, string look, int shots, bool kicked, int spent)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = look, Frames = 24, IntervalMs = 60, LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _bkT == null) return Fail("上一步没摆成");
                    _bkFrom = b.Player.Pos;
                    _bkEvents = b.Events.Count;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null || _bkT == null) return false;
                    BattleView.DevClick(_bkT.Pos.X, _bkT.Pos.Y, false);
                    return b.Events.Count > _bkEvents;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int kicks = 0;
                    for (int i = _bkEvents; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.KickedBack && b.Events[i].UnitId == b.Player.Id) kicks++;
                    int gone = b.Player.Hands[1].Weapon.Magazine - b.Player.Hands[1].Loaded, ap = kicked ? 0 : b.Cfg.ActionPoints - spent;
                    bool ok = gone == shots && kicks == (kicked ? 1 : 0) && b.Player.AP == ap;
                    return BkVerdict(ok, "少了 " + gone + " 发（要 " + shots + "），顶退 " + kicks + " 次（要 " + (kicked ? 1 : 0) + "），行动点剩 " + b.Player.AP + "（要 " + ap
                        + "），" + _bkFrom + " → " + b.Player.Pos + "，格子 " + b.KickNow(b.Player, b.Player.Hands[1]));
                }
            });
        }


        private static void BkRows(string slug, string name, int hand, string heights, Func<bool> stage)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = name, Look = "有格子的手块高一排、写\"后坐力\"加方格，字和按钮不压；提示行的说明不出界", Pause = 0.8f,
                Stage = () =>
                {
                    if (!stage()) return Fail(slug + " 没摆成");
                    BattleView.DevHoverHand(hand);
                    return true;
                },
                Check = () =>
                {
                    string tip = Plain(BattleView.DevSkillHint ?? ""), rows = BattleView.DevHandRows;
                    return BkVerdict(tip.Contains(Loc.T("nightrun.battle.kick_word")) && rows.StartsWith("手块高 " + heights), rows + "（要 " + heights + "）；提示行 '" + tip + "'");
                }
            });
        }

        private static GameItem BkPart(GameItem gun, string id)
        {
            foreach (GameItem c in gun.FindAllChildItems()) if (c != null && c.identifier == id) return c;
            return null;
        }

        private static bool BkPulls(GameItem part)
        {
            GameInventory slot = part.parentInventory;
            return slot.mayInventoryRemoveItemFunc == null || slot.mayInventoryRemoveItemFunc(part, slot);
        }

        private static void AddBarrelsSteps()
        {
            _room = "barrels";
            ExpEnter("range-half", "双管和后坐力格");
            BkPreview("bk-bare", "裸双管瞄 2 格外的木人", "右手块枪名下有 1 个小格、这一枪多出来的画红；牌子写会后退、行动点清零；身后一格有黄虚线框和线；字不压格子", Db, null, 2, false, 1, true);
            BkRows("bk-tip", "指着右手块：手块加高一排写\"后坐力\"加格子；底下提示行写格子的说明（看板 787）", 1, "52 72", () => true);
            BkFire("bk-bare-fire","裸双管开一枪：打完自己后退 1 格", "火光一次；人往后滑一格，头上飘字；记录多一行", 1, true, 2);
            BkPreview("bk-stock", "装双管枪托，单管瞄他", "4 个小格，两个浅色；没有虚线框", Db, DbStock, 2, false, 4, false);
            BkFire("bk-stock-fire", "单管打一枪，站得住", "没有后退；格子涂满两个", 1, false, 2);
            BkPreview("bk-stock-all", "切到全管瞄他", "模式按钮写全管；4 个小格全是浅色；没有虚线框；牌子写两把铅弹的伤害", Db, null, 2, true, 4, false);
            BkFire("bk-stock-all-fire", "全管一起打，正好装下", "只响一次，两把铅弹一起飞；没有后退", 2, false, 2);
            SkCheck("bk-tired", "体力 1 时切不到全管", () =>
            {
                Battle b = Cur();
                if (b == null || !DuReady(b)) return "不对：房间没了";
                DuGunsReady(b);
                if (b.Player.Hands[1].Weapon.ModeNow == FireMode.AllBarrels) BattleView.DevSwitchMode(1);
                b.Player.Stamina = 1;
                string why;
                bool can = b.CanApply(BattleAction.SwitchMode(1), out why);
                b.Player.Stamina = b.Cfg.StaminaMax;
                return BkVerdict(!can && why == "stamina", "能切 " + can + "，原因 " + why);
            });
            SkCheck("bk-grip", "枪托换成手枪式握把：单手、3 格；左手拿着东西时握把拆不下来，空着拆得下来", () =>
            {
                Battle b = Cur();
                if (b == null || !DuReady(b)) return "不对：房间没了";
                GameItem gun = GearWindow.ItemIn(1);
                if (gun == null) return "不对：右手格是空的";
                GameItem stock = BkPart(gun, DbStock);
                if (stock != null) GameBridge.DevToGround(stock);
                string fit = RunSession.DevLoadoutFitMod(1, GunParts.PistolGripId);
                GameItem grip = BkPart(gun, GunParts.PistolGripId);
                if (grip == null) return "不对：握把装不上：" + fit;
                bool free = BkPulls(grip);
                GameItem pistol = GnSpawn("handmade_pistol", "bk_pistol");
                if (pistol == null || !DuHold(b, 0, pistol, pistol.name)) return "不对：左手拿不上手枪";
                bool held = BkPulls(grip);
                WeaponSpec w = b.Player.Hands[1].Weapon;
                return BkVerdict(!w.TwoHanded && KickCells.Cap(b.Cfg, w) == 3 && free && !held && b.VolleyHands(),
                    "双手 " + w.TwoHanded + "，能装 " + KickCells.Cap(b.Cfg, w) + " 格；左手空着拆得下 " + free + "，左手拿 " + pistol.name + " 拆得下 " + held + "；能齐射 " + b.VolleyHands());
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "bk-volley", Name = "左手手枪、右手握把双管，齐射选两个人", Pause = 0.5f,
                Look = "两个人各一块牌子：双管那块写颗数、没有命中百分比，手枪那块写命中；右手块格子有浅色；牌子不压人、不出界",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    foreach (HeldItem x in b.Player.Hands) if (x != null) x.ClearRecoil();
                    DuGunsReady(b);
                    DuHostile(b);
                    if (!DuVolleySpot(b)) return false;
                    BattleView.DevReset();
                    if (BattleView.DevSelectHand(1) != 1) return Fail("换不到右手");
                    if (!BattleView.DevPickSkill("volley")) return Fail("底栏没有齐射按钮：" + BattleView.DevSkillMenuRows);
                    BattleView.DevClick(_duT1.Pos.X, _duT1.Pos.Y, false);
                    BattleView.DevClick(_duT2.Pos.X, _duT2.Pos.Y, false);
                    return true;
                },
                Check = () =>
                {
                    string t = Plain(BattleView.DevBadgeText ?? "");
                    return BkVerdict(t.Contains("｜") && t.Contains("%"), "牌子 '" + t.Replace("\n", " / ") + "'");
                }
            });
            BkRows("bk-two", "两只手都拿握把双管：两块都加高，记录往下让；指着左手块，提示行写说明", 0, "72 72", () =>
            {
                Battle b = Cur();
                if (b == null || !DuReady(b)) return false;
                BattleView.DevReset();
                GameItem old = GearWindow.ItemIn(0);
                if (old != null) GameBridge.DevToGround(old);

                GameItem right = GearWindow.ItemIn(1);
                if (right == null) return Fail("右手格是空的");
                GameBridge.DevToGround(right);
                GameItem gun = GnSpawn("double_barrel_shotgun", "bk_double2");
                if (gun == null || !DuHold(b, 0, gun, gun.name)) return false;
                RunSession.DevLoadoutFitMod(0, GunParts.PistolGripId);
                if (!DuHold(b, 1, right, right.name)) return false;
                return true;
            });
            BkPreview("bk-sniper", "裁决狙击枪瞄 5 格外的木人", "4 个小格，这一枪 3 格浅色；命中牌子照旧", OwnGuns.Sniper, null, 5, false, 4, false);


            _steps.Add(new Step
            {
                Slug = "bk-bar-aim", Name = "手枪瞄 2 格外的木人：右手块有后坐力条", Pause = 0.8f,
                Look = "右手块枪名下面写\"后坐力\"、一根条、\"0% → -N%\"，条上只有一段浅色；左手块不加高；字和按钮不压",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !DuReady(b)) return false;
                    GameItem old = GearWindow.ItemIn(0);
                    if (old != null) GameBridge.DevToGround(old);
                    return BkStand("handmade_pistol", null, 2, false);
                },
                Check = () =>
                {
                    string t = BattleView.DevRecoilBar(1), rows = BattleView.DevHandRows;
                    return BkVerdict(t.StartsWith(Loc.T("nightrun.battle.recoil_next", "0%", "-")) && rows.StartsWith("手块高 52 72"), "条 '" + t + "'；" + rows);
                }
            });
            _steps.Add(new Step
            {
                Slug = "bk-bar-fire", Name = "手枪开一枪：条涨起来", Pause = 0.8f, Frames = 16, IntervalMs = 60,
                Look = "右手块的条有一段橙色，数字是 \"-N%\"（还瞄着人时后面带 → 和更大的数）",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || _bkT == null) return Fail("上一步没摆成");
                    _bkEvents = b.Events.Count;
                    return true;
                },
                Act = () =>
                {
                    Battle b = Cur();
                    if (b == null || _bkT == null) return false;
                    BattleView.DevClick(_bkT.Pos.X, _bkT.Pos.Y, false);
                    return b.Events.Count > _bkEvents;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    RecoilPreview r = b.PreviewRecoil(1);
                    string t = BattleView.DevRecoilBar(1);
                    return BkVerdict(r.Now > 0 && t.StartsWith("-" + r.Now + "%"), "条 '" + t + "'，规则下一发扣 " + r.Now);
                }
            });
            BkRows("bk-bar-tip", "指着右手块：提示行写后坐力水桶", 1, "52 72", () => true);

            PeekEnter(EtRoom, "敌人打完会退");
            EtStep("bk-enemy", "拿裸双管的卡特尔士兵亮定点轰击：头上意图末尾有黄色的往后箭头", b =>
            {
                Unit u = EtPut(b, new Pos(9, 3), (id, p) => Enemies.CartelGunman(id, p, b.Cfg, new Rng(1)));
                EtGun(b, u, Db);
                ForceCard(b, u, CardKind.ShotgunBlast);
                return u;
            }, "nightrun.battle.et_shot", "nightrun.battle.enemy_kick");


            string[] ids = { Db, "decker_smg", "stinger_smg" };
            SkCheck("bk-class", "三把新枪的类别、几管、弹匣、能装几格", () =>
            {
                if (!GnReset()) return "不对：清不了场";
                var d = new List<string>();
                bool ok = true;
                foreach (string id in ids)
                {
                    GameItem it = GnSpawn(id);
                    WeaponSpec w = it != null ? GameBridge.GunSpec(it, RunSession.Config) : null;
                    if (w == null) { ok = false; d.Add(id + " 没生成或不认"); continue; }
                    ok &= id == Db ? w.Shotgun && w.Barrels == 2 && w.Magazine == 2 && KickCells.Cap(RunSession.Config, w) == 1 : w.Smg && w.Barrels == 0 && !KickCells.Has(w);
                    d.Add(it.name + "：" + w.Kind + "，" + w.Barrels + " 管，弹匣 " + w.Magazine + "，单发 " + w.Damage + "，双手 " + w.TwoHanded);
                }
                return BkVerdict(ok, string.Join("；", d.ToArray()));
            }, 0.3f);
            foreach (string gunId in ids)
            {
                string id = gunId;
                _steps.Add(new Step
                {
                    Slug = "bk-panel-" + id, Name = "改枪窗口和枪械属性面板：" + id, Pause = 1.2f,
                    Look = "面板标题旁的类别标签写全、不出框（双管写'霰弹枪·双管'）；后坐力控制那行小字写能装几格；字不压、不出界",
                    Stage = () =>
                    {
                        GameItem it = Gn(id);
                        if (it == null || it.contentWindow == null) return Fail(id + " 没有改枪窗口");
                        foreach (GameItem o in _gn.Values) if (o != it && o != null && o.contentWindow != null) o.contentWindow.Hide();
                        it.contentWindow.Show();
                        it.contentWindow.ToFront();
                        GunPanel.DevScanNow();
                        return true;
                    },
                    Check = () =>
                    {
                        GunPanel.DevScanNow();
                        GunPanel.Info info = GunPanel.DevInfo;
                        if (!GunPanel.DevOpen || info == null || GunPanel.DevItem != Gn(id)) return "不对：面板没开在这把枪上";
                        string note = Plain(info.Rows[3].Note ?? "");
                        return BkVerdict(id != Db || note == Plain(Loc.T("nightrun.tip.panel_recoil_cells_barrel_none", 0, 1, 10)), "后坐力小字 '" + note + "'");
                    }
                });
            }
            SkCheck("bk-panel-close", "关掉改枪窗口", () =>
            {
                foreach (GameItem o in _gn.Values) if (o != null && o.contentWindow != null) o.contentWindow.Hide();
                return "对：关了";
            }, 0.3f);
        }
    }
}
#endif
