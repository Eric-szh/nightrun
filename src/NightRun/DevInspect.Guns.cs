#if !NR_RELEASE

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{













    internal static partial class DevInspect
    {
        private static readonly Dictionary<string, GameItem> _gn = new Dictionary<string, GameItem>();
        private static GameItem _gnCab, _gnCabGun, _gnOldCell, _gnSpareExt;
        private static GameInventory _gnCabInv, _gnSpareInv;
        private static int _gnCabX, _gnCabY, _gnEnergyBefore = -1;
        private static int _gnBefore, _gnAfterShot, _gnAmmoBefore;
        private const string CellEnergy = "power_source_item_energy";

        private static void GnLine(string s)
        {
            ProbeLog.Line("[枪械兼容] " + s);
            if (_index != null) _index.AppendLine("    · " + s);
        }

        private static void GnTipOff() { if (_prTipKeep) F21TipOff(); }


        private static bool GnReset()
        {
            GnTipOff();
            RunSession.DevAbandonRoom();
            _roomOk = false;
            _room = "";
            string a = RunSession.DevLoadoutClearBody();
            string g = RunSession.DevLoadoutClearGround();
            if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
            GnLine("清空：" + a + "；" + g);
            _gn.Clear();
            return true;
        }


        private static GameItem GnSpawn(string id, string key = null)
        {
            GameItem it = GameBridge.DevSpawnFound(id);
            string where = "地面";
            if (it == null)
            {
                it = ModHelper.SpawnItem(id);
                if (it == null) { GnLine(id + " 生成失败（那个 mod 没启用？）"); return null; }
                if (!GameBridge.DevIntoPack(it)) { GnLine(id + " 地面、背包都放不下"); it.Destroy(); return null; }
                where = "背包";
            }
            _gn[key ?? id] = it;
            GnLine("放了 " + id + "（" + it.name + "）在" + where);
            return it;
        }

        private static GameItem Gn(string key) { GameItem it; return _gn.TryGetValue(key, out it) ? it : null; }


        private static void GnUnequip()
        {
            for (int s = 0; s < GearWindow.FirstUtilitySlot + Abilities.UtilitySlots; s++)
            {
                GameItem it = GearWindow.ItemIn(s);
                if (it != null) GameBridge.DevToGround(it);
            }
        }


        private static void GnReread(string why, params string[] keys)
        {
            GnUnequip();
            RunSession.DevReloadCarried();
            GnLine("重读带着的（" + why + "）");
            foreach (string k in keys) GnLine(GnDescribe(k));
            Rules.Loadout st = RunSession.DevStateNow;
            if (st != null)
            {
                var sb = new System.Text.StringBuilder();
                foreach (KeyValuePair<int, int> kv in st.Ammo) sb.Append(" " + GameBridge.AmmoLabel(kv.Key) + " " + kv.Value + " 发");
                GnLine("备弹：" + (sb.Length > 0 ? sb.ToString() : " 没有") + "；备用电池 " + (st.Cells == null ? "（没带能量枪，不建）" : st.Cells.Count + " 块：" + string.Join("、", st.Cells.ConvertAll(c => GameBridge.CellName(c.Type) + " " + c.Shots + "/" + c.Cap).ToArray())));
            }
        }

        private static string GnDescribe(string key)
        {
            GameItem it = Gn(key);
            if (it == null) return key + "：没生成";
            Carried c = RunSession.DevCarriedNow;
            int opt = c != null ? c.OptionOf(it) : -1;
            string tip = GameBridge.DevTooltipText(it);
            if (opt < 0) return key + "（" + it.name + "）：没登记成能拿的；提示框夜行段：" + Flat(tip);
            HeldItem held = c.Options[opt].Held;
            WeaponSpec w = held.Weapon;
            return key + "（" + it.name + "）：能拿的 #" + opt + " 口径 " + w.Caliber + (w.CaliberUnadapted ? "（未适配）" : "") + " 伤害 " + w.Damage + " 枪声 " + w.Noise
                + " 最远 " + w.RangeMax + " 每格掉 " + w.FalloffPerCell + " 命中 " + w.HitPct + " 一次 " + w.ShotsPerAction + " 发 弹匣 " + w.Magazine
                + (w.Smg ? (w.TwoHanded ? " 冲锋枪" : " 单手冲锋枪") : "") + (w.Shotgun ? " 霰弹枪" : "") + (w.Long ? " 大枪" : "") + (TwoHands.Of(held) ? " 两只手" : "")
                + (w.Cell ? " 吃电池：弹匣 " + held.Loaded + "/" + held.Cap + " " + GameBridge.CellName(held.Cap > 0 ? held.CellType : -1) : "")
                + "；提示框夜行段：" + Flat(tip);
        }


        private static int GpJamZero()
        {
            RulesConfig c = RunSession.Config;
            return GunGrowth.Written(c, c.GunJamReliabilityZero, c.Class(GunPanel.DevInfo.Gun.Kind).RelTier);
        }


        private static bool GnTip(string key)
        {
            GnTipOff();
            GameItem it = Gn(key);
            if (it == null) return Fail(key + " 没生成");
            string why;
            if (!RunSession.DevHoldGunId(it.identifier, it.name, out why)) return Fail("拿不到右手：" + why);
            if (GearWindow.ItemIn(1) != it) return Fail("装备窗口右手格里不是它：" + RunSession.DevHoldNote);
            return GnTipShow(it);
        }


        private static bool GnTipShow(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null) return Fail("不是 GameItemElement");
            if (OverlayHandler.current == null) return Fail("OverlayHandler.current 为空");
            ItemTooltipHandler h = ItemTooltipHandler.current;
            if (h != null) h.Disable();
            RichText rt = el.GetTooltip();
            if (rt == null) return Fail("GetTooltip 返回空");
            UnityEngine.Vector2 at = ScreenCenter(el.rectTransform);
            UnityEngine.Vector2 tr = h != null ? h.tooltipTranslation : new UnityEngine.Vector2(32f, 0f);
            OverlayHandler.current.ShowTooltip(at, tr, rt, 60);
            _prTipItem = it;
            _prTipKeep = true;
            _prTipHidden = 0;
            _gnTipAt = at; _gnTipTr = tr; _gnTipEl = el;


            if (StoreUIManager.Instance != null) StoreUIManager.Instance.hoveringStoreUI = true;
            F21Keep(_token, at, tr, el);
            _note = it.name;
            return true;
        }



        private static UnityEngine.Vector2 _gnTipAt, _gnTipTr;
        private static GameItemElement _gnTipEl;

        private static string GnTipCheck(string must, string mustNot)
        {
            if (_prTipItem == null) return "不对：没有物品";
            string t = GameBridge.DevTooltipText(_prTipItem);
            PixelWindow w = OverlayHandler.current != null ? OverlayHandler.current.GetTooltipWindow() : null;
            bool shown = w != null && w.IsVisible();
            if (!shown && _gnTipEl != null && OverlayHandler.current != null)
            {
                ProbeLog.Try("枪械兼容：核对前再弹提示框", () => OverlayHandler.current.ShowTooltip(_gnTipAt, _gnTipTr, _gnTipEl.GetTooltip(), 60));
                w = OverlayHandler.current.GetTooltipWindow();
                shown = w != null && w.IsVisible();
                ProbeLog.Line("[枪械兼容] 核对时提示框已被收起，再弹一次后 IsVisible=" + shown);
            }
            bool ok = shown && t.Contains(Loc.T("nightrun.tip.gun_head")) && (must == null || t.Contains(must)) && (mustNot == null || !t.Contains(mustNot));
            return (ok ? "对" : "不对") + "：提示框" + (shown ? "开着" : "没开") + "；" + GnDescribe(KeyOf(_prTipItem));
        }

        private static string KeyOf(GameItem it)
        {
            foreach (KeyValuePair<string, GameItem> kv in _gn) if (kv.Value == it) return kv.Key;
            return it != null ? it.identifier : "?";
        }

        private static Step GnTipStep(string slug, string key, string look, string must = null, string mustNot = null)
        {
            return new Step
            {
                Slug = slug, Name = "提示框：" + key, Look = look,
                Stage = () => GnTip(key),
                Check = () => GnTipCheck(must, mustNot)
            };
        }


        private static Unit GnAim(Battle b, int hand)
        {
            string last = "";
            foreach (Unit u in Others(b))
                for (int d = 2; d <= 4; d++)
                    for (int dy = -d; dy <= d; dy++)
                        for (int dx = -d; dx <= d; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;
                            Pos p = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                            if (p != b.Player.Pos && !Free(b, p)) continue;
                            Pos was = b.Player.Pos;
                            b.Player.Pos = p;
                            string why;
                            if (b.CanApply(BattleAction.Shoot(hand, u.Id), out why)) { BattleView.DevRedraw(); return u; }
                            last = why;
                            b.Player.Pos = was;
                        }
            Fail("找不到能开枪打到的人：" + last);
            return null;
        }

        private static int GnAmmoOf(Dictionary<int, int> ammo, int cal)
        {
            int n = 0;
            if (ammo != null) foreach (KeyValuePair<int, int> kv in ammo) if (AmmoKeys.Caliber(kv.Key) == cal) n += kv.Value;
            return n;
        }


        private static HeldItem GnHoldInBattle(Battle b, string key)
        {
            GameItem it = Gn(key);
            if (it == null) { Fail(key + " 没生成"); return null; }
            string why;
            if (!RunSession.DevHoldGunId(it.identifier, it.name, out why)) { Fail("拿不到右手：" + why); return null; }
            HeldItem h = b.Player.Hands[1];
            if (h == null || h.Weapon == null || !h.Weapon.IsGun) { Fail("规则里右手不是枪"); return null; }
            NoJam(h);
            b.Player.AP = b.Cfg.ActionPoints;
            _note = it.name;
            return h;
        }


        private static Step GnFireStep(string slug, string key)
        {
            return new Step
            {
                Slug = slug, Name = "靶场：右手 " + key + "，开一枪，再点换弹",
                Look = "右手格子是这把枪，第二行'弹匣 N/N'是满的；战斗记录最后有开枪那几行和换弹一行；没有红字报错",
                LogTail = 5,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, key);
                    if (h == null) return false;
                    if (h.Loaded < h.Weapon.Magazine) h.Loaded = h.Weapon.Magazine;
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    _gnBefore = h.Loaded;
                    _gnAmmoBefore = GnAmmoOf(b.Player.Ammo, h.Weapon.Caliber);
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    _gnAfterShot = b.Player.Hands[1] != null ? b.Player.Hands[1].Loaded : -1;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    int now = GnAmmoOf(b.Player.Ammo, h.Weapon.Caliber);
                    int fill = h.Weapon.Magazine - _gnAfterShot;
                    bool ok = _gnAfterShot < _gnBefore && h.Loaded == h.Weapon.Magazine && now == _gnAmmoBefore - fill;
                    return (ok ? "对" : "不对") + "：弹匣 " + _gnBefore + " → 开枪后 " + _gnAfterShot + " → 换弹后 " + h.Loaded + "/" + h.Weapon.Magazine
                        + "；口径 " + h.Weapon.Caliber + " 的备弹 " + _gnAmmoBefore + " → " + now + "（预期少 " + fill + " 发）；手格 '" + BattleView.DevHandText(1) + "'，字号 " + BattleView.DevHandFontSize(1);
                }
            };
        }


        private static string GnAmmoNames()
        {
            RulesConfig cfg = RunSession.Config;
            GameBridge.EnsureForeignGuns(cfg, true);
            var bad = new List<string>();
            var cals = new HashSet<int>();
            int guns = 0, none = 0;
            string head = Loc.T("nightrun.tip.gun_ammo", "");
            foreach (WeaponSpec w in GunPool.BareGuns)
            {
                GameItem g = DirectoryMaster.Create<GameItem>(w.Id);
                if (g == null) continue;
                try
                {
                    guns++;
                    int cal = GameBridge.CaliberOf(g);
                    cals.Add(cal);
                    string tip = GameBridge.DevTooltipText(g, true);
                    string line = tip.Split('\n').FirstOrDefault(l => l.Contains(head) || l.Contains(Loc.T("nightrun.tip.gun_ammo_none"))) ?? "";
                    ProbeLog.Line("[弹药] " + w.Id + "|" + g.name + "|口径 " + cal + "|" + line.Trim());
                    if (line.Length == 0) bad.Add(w.Id + " 没有弹药那一行");
                    else if (line.Contains(Loc.T("nightrun.tip.gun_ammo_none"))) none++;
                }
                finally { g.Destroy(); }
            }

            int ammo = 0;
            foreach (int cal in cals)
                foreach (string id in GameBridge.DevAmmoIdsOf(cal))
                {
                    GameItem a = DirectoryMaster.Create<GameItem>(id);
                    if (a == null) { bad.Add("子弹 " + id + " 造不出"); continue; }
                    int key;
                    ammo++;
                    if (!GameBridge.AmmoKeyOf(a, out key) || AmmoKeys.Caliber(key) != cal) bad.Add("子弹 " + id + " 不是口径 " + cal + " 的备弹");
                    ProbeLog.Line("[弹药] 口径 " + cal + " 的子弹 " + id + "|" + a.name);
                    a.Destroy();
                }
            return (bad.Count == 0 && guns > 0 ? "对" : "不对") + "：别人的枪 " + guns + " 把、口径 " + cals.Count + " 种、子弹 " + ammo + " 件，没有同口径弹药的 " + none + " 把"
                + (bad.Count > 0 ? "；" + string.Join("；", bad.ToArray()) : "");
        }


        private static void AddAmmoNameSteps()
        {
            SkCheck("ammo-names", "别人 mod 的每把枪：提示框的弹药名和枪同口径", GnAmmoNames);
            _steps.Add(new Step
            {
                Slug = "ammo-guns", Name = "放下四把预览版的枪", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    foreach (string id in new[] { "gse_w001", "gse_w012", "gse_w069" }) GnSpawn(id);
                    GnReread("预览版四把", "gse_w001", "gse_w012", "gse_w069");
                    return true;
                }
            });
            SkCheck("ammo-carried", "提示框写的那几种子弹放在身上，出门读装备记成同口径备弹", () =>
            {
                foreach (string id in new[] { "gse_ammo_762", "gse_ammo_556", "gse_ammo_40", "gse_ammo_50" }) GnSpawn(id);
                GnReread("带上四种子弹", "gse_w001", "gse_w012", "gse_w069");
                Rules.Loadout st = RunSession.DevStateNow;
                if (st == null) return "不对：读不到带着什么";
                var parts = new List<string>();
                bool ok = true;
                foreach (int cal in new[] { 762, 556, 40, 50 })
                {
                    int n = GnAmmoOf(st.Ammo, cal);
                    ok &= n > 0;
                    parts.Add("口径 " + cal + " 备弹 " + n + " 发");
                }
                return (ok ? "对：" : "不对：") + string.Join("；", parts.ToArray());
            });
            _steps.Add(GnTipStep("ammo-tip-762", "gse_w001", "'[夜行]'下面一行'弹药：7.62毫米弹药、全威力步枪弹'"));
            _steps.Add(GnTipStep("ammo-tip-556", "gse_w012", "弹药那一行写中间威力步枪弹"));
            _steps.Add(GnTipStep("ammo-tip-40", "gse_w069", "弹药那一行写 40 毫米榴弹"));
        }

        private const ulong GnSeed = 1418;

        private static void AddGunsSteps()
        {
            SkCheck("guns-ammo-names", "别人 mod 的每把枪：提示框的弹药名和枪同口径", GnAmmoNames);
            int cellExt = EnergyCells.TypeOf("energy_credit_ext"), cellBreeder = EnergyCells.TypeOf("energy_credit_breeder");


            _steps.Add(new Step
            {
                Slug = "guns-cabinet-open", Name = "店里放一个枪柜（vge_gun_cabinet），里面一把巢火；目标板点开'库存'",
                Look = "原版主库存窗口里有这个枪柜（巢火还在枪柜里，看板 134 起库存窗口不搬东西）",
                Stage = () =>
                {
                    GnTipOff();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    string w;
                    _gnCab = GameBridge.DevStoreGive("vge_gun_cabinet", out w);
                    if (_gnCab == null) return Fail(w);
                    _gnCabGun = GameBridge.DevGiveInto(_gnCab, "handmade_pistol", out w);
                    if (_gnCabGun == null) return Fail(w);
                    _gnCabInv = _gnCabGun.parentInventory; _gnCabX = StoreShelf.PosX(_gnCabGun); _gnCabY = StoreShelf.PosY(_gnCabGun);
                    GnLine("枪柜里的巢火在 " + (_gnCabInv != null ? _gnCabInv.GetType().Name : "无") + " (" + _gnCabX + "," + _gnCabY + ")");
                    RunSession.OpenShelf();
                    return StoreShelf.IsOpen || Fail("库存没打开");
                },
                Check = () =>
                {
                    bool cab = _gnCab != null && StoreShelf.DevGrid != null && _gnCab.parentInventory == (GameInventory)StoreShelf.DevGrid;
                    bool still = _gnCabGun != null && _gnCabGun.parentInventory == _gnCabInv && StoreShelf.PosX(_gnCabGun) == _gnCabX && StoreShelf.PosY(_gnCabGun) == _gnCabY;
                    bool fromShelf = StoreShelf.DevIsRestricted(_gnCabGun);
                    bool ok = cab && still && fromShelf;
                    return (ok ? "对" : "不对") + "：枪柜在库存窗口（主库存）里 " + cab + "；巢火还在枪柜原格 " + still + "；巢火算库存来的（能拿到手上） " + fromShelf + "；" + StoreShelf.Describe();
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cabinet-close", Name = "关掉库存窗口（不拿走），看巢火回没回枪柜原格",
                Look = "目标板回来；库存窗口关了",
                Stage = () => { RunSession.DevCloseShelf(); return !StoreShelf.IsOpen || Fail("库存关不上"); },
                Check = () =>
                {
                    bool back = _gnCabGun != null && _gnCabGun.parentInventory == _gnCabInv && StoreShelf.PosX(_gnCabGun) == _gnCabX && StoreShelf.PosY(_gnCabGun) == _gnCabY;
                    string where = _gnCabGun == null ? "没了" : _gnCabGun.parentInventory == null ? "不在任何库存" : (_gnCabGun.parentInventory.GetParentItem() != null ? _gnCabGun.parentInventory.GetParentItem().identifier : _gnCabGun.parentInventory.GetType().Name)
                        + " (" + StoreShelf.PosX(_gnCabGun) + "," + StoreShelf.PosY(_gnCabGun) + ")";
                    return (back ? "对" : "不对") + "：巢火现在在 " + where + "，原来在枪柜 (" + _gnCabX + "," + _gnCabY + ")";
                }
            });


            _steps.Add(new Step
            {
                Slug = "guns-a-load", Name = "清空，地面放枪匠扩展的蝰蛇.22、大黄蜂、远瞻、哨兵10，原版巢火、哨兵3型，.22、10mm 各 3 份，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    foreach (string id in new[] { "gsx_carbine", "gsx_compact_smg", "gsx_service_10", "gsx_pocket_pistol", "handmade_pistol", "glock_receiver" }) GnSpawn(id);
                    for (int i = 0; i < 3; i++) { GnSpawn("small_pistol_ammo", "s22_" + i); GnSpawn("heavy_pistol_ammo", "s10_" + i); }
                    GnReread("枪匠扩展一批", "gsx_pocket_pistol", "gsx_compact_smg", "gsx_carbine", "gsx_service_10", "handmade_pistol", "glock_receiver");
                    return true;
                }
            });

            ExpEnter("range-half", "枪匠扩展的枪开火、换弹", GnSeed);
            _steps.Add(GnTipStep("guns-tip-gsx-pocket", "gsx_pocket_pistol", "枪的原版提示框里'[夜行]'是一行：命中百分数、1 发、伤害 20；和原版那几段不叠"));
            _steps.Add(GnTipStep("guns-tip-gsx-carbine", "gsx_carbine", "'[夜行]'一行：命中百分数、N 发、伤害 30（10mm）"));
            _steps.Add(GnTipStep("guns-tip-vanilla-nestfire", "handmade_pistol", "原版巢火：'[夜行]'命中率、每次 1 发、伤害 20（和只开长夜时一样）"));
            _steps.Add(GnTipStep("guns-tip-vanilla-glock", "glock_receiver", "原版哨兵3型：'[夜行]'命中率、每次 1 发、伤害 30（和只开长夜时一样）"));
            _steps.Add(GnFireStep("guns-fire-gsx-pocket", "gsx_pocket_pistol"));
            _steps.Add(GnFireStep("guns-fire-gsx-smg", "gsx_compact_smg"));
            _steps.Add(GnFireStep("guns-fire-gsx-carbine", "gsx_carbine"));

            _steps.Add(GnTipStep("guns-tip-gsx-s10", "gsx_service_10", "哨兵10（单手冲锋枪）：'[夜行]'一行 命中百分数、5 发、伤害 34；单手"));
            _steps.Add(GnFireStep("guns-fire-gsx-s10", "gsx_service_10"));
            _steps.Add(new Step
            {
                Slug = "guns-s10-mp", Name = "核对哨兵10 按单手冲锋枪：一次 5 发、射程 1–3、每格 −6、裸弹匣 10、加水 27、单手、不算大枪、能扫射；刚才开一枪打出 5 发", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null || h.Weapon == null || h.Weapon.Id != "gsx_service_10") return "不对：右手不是哨兵10";
                    WeaponSpec w = h.Weapon;
                    RulesConfig cfg = RunSession.Config;
                    bool ok = w.Smg && !w.TwoHanded && !w.Long && w.ShotsPerAction == cfg.Class(GunKind.Smg).BaseShots + 1
                        && w.RangeMax == cfg.RangeMax10 + cfg.Class(GunKind.Smg).RangeDelta - cfg.OneHandRangeLess && w.FalloffPerCell == cfg.FalloffPerCell10 && w.Magazine == cfg.BareMagazineSmg
                        && w.RecoilWater == cfg.RecoilWater10 * cfg.OneHandRecoilPct / 100 && w.CanSingle && w.CanSweep && _gnBefore - _gnAfterShot == w.ShotsPerAction;
                    return (ok ? "对" : "不对") + "：冲锋枪 " + w.Smg + " 一次 " + w.ShotsPerAction + " 发 射程 " + w.RangeMin + "–" + w.RangeMax + " 每格 " + w.FalloffPerCell
                        + " 弹匣 " + w.Magazine + " 加水 " + w.RecoilWater + " 两只手 " + w.TwoHanded + " 大枪 " + w.Long + " 能扫射 " + w.CanSweep
                        + "；开枪 " + _gnBefore + " → " + _gnAfterShot + "；" + GnDescribe("gsx_service_10");
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-a-tag", Name = "哨兵10 挂 nightrun.gun_class=\"smg\"、远瞻挂 nightrun.gun_long，重读带着的", Shot = false,
                Stage = () =>
                {
                    GnTipOff();
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "";
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    GameItem s10 = Gn("gsx_service_10"), car = Gn("gsx_carbine");
                    if (s10 == null || car == null) return Fail("哨兵10 或远瞻没生成");
                    GnLine("挂标签前：" + GnDescribe("gsx_service_10") + "　｜　" + GnDescribe("gsx_carbine"));
                    s10.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString("smg"));
                    car.ModifyTag(GameBridge.GunLongTag, t => t.Enable());
                    GnReread("挂了标签", "gsx_service_10", "gsx_carbine");
                    return true;
                }
            });
            ExpEnter("range-half", "挂了标签的枪", GnSeed);
            _steps.Add(GnTipStep("guns-tip-gsx-s10-smg", "gsx_service_10", "挂了冲锋枪标记的哨兵10：'[夜行]'那一行 4 发起（冲锋枪公式）"));
            _steps.Add(GnTipStep("guns-tip-gsx-carbine-long", "gsx_carbine", "挂了长枪标记的远瞻：要两只手拿（左手格空出来）"));


            _steps.Add(new Step
            {
                Slug = "guns-b-load", Name = "清空，放原版枪械拓展的线卫、折枝、驮兽，.45 AFP、12 号霰弹各 2 份、.45 AFP 穿甲 1 份、10mm 2 份、打剩 2 发的原版 .22 一件，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    foreach (string id in new[] { "vge_lineguard", "vge_breakbranch", "vge_packhorse" }) GnSpawn(id);

                    for (int i = 0; i < 2; i++) { GnSpawn("vge_ammo_45", "a45_" + i); GnSpawn(SellerStock.Ammo12, "a12_" + i); GnSpawn("heavy_pistol_ammo", "a10_" + i); }
                    GnSpawn("vge_ammo_45_p", "a45p");
                    GameItem s22 = GnSpawn("small_pistol_ammo", "a22_left2");
                    if (s22 != null)
                    {
                        bool uc = s22.IsTag("USE_COUNT_ITEM_TAG");
                        string before = "按发计数 " + uc + "，份数 " + s22.unitCount + (uc ? "，剩 " + s22.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt() + "/" + s22.GetTagReadonly("MAX_USE_COUNT_INT").GetInt() + " 发" : "");
                        if (uc) UseCountHelper.SetCurrentUseCount(s22, 2);
                        GnLine("原版 .22 普通弹：" + before + (uc ? "；改成剩 2 发后 " + s22.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt() + " 发，份数 " + s22.unitCount : "（没开按发计数，没改）"));
                    }
                    GnReread("原版枪械拓展实弹枪一批", "vge_lineguard", "vge_breakbranch", "vge_packhorse");
                    return true;
                }
            });
            ExpEnter("range-half", "原版枪械拓展的实弹枪开火、换弹", GnSeed);
            _steps.Add(GnTipStep("guns-tip-vge-lineguard", "vge_lineguard", "'[夜行]'一行：10mm 伤害 30；提示框最底下的条码完整"));
            _steps.Add(GnTipStep("guns-tip-vge-breakbranch", "vge_breakbranch", "'[夜行]'一行：.45 伤害 40"));
            _steps.Add(GnTipStep("guns-tip-vge-packhorse", "vge_packhorse", "'[夜行]'一行：霰弹 伤害'15×颗数'"));
            _steps.Add(GnFireStep("guns-fire-vge-lineguard", "vge_lineguard"));
            _steps.Add(GnFireStep("guns-fire-vge-breakbranch", "vge_breakbranch"));
            _steps.Add(GnFireStep("guns-fire-vge-packhorse", "vge_packhorse"));
            _steps.Add(new Step
            {
                Slug = "guns-pierce-util", Name = "配装面板：.45 AFP 穿甲弹放进辅助格 1（战斗中）",
                Look = "左边装备窗口辅助格里是 .45 AFP 穿甲弹；右栏状态小块里有穿透",
                LogTail = 2,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    string s = DevLoadout.DevClick("vge_ammo_45_p", 1, 2, false);
                    GnLine("配装面板：" + s);
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    bool pierce = (b.Player.Passives & Passive.Pierce) != 0;
                    GameItem u = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                    return (pierce ? "对" : "不对") + "：辅助格 1 是 " + (u != null ? u.identifier : "空") + "；被动 " + b.Player.Passives + "；面板 '" + DevLoadout.Last + "'";
                }
            });





            SkCheck("guns-partial-load", "清空，放原版巢火、五件打剩 2 格的 .22 普通弹、一件剩 0 格的 .22，重读带着的，照出发时装弹匣，再重读一遍",
                () =>
                {
                    if (!GnReset()) return null;
                    GnSpawn("handmade_pistol");
                    for (int i = 0; i < 6; i++)
                    {
                        GameItem s = GnSpawn("small_pistol_ammo", "p22_" + i);
                        if (s == null) { Fail(".22 生成不出来"); return null; }
                        if (!s.IsTag("USE_COUNT_ITEM_TAG")) { Fail(".22 不按发计数（原版枪械拓展没启用？）"); return null; }
                        UseCountHelper.SetCurrentUseCount(s, i < 5 ? 2 : 0);
                        GnLine("p22_" + i + "（uniqueId " + s.uniqueId + "）剩 " + s.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt() + "/" + s.GetTagReadonly("MAX_USE_COUNT_INT").GetInt() + " 发，份数 " + s.unitCount);
                    }
                    GnReread("按发计数的 .22", "handmade_pistol");
                    string holdWhy;
                    if (!RunSession.DevHoldGunId("handmade_pistol", "巢火", out holdWhy)) { Fail("右手拿不上巢火：" + holdWhy); return null; }
                    _gnAmmoBefore = GnAmmoOf(RunSession.DevStateNow.Ammo, 22);
                    int used = RunSession.DevLoadMagazines();
                    Carried c = RunSession.DevCarriedNow;
                    int opt = c.OptionOf(Gn("handmade_pistol"));
                    HeldItem h = opt >= 0 ? c.Options[opt].Held : null;
                    GameItem p0 = Gn("p22_0");
                    int max = p0 != null ? GameBridge.Tag(p0, "MAX_USE_COUNT_INT") : 0, per = GameBridge.PerOfCaliber(22);
                    int each = max > 0 ? 2 * per / max : -1, total = 5 * each;
                    int mag = h != null ? h.Weapon.Magazine : -1, want = Math.Min(mag, total), now = GnAmmoOf(RunSession.DevStateNow.Ammo, 22);
                    int items = RunSession.DevAmmoLeft(AmmoKeys.Key(22, AmmoKind.Standard));

                    int p0Left = each - want, p0Cur = p0 != null ? GameBridge.Tag(p0, "CURRENT_USE_COUNT_INT") : -1, p0Exact = p0 != null ? GameBridge.Tag(p0, GameBridge.ExactRoundsTag) : -1;
                    int wantCur = max > 0 ? (p0Left * max + per - 1) / per : -1, p0Counts = GameBridge.AmmoRounds(p0);
                    GnReread("装过弹匣后再读一遍", "handmade_pistol");
                    int again = GnAmmoOf(RunSession.DevStateNow.Ammo, 22);
                    bool ok = h != null && max == 5 && h.Loaded == want && _gnAmmoBefore == total && now == total - want && items == now && GnAlive(Gn("p22_5"))
                        && p0Cur == wantCur && p0Exact == p0Left && p0Counts == p0Left && again == now;
                    return (ok ? "对" : "不对") + "：一件满 " + max + " 格（预期 5，原版枪械拓展），剩 2 格算 " + each + " 发（预期 " + (2 * per / 5) + "，.22 一件 " + per + " 发）；重读后 .22 备弹 " + _gnAmmoBefore + " 发（预期 " + total + "，剩 0 格的不算）；出发装弹匣 " + used + " 把，巢火弹匣 " + (h != null ? h.Loaded.ToString() : "?") + "/" + mag
                        + "（预期 " + want + "）；现在备弹 " + now + " 发，原版物品上一共 " + items + " 发（两边要一样）；第一件剩 " + p0Cur + "/" + max + " 格（预期 " + wantCur + "）、准数 " + p0Exact + "、算 " + p0Counts + " 发（预期 " + p0Left + "）；"
                        + "再重读备弹 " + again + " 发（预期 " + now + "）；剩 0 格那件还在 " + GnAlive(Gn("p22_5"));
                });
            ExpEnter("range-half", "按发计数的 .22", GnSeed);
            _steps.Add(new Step
            {
                Slug = "guns-partial-reload", Name = "靶场：右手巢火，弹匣清空，点换弹（把剩下的几发都装进去）",
                Look = "右手块第二行'弹匣 6/6　普通弹　备弹 88'（100 发减去出发装的 6 发、这次装的 6 发）；记录'已更换弹匣。'",
                LogTail = 2,
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "handmade_pistol");
                    if (h == null) return false;
                    h.Loaded = 0;
                    _gnAmmoBefore = GnAmmoOf(b.Player.Ammo, 22);
                    BattleView.DevReset();
                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    int mag = h.Weapon.Magazine, want = Math.Min(mag, _gnAmmoBefore), now = GnAmmoOf(b.Player.Ammo, 22);
                    int items = RunSession.DevAmmoLeft(AmmoKeys.Key(22, AmmoKind.Standard));
                    bool ok = _gnAmmoBefore > 0 && h.Loaded == want && now == _gnAmmoBefore - want && items == now && GnAlive(Gn("p22_5"));
                    return (ok ? "对" : "不对") + "：换弹后 " + h.Loaded + "/" + mag + "（预期 " + want + "）；.22 备弹 " + _gnAmmoBefore + " → " + now + " 发，原版物品上一共 " + items + " 发（两边要一样）；剩 0 发那件还在 " + GnAlive(Gn("p22_5"))
                        + "；手格 '" + BattleView.DevHandText(1) + "'，字号 " + BattleView.DevHandFontSize(1);
                }
            });


            _steps.Add(new Step
            {
                Slug = "guns-c-load", Name = "清空，放傍身（插一块 2 型电池）、止鸣（不插）、定界（挂四个口径数：伤害 5、枪声 1、最远 6、每格掉 3），四种电池各一块，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem escort = GnSpawn("vge_escort");
                    GnSpawn("vge_hush");
                    GameItem bd = GnSpawn("vge_boundary");
                    if (escort == null) return Fail("傍身生成不出来");
                    GameItem first = ModHelper.SpawnItem("energy_credit_ext");
                    if (first == null) return Fail("energy_credit_ext 生成失败");
                    GameItem had = GameBridge.CellIn(escort);
                    if (had != null) { GnLine("傍身生成时枪里已插着 " + had.identifier + "，先销毁"); had.Destroy(); }
                    GraphUtils.TryAcceptAll(escort, first, -1);
                    _gnOldCell = first;
                    GnLine("傍身插上 2 型电池：" + (GameBridge.CellIn(escort) == first ? "插进去了" : "!! 没插进去（电池在 " + (first.parentInventory != null ? first.parentInventory.GetType().Name : "无") + "）") + "，电量 " + Energy(first));
                    if (bd != null)
                    {
                        bd.ModifyTag(GameBridge.CaliberDamageTag, t => t.Enable().SetInt(5));
                        bd.ModifyTag(GameBridge.CaliberNoiseTag, t => t.Enable().SetInt(1));
                        bd.ModifyTag(GameBridge.CaliberRangeTag, t => t.Enable().SetInt(6));
                        bd.ModifyTag(GameBridge.CaliberFalloffTag, t => t.Enable().SetInt(3));
                    }
                    foreach (string id in EnergyCells.Ids) GnSpawn(id, "spare_" + id);
                    _gnSpareExt = Gn("spare_energy_credit_ext");
                    GnReread("能量枪一批", "vge_escort", "vge_hush", "vge_boundary");
                    for (int t = 0; t < EnergyCells.Count; t++) GnLine("电池名字 #" + t + " " + EnergyCells.Ids[t] + " → " + GameBridge.CellName(t));
                    return true;
                }
            });
            ExpEnter("range-half", "能量枪", GnSeed);

            _steps.Add(GnTipStep("guns-tip-vge-escort", "vge_escort", "'[夜行]'一行伤害 34，没有'口径未适配'那一行", null, Loc.T("nightrun.tip.gun_caliber_fallback")));
            _steps.Add(GnTipStep("guns-tip-vge-boundary", "vge_boundary", "挂了四个口径数的定界：7301 是内置口径，挂的数不看，伤害照能量一组 34，没有'口径未适配'那一行", null, Loc.T("nightrun.tip.gun_caliber_fallback")));
            _steps.Add(new Step
            {
                Slug = "guns-cell-hand", Name = "靶场：右手傍身（插着 2 型电池），看右栏手块",
                Look = "右手块第二行'弹匣 25/25　2型电池　备用 4'，字和普通枪的手块一样大（不缩小）；换弹、换电池两个小按钮都亮",
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "vge_escort");
                    if (h == null) return false;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    string t = BattleView.DevHandText(1);
                    bool fits;
                    string fonts = GnFontReport(Gn("vge_escort") != null ? Gn("vge_escort").name : "", out fits);
                    bool ok = t.Contains(BattleView.CellShort(cellExt)) && t.EndsWith(" 4") && fits;
                    return (ok ? "对" : "不对") + "：手格 '" + t + "'；按钮 '" + BattleView.DevHandButtons(1) + "'；字号 " + fonts;
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cell-reload", Name = "靶场：傍身开两枪，再点换弹（换同一种：身上那块 2 型）",
                Look = "手块'弹匣 25/25　2型电池　备用 4'（旧电池还有电，放回备用）；记录有'已更换能量电池。'",
                LogTail = 6,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "vge_escort");
                    if (h == null) return false;
                    _gnBefore = h.Loaded;
                    for (int i = 0; i < 2; i++)
                    {
                        b.Player.AP = b.Cfg.ActionPoints;
                        Unit t = GnAim(b, 1);
                        if (t == null) return false;
                        BattleView.DevReset();
                        BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                        BattleView.DevSettle();
                    }
                    _gnAfterShot = b.Player.Hands[1].Loaded;
                    _gnSpareInv = _gnSpareExt != null ? _gnSpareExt.parentInventory : null;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    GameItem gun = Gn("vge_escort");
                    GameItem now = GameBridge.CellIn(gun);
                    bool swapped = now != null && now == _gnSpareExt;
                    bool oldBack = _gnOldCell != null && _gnOldCell.parentInventory == _gnSpareInv && _gnSpareInv != null;
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    bool ok = swapped && oldBack && h != null && h.Loaded == h.Cap && _gnAfterShot < _gnBefore;
                    return (ok ? "对" : "不对") + "：弹匣 " + _gnBefore + " → 开两枪后 " + _gnAfterShot + " → 换弹后 " + (h != null ? h.Loaded + "/" + h.Cap : "?")
                        + "；枪里现在是 " + (now != null ? now.identifier + "（uniqueId " + now.uniqueId + "，" + (now == _gnSpareExt ? "是原来备用那块" : "不是原来备用那块") + "，电量 " + Energy(now) + "）" : "空")
                        + "；旧电池（uniqueId " + (_gnOldCell != null ? _gnOldCell.uniqueId.ToString() : "?") + "，电量 " + Energy(_gnOldCell) + "）回到新电池原来的地方 " + oldBack
                        + "；手格 '" + BattleView.DevHandText(1) + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cell-menu", Name = "靶场：点右手的换电池小按钮，弹出菜单",
                Look = "小菜单标题'换电池 · N 行动点'；四行：能量电池 ×1、能量电池（2型） ×1、自充电能量电池 ×1、一次性电池 ×1；最长的'自充电能量电池 ×1'一行放得下、不出框；2 型那一行（枪里是它又满电）压暗",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    BattleView.DevToggleAmmoMenu(1);
                    return true;
                },
                Check = () =>
                {
                    string rows = BattleView.DevCellMenuRows;
                    bool ok = BattleView.DevMenuOpen && rows.Contains(GameBridge.CellName(cellBreeder) + " ×1 亮");
                    return (ok ? "对" : "不对") + "：菜单" + (BattleView.DevMenuOpen ? "开着" : "没开") + "；行 '" + rows + "'；位置 " + BattleView.DevAmmoMenuRect;
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cell-pick", Name = "靶场：菜单里点'自充电能量电池'",
                Look = "菜单收起；手块'弹匣 8/8　自充电池　备用 4'，字不缩小；记录'已更换能量电池。'",
                LogTail = 3,
                Stage = () =>
                {
                    if (!BattleView.DevPickCell(cellBreeder)) return Fail("菜单没开着");
                    BattleView.DevSettle();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    GameItem now = GameBridge.CellIn(Gn("vge_escort"));
                    bool ok = now != null && now.identifier == "energy_credit_breeder" && BattleView.DevHandText(1).Contains(BattleView.CellShort(cellBreeder)) && BattleView.DevHandFontSize(1) >= GnPlainFont(Gn("vge_escort") != null ? Gn("vge_escort").name : "") - 0.05f;
                    return (ok ? "对" : "不对") + "：枪里现在是 " + (now != null ? now.identifier + "（电量 " + Energy(now) + "）" : "空") + "；手格 '" + BattleView.DevHandText(1) + "'；菜单" + (BattleView.DevMenuOpen ? "还开着" : "收起了");
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cell-empty", Name = "靶场：右手换成没插电池的止鸣",
                Look = "手块'弹匣 0/0　未装电池　备用 N'",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "vge_hush");
                    if (h == null) return false;
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    string t = BattleView.DevHandText(1);
                    bool ok = h != null && h.Loaded == 0 && t.Contains(Loc.T("nightrun.battle.cell_none"));
                    return (ok ? "对" : "不对") + "：弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?") + "；手格 '" + t + "'";
                }
            });
            _steps.Add(new Step
            {
                Slug = "guns-cell-shoot", Name = "靶场：右手换回傍身（自充电电池），开一枪", Shot = false,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "vge_escort");
                    if (h == null) return false;
                    GameItem cell = GameBridge.CellIn(Gn("vge_escort"));
                    _gnEnergyBefore = Energy(cell);
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    BattleView.DevReset();
                    BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                    BattleView.DevSettle();
                    GnLine("出房间前：枪里 " + (cell != null ? cell.identifier : "空") + " 电量 " + _gnEnergyBefore + "，弹匣 " + b.Player.Hands[1].Loaded + "/" + b.Player.Hands[1].Cap);
                    return true;
                }
            });
            _steps.Add(ArLeave("guns-cell-leave", "走回入口离开，回路线图（出房间时把这间房打掉的电扣到电池上）",
                "路线图左栏右手'弹匣 N/8　自充电池　备用 N　伤害 N'",
                () =>
                {
                    GameItem cell = GameBridge.CellIn(Gn("vge_escort"));
                    int now = Energy(cell);
                    bool ok = cell != null && _gnEnergyBefore > 0 && now < _gnEnergyBefore;
                    return (ok ? "对" : "不对") + "：枪里 " + (cell != null ? cell.identifier : "空") + " 电量 " + _gnEnergyBefore + " → " + now
                        + "；2 型旧电池电量 " + Energy(_gnOldCell) + "，后来那块 2 型 " + Energy(_gnSpareExt);
                }));


            GameItem routeCell = null;
            Action<string, string, float, Func<GameItem>, bool> drag = (slug, name, pause, cell, press) => _steps.Add(new Step
            {
                Slug = slug, Name = "路线图上：" + name, Pause = pause,
                Look = "右手块第二行是新电池，弹匣数是这块电池能打的发数",
                Stage = () =>
                {
                    GameItem gun = Gn("vge_escort"), was = GameBridge.CellIn(gun);
                    routeCell = cell();
                    if (gun == null || was == null || routeCell == null || routeCell == was) return Fail("傍身、枪里的电池或要换的电池不对");
                    if (GearWindow.ItemIn(1) != gun) return Fail("右手不是傍身");
                    if (!GameBridge.DevToGround(was)) return Fail("拔出来的电池放不到地面上");
                    GraphUtils.TryAcceptAll(gun, routeCell, -1);
                    if (GameBridge.CellIn(gun) != routeCell) return Fail("电池没插进去");
                    if (press) RunSession.DevHandReloadBtn(1);
                    return true;
                },
                Check = () =>
                {
                    int want = GameBridge.ChargeOf(routeCell, RunSession.Config).Shots, now = RunSession.DevStateNow.Hand(1).Loaded;
                    bool ok = now == want && GameBridge.CellIn(Gn("vge_escort")) == routeCell;
                    return (ok ? "对" : "不对") + "：弹匣 " + now + "，拖进去的电池能打 " + want + " 发；手块 '" + RouteView.DevHandBlockText(1) + "'";
                }
            });
            drag("guns-cell-quick", "拔出傍身里的自充电电池，拖进一块满的 2 型，马上点换弹：不该换走刚拖进去的", 0.5f, () => _gnSpareExt, true);
            drag("guns-cell-route", "再拔出来，拖进一块能量电池，等路线图自己重读", 1.5f, () => Gn("spare_energy_credit"), false);
            ExpEnter("range-half", "路线图上换过能量枪的电池", GnSeed);
            _steps.Add(new Step
            {
                Slug = "guns-cell-enter", Name = "进房后：行动点是满的，弹匣照插着的那块电池", Pause = 1f, Shot = false,
                Stage = () => Cur() != null,
                Check = () =>
                {
                    Battle b = Cur();
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null) return "不对：右手空了";
                    int want = GameBridge.ChargeOf(routeCell, RunSession.Config).Shots;
                    bool ok = b.Player.AP == b.Cfg.ActionPoints && h.Loaded == want && GameBridge.CellIn(Gn("vge_escort")) == routeCell;
                    return (ok ? "对" : "不对") + "：行动点 " + b.Player.AP + "/" + b.Cfg.ActionPoints + "；弹匣 " + h.Loaded + "（应为 " + want + "）";
                }
            });


            _steps.Add(new Step
            {
                Slug = "guns-ammo-declare", Name = "一件 .45 AFP 改成能量口径（7301），挂伤害 4、枪声 3、最远 5、每格掉 2，重读：7301 是内置口径（看板 157），挂的数不看，止鸣照能量一组（伤害 34）；挂数那条路由 foreign 组 fg-caliber 用没人用的口径测", Shot = false,
                Stage = () =>
                {
                    GnTipOff();
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    GameItem fake = GnSpawn("vge_ammo_45", "fake_7301");
                    if (fake == null) return false;
                    int cal = 7301;
                    GameItem hush = Gn("vge_hush");
                    if (hush != null && hush.IsTag("GUN_CALIBER_TAG")) cal = hush.GetTagReadonly("GUN_CALIBER_TAG").GetInt();
                    fake.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(cal));
                    fake.ModifyTag(GameBridge.CaliberDamageTag, t => t.Enable().SetInt(4));
                    fake.ModifyTag(GameBridge.CaliberNoiseTag, t => t.Enable().SetInt(3));
                    fake.ModifyTag(GameBridge.CaliberRangeTag, t => t.Enable().SetInt(5));
                    fake.ModifyTag(GameBridge.CaliberFalloffTag, t => t.Enable().SetInt(2));
                    GnReread("子弹声明了口径 " + cal, "vge_hush", "vge_boundary", "vge_escort");
                    return true;
                }
            });


            _steps.Add(new Step
            {
                Slug = "guns-override", Name = "设置'更换口径'写 gsx_service_10=22：地面放哨兵10、.22 和 10mm 各 2 份，重读。哨兵10 应按 .22 算、只吃 .22，提示框写'口径按设置计为'", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    string old = ModSettings.DevSetCaliberOverride("gsx_service_10=22");
                    if (old == null) return Fail("模组设置没登记上（见 log）");
                    GnLine("更换口径：原来 \"" + old + "\" → \"gsx_service_10=22\"");
                    if (GnSpawn("gsx_service_10") == null) return false;
                    for (int i = 0; i < 2; i++) { GnSpawn("small_pistol_ammo", "o22_" + i); GnSpawn("heavy_pistol_ammo", "o10_" + i); }
                    GnReread("更换口径 gsx_service_10=22", "gsx_service_10");
                    return true;
                },
                Check = () =>
                {
                    string res;
                    try
                    {
                        GameItem g = Gn("gsx_service_10");
                        Carried c = RunSession.DevCarriedNow;
                        int opt = c != null && g != null ? c.OptionOf(g) : -1;
                        if (opt < 0) return "不对：哨兵10 没登记成能拿的";
                        WeaponSpec w = c.Options[opt].Held.Weapon;
                        CaliberStats s22;
                        Calibers.Builtin(22, RunSession.Config, out s22);
                        string tip = Flat(GameBridge.DevTooltipText(g));
                        bool tipOk = tip.Contains(Loc.T("nightrun.tip.gun_caliber_override", GameBridge.CaliberName(22)));

                        bool numOk = w.Caliber == 22 && w.Damage == (int)(((long)s22.Damage * GunRegistry.For(RunSession.Config).DamagePct("gsx_service_10") + 99) / 100) && w.Smg && w.RangeMax == RunSession.Config.RangeMax22 + RunSession.Config.Class(GunKind.Smg).RangeDelta - RunSession.Config.OneHandRangeLess && !w.CaliberUnadapted;
                        res = (numOk && tipOk ? "对" : "不对") + "：口径 " + w.Caliber + " 伤害 " + w.Damage + "（.22 是 " + s22.Damage + "）最远 " + w.RangeMax + "，提示框" + (tipOk ? "有" : "没有") + "'口径按设置计为'：" + tip;
                    }
                    finally { ModSettings.DevSetCaliberOverride(""); }
                    return res;
                },
            });


            _steps.Add(new Step
            {
                Slug = "guns-grenade", Name = "地面放枪匠拓展预览版的'Canister'榴弹发射器（gse_w069）和 40 毫米榴弹 2 份，重读；那个 mod 没启用就在设置'更换口径'写 glock_receiver=40，拿原版哨兵3型当榴弹枪。应认成榴弹枪：口径 40、伤害 70、一次 1 发、不标未适配，提示框写'榴弹：落点3×3'", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    _gnGrenadeKey = "gse_w069";
                    _gnGrenadeOverride = false;

                    bool preview = DirectoryMaster.Has<GameItem>("gse_w069");
                    if (!preview || GnSpawn("gse_w069") == null)
                    {
                        string old = ModSettings.DevSetCaliberOverride("glock_receiver=40");
                        if (old == null) return Fail("预览版没启用，模组设置也没登记上（见 log）");
                        _gnGrenadeOverride = true;
                        _gnGrenadeKey = "glock_receiver";
                        GnLine("预览版没启用：更换口径 \"" + old + "\" → \"glock_receiver=40\"");
                        if (GnSpawn("glock_receiver") == null) return false;
                    }
                    if (preview) for (int i = 0; i < 2; i++) GnSpawn("gse_ammo_40", "g40_" + i);
                    GnReread("40 毫米榴弹", _gnGrenadeKey);
                    return true;
                },
                Check = () =>
                {
                    string res;
                    try
                    {
                        GameItem g = Gn(_gnGrenadeKey);
                        Carried c = RunSession.DevCarriedNow;
                        int opt = c != null && g != null ? c.OptionOf(g) : -1;
                        if (opt < 0) return "不对：" + _gnGrenadeKey + " 没登记成能拿的";
                        WeaponSpec w = c.Options[opt].Held.Weapon;
                        RulesConfig cfg = RunSession.Config;
                        string tip = Flat(GameBridge.DevTooltipText(g));
                        bool tipOk = tip.Contains(Loc.T("nightrun.tip.gun_grenade", cfg.GrenadeDamageCenter, cfg.GrenadeDamageEdge, 2 * cfg.GrenadeHeRadius + 1, cfg.GrenadeDamageOuter));
                        bool numOk = w.Grenade && w.Caliber == 40 && w.Damage == cfg.GrenadeDamageCenter && w.ShotsPerAction == 1 && w.RangeMax == cfg.GrenadeRangeMax && !w.CaliberUnadapted;
                        res = (numOk && tipOk ? "对" : "不对") + "：" + _gnGrenadeKey + (_gnGrenadeOverride ? "（按设置换成 40）" : "") + " 榴弹枪 " + w.Grenade + " 口径 " + w.Caliber
                            + " 伤害 " + w.Damage + " 一次 " + w.ShotsPerAction + " 发 最远 " + w.RangeMax + (w.CaliberUnadapted ? " 未适配" : "") + "，提示框" + (tipOk ? "有" : "没有") + "榴弹那句：" + tip;
                    }
                    finally { if (_gnGrenadeOverride) ModSettings.DevSetCaliberOverride(""); }
                    return res;
                },
            });
            AddUnderbarrelSteps();
        }


        private static string _gnGrenadeKey = "gse_w069";
        private static bool _gnGrenadeOverride;


        private static string _ubLog = "";
        private static bool _ubOk;





        private static void AddUnderbarrelSteps()
        {
            _steps.Add(new Step
            {
                Slug = "guns-ub-load", Name = "清空，地面放原版'和平使者'冲锋枪装上 25 毫米下挂式榴弹发射器（gl），原版高爆榴弹 grenade_ammo 1 件（2 发），重读带着的。应认出下挂、火力不算 gl 那份，提示框写'下挂榴弹（高爆）'", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem smg = GnSpawn("smg", "ub_smg");
                    if (smg == null) return false;
                    string why;
                    if (!GameBridge.DevFitMod(smg, Abilities.UnderGlId, out why)) return Fail("装不上下挂：" + why);
                    GnSpawn(Abilities.GrenadeAmmo, "g25_0");
                    GnReread("下挂榴弹", "ub_smg");
                    return true;
                },
                Check = () =>
                {
                    GameItem g = Gn("ub_smg");
                    Carried c = RunSession.DevCarriedNow;
                    int opt = c != null && g != null ? c.OptionOf(g) : -1;
                    if (opt < 0) return "不对：装了下挂的冲锋枪没登记成能拿的";
                    WeaponSpec w = c.Options[opt].Held.Weapon;
                    RulesConfig cfg = RunSession.Config;
                    int fpRaw = GameBridge.Tag(g, "GUN_CURRENT_FIREPOWER_TAG"), fpNight = GameBridge.NightStats(g, RunSession.Config)[GunMods.Fp];
                    int[] bare = GunMods.Stats("smg", new string[0]);
                    string tip = Flat(GameBridge.DevTooltipText(g));
                    bool tipOk = tip.Contains(Loc.T("nightrun.tip.gun_under", cfg.GrenadeDamageCenter, cfg.GrenadeDamageEdge, 2 * cfg.GrenadeHeRadius + 1, cfg.GrenadeDamageOuter));
                    bool ok = w.UnderGL && w.CanUnder && w.HasModes && w.UnderLoaded == 0 && fpNight < fpRaw && w.ShotsPerAction == Weapons.ShotsFor(cfg, w, fpNight) && tipOk
                        && GameBridge.CountGrenades25() == 2;
                    return (ok ? "对" : "不对") + "：下挂 " + w.UnderGL + " 下挂里 " + w.UnderLoaded + " 发；原版当前火力 " + fpRaw + "，夜行算 " + fpNight + "（裸枪 " + bare[GunMods.Fp] + "），一次 " + w.ShotsPerAction
                        + " 发；身上 25 毫米榴弹 " + GameBridge.CountGrenades25() + " 发（应 2）；提示框" + (tipOk ? "有" : "没有") + "下挂那句：" + tip;
                },
            });
            ExpEnter("range-half", "下挂榴弹", GnSeed);
            _steps.Add(new Step
            {
                Slug = "guns-ub-menu", Name = "靶场：右手装下挂的冲锋枪（下挂空着），点下挂小块的弹种钮",
                Look = "右手块下沿小块'下挂 0/1'，弹种菜单四行（高爆 ×2、穿甲 ×0、低致命 ×0、空爆 ×0）加取消，整个在右栏里",
                Stage = () =>
                {
                    GnTipOff();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "ub_smg");
                    if (h == null) return false;
                    h.Weapon.UnderLoaded = 0;
                    BattleView.DevReset();
                    BattleView.DevUnderMenu(1);
                    return true;
                },
                Check = () => BattleView.DevUnderRow(1).StartsWith("0/1") ? "对：小块 '" + BattleView.DevUnderRow(1) + "'" : "不对：小块 '" + BattleView.DevUnderRow(1) + "'",
            });
            _steps.Add(new Step
            {
                Slug = "guns-underbarrel",Name = "靶场：右手装下挂的冲锋枪，模式切到榴弹；下挂空着朝木人发（应打不了）；点换弹（不装榴弹）；下挂小块点弹种、点装填；朝木人发一发；再发（应打不了）",
                Look = "右手块下沿一行小块'下挂 1/1 高爆'两个钮压暗，模式按钮'榴弹'；地图上落点那 5×5 闪过一下橙色；记录有'已装填下挂榴弹。''发射榴弹：N 人被波及。'；没有红字报错",
                LogTail = 6,
                Stage = () =>
                {
                    GnTipOff();
                    _ubOk = false;
                    var sb = new System.Text.StringBuilder();
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "ub_smg");
                    if (h == null) return false;
                    WeaponSpec w = h.Weapon;
                    w.UnderLoaded = 0;
                    BattleView.DevReset();
                    for (int i = 0; i < 4 && w.ModeNow != FireMode.Grenade; i++) BattleView.DevSwitchMode(1);
                    bool modeOk = w.ModeNow == FireMode.Grenade;
                    sb.Append("模式 " + w.ModeNow + "，按钮 '" + BattleView.DevHandMode(1) + "'；");

                    Unit any = null;
                    foreach (Unit u in Others(b)) { any = u; break; }
                    if (any == null) return Fail("靶场里没有木人");
                    string why0;
                    bool emptyBlocked = !b.CanApply(BattleAction.ShootAt(1, any.Pos), out why0) && why0 == "underempty";
                    sb.Append("下挂空着打 " + (emptyBlocked ? "打不了" : "打得了") + "（" + why0 + "）；");

                    BattleView.DevHandReload(1);
                    BattleView.DevSettle();
                    bool magOnly = w.UnderLoaded == 0;
                    sb.Append("点换弹下挂 " + w.UnderLoaded + " 发；小块 '" + BattleView.DevUnderRow(1) + "'；");

                    BattleView.DevUnderMenu(1);
                    BattleView.DevUnderPick(1, AmmoKind.Standard);
                    int ap0 = b.Player.AP, have0 = b.Player.Grenades25, items0 = GameBridge.CountGrenades25(), loaded0 = h.Loaded;
                    BattleView.DevUnderLoad(1);
                    BattleView.DevSettle();
                    int cost = Math.Max(0, b.Cfg.UnderGrenadeReloadCost);
                    bool reloadOk = w.UnderLoaded == 1 && b.Player.AP == ap0 - cost && b.Player.Grenades25 == have0 - 1 && GameBridge.CountGrenades25() == items0 - 1 && h.Loaded == loaded0;
                    sb.Append("装填：下挂 " + w.UnderLoaded + " 发，行动点 " + ap0 + " → " + b.Player.AP + "（应少 " + cost + "），身上榴弹 " + have0 + " → " + b.Player.Grenades25
                        + "，物品 " + items0 + " → " + GameBridge.CountGrenades25() + "，弹匣 " + loaded0 + " → " + h.Loaded + "；小块 '" + BattleView.DevUnderRow(1) + "'；");

                    b.Player.AP = b.Cfg.ActionPoints;
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    Pos c = t.Pos;
                    AmmoKind gk = Battle.GrenadeKindOf(h);
                    var hp0 = new Dictionary<int, int>();
                    foreach (Unit u in Others(b)) hp0[u.Id] = u.Hp;
                    int ev0 = b.Events.Count, mag0 = h.Loaded;
                    BattleView.DevDo(BattleAction.ShootAt(1, c));
                    BattleView.DevSettle();

                    bool blast = false;
                    Pos land = c;
                    var dodged = new HashSet<int>();
                    for (int i = ev0; i < b.Events.Count; i++)
                    {
                        if (b.Events[i].Type == EventType.GrenadeBlast && b.Events[i].UnitId == 0 && b.Events[i].TargetId == 2) { blast = true; land = b.Events[i].To; }
                        if (b.Events[i].Type == EventType.GrenadeDodged) dodged.Add(b.Events[i].UnitId);
                    }
                    var want = new Dictionary<int, int>();
                    if (blast) foreach (Unit u in b.GrenadeHits(gk, land)) if (hp0.ContainsKey(u.Id)) want[u.Id] = b.GrenadeDamageTo(h.Weapon, gk, land, u, b.GrenadePctOf(b.Player, h.Weapon));
                    bool dmgOk = blast;
                    foreach (KeyValuePair<int, int> kv in want)
                    {
                        Unit u = b.Find(kv.Key);
                        int lost = u == null ? -1 : hp0[kv.Key] - u.Hp;

                        bool refilled = u != null && kv.Value >= hp0[kv.Key] && u.Hp == u.MaxHp;
                        bool dodge = dodged.Contains(kv.Key);
                        bool ok1 = u != null && (u.Down || refilled || (dodge ? lost > 0 && lost < kv.Value : lost == kv.Value));
                        if (!ok1) dmgOk = false;
                        sb.Append(Nm(u) + " 掉 " + lost + "（应 " + kv.Value + (dodge ? "，闪开了应少于它" : "") + (refilled ? "，打穿 " + hp0[kv.Key] + " 血后补满" : "") + "）；");
                    }
                    foreach (Unit u in Others(b))
                        if (!want.ContainsKey(u.Id) && hp0.ContainsKey(u.Id) && u.Hp != hp0[u.Id]) { dmgOk = false; sb.Append(Nm(u) + " 不在范围里却掉了血；"); }
                    sb.Append("瞄 " + c + "、落在 " + land + "；");
                    bool fireOk = blast && dmgOk && w.UnderLoaded == 0 && h.Loaded == mag0;
                    sb.Append("落点 " + c + " 发了 " + (blast ? "一颗下挂榴弹" : "没有下挂榴弹事件") + "，下挂剩 " + w.UnderLoaded + "，弹匣 " + mag0 + " → " + h.Loaded + "；");

                    b.Player.AP = b.Cfg.ActionPoints;
                    string why1;
                    bool againBlocked = !b.CanApply(BattleAction.ShootAt(1, c), out why1) && why1 == "underempty";
                    sb.Append("再打 " + (againBlocked ? "打不了" : "打得了") + "（" + why1 + "）");
                    _ubOk = modeOk && emptyBlocked && magOnly && reloadOk && fireOk && againBlocked;
                    _ubLog = sb.ToString();
                    BattleView.DevRedraw();
                    return true;
                },
                Check = () => (_ubOk ? "对" : "不对") + "：" + _ubLog,
            });

            Pos flyAt = default(Pos);
            _steps.Add(new Step
            {
                Slug = "guns-ub-fly", Name = "靶场：下挂再补一发高爆榴弹，朝木人发，连拍飞行",
                Look = "弧线上飞着的是榴弹的图，不是灰方块",
                Frames = 16,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    HeldItem h = GnHoldInBattle(b, "ub_smg");
                    if (h == null) return false;
                    b.Player.AP = b.Cfg.ActionPoints;
                    BattleView.DevReset();
                    for (int i = 0; i < 4 && h.Weapon.ModeNow != FireMode.Grenade; i++) BattleView.DevSwitchMode(1);
                    BattleView.DevUnderLoad(1);
                    BattleView.DevSettle();
                    if (h.Weapon.UnderLoaded != 1) return Fail("下挂没补上");
                    b.Player.AP = b.Cfg.ActionPoints;
                    Unit t = GnAim(b, 1);
                    if (t == null) return false;
                    flyAt = t.Pos;
                    BattleView.DevArcIcon = null;
                    BattleView.DevRedraw();
                    return true;
                },
                Act = () => { BattleView.DevDo(BattleAction.ShootAt(1, flyAt)); return true; },
                Check = () =>
                {
                    bool all;
                    string four = BattleView.DevGrenadeFlyIcons(out all);
                    string flown = BattleView.DevArcIcon;
                    return (all && flown != null ? "对" : "不对") + "：这一发飞的图 " + (flown ?? "没有（灰方块）") + "；四种 " + four;
                },
            });
        }


        private static bool GnAlive(GameItem it)
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            return it != null && owned != null && owned.Contains(it);
        }





        private static float GnPlainFont(string gunName)
        {
            return BattleView.DevHandFontSize(1, Loc.T("nightrun.battle.hand_gun", gunName, 7, 7, AmmoKeys.Name(AmmoKind.Standard), 1));
        }

        private static string GnFontReport(string gunName, out bool allMax)
        {
            var sb = new System.Text.StringBuilder();
            float now = BattleView.DevHandFontSize(1);
            float plain = GnPlainFont(gunName);
            allMax = now >= plain - 0.05f;
            sb.Append("现在 ").Append(now.ToString("0.#")).Append("；普通枪那一行 ").Append(plain.ToString("0.#"));

            int[] realCap = { 8, 25, 8, 83 };
            for (int t = 0; t < EnergyCells.Count; t++)
            {
                int cap = realCap[t];
                float f = BattleView.DevHandFontSize(1, Loc.T("nightrun.battle.hand_gun_cell", gunName, cap, cap, BattleView.CellShort(t), 4));
                float full = BattleView.DevHandFontSize(1, Loc.T("nightrun.battle.hand_gun_cell", gunName, cap, cap, GameBridge.CellName(t), 4));
                if (f < plain - 0.05f) allMax = false;
                sb.Append("；").Append(BattleView.CellShort(t)).Append(" ").Append(f.ToString("0.#")).Append("（写全名 ").Append(full.ToString("0.#")).Append("）");
            }
            return sb.ToString();
        }


        private static int Energy(GameItem cell)
        {
            if (cell == null || !cell.IsTag(CellEnergy)) return -1;
            return cell.GetTagReadonly(CellEnergy).GetInt();
        }
    }
}

