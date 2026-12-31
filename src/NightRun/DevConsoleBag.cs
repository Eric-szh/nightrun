#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{




    internal static class DevConsoleBag
    {







        internal static string Bag(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string what = (r.P(0) ?? "state").Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            switch (what)
            {
                case "state":
                    break;
                case "measure":
                    return Measure(out ok);
                case "collapse":
                case "open":
                {
                    bool sumBtn = BagDock.SummaryButton;
                    BagDock.Mode want = what == "open" ? (sumBtn ? BagDock.Mode.Pinned : BagDock.Mode.Open) : BagDock.Mode.Collapsed;
                    BagDock.Mode now = BagDock.Current;
                    if (now == want) { sb.Append("已经是 ").Append(now).Append("，没按\n"); break; }
                    if (now == BagDock.Mode.Pinned && !sumBtn) { ok = false; sb.Append("现在常驻（结算窗口开着、设置关着或这一晚退回了），按键不响应\n"); break; }
                    string w;
                    ok = KeyBinds.Dispatch(KeyBinds.Bag, "控制台", out w);
                    sb.Append("按了背包（KeyBinds.Dispatch）：").Append(w).Append('\n');
                    break;
                }
                case "close":
                    ok = BagCloseButton.DevClick();
                    sb.Append(ok ? "点了'关闭'按钮（调它自己的 OnClick，约 0.02 秒后走 KeyBinds.Dispatch）\n" : "没有'关闭'按钮（只在背包临时打开、路线图、战斗或目标板开着时有）\n");
                    break;
                case "esc":
                {

                    bool ate = true;
                    if (Counter.IsOpen) Counter.Esc();
                    else ate = BattleView.IsOpen ? BattleView.DevEsc() : BagDock.EscCollapse("控制台 Esc");
                    sb.Append("按了 Esc（开发）：").Append(ate ? "被用掉" : "没用掉（真按键会开原版暂停菜单）").Append('\n');
                    break;
                }
                case "trash":
                {
                    if ((r.P(1) ?? r.Get("value") ?? "").Trim().ToLowerInvariant() != "press") { ok = false; sb.Append("bag trash press（放东西用 move <uid> trash）\n"); break; }
                    string w;
                    ok = TrashWindow.DevPress(out w);
                    sb.Append(w).Append('\n');
                    break;
                }
                case "summaryfit":
                {
                    string v = (r.P(1) ?? r.Get("value") ?? "").Trim().ToLowerInvariant();
                    if (v != "on" && v != "off") { ok = false; sb.Append("bag summaryfit on|off（off = 结算窗口假装放不下；下次画结算窗口时才判，已经开着的先关再开）\n"); break; }
                    BagDock.DevSummaryNoFit = v == "off";
                    sb.Append("结算窗口放得下判断：").Append(v == "off" ? "假装放不下（下次画结算窗口、背包常驻且已摆好时自动收起）" : "照实量").Append('\n');
                    break;
                }
                case "pin":
                    if (!BagDock.Night) { ok = false; sb.Append("不在夜行地点里\n"); break; }
                    if (BagDock.FellBack) { sb.Append("这一晚已经退回常驻了\n"); break; }
                    BagDock.Fallback("控制台 bag pin");
                    sb.Append("走了退回那一段（BagDock.Fallback）：常驻、窗口打开、按钮不显示、画面重排（约 0.02 秒后）\n");
                    break;
                case "setting":
                {
                    string v = r.P(1) ?? r.Get("value");
                    if (v != "0" && v != "1") { ok = false; sb.Append("bag setting 0|1\n"); break; }
                    BagDock.SetSetting(v == "1");
                    sb.Append("夜行时收起背包 = ").Append(v).Append("（和模组设置常开背包点应用同一个 BagDock.SetSetting，写了 options.txt；").Append(ModSettings.DevNote()).Append("）\n");
                    break;
                }
                default:
                    ok = false;
                    return "bag collapse|open|esc|close|pin|state|setting <0|1>|summaryfit on|off（量画面用 measure）";
            }
            sb.Insert(0, Summary() + "\n");
            sb.Append(BagDock.DevState());
            return sb.ToString();
        }





        internal static string Summary()
        {
            PixelWindow bag = BagDock.Bag;
            bool btn = BattleView.IsOpen ? BattleView.DevBagButton : RouteView.IsOpen ? RouteView.DevBagButton : TargetBoard.IsOpen ? TargetBoard.DevBagButton : BagDock.ButtonShown;
            string mode;
            switch (BagDock.Current)
            {
                case BagDock.Mode.Open: mode = "打开，盖在界面上（界面没让位）"; break;
                case BagDock.Mode.Pinned: mode = "常驻，界面让出底部 " + BagDock.BottomReserve(0f).ToString("0.#") + " 高"; break;
                default: mode = "收起"; break;
            }
            string btns = (btn ? "背包" : "") + (btn && BagCloseButton.Shown ? "、" : "") + (BagCloseButton.Shown ? "关闭" : "");
            return "背包：" + mode
                + "｜装备栏：" + (GearWindow.DevShown ? "显示" : "收起") + GearWindow.DevRect()
                + "｜按钮：" + (btns == "" ? "无" : btns)
                + "｜设置'夜行时收起背包'：" + (BagDock.Setting ? "开" : "关")
                + (BagDock.FellBack ? "（退回了：" + BagDock.DevFallbackWhy + "）" : "");
        }








        internal static string ModCfg(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string what = (r.P(0) ?? "state").Trim().ToLowerInvariant();
            string v = r.P(1) ?? r.Get("value");
            switch (what)
            {
                case "state": break;
                case "skip":
                    if (v != "0" && v != "1") { ok = false; return "modcfg skip 0|1"; }
                    ok = ModSettings.DevSetSkip(v == "1");
                    if (!ok) return "模组设置没登记上（见 log）";
                    break;
                case "gunpanel":
                    if (v != "0" && v != "1") { ok = false; return "modcfg gunpanel 0|1"; }
                    ok = ModSettings.DevSetGunPanel(v == "1");
                    if (!ok) return "模组设置没登记上（见 log）";
                    break;
                case "shoulder":
                    if (v != "0" && v != "1") { ok = false; return "modcfg shoulder 0|1"; }
                    ok = ModSettings.DevSetShoulder(v == "1");
                    if (!ok) return "模组设置没登记上（见 log）";
                    break;
                case "burst":
                    if (v != "0" && v != "1") { ok = false; return "modcfg burst 0|1"; }
                    ok = ModSettings.DevSetStartBurst(v == "1");
                    if (!ok) return "模组设置没登记上（见 log）";
                    break;
                case "reset":
                    ok = ModSettings.DevResetGear();
                    if (!ok) return "模组设置没登记上（见 log）";
                    return "装备窗口位置已重置（记着的位置 " + (GearDrag.DevPos.HasValue ? GearDrag.DevPos.Value.ToString() : "无") + "）\n";
                case "keepbag":
                    if (v != "0" && v != "1") { ok = false; return "modcfg keepbag 0|1"; }
                    BagDock.SetSetting(v != "1");
                    break;
                case "pin":
                    string v2 = r.P(2);
                    if ((v != "0" && v != "1") || (v2 != "0" && v2 != "1")) { ok = false; return "modcfg pin 0|1 0|1"; }
                    ok = ModSettings.DevSetPinDetail(v == "1", v2 == "1") != null;
                    if (!ok) return "模组设置没登记上（见 log）";
                    break;
                case "open":
                    LoadedMod me = null;
                    foreach (LoadedMod m in ModLoader.Mods) if (m != null && m.Manifest != null && m.Manifest.ID == NightRunMod.Id) me = m;
                    ok = me != null && ModConfigWindow.Open(me) != null;
                    ProbeLog.Line("[模组设置] 控制台打开设置窗口：" + (ok ? "开了" : "没开成"));
                    if (!ok) return "设置窗口建不出来";
                    break;
                default:
                    ok = false;
                    return "modcfg state|burst <0|1>|skip <0|1>|keepbag <0|1>|pin <0|1> <0|1>|open";
            }
            return "模组设置：" + ModSettings.DevNote() + "｜options.txt 收起背包 " + (BagDock.Setting ? "开" : "关") + "\n";
        }

        internal static string Home(out bool ok)
        {
            ok = true;
            var sb = new StringBuilder();
            sb.Append("回店提示条最近一次：").Append(HomeReturn.DevLastLines.Count == 0 ? "（没有）" : string.Join(" / ", HomeReturn.DevLastLines.ToArray())).Append('\n');
            List<string> pend = HomeReturn.DevPending();
            sb.Append("还没弹的：").Append(pend.Count == 0 ? "（没有）" : string.Join(" / ", pend.ToArray())).Append('\n');
            sb.Append("记着原处的：").Append(HomeReturn.DevSpotCount).Append(" 件\n");
            sb.Append("目标板未携带：").Append(RunSession.DevMissing == "" ? "（带齐了，没画）" : RunSession.DevMissing).Append('\n');
            PlayerStore ps = PlayerStore.Instance;
            sb.Append("可外出：").Append(ps != null ? ps.visitLeftTonight : -1).Append(" 次（原版 visitLeftTonight）；")
              .Append(CompatTransitQuota.Describe()).Append('\n');
            return sb.ToString();
        }



        private const string FillBig = "nuts_metal";
        private const string FillSmall = "fanta_pill";
        private static readonly List<GameItem> _fillBig = new List<GameItem>();
        private static readonly List<GameItem> _fillSmall = new List<GameItem>();






        internal static string FillStore(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string a = (r.P(0) ?? r.Get("leave") ?? "").Trim().ToLowerInvariant();
            if (a == "clear")
            {
                int n = 0;
                foreach (GameItem it in _fillBig) if (DestroyFill(it)) n++;
                foreach (GameItem it in _fillSmall) if (DestroyFill(it)) n++;
                _fillBig.Clear(); _fillSmall.Clear();
                ProbeLog.Line("[控制台] fillstore clear：删了 " + n + " 件");
                ok = true;
                return "cleared=" + n;
            }
            if (a == "spots")
            {
                string rep = HomeReturn.DevOccupy(FillBig, _fillBig);
                ProbeLog.Line("[控制台] fillstore spots：" + rep.Replace("\n", "；"));
                ok = true;
                return rep.TrimEnd('\n');
            }
            bool all = false;
            string a2 = (r.P(1) ?? "").Trim().ToLowerInvariant();
            if (a == "all") { all = true; a = a2; }
            else if (a2 == "all") all = true;
            int leave = 0;
            if (a != "" && (!int.TryParse(a, out leave) || leave < 0)) return "用法：fillstore [all] [留空格数] | fillstore spots | fillstore clear";
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "没有 EmporiumEntry（要在店里或夜行里）";
            var sb = new StringBuilder();
            FillOne(sb, "后台柜台", s => GraphUtils.TryAcceptAll(e.backInvinvElement, s, -1), leave);
            FillOne(sb, "主库存", s => GraphUtils.TryAcceptAll(e.invElement, s, -1), leave);
            FillOne(sb, "展示柜", s => GraphUtils.TryAcceptAll(e.showcaseElement, s, -1), leave);
            int bays = 0;
            foreach (GameItem bay in new List<GameItem>(e.GetAllOwnedItemsShallow(false)))
            {
                if (bay == null || !bay.IsGameItemType("STORAGE")) continue;
                GameItem b = bay;
                bays++;
                FillOne(sb, "储藏区 " + b.name + "（" + b.identifier + "）", s => GraphUtils.TryAcceptAll(b, s, -1), leave);
            }
            if (bays == 0) sb.Append("储藏区：店里没有储藏区容器\n");
            if (all) FillAllOthers(sb, e, leave);
            ProbeLog.Line("[控制台] fillstore leave=" + leave + "：" + sb.ToString().Replace("\n", "；"));
            ok = true;
            return sb.ToString().TrimEnd('\n');
        }





        private static void FillAllOthers(StringBuilder sb, EmporiumEntry e, int leave)
        {
            var seen = new List<GameInventory>();
            seen.Add((GameInventory)e.backInvinvElement); seen.Add((GameInventory)e.invElement); seen.Add((GameInventory)e.showcaseElement);
            var cands = new List<GameInventory>();
            foreach (GameItem it in new List<GameItem>(e.GetAllOwnedItems(false, false)))
                if (it != null && it.parentInventory != null) cands.Add(it.parentInventory);
            cands.AddRange(HomeReturn.DevSpotInvs());
            GameItem carried = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
            int n = 0;
            foreach (GameInventory inv in cands)
            {
                if (inv == null || seen.Contains(inv)) continue;
                seen.Add(inv);
                if (inv == (GameInventory)e.afterhourPocketSlotInvBackpack || inv == (GameInventory)e.afterhourPocketSlotInvLeft || inv == (GameInventory)e.afterhourPocketSlotInvRight) continue;
                GameItem owner = inv.GetParentItem();
                if (owner == null) continue;
                if (owner.IsGameItemType("STORAGE")) continue;
                if (owner == carried) continue;
                if (DevSpots.InsideGear(owner)) continue;
                GameInventory g = inv;
                n++;
                FillOne(sb, "其他容器 " + owner.name + "（" + owner.identifier + "）", s => GraphUtils.TryAcceptAll(g, s, -1), leave);
            }
            if (n == 0) sb.Append("其他容器：没数到\n");
        }








        internal static string Store(ConsoleRequest r, out bool ok)
        {
            ok = false;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "没有 EmporiumEntry（要在店里）";
            if (RunSession.Active) return "在夜行里，回店再说";
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            if (sub == "space")
            {
                ok = true;
                string sp = StoreSpace(e);
                ProbeLog.Line("[控制台] store space：" + sp.Replace("\n", "；"));
                return sp;
            }
            if (sub != "clear") return "用法：store space | store clear [dry=1] [inv=main,back,showcase] [drop=片段,…] [keep=片段,…]";
            bool dry = r.Flag("dry", false);
            string[] drop = SplitList(r.Get("drop")), keep = SplitList(r.Get("keep"));
            string[] names = SplitList(r.Get("inv"));
            if (names.Length == 0) names = new[] { "main" };
            var targets = new List<KeyValuePair<string, GameInventory>>();
            foreach (string n in names)
            {
                if (n == "main") targets.Add(new KeyValuePair<string, GameInventory>("主库存", (GameInventory)e.invElement));
                else if (n == "back") targets.Add(new KeyValuePair<string, GameInventory>("后台柜台", (GameInventory)e.backInvinvElement));
                else if (n == "showcase") targets.Add(new KeyValuePair<string, GameInventory>("展示柜", (GameInventory)e.showcaseElement));
                else return "inv= 只认 main、back、showcase（不认识：" + n + "）";
            }
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, GameInventory> t in targets)
            {
                var gone = new List<string>();
                var stay = new List<string>();
                foreach (GameItem it in new List<GameItem>(t.Value.childItems))
                {
                    if (it == null) continue;
                    string id = it.identifier;
                    int inside = 0;
                    foreach (GameItem c in it.FindAllChildItems()) if (c != null) inside++;
                    bool remove = !Matches(id, keep) && (Matches(id, drop)
                        || (inside == 0 && !it.IsGameItemType("STORAGE") && !it.IsGameItemType("WEAPON") && id.IndexOf("backpack", StringComparison.OrdinalIgnoreCase) < 0));
                    string label = id + (inside > 0 ? "（里面 " + inside + " 件）" : "");
                    if (!remove) { stay.Add(label); continue; }
                    gone.Add(label);
                    if (!dry) it.Destroy();
                }
                sb.Append(t.Key).Append(dry ? "：会删 " : "：删了 ").Append(gone.Count).Append(" 件 ").Append(string.Join(" ", gone.ToArray()))
                  .Append("\n  留下 ").Append(stay.Count).Append(" 件 ").Append(string.Join(" ", stay.ToArray())).Append('\n');
            }
            if (!dry) sb.Append(StoreSpace(e));
            ok = true;
            ProbeLog.Line("[控制台] store clear" + (dry ? " dry=1" : "") + "：" + sb.ToString().Replace("\n", "；"));
            return sb.ToString().TrimEnd('\n');
        }

        private static string[] SplitList(string s)
        {
            var res = new List<string>();
            foreach (string x in (s ?? "").Split(new[] { ',', '，' }, StringSplitOptions.RemoveEmptyEntries))
                if (x.Trim().Length > 0) res.Add(x.Trim().ToLowerInvariant());
            return res.ToArray();
        }

        private static bool Matches(string id, string[] parts)
        {
            foreach (string p in parts) if (id.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static string StoreSpace(EmporiumEntry e)
        {
            var sb = new StringBuilder();
            var probes = new List<GameItem>();
            try
            {
                GameItem bay = ModHelper.SpawnItem("storage_bay");
                if (bay != null) { probes.Add(bay); GraphUtils.TryAcceptAll(e.invElement, bay, -1); }
                bool bayIn = bay != null && bay.parentInventory != null;
                sb.Append("主库存：").Append(bayIn ? "放下一个储藏区后，" : "!!储藏区放不进；").Append("还放得下中背包 ").Append(ProbeFit(probes, s => GraphUtils.TryAcceptAll(e.invElement, s, -1))).Append(" 个\n");
                sb.Append("后台柜台：放得下中背包 ").Append(ProbeFit(probes, s => GraphUtils.TryAcceptAll(e.backInvinvElement, s, -1))).Append(" 个\n");
                sb.Append("展示柜：放得下中背包 ").Append(ProbeFit(probes, s => GraphUtils.TryAcceptAll(e.showcaseElement, s, -1))).Append(" 个\n");
            }
            finally
            {
                foreach (GameItem p in probes) if (p != null) p.Destroy();
            }
            return sb.ToString();
        }


        private static int ProbeFit(List<GameItem> probes, Action<GameItem> put)
        {
            int n = 0;
            for (int i = 0; i < 20; i++)
            {
                GameItem b = ModHelper.SpawnItem("backpack_medium");
                if (b == null) break;
                probes.Add(b);
                put(b);
                if (b.parentInventory == null) break;
                n++;
            }
            return n;
        }

        private static bool DestroyFill(GameItem it)
        {
            try { if (it != null && it.parentInventory != null) { it.Destroy(); return true; } }
            catch (Exception ex) { ProbeLog.Line("[控制台] fillstore 删 " + (it != null ? it.identifier : "?") + " 出错：" + ex.GetType().Name + ": " + ex.Message); }
            return false;
        }

        private static void FillOne(StringBuilder sb, string label, Action<GameItem> put, int leave)
        {
            int big = 0, small = 0;
            var mine = new List<GameItem>();
            string stop = "";
            for (int i = 0; i < 1200; i++)
            {
                GameItem f = ModHelper.SpawnItem(FillBig);
                if (f == null) { stop = "（" + FillBig + " 生成失败）"; break; }
                put(f);
                if (f.parentInventory == null) { f.Destroy(); break; }
                _fillBig.Add(f); big++;
            }
            for (int i = 0; i < 4000; i++)
            {
                GameItem f = ModHelper.SpawnItem(FillSmall);
                if (f == null) { stop = "（" + FillSmall + " 生成失败）"; break; }
                put(f);
                if (f.parentInventory == null)
                {
                    if (f.unitCount <= 0) { small++; continue; }
                    f.Destroy(); break;
                }
                _fillSmall.Add(f); mine.Add(f); small++;
            }
            int freed = 0;
            for (int i = mine.Count - 1; i >= 0 && freed < leave; i--)
                if (DestroyFill(mine[i])) { _fillSmall.Remove(mine[i]); freed++; }
            sb.Append(label).Append("：塞了 ").Append(big).Append(" 件 2×2 + ").Append(small - freed).Append(" 件 1×1，留出空格 ").Append(freed);
            if (freed < leave) sb.Append("（要留 ").Append(leave).Append("，1×1 不够删）");
            sb.Append(stop).Append('\n');
        }












        private static string ShelfTake(ConsoleRequest r, out bool ok)
        {
            ok = false;
            if (!StoreShelf.IsOpen) return "库存窗口没开（shelf open）";
            string who = r.Get("item") ?? r.Get("uid") ?? r.P(1);
            string to = (r.Get("to") ?? r.P(2) ?? "").Trim();
            if (string.IsNullOrEmpty(who) || to.Length == 0) return "用法：shelf take <uid或物品id> <去处：左手 右手 护甲 辅助 口袋1 口袋2 背包 地面>";
            GameItem it = null;
            int uid;
            bool isUid = int.TryParse(who, out uid);
            foreach (GameItem g in StoreShelf.DevItems())
                if (g != null && (isUid ? g.uniqueId == uid : g.identifier == who)) { it = g; break; }
            if (it == null && !isUid)
                foreach (GameItem g in StoreShelf.DevItems())
                    if (g != null && g.identifier != null && g.identifier.IndexOf(who, StringComparison.OrdinalIgnoreCase) >= 0) { it = g; break; }
            if (it == null) return "库存窗口里没有 " + who + "（shelf state 看窗口里的东西；只认窗口当前这一页）";
            switch (to)
            {
                case "左手": to = "gear.left"; break;
                case "右手": to = "gear.right"; break;
                case "护甲": to = "gear.armor1"; break;
                case "辅助": to = "gear.util1"; break;
            }
            var mv = new ConsoleRequest { Seq = r.Seq, Cmd = "move" };
            mv.Pos.Add(it.uniqueId.ToString());
            mv.Pos.Add(to);
            bool restricted = StoreShelf.DevIsRestricted(it);
            string hintBefore = StoreShelf.DevHint;
            string body = DevConsoleUi.MoveCore(mv, out ok, true);
            string hint = StoreShelf.DevHint;
            ProbeLog.Line("[控制台] shelf take " + it.identifier + "（uniqueId " + it.uniqueId + "）→ " + to + "：" + (ok ? "收下了" : "没成") + "；提示=" + hint);
            return (ok ? "收下了" : "没成") + "：" + it.identifier + "（uid " + it.uniqueId + "，库存来的=" + (restricted ? 1 : 0) + "）→ " + to
                + "\n拒收提示条：" +(string.IsNullOrEmpty(hint) ? "（空）" : hint) + (hint != hintBefore ? "（这次新弹的）" : "")
                + "\n" + body;
        }

        internal static string Shelf(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string what = (r.P(0) ?? "state").Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            switch (what)
            {
                case "state": break;
                case "open":
                    if (!TargetBoard.IsOpen) { ok = false; return "目标板没开（库存只在目标板上开）"; }
                    if (StoreShelf.IsOpen) { sb.Append("库存窗口已经开着，没点\n"); break; }
                    RunSession.OpenShelf();
                    ok = StoreShelf.IsOpen;
                    sb.Append(ok ? "点了'库存'（RunSession.OpenShelf）\n" : "点了'库存'，没打开（见 log）\n");
                    break;
                case "close":
                    if (!StoreShelf.IsOpen) { sb.Append("库存窗口没开，没点\n"); break; }
                    RunSession.DevCloseShelf();
                    ok = !StoreShelf.IsOpen;
                    sb.Append(ok ? "点了'关闭库存'（和按钮同一个 CloseShelf）\n" : "点了'关闭库存'，没关上\n");
                    break;
                case "take":
                    return ShelfTake(r, out ok);
                default:
                    ok = false;
                    return "shelf open|close|state|take <uid或物品id> <去处>";
            }
            PixelWindow w = StoreShelf.DevWindow, bag;
            string above = "-";
            if (StoreShelf.IsOpen && w != null && w.rectTransform != null && BagDock.ShownBag(out bag))
                above = w.rectTransform.anchoredPosition.y - w.heightPixels >= bag.rectTransform.anchoredPosition.y - 0.5f ? "1" : "0";
            string head = "库存窗口：" + (StoreShelf.IsOpen ? "开着" + (above == "1" ? "，在背包窗口上面" : above == "0" ? "，和背包窗口叠了" : "") : "没开")
                + "｜目标板：" + (!TargetBoard.IsOpen ? "没开" : TargetBoard.DevShown ? "显示" : "让位（藏着）") + "｜" + Summary();
            sb.Insert(0, head + "\n");
            sb.Append("shelf.open=").Append(StoreShelf.IsOpen ? "1" : "0").Append(" board_shown=").Append(TargetBoard.DevShown ? "1" : "0").Append(" above=").Append(above)
              .Append(" where=").Append(StoreShelf.Describe().Replace(' ', '_')).Append('\n');
            if (StoreShelf.IsOpen)
            {
                sb.Append("shelf.wrapped=").Append(StoreShelf.DevWrapped)
                  .Append(" hint=").Append(StoreShelf.DevHint.Replace(' ', '_')).Append('\n');
                var ids = new List<string>();
                foreach (GameItem it in StoreShelf.DevItems()) if (it != null) ids.Add(it.identifier + (it.unitCount > 1 ? "×" + it.unitCount : ""));
                sb.Append("shelf.items=").Append(string.Join(",", ids.ToArray())).Append('\n');
            }
            sb.Append(BagDock.DevState());
            return sb.ToString();
        }










        internal static string Measure(out bool ok)
        {
            ok = true;
            var sb = new StringBuilder();
            var flags = new List<string>();
            string line;
            bool battle = BattleView.IsOpen, bottomOk = false, aspEq = false;
            float aspX = 0f, aspY = 0f;
            if (battle)
            {
                bool a = AreaOk(out line);
                sb.Append(line).Append('\n');
                flags.Add("area=" + (a ? "1" : "0"));
                flags.Add("cell=" + BattleView.DevCell.ToString(System.Globalization.CultureInfo.InvariantCulture));
                bool b = BottomsOk(out line);
                bottomOk = b;
                sb.Append(line).Append('\n');
                flags.Add("bottom=" + (b ? "1" : "0"));
                bool lk = LeftOk(BattleView.DevMapSlab, "地图底板", out line);
                sb.Append(line).Append('\n');
                flags.Add("left=" + (lk ? "1" : "0"));
            }
            else
            {
                flags.Add("area=-");
                flags.Add("bottom=-");
            }
            if (RouteView.IsOpen)
            {
                float want = RouteWanted();
                bool rk = Mathf.Abs(RouteView.DevBuiltH - want) < 0.5f;
                sb.Append("左边窗口内容高 ").Append(RouteView.DevBuiltH).Append("（收起、临时打开时该 ").Append(want).Append("）\n");
                flags.Add("route=" + (rk ? "1" : "0"));
                bool lk = LeftOk(RouteView.DevLeftSlab, "路线图左窗", out line);
                sb.Append(line).Append('\n');
                flags.Add("left=" + (lk ? "1" : "0"));
            }
            else flags.Add("route=-");
            bool clear;
            string ov = BagDock.DevOverlap(out clear);
            sb.Append(ov.TrimEnd('\n')).Append('\n');
            flags.Add("clear=" + (clear ? "1" : "0"));
            if (BagCloseButton.Shown)
            {
                bool c = CloseOk(out line);
                sb.Append(line).Append('\n');
                flags.Add("close=" + (c ? "1" : "0"));
            }
            else flags.Add("close=-");
            if (RouteView.IsOpen)
            {
                bool eq; float rx, ry;
                sb.Append("路线图 ").Append(RouteMap.DevLine).Append("；").Append(RouteMap.DevAspect(out eq, out rx, out ry)).Append('\n');
                flags.Add("aspect=" + (eq ? "1" : "0"));
                aspEq = eq; aspX = rx; aspY = ry;
            }
            else flags.Add("aspect=-");
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            bool board = TargetBoard.IsOpen && !battle && !RouteView.IsOpen, boardClear = false;
            if (board)
            {

                sb.Append("目标板 ").Append(TargetBoard.DevLayout).Append('\n');
                string scr = TargetBoard.DevScreen(out boardClear);
                sb.Append(scr).Append('\n');
                flags.Add("board=" + (TargetBoard.DevFits ? "1" : "0"));
                flags.Add("board_k=" + TargetBoard.DevScale.ToString("0.###", ci));
                flags.Add("board_clear=" + (BagDock.Reserving ? (boardClear ? "1" : "0") : "-"));
            }
            else flags.Add("board=-");
            sb.Append("判定 ").Append(string.Join(" ", flags.ToArray()));

            string head;
            if (battle)
                head = "战斗：地图区域 " + BattleView.DevAreaLine + "，格子 " + BattleView.DevCell.ToString(ci) + "，" + (bottomOk ? "底边对齐" : "底边没对齐") + "，和背包" + (clear ? "不叠" : "叠");
            else if (RouteView.IsOpen)
                head = "路线图：左窗高 " + RouteView.DevBuiltH.ToString("0.#", ci) + "，地铁图等比 " + ((aspX + aspY) / 2f).ToString("0.###", ci)
                    + "（横 " + aspX.ToString("0.###", ci) + "、竖 " + aspY.ToString("0.###", ci) + "，" + (aspEq ? "相等" : "不等") + "）";
            else if (board)
                head = "目标板：" + TargetBoard.DevScaleLine + "，" + (TargetBoard.DevFits ? "内容装得下、不压背包" : "内容超出或压住背包")
                    + "，背包" + (BagDock.Current == BagDock.Mode.Pinned ? "常驻" + (boardClear ? "、在目标板下面不叠" : "、和目标板叠了") : BagDock.Current == BagDock.Mode.Open ? "临时打开、盖在上面" : "收起");
            else
                head = "没有目标板、路线图或战斗画面";
            return head + "\n" + sb;
        }






        internal static bool CloseOk(out string line)
        {
            line = "";
            PixelWindow bag = BagDock.Bag;
            GameObject btn = BagCloseButton.DevButtonObject;
            if (bag == null || bag.rectTransform == null || btn == null) { line = "量不到外出窗口或关闭按钮"; return false; }
            RectTransform rt = bag.rectTransform;
            Canvas c = rt.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
            Vector2 tl = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(Vector3.zero));
            Vector2 br = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new Vector3(bag.widthPixels, -bag.heightPixels, 0f)));
            float bagRight = Mathf.Max(tl.x, br.x), bagBottom = Screen.height - Mathf.Min(tl.y, br.y), bagTop = Screen.height - Mathf.Max(tl.y, br.y);
            var corners = new Vector3[4];
            ((RectTransform)btn.transform).GetWorldCorners(corners);
            Canvas bc = btn.GetComponentInParent<Canvas>();
            Camera bcam = bc != null && bc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? bc.rootCanvas.worldCamera : null;
            Vector2 b0 = RectTransformUtility.WorldToScreenPoint(bcam, corners[0]), b2 = RectTransformUtility.WorldToScreenPoint(bcam, corners[2]);
            float left = Mathf.Min(b0.x, b2.x), bottom = Screen.height - Mathf.Min(b0.y, b2.y);
            bool beside = left >= bagRight - 1f && left - bagRight <= 12f && Mathf.Abs(bottom - bagBottom) <= 2f;
            bool above = bottom <= bagTop + 1f;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = (b0 + b2) / 2f }, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            bool onTop = top != null && (top == btn || top.transform.IsChildOf(btn.transform));
            line = "关闭按钮左边 " + Mathf.Round(left) + "、底边 " + Mathf.Round(bottom) + "；外出窗口右边 " + Mathf.Round(bagRight) + "、底边 " + Mathf.Round(bagBottom) + "、顶边 " + Mathf.Round(bagTop) + "（屏幕像素）"
                + (beside ? "，在外出窗口右边、底边对齐" : above ? "，在外出窗口上面" : "，位置不对") + "；按钮中心最上层 " + (top != null ? DevLayoutExport.DevPath(top.transform, 2) : "什么都没有") + (onTop ? "（是按钮）" : "（不是按钮）");
            return (beside || above) && onTop;
        }






        internal static string RouteMapCmd(ConsoleRequest r, out bool ok)
        {
            ok = true;
            if (!RouteView.IsOpen) { ok = false; return "路线图没开"; }
            string what = (r.P(0) ?? "state").Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            float f;
            switch (what)
            {
                case "state": break;
                case "demo":
                    return RouteMap.DevDemo(r.P(1) ?? "", out ok);
                case "targets":
                    return RouteMap.DevTargetsOnScreen();
                case "force":
                    if (!float.TryParse(r.P(1) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) { ok = false; return "routemap force <比例，0 关>"; }
                    RouteMap.DevForceScale = f;
                    RouteView.Redraw();
                    sb.Append("比例下限改成 ").Append(f > 0f ? f.ToString("0.###") : "默认").Append("，重画了\n");
                    break;
                case "pan":
                {
                    float dx, dy;
                    if (!float.TryParse(r.P(1) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dx)
                        || !float.TryParse(r.P(2) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dy)) { ok = false; return "routemap pan <dx> <dy>（设计单位，图往右、往下为正）"; }
                    if (!RouteMap.Pannable) { ok = false; sb.Append("放得下，不平移\n"); break; }
                    Vector2 before = RouteMap.DevPan;
                    RouteMap.PanBy(dx, dy);
                    sb.Append("平移：镜头 ").Append(before).Append(" → ").Append(RouteMap.DevPan).Append('\n');
                    break;
                }
                case "wheel":
                {
                    if (!float.TryParse(r.P(1) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) { ok = false; return "routemap wheel <格数，正放大>"; }
                    float z0 = RouteMap.DevZoom;
                    ok = RouteMap.ZoomAt(new Vector2(448f, 300f), f);
                    sb.Append("滚轮 ").Append(f).Append(" 格：比例 ").Append(z0.ToString("0.###")).Append(" → ").Append(RouteMap.DevZoom.ToString("0.###")).Append(ok ? "" : "（没变）").Append('\n');
                    break;
                }
                case "hit":
                {
                    int id;
                    if (!int.TryParse(r.P(1) ?? "", out id)) id = RouteMap.DevFirstHit();
                    string l;
                    ok = RouteMap.DevHitNode(id, out l);
                    sb.Append(l).Append('\n');
                    break;
                }
                default:
                    ok = false;
                    return "routemap state|force <比例>|pan <dx> <dy>|wheel <格数>|hit [站编号]|demo pick|done|back|targets";
            }
            bool eq; float rx, ry;
            sb.Append("routemap=").Append(RouteMap.DevLine).Append(" pannable=").Append(RouteMap.Pannable ? "1" : "0").Append(" pan=").Append(RouteMap.DevPan.x).Append(',').Append(RouteMap.DevPan.y)
              .Append(" zoom=").Append(RouteMap.DevZoom.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            string asp = RouteMap.DevAspect(out eq, out rx, out ry);
            sb.Append("aspect=").Append(eq ? "1" : "0").Append(' ').Append(asp).Append('\n');
            return sb.ToString();
        }





        internal static bool AreaOk(out string line)
        {
            if (!BattleView.IsOpen) { line = "战斗画面没开（地图区域高 " + BattleView.DevAreaH + " 是上次留下的，不作数）"; return false; }
            BagDock.Mode m = BagDock.Current;
            string label = m == BagDock.Mode.Pinned ? "常驻时" : m == BagDock.Mode.Open ? "临时打开时不变，" : "收起时";
            float want = BattleView.DevAreaHWanted();


            float indep = BagDock.Reserving ? PinnedAreaH() : 1068f - 12f - 16f - (40f + 4f + 64f);
            line = "地图区域高 " + BattleView.DevAreaH + "（" + label + "该 " + want + "，另算 " + indep + "），格子 " + BattleView.DevCell;
            return Mathf.Abs(BattleView.DevAreaH - want) < 0.5f && Mathf.Abs(BattleView.DevAreaH - indep) < 0.5f;
        }


        private static float PinnedAreaH()
        {
            RectTransform host = Ui.Host();
            float scale = host != null && host.localScale.y > 0f ? host.localScale.y : 0.4994f;
            return Mathf.Floor(Mathf.Clamp(BagDock.FreeH(344f) / scale - 6f - 16f - (40f + 4f + 64f) - SideCol.SlabTop, 400f, 600f));
        }


        internal static float RouteWanted() { return 1068f - 12f - 16f; }


        internal static bool BottomsOk(out string line)
        {
            float a, b;
            if (!ScreenBottom(BattleView.DevMapSlab, out a) || !ScreenBottom(BattleView.DevSideSlab, out b)) { line = "量不到底板"; return false; }
            bool ok = Mathf.Abs(a - b) <= 1f && a <= Screen.height;
            line = "地图底板底边 " + Mathf.Round(a) + "、右栏底边 " + Mathf.Round(b) + "、屏幕高 " + Screen.height + "（屏幕像素）" + (ok ? "，对齐、在屏幕里" : "，没对齐或出屏");
            return ok;
        }





        internal static bool LeftOk(RectTransform rt, string what, out string line)
        {
            RectTransform host = Ui.Host();
            if (rt == null || host == null) { line = "量不到" + what; return false; }
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas sc = rt.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            float left = RectTransformUtility.WorldToScreenPoint(cam, c[0]).x;

            float want = RectTransformUtility.WorldToScreenPoint(cam, host.TransformPoint(new Vector3(24f - 960f, 0f, 0f))).x;
            bool ok = Mathf.Abs(left - want) <= 1f;
            line = what + "左边沿 " + Mathf.Round(left) + "、该在 " + Mathf.Round(want) + "（屏幕像素，设计 x 24）" + (ok ? "，对上" : "，差 " + Mathf.Round(left - want));
            return ok;
        }

        private static bool ScreenBottom(RectTransform rt, out float bottom)
        {
            bottom = -1f;
            if (rt == null) return false;
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas sc = rt.GetComponentInParent<Canvas>();
            Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
            bottom = Screen.height - RectTransformUtility.WorldToScreenPoint(cam, c[0]).y;
            return true;
        }


        internal static string CellHit(string spec, out bool ok)
        {
            ok = false;
            Battle bt = RunSession.Current;
            if (!BattleView.IsOpen || bt == null || bt.IsOver) return "不在战斗里";
            Pos c;
            if (spec == "player") { if (bt.Player == null) return "没有玩家"; c = bt.Player.Pos; }
            else
            {
                string[] xy = spec.Split(':', ',');
                int x, y;
                if (xy.Length != 2 || !int.TryParse(xy[0], out x) || !int.TryParse(xy[1], out y)) return "hit cell=<x:y> 或 cell=player";
                c = new Pos(x, y);
            }
            Vector2 p;
            if (!BattleView.DevCellCenter(c, out p)) return "量不到格子 " + c.X + ":" + c.Y;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            BattleCell cell = top != null ? top.GetComponentInParent<BattleCell>() : null;
            StatusIcon icon = top != null ? top.GetComponentInParent<StatusIcon>() : null;
            ok = cell != null ? cell.X == c.X && cell.Y == c.Y : icon != null && icon.X == c.X && icon.Y == c.Y;
            bool ours;
            return "格子 " + c.X + ":" + c.Y + " 中心在屏幕 (" + Mathf.Round(p.x) + ", " + Mathf.Round(Screen.height - p.y) + ")（左上原点），最上层 "
                + (top != null ? DevLayoutExport.DevPath(top.transform, 2) + "（" + Owner(top, out ours) + "）" : "什么都没有")
                + (cell != null ? "，是格子 " + cell.X + ":" + cell.Y : icon != null ? "，是头顶图标（转交格子 " + icon.X + ":" + icon.Y + "）" : "")
                + (ok ? "，点得到" : "，点不到");
        }







        internal static string Key(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string id = (r.P(0) ?? r.Get("name") ?? "list").Trim().ToLowerInvariant();
            var sb = new StringBuilder();
            if (id == "list")
            {
                foreach (string k in KeyBinds.Ids)
                    sb.Append("key|").Append(k).Append('|').Append(KeyBinds.Name(k)).Append('|').Append(KeyBinds.Label(k)).Append(k == KeyBinds.FastForward || k == KeyBinds.Detail ? "|按住类，key 不触发" : "").Append('\n');
                sb.Append("battle_ready=").Append(BattleView.KeysReady() ? "1" : "0").Append(" bag_button=").Append(BagDock.ButtonShown ? "1" : "0").Append('\n');
                return sb.ToString();
            }
            string what;
            ok = KeyBinds.Dispatch(id, "控制台", out what);
            if (id == KeyBinds.Bag)
            {

                string after = BagDock.Current == BagDock.Mode.Open ? "背包打开了" : BagDock.Current == BagDock.Mode.Collapsed ? "背包收起了" : "背包常驻";
                sb.Append("按下背包键 → ").Append(ok ? after : "没响应：" + what).Append('\n');
            }
            sb.Append("dispatch=").Append(id).Append(" ok=").Append(ok ? "1" : "0").Append(" → ").Append(what).Append('\n');
            return sb.ToString();
        }









        internal static string Hit(ConsoleRequest r, out bool ok)
        {
            ok = true;
            EventSystem es = EventSystem.current;
            if (es == null) { ok = false; return "没有 EventSystem（EventSystem.current 是空）"; }
            if ((r.Get("grid") ?? "") == "bag") return GridBag(es, out ok);
            if (r.Get("cell") != null) return CellHit(r.Get("cell").Trim().ToLowerInvariant(), out ok);
            Vector2 pos;
            var sb = new StringBuilder();
            string name = r.Get("name");
            if (!string.IsNullOrEmpty(name))
            {
                string why;
                DevConsoleUi.Target t = DevConsoleUi.Pick(r, null, out why);
                if (t == null) { ok = false; return why; }
                pos = DevConsoleUi.Center(t);
                sb.Append(DevConsoleUi.Line(1, t)).Append('\n');
            }
            else
            {
                string xs = r.Get("x"), ys = r.Get("y");
                float x, y;
                if (xs == null || ys == null || !float.TryParse(xs, out x) || !float.TryParse(ys, out y)) { ok = false; return "hit x=<屏幕像素，左起> y=<屏幕像素，上起>（和 layout 同一坐标系）| hit name=<控件名> | hit grid=bag"; }
                pos = new Vector2(x, Screen.height - y);
            }
            sb.Append("point=").Append(Mathf.RoundToInt(pos.x)).Append(',').Append(Mathf.RoundToInt(Screen.height - pos.y)).Append("（屏幕像素，左上原点）screen=").Append(Screen.width).Append('x').Append(Screen.height).Append('\n');
            var hits = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = pos }, hits);
            if ((r.Get("cover") ?? "") == "1") sb.Append(Cover(pos));
            int n = Mathf.Clamp(r.Int("n", 5), 1, 20);
            if (hits.Count == 0) sb.Append("（这一点上没有东西接点击：点下去落到场景里）\n");
            for (int i = 0; i < hits.Count && i < n; i++)
            {
                GameObject go = hits[i].gameObject;
                if (go == null) continue;
                bool ours;
                string owner = Owner(go, out ours);
                GameObject click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(go);
                sb.Append("hit|").Append(i + 1).Append('|').Append(DevLayoutExport.DevPath(go.transform, 3).Replace("|", "/")).Append("|window=").Append(owner.Replace("|", "/"))
                  .Append("|owner=").Append(ours ? "ours" : "vanilla").Append("|click=").Append(click != null ? click.name : "-").Append('\n');
            }
            return sb.ToString();
        }






        internal static string Cover(Vector2 pos)
        {
            var sb = new StringBuilder();
            RectTransform host = Ui.Host();
            Canvas hc = host != null ? host.GetComponentInParent<Canvas>() : null;
            Canvas hostRoot = hc != null ? hc.rootCanvas : null;
            int count = 0;
            foreach (UnityEngine.UI.Graphic g in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Graphic>())
            {
                if (g == null || !g.enabled || !g.gameObject.activeInHierarchy || g.canvas == null) continue;
                if (host != null && g.transform.IsChildOf(host)) continue;
                float a = g.color.a * (g.canvasRenderer != null ? g.canvasRenderer.GetInheritedAlpha() : 1f);
                if (a <= 0.01f) continue;
                Canvas root = g.canvas.rootCanvas;

                bool above = hostRoot == null || root == hostRoot || root.sortingOrder > hostRoot.sortingOrder || root.renderMode == RenderMode.ScreenSpaceOverlay || root.name.Contains("Dock");
                if (!above) continue;
                Camera cam = root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
                if (!RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, pos, cam)) continue;
                count++;
                sb.Append("cover|").Append(root.name).Append(':').Append(root.sortingOrder).Append('|').Append(DevLayoutExport.DevPath(g.transform, 3).Replace("|", "/"))
                  .Append("|a=").Append(a.ToString("0.##")).Append('\n');
            }
            sb.Append("cover_count=").Append(count).Append('\n');
            return sb.ToString();
        }


        internal static string Owner(GameObject go, out bool ours)
        {
            ours = false;
            foreach (TreeNodeRender t in go.GetComponentsInParent<TreeNodeRender>(true))
            {
                PixelWindow pw = t != null ? t.element as PixelWindow : null;
                if (pw == null) continue;
                ours = pw == GearWindow.DevWindow || pw == LootWindow.Window || pw == CaptureWindow.Window || pw == StoreShelf.DevWindow;
                string title = pw.hasTitle ? DevLayoutExport.DevStrip(pw.titleString) : "";
                if (pw == BagDock.Bag) title = "外出窗口";
                return "窗口「" + (title != "" ? title : "（无标题）") + "」";
            }
            RectTransform host = Ui.Host();
            if (host != null && go.transform.IsChildOf(host))
            {
                ours = true;
                Transform p = go.transform;
                while (p.parent != null && p.parent != host) p = p.parent;
                return "我们的 " + p.name;
            }
            Transform root = go.transform.root;
            return "原版 " + (root != null ? root.name : "?");
        }


        internal static string GridBag(EventSystem es, out bool ok)
        {
            ok = true;
            PixelWindow bag = BagDock.Bag;
            if (bag == null || bag.rectTransform == null) { ok = false; return "没有外出窗口"; }
            if (!bag.IsVisible()) { ok = false; return "外出窗口收着（bag.mode=" + BagDock.Current + "），没法问；先 bag open"; }
            int g = 16;
            try { if (UISettings.current != null && UISettings.current.gridSize > 0) g = UISettings.current.gridSize; } catch (Exception) { }
            Transform root = bag.rectTransform;
            var sb = new StringBuilder();
            int cells = 0, bad = 0;
            var hits = new List<RaycastResult>();
            foreach (TreeNodeRender t in bag.rectTransform.GetComponentsInChildren<TreeNodeRender>(false))
            {
                if (t == null) continue;
                var pts = new List<KeyValuePair<string, Vector3>>();
                RectTransform rt = t.transform as RectTransform;
                GameGridInventory grid = t.element as GameGridInventory;
                GameSlotInventory slot = t.element as GameSlotInventory;
                if (grid != null && grid.inventoryShape != null)
                {
                    rt = grid.rectTransform;
                    for (int y = 0; y < grid.inventoryShape.height; y++)
                        for (int x = 0; x < grid.inventoryShape.width; x++)
                            pts.Add(new KeyValuePair<string, Vector3>("格 " + x + "," + y, new Vector3((x + 0.5f) * g, -(y + 0.5f) * g, 0f)));
                }
                else if (slot != null)
                {
                    rt = slot.rectTransform;
                    pts.Add(new KeyValuePair<string, Vector3>("槽", new Vector3(slot.widthPixels / 2f, -slot.heightPixels / 2f, 0f)));
                }
                else continue;
                if (rt == null) continue;
                Canvas sc = rt.GetComponentInParent<Canvas>();
                Camera cam = sc != null && sc.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sc.rootCanvas.worldCamera : null;
                string invName = (grid != null ? "grid " : "slot ") + DevLayoutExport.DevPath(rt, 1);
                foreach (KeyValuePair<string, Vector3> kv in pts)
                {
                    cells++;
                    Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(kv.Value));
                    hits.Clear();
                    es.RaycastAll(new PointerEventData(es) { position = sp }, hits);
                    GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
                    if (top != null && top.transform.IsChildOf(root)) continue;
                    bad++;
                    bool ours;
                    string owner = top != null ? Owner(top, out ours) : "（什么都没接住）";
                    sb.Append("miss|").Append(invName.Replace("|", "/")).Append('|').Append(kv.Key).Append('|').Append(Mathf.RoundToInt(sp.x)).Append(',').Append(Mathf.RoundToInt(Screen.height - sp.y))
                      .Append("|top=").Append(top != null ? DevLayoutExport.DevPath(top.transform, 3).Replace("|", "/") : "-").Append("|window=").Append(owner).Append('\n');
                }
            }
            if (cells == 0) { ok = false; return "外出窗口里没找到格子（TreeNodeRender 下没有 GameGridInventory / GameSlotInventory）"; }
            if (bad == 0) return "全部由外出窗口接住（" + cells + " 格）\n";
            ok = false;
            return "有 " + bad + " / " + cells + " 格最上层不是外出窗口：\n" + sb;
        }
    }
}
#endif
