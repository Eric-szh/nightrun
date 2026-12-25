#if !NR_RELEASE
using System;
using System.Collections.Generic;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{







    internal static partial class DevInspect
    {
        private static GameItem _kbBaton, _kbPart;
        private static GameItem _kmDagger, _kmKnife, _kmMachete, _kmBaton, _kmIngot1, _kmIngot2, _kmNuts, _kmPipe, _kmPipe2;

        private static void AddKnifeModSteps()
        {
            SkCheck("km-board", "摆到目标板（还在店里），店里放匕首、厨刀、砍刀、警棍和几样改装材料", () =>
            {
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                string w;
                _kmDagger = GameBridge.DevStoreGive("combat_knife", out w);
                _kmKnife = GameBridge.DevStoreGive("kitchen_knife", out w);
                _kmMachete = GameBridge.DevStoreGive("combat_machete", out w);
                _kmBaton = GameBridge.DevStoreGive("stun_baton", out w);
                _kmIngot1 = GameBridge.DevStoreGive("metal_ingot", out w);
                _kmIngot2 = GameBridge.DevStoreGive("metal_ingot", out w);
                _kmNuts = GameBridge.DevStoreGive("nuts_metal", out w);
                _kmPipe = GameBridge.DevStoreGive("pipe_weapon", out w);
                _kmPipe2 = GameBridge.DevStoreGive("pipe_weapon", out w);
                bool all = _kmDagger != null && _kmKnife != null && _kmMachete != null && _kmBaton != null && _kmIngot1 != null && _kmIngot2 != null && _kmNuts != null && _kmPipe != null && _kmPipe2 != null;
                return (all && !KnifeSlots.Night ? "对" : "不对") + "：九件都放进了店里 " + all + "；算夜里 " + KnifeSlots.Night + "（预期 False）" + (all ? "" : "；" + w);
            });

            SkCheck("km-price", "看板 1170：别的模组的刀按物品价值读价（原版只写 unitValue，底价那一栏是 0）", () =>
            {

                GameItem it = ModHelper.SpawnItem("metal_ingot");
                if (it == null) return "不对：造不出金属锭";
                it.unitValue = 185;
                MeleeInput m = GameBridge.MeleeInputOf(it);
                long based = it.unitBaseValue;
                it.Destroy();
                return (m.Price == 185 ? "对" : "不对") + "：别的模组的刀读到的价 " + m.Price + "（应是 185；底价那一栏 " + based + "）";
            });

            SkCheck("km-slots", "改装槽几个：匕首 2、厨刀 1、砍刀 4（建了品相极佳那一档的数，多的藏起来），警棍另开改装槽", () =>
            {
                int sd, sk, sm, sb;
                int bd = KnifeSlots.DevSlotCount(_kmDagger, out sd), bk = KnifeSlots.DevSlotCount(_kmKnife, out sk), bm = KnifeSlots.DevSlotCount(_kmMachete, out sm), bb = KnifeSlots.DevSlotCount(_kmBaton, out sb);
                bool ok = sd == 2 && sk == 1 && sm == 4 && bd == 3 && bk == 3 && bm == 5 && bb == 2 && sb >= 1 && _kmBaton.contentWindow != null;
                return (ok ? "对" : "不对") + "：匕首 露 " + sd + "/建 " + bd + "，厨刀 " + sk + "/" + bk + "，砍刀 " + sm + "/" + bm + "，警棍露 " + sb + "/建 " + bb + "（有窗口 " + (_kmBaton.contentWindow != null) + "）";
            });

            SkCheck("km-tip", "十四种改装材料各自的提示框（缩起来时）都有\"装在改装槽里\"一段和装上去的数，每行不超过 22 个字", () =>
            {
                string head = Loc.T("nightrun.tip.knifemod_head"), bad = "", shot = "";
                foreach (MeleeModDef m in MeleeMods.All)
                {
                    string w;
                    GameItem it = GameBridge.DevStoreGive(m.ItemId, out w);
                    if (it == null) { bad += " " + m.ItemId + " 放不进店里：" + w; continue; }
                    string text = GameBridge.DevTooltipText(it, true);
                    int at = text.IndexOf(head, StringComparison.Ordinal);
                    if (at < 0) { bad += " " + m.ItemId + " 没有这一段"; continue; }
                    string part = text.Substring(at), p = TipProblem(part);
                    if (p != null) bad += " " + m.ItemId + p;
                    shot += " | " + m.ItemId + "：" + part.Replace("\r", "").Replace("\n", " / ");
                    it.Destroy();
                }
                return (bad.Length == 0 ? "对" : "不对") + "：" + bad + shot;
            });

            SkCheck("km-fit","匕首：第 1 槽放金属锭收下，第 2 槽再放一块金属锭不收、放金属螺丝收下；厨刀不收铅管；砍刀收铅管、露着的槽 4 → 3", () =>
            {
                bool a = Put(_kmDagger, 0, _kmIngot1);

                GameItem rest = Outside(_kmDagger, _kmIngot1) ?? Outside(_kmDagger, _kmIngot2);
                _kmIngot2 = rest;
                bool b2 = Put(_kmDagger, 1, rest), c = Put(_kmDagger, 1, _kmNuts);
                bool d = Put(_kmKnife, 0, _kmPipe), e = Put(_kmMachete, 0, _kmPipe2);
                int shown;
                KnifeSlots.DevSlotCount(_kmMachete, out shown);
                MeleeMod mods = KnifeSlots.ModsOf(_kmDagger);
                WeaponSpec got = GameBridge.MeleeWeapon(_kmDagger, RunSession.Config);
                WeaponSpec want = Weapons.Melee(new MeleeInput { Id = "combat_knife", Mods = MeleeMod.Ingot | MeleeMod.Serrate }, RunSession.Config);
                bool same = got != null && got.Damage == want.Damage && got.Dodge == want.Dodge && got.BleedPct == want.BleedPct && got.Mods == want.Mods;

                string takes = Loc.T("nightrun.tip.melee_mod_takes", MeleeMods.Of(MeleeMod.LongHaft).Slots);
                bool told = GameBridge.DevTooltipText(_kmMachete, false).Contains(takes);
                bool ok = a && !b2 && c && !d && e && shown == 3 && mods == (MeleeMod.Ingot | MeleeMod.Serrate) && same && told;
                return (ok ? "对" : "不对") + "：砍刀提示框写了占槽 " + told + "；金属锭 " + a + "、第二块金属锭 " + b2 + "（预期 False）、金属螺丝 " + c + "；厨刀收铅管 " + d + "（预期 False）；砍刀收铅管 " + e + "、露着 " + shown + " 个"
                    + "；匕首装着 " + MeleeMods.Names(mods) + "；读出来伤害 " + (got != null ? got.Damage : -1) + "（表 " + want.Damage + "）闪避 " + (got != null ? got.Dodge : -1) + "（" + want.Dodge + "）流血 " + (got != null ? got.BleedPct : -1) + "（" + want.BleedPct + "）";
            });

            _steps.Add(new Step
            {
                Slug = "km-haft-window", Name = "砍刀的改装窗口：装着铅管那一格的名牌写占几个槽", Pause = 1f, NoOverlay = true,
                Look = "窗口里三格：装铅管那一格的名牌写\"占 2 个槽位\"，另两格空着、名牌是\"改装槽位2\"\"改装槽位3\"；字不出框、不叠",
                Stage = () => { _kmMachete.contentWindow.Show(); KnifeSlots.Tick(); return true; },
                Check = () => "对"
            });
            _steps.Add(new Step
            {
                Slug = "km-haft-tip", Name = "装着加长柄的砍刀的提示框", Pause = 1f,
                Look = "\"改装（铅管）：…\"那一行末尾写\"[两槽]\"；字不出框",
                Stage = () => { _kmMachete.contentWindow.Hide(); bool ok; string s = DevTip(_kmMachete, out ok); return ok || Fail(s); },
                Check = () => { DevTip(_kmMachete, out bool ok); return ok ? "对" : "不对：提示框摆不出来"; }
            });

            SkCheck("km-order", "看板 805：砍刀先装铅管、后装铅管、铅管放第 4 格、装完拆下，每一步露着的空槽数 = 4 - 占掉的槽数，空槽都放得进东西，装着的不丢", () =>
            {
                string bad = "";

                _kmMachete.Destroy();
                _kmBaton.Destroy();

                bad += KmOrder("先铅管", "0:pipe_weapon", "1:metal_ingot", "2:nuts_metal", "-0");
                bad += KmOrder("别的在第 3、4 格、后装铅管", "2:metal_ingot", "3:nuts_metal", "0:pipe_weapon", "-0");
                bad += KmOrder("别的在前两格、后装铅管", "0:metal_ingot", "1:nuts_metal", "3:pipe_weapon", "-3");
                bad += KmOrder("铅管放第 4 格", "3:pipe_weapon", "0:metal_ingot", "1:nuts_metal", "-3");
                bad += KmOrder("别的在第 4 格、铅管在第 1 格", "3:metal_ingot", "0:pipe_weapon", "1:nuts_metal", "-0");
                return (bad.Length == 0 ? "对" : "不对") + "：" + bad;
            });

            _steps.Add(new Step
            {
                Slug = "km-order-window", Name = "砍刀第 3、4 格先装了东西、再装铅管：一共三格", Pause = 1f, NoOverlay = true,
                Look = "窗口里正好三格、没有空格：铅管那一格名牌写\"占 2 个槽位\"，另两格装着金属锭和金属螺丝、名牌是\"改装槽位2\"\"改装槽位3\"；没有跳号、没有空档",
                Stage = () =>
                {
                    string w;
                    GameItem k = GameBridge.DevStoreGive("combat_machete", out w);
                    if (k == null) return Fail("放不进砍刀：" + w);
                    int shown;
                    KnifeSlots.DevSlotCount(k, out shown);
                    Put(k, 2, GameBridge.DevStoreGive("metal_ingot", out w));
                    Put(k, 3, GameBridge.DevStoreGive("nuts_metal", out w));
                    Put(k, 0, GameBridge.DevStoreGive("pipe_weapon", out w));
                    bool tipOk;
                    DevTip(null, out tipOk);
                    _kmOrderShot = k;
                    k.contentWindow.Show();
                    KnifeSlots.Tick();
                    return true;
                },
                Check = () => "对"
            });

            SkCheck("km-baton", "看板 1056：警棍电池槽装电池；改装槽收电子元件和电击枪，里面有电池的电击枪不收；匕首不收电子元件", () =>
            {
                string w;
                _kmOrderShot.contentWindow.Hide();
                _kmOrderShot.Destroy();
                _kbBaton = GameBridge.DevStoreGive("stun_baton", out w);

                GameSlotInventory bs = null, ts = null;
                if (_kbBaton != null) ShockSlots.DevCellSlots.TryGetValue(_kbBaton, out bs);
                GameItem c1 = GameBridge.DevStoreGive("energy_credit", out w);
                if (bs != null && c1 != null) bs.TryAcceptAll(c1);
                GameItem tazer = GameBridge.DevStoreGive("tazer", out w);
                if (tazer != null) ShockSlots.DevCellSlots.TryGetValue(tazer, out ts);
                GameItem c2 = GameBridge.DevStoreGive("energy_credit", out w);
                if (ts != null && c2 != null) ts.TryAcceptAll(c2);
                GameItem part = GameBridge.DevStoreGive("common_electronic", out w);
                if (_kbBaton == null || part == null || tazer == null || c1 == null || c2 == null || bs == null || ts == null)
                    return "不对：东西没备齐 警棍 " + (_kbBaton != null) + " 电击枪 " + (tazer != null) + " 电子元件 " + (part != null) + " 电池 " + (c1 != null) + "/" + (c2 != null) + " 警棍电池槽 " + (bs != null) + " 电击枪电池槽 " + (ts != null) + " " + w;
                bool knife = Put(_kmKnife, 0, part);
                GameItem cell = GameBridge.CellIn(_kbBaton);
                bool withCell = Put(_kbBaton, 0, tazer);
                GameItem inner = GameBridge.CellIn(tazer);
                bool took = inner != null && ts.mayInventoryRemoveItemFunc == null;
                if (inner != null) ModHelper.MoveItemToInventory(inner);
                bool a = Put(_kbBaton, 0, tazer);
                GameSlotInventory s1 = KnifeSlots.DevSlot(_kbBaton, 1);
                int shown;
                KnifeSlots.DevSlotCount(_kbBaton, out shown);
                bool b2 = shown == 2 && Put(_kbBaton, 1, part);
                bool noCellInTazer = !ts.mayInventoryAddItemFunc(inner, ts);
                MeleeMod mods = KnifeSlots.ModsOf(_kbBaton);
                _kbPart = part;

                if (shown < 2)
                {
                    ModHelper.MoveItemToInventory(tazer);
                    Put(_kbBaton, 0, part);
                }
                bool ok = !knife && cell != null && !withCell && a && (shown < 2 || b2) && noCellInTazer && (mods & MeleeMod.ArcShock) != 0;
                return (ok ? "对" : "不对") + "：匕首类收电子元件 " + knife + "（预期 False）；电池进了警棍 " + (cell != null) + "；带电池的电击枪收下 " + withCell + "（预期 False）；取出电池后收下 " + a
                    + "；改装槽露 " + shown + "、第 2 格收电子元件 " + b2 + "；装着的电击枪不收电池 " + noCellInTazer + "；装着 " + MeleeMods.Names(mods);
            });

            _steps.Add(new Step
            {
                Slug = "km-baton-window", Name = "眩晕警棍的窗口：电池槽在前，后面是改装槽", Pause = 1f, NoOverlay = true,
                Look = "一个窗口里左边第一格是电池（插着能量电池），后面是改装槽（装着电击枪）；名牌字不出框、不叠",
                Stage = () => { _kbBaton.contentWindow.Show(); KnifeSlots.Tick(); return true; },
                Check = () => "对"
            });

            SkCheck("km-baton-night", "看板 1056：到了地点，警棍窗口不收起；电池能取能换，改装取不出也放不进", () =>
            {
                if (!RunSession.DevStage("route", 0)) return "不对：摆不出路线图";
                _kbBaton.contentWindow.Show();
                KnifeSlots.Tick();
                bool open = _kbBaton.contentWindow.IsVisible();
                GameSlotInventory bs = ShockSlots.DevCellSlots[_kbBaton], m0 = KnifeSlots.DevSlot(_kbBaton, 0);
                GameItem cell = GameBridge.CellIn(_kbBaton);
                bool cellOut = cell != null && (bs.mayInventoryRemoveItemFunc == null || bs.mayInventoryRemoveItemFunc(cell, bs));
                bool locked = m0.childItem != null && m0.mayInventoryRemoveItemFunc != null && !m0.mayInventoryRemoveItemFunc(m0.childItem, m0);
                bool ok = open && cellOut && locked;
                _kbBaton.contentWindow.Hide();
                return (ok ? "对" : "不对") + "：窗口开着 " + open + "；电池能取 " + cellOut + "；改装取不出 " + locked;
            });

            SkCheck("km-baton-fight", "看板 1056：店里装好电池和改装的警棍拿在右手进房间：电击 5/5、带着大功率电击", () =>
            {
                string w;
                _kbBaton.contentWindow.Hide();
                if (!GearWindow.DevPut(1, _kbBaton, out w)) return "不对：警棍拿不到右手 " + w;
                if (!RunSession.DevJump(FindLayout("range-half"), false)) return "不对：进不了房间";
                _kbBaton.contentWindow.Hide();
                return RunSession.DevZapHandLine(1);
            }, 1.5f);

            SkCheck("km-baton-fight2", "看板 1056：房间里右手警棍读到的电和改装", () =>
            {
                string line = RunSession.DevZapHandLine(1);
                return (line.StartsWith("对") ? "" : "不对：") + line;
            });

            SkCheck("km-baton-harmline", "看板 1056：警棍切到伤害档，手部那一行写钝器、不写电击；切回击晕照旧", () =>
            {
                HandOption o = RunSession.DevHandOption(1);
                if (o == null || o.Held == null || o.Held.Weapon == null) return "不对：右手没有警棍";
                WeaponSpec w = o.Held.Weapon;
                FireMode was = w.Mode;
                w.Mode = FireMode.Harm;
                string harm = RunSession.DevHandLine(1);
                w.Mode = FireMode.Stun;
                string stun = RunSession.DevHandLine(1);
                w.Mode = was;
                bool ok = harm == Loc.T("nightrun.tip.hand_blunt", w.Damage) && stun == Loc.T("nightrun.tip.hand_shock", w.Damage);
                return (ok ? "对" : "不对") + "：伤害档 " + harm + "；击晕档 " + stun;
            });

            _steps.Add(new Step
            {
                Slug = "km-baton-battle", Name = "战斗画面：装了两种改装的警棍在右手", Pause = 1.5f,
                Look = "右下角技能那一排有闪电按钮；右手手块写电击 5/5",
                Stage = () => true,
                Check = () => "对"
            });

            SkCheck("km-night","出门到了地点（夜里）：打开匕首的改装窗口被收起；槽里的金属锭拿不出来，厨刀放不进东西", () =>
            {
                if (!RunSession.DevStage("route", 0)) return "不对：摆不出路线图";
                if (!KnifeSlots.Night) return "不对：到了地点还不算夜里";
                _kmDagger.contentWindow.Show();
                KnifeSlots.Tick();
                bool hidden = !_kmDagger.contentWindow.IsVisible();
                GameSlotInventory s0 = KnifeSlots.DevSlot(_kmDagger, 0);
                bool keep = s0 != null && s0.mayInventoryRemoveItemFunc != null && s0.childItem != null && !s0.mayInventoryRemoveItemFunc(s0.childItem, s0);
                GameSlotInventory k0 = KnifeSlots.DevSlot(_kmKnife, 0);
                bool refuse = k0 != null && !k0.mayInventoryAddItemFunc(_kmIngot2, k0);
                bool ok = hidden && keep && refuse;
                return (ok ? "对" : "不对") + "：窗口收起 " + hidden + "；金属锭拿不出来 " + keep + "；厨刀不收东西 " + refuse;
            });
        }

        private static string _kxId;
        private static GameItem _kxKnife;






        private static void AddKnifeForeignSteps(bool setup)
        {
            KeepAfterLeave = true;
            SsAct("kx-skip", "目标板点'今晚不外出'回店", () => RunSession.DevSkipTonight() || Fail("目标板没开着"), 1.5f);
            SsAct("kx-skip-confirm", "原版确认框开着就点'离开'", () =>
            {
                if (ConfirmOpen()) GenericConfirmationUIManager.Instance.ConfirmButtonPressed();
                return true;
            }, 4f);
            if (setup)
            {
                SsCheck("kx-start", "忘掉认过的刀，让店里分帧认从头认一遍", (j, s) =>
                {
                    KnifeSlots.DevClearForeign();
                    GameBridge.DevRestartBackgroundScan();
                    s.Add(GameBridge.DevScanState);
                });
                for (int i = 1; i <= 6; i++)
                    SsAct("kx-wait" + i, "等店里认完（第 " + i + " 个 15 秒）", () => true, 15f);
                SsCheck("kx-found", "认出了领地与革命的刀，店里放一把、有改装窗口，装一块金属锭，存档", (j, s) =>
                {
                    List<string> ids = KnifeSlots.DevForeignIds();
                    ids.Sort(StringComparer.Ordinal);
                    s.Add("认出 " + ids.Count + " 把：" + string.Join("、", ids.ToArray()));
                    _kxId = ids.Find(x => x.StartsWith("yexiaoyang.", StringComparison.Ordinal));
                    j.Want(GameBridge.DevBackgroundDone, "认完了", GameBridge.DevScanState);
                    j.Want(_kxId != null, "名单里有领地与革命的刀", "一把也没有");
                    if (_kxId == null) return;
                    string w;
                    _kxKnife = GameBridge.DevStoreGive(_kxId, out w);
                    j.Want(_kxKnife != null, "店里放得下", w);
                    if (_kxKnife == null) return;
                    KnifeSlots.OnShutterOpened();
                    int shown;
                    int built = KnifeSlots.DevSlotCount(_kxKnife, out shown);
                    bool put = Put(_kxKnife, 0, GameBridge.DevStoreGive("metal_ingot", out w));
                    WeaponSpec spec = GameBridge.MeleeWeapon(_kxKnife, RunSession.Config);
                    s.Add(_kxId + "：建 " + built + " 格、露 " + shown + "，金属锭装进去 " + put + "，读出来装着 " + (spec != null ? MeleeMods.Names(spec.Mods) : "读不出"));
                    j.Want(built > 0 && shown > 0 && put && spec != null && spec.Mods == MeleeMod.Ingot, "有改装槽、装得进、读得出", "不对");
                    bool ok;
                    string saved = GameCmds.SaveGame(() => "", x => ProbeLog.Line("[刀改装槽测试] 存档 " + x), out ok);
                    j.Want(ok, "存上了", saved);
                });
            }
            else
            {
                SsCheck("kx-reload", "读档后那把刀还有改装槽、金属锭还在", (j, s) =>
                {
                    int knives = 0, kept = 0;
                    foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                    {
                        if (it == null || !KnifeSlots.DevForeignIds().Contains(it.identifier) || !KnifeSlots.IsKnife(it)) continue;
                        knives++;
                        if (KnifeSlots.ModsOf(it) == MeleeMod.Ingot) { kept++; _kxKnife = it; }
                    }
                    s.Add("店里带改装槽的别的 mod 的刀 " + knives + " 把，其中装着金属锭的 " + kept);
                    j.Want(kept >= 1, "读档后改装还在", "没有");
                });
                _steps.Add(new Step
                {
                    Slug = "kx-window", Name = "别的 mod 的刀的改装窗口", Pause = 1f, NoOverlay = true,
                    Look = "改装窗口样子和原版刀的一样，第 1 格里是金属锭；窗口不压住字、不出屏",
                    Stage = () => { if (_kxKnife == null) return Fail("没有刀"); _kxKnife.contentWindow.Show(); KnifeSlots.Tick(); return true; },
                    Check = () => "对"
                });
            }
            SsAct("kx-end", "收尾", () => { KeepAfterLeave = false; return true; }, 0.5f);
        }


        private static GameItem _kmOrderShot;


        private static string KmOrder(string name, params string[] ops)
        {
            string w;
            GameItem k = GameBridge.DevStoreGive("combat_machete", out w);
            GameItem probe = GameBridge.DevStoreGive("grip_gel", out w);
            if (k == null || probe == null) return " [" + name + "] 放不进店里：" + w;

            int shown;
            KnifeSlots.DevSlotCount(k, out shown);
            if (shown != 4) return " [" + name + "] 新砍刀露着 " + shown + " 格（预期 4）";
            var drop = new List<GameItem> { k, probe };
            string result = KmRun(name, k, probe, drop, ops);
            foreach (GameItem it in drop) if (it != null && it.parentInventory != null) it.Destroy();
            return result;
        }

        private static string KmRun(string name, GameItem k, GameItem probe, List<GameItem> drop, string[] ops)
        {
            string w;
            var expect = new Dictionary<int, string>();
            foreach (string op in ops)
            {
                if (op[0] == '-')
                {
                    int at = int.Parse(op.Substring(1));
                    GameItem taken = KnifeSlots.DevSlot(k, at).childItem;
                    if (taken == null) return " [" + name + " " + op + "] 那一格是空的";
                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, taken, -1);
                    if (KnifeSlots.DevSlot(k, at).childItem != null) return " [" + name + " " + op + "] 拿不出来";
                    drop.Add(taken);
                    expect.Remove(at);
                }
                else
                {
                    string[] p = op.Split(':');
                    int at = int.Parse(p[0]);
                    if (!KnifeSlots.DevShown(k, at)) return " [" + name + " " + op + "] 那一格藏着";
                    if (!Put(k, at, GameBridge.DevStoreGive(p[1], out w))) return " [" + name + " " + op + "] 装不进";
                    expect[at] = p[1];
                }
                int used = MeleeMods.SlotsUsed(KnifeSlots.ModsOf(k)), empty = 0, refuse = 0, lost = 0;
                for (int i = 0; i < 5; i++)
                {
                    GameSlotInventory s = KnifeSlots.DevSlot(k, i);
                    string id;
                    if (expect.TryGetValue(i, out id))
                    {
                        if (s.childItem == null || s.childItem.identifier != id || !KnifeSlots.DevShown(k, i)) lost++;
                    }
                    else if (KnifeSlots.DevShown(k, i))
                    {
                        empty++;
                        if (!s.mayInventoryAddItemFunc(probe, s)) refuse++;
                    }
                }
                if (empty != 4 - used || refuse != 0 || lost != 0)
                    return " [" + name + " " + op + "] 占 " + used + " 槽，露着空格 " + empty + "（预期 " + (4 - used) + "），放不进的空格 " + refuse + "，丢了或藏了的 " + lost;
            }
            return "";
        }


        private static bool Put(GameItem knife, int i, GameItem it)
        {
            GameSlotInventory s = KnifeSlots.DevSlot(knife, i);
            if (s == null || it == null || s.childItem != null) return false;
            string id = it.identifier;
            s.TryAcceptAll(it);
            return s.childItem != null && s.childItem.identifier == id;
        }


        private static GameItem Outside(GameItem knife, GameItem it)
        {
            if (it == null || it.parentInventory == null) return null;
            return it.parentInventory.GetParentItem() == knife ? null : it;
        }
    }
}
#endif