namespace NightRun
{


















    internal static partial class DevInspect
    {
        private static GameItem _gpGun, _gpSmg;
        private static int[] _gpBefore;
        private static int[] _gpFitted;

        private static string GpRows(GunPanel.Info info)
        {
            if (info == null) return "（没有面板）";
            var parts = new List<string>();
            foreach (GunPanel.Row r in info.Rows) parts.Add(r.Name + " " + r.Value + (r.HasPrev ? "（之前 " + r.Prev + "）" : ""));
            return string.Join("、", parts.ToArray());
        }

        private static bool GpValuesMatch(GunPanel.Info info, int[] want, out string why)
        {
            why = "";
            if (info == null) { why = "没有面板"; return false; }
            for (int i = 0; i < 6; i++)
                if (info.Rows[i].Value != want[i]) { why = info.Rows[i].Name + " 条上是 " + info.Rows[i].Value + "，枪上是 " + want[i]; return false; }
            return true;
        }


        private static string FmRun(GunKind kind, int shots, FireMode mode, int wantTimes, int wantRounds, bool wantSuppress)
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return null;
            HeldItem h = GnHoldInBattle(b, "fm_gun");
            if (h == null) return null;
            WeaponSpec w = h.Weapon;
            w.Kind = kind; w.ShotsPerAction = shots; w.Mode = FireMode.Burst;
            BattleView.DevReset();
            for (int i = 0; i < 4 && w.ModeNow != mode; i++) BattleView.DevSwitchMode(1);
            Unit t = GnAim(b, 1);
            if (t == null) return null;
            h.Loaded = 30;
            b.Player.AP = b.Cfg.ActionPoints;
            int ev0 = b.Events.Count, times = 0;
            while (times < 5 && b.CanApply(BattleAction.Shoot(1, t.Id), out string _))
            {
                BattleView.DevDo(BattleAction.Shoot(1, t.Id));
                BattleView.DevSettle();
                times++;
            }
            bool sup = false;
            for (int i = ev0; i < b.Events.Count; i++) if (b.Events[i].Type == EventType.Suppressed) sup = true;
            bool ok = w.ModeNow == mode && times == wantTimes && 30 - h.Loaded == wantRounds && (wantSuppress || !sup);
            return (ok ? "对" : "不对") + "：" + kind + " " + w.ModeNow + "，按钮 '" + BattleView.DevHandMode(1) + "'；开了 " + times + " 次（预期 " + wantTimes + "），打掉 "
                + (30 - h.Loaded) + " 发（预期 " + wantRounds + "），剩 " + b.Player.AP + " 行动点，" + (sup ? "有" : "没有") + "压制";
        }

        private static void AddFireModeSteps()
        {
            _steps.Add(new Step
            {
                Slug = "fm-spawn", Name = "清空，地面放原版哨兵3型，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("glock_receiver", "fm_gun") == null) return false;
                    GnReread("射击模式", "fm_gun");
                    return true;
                },
            });
            ExpEnter("range-half", "射击模式");
            SkCheck("fm-pistol", "手枪连发 2 发：一回合开 3 次，打中不压制", () => FmRun(GunKind.Pistol, 2, FireMode.Burst, 3, 6, false), 0.5f);
            SkCheck("fm-rifle-single", "步枪单发：一回合开 3 次", () => FmRun(GunKind.Rifle, 4, FireMode.Single, 3, 3, false), 0.5f);
            SkCheck("fm-rifle-burst", "步枪连发 4 发：2 点开 1 次", () => FmRun(GunKind.Rifle, 4, FireMode.Burst, 1, 4, true), 0.5f);
            _steps.Add(new Step
            {
                Slug = "fm-rifle-triple", Name = "步枪三连发：模式按钮'三连'，2 点打 3 发", LogTail = 4,
                Look = "右手块的模式按钮竖排'三 / 连'，字不出框；记录里打了 3 发",
                Stage = () => { _note = FmRun(GunKind.Rifle, 4, FireMode.Triple, 1, 3, true); return _note != null; },
                Check = () => _note,
            });
        }


        private static HeldItem SnShoot(int boltCost, int magazine, out Battle b)
        {
            b = Cur();
            if (b == null || !Ready(b)) return null;
            HeldItem h = GnHoldInBattle(b, "sn_gun");
            if (h == null) return null;
            WeaponSpec w = h.Weapon;
            w.Kind = GunKind.Sniper; w.ShotsPerAction = 1; w.Mode = FireMode.Burst; w.Magazine = magazine; w.BoltCost = boltCost; w.BoltOpen = false; w.JamPermille = 0;
            BattleView.DevReset();
            Unit t = GnAim(b, 1);
            if (t == null) return null;
            h.Loaded = magazine; h.Jammed = false;
            b.Player.AP = b.Cfg.ActionPoints;
            BattleView.DevDo(BattleAction.Shoot(1, t.Id));
            BattleView.DevSettle();
            return h;
        }

        private static string SnSay(bool ok, Battle b, HeldItem h)
        {
            return (ok ? "对" : "不对") + "：剩 " + b.Player.AP + " 行动点，弹匣 " + h.Loaded + "，要拉栓 " + h.NeedsBolt + "，拉栓按钮" + BattleView.DevBoltState(1)
                + "，攻击按钮" + (BattleView.DevFireUsable ? "亮" : "暗") + "，攻击讲解 '" + BattleView.DevFireTip + "'";
        }

        private static void AddSniperSteps()
        {
            _steps.Add(new Step
            {
                Slug = "sn-spawn", Name = "清空，地面放原版哨兵3型，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    GameItem it = GnSpawn("glock_receiver", "sn_gun");
                    if (it == null) return false;
                    it.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString("sniper"));
                    GnReread("狙击枪", "sn_gun");
                    return true;
                },
            });
            ExpEnter("range-half", "狙击枪");
            _steps.Add(new Step
            {
                Slug = "sn-open", Name = "拉栓枪开一枪：攻击按钮压暗、拉栓按钮亮", LogTail = 4,
                Look = "右手块左边多一个枪栓图标（朝后的箭头加拉柄，和换弹的圈不一样）的竖长按钮（拉栓），不压右手的字；底栏攻击按钮是暗的",
                Stage = () =>
                {
                    Battle b;
                    HeldItem h = SnShoot(1, 5, out b);
                    if (h == null) return false;
                    _note = SnSay(h.NeedsBolt && b.Player.AP == 1 && BattleView.DevBoltState(1) == "亮" && !BattleView.DevFireUsable
                        && BattleView.DevFireTip.Contains(Loc.T("nightrun.battle.attack_needs_bolt")), b, h);
                    return true;
                },
                Check = () => _note,
            });
            SkCheck("sn-reread", "没拉栓时重读这把枪（改枪窗口、进房间走的同一段）：还是要拉栓", () =>
            {
                Battle b = Cur();
                HeldItem h = b != null ? b.Player.Hands[1] : null;
                if (h == null) return null;
                WeaponSpec before = h.Weapon;
                RunSession.RefreshGun(Gn("sn_gun"));
                BattleView.DevReset();
                return SnSay(h.Weapon != before && h.NeedsBolt && BattleView.DevBoltState(1) == "亮" && !BattleView.DevFireUsable, b, h);
            }, 0.5f);
            _steps.Add(new Step
            {
                Slug = "sn-pull", Name = "点拉栓：花 1 点，记录写拉栓", LogTail = 4,
                Stage = () =>
                {
                    Battle b = Cur();
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null) return false;
                    BattleView.DevBoltClick(1);
                    BattleView.DevSettle();
                    _note = SnSay(!h.NeedsBolt && b.Player.AP == 0 && BattleView.DevBoltState(1) == "暗" && BattleView.DevLogHas(Loc.T("nightrun.log.bolted")), b, h);
                    return true;
                },
                Check = () => _note,
            });
            SkCheck("sn-semi", "半自动开一枪：没有拉栓按钮", () =>
            {
                Battle b;
                HeldItem h = SnShoot(0, 5, out b);
                return h == null ? null : SnSay(!h.NeedsBolt && b.Player.AP == 1 && BattleView.DevBoltState(1) == "无", b, h);
            }, 0.5f);
            SkCheck("sn-single", "只装 1 发的：开完弹匣空、没有拉栓按钮", () =>
            {
                Battle b;
                HeldItem h = SnShoot(0, 1, out b);
                return h == null ? null : SnSay(h.Loaded == 0 && b.Player.AP == 1 && BattleView.DevBoltState(1) == "无", b, h);
            }, 0.5f);
        }


        private static HeldItem MgStage(out Battle b, out Pos a, out Pos z)
        {
            a = z = default(Pos);
            b = Cur();
            if (b == null || !Ready(b)) return null;
            HeldItem h = GnHoldInBattle(b, "mg_gun");
            if (h == null) return null;
            WeaponSpec w = h.Weapon;
            w.Kind = GunKind.Mg; w.ShotsPerAction = 3; w.Magazine = 30; w.Mode = FireMode.Burst; w.JamPermille = 0;
            BattleView.DevReset();
            Unit t = GnAim(b, 1);
            if (t == null) return null;
            h.Loaded = 30; h.Jammed = false;
            w.Mode = FireMode.Band;
            b.Player.AP = b.Cfg.ActionPoints;
            b.Player.WalkedRound = 0;
            foreach (Pos d in new[] { new Pos(0, 1), new Pos(0, -1), new Pos(1, 0), new Pos(-1, 0) })
                if (b.PreviewBand(1, t.Pos, t.Pos + d).Why == null) { a = t.Pos; z = t.Pos + d; return h; }
            return null;
        }

        private static Pos _mgFloatEnd;

        private static string MgSay(bool ok, Battle b, HeldItem h)
        {
            return (ok ? "对" : "不对") + "：剩 " + b.Player.AP + " 行动点，弹匣 " + h.Loaded + "，攻击按钮" + (BattleView.DevFireUsable ? "亮" : "暗") + "，攻击讲解 '" + BattleView.DevFireTip + "'";
        }





        private static void AddTracerSteps(string slug, string name, FireMode mode, int perAction, int actions)
        {
            for (int i = 0; i < actions; i++)
            {
                bool first = i == 0;
                SkCheck("mg-angle-" + slug + "-" + i, name + "：第 " + (i + 1) + " 次开枪", () =>
                {
                    Battle b; Pos a, z;
                    HeldItem h = MgStage(out b, out a, out z);
                    if (h == null) return null;
                    Unit t = b.UnitAt(a);
                    if (t == null) return null;
                    t.Mood = Mood.Hostile; t.Hp = t.MaxHp;
                    h.Weapon.Mode = mode; h.Weapon.ShotsPerAction = perAction;
                    BattleView.DevReset();
                    if (first) Tracer.DevAngles.Clear();
                    if (mode == FireMode.Band)
                    {
                        BattleView.DevFanButton();
                        BattleView.DevBandPoint(a, true);
                        BattleView.DevBandPoint(z, true);
                    }
                    else
                    {
                        BattleView.OnCellClick(a.X, a.Y);
                        BattleView.OnCellClick(a.X, a.Y);
                    }
                    return "对：开了，弹匣剩 " + h.Loaded;
                });
                TillLast(TillQuiet);
            }
            SkCheck("mg-angle-" + slug, name + "：数画出来的弹道方向", () =>
            {
                var seen = new List<float>(Tracer.DevAngles);
                seen.Sort();
                int kinds = 0;
                for (int i = 0; i < seen.Count; i++) if (i == 0 || seen[i] - seen[i - 1] > 0.05f) kinds++;
                string list = string.Join(" ", seen.ConvertAll(v => v.ToString("0.00")).ToArray());
                return (seen.Count >= actions && kinds * 10 >= seen.Count * 8 ? "对" : "不对") + "：画了 " + seen.Count + " 道，" + kinds + " 种方向（度）：" + list;
            });
        }


        private static Unit TrPlace(Battle b, int d, bool cover)
        {
            Pos was = b.Player.Pos;

            foreach (int r in cover ? new[] { d, d - 1, d + 1, d - 2, d + 2, d + 3, d + 4 } : new[] { d })
            foreach (Unit u in Others(b))
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (r < 2 || Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        Pos p = new Pos(u.Pos.X + dx, u.Pos.Y + dy);
                        if (p != was && !Free(b, p)) continue;
                        b.Player.Pos = p;
                        string why;
                        if (b.CanApply(BattleAction.Shoot(1, u.Id), out why))
                        {
                            ShotPreview v = b.PreviewShot(1, u);
                            if ((v.CoverPenalty > 0) == cover && (cover || !v.Peek)) { BattleView.DevRedraw(); return u; }
                        }
                        b.Player.Pos = was;
                    }
            return null;
        }





        private static void AddTracerSuite()
        {
            _steps.Add(new Step
            {
                Slug = "tr-spawn", Name = "清空，地面放一把手枪，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("glock_receiver", "tr_gun") == null) return false;
                    GnReread("手枪", "tr_gun");
                    BattleView.DevShots.Clear();
                    return true;
                },
            });
            ExpEnter("range-half", "弹道");
            foreach (int dist in new[] { 2, 4, 7 })
                foreach (bool cov in new[] { false, true })
                {
                    int d = dist;
                    bool cover = cov;
                    string tag = "d=" + d + " cover=" + (cover ? 1 : 0);
                    for (int i = 0; i < 40; i++)
                    {
                        bool burst = i >= 30;
                        SkCheck("tr-" + d + (cover ? "c" : "o") + "-" + i, tag + (burst ? " 连发" : " 单发") + "第 " + (i + 1) + " 次", () =>
                        {
                            Battle b = Cur();
                            if (b == null || !Ready(b)) return null;
                            HeldItem h = GnHoldInBattle(b, "tr_gun");
                            if (h == null) return null;
                            BattleView.DevReset();
                            Unit t = TrPlace(b, d, cover);
                            if (t == null) return "对：跳过（这间房摆不出 " + tag + "）";
                            WeaponSpec w = h.Weapon;
                            w.Magazine = 30; h.Loaded = 30; h.RecoilMilli = 0;
                            w.Mode = burst ? FireMode.Burst : FireMode.Single;
                            w.ShotsPerAction = burst ? 2 : 1;
                            t.Mood = Mood.Hostile; t.Hp = t.MaxHp;
                            BattleView.DevShotTag = tag + (burst ? " burst" : " single");
                            BattleView.OnCellClick(t.Pos.X, t.Pos.Y);
                            BattleView.OnCellClick(t.Pos.X, t.Pos.Y);
                            return "对：开了";
                        }, burst ? 1f : 0.7f);
                    }
                }
            SkCheck("tr-count", "数画出来的弹道方向", () =>
            {
                var seen = new Dictionary<string, int>();
                foreach (string line in BattleView.DevShots)
                {
                    string[] f = line.Split(' ');
                    string drawn = f.First(x => x.StartsWith("drawn=")).Substring(6);
                    string key = f[0] + " " + f[1] + " " + float.Parse(drawn, System.Globalization.CultureInfo.InvariantCulture).ToString("0.0");
                    int n; seen.TryGetValue(key, out n); seen[key] = n + 1;
                }
                int worst = seen.Count == 0 ? 0 : seen.Values.Max();
                BattleView.DevShotTag = "";
                return "对：记了 " + BattleView.DevShots.Count + " 发，按距离、掩体、0.1 度分 " + seen.Count + " 种，同一种最多 " + worst + " 发";
            });
        }

        private static void AddMgBandSteps()
        {
            _steps.Add(new Step
            {
                Slug = "mg-spawn", Name = "清空，地面放原版哨兵3型，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    if (GnSpawn("glock_receiver", "mg_gun") == null) return false;
                    GnReread("机枪", "mg_gun");
                    return true;
                },
            });
            ExpEnter("range-half", "机枪");
            _steps.Add(new Step
            {
                Slug = "mg-aim", Name = "点一头、鼠标指另一头：线、涂色、命中牌子", LogTail = 2,
                Look = "右手块模式按钮竖排'压 / 制'；两格之间一条线，格子浅橙、站人的红，人头上写'命中 N%'和发数",
                Stage = () =>
                {
                    Battle b; Pos a, z;
                    HeldItem h = MgStage(out b, out a, out z);
                    if (h == null) return false;
                    BattleView.DevFanButton();
                    BattleView.DevBandPoint(a, true);
                    BattleView.DevBandPoint(z, false);
                    _note = MgSay(BattleView.DevFanAiming && BattleView.DevFanShown >= 2 && BattleView.DevBadgeCount >= 1, b, h);
                    return true;
                },
                Check = () => _note,
            });
            _steps.Add(new Step
            {
                Slug = "mg-fire", Name = "点第二头开火：扣 6 发 2 点，记录写压制射击；扫射还在播时底部提示和攻击按钮已经收掉", LogTail = 8,
                Stage = () =>
                {
                    Battle b; Pos a, z;
                    HeldItem h = MgStage(out b, out a, out z);
                    if (h == null) return false;
                    BattleView.DevFanButton();
                    BattleView.DevBandPoint(a, true);
                    string picking = BattleView.DevHintLine;
                    bool pressed = BattleView.DevFirePressed;
                    BattleView.DevBandPoint(z, true);

                    bool dropped = BattleView.Playing && BattleView.DevHintLine == "" && !BattleView.DevFirePressed;
                    string during = "开火前提示'" + picking + "' 按钮按下 " + pressed + "；播放中 " + BattleView.Playing + " 提示'" + BattleView.DevHintLine + "' 按钮按下 " + BattleView.DevFirePressed;
                    BattleView.DevSettle();
                    _note = MgSay(picking == Loc.T("nightrun.battle.band_hint_second") && pressed && dropped
                        && b.Player.AP == 1 && h.Loaded == 24 && (BattleView.DevLogHas(Loc.TN("nightrun.log.band", 1, 1)) || BattleView.DevLogHas(Loc.TN("nightrun.log.band", 0, 0))), b, h) + "；" + during;
                    return true;
                },
                Check = () => _note,
            });
            SkCheck("mg-switch", "点了一头再换射击模式：线和底部提示收掉", () =>
            {
                Battle b; Pos a, z;
                HeldItem h = MgStage(out b, out a, out z);
                if (h == null) return null;
                BattleView.DevReset();
                BattleView.DevFanButton();
                BattleView.DevBandPoint(a, true);
                BattleView.DevSwitchMode(1);
                return MgSay(!BattleView.DevFanAiming && BattleView.DevHint == "", b, h);
            }, 0.5f);
            SkCheck("mg-walked", "这回合走过：攻击按钮压暗、讲解写原因", () =>
            {
                Battle b; Pos a, z;
                HeldItem h = MgStage(out b, out a, out z);
                if (h == null) return null;
                b.Player.WalkedRound = b.Round;
                BattleView.DevReset();
                BattleView.DevFanButton();
                return MgSay(!BattleView.DevFanAiming && !BattleView.DevFireUsable && BattleView.DevFireTip.Contains(Loc.T("nightrun.battle.band_walked")), b, h);
            }, 0.5f);

            foreach (bool menu in new[] { false, true })
            {
                bool viaMenu = menu;
                SkCheck(viaMenu ? "mg-click-menu" : "mg-click-foe", (viaMenu ? "没动手的人：菜单里选攻击" : "敌对的人：直接点他") + "，一下就从他脚下开始画线", () =>
                {
                    Battle b; Pos a, z;
                    HeldItem h = MgStage(out b, out a, out z);
                    if (h == null) return null;
                    Unit t = b.UnitAt(a);
                    if (t == null) return null;
                    Mood was = t.Mood;
                    t.Mood = viaMenu ? Mood.Unaware : Mood.Hostile;
                    BattleView.DevReset();
                    BattleView.OnCellClick(a.X, a.Y);
                    bool picked = !viaMenu || BattleView.DevMenuPick(Loc.T("nightrun.battle.menu_attack"));
                    BattleView.DevBandPoint(z, false);
                    string r = MgSay(picked && BattleView.DevFanAiming && BattleView.DevFanShown >= 2 && BattleView.DevBadgeCount >= 1, b, h);
                    t.Mood = was;
                    return r;
                }, 0.5f);
            }
            AddTracerSteps("single", "单发", FireMode.Single, 1, 12);
            AddTracerSteps("burst", "连发一次 6 发", FireMode.Burst, 6, 3);
            AddTracerSteps("band", "压制一次 12 发", FireMode.Band, 6, 3);
            _steps.Add(new Step
            {
                Slug = "mg-floats", Name = "同一竖列上下挨着两个人压一段，连拍看飘字（看板 614）",
                Look = "两个人的'未命中''压制'各摆在各人身边，不叠成一团",
                Frames = 30, IntervalMs = 70, LogTail = 8,
                Stage = () =>
                {
                    Battle b; Pos a, z;
                    HeldItem h = MgStage(out b, out a, out z);
                    if (h == null) return false;
                    Pos below = new Pos(a.X, a.Y + 1);
                    Unit first = b.UnitAt(a);
                    Unit second = b.UnitAt(below) ?? b.Units.Find(u => u != first && u != b.Player && !u.IsAlly && !u.Down);
                    if (first == null || second == null) return Fail("摆不出两个人");
                    second.Pos = below;
                    first.Hp = first.MaxHp; second.Hp = second.MaxHp;
                    first.Mood = second.Mood = Mood.Hostile;
                    BattleView.DevReset();
                    if (b.PreviewBand(1, a, below).Why != null) return Fail("竖着这一段压不了：" + b.PreviewBand(1, a, below).Why);
                    BattleView.DevFanButton();
                    BattleView.DevBandPoint(a, true);
                    _mgFloatEnd = below;
                    _note = "两个人在第 " + a.X + " 列";
                    return true;
                },
                Act = () => { BattleView.DevBandPoint(_mgFloatEnd, true); return true; },
                Check = () => _note,
            });
            _steps.Add(new Step
            {
                Slug = "mg-help", Name = "打开'?'的'枪械'页",
                Look = "'枪械'页有'后坐力格''全管''压制射击''拉栓'几行；字不出框、不压最底下那句",
                Stage = () =>
                {
                    if (Cur() == null) return false;
                    BattleView.DevReset();
                    if (!BattleView.DevHelpNote().Contains("显示=True")) BattleView.DevToggleHelp();
                    BattleView.DevHelpTab(4);
                    _note = BattleView.DevHelpNote();
                    return true;
                },
                Check = () => (BattleView.DevHelpNote().Contains("装得下=True") && (BattleView.DevHelpBody.Contains("后坐力格") || BattleView.DevHelpBody.Contains("Recoil cells")) && (BattleView.DevHelpBody.Contains("全管") || BattleView.DevHelpBody.Contains("Multi-barrel")) &&!BattleView.DevHelpBody.Contains("{")
                    ? "对：" : "不对：") + BattleView.DevHelpNote(),
            });
        }

        private static void AddGunPanelSteps()
        {

            string apiNote = null;
            _steps.Add(new Step
            {
                Slug = "gp-api", Name = "公开接口：用 ModHelper.Lookup 取 nightrun 的各项服务，巢火、霰弹枪、一瓶水各问一遍（文字，不截图）", Shot = false,
                Stage = () =>
                {
                    var bad = new List<string>();
                    object ver = ModHelper.Lookup<object>("nightrun", "api_version");
                    var verF = ver as Func<int>;
                    var inRun = ModHelper.Lookup<Func<bool>>("nightrun", "in_run");
                    var isGun = ModHelper.Lookup<Func<GameItem, bool>>("nightrun", "is_gun");
                    var stats = ModHelper.Lookup<Func<GameItem, Dictionary<string, object>>>("nightrun", "gun_stats");
                    var tip = ModHelper.Lookup<Func<GameItem, string>>("nightrun", "item_tooltip");
                    var changed = ModHelper.Lookup<Action<GameItem>>("nightrun", "gun_changed");
                    if (verF == null || verF() != ModApi.ApiVersion) bad.Add("api_version 取不到或不是 " + ModApi.ApiVersion);
                    if (inRun == null || inRun() != RunSession.Active) bad.Add("in_run 取不到或和 RunSession.Active 不一样");
                    var kills = ModHelper.Lookup<Func<GameItem, int>>("nightrun", "weapon_kills");
                    if (isGun == null || stats == null || tip == null || changed == null || kills == null) bad.Add("is_gun/gun_stats/item_tooltip/gun_changed/weapon_kills 有取不到的");
                    else
                    {
                        foreach (string id in new[] { "handmade_pistol", "shotgun", "bottled_water" })
                        {
                            GameItem it = GameBridge.DevSpawnLoose(id);
                            if (it == null) { bad.Add(id + " 生成不了"); continue; }
                            WeaponSpec w = GameBridge.GunSpec(it, RunSession.Config);
                            Dictionary<string, object> d = stats(it);
                            string t = tip(it);
                            bool g = isGun(it);
                            changed(it);
                            string got = d == null ? "null" : ("一次 " + d["shots"] + " 发，伤害 " + d["damage"] + "，命中 " + d["hit"] + "，弹匣 " + d["magazine"] + "，类别 " + d["kind"]);
                            _index.AppendLine("    " + id + "：is_gun " + g + "；gun_stats " + got + "；item_tooltip " + (string.IsNullOrEmpty(t) ? "空" : t.Replace("\n", " / ")));
                            if (g != (w != null)) bad.Add(id + " is_gun 和 GunSpec 对不上");
                            if (w == null) { if (d != null) bad.Add(id + " 不是枪却给了 gun_stats"); }
                            else
                            {
                                if (d == null) bad.Add(id + " 是枪却没给 gun_stats");
                                else if ((int)d["shots"] != w.ShotsPerAction || (int)d["damage"] != (w.Shotgun ? Weapons.PelletDamageOf(RunSession.Config, w) : w.Damage) || (int)d["hit"] != Battle.ShownHit(RunSession.Config, w) || (int)d["magazine"] != w.Magazine)
                                    bad.Add(id + " gun_stats 和 GunSpec 对不上：" + got);
                                if (string.IsNullOrEmpty(t) || !t.Contains(Loc.T("nightrun.tip.gun_head"))) bad.Add(id + " item_tooltip 里没有'[夜行]'那段");
                                if (t != null && t.Contains("<")) bad.Add(id + " item_tooltip 还带着富文本标记");
                            }
                            ProbeLog.Try("销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(it, "nightrun.dev"));
                        }
                    }
                    apiNote = bad.Count == 0 ? "对：六项服务都取得到，枪的数和提示框同一套，水不算枪" : "不对：" + string.Join("；", bad.ToArray());
                    _index.AppendLine("    自动核对：" + apiNote);
                    return true;
                },
                Check = () => apiNote,
            });

            _steps.Add(new Step
            {
                Slug = "gp-tip", Name = "枪的原版提示框：巢火、霰弹枪、左轮各生成一件，拼'[夜行]'那一段（文字，不截图）", Shot = false,
                Stage = () =>
                {
                    var bad = new List<string>();
                    foreach (string id in new[] { "handmade_pistol", "shotgun", "revolver" })
                    {
                        GameItem it = GameBridge.DevSpawnLoose(id);
                        if (it == null) { bad.Add(id + " 生成不了"); continue; }
                        string text = "";
                        ProbeLog.Try("拼提示框 " + id, () => text = GameBridge.DevTooltipText(it));
                        WeaponSpec w = GameBridge.GunSpec(it, RunSession.Config);
                        bool hasWindow = it.contentWindow != null;
                        var lines = new List<string>();
                        bool inTip = false;
                        foreach (string raw in text.Split('\n'))
                        {
                            string line = System.Text.RegularExpressions.Regex.Replace(raw.TrimEnd('\r'), "<[^>]*>", "").Trim();
                            if (line.Length == 0) continue;
                            if (line.StartsWith(Loc.T("nightrun.tip.gun_head"))) inTip = true;
                            if (inTip) lines.Add(line);
                        }
                        string flat = string.Join(" / ", lines.ToArray());
                        _index.AppendLine("    " + id + "（" + (hasWindow ? "有改枪窗口" : "没有改枪窗口") + "）：" + flat);
                        if (w == null) { bad.Add(id + " 读不成枪"); continue; }
                        string want = Loc.T("nightrun.tip.gun_head") + " " + GameBridge.GunTipValues(w, RunSession.Config);


                        List<string> apLines = GameBridge.ApLines(AttackWays.Gun(RunSession.Config, w));
                        int count = (w.RevolverFeed ? 3 : 2) + apLines.Count;
                        string ammoHead = Loc.T("nightrun.tip.gun_ammo", "");
                        if (lines.Count != count || lines[0] != want || !apLines.TrueForAll(a => lines.Contains(a)) || !lines.Exists(l => l.StartsWith(ammoHead)) || (w.RevolverFeed && !lines.Contains(Loc.T("nightrun.tip.gun_revolver_feed"))))
                            bad.Add(id + " 不是 " + count + " 行、头一行 '" + want + "'：" + flat);

                        if (!hasWindow) bad.Add(id + " 没有改枪窗口" + (id == RevolverRail.RevolverId ? "（RevolverRail 没换上原版左轮的创建函数，看日志 [左轮导轨]）" : ""));
                        ProbeLog.Try("销毁生成的 " + id, () => GraphUtils.DestroyIfUnplaced(it, "nightrun.dev"));
                    }
                    _gpTipResult = bad.Count == 0 ? "对：三把枪都有改枪窗口，'[夜行]'段是数值一行、行动点、弹药（左轮再加供弹说明）" :"不对：" + string.Join("；", bad.ToArray());
                    _index.AppendLine("    自动核对：" + _gpTipResult);
                    ProbeLog.Line("[巡检] 枪提示框三项核对：" + _gpTipResult);
                    return true;
                }
            });

            ExpEnter("range-outer", "枪械属性面板");


            _steps.Add(new Step
            {
                Slug = "gp-open", Name = "外墙角：右手换巢火，打开它的原版改枪窗口",
                Look = "改枪窗口（标题是枪名，下面一排配件槽）旁边出一块'枪械属性'面板：六根条，火力、可靠性、人机工效、精准度各有刻度，风格是灰的、写'夜行中暂无作用'；每根条下面一句小字；条下面是射程、弹匣、保养度这些细项，最底下'未装配件'；面板不压改枪窗口",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!Gun22(b, false)) return false;
                    _gpGun = GearWindow.ItemIn(1);
                    if (_gpGun == null) return Fail("右手格是空的");
                    if (_gpGun.contentWindow == null) return Fail(_gpGun.identifier + " 没有改枪窗口");
                    _gpBefore = GunPanel.ReadValues(_gpGun);
                    Learn.DevResetClassTip();
                    _gpGun.contentWindow.Show();
                    _gpGun.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    _note = _gpGun.name + " 的改枪窗口";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    if (_gpGun == null) return "不对：没有枪";
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (!GunPanel.DevOpen || GunPanel.DevItem != _gpGun) return "不对：面板没出来（窗口开着 " + (_gpGun.contentWindow != null && _gpGun.contentWindow.IsVisible()) + "）";
                    string why;
                    bool vals = GpValuesMatch(info, _gpBefore, out why);
                    WeaponSpec w = GameBridge.GunSpec(_gpGun, RunSession.Config);
                    bool notes = w != null && info.Rows[0].Note.Contains(w.ShotsPerAction.ToString()) && info.Rows[5].Note.Contains(w.HitPct.ToString())
                                 && info.Rows[2].Note.Contains((w.JamPermille / 10f).ToString("0.#"))
                                 && !info.Rows[1].Grey && info.Rows[1].Note.StartsWith(Loc.T("nightrun.tip.panel_style_crit", w.Style, GunPanel.Pct1(Weapons.CritPermille(RunSession.Config, 10, Weapons.StyleTier(RunSession.Config, w)))));
                    UnityEngine.Rect p = GunPanel.DevPanelRect, win = GunPanel.DevWindowRect;
                    bool inside = p.xMin >= 0f && p.yMin >= 0f && p.xMax <= 1920.5f && p.yMax <= 1080.5f;
                    bool overlap = win.width > 1f && p.Overlaps(win);
                    bool none = info.Rows[0].HasPrev || info.Rows[3].HasPrev;
                    string apBad = GpApMissing(info, w);
                    bool ok = vals && notes && inside && !overlap && !none && info.Mods == Loc.T("nightrun.tip.panel_no_mods") && apBad == "" && ClassPulse.Live;
                    return (ok ? "对" : "不对") + "：行动点那一行 " + info.ApLine + (apBad == "" ? "" : "（缺 " + apBad + "）") + "；类别问号" + (ClassPulse.Live ? "在闪" : "没闪") + "；" + GpRows(info) + "；" + (vals ? "条上的数和枪上一致" : "条和枪对不上：" + why) + "；小字" + (notes ? "和规则一致" : "和规则不一致：" + info.Rows[0].Note + " / " + info.Rows[2].Note + " / " + info.Rows[5].Note)
                         + "；面板 " + p + "，改枪窗口 " + win + (inside ? "" : "；面板出屏了") + (overlap ? "；面板压着改枪窗口" : "") + (none ? "；刚开就有变化标记" : "") + "；配件行：" + info.Mods;
                }
            });


            _steps.Add(new Step
            {
                Slug = "gp-class", Name = "指着标题后面的类别标签，出这一类的说明（看板 550）",
                Look = "标题'枪械属性'后面一块'手枪'标签；面板旁边的说明框：六项字母对齐，下面三条，字不出框",
                Stage = () =>
                {
                    string tip = GunPanel.DevHoverClass();
                    if (tip == null) return Fail("没有类别标签");
                    _note = tip.Replace("\n", " / ");
                    return true;
                },
                Check = () => (Learn.ClassTipSeen && !ClassPulse.Live ? "对" : "不对") + "：指过类别标签以后问号" + (ClassPulse.Live ? "还在闪" : "不闪了") + "，记下看过=" + Learn.ClassTipSeen,
            });
            _steps.Add(new Step
            {
                Slug = "gp-tick", Name = "指着可靠性条上的分界线（和真鼠标同一个 ChipHover.Show），再核对火力第一条线的字",
                Look = "可靠性那根条的竖线下面出一个说明框（深蓝紫底、青色细框），三行以内：'可靠性达到 70：卡壳率降为 0（保养度造成的卡壳另计）。'，下一行'当前 N，已达到。'（绿）或'当前 N，还差 M 点。'（暗）；框放在面板旁边（右边放得下放右边，否则左边），不压面板里的条和小字，不出画面",
                Stage = () =>
                {
                    if (!GunPanel.DevOpen) return Fail("面板没开");
                    if (GunPanel.DevHoverTick(2, GpJamZero()) == null) return Fail("可靠性条上没有 " + GpJamZero() + " 那条线的热区");
                    _note = "指着可靠性 " + GpJamZero() + " 那条线";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (info == null || _gpGun == null) return "不对：没有面板";
                    RulesConfig cfg = RunSession.Config;
                    int[] v = GunPanel.ReadValues(_gpGun);
                    System.Func<int, int, string> state = (at, cur) => cur >= at ? Loc.T("nightrun.tip.panel_tick_met", cur) : Loc.TN("nightrun.tip.panel_tick_short", at - cur, cur, at - cur);
                    System.Func<string, string> flat = s => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]*>", "");
                    var bad = new List<string>();

                    GunClassDef def = cfg.Class(GunPanel.DevInfo.Gun.Kind);
                    int f = GunGrowth.FireAt(cfg, def, 1);
                    string fireTip = GunPanel.DevHoverTick(0, f);
                    string fireWant = Loc.T("nightrun.tip.panel_tick_fire", info.Rows[0].Name, f, 2) + "\n" + state(f, v[0]);
                    if (fireTip == null) bad.Add("火力条上没有 " + f + " 那条线");
                    else if (flat(TipBox.DevLast) != fireWant) bad.Add("火力 " + f + " 的说明是 '" + flat(TipBox.DevLast) + "'，预期 '" + fireWant + "'");

                    int j = cfg.JamEjectBelowReliability;
                    string jamTip = GunPanel.DevHoverTick(2, j);
                    string jamWant = Loc.T("nightrun.tip.panel_tick_eject", info.Rows[2].Name, j, cfg.JamEjectPerPoints, cfg.JamEjectMax) + "\n" + state(j, v[2]);
                    if (jamTip == null) bad.Add("可靠性条上没有 " + j + " 那条线");
                    else if (flat(TipBox.DevLast) != jamWant) bad.Add("可靠性 " + j + " 的说明是 '" + flat(TipBox.DevLast) + "'，预期 '" + jamWant + "'");

                    int r = GpJamZero();
                    string relTip = GunPanel.DevHoverTick(2, r);
                    string relWant = Loc.T("nightrun.tip.panel_tick_rel", info.Rows[2].Name, r) + "\n" + state(r, v[2]);
                    if (relTip == null) bad.Add("可靠性条上没有 " + r + " 那条线");
                    else if (flat(TipBox.DevLast) != relWant) bad.Add("可靠性 " + r + " 的说明是 '" + flat(TipBox.DevLast) + "'，预期 '" + relWant + "'");
                    UnityEngine.Vector2 at2 = TipBox.DevLastAt;

                    bool beside = at2.x >= GunPanel.PanelW - 0.5f || at2.x + TipBox.W <= 0.5f;
                    if (!beside) bad.Add("说明框压在面板上（预期放在面板旁边）：左上角 " + at2 + "，面板宽 " + GunPanel.PanelW);
                    int fireTicks = 0;
                    while (GunGrowth.FireAt(cfg, def, fireTicks + 1) <= GunPanel.BarMax) fireTicks++;
                    int ergoTicks = 0;
                    for (int k = 1; k <= System.Math.Max(1, cfg.AimStackMax); k++) if (Weapons.FreeAimAt(cfg, def, k) <= GunPanel.BarMax) ergoTicks++;
                    if (def.FreeReloadStep > 0 && GunGrowth.Written(cfg, GunGrowth.FreeReloadFirst(cfg, def), def.ErgoTier) <= GunPanel.BarMax) ergoTicks++;
                    int wantTicks = fireTicks + 2 + ergoTicks;
                    if (GunPanel.DevTickCount != wantTicks) bad.Add("热区 " + GunPanel.DevTickCount + " 个，预期 " + wantTicks + " 个（火力 " + fireTicks + "、可靠性 2、人机工效 " + ergoTicks + "）");
                    return (bad.Count == 0 ? "对" : "不对") + "：可靠性 " + v[2] + "、火力 " + v[0] + "；说明框 '" + flat(TipBox.DevLast).Replace("\n", " / ") + "'，左上角 " + at2
                         + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
                }
            });


            _steps.Add(new Step
            {
                Slug = "gp-hitcurve", Name = "精准度下面的命中随距离曲线（手枪 12 格），指着最合适距离上限那一格",
                Look = "精准度那根条的小字下面一块和'连发后坐力'同样的深底小图：左上'各距离命中'，右上一小段浅线和'瞄准一次'；横轴 1 到 12，纵轴 0、50%、100%；一条青色实线（不瞄）和一条浅色线（瞄准一次），越远越低；射程上限那一格横轴那个数写亮（不画点），最高那一格一个方点、上方'最高 N%'；面板旁边出说明框'N 格：M%；瞄准一次：K%'和'射程上限'；字不出框、不压线",
                Stage = () =>
                {
                    if (!GunPanel.DevOpen) return Fail("面板没开");
                    GunPanel.DevTickLeave();
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (info == null || info.Hit0 == null || info.Hit0.Length == 0) return Fail("没有命中曲线");
                    if (GunPanel.DevHoverHit(info.HitRange) == null) return Fail("曲线上没有第 " + info.HitRange + " 格的热区");
                    _note = "指着命中曲线第 " + info.HitRange + " 格";
                    return true;
                },
                Check = () => GpHitCheck(false)
            });


            _steps.Add(new Step
            {
                Slug = "gp-hitcurve-long", Name = "两脚架放进辅助格，命中曲线当成长枪算（开发：副本没有长枪），指着第 4 格",
                Look = "曲线横轴变成 1 到 16（写 1 和双数格，射程上限那格写亮），射程上限比上一张多 2 格、横轴写亮的数跟着右移；近处（1–3 格）实线比手枪那张低（长枪贴身更容易被闪开）；说明框'4 格：M%；瞄准一次：K%'；横轴的数不挤、不叠",
                Stage = () =>
                {
                    if (!GunPanel.DevOpen) return Fail("面板没开");
                    GunPanel.DevTickLeave();
                    _gpRangeBefore = GunPanel.DevInfo != null ? GunPanel.DevInfo.HitRange : -1;

                    GameItem put;
                    GearWindow.DevForce = true;
                    try { put = PaPut(0, Abilities.BipodId); } finally { GearWindow.DevForce = false; }
                    if (put == null) return Fail("两脚架放不进辅助格：" + _why);
                    GunPanel.DevCurveAsLong = true;
                    GunPanel.DevScanNow();
                    if (GunPanel.DevHoverHit(4) == null) return Fail("曲线上没有第 4 格的热区");
                    _note = "两脚架在辅助格，曲线当成长枪，指着第 4 格";
                    return true;
                },
                Check = () => GpHitCheck(true)
            });

            MCheck("gp-hitcurve-reset", "拿走两脚架（挪到地面，和战斗中玩家拿出来一样）、曲线不再当长枪：射程上限变回去", () =>
            {
                GunPanel.DevTickLeave();
                GunPanel.DevCurveAsLong = false;
                GameItem bp = GearWindow.ItemIn(GearWindow.FirstUtilitySlot);
                if (bp != null && bp.identifier == Abilities.BipodId) GameBridge.DevToGround(bp);
                GunPanel.DevScanNow();
                GunPanel.Info after = GunPanel.DevInfo;
                bool ok = after != null && after.HitRange == _gpRangeBefore && after.Hit0 != null && after.Hit0.Length == 12;
                return (ok ? "对" : "不对") + "：射程上限 " + (after != null ? after.HitRange : -1) + "（放两脚架之前 " + _gpRangeBefore + "），曲线 " + (after != null && after.Hit0 != null ? after.Hit0.Length : 0) + " 格";
            });


            _steps.Add(new Step
            {
                Slug = "gp-hitcurve-fit", Name = "装一件加精准度的配件，命中曲线画出原线和变高的绿色竖条，指着变得最多的那一格",
                Look = "命中曲线上多一条灰线（装之前的不瞄那条），青色实线在它上面，两条之间一排绿色细竖条；说明框第二行暗字'原 N%'；最高点一个方点、上方'最高 N%'，不出框、不压线、不压标题",
                Stage = () =>
                {
                    if (_gpGun == null || !GunPanel.DevOpen) return Fail("面板没开");
                    GunPanel.DevTickLeave();
                    GunPanel.Info before = GunPanel.DevInfo;
                    if (before == null || before.Hit0 == null) return Fail("没有命中曲线");
                    _gpHitBefore = (int[])before.Hit0.Clone();
                    _gpAccMod = null;
                    var why = new List<string>();
                    foreach (string id in new[] { "rds", "laser2", "match_barrel" })
                    {
                        string w;
                        if (GameBridge.DevFitMod(_gpGun, id, out w)) { _gpAccMod = id; break; }
                        why.Add(id + "：" + w);
                    }
                    if (_gpAccMod == null) return Fail("加精准度的配件都装不上：" + string.Join("；", why.ToArray()));
                    GunPanel.DevScanNow();
                    _gpHitCell = GpMostChanged();
                    if (GunPanel.DevHoverHit(_gpHitCell) == null) return Fail("曲线上没有第 " + _gpHitCell + " 格的热区");
                    _note = "装上 " + _gpAccMod + "，指着第 " + _gpHitCell + " 格";
                    return true;
                },
                Check = () => GpAccNoteCheck(GpHitBaseCheck(true))
            });


            _steps.Add(new Step
            {
                Slug = "gp-hitcurve-unfit", Name = "卸下那件配件，命中曲线变低：原线（装着时）在上、新旧之间橙色竖条",
                Look = "灰线在青色实线上面，两条之间一排橙色细竖条；说明框第二行'原 N%'比第一行的数大",
                Stage = () =>
                {
                    if (_gpGun == null || _gpAccMod == null) return Fail("上一步没装上配件");
                    GunPanel.DevTickLeave();
                    _gpHitFitted = GunPanel.DevInfo != null && GunPanel.DevInfo.Hit0 != null ? (int[])GunPanel.DevInfo.Hit0.Clone() : null;
                    string why;
                    if (!GameBridge.DevStripMod(_gpGun, _gpAccMod, true, out why)) return Fail("卸不下 " + _gpAccMod + "：" + why);
                    GunPanel.DevScanNow();
                    _gpHitCell = GpMostChanged();
                    if (GunPanel.DevHoverHit(_gpHitCell) == null) return Fail("曲线上没有第 " + _gpHitCell + " 格的热区");
                    _note = "卸下 " + _gpAccMod + "，指着第 " + _gpHitCell + " 格";
                    return true;
                },
                Check = () => GpAccNoteCheck(GpHitBaseCheck(false))
            });


            _steps.Add(new Step
            {
                Slug = "gp-fit", Name = "给这把枪装上手枪自动阻铁（pistol_switch：火力涨、可靠性和后坐力控制降）",
                Look = "火力那根条变长：新增的一段亮绿，数字后面绿色 +N；可靠性、后坐力控制两根条变短：少掉的一段橙色，数字后面橙色 -N；最底下'已装配件：手枪自动阻铁'",
                Stage = () =>
                {
                    if (_gpGun == null) return Fail("没有枪");
                    string why;
                    if (!GameBridge.DevFitMod(_gpGun, "pistol_switch", out why)) return Fail("装不上手枪自动阻铁：" + why);
                    _gpFitted = GunPanel.ReadValues(_gpGun);
                    GunPanel.DevScanNow();
                    _note = "装上手枪自动阻铁";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (info == null) return "不对：面板没了";
                    string why;
                    bool vals = GpValuesMatch(info, _gpFitted, out why);
                    bool fireUp = _gpFitted[0] > _gpBefore[0] && info.Rows[0].HasPrev && info.Rows[0].Prev == _gpBefore[0];
                    bool relDown = _gpFitted[2] < _gpBefore[2] && info.Rows[2].HasPrev && info.Rows[2].Prev == _gpBefore[2];
                    bool mods = GameBridge.DevModsOn(_gpGun).Contains("pistol_switch") && info.Mods != Loc.T("nightrun.tip.panel_no_mods");
                    bool ok = vals && fireUp && relDown && mods;
                    return (ok ? "对" : "不对") + "：装之前 " + string.Join("/", System.Array.ConvertAll(_gpBefore, x => x.ToString())) + " → 装之后 " + string.Join("/", System.Array.ConvertAll(_gpFitted, x => x.ToString()))
                         + "；面板 " + GpRows(info) + (vals ? "" : "；条和枪对不上：" + why) + (fireUp ? "" : "；火力没涨或没画变化") + (relDown ? "" : "；可靠性没降或没画变化") + "；配件行：" + info.Mods;
                }
            });


            _steps.Add(new Step
            {
                Slug = "gp-strip", Name = "卸下手枪自动阻铁，面板跟着变回来",
                Look = "火力变回短的、可靠性和后坐力控制变回长的，这一回少掉的一段橙色、多出的一段亮绿；最底下'未装配件'",
                Stage = () =>
                {
                    if (_gpGun == null) return Fail("没有枪");
                    string why;
                    if (!GameBridge.DevStripMod(_gpGun, "pistol_switch", true, out why)) return Fail("卸不下手枪自动阻铁：" + why);
                    GunPanel.DevScanNow();
                    _note = "卸下手枪自动阻铁";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    GunPanel.Info info = GunPanel.DevInfo;
                    string why;
                    bool vals = GpValuesMatch(info, _gpBefore, out why);
                    bool ok = vals && info != null && info.Mods == Loc.T("nightrun.tip.panel_no_mods");
                    return (ok ? "对" : "不对") + "：面板 " + GpRows(info) + (vals ? "，和装之前一样" : "；和装之前对不上：" + why) + "；配件行：" + (info != null ? info.Mods : "（没有面板）");
                }
            });

            MCheck("gp-dismiss", "点面板的 ×：面板收起、改枪窗口照开；关掉窗口再打开，面板又出来（看板 371）", () => GpDismissCheck());

            _steps.Add(new Step
            {
                Slug = "gp-class-sniper", Name = "把这把枪在内存里挂成狙击枪，指着类别标签（看板 550）",
                Look = "标签写'狙击枪'；说明框：火力 C（只决定能否半自动）、精准度 S、后坐力控制 -，下面五条，不出画面",
                Stage = () =>
                {
                    if (_gpGun == null) return Fail("没有枪");
                    _gpGun.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString("sniper"));
                    GunPanel.DevScanNow();
                    string tip = GunPanel.DevHoverClass();
                    if (tip == null || !tip.StartsWith(Loc.T("nightrun.tip.class_name_sniper"))) return Fail("说明不是狙击枪的：" + tip);
                    _note = tip.Replace("\n", " / ");
                    return true;
                },
            });
            foreach (string mark in new[] { "rifle", "mg", "smg" })
            {
                string m = mark;
                _steps.Add(new Step
                {
                    Slug = "gp-class-" + m, Name = "把这把枪在内存里挂成 " + m + "，指着类别标签（看板 550）",
                    Look = "标签和说明框是这一类的，字不出框、不出画面",
                    Stage = () =>
                    {
                        if (_gpGun == null) return Fail("没有枪");
                        _gpGun.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(m));
                        GunPanel.DevScanNow();
                        string tip = GunPanel.DevHoverClass();
                        if (tip == null || !tip.StartsWith(Loc.T("nightrun.tip.class_name_" + m))) return Fail("说明不是 " + m + " 的：" + tip);
                        _note = tip.Replace("\n", " / ");
                        return true;
                    },
                });
            }
            MCheck("gp-class-back", "去掉狙击枪标记，面板变回手枪", () =>
            {
                _gpGun.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(""));
                GunPanel.DevScanNow();
                string tip = GunPanel.DevHoverClass();
                bool ok = tip != null && tip.StartsWith(Loc.T("nightrun.tip.class_name_pistol"));
                GunPanel.DevTickLeave();
                return (ok ? "对" : "不对") + "：" + (tip ?? "没有面板").Split('\n')[0];
            });


            MCheck("gp-close", "关掉改枪窗口，面板跟着没了", () =>
            {
                if (_gpGun == null || _gpGun.contentWindow == null) return "不对：没有枪";
                _gpGun.contentWindow.Hide();
                GunPanel.DevScanNow();
                bool ok = !GunPanel.DevOpen;
                return (ok ? "对" : "不对") + "：改枪窗口已关，面板" + (GunPanel.DevOpen ? "还开着" : "也关了");
            });


            _steps.Add(new Step
            {
                Slug = "gp-smg", Name = "右手换'和平使者'冲锋枪，打开它的改枪窗口，指着火力条 70 那条线",
                Look = "火力条上每级一条竖线，条下小字'每次 6 发'带下一级要多少；第二条线下面出说明框：火力到那个数每次 6 发",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!HoldGun(b, SmgId, "“和平使者”冲锋枪")) return false;

                    _gpSmg = null;
                    foreach (HandOption o in RunSession.DevGuns()) if (o.Item != null && o.Item.identifier == SmgId) _gpSmg = o.Item;
                    if (_gpSmg == null || _gpSmg.contentWindow == null) return Fail("找不到带着的冲锋枪或它没有改枪窗口");
                    _gpSmg.contentWindow.Show();
                    _gpSmg.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    if (GunPanel.DevHoverTick(0, GunGrowth.FireAt(RunSession.Config, RunSession.Config.Class(GunKind.Smg), 2)) == null) return Fail("火力条上没有第二条线的热区");
                    _note = "冲锋枪的改枪窗口，指着火力第二条线";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (info == null || _gpSmg == null || GunPanel.DevItem != _gpSmg) return "不对：冲锋枪的面板没出来";
                    RulesConfig cfg = RunSession.Config;
                    WeaponSpec w = GameBridge.GunSpec(_gpSmg, cfg);
                    int[] v = GunPanel.ReadValues(_gpSmg);
                    GunClassDef smg = cfg.Class(GunKind.Smg);
                    int shots = w != null ? w.ShotsPerAction : -1;
                    int[] ticks = info.Rows[0].Ticks ?? new int[0];
                    var wantTicks = new List<int>();
                    for (int n = 1; GunGrowth.FireAt(cfg, smg, n) <= GunPanel.BarMax; n++) wantTicks.Add(GunGrowth.FireAt(cfg, smg, n));
                    string noteWant = Loc.TN("nightrun.tip.panel_fire", shots, shots)
                        + Loc.T("nightrun.tip.panel_fire_next", GunGrowth.FireAt(cfg, smg, shots - smg.BaseShots + 1), shots + 1);
                    string tip = System.Text.RegularExpressions.Regex.Replace(TipBox.DevLast ?? "", "<[^>]*>", "");
                    string tipWant = Loc.T("nightrun.tip.panel_tick_fire", info.Rows[0].Name, GunGrowth.FireAt(cfg, smg, 2), smg.BaseShots + 2);
                    var bad = new List<string>();
                    if (string.Join(",", System.Array.ConvertAll(ticks, x => x.ToString())) != string.Join(",", wantTicks.ConvertAll(x => x.ToString()).ToArray()))
                        bad.Add("火力条的线是 " + string.Join("/", System.Array.ConvertAll(ticks, x => x.ToString())) + "，预期 " + string.Join("/", wantTicks.ConvertAll(x => x.ToString()).ToArray()));
                    int calc = smg.BaseShots + GunGrowth.FireSteps(cfg, smg, v[0]);
                    if (shots != calc) bad.Add("每次 " + shots + " 发，火力 " + v[0] + " 算出来是 " + calc);
                    if (info.Rows[0].Note != noteWant) bad.Add("小字是 '" + info.Rows[0].Note + "'，预期 '" + noteWant + "'");
                    if (!tip.StartsWith(tipWant)) bad.Add("说明框是 '" + tip.Replace("\n", " / ") + "'，预期开头 '" + tipWant + "'");
                    return (bad.Count == 0 ? "对" : "不对") + "：火力 " + v[0] + "、每次 " + shots + " 发；线 " + string.Join("/", System.Array.ConvertAll(ticks, x => x.ToString()))
                        + "；小字 '" + info.Rows[0].Note + "'；说明框 '" + tip.Replace("\n", " / ") + "'" + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
                }
            });


            MCheck("gp-smg-mag", "冲锋枪改枪窗口开着，装上大容量冲锋枪弹匣：射击预览的发数、弹匣和面板一致（看板 145）", () =>
            {
                Battle b = Cur();
                if (b == null || _gpSmg == null) return "不对：没有对局或冲锋枪";
                HeldItem hand = null;
                foreach (HeldItem h in b.Player.Hands) if (h != null && h.Weapon != null && h.Weapon.Smg) hand = h;
                if (hand == null) return "不对：手上没有冲锋枪";
                int shotsBefore = hand.Weapon.ShotsPerAction, magBefore = hand.Weapon.Magazine, hitBefore = hand.Weapon.HitPct;

                var fitted = new List<string>();
                var skipped = new List<string>();
                foreach (string mod in new[] { "mag_10mm_smg_high", "laser", "compensator", "match_barrel", "internal_springs_improved" })
                {
                    string why;
                    if (GameBridge.DevFitMod(_gpSmg, mod, out why)) fitted.Add(mod); else skipped.Add(mod + "（" + why + "）");
                }
                if (fitted.Count == 0) return "不对：一样配件都装不上：" + string.Join("；", skipped.ToArray());
                bool staleBefore = hand.Weapon.HitPct == hitBefore && hand.Weapon.ShotsPerAction == shotsBefore;
                GunPanel.DevScanNow();
                HeldItem now = null;
                foreach (HeldItem h in b.Player.Hands) if (h != null && h.Weapon != null && h.Weapon.Smg) now = h;
                WeaponSpec fresh = GameBridge.GunSpec(_gpSmg, RunSession.Config);
                GunPanel.Info info = GunPanel.DevInfo;
                var bad = new List<string>();
                if (now == null || fresh == null) return "不对：重画后手上没有冲锋枪或读不出枪";
                int preview = b.ShotsNow(b.Player, now, b.ModeOf(now.Weapon), System.Math.Max(now.Loaded, now.Weapon.Magazine));
                string noteWant = Loc.TN("nightrun.tip.panel_fire", fresh.ShotsPerAction, fresh.ShotsPerAction);
                if (now.Weapon.ShotsPerAction != fresh.ShotsPerAction) bad.Add("手上一次 " + now.Weapon.ShotsPerAction + " 发，枪现在是 " + fresh.ShotsPerAction + " 发");
                if (now.Weapon.Magazine != fresh.Magazine) bad.Add("手上弹匣 " + now.Weapon.Magazine + "，枪现在 " + fresh.Magazine);
                if (fitted.Contains("mag_10mm_smg_high") && fresh.Magazine != 35) bad.Add("装了大容量冲锋枪弹匣，枪现在弹匣 " + fresh.Magazine + "（应是 35）");
                if (now.Weapon.HitPct != fresh.HitPct) bad.Add("手上命中 " + now.Weapon.HitPct + "，枪现在 " + fresh.HitPct);
                if (fresh.HitPct == hitBefore && fresh.ShotsPerAction == shotsBefore && fresh.Magazine == magBefore) bad.Add("装了 " + string.Join("、", fitted.ToArray()) + " 枪的数一样没变，验不到重读");
                if (info == null || info.Rows[0].Note == null || !info.Rows[0].Note.StartsWith(noteWant)) bad.Add("面板火力小字 '" + (info != null ? info.Rows[0].Note : "（没有面板）") + "'，预期开头 '" + noteWant + "'");
                if (preview != fresh.ShotsPerAction) bad.Add("满匣时预览打 " + preview + " 发，面板 " + fresh.ShotsPerAction + " 发");
                foreach (string mod in fitted) { string stripWhy; GameBridge.DevStripMod(_gpSmg, mod, true, out stripWhy); }
                GunPanel.DevScanNow();
                bool back = now.Weapon.Magazine == magBefore && now.Weapon.ShotsPerAction == shotsBefore && now.Weapon.HitPct == hitBefore;
                if (!back) bad.Add("卸下以后手上没变回去：一次 " + now.Weapon.ShotsPerAction + " 发、弹匣 " + now.Weapon.Magazine + "、命中 " + now.Weapon.HitPct + "（装之前 " + shotsBefore + "、" + magBefore + "、" + hitBefore + "）");
                return (bad.Count == 0 ? "对" : "不对") + "：装上 " + string.Join("、", fitted.ToArray()) + (skipped.Count > 0 ? "（装不上 " + string.Join("、", skipped.ToArray()) + "）" : "")
                    + "；装之前一次 " + shotsBefore + " 发、弹匣 " + magBefore + "、命中 " + hitBefore + "（装上、面板没重画时手上" + (staleBefore ? "还是旧的" : "已经变了") + "）；面板重画后一次 "
                    + now.Weapon.ShotsPerAction + " 发、弹匣 " + now.Weapon.Magazine + "、命中 " + now.Weapon.HitPct + "，满匣预览 " + preview + " 发；卸下后" + (back ? "变回去了" : "没变回去")
                    + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
            });

            MCheck("gp-smg-nowindow", "改枪窗口关着装比赛级枪管：手上那把当场认到配件，卸下认到卸了（看板 678）", () =>
            {
                Battle b = Cur();
                if (b == null || _gpSmg == null) return "不对：没有对局或冲锋枪";
                if (_gpSmg.contentWindow != null) _gpSmg.contentWindow.Hide();
                System.Func<GunPart> parts = () =>
                {
                    foreach (HeldItem h in b.Player.Hands) if (h != null && h.Weapon != null && h.Weapon.Smg) return h.Weapon.Parts;
                    return GunPart.None;
                };
                GunPanel.DevScanNow();
                GunPart before = parts();
                string why;
                if (!GameBridge.DevFitMod(_gpSmg, "match_barrel", out why)) return "不对：比赛级枪管装不上：" + why;
                GunPanel.DevScanNow();
                GunPart on = parts();
                string stripWhy;
                GameBridge.DevStripMod(_gpSmg, "match_barrel", true, out stripWhy);
                GunPanel.DevScanNow();
                GunPart off = parts();
                bool ok = (before & GunPart.MatchBarrel) == 0 && (on & GunPart.MatchBarrel) != 0 && (off & GunPart.MatchBarrel) == 0;
                return (ok ? "对" : "不对") + "：手上冲锋枪的配件效果 装之前 " + before + "、装上 " + on + "、卸下 " + off;
            });
            MCheck("gp-smg-close", "关掉冲锋枪的改枪窗口，右手换回巢火（回店那几步用它）", () =>
            {
                if (_gpSmg != null && _gpSmg.contentWindow != null) _gpSmg.contentWindow.Hide();
                Battle b = Cur();
                bool held = b != null && Gun22(b, false);
                GameItem now = GearWindow.ItemIn(1);
                bool same = now == _gpGun;
                if (held && now != null && now.identifier == (_gpGun != null ? _gpGun.identifier : "")) _gpGun = now;
                bool back = held && now != null && now == _gpGun;
                GunPanel.DevScanNow();
                return (back && !GunPanel.DevOpen ? "对" : "不对") + "：面板" + (GunPanel.DevOpen ? "还开着" : "关了") + "；右手" + (back ? "换回了巢火" + (same ? "（同一把）" : "（另一把同型号的）") : "没换回巢火");
            });

            GameItem shotgun = null;

            _steps.Add(new Step
            {
                Slug = "gp-parts", Name = "再装上两脚架、弹药显示器，配件一段写出它们的效果（看板 948）",
                Look = "配件一段只有名字；旁边单开的'效果'小面板里，正常大小的字：冲锋枪自带的几条，'两脚架 = 本回合未移动时…'，'弹药显示器 = 以最后一发…'；射击一段里不再有那几条小灰字特点",
                Stage = () =>
                {

                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!HoldGun(b, "decker_smg", "Decker 冲锋枪")) return false;
                    GameItem gun = null;
                    foreach (HandOption o in RunSession.DevGuns()) if (o.Item != null && o.Item.identifier == "decker_smg") gun = o.Item;
                    if (gun == null) return Fail("找不到带着的冲锋枪");
                    string why;
                    if (!GameBridge.DevFitMod(gun, "bipod", out why)) return Fail("装不上两脚架：" + why);
                    if (!GameBridge.DevFitMod(gun, "ammo_display", out why)) return Fail("装不上弹药显示器：" + why);
                    if (gun.contentWindow != null) { gun.contentWindow.Show(); gun.contentWindow.ToFront(); }
                    GunPanel.DevScanNow();
                    _note = "装上两脚架、弹药显示器";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    GunPanel.Info info = GunPanel.DevInfo;
                    if (info == null) return "不对：面板没了";
                    string all = string.Join(" / ", info.Details.ToArray());
                    bool bip = all.Contains(Loc.T("nightrun.part.bipod")), amm = all.Contains(Loc.T("nightrun.part.ammo_display"));
                    UnityEngine.Rect fx = GunPanel.DevFxRect, p = GunPanel.DevPanelRect;
                    bool fxOk = fx.width > 0f && fx.xMin >= 0f && fx.xMax <= 1920f && fx.yMin >= 0f && fx.yMax <= 1080f && !fx.Overlaps(p);
                    return (bip && amm && fxOk ? "对" : "不对") + "：配件名行 " + info.Mods + "；细项 " + all + (bip ? "" : "；缺两脚架的效果") + (amm ? "" : "；缺弹药显示器的效果")
                        + "；效果小面板 " + fx + (fxOk ? "" : "（没画、出屏或压着属性面板 " + p + "）");
                }
            });

            MCheck("gp-parts-back", "关掉冲锋枪的改枪窗口，右手换回巢火", () =>
            {
                foreach (HandOption o in RunSession.DevGuns())
                    if (o.Item != null && o.Item.identifier == "decker_smg" && o.Item.contentWindow != null) o.Item.contentWindow.Hide();
                Battle b = Cur();
                if (b == null || !Gun22(b, false)) return "不对：换不回手枪";
                GunPanel.DevScanNow();
                return "对：右手换回了手枪，面板" + (GunPanel.DevOpen ? "还开着" : "关了");
            });

            _steps.Add(new Step
            {
                Slug = "gp-class-shotgun", Name = "右手换'壁垒'霰弹枪，打开改枪窗口，指着类别标签（看板 550）",
                Look = "标签'霰弹枪'；说明框六项下面三条：扇形铅弹、火力影响数量、不受贴身闪避影响",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    if (!HoldGun(b, ShotgunId, "“壁垒”霰弹枪")) return false;
                    foreach (HandOption o in RunSession.DevGuns()) if (o.Item != null && o.Item.identifier == ShotgunId) shotgun = o.Item;
                    if (shotgun == null || shotgun.contentWindow == null) return Fail("找不到带着的霰弹枪或它没有改枪窗口");
                    if (_gpSmg != null && _gpSmg.contentWindow != null) _gpSmg.contentWindow.Hide();
                    shotgun.contentWindow.Show();
                    shotgun.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    string tip = GunPanel.DevHoverClass();
                    if (tip == null || !tip.StartsWith(Loc.T("nightrun.tip.class_name_shotgun"))) return Fail("说明不是霰弹枪的：" + tip);
                    _note = tip.Replace("\n", " / ");
                    return true;
                },
            });
            MCheck("gp-class-shotgun-close", "关掉霰弹枪的改枪窗口", () =>
            {
                if (shotgun == null || shotgun.contentWindow == null) return "不对：没有霰弹枪";
                shotgun.contentWindow.Hide();
                GunPanel.DevScanNow();
                return (GunPanel.DevOpen ? "不对：面板还开着" : "对：面板关了");
            });

            _steps.Add(new Step
            {
                Slug = "gp-tip-shotgun", Name = "指着右手的'壁垒'霰弹枪出原版提示框（看板 677）",
                Look = "'[夜行]'一行：4 格命中 18%、伤害 15×9（看板 688）；不出屏、不折行",
                Stage = () =>
                {
                    GnTipOff();
                    if (shotgun == null || GearWindow.ItemIn(1) != shotgun) return Fail("右手不是霰弹枪");
                    return GnTipShow(shotgun);
                },
                Check = () => GnTipCheck(GameBridge.GunTipValues(GameBridge.GunSpec(shotgun, RunSession.Config), RunSession.Config), "60/40/20"),
            });
            SkCheck("gp-tip-shotgun-ap", "上一张的提示框里写着行动点（看板 811）", () =>
            {
                GnTipOff();
                return shotgun == null ? "不对：没有霰弹枪" : GpTipHas(shotgun, GameBridge.ApLines(AttackWays.Gun(RunSession.Config, GameBridge.GunSpec(shotgun, RunSession.Config))));
            });

            GameItem knife = null;
            _steps.Add(new Step
            {
                Slug = "gp-tip-knife", Name = "地面放一把战斗匕首，指着它出原版提示框（看板 811）",
                Look = "'[夜行]'那一行下面一行浅蓝字'轻击 1　重击 2（行动点）'；不出屏、不和别的行叠",
                Stage = () =>
                {
                    GnTipOff();
                    if (knife == null)
                    {
                        knife = GameBridge.DevSpawnFound("combat_knife");
                        if (knife == null) return Fail("匕首生成不出来或地面放不下");
                    }
                    return GnTipShow(knife);
                },
                Check = () => knife == null ? "不对：没有匕首" : _gnTipEl != knife as GameItemElement ? "不对：弹的不是匕首的提示框" : GpTipHas(knife, GameBridge.ApLines(AttackWays.Melee(RunSession.Config, GameBridge.MeleeWeapon(knife, RunSession.Config)))),
            });
            _steps.Add(new Step
            {
                Slug = "gp-route-shotgun", Name = "路线图左栏右手霰弹枪那一行（看板 677）", Pause = 2f,
                Look = "左栏右手那一行末尾'伤害 15×9'，一行放得下、不压别的字",
                Stage = () =>
                {
                    GnTipOff();
                    RunSession.DevAbandonRoom();
                    _roomOk = false;
                    _room = "";
                    return RunSession.DevStage("route", 0) || Fail("摆不出路线图");
                },
                Check = () =>
                {
                    string line = RunSession.DevHandLine(1);
                    return (line.Contains(RunSession.Config.ShotgunPelletDamage + "×9") ? "对：" : "不对：") + line;
                }
            });


            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "gp-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (!RunSession.Active) return true;
                    RunSession.DevHomeDirect();
                    return true;
                }
            });
            _room = "shop";
            _steps.Add(new Step
            {
                Slug = "gp-shop-open", Name = "店里：打开同一把巢火的原版改枪窗口",
                Look = "店里的画面上，改枪窗口旁边出'枪械属性'面板，和夜里那张一样六根条、小字、细项、'未装配件'；面板在屏幕里，不压改枪窗口，也不压店里底部的按钮和右边的栏",
                Stage = () =>
                {
                    bool away = MapUIManager.Instance != null && MapUIManager.Instance.Current != null;
                    if (away || RunSession.Active) return Fail("还没回到店里");
                    if (_gpGun == null || _gpGun.contentWindow == null) return Fail("没有枪");
                    _gpGun.contentWindow.Show();
                    _gpGun.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    _note = _gpGun.name + " 的改枪窗口（店里）";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    if (!GunPanel.DevOpen || GunPanel.DevItem != _gpGun) return "不对：店里面板没出来（窗口开着 " + (_gpGun.contentWindow != null && _gpGun.contentWindow.IsVisible()) + "）";
                    GunPanel.Info info = GunPanel.DevInfo;
                    string why;
                    bool vals = GpValuesMatch(info, GunPanel.ReadValues(_gpGun), out why);
                    UnityEngine.Rect p = GunPanel.DevPanelRect, win = GunPanel.DevWindowRect;
                    bool inside = p.xMin >= 0f && p.yMin >= 0f && p.xMax <= 1920.5f && p.yMax <= 1080.5f;
                    bool overlap = win.width > 1f && p.Overlaps(win);
                    bool ok = vals && inside && !overlap;
                    return (ok ? "对" : "不对") + "：" + GpRows(info) + (vals ? "" : "；条和枪对不上：" + why) + "；面板 " + p + "，改枪窗口 " + win + (inside ? "" : "；面板出屏了") + (overlap ? "；面板压着改枪窗口" : "")
                         + "（压不压店里的按钮看截图）";
                }
            });
            MCheck("gp-shop-dismiss", "店里点面板的 ×，同上（看板 371）", () => GpDismissCheck());
            MCheck("gp-shop-close", "店里关掉改枪窗口，面板跟着没了", () =>
            {
                if (_gpGun == null || _gpGun.contentWindow == null) return "不对：没有枪";
                _gpGun.contentWindow.Hide();
                GunPanel.DevScanNow();
                return GunPanel.DevOpen ? "不对：面板还开着" : "对：面板跟着关了";
            });
        }

        private static string GpDismissCheck()
        {
            if (_gpGun == null || _gpGun.contentWindow == null) return "不对：没有枪";
            GunPanel.DevScanNow();
            bool reachable;
            string click = GunPanel.DevClickClose(out reachable);
            if (click == null) return "不对：面板上没有 ×";
            GunPanel.DevScanNow();
            bool gone = !GunPanel.DevOpen, win = _gpGun.contentWindow.IsVisible();
            _gpGun.contentWindow.Hide();
            GunPanel.DevScanNow();
            _gpGun.contentWindow.Show();
            _gpGun.contentWindow.ToFront();
            GunPanel.DevScanNow();
            bool back = GunPanel.DevOpen;
            return (reachable && gone && win && back ? "对" : "不对") + "：" + click + (reachable ? "（点得到）" : "（被别的东西挡住）")
                 + "；点后面板" + (gone ? "收起" : "还开着") + "、改枪窗口" + (win ? "照开" : "没了") + "；重开窗口后面板" + (back ? "又出来了" : "没出来");
        }


        private static string GpApMissing(GunPanel.Info info, WeaponSpec w)
        {
            if (w == null) return "没有枪";
            var want = new List<string>();
            foreach (AttackWays.Way way in AttackWays.Gun(RunSession.Config, w)) want.Add(GameBridge.ApItem(way));
            want.Add(GameBridge.ApItem("nightrun.tip.ap_reload", w.ReloadCost));
            want.RemoveAll(item => info.ApLine.Contains(item));
            return string.Join("、", want.ToArray());
        }

        private static string GpTipHas(GameItem it, List<string> lines)
        {
            string t = GameBridge.DevTooltipText(it);
            bool ok = lines.Count > 0 && lines.TrueForAll(line => t.Contains(line));
            return (ok ? "对" : "不对") + "：应有 " + string.Join(" / ", lines.ToArray()) + "；提示框夜行段：" + Flat(t);
        }

        private static string _gpTipResult = "";
        private static int _gpRangeBefore;
        private static int[] _gpHitBefore, _gpHitFitted;
        private static string _gpAccMod;
        private static int _gpHitCell;


        private static int GpMostChanged()
        {
            GunPanel.Info info = GunPanel.DevInfo;
            if (info == null || info.Hit0 == null || info.HitBase == null) return 1;
            int best = 0, bd = -1;
            for (int i = 0; i < System.Math.Min(info.Hit0.Length, info.HitBase.Length); i++)
            {
                int d = System.Math.Abs(info.Hit0[i] - info.HitBase[i]);
                if (d > bd) { bd = d; best = i; }
            }
            return best + 1;
        }





        private static string GpHitBaseCheck(bool up)
        {
            string main = GpHitCheck(false, _gpHitCell);
            GunPanel.Info info = GunPanel.DevInfo;
            var bad = new List<string>();
            System.Func<int[], string> J = a => a == null ? "（空）" : string.Join(" ", System.Array.ConvertAll(a, x => x.ToString()));
            int[] wantBase = up ? _gpHitBefore : _gpHitFitted;
            if (info == null || info.HitBase == null) bad.Add("没有原线");
            else
            {
                if (J(info.HitBase) != J(wantBase)) bad.Add("原线 " + J(info.HitBase) + "，预期 " + J(wantBase));
                int better = 0, worse = 0;
                for (int i = 0; i < System.Math.Min(info.Hit0.Length, info.HitBase.Length); i++)
                {
                    if (info.Hit0[i] > info.HitBase[i]) better++;
                    else if (info.Hit0[i] < info.HitBase[i]) worse++;
                }
                if (up ? (better == 0 || worse > 0) : (worse == 0 || better > 0)) bad.Add("变高 " + better + " 格、变低 " + worse + " 格，预期全" + (up ? "高" : "低"));
                if (!up && J(info.Hit0) != J(_gpHitBefore)) bad.Add("卸完曲线 " + J(info.Hit0) + "，没变回装之前 " + J(_gpHitBefore));
            }
            bool mainOk = main.StartsWith("对");
            return (mainOk && bad.Count == 0 ? "对" : "不对") + "：" + (up ? "装上 " : "卸下 ") + _gpAccMod + "，指着第 " + _gpHitCell + " 格；" + main + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
        }


        private static string GpAccNoteCheck(string main)
        {
            GunPanel.Info info = GunPanel.DevInfo;
            string note = info != null ? info.Rows[5].Note : "（没有面板）";
            bool ok = info != null && note.Contains("% → " + info.Gun.HitPct + "%");
            return (ok && main.StartsWith("对") ? "对" : "不对") + "：精准度小字 " + note + "；" + main;
        }





        private static string GpHitCheck(bool asLong, int hoverCell = 0)
        {
            GunPanel.Info info = GunPanel.DevInfo;
            if (info == null || _gpGun == null) return "不对：没有面板";
            RulesConfig cfg = RunSession.Config;
            var bad = new List<string>();
            WeaponSpec w = GameBridge.GunSpec(_gpGun, cfg);
            int live = RunSession.LiveCare(_gpGun);
            if (w != null && live >= 0) w.Care = live;
            bool bipod = (RunSession.PassivesNow() & Passive.Bipod) != 0;
            if (asLong && !bipod) bad.Add("辅助格里没认出两脚架");
            int[] want0 = null, want1 = null;
            if (w != null)
            {
                if (asLong) { w.TwoHanded = true; w.Kind = GunKind.Rifle; }
                want0 = Ballistics.PanelCurve(cfg, w, 0, bipod);
                want1 = Ballistics.PanelCurve(cfg, w, 1, bipod);
            }
            System.Func<int[], string> J = a => a == null ? "（空）" : string.Join(" ", System.Array.ConvertAll(a, x => x.ToString()));
            if (want0 == null || J(want0) != J(info.Hit0) || J(want1) != J(info.Hit1)) bad.Add("面板 " + J(info.Hit0) + " / " + J(info.Hit1) + "，规则 " + J(want0) + " / " + J(want1));

            Battle b = Cur();
            if (!asLong && b != null && w != null && !b.Dark && (b.Player.Passives & Passive.Bipod) == 0)
            {
                int[] bc = b.HitCurve(w, 0);
                if (J(bc) != J(info.Hit0)) bad.Add("战斗里的曲线 " + J(bc) + " 和面板不一样");
            }
            int n = asLong ? 16 : Ballistics.CurveCells(cfg, w);
            if (info.Hit0 == null || info.Hit0.Length != n) bad.Add("曲线 " + (info.Hit0 != null ? info.Hit0.Length : 0) + " 格，预期 " + n);
            if (GunPanel.DevHitCount != n) bad.Add("热区 " + GunPanel.DevHitCount + " 块，预期 " + n);
            if (asLong && info.HitRange != _gpRangeBefore + cfg.BipodRangeBonus) bad.Add("射程上限 " + info.HitRange + "，放两脚架之前 " + _gpRangeBefore + "，预期多 " + cfg.BipodRangeBonus);
            int cell = hoverCell > 0 ? hoverCell : asLong ? 4 : info.HitRange;
            string tip = System.Text.RegularExpressions.Regex.Replace(TipBox.DevLast ?? "", "<[^>]*>", "");
            string tipWant = info.Hit0 != null && cell >= 1 && cell <= info.Hit0.Length
                ? Loc.TN("nightrun.tip.panel_hit_cell", cell, cell, info.Hit0[cell - 1], info.Hit1[cell - 1])
                  + (info.HitBase != null && cell <= info.HitBase.Length ? "\n" + Loc.T("nightrun.tip.panel_hit_old", info.HitBase[cell - 1]) : "")
                  + (cell == info.HitRange ? "\n" + Loc.T("nightrun.tip.panel_hit_best") : "") : "?";
            if (tip != tipWant) bad.Add("说明框 '" + tip.Replace("\n", " / ") + "'，预期 '" + tipWant.Replace("\n", " / ") + "'");

            if (info.Hit0 != null && info.Hit0.Length > 0)
            {
                int best = 0;
                for (int i = 1; i < info.Hit0.Length; i++) if (info.Hit0[i] > info.Hit0[best]) best = i;
                if (GunPanel.DevHitPeakCell != best + 1) bad.Add("最高点标在第 " + GunPanel.DevHitPeakCell + " 格，曲线最大值 " + info.Hit0[best] + "% 在第 " + (best + 1) + " 格");
                UnityEngine.Rect pl = GunPanel.DevHitPeakLabel;
                if (pl.xMin < -0.5f || pl.yMin < 17.5f || pl.yMax > GunPanel.HitCurveH + 0.5f || pl.xMax > GunPanel.PanelW) bad.Add("'最高'那行字出了曲线框或压标题行：" + pl);
            }
            UnityEngine.Vector2 at = TipBox.DevLastAt;
            if (!(at.x >= GunPanel.PanelW - 0.5f || at.x + TipBox.W <= 0.5f)) bad.Add("说明框压在面板上：左上角 " + at);
            UnityEngine.Rect p = GunPanel.DevPanelRect;
            if (p.yMax > 1080.5f || p.yMin < -0.5f) bad.Add("面板出屏：" + p);
            return (bad.Count == 0 ? "对" : "不对") + "：" + (asLong ? "当长枪、两脚架在辅助格" : "手枪") + "，射程上限 " + info.HitRange + "；不瞄 " + J(info.Hit0) + "；瞄准一次 " + J(info.Hit1)
                 + "；原线 " + J(info.HitBase) + "；最高点第 " + GunPanel.DevHitPeakCell + " 格，字 " + GunPanel.DevHitPeakLabel
                 + "；说明框 '" + tip.Replace("\n", " / ") + "'；面板 " + p + (bad.Count == 0 ? "" : "；" + string.Join("；", bad.ToArray()));
        }
    }
}



namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddGunNameSteps()
        {
            SkCheck("gn-names", "原版七把枪：说明框的名字和物品名一致", () =>
            {
                var bad = new List<string>();
                var notes = new List<string>();
                foreach (VanillaGun g in GunMods.Guns)
                {
                    GameItem s = DirectoryMaster.Create<GameItem>(g.Id);
                    if (s == null) { bad.Add(g.Id + " 造不出来"); continue; }
                    string item = s.name, shown = BattleView.DevGunName(g.Id);
                    notes.Add(g.Id + "=" + shown);
                    if (item != shown) bad.Add(g.Id + " 物品名'" + item + "'，说明框'" + shown + "'");
                    s.Destroy();
                }
                return (bad.Count == 0 ? "对" : "不对") + "：" + string.Join("；", notes.ToArray()) + (bad.Count > 0 ? "；" + string.Join("；", bad.ToArray()) : "");
            });
            PeekEnter(ShieldRoom, "两个敌人换原版枪");
            GunNameStep("gn-sentinel", 7, 2, "glock_receiver");
            GunNameStep("gn-shotgun", 7, 3, "shotgun");
        }

        private static void GunNameStep(string slug, int x, int y, string gun)
        {
            _steps.Add(new Step
            {
                Slug = slug, Name = "(" + x + "," + y + ") 的敌人拿 " + gun + "，鼠标指着他",
                Look = "说明框'持有'后面是这把枪的原版物品名，不是'手枪'；字不出框",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    Unit u = At(b, x, y);
                    if (u == null) return Fail("(" + x + "," + y + ") 上没有人，布局变了");
                    u.Gun = HeldItem.Of(GunMods.Spec(gun, new string[0], b.Cfg));
                    u.Gun2 = null;
                    BattleView.DevReset();
                    BattleView.DevHover(x, y);
                    _note = "说明框 '" + BattleView.DevHoverInfo.Replace("\n", " / ") + "'";
                    return true;
                },
                Check = () =>
                {
                    string hover = BattleView.DevHoverInfo;
                    string name = BattleView.DevGunName(gun);
                    bool ok = name != null && hover.Contains(name);
                    return (ok ? "对：" : "不对：") + "要写 " + name + "；说明框 '" + hover.Replace("\n", " / ") + "'";
                }
            });
        }
    }
}



namespace NightRun
{








    internal static partial class DevInspect
    {
        private sealed class GlShot
        {
            public string Label;
            public long Uid;
            public Dictionary<string, string> Parts;
        }

        private static readonly List<GlShot> _glShots = new List<GlShot>();
        private static GameItem _glPanelGun;

        private static string GlTags(GameItem g)
        {
            return string.Join("/", Array.ConvertAll(GunPanel.ReadValues(g), v => v.ToString()))
                + " 大小 " + GameBridge.Tag(g, "GUN_SIZE_TAG") + " 消音 " + GameBridge.Tag(g, "GUN_SUPPRESSED_TAG");
        }

        private static Dictionary<string, string> GlRead(GameItem g)
        {
            var d = new Dictionary<string, string>();
            d["六项当前值"] = GlTags(g);
            GameItemElement el = g as GameItemElement;
            RichText rt = el != null ? el.GetTooltip() : null;
            d["原版提示框"] = rt != null ? Flat(rt.nakedText) : "(没有)";
            d["夜行提示段"] = Flat(GameBridge.DevTooltipText(g));
            WeaponSpec w = GameBridge.GunSpec(g, RunSession.Config);
            d["战斗里的数"] = w == null ? "(读不出)" : "伤害 " + w.Damage + " 命中 " + w.HitPct + " 最远 " + w.RangeMax + " 每格掉 " + w.FalloffPerCell
                + " 一次 " + w.ShotsPerAction + " 发 弹匣 " + w.Magazine + " 枪声 " + w.Noise + " 风格 " + w.Style + " 大小 " + w.Size;
            GunPanel.Info info = GunPanel.Build(g, null);
            var sb = new StringBuilder();
            if (info == null) sb.Append("(读不出)");
            else
            {
                foreach (var r in info.Rows) sb.Append(r.Name).Append(' ').Append(r.Value).Append(' ').Append(r.Note).Append("；");
                foreach (string s in info.Details) sb.Append(s).Append("；");
                if (info.Hit0 != null) sb.Append("不瞄命中 ").Append(string.Join(",", Array.ConvertAll(info.Hit0, v => v.ToString())));
            }
            d["属性面板"] = Flat(sb.ToString());
            return d;
        }

        private static GameItem GlFind(long uid)
        {
            foreach (GameItem it in EmporiumEntry.Instance.GetAllItems())
                if (it != null && it.uniqueId == uid) return it;
            return null;
        }

        private static string GlMake(string label, string id, ItemFeatureList.EquipmentCondition cond, string[] mods, out bool ok)
        {
            ok = false;
            GameItem g = ModHelper.SpawnItem(id);
            if (g == null) return label + "：生成不了 " + id;
            GunHelper.SetEquipmentCondition(g, cond);
            var on = new List<string>();
            foreach (string m in mods)
            {
                PreBuiltItemHelper.FitGunMod(g, m);
                if (GameBridge.HasChild(g, m)) on.Add(m);
            }
            GunHelper.UpdateCurrentGunStats(g);
            GeneralHelper.SetItemOwned(g, true);
            GraphUtils.EmporiumTryAdd(g);
            if (g.parentInventory == null) return label + "：店里放不下";
            var shot = new GlShot { Label = label, Uid = g.uniqueId, Parts = GlRead(g) };
            _glShots.Add(shot);
            ok = on.Count == mods.Length;
            string line = label + "（" + id + "，uid " + g.uniqueId + "，配件 " + (on.Count == 0 ? "无" : string.Join("+", on.ToArray())) + "，装上 " + on.Count + "/" + mods.Length + "）" + shot.Parts["六项当前值"];
            foreach (var kv in shot.Parts) ProbeLog.Line("[巡检·读档枪] 存档前 " + label + " " + kv.Key + "：" + kv.Value);
            return line;
        }

        private static void AddGunLoadSteps(bool reload)
        {
            _room = "gunload";
            KeepAfterLeave = true;

            _steps.Add(new Step
            {
                Slug = "gl-home", Name = "回店（ModHelper.ReturnFromAfterhour(false)；不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) RunSession.DevHomeDirect();
                    return true;
                }
            });

            if (!reload)
            {
                MCheck("gl-save", "店里放几把定了品质、装了配件的枪，记下各处的数，存档", () =>
                {
                    if (RunSession.Active) return "不对：还没回到店里";
                    _glShots.Clear();
                    var seen = new List<string>();
                    bool all = true, ok;
                    seen.Add(GlMake("极佳铁铸10", "heavy_handmade_pistol", ItemFeatureList.EquipmentCondition.Excellent, new[] { "rds" }, out ok)); all &= ok;
                    seen.Add(GlMake("全新哨兵", "glock_receiver", ItemFeatureList.EquipmentCondition.New, new[] { "rds" }, out ok)); all &= ok;
                    seen.Add(GlMake("较差和平使者", "smg", ItemFeatureList.EquipmentCondition.Poor, new[] { "rds" }, out ok)); all &= ok;
                    seen.Add(GlMake("极佳左轮", "revolver", ItemFeatureList.EquipmentCondition.Excellent, new[] { "rds" }, out ok)); all &= ok;
                    seen.Add(GlMake("极佳巢火没配件", "handmade_pistol", ItemFeatureList.EquipmentCondition.Excellent, new string[0], out ok)); all &= ok;

                    seen.Add(GlMake("加长弹匣巡夜人", OwnGuns.Rifle, ItemFeatureList.EquipmentCondition.Good, new[] { OwnMags.Ext }, out ok)); all &= ok;
                    seen.Add(GlMake("弹链箱宵禁", OwnGuns.Mg, ItemFeatureList.EquipmentCondition.Good, new[] { OwnMags.Belt }, out ok)); all &= ok;
                    bool saved;
                    string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·读档枪] " + t), out saved);
                    return (all && saved ? "对" : "不对") + "：" + string.Join("；", seen.ToArray()) + "；存档：" + s;
                });
                return;
            }

            MCheck("gl-loaded", "读档后每把枪的六项当前值、原版提示框、夜行提示段、战斗里的数、属性面板都和存档前一样", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                if (_glShots.Count == 0) return "不对：没有上一组记下的枪（要连着跑 gunload,gunload-reload）";
                bool ok = true;
                var seen = new List<string>();
                foreach (GlShot shot in _glShots)
                {
                    GameItem g = GlFind(shot.Uid);
                    if (g == null) { ok = false; seen.Add(shot.Label + "：读档后找不到"); continue; }
                    Dictionary<string, string> now = GlRead(g);
                    var diff = new List<string>();
                    foreach (var kv in shot.Parts)
                    {
                        ProbeLog.Line("[巡检·读档枪] 读档后 " + shot.Label + " " + kv.Key + "：" + now[kv.Key]);
                        if (now[kv.Key] != kv.Value) diff.Add(kv.Key);
                    }
                    if (diff.Count > 0) ok = false;
                    seen.Add(shot.Label + "：存档前 " + shot.Parts["六项当前值"] + "，读档后 " + now["六项当前值"]
                        + (diff.Count == 0 ? "，各处一样" : "，不一样的：" + string.Join("、", diff.ToArray())));
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", seen.ToArray());
            });

            _steps.Add(new Step
            {
                Slug = "gl-panel", Name = "打开极佳铁铸10 的原版改枪窗口，画出来的属性面板六根条是存档前的数", Shot = true, Pause = 1.5f,
                Stage = () =>
                {
                    if (_glShots.Count == 0) return Fail("没有上一组记下的枪");
                    _glPanelGun = GlFind(_glShots[0].Uid);
                    if (_glPanelGun == null || _glPanelGun.contentWindow == null) return Fail("找不到那把枪或它没有改枪窗口");
                    _glPanelGun.contentWindow.Show();
                    _glPanelGun.contentWindow.ToFront();
                    GunPanel.DevScanNow();
                    _note = "读档后的极佳铁铸10";
                    return true;
                },
                Check = () =>
                {
                    GunPanel.DevScanNow();
                    if (!GunPanel.DevOpen || GunPanel.DevItem != _glPanelGun || GunPanel.DevInfo == null) return "不对：面板没画着这把枪";
                    string drawn = string.Join("/", Array.ConvertAll(GunPanel.DevInfo.Rows, r => r.Value.ToString()));
                    bool ok = _glShots[0].Parts["六项当前值"].StartsWith(drawn + " ");
                    _glPanelGun.contentWindow.Hide();
                    GunPanel.DevScanNow();
                    return (ok ? "对" : "不对") + "：面板画的 " + drawn + "，存档前 " + _glShots[0].Parts["六项当前值"];
                }
            });
        }
    }
}

namespace NightRun
{















    internal static partial class DevInspect
    {

        private static readonly string[] FgVge = { "vge_lineguard", "vge_watchtower", "vge_packhorse", "vge_breakbranch", "vge_escort", "vge_cordon", "vge_hush", "vge_boundary" };
        private static readonly string[] FgGsx = { "gsx_pocket_pistol", "gsx_service_10", "gsx_hand_cannon", "gsx_compact_smg", "gsx_carbine", "gsx_slug_gun", "gsx_gilded_pistol",
            "gsx_malorian", "gsx_snub_revolver", "gsx_five_seven", "gsx_ll_pistol", "gsx_riot_gun" };

        private static List<string> _fgScanGuns;

        private static List<string> FgGunIds()
        {
            var l = new List<string>();
            foreach (WeaponSpec w in GunPool.BareGuns) l.Add(w.Id);
            l.Sort(StringComparer.Ordinal);
            return l;
        }


        private static int FgRecorded()
        {
            ForeignGunCache c = ForeignGunCache.Read();
            return c == null ? 0 : c.Seen.Count;
        }


        private static int FgShopAgain(RulesConfig cfg, Action edit, out int again, out bool same)
        {
            cfg.EnemyForeignGuns = true;
            GameBridge.EnsureForeignGuns(cfg, true);
            string want = FgPoolPrint();
            edit();
            again = GameBridge.DevScanIds().Count - FgRecorded();
            GameBridge.DevPrepareShopScan(false);
            while (GameBridge.BackgroundStep(cfg)) { }
            same = FgPoolPrint() == want;
            return GameBridge.LastForeignScan.Made;
        }


        private static int FgScanTotal(string state)
        {
            int slash = state.IndexOf('/'), comma = state.IndexOf('，');
            return slash < 0 || comma < slash ? -1 : int.Parse(state.Substring(slash + 1, comma - slash - 1));
        }


        private static string FgPoolPrint()
        {
            var l = new List<string>();
            foreach (WeaponSpec w in GunPool.BareGuns)
                l.Add(string.Join(",", new object[] { w.Id, w.Caliber, w.Kind, w.Damage, w.HitPct, w.ShotsPerAction, w.Magazine, w.Noise, w.RangeMax, w.FalloffPerCell, w.JamPermille,
                    w.RecoilReleasePermille, w.Reliability, w.Repairability, w.Style, w.Size, w.Attachments, w.Suppressed, w.TwoHanded, w.Long, w.ReloadCost, w.FreeAims,
                    w.CaliberUnadapted, w.UnderGL, w.TacticalLight, w.RedDot }.Select(x => x.ToString()).ToArray()));
            return string.Join("|", l.ToArray());
        }


        private static string FgGuardBusyId()
        {
            List<WeaponSpec> foreign = GunPool.BareGuns;
            if (foreign.Count > 0) return foreign[0].Id;
            List<string> scan = GameBridge.DevScanIds();
            return scan.Count > 0 ? scan[0] : null;
        }


        private static string FgGuardScan(string stuck, string busy, string gone)
        {
            RulesConfig cfg = RunSession.Config;
            List<string> want = FgGunIds();
            if (gone != null) want.Remove(gone);
            GameBridge.DevWriteForeignGuard(GameBridge.DevForeignGuardSig(), stuck, busy);
            bool ok = true;
            string note = "上上次停在「" + stuck + "」、上次停在 " + busy;
            for (int pass = 1; pass <= 2; pass++)
            {
                GameBridge.EnsureForeignGuns(cfg, true);
                List<string> got = FgGunIds();
                bool same = string.Join(",", got.ToArray()) == string.Join(",", want.ToArray());
                ForeignScanGuard guard = GameBridge.DevReadForeignGuard();
                bool recorded = guard.Busy.Length == 0 && guard.Stuck.Length == 0 && guard.Skip.Count == (gone == null ? 0 : 1) && (gone == null || guard.Skip[0] == gone);
                ok &= same && recorded;
                note += "；第 " + pass + " 遍认出 " + got.Count + " 把（该 " + want.Count + " 把）" + (same ? "" : "，不一样") + "，记录对 " + recorded;
            }
            FgGuardReset(cfg);
            return (ok ? "对" : "不对") + "：" + note + "；已清记录重认";
        }


        private static string FgGuardVanilla()
        {
            RulesConfig cfg = RunSession.Config;
            GameBridge.DevWriteForeignGuard(GameBridge.DevForeignGuardSig(), ForeignScanGuard.FinishMark, ForeignScanGuard.FinishMark);
            GameBridge.EnsureForeignGuns(cfg, true);
            GameBridge.ForeignScanInfo info = GameBridge.LastForeignScan;
            bool first = info != null && info.Made == 0 && info.Guns == 0 && GunPool.BareGuns.Count == 0;
            GameBridge.EnsureForeignGuns(cfg, true);
            info = GameBridge.LastForeignScan;
            bool second = info != null && info.Made == 0 && GunPool.BareGuns.Count == 0;
            float t0 = UnityEngine.Time.realtimeSinceStartup;
            GameBridge.EnsureForeignGuns(cfg);
            float dt = UnityEngine.Time.realtimeSinceStartup - t0;
            bool still = GameBridge.LastForeignScan == info && dt < 0.05f;
            bool ok = first && second && still;
            string note = "第一遍没造样品 " + first + "，第二遍仍没造 " + second + "，进房那下没重认 " + still;
            FgGuardReset(cfg);
            return (ok ? "对" : "不对") + "：" + note + "；已清记录重认";
        }


        private static void FgGuardReset(RulesConfig cfg)
        {
            GameBridge.DevClearForeignGuard();
            GameBridge.EnsureForeignGuns(cfg, true);
        }



        private static Step FmCheck(string slug, string name, params object[] keyThenRounds)
        {
            return new Step
            {
                Slug = slug, Name = name, Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    bool ok = true;
                    var got = new List<string>();
                    for (int i = 0; i + 1 < keyThenRounds.Length; i += 2)
                    {
                        GameItem it = Gn((string)keyThenRounds[i]);
                        WeaponSpec w = it != null ? GameBridge.GunSpec(it, RunSession.Config) : null;
                        int rounds = w != null ? w.Magazine : -1;
                        ok &= rounds == (int)keyThenRounds[i + 1];
                        got.Add(keyThenRounds[i] + " " + rounds + " 发（应 " + keyThenRounds[i + 1] + "）" + (w != null ? " " + w.MagazineSource : ""));
                    }
                    return (ok ? "对" : "不对") + "：" + string.Join("；", got.ToArray());
                }
            };
        }


        private static Step FmHand(string slug, int rounds)
        {
            return new Step
            {
                Slug = slug, Name = "右手弹匣是 " + rounds + " 发", Shot = false,
                Stage = () => true,
                Check = () =>
                {
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    if (h == null || h.Weapon == null) return "不对：右手没有枪";
                    return (h.Weapon.Magazine == rounds && _gnBefore == rounds ? "对" : "不对") + "：" + h.Weapon.Id + " 弹匣 " + h.Weapon.Magazine
                        + "，开枪前 " + _gnBefore + "，手格 '" + BattleView.DevHandText(1) + "'";
                }
            };
        }


        private static bool FmFit(string modId)
        {
            if (!GnReset()) return false;
            GameItem seven = GnSpawn("gsx_five_seven");
            if (seven == null) return Fail("五七没生成（枪匠扩展没启用？）");
            for (int i = 0; i < 3; i++) GnSpawn("small_pistol_ammo", "s22_" + i);
            string why;
            if (!GameBridge.DevFitMod(seven, modId, out why)) return Fail("装不上 " + modId + "：" + why);
            GnReread("五七装 " + modId, "gsx_five_seven");
            return true;
        }

        private static void AddFixedMagSteps()
        {
            _steps.Add(new Step
            {
                Slug = "fm-load", Name = "清空，地面放柳叶刀、五七、堡垒和备弹，重读带着的", Shot = false,
                Stage = () =>
                {
                    if (!GnReset()) return false;
                    foreach (string id in new[] { "gsx_lancet", "gsx_five_seven", "gsx_bastion" })
                        if (GnSpawn(id) == null) return Fail(id + " 没生成（枪匠扩展没启用？）");
                    for (int i = 0; i < 3; i++) { GnSpawn("small_pistol_ammo", "s22_" + i); GnSpawn("gsx_ammo_45", "a45_" + i); }
                    GnReread("固定弹匣三把", "gsx_lancet", "gsx_five_seven", "gsx_bastion");
                    return true;
                }
            });
            _steps.Add(FmCheck("fm-bare", "没装弹匣：柳叶刀 20、五七 20、堡垒 15", "gsx_lancet", 20, "gsx_five_seven", 20, "gsx_bastion", 15));
            ExpEnter("range-half", "固定弹匣的枪开火、换弹");
            foreach (string[] g in new[] { new[] { "gsx_lancet", "20" }, new[] { "gsx_five_seven", "20" }, new[] { "gsx_bastion", "15" } })
            {
                _steps.Add(GnTipStep("fm-tip-" + g[0], g[0], "'[夜行]'那一段写的弹匣是 " + g[1] + " 发"));
                _steps.Add(GnFireStep("fm-fire-" + g[0], g[0]));
                _steps.Add(FmHand("fm-hand-" + g[0], int.Parse(g[1])));
            }
            _steps.Add(new Step { Slug = "fm-small", Name = "五七装 12 发的 .22 弹匣", Shot = false, Stage = () => FmFit("mag_22") });
            _steps.Add(FmCheck("fm-small-check", "装了 12 发的弹匣仍是 20", "gsx_five_seven", 20));
            _steps.Add(new Step { Slug = "fm-ext", Name = "五七装加长 .22 弹匣", Shot = false, Stage = () => FmFit("mag_22_ext") });
            _steps.Add(FmCheck("fm-ext-check", "装了加长弹匣照弹匣 48", "gsx_five_seven", 48));
            ExpEnter("range-half", "装了加长弹匣的五七开火、换弹");
            _steps.Add(GnFireStep("fm-fire-ext", "gsx_five_seven"));
            _steps.Add(FmHand("fm-hand-ext", 48));
        }

        private static void AddForeignGunSteps()
        {
            SkCheck("fg-scan", "认一遍物品目录里别人 mod 的枪：副作用、认出来的名单", () =>
            {
                RulesConfig cfg = RunSession.Config;
                cfg.EnemyForeignGuns = true;
                GameBridge.DevClearForeignGuard();
                int before = -1, after = -1;
                string countError = null;
                try { before = EmporiumEntry.Instance.GetAllItems().Count; } catch (Exception e) { countError = e.GetType().Name + ": " + e.Message; }
                GameBridge.EnsureForeignGuns(cfg, true);
                try { after = EmporiumEntry.Instance.GetAllItems().Count; } catch (Exception e) { countError = e.GetType().Name + ": " + e.Message; }
                GameBridge.ForeignScanInfo info = GameBridge.LastForeignScan;
                if (info == null) return "不对：没有认枪的结果";
                var have = new HashSet<string>();
                foreach (WeaponSpec w in GunPool.BareGuns) have.Add(w.Id);
                var bad = new List<string>();
                var notes = new List<string>();
                foreach (string[] list in new[] { FgVge, FgGsx })
                {
                    string mod = list == FgVge ? "原版枪械拓展" : "枪匠扩展";
                    bool loaded = false;
                    try { loaded = DirectoryMaster.Has<GameItem>(list[0]); }
                    catch (Exception e) { bad.Add(mod + "没查成，问物品目录出错：" + e.GetType().Name + ": " + e.Message); continue; }
                    if (!loaded) { notes.Add(mod + "没启用"); continue; }
                    var missing = new List<string>();
                    foreach (string id in list) if (!have.Contains(id)) missing.Add(id);
                    notes.Add(mod + "启用了，认出 " + (list.Length - missing.Count) + "/" + list.Length);
                    if (missing.Count > 0) bad.Add(mod + "没认出：" + string.Join("、", missing.ToArray()));
                }
                bool anyMod = notes.Exists(s => s.Contains("启用了"));
                if (!anyMod && info.Guns > 0) notes.Add("没启用这两个 mod 也认出了 " + info.Guns + " 把（别的 mod 的）");
                if (info.Ids <= 0) bad.Add("物品目录是空的");
                if (countError != null) bad.Add("店里物品件数没查成：" + countError);
                else if (before != after) bad.Add("店里物品件数变了 " + before + " → " + after);

                notes.Add("唯一编号计数器 " + info.UniqueIdBefore + " → " + info.UniqueIdAfter);
                if (info.UniqueIdAfter - info.UniqueIdBefore > info.Made) bad.Add("唯一编号跳得比样品还多");
                foreach (WeaponSpec w in GunPool.BareGuns) if (w.Id.StartsWith(NightRunMod.Id + ".", StringComparison.Ordinal)) bad.Add("我们自己的 " + w.Id + " 被当成别人的枪");
                foreach (string id in GameBridge.DevCatalogIds())
                    if (id.StartsWith(NightRunMod.Id + ".", StringComparison.Ordinal) && !GameBridge.OwnItem(id)) bad.Add("长夜新建的 " + id + " 不在 GameBridge.OwnItem 的清单里，会被造样品认一遍");
                foreach (string id in ModItems.Registered)
                {
                    GameItem s = null;
                    try { s = DirectoryMaster.Create<GameItem>(id); } catch (Exception e) { bad.Add(id + " 造不出来：" + e.Message); }
                    if (s == null) continue;
                    if (GameBridge.IsGunItem(s) && !GunRegistry.For(cfg).Known(id)) bad.Add("长夜的枪 " + id + " 没登底子、也没登不给敌人（BuiltInMod）");
                    s.Destroy();
                }
                foreach (string e in info.Errors) if (e.Contains("销毁")) { bad.Add("样品销毁出错：" + e); break; }
                foreach (string r in info.Rows) ProbeLog.Line("[别人的枪] " + r);
                _fgScanGuns = FgGunIds();
                return (bad.Count == 0 ? "对" : "不对") + "：物品目录 " + info.Ids + " 个、样品 " + info.Made + " 件（造出错 " + info.Failed + "）、认出别人的枪 " + info.Guns
                    + " 把、普通弹 " + info.Ammo + " 种、用时 " + info.Seconds.ToString("0.00") + " 秒；店里物品 " + before + " → " + after + "；" + string.Join("；", notes.ToArray())
                    + (bad.Count > 0 ? "；" + string.Join("；", bad.ToArray()) : "");
            });

            SkCheck("fg-bg-start", "清掉认过的结果，让店里分帧认从头认一遍", () =>
            {
                ForeignGunScanTicker.DevIgnoreRun = true;
                GameBridge.DevRestartBackgroundScan();
                return "对：已清掉，店里开始分帧认（" + GameBridge.DevScanState + "；" + ForeignGunScanTicker.DevState + "）";
            }, 15f);
            for (int i = 1; i <= 5; i++)
            {
                int k = i;
                SkCheck("fg-bg-wait" + k, "等店里分帧认（第 " + k + " 个 15 秒）", () =>
                    "对：" + (GameBridge.DevBackgroundDone ? "已认完" : GameBridge.DevScanState) + "；" + ForeignGunScanTicker.DevState,
                    GameBridge.DevBackgroundDone ? 0f : 15f);
            }
            SkCheck("fg-bg-done", "店里分帧认完了，认出来的枪和一口气认的一样", () =>
            {
                GameBridge.ForeignScanInfo info = GameBridge.LastForeignScan;
                string state = GameBridge.DevScanState;
                if (!GameBridge.DevBackgroundDone || info == null || info.Frames == 0)
                    return "不对：90 秒还没认完（" + state + "；" + ForeignGunScanTicker.DevState + "）";
                List<string> got = FgGunIds();
                bool same = _fgScanGuns != null && string.Join(",", got.ToArray()) == string.Join(",", _fgScanGuns.ToArray());
                bool destroyErr = info.Errors.Exists(e => e.Contains("销毁"));
                bool ok = same && !destroyErr && info.Frames > 1;
                return (ok ? "对" : "不对") + "：分 " + info.Frames + " 帧认完，造样品共 " + info.Seconds.ToString("0.00") + " 秒，样品 " + info.Made + " 件，认出别人的枪 " + got.Count + " 把"
                    + (same ? "，和一口气认的一样" : "，和一口气认的不一样：分帧 " + string.Join("、", got.ToArray()) + "；一口气 " + (_fgScanGuns != null ? string.Join("、", _fgScanGuns.ToArray()) : "没跑"))
                    + (destroyErr ? "；样品销毁出错" : "");
            });
            SkCheck("fg-room", "店里认完后，进第一间房那一下不再造样品", () =>
            {
                ForeignGunScanTicker.DevIgnoreRun = false;
                GameBridge.ForeignScanInfo before = GameBridge.LastForeignScan;
                float t0 = UnityEngine.Time.realtimeSinceStartup;
                GameBridge.EnsureForeignGuns(RunSession.Config);
                float dt = UnityEngine.Time.realtimeSinceStartup - t0;
                bool same = GameBridge.LastForeignScan == before;
                bool ok = same && dt < 0.05f;
                return (ok ? "对" : "不对") + "：进房那一下用时 " + dt.ToString("0.000") + " 秒" + (same ? "，没有重认" : "，又重认了一遍");
            });

            SkCheck("fg-guard-once", "保底：第一次停在某件（强关游戏也算停），下次照认、它也再试，一把不少", () =>
            {
                string busyId = FgGuardBusyId();
                if (busyId == null) return "不对：没有会被扫描的物品 id";
                return FgGuardScan("", busyId, null);
            });
            SkCheck("fg-guard-other", "保底：两次停在不同的件上，都照认", () => FgGuardScan(ForeignScanGuard.FinishMark, FgGuardBusyId(), null));
            SkCheck("fg-guard-twice", "保底：同一件第二次停住，只跳过它、别的照认；再认一遍仍跳过", () =>
            {
                string busyId = FgGuardBusyId();
                return FgGuardScan(busyId, busyId, busyId);
            });
            SkCheck("fg-guard-finish", "保底：收尾上停住两次，只用原版枪", () => FgGuardVanilla());
            SkCheck("fg-guard-newsig", "保底：签名变了（mod 更新、模组增减），跳过过的也从头照常认全", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GameBridge.DevWriteForeignGuard("别的签名", "", "", ForeignScanGuard.FinishMark);
                GameBridge.EnsureForeignGuns(cfg, true);
                List<string> got = FgGunIds();
                bool same = _fgScanGuns != null && string.Join(",", got.ToArray()) == string.Join(",", _fgScanGuns.ToArray());
                ForeignScanGuard guard = GameBridge.DevReadForeignGuard();
                bool ok = same && guard != null && guard.Skip.Count == 0 && guard.Stuck.Length == 0;
                string note = "别的签名、记着收尾停两次：认出的枪 " + got.Count + " 把" + (same ? "，和 fg-scan 一样" : "，和 fg-scan 不一样") + "；认完后记录跳过 " + (guard != null ? guard.Skip.Count.ToString() : "?") + " 件、stuck「" + (guard != null ? guard.Stuck : "?") + "」";
                FgGuardReset(cfg);
                return (ok ? "对" : "不对") + "：" + note + "；已清记录重认";
            });

            SkCheck("fg-limit", "进房到时间上限叫停：只认到一部分、再进房不接着认、保底记录不算没认完", () =>
            {
                RulesConfig cfg = RunSession.Config;
                ForeignGunScanTicker.DevIgnoreRun = false;
                GameBridge.DevRestartBackgroundScan();
                ForeignGunCache.WriteText("");
                string first, second;
                GameBridge.DevSetRoomScanBudget(0f);
                try
                {
                    GameBridge.EnsureForeignGuns(cfg);
                    first = GameBridge.DevScanState;
                    GameBridge.EnsureForeignGuns(cfg);
                    second = GameBridge.DevScanState;
                }
                finally { GameBridge.DevSetRoomScanBudget(null); }
                ForeignScanGuard guard = GameBridge.DevReadForeignGuard();
                bool ok = !GameBridge.DevBackgroundDone && first.StartsWith("认到 1/", StringComparison.Ordinal) && second == first
                    && guard != null && guard.Busy.Length == 0 && guard.Stuck.Length == 0;
                ForeignGunScanTicker.DevIgnoreRun = true;
                return (ok ? "对" : "不对") + "：第一下 " + first + "；第二下 " + second + "；记录 busy「" + (guard != null ? guard.Busy : "?") + "」stuck「" + (guard != null ? guard.Stuck : "?") + "」";
            });
            for (int i = 1; i <= 5; i++)
            {
                int k = i;
                SkCheck("fg-limit-wait" + k, "叫停后等店里分帧认接着认（第 " + k + " 个 15 秒）", () =>
                    "对：" + (GameBridge.DevBackgroundDone ? "已认完" : GameBridge.DevScanState),
                    GameBridge.DevBackgroundDone ? 0f : 15f);
            }
            SkCheck("fg-limit-done", "叫停后接着认完，认出来的枪和一口气认的一样", () =>
            {
                ForeignGunScanTicker.DevIgnoreRun = false;
                List<string> got = FgGunIds();
                bool same = _fgScanGuns != null && string.Join(",", got.ToArray()) == string.Join(",", _fgScanGuns.ToArray());
                bool ok = GameBridge.DevBackgroundDone && same;
                return (ok ? "对" : "不对") + "：认完 " + GameBridge.DevBackgroundDone + "，认出别人的枪 " + got.Count + " 把" + (same ? "，和一口气认的一样" : "，和一口气认的不一样");
            });

            SkCheck("fg-cache", "刚开游戏就进房：接上存下的结果，和认出来的一样", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GameBridge.EnsureForeignGuns(cfg, true);
                string want = FgPoolPrint(), wantExtras = GameBridge.DevForeignExtras();
                GameBridge.DevForgetScan();
                float t0 = UnityEngine.Time.realtimeSinceStartup;
                GameBridge.EnsureForeignGuns(cfg);
                float dt = UnityEngine.Time.realtimeSinceStartup - t0;
                string got = FgPoolPrint(), gotExtras = GameBridge.DevForeignExtras(), state = GameBridge.DevScanState;
                bool ok = got == want && gotExtras == wantExtras && state == "没有认到一半的";
                string note = "进房那下 " + dt.ToString("0.000") + " 秒，" + state + "，别人的枪 " + GunPool.BareGuns.Count + " 把，枪的数值一样 " + (got == want) + "，普通弹和枪名一样 " + (gotExtras == wantExtras);
                if (!ok) ProbeLog.Line("[别人的枪] 认的：" + want + " ‖ " + wantExtras + " ‖ 存的：" + got + " ‖ " + gotExtras);
                GameBridge.EnsureForeignGuns(cfg, true);
                return (ok ? "对" : "不对") + "：" + note;
            });
            SkCheck("fg-cache-drop", "存的枪现在物品目录里没有了就丢掉；重认后文件改回现在的样子", () =>
            {
                RulesConfig cfg = RunSession.Config;
                string file = ForeignGunCache.ReadText();
                int count = GunPool.BareGuns.Count;
                ForeignGunCache c = ForeignGunCache.Read();
                if (c == null) return "不对：认完没有存下文件";
                c.Guns.Add(new ForeignGunCache.Gun { Id = "gone_mod_gun", Name = "没了的枪", Caliber = 10 });
                c.SaveIfChanged();
                GameBridge.DevForgetScan();
                GameBridge.EnsureForeignGuns(cfg);
                int used = GunPool.BareGuns.Count;
                GameBridge.EnsureForeignGuns(cfg, true);
                bool rewritten = ForeignGunCache.ReadText() == file;
                bool ok = used == count && rewritten;
                return (ok ? "对" : "不对") + "：认出 " + count + " 把，多存一把不存在的后用上 " + used + " 把，重认后文件改回 " + rewritten;
            });
            SkCheck("fg-cache-bad", "文件写了一半：当没有，照常认", () =>
            {
                RulesConfig cfg = RunSession.Config;
                string file = ForeignGunCache.ReadText() ?? "";
                ForeignGunCache.WriteText(file.Substring(0, file.Length / 2));
                GameBridge.DevForgetScan();
                GameBridge.DevSetRoomScanBudget(0f);
                string state;
                try { GameBridge.EnsureForeignGuns(cfg); state = GameBridge.DevScanState; }
                finally { GameBridge.DevSetRoomScanBudget(null); }
                GameBridge.EnsureForeignGuns(cfg, true);
                bool ok = state.StartsWith("认到 1/", StringComparison.Ordinal) && ForeignGunCache.ReadText() == file;
                return (ok ? "对" : "不对") + "：" + state;
            });
            SkCheck("fg-cache-guard", "收尾停住过两次：存的不用，敌人只用原版枪", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GameBridge.DevWriteForeignGuard(GameBridge.DevForeignGuardSig(), "", "", ForeignScanGuard.FinishMark);
                GameBridge.DevForgetScan();
                GameBridge.EnsureForeignGuns(cfg);
                int n = GunPool.BareGuns.Count;
                FgGuardReset(cfg);
                return (n == 0 ? "对" : "不对") + "：别人的枪 " + n + " 把";
            });

            SkCheck("fg-shop-cache", "店里分帧认：记下的不再造，只造子弹这类每次要重读的", () =>
            {
                int again; bool same;
                int made = FgShopAgain(RunSession.Config, () => { }, out again, out same);
                int all = GameBridge.DevScanIds().Count;
                return (made == again && again < all && same ? "对" : "不对") + "：扫描清单 " + all + " 件，没记下的 " + again + " 件，又造了样品 " + made + " 件";
            });

            SkCheck("fg-new-only", "认过的不再造：记录里少一件（等于模组里多了一件没见过的），只多认那一件", () =>
            {
                int again; bool same;
                int made = FgShopAgain(RunSession.Config, () =>
                {
                    var lines = new List<string>((ForeignGunCache.ReadText() ?? "").Split('\n'));
                    lines.RemoveAt(lines.FindLastIndex(l => l.StartsWith("X\t", StringComparison.Ordinal)));
                    ForeignGunCache.WriteText(string.Join("\n", lines.ToArray()));
                }, out again, out same);
                return (made == again && same ? "对" : "不对") + "：没记下的 " + again + " 件，又造了样品 " + made + " 件，枪池和整遍认的一样 " + same;
            });
            SkCheck("fg-mods-changed", "别的模组更新过：记下的枪重读，别的物品不重造", () =>
            {
                int again, guns = 0; bool same;
                int made = FgShopAgain(RunSession.Config, () =>
                {
                    ForeignGunCache c = ForeignGunCache.Read();
                    guns = c.Guns.Count;
                    foreach (ForeignGunCache.Gun g in c.Guns) g.Stats[0] += 10;
                    c.Mods = "old";
                    c.SaveIfChanged();
                }, out again, out same);
                return (guns > 0 && made == again + guns && same ? "对" : "不对") + "：记下的枪 " + guns + " 把，没记下的 " + again + " 件，又造了样品 " + made + " 件，枪池和整遍认的一样 " + same;
            });
            SkCheck("fg-resume", "认到一半退出游戏，下次从记下的后面接着认", () =>
            {
                RulesConfig cfg = RunSession.Config;
                cfg.EnemyForeignGuns = true;
                GameBridge.DevPrepareShopScan(false);
                ForeignGunCache.WriteText("");
                GameBridge.DevSetRoomScanBudget(0.05f);
                string first, next;
                try { GameBridge.EnsureForeignGuns(cfg); first = GameBridge.DevScanState; }
                finally { GameBridge.DevSetRoomScanBudget(null); }
                GameBridge.DevPrepareShopScan(false);
                int saved = FgRecorded();
                GameBridge.BackgroundStep(cfg);
                next = GameBridge.DevScanState;
                GameBridge.EnsureForeignGuns(cfg, true);
                return (saved > 0 && FgScanTotal(next) == FgScanTotal(first) - saved ? "对" : "不对") + "：退出前 " + first + "，记下 " + saved + " 件；回来 " + next;
            });
            SkCheck("fg-slow", "单件超过 30 毫秒：下一帧让着不做，退让完再做；认完日志有最慢 5 件", () =>
            {
                RulesConfig cfg = RunSession.Config;
                cfg.EnemyForeignGuns = true;
                GameBridge.DevPrepareShopScan(true);
                GameBridge.DevSetItemSlow(0.06f);
                string s0, s1, s2;
                bool rest;
                try
                {
                    GameBridge.BackgroundStep(cfg);
                    s0 = GameBridge.DevScanState;
                    rest = GameBridge.DevScanResting;
                    GameBridge.BackgroundStep(cfg);
                    s1 = GameBridge.DevScanState;
                }
                finally { GameBridge.DevSetItemSlow(null); }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                while (GameBridge.DevScanResting && sw.ElapsedMilliseconds < 5000) { }
                GameBridge.BackgroundStep(cfg);
                s2 = GameBridge.DevScanState;
                GameBridge.EnsureForeignGuns(cfg, true);
                string slowest = GameBridge.LastForeignScan != null ? GameBridge.LastForeignScan.Slowest : "";
                bool ok = rest && s0 == s1 && s2 != s1 && slowest.Split('；').Length == 5;
                return (ok ? "对" : "不对") + "：第一帧后 " + s0 + "，退让中 " + rest + "，紧接着一帧 " + s1 + "，等过退让后 " + s2 + "；最慢 5 件：" + slowest;
            });
            SkCheck("fg-pool", "每档抽中别人的枪不超上限，抽出来不装配件", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GunPool pool = GunPool.For(cfg);
                var parts = new List<string>();
                bool ok = true;
                for (int t = 0; t <= 3; t++)
                {
                    double pct = pool.BarePct(t);
                    int n = 2000, hit = 0, modded = 0;
                    for (int i = 0; i < n; i++)
                    {
                        GunPick p = pool.Pick(t, (ulong)(i + 1) * 104729UL);
                        if (p != null && p.Bare) { hit++; if (p.Mods.Length > 0) modded++; }
                    }
                    double real = 100.0 * hit / n;
                    var names = new List<string>();
                    foreach (GunCandidate x in pool.BareIn(t)) names.Add(x.GunId);
                    parts.Add("档 " + t + "：别人的枪 " + names.Count + " 把（" + string.Join("、", names.ToArray()) + "），几率 " + pct.ToString("0.0") + "%，实抽 " + real.ToString("0.0") + "%");
                    if (pct > cfg.GunPoolForeignMaxPct + 1e-9 || Math.Abs(real - pct) > 3 || modded > 0) ok = false;
                }
                return (ok ? "对" : "不对") + "：上限 " + cfg.GunPoolForeignMaxPct + "%；" + string.Join("；", parts.ToArray());
            });
            SkCheck("fg-cartel", "卡特尔拿枪的士兵 400 个种子：全在档 1，拿别人的枪的不超上限", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GunPool pool = GunPool.For(cfg);
                int n = 400, foreign = 0, offTier = 0;
                var seen = new Dictionary<string, int>();
                for (int i = 0; i < n; i++)
                {
                    Unit u = Cartel.Soldier(1, new Pos(0, 0), cfg, true, new Rng((ulong)(i + 11)), (ulong)(i + 1) * 15485863UL);
                    WeaponSpec w = u.Gun.Weapon;
                    if (pool.TierOf(GunPool.Score(w, cfg)) != cfg.CartelGunTier) offTier++;
                    bool f = GunMods.Gun(w.Id) == null;
                    if (f) foreign++;
                    int c;
                    seen.TryGetValue(w.Id, out c);
                    seen[w.Id] = c + 1;
                }
                var mix = new List<string>();
                foreach (KeyValuePair<string, int> kv in seen) mix.Add(kv.Key + " " + kv.Value);
                double real = 100.0 * foreign / n, pct = pool.BarePct(cfg.CartelGunTier);
                bool ok = offTier == 0 && real <= cfg.GunPoolForeignMaxPct + 5 && Math.Abs(real - pct) <= 5;
                return (ok ? "对" : "不对") + "：档 " + cfg.CartelGunTier + " 别人的枪几率 " + pct.ToString("0.0") + "%，400 个拿别人的枪 " + foreign + " 个（" + real.ToString("0.0") + "%），不在档 1 的 " + offTier
                    + " 个；抽到的：" + string.Join("、", mix.ToArray());
            });
            SkCheck("fg-caliber", "认子弹口径时一件出错，后面的照常认", () =>
            {
                RulesConfig cfg = RunSession.Config;
                const int cal = 9258;
                GameItem bad = null, good = null;
                TagSystem badTags = null;
                string badId = null;
                try
                {
                    bad = DirectoryMaster.Create<GameItem>("heavy_pistol_ammo");
                    good = DirectoryMaster.Create<GameItem>("heavy_pistol_ammo");

                    badTags = bad.modifiedState;
                    bad.modifiedState = null;
                    badId = bad.identifier;
                    bad.identifier = null;
                    good.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(cal));
                    good.ModifyTag(GameBridge.CaliberDamageTag, t => t.Enable().SetInt(5));
                    bool throws = false;
                    int key;
                    try { GameBridge.AmmoKeyOf(bad, out key); } catch (Exception) { throws = true; }
                    CaliberStats got = GameBridge.DevLearnCalibers(new List<GameItem> { bad, good }, cal, cfg);
                    string s = "坏的那件" + (throws ? "读着出错" : "没出错（检查没造出坏物品）") + "；排在后面的口径 " + cal + " " + (got != null ? "认到了：" + got : "没认到");
                    return (throws && got != null ? "对：" : "不对：") + s;
                }
                finally
                {
                    if (bad != null)
                    {
                        if (badTags != null) bad.modifiedState = badTags;
                        if (badId != null) bad.identifier = badId;
                        ProbeLog.Try("销毁口径样品", () => bad.Destroy());
                    }
                    if (good != null) ProbeLog.Try("销毁口径样品", () => good.Destroy());
                }
            });
            SkCheck("fg-cal-float", "口径标签（看板 660）：伤害 SetFloat(4.6f) 读成每发 46，SetInt(5) 照旧 50；caliber_recoil 读进每发加水", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GameItem flt = null, whole = null;
                try
                {
                    flt = DirectoryMaster.Create<GameItem>("heavy_pistol_ammo");
                    whole = DirectoryMaster.Create<GameItem>("heavy_pistol_ammo");
                    flt.ModifyTag(GameBridge.CaliberDamageTag, t => t.Enable().SetFloat(4.6f));
                    whole.ModifyTag(GameBridge.CaliberDamageTag, t => t.Enable().SetInt(5));
                    int a = GameBridge.DamageTag(flt), b = GameBridge.DamageTag(whole);

                    const int calR = 9261, calN = 9262;
                    flt.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(calR));
                    flt.ModifyTag(GameBridge.CaliberRecoilTag, t => t.Enable().SetInt(25));
                    whole.ModifyTag("GUN_CALIBER_TAG", t => t.Enable().SetInt(calN));
                    CaliberStats r = GameBridge.DevLearnCalibers(new List<GameItem> { flt }, calR, cfg);
                    CaliberStats n = GameBridge.DevLearnCalibers(new List<GameItem> { whole }, calN, cfg);
                    int rw = r != null ? r.RecoilWater : -1, nw = n != null ? n.RecoilWater : -1;
                    return (a == 46 && b == 50 && rw == 25 && nw == 0 ? "对：" : "不对：") + "SetFloat(4.6f) → " + a + "，SetInt(5) → " + b
                        + "；挂 caliber_recoil 25 → 每发加水 " + rw + "，没挂 → " + nw + "（0 = 照 10 毫米）";
                }
                finally
                {
                    if (flt != null) ProbeLog.Try("销毁口径样品", () => flt.Destroy());
                    if (whole != null) ProbeLog.Try("销毁口径样品", () => whole.Destroy());
                }
            });
            SkCheck("fg-condition", "缴获的原版枪和他在战斗里用的同数（看板 573：贼窝巢火、解放者、铁铸10、装配件的）", () =>
            {
                RulesConfig cfg = RunSession.Config;
                var bad = new List<string>();
                var notes = new List<string>();
                var cases = new List<KeyValuePair<string, string[]>>
                {
                    new KeyValuePair<string, string[]>("handmade_pistol", null),
                    new KeyValuePair<string, string[]>("printed_gun", null),
                    new KeyValuePair<string, string[]>("heavy_handmade_pistol", null),
                    new KeyValuePair<string, string[]>(cfg.CampBossGun, cfg.CampBossGunMods),
                };
                foreach (var c in cases)
                {
                    WeaponSpec his = GunMods.Spec(c.Key, c.Value, cfg);
                    var d = new GunDrop { UnitId = 80, GunLeft = true, GunId = c.Key, Caliber = his.Caliber, Loaded = 1, SpareMags = 0, Mods = c.Value, Care = 1000 };
                    GameItem gun;
                    GameBridge.SpawnCaptureGun(d, cfg, out gun);
                    WeaponSpec back = gun != null ? GameBridge.GunSpec(gun, cfg) : null;
                    string label = c.Key + (c.Value != null ? "+" + string.Join("+", c.Value) : "");
                    if (back == null) bad.Add(label + " 没生成或读不出");
                    else
                    {
                        string got = "伤害 " + back.Damage + " 命中 " + back.HitPct + " 一次 " + back.ShotsPerAction + " 发 弹匣 " + back.Magazine;
                        string want = "伤害 " + his.Damage + " 命中 " + his.HitPct + " 一次 " + his.ShotsPerAction + " 发 弹匣 " + his.Magazine;
                        notes.Add(label + "：" + got);
                        if (got != want) bad.Add(label + " 应 " + want);
                    }
                    if (gun != null) { GameItem x = gun; ProbeLog.Try("销毁缴获样品", () => x.Destroy()); }
                }
                return (bad.Count == 0 ? "对" : "不对") + "：" + string.Join("；", notes.ToArray()) + (bad.Count > 0 ? "；" + string.Join("；", bad.ToArray()) : "");
            });
            SkCheck("fg-capture", "缴获别人的枪连备弹、缴获装了配件的原版枪连配件", () =>
            {
                RulesConfig cfg = RunSession.Config;
                GunPool pool = GunPool.For(cfg);
                var bad = new List<string>();
                var notes = new List<string>();
                var trash = new List<GameItem>();
                try
                {
                    List<WeaponSpec> foreign = GunPool.BareGuns;
                    if (foreign.Count == 0) notes.Add("没有别人的枪，只查原版配件那半");
                    else
                    {

                        var tried = new HashSet<int>();
                        foreach (WeaponSpec w in foreign)
                        {
                            int t = pool.TierOf(GunPool.Score(w, cfg));
                            if (!tried.Add(t)) continue;
                            var d = new GunDrop { UnitId = 90 + t, GunLeft = true, GunId = w.Id, Caliber = w.Caliber, Loaded = 2, SpareMags = 2, Mods = null, Care = 1000 };
                            GameItem gun;
                            List<GameItem> ammo = GameBridge.SpawnCaptureGun(d, cfg, out gun);
                            trash.AddRange(ammo);
                            if (gun != null) trash.Add(gun);
                            WeaponSpec back = gun != null ? GameBridge.GunSpec(gun, cfg) : null;
                            notes.Add(w.Id + "（档 " + t + "，口径 " + w.Caliber + "）：生成 " + (gun != null ? gun.identifier + "「" + gun.name + "」" : "失败") + "，备弹 " + ammo.Count + " 件"
                                + (ammo.Count > 0 ? " " + ammo[0].identifier : ""));
                            if (gun == null || gun.identifier != w.Id) bad.Add(w.Id + " 没生成成那件物品");
                            else if (back == null) bad.Add(w.Id + " 缴获后读不出枪");

                            int want = GameBridge.DevAmmoIdOf(w.Caliber) != null ? 2 : 0;
                            if (ammo.Count != want) bad.Add(w.Id + " 备弹 " + ammo.Count + " 件（应 " + want + " 件）");
                        }
                    }

                    GunPick mp = null;
                    for (int i = 1; i < 500 && mp == null; i++) { GunPick p = pool.Pick(cfg.CartelGunTier, (ulong)i * 31337UL); if (p != null && !p.Bare && p.Mods.Length > 0) mp = p; }
                    if (mp == null) bad.Add("档 1 抽不到装了配件的原版枪");
                    else
                    {
                        var d = new GunDrop { UnitId = 99, GunLeft = true, GunId = mp.GunId, Caliber = mp.Weapon.Caliber, Loaded = 1, SpareMags = 1, Mods = mp.Mods, Care = 1000 };
                        GameItem gun;
                        trash.AddRange(GameBridge.SpawnCaptureGun(d, cfg, out gun));
                        if (gun != null) trash.Add(gun);
                        List<string> on = gun != null ? GameBridge.DevModsOn(gun) : new List<string>();
                        var miss = new List<string>();
                        foreach (string m in mp.Mods) if (!on.Contains(m)) miss.Add(m);
                        notes.Add(mp.GunId + " 装 " + string.Join("+", mp.Mods) + "：缴获后身上 " + string.Join("+", on.ToArray()));
                        if (gun == null) bad.Add(mp.GunId + " 没生成");
                        else if (miss.Count > 0) bad.Add(mp.GunId + " 缺配件 " + string.Join("、", miss.ToArray()));
                    }
                }
                finally
                {
                    foreach (GameItem it in trash) { GameItem x = it; ProbeLog.Try("销毁缴获样品", () => x.Destroy()); }
                }
                foreach (string s in notes) ProbeLog.Line("[别人的枪] " + s);
                return (bad.Count == 0 ? "对" : "不对") + "：" + string.Join("；", notes.ToArray()) + (bad.Count > 0 ? "；" + string.Join("；", bad.ToArray()) : "");
            });
            SkCheck("fg-off", "开关关掉：不扫物品目录，敌人的枪池里没有别人的枪（看板 599；默认开着，看板 600，查完开回去）", () =>
            {
                RulesConfig cfg = RunSession.Config;
                cfg.EnemyForeignGuns = false;
                GameBridge.DevForgetScan();
                GameBridge.EnsureForeignGuns(cfg);
                bool step = GameBridge.BackgroundStep(cfg);
                GunPool pool = GunPool.For(cfg);
                int inPool = 0;
                for (int t = 0; t <= 3; t++) inPool += pool.InTier(t).FindAll(x => x.Bare).Count;
                bool ok = !step && GameBridge.LastForeignScan == null && inPool == 0;
                cfg.EnemyForeignGuns = new RulesConfig().EnemyForeignGuns;
                return (ok ? "对" : "不对") + "：进房那下和店里分帧都没认" + (GameBridge.LastForeignScan == null ? "" : "（实际认了）") + "，池里别人的枪 " + inPool + " 把";
            });
        }
    }
}



namespace NightRun
{










    internal static partial class DevInspect
    {
        private const string BgWall = "gse_w052", BgGate = "gse_w124";
        private static GameItem _bgWall, _bgGate;
        private static string _bgGateName = "";

        private static readonly LayoutEntry BigGunRoom = new LayoutEntry
        {
            Site = LayoutCatalog.ScavSite, Name = "超大枪 · 两个拾荒者", Slug = "biggun-room", Kind = RoomKind.Clear, Danger = 1,
            Layout = new RoomLayout(0,
                "##############",
                "#............#",
                "#.P....b.....#",
                "#......b.....#",
                "#............#",
                "##############")
        };

        private static WeaponSpec BgSpec(string id) { return GunPool.BareGuns.FirstOrDefault(w => w.Id == id); }

        private static void AddBigGunSteps()
        {
            PeekEnter(BigGunRoom, "预览版超大枪：放地面、缴获、拿到手上");
            SkCheck("bg-have", "城墙、铁闸在物品目录里、认进了敌人枪池", () =>
            {
                GameBridge.EnsureForeignGuns(RunSession.Config, true);
                var bad = new List<string>();
                foreach (string id in new[] { BgWall, BgGate })
                {
                    bool has = false;
                    ProbeLog.Try("问物品目录 " + id, () => has = DirectoryMaster.Has<GameItem>(id));
                    if (!has) bad.Add(id + " 不在物品目录里（枪匠拓展预览版没启用？）");
                    else if (BgSpec(id) == null) bad.Add(id + " 没认进枪池");
                }
                return bad.Count == 0 ? "对：两把都认进了枪池" : "不对：" + string.Join("；", bad.ToArray());
            });
            SkCheck("bg-shape", "两把的占格；和地面一样大的空格子收不收（原版规矩）", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                GridShape g = e != null && e.afterhourInventory != null ? e.afterhourInventory.inventoryShape : null;
                if (g == null) return "不对：读不到外出的地面";
                var notes = new List<string> { "地面 " + g.width + "×" + g.height };
                bool any = false;
                foreach (string id in new[] { BgWall, BgGate })
                {
                    GameItem it = GameBridge.DevSpawnLoose(id);
                    if (it == null) { notes.Add(id + " 生成失败"); continue; }
                    try
                    {
                        GridShape s = it.modifiedShape ?? it.shape;
                        var empty = new GameGridInventory(g.width, g.height);
                        int left = GraphUtils.TryAcceptAll(empty, it, -1);
                        bool fits = left <= 0 && it.parentInventory == (GameInventory)empty;
                        any |= fits;
                        notes.Add(id + "「" + it.name + "」" + s.width + "×" + s.height + "，空地面" + (fits ? "收得下" : "收不下"));
                    }
                    finally { GameItem x = it; ProbeLog.Try("销毁样品", () => x.Destroy()); }
                }
                return (any ? "不对：" : "对：") + string.Join("；", notes.ToArray()) + "（预期两把都收不下：比地面宽）";
            });
            _steps.Add(new Step
            {
                Slug = "bg-cap-open", Name = "两个拾荒者一个拿城墙、一个拿铁闸，都倒下、枪必掉，走回入口离开，回到路线图弹缴获窗口",
                Look = "缴获窗口被撑宽，两把长枪都在格子里（盖着'载入中'），窗口没出画面",
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    WeaponSpec wall = BgSpec(BgWall), gate = BgSpec(BgGate);
                    if (wall == null || gate == null) return Fail("枪池里没有城墙或铁闸");
                    List<Unit> men = b.Units.Where(u => !u.IsAlly && !u.Pest).Take(2).ToList();
                    if (men.Count < 2) return Fail("房间里不到两个人");
                    BattleView.DevReset();
                    men[0].Gun = HeldItem.Of(wall); men[1].Gun = HeldItem.Of(gate);
                    foreach (Unit u in men) { u.Gun.Loaded = 1; u.Gun2 = null; u.GunMods = null; u.SpareMags = 1; }
                    DevCmds.DownAll(false);
                    if (men.Any(u => !u.Down)) return Fail("没全倒");
                    foreach (Unit u in men) u.LeavesGun = true;
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();


                    if (b.Player.Pos != _entry)
                    {
                        if (b.UnitAt(_entry) != null) return Fail("入口上站着人");
                        Teleport(b, _entry);
                    }
                    BattleView.DevReset();
                    string why;
                    if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
                    BattleView.DevDo(BattleAction.Leave());
                    BattleView.DevSettle();
                    _roomOk = false;
                    _room = "route";
                    if (!CaptureWindow.IsOpen) return Fail("回到路线图没弹缴获窗口");
                    return true;
                },
                Check = () =>
                {
                    List<GameItem> items = CaptureWindow.DevItems();
                    _bgWall = items.FirstOrDefault(i => i != null && i.identifier == BgWall);
                    _bgGate = items.FirstOrDefault(i => i != null && i.identifier == BgGate);
                    _bgGateName = _bgGate != null ? _bgGate.name : "";
                    bool ok = CaptureWindow.IsOpen && _bgWall != null && _bgGate != null && CaptureWindow.DevNoRoom == 0;
                    return (ok ? "对" : "不对") + "：格子 " + CaptureWindow.DevGridSize + "，城墙在格子里 " + (_bgWall != null) + "、铁闸在格子里 " + (_bgGate != null)
                        + "，格子放不下 " + CaptureWindow.DevNoRoom + " 件；" + string.Join("、", items.Where(i => i != null).Select(i => i.identifier).ToArray());
                }
            });
            Step wait = new Step { Slug = "bg-cap-wait", Name = "等缴获揭晓完（不截图）", Shot = false };
            wait.Stage = () =>
            {
                if (!CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                wait.Pause = CaptureWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(wait);
            _steps.Add(new Step
            {
                Slug = "bg-hand", Name = "两只手腾空，把城墙（双手武器）从缴获窗口拖进右手格",
                Look = "城墙在装备窗口的右手格里，格子跟着枪图变宽、没出画面；缴获窗口里只剩铁闸和弹药",
                Stage = () =>
                {
                    if (_bgWall == null || !CaptureWindow.IsOpen) return Fail("前面没开出带城墙的缴获窗口");

                    for (int h = 0; h < 2; h++)
                    {
                        GameSlotInventory s = GearWindow.DevSlot(h);
                        if (s == null) return Fail("装备窗口没开着");
                        if (s.childItem != null) GameBridge.DevToGround(s.childItem);
                        if (s.childItem != null) return Fail((h == 0 ? "左手" : "右手") + "腾不出来");
                    }
                    int hand = 1;
                    GearWindow.DevSlot(hand).TryAcceptAll(_bgWall);
                    _note = "拖进了" + (hand == 0 ? "左手" : "右手");
                    return true;
                },
                Check = () =>
                {
                    bool inHand = RunSession.DevHandItem(0) == _bgWall || RunSession.DevHandItem(1) == _bgWall;
                    Carried c = RunSession.DevCarried;
                    int at = c != null ? c.OptionOf(_bgWall) : -1;
                    bool ok = inHand && at >= 0 && !CaptureWindow.DevItems().Contains(_bgWall);
                    return (ok ? "对" : "不对") + "：城墙在手上 " + inHand + "（在 " + (GameBridge.WhereIs(_bgWall) ?? "哪儿都不在") + "）；能拿的 #" + at;
                }
            });
            _steps.Add(new Step
            {
                Slug = "bg-cap-close", Name = "关上缴获窗口，铁闸没拿",
                Look = "缴获窗口没了；路线栏最后一句说铁闸怎么了",
                Stage = () =>
                {
                    if (!CaptureWindow.IsOpen) return Fail("缴获窗口没开着");
                    CaptureWindow.Close();
                    return true;
                },
                Check = () =>
                {
                    string note = RunSession.DevNote ?? "";
                    bool onBody = _bgGate != null && DevSpots.StillHere(_bgGate);
                    Carried c = RunSession.DevCarried;
                    bool option = c != null && c.Options.Any(o => o.Item != null && o.Item.identifier == BgGate);
                    _bgRoom = RunSession.DevNodeId;
                    int left = RunSession.DevBigLeftCount(_bgRoom);


                    string want = Loc.T("nightrun.run.capture_too_big", _bgGateName);
                    bool ok = !CaptureWindow.IsOpen && !onBody && !option && left == 1 && RunSession.DevCaptureTooBig == 1 && RunSession.DevCaptureLost == 0
                        && RunSession.DevCaptureGrounded >= 1 && note.EndsWith(want) && !note.Contains(Loc.T("nightrun.run.capture_ground_full")) && !note.Contains("。 ");
                    return (ok ? "对" : "不对") + "：铁闸在身上 " + onBody + "、能拿的里有它 " + option + "、留在 #" + _bgRoom + " 的 " + left + " 件；放到地面 " + RunSession.DevCaptureGrounded + " 件、放不下 "
                        + RunSession.DevCaptureLost + " 件、比地面大 " + RunSession.DevCaptureTooBig + " 件；路线栏最后 '" + note.Replace("\n", " / ") + "'（要以 '" + want + "' 结尾）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "bg-back", Name = "再进那间房（没去过别的房间，不掷），放倒、走回入口离开：铁闸回到缴获窗口",
                Look = "回到路线图弹缴获窗口，铁闸在里面",
                Stage = () =>
                {
                    if (_bgRoom < 0) return Fail("前面没记下铁闸留在哪间");
                    if (CaptureWindow.IsOpen) RunSession.DevCloseCapture();
                    if (!BgReenter()) return false;
                    _bgHere = RunSession.DevBigHereCount;
                    return BgLeaveRoom();
                },
                Check = () =>
                {
                    bool inBox = CaptureWindow.DevItems().Any(i => i != null && i.identifier == BgGate);
                    bool ok = _bgHere == 1 && CaptureWindow.IsOpen && inBox && RunSession.DevBigLeftCount(_bgRoom) == 0;
                    return (ok ? "对" : "不对") + "：进门时等着放进缴获窗口的 " + _bgHere + " 件（要 1）；缴获窗口开着 " + CaptureWindow.IsOpen + "，铁闸在里面 " + inBox
                        + "；#" + _bgRoom + " 还留着 " + RunSession.DevBigLeftCount(_bgRoom) + " 件（要 0）";
                }
            });
            SkCheck("bg-lost", "铁闸再留下、关窗；当作从别的房间回来、几率 100%：进门时掷丢了，战斗记录写一句", () =>
            {
                if (!CaptureWindow.IsOpen) return "不对：缴获窗口没开着";
                CaptureWindow.Close();
                int left = RunSession.DevBigLeftCount(_bgRoom);
                RunSession.DevBigForceRoll = true;
                RunSession.DevBigLossPct = 100;
                if (!BgReenter()) return "不对：" + _why;
                bool lostName = RunSession.DevBigLastLost.Contains(_bgGateName);
                string line = Loc.T("nightrun.log.ground_lost", _bgGateName);
                bool logged = BattleView.DevLogHas(line);
                bool ok = left == 1 && lostName && RunSession.DevBigHereCount == 0 && RunSession.DevBigLeftCount(_bgRoom) == 0 && logged;
                return (ok ? "对" : "不对") + "：关窗后 #" + _bgRoom + " 留着 " + left + " 件（要 1）；进门丢了 " + string.Join("、", RunSession.DevBigLastLost.ToArray())
                    + "；等着放进缴获窗口的 " + RunSession.DevBigHereCount + " 件（要 0）；战斗记录里有'" + line + "' " + logged;
            });
        }

        private static int _bgRoom = -1, _bgHere;


        private static bool BgReenter()
        {
            _roomOk = false;
            BattleView.DevReset();
            if (!RunSession.DevEnterAny(_bgRoom)) return Fail("进不了 #" + _bgRoom);
            Battle b = RunSession.Current;
            if (b == null) return Fail("进了 #" + _bgRoom + " 却没有战斗");
            BattleView.DevSettle();
            _entry = b.Player.Pos;
            _roomOk = true;
            _room = "biggun-room";
            return true;
        }


        private static bool BgLeaveRoom()
        {
            Battle b = Cur();
            if (b == null || !Ready(b)) return false;
            DevCmds.DownAll(false);
            if (b.Player.Pos != _entry)
            {
                if (b.UnitAt(_entry) != null) return Fail("入口上站着人");
                Teleport(b, _entry);
            }
            BattleView.DevReset();
            string why;
            if (!b.CanApply(BattleAction.Leave(), out why)) return Fail("离开不了：" + why);
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            _roomOk = false;
            _room = "route";
            return CaptureWindow.IsOpen || Fail("回到路线图没弹缴获窗口");
        }
    }
}



namespace NightRun
{










    internal static partial class DevInspect
    {
        private static GameItem _abOpen, _abSealed;
        private static int _abBase, _abAfterOpen, _abAfterSealed;
        private static readonly int AbKey = AmmoKeys.Key(10, AmmoKind.Standard);

        private static void AddAmmoBoxSteps()
        {
            ExpEnter("range-half", "盒子里的子弹");
            _steps.Add(new Step
            {
                Slug = "ammobox-hold", Name = "右手拿铁铸10（10mm），背一个小背包，记下现在的 10mm 备弹", Shot = false, Pause = 1f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    BattleView.DevReset();
                    string why;
                    bool held = RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why);
                    for (int k = 0; k < 20 && !held && why.StartsWith("地面放不下"); k++)
                    {
                        string gone;
                        if (!GameBridge.DevMakeRoom(out gone, true)) break;
                        held = RunSession.DevHoldGunId("heavy_handmade_pistol", "铁铸10", out why);
                    }
                    if (!held) return Fail("铁铸10 拿不到右手：" + why);

                    ProbeLog.Line("[开发] ammobox：" + RunSession.DevLoadoutClearGround());
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包槽");
                    if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    {
                        GameItem pack = ModHelper.SpawnItem("backpack_small");
                        if (pack == null) return Fail("backpack_small 生成失败");
                        e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                        if (e.afterhourPocketSlotInvBackpack.childItem != pack) return Fail("小背包背不上");
                    }
                    BattleView.DevRedraw();
                    BattleView.DevSettle();
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    _abBase = AbHave(b);
                    bool ok = h != null && h.Weapon != null && h.Weapon.Caliber == 10;
                    return (ok ? "对" : "不对") + "：右手 " + (h != null && h.Weapon != null ? h.Weapon.Id + " 口径 " + h.Weapon.Caliber : "空") + "；10mm 普通弹备弹 " + _abBase + " 发";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammobox-open", Name = "开着的子弹盒装两份 10mm 普通弹放进背包，等补登", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    _abOpen = AbBox(false);
                    return _abOpen != null || Fail("开着的子弹盒没摆好：" + _abWhy);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    _abAfterOpen = AbHave(b);
                    bool ok = _abAfterOpen > _abBase;
                    return (ok ? "对" : "不对") + "：10mm 普通弹备弹 " + _abBase + " → " + _abAfterOpen + " 发（要多出盒子里那两份）；盒子在 " + GameBridge.DevWhere(_abOpen) + "，里面 " + AbInside(_abOpen);
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammobox-sealed", Name = "再一只子弹盒装两份 10mm 普通弹、打包封上，放进背包：右键就能拆开，不算锁着，照样算进备弹", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    _abSealed = AbBox(true);
                    return _abSealed != null || Fail("封好的子弹盒没摆好：" + _abWhy);
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    _abAfterSealed = AbHave(b);
                    bool locked = DevSpots.LockedShut(_abSealed);
                    bool packed = _abSealed != null && _abSealed.IsTag("AMMO_BOX_PACKAGED_TAG");
                    bool ok = packed && !locked && _abAfterSealed > _abAfterOpen;
                    return (ok ? "对" : "不对") + "：盒子封着 " + packed + "，夜行算锁着 " + locked + "（应为 False）；10mm 普通弹备弹 " + _abAfterOpen + " → " + _abAfterSealed + " 发（要多出这只盒子里那两份）；盒子在 " + GameBridge.DevWhere(_abSealed) + "，里面 " + AbInside(_abSealed);
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammobox-unpack", Name = "夜里把封好的那只拆开（原版右键\"打包\"那一下，AmmoBoxHelper.Unpackage）：已经算过了，不重复算", Shot = false, Pause = 1.5f,
                Stage = () =>
                {
                    if (_abSealed == null) return Fail("没有封好的盒子");
                    AmmoBoxHelper.Unpackage(_abSealed);
                    return true;
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    int now = AbHave(b);
                    bool locked = DevSpots.LockedShut(_abSealed);
                    bool ok = !locked && now == _abAfterSealed;
                    return (ok ? "对" : "不对") + "：拆开后锁着 " + locked + "；10mm 普通弹备弹 " + _abAfterSealed + " → " + now + " 发（应不变，封着时已经算过）";
                }
            });
            _steps.Add(new Step
            {
                Slug = "ammobox-reload", Name = "铁铸10 弹匣打空、行动点补满，点换弹：装得上，备弹少了装进去的那几发", Shot = false, Pause = 0.5f, LogTail = 3,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null) return false;
                    HeldItem h = b.Player.Hands[1];
                    if (h == null) return Fail("右手空了");
                    h.Loaded = 0;
                    b.Player.AP = b.Cfg.ActionPoints;
                    _abBeforeReload = AbHave(b);
                    _abInsideBefore = AbUnits(_abOpen) + AbUnits(_abSealed);
                    string why;
                    bool can = b.CanApply(BattleAction.Reload(1), out why);
                    return BattleView.DevDo(BattleAction.Reload(1)) || Fail("换弹没成（规则说 " + (can ? "能换" : why) + "）");
                },
                Check = () =>
                {
                    Battle b = Cur();
                    if (b == null) return "不对：房间没了";
                    HeldItem h = b.Player.Hands[1];
                    int now = AbHave(b), inside = AbUnits(_abOpen) + AbUnits(_abSealed);

                    bool ok = h != null && h.Loaded > 0 && now == _abBeforeReload - h.Loaded;
                    return (ok ? "对" : "不对") + "：弹匣 " + (h != null ? h.Loaded + "/" + h.Cap : "?") + "；备弹 " + _abBeforeReload + " → " + now + "；两只盒子里的 10mm 普通弹 " + _abInsideBefore + " → " + inside + " 发";
                }
            });
        }

        private static int _abBeforeReload, _abInsideBefore;
        private static string _abWhy = "";

        private static int AbHave(Battle b)
        {
            int n;
            return b != null && b.Player.Ammo != null && b.Player.Ammo.TryGetValue(AbKey, out n) ? n : 0;
        }


        private static GameItem AbBox(bool sealedBox)
        {

            GameItem box = WSpawn("ammo_box");
            if (box == null) { _abWhy = "ammo_box 生成失败"; return null; }
            for (int k = 0; k < 2; k++)
            {
                GameItem ammo = WSpawn("heavy_pistol_ammo");
                if (ammo == null) { _abWhy = "heavy_pistol_ammo 生成失败"; return null; }
                if (GraphUtils.TryAcceptAll(box, ammo, -1) > 0) { _abWhy = "子弹放不进盒子"; ammo.Destroy(); return null; }
            }
            if (sealedBox) AmmoBoxHelper.Package(box);
            if (!GameBridge.DevIntoPack(box)) { _abWhy = "盒子放不进背包"; return null; }
            ProbeLog.Line("[开发] ammobox：" + (sealedBox ? "封好的" : "开着的") + "子弹盒放进背包，里面 " + AbInside(box) + "，锁着 " + DevSpots.LockedShut(box));
            return box;
        }

        private static int AbUnits(GameItem box)
        {
            int n = 0;
            if (box == null) return 0;
            foreach (GameItem it in box.FindAllChildItems())
                if (it != null && it != box && it.identifier == "heavy_pistol_ammo") n += System.Math.Max(1, it.unitCount);
            return n;
        }

        private static string AbInside(GameItem box)
        {
            if (box == null) return "（没有盒子）";
            var parts = new List<string>();
            foreach (GameItem it in box.FindAllChildItems())
                if (it != null && it != box) parts.Add(it.identifier + "×" + System.Math.Max(1, it.unitCount));
            return parts.Count == 0 ? "空" : string.Join("、", parts.ToArray());
        }
    }
}


namespace NightRun
{






    internal static partial class DevInspect
    {
        private static void AddMissingCellSteps()
        {
            _room = "missingcell";
            KeepAfterLeave = false;
            _steps.Add(new Step
            {
                Slug = "mc-board", Name = "目标板：电击枪、能量枪身上没有备用电池时'未携带'列一行'能量电池（武器名）'，口袋放一块电池后不列", Shot = false,
                Look = "目标板右栏'未携带'一节里有'能量电池（武器名）'",
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RunSession.DevCloseCapture();
                    if (!RunSession.DevStage("board", 0)) return Fail("摆不出目标板");
                    RunSession.DevDropCells();
                    return true;
                },
                Check = () =>
                {
                    var parts = new List<string>();
                    bool ok = McOne("tazer", 0, parts);
                    bool vge = false;
                    try { vge = DirectoryMaster.Has<GameItem>("vge_escort"); } catch (Exception) { }
                    if (vge) ok = McOne("vge_escort", 1, parts) && ok;
                    else parts.Add("原版枪械拓展没启用，能量枪没测");
                    return (ok ? "对" : "不对") + "：" + string.Join("；", parts.ToArray());
                }
            });
        }


        private static bool McOne(string id, int slot, List<string> parts)
        {
            string why;
            GameItem w = RunSession.DevSpawnInSlot(id, slot, out why);
            if (w == null) { parts.Add(id + " 放不进手上：" + why); return false; }
            string line = Loc.T("nightrun.board.missing_cell", w.name);
            bool Has(string s) { return Array.IndexOf((s ?? "").Split('｜'), line) >= 0; }
            RunSession.DevShowBoard();
            string none = RunSession.DevMissing;
            GameItem cell = RunSession.DevSpawnInPocket("energy_credit", out why);
            RunSession.DevShowBoard();
            string one = RunSession.DevMissing;
            if (cell != null) cell.Destroy();
            RunSession.DevShowBoard();
            bool ok = Has(none) && cell != null && !Has(one);
            parts.Add(w.name + "：没带电池'" + none + "'；口袋放一块能量电池（" + (cell != null ? "放上了" : why) + "）'" + one + "'" + (ok ? "" : "（不对）"));
            return ok;
        }
    }
}



namespace NightRun
{









    internal static partial class DevInspect
    {
        private static readonly string[] SmokersIds =
        {
            "cig_crimson", "cig_hemingway", "cig_unbranded", "cig_crude", "carton_crimson", "carton_hemingway",
            "packet_red_cigarette", "plastic_bag", "lighter_black", "lighter_case", "ps_lighter", "ps_lighter_case",
            "ps_lighter_gippo_black", "ps_permit_1", "ps_permit_2", "ps_chip_dream", "chip_dream", "ps_powder_naloton", "powder_naloton",
            "dream_dust", "nightmare_cap", "pink_injector", "pure_white_injector", "unlicensed_phagimycin_pill",
            "ps_tobacco_card", "ps_bureau_card", "ps_lucky_card", "ps_collection_book", "collection_book", "ps_lucky_cabinet_portable",
        };

        private static void AddSmokersSteps()
        {
            ExpEnter("range-half", "可能想抽烟的物品进背包");
            _steps.Add(new Step
            {
                Slug = "smokers-pack", Name = "清空地面，背一个大背包", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    ProbeLog.Line("[开发] smokers：" + RunSession.DevLoadoutClearGround());
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包槽");
                    if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    {
                        GameItem pack = ModHelper.SpawnItem("backpack_large");
                        if (pack == null) return Fail("backpack_large 生成失败");
                        e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                        if (e.afterhourPocketSlotInvBackpack.childItem != pack) return Fail("大背包背不上");
                    }
                    return true;
                },
                Check = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                    return (pack != null ? "对" : "不对") + "：背包槽里 " + (pack != null ? pack.identifier : "空");
                }
            });
            _steps.Add(new Step
            {
                Slug = "smokers-each", Name = "可能想抽烟的物品逐件生成到地面，再照玩家拖放往背包里放", Shot = false, Pause = 0.5f,
                Stage = () => true,
                Check = () => SmokersEach()
            });
            AddSmokersBoxSteps();
        }





        private static void AddSmokersBoxSteps()
        {
            LayoutEntry room = LayoutCatalog.All().Where(x => x.Site == LayoutCatalog.DenSite).OrderByDescending(x => BoxLoot.Marks(x.Layout).Count).First();
            ExpEnter(room.Slug, "可能想抽烟的烟从箱子窗口拿");
            Container box = null;
            _steps.Add(new Step
            {
                Slug = "smokers-box-setup", Name = "箱子里换成四份海明威香烟（开着可能想抽烟时生成出来的是它的烟），站到旁边", Shot = false, Pause = 0.8f,
                Stage = () =>
                {
                    Battle b = Cur();
                    if (b == null || !Ready(b)) return false;
                    foreach (Unit u in b.Units) if (!u.IsAlly && !u.Down) u.Mood = Mood.Unaware;
                    box = null;
                    Pos stand = default(Pos);
                    foreach (Container c in b.Containers)
                    {
                        c.Searched = false; c.Emptied = false;
                        Pos s;
                        if (box == null && Beside(b, c.Pos, out s)) { box = c; stand = s; }
                    }
                    if (box == null) return Fail("没有旁边能站的箱子");
                    List<BoxItem> left = RunSession.DevBoxLeft(box.Id);
                    left.Clear();
                    for (int k = 0; k < 4; k++) left.Add(new BoxItem { Id = "packet_red_cigarette", Units = 1 });
                    Teleport(b, stand);
                    BattleView.DevReset();
                    return true;
                },
                Check = () => "对：箱子 " + box.Id + " 里 " + RunSession.DevBoxLeft(box.Id).Count + " 件"
            });
            _steps.Add(new Step
            {
                Slug = "smokers-box-open", Name = "搜开这只箱子", Shot = false, Pause = 0.8f,
                Stage = () => (box != null && BattleView.DevDo(BattleAction.Search(box.Id))) || Fail("搜不了这只箱子"),
                Check = () => (LootWindow.IsOpen ? "对" : "不对") + "：箱子窗口开着 " + LootWindow.IsOpen + "；" + SmokersBoxList()
            });
            Step wait = new Step { Slug = "smokers-box-wait", Name = "等揭晓完", Shot = false };
            wait.Stage = () =>
            {
                if (!LootWindow.IsOpen) return Fail("箱子窗口没开着");
                wait.Pause = LootWindow.DevSecondsLeft + 0.5f;
                return true;
            };
            _steps.Add(wait);
            _steps.Add(new Step
            {
                Slug = "smokers-box-takeall", Name = "背着大背包、口袋空着，点'全部转移'", Shot = false, Pause = 0.5f,
                Stage = () =>
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (e == null || e.afterhourPocketSlotInvBackpack == null) return Fail("没有背包槽");
                    if (e.afterhourPocketSlotInvBackpack.childItem == null)
                    {
                        GameItem pack = ModHelper.SpawnItem("backpack_large");
                        e.afterhourPocketSlotInvBackpack.TryAcceptAll(pack);
                    }
                    if (!LootWindow.IsOpen || LootWindow.DevShown == 0) return Fail("箱子窗口里没有揭晓的东西");
                    ProbeLog.Line("[开发] smokers 拿之前：" + SmokersBoxList());
                    LootWindow.TakeAllNow();
                    return true;
                },
                Check = () => (LootWindow.DevShown == 0 ? "对" : "不对") + "：箱子里还剩 " + LootWindow.DevShown + "；" + SmokersBoxList()
            });
        }


        private static string SmokersBoxList()
        {
            GameGridInventory g = LootWindow.DevGrid;
            if (g == null || g.childItems == null) return "格子里没有东西";
            var sb = new StringBuilder();
            foreach (GameItem it in g.childItems)
            {
                if (it == null) continue;
                sb.Append("\n    · ").Append(it.identifier);
                ProbeLog.Try("看箱子里一件", () =>
                {
                    GridShape s = it.modifiedShape ?? it.shape;
                    sb.Append(' ').Append(s.width).Append('×').Append(s.height)
                      .Append(" 能拿出 ").Append(it.MayRemove())
                      .Append("，在别人的容器里 ").Append(GeneralHelper.IsInsideNonOwnedContainer(it))
                      .Append("，格子锁着 ").Append(it.parentInventory.IsRemoveLocked())
                      .Append("，盖着 ").Append(LootWindow.DevIsCovered(it))
                      .Append("，属于玩家 ").Append(GeneralHelper.IsItemOwned(it)).Append("，编号 ").Append(it.uniqueId);
                });
            }
            return sb.ToString();
        }

        private static string SmokersEach()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            GameItem pack = e != null && e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            if (pack == null) return "不对：背包槽里没有背包";
            var sb = new StringBuilder();
            int made = 0, bad = 0, skipped = 0;

            var ids = new List<string>(SmokersIds);
            try
            {
                List<string> all = DirectoryMaster.GetIdentifierList<GameItem>(null);
                if (all != null)
                    foreach (string x in all)
                        if (x != null && !ids.Contains(x) && (x.StartsWith("ps_") || x.Contains("cig") || x.Contains("carton") || x.Contains("tobacco") || x.Contains("lighter")))
                            ids.Add(x);
            }
            catch (Exception ex) { sb.Append("\n    · 读物品目录出错 ").Append(ex.Message); }
            sb.Append("\n    · 要试的 id ").Append(ids.Count).Append(" 个");
            foreach (string id in ids)
            {
                var before = new HashSet<GameItem>(DevConsole.CarriedItems());
                string put;
                try { put = RunSession.DevLoadoutPut(id, 1, RunSession.DevToGround, false); }
                catch (Exception ex) { put = "出错 " + ex.GetType().Name + ": " + ex.Message; }
                GameItem it = null;
                foreach (GameItem x in DevConsole.CarriedItems()) if (!before.Contains(x) && x.identifier == id) { it = x; break; }
                for (int k = 0; k < 30 && it == null && put != null && put.Contains("放不下"); k++)
                {

                    string gone;
                    if (!GameBridge.DevMakeRoom(out gone, true)) break;
                    before = new HashSet<GameItem>(DevConsole.CarriedItems());
                    try { put = RunSession.DevLoadoutPut(id, 1, RunSession.DevToGround, false); }
                    catch (Exception ex) { put = "出错 " + ex.GetType().Name + ": " + ex.Message; }
                    foreach (GameItem x in DevConsole.CarriedItems()) if (!before.Contains(x) && x.identifier == id) { it = x; break; }
                }

                if (it != null && it.parentInventory != e.afterhourInventory && e.afterhourInventory != null)
                {
                    string gone;
                    if (GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) > 0 && GameBridge.DevMakeRoom(out gone, true))
                        GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1);
                }
                if (it == null) { skipped++; sb.Append("\n    · ").Append(id).Append("：生成不出来（").Append(put).Append("）"); continue; }
                made++;
                string name = "?";
                try { name = it.name; } catch (Exception) { }
                bool machine = false, container = false, owned = false, vanillaOk = false, may = false;
                string type = "?";
                try { machine = it.IsGameItemType("MACHINE"); } catch (Exception) { }
                try { container = it.IsTag("CONTAINER_TAG"); } catch (Exception) { }
                try { owned = GeneralHelper.IsItemOwned(it); } catch (Exception) { }
                try { type = it.itemTypes != null && it.itemTypes.Count > 0 ? string.Join("/", it.itemTypes) : "（无）"; } catch (Exception) { }
                GameInventory inner = null;
                try { inner = pack.contentWindow != null ? FirstInv(pack) : null; } catch (Exception) { }
                try { vanillaOk = inner != null && ContainerHelper.CanContainerStoredItem(it, inner); } catch (Exception ex) { type += "（CanContainerStoredItem 出错 " + ex.Message + "）"; }
                try { may = GeneralHelper.MayPlayerInsertInto(pack); } catch (Exception) { }
                string from = GameBridge.DevWhere(it);
                if (it.parentInventory != e.afterhourInventory)
                {
                    skipped++;
                    sb.Append("\n    · ").Append(id).Append("：没摆到地面上（在 ").Append(from).Append("），不算");
                    continue;
                }
                int left = -1;
                try { left = GraphUtils.TryAcceptAll(pack, it, -1); }
                catch (Exception ex) { sb.Append("\n    · ").Append(id).Append(" TryAcceptAll 出错 ").Append(ex.GetType().Name).Append(": ").Append(ex.Message); }
                string now = GameBridge.DevWhere(it);
                bool inPack = left == 0 && now != from;
                bool wrong = vanillaOk && may && !inPack;
                if (wrong) bad++;
                sb.Append("\n    · ").Append(wrong ? "不对 " : "").Append(id).Append("（").Append(name).Append("）类型 ").Append(type)
                  .Append(machine ? " 机器" : "").Append(container ? " 容器" : "").Append(" 属于玩家 ").Append(owned)
                  .Append("；原版容器规矩 ").Append(vanillaOk ? "收" : "不收").Append("，玩家能往背包放 ").Append(may)
                  .Append("；").Append(from).Append(" → ").Append(now).Append("，剩 ").Append(left).Append(" 份");
                ProbeLog.Line("[开发] smokers " + id + "：原版收 " + vanillaOk + "，放进背包 " + inPack + "，" + from + " → " + now);

                it.Destroy();
            }
            bool ok = made > 0 && bad == 0;
            return (ok ? "对" : "不对") + "：生成 " + made + " 件、生成不出 " + skipped + " 件，原版说收却没放进背包 " + bad + " 件" + sb;
        }


        private static GameInventory FirstInv(GameItem box)
        {
            foreach (GameInventory inv in GraphUtils.FindAllChildrenType<GameInventory>(box.contentWindow)) return inv;
            return null;
        }
    }
}
#endif
