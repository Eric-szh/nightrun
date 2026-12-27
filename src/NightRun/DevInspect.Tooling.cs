#if !NR_RELEASE

#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private const int SceneMaxPerPlace = 24;
        private static int _stepMark;

        private static readonly string[][] ScenePlaces =
        {
            new[] { "ground", "地面" }, new[] { "backpack", "背包格" }, new[] { "backpack.in", "背包里" },
            new[] { "pocket.left", "左口袋" }, new[] { "pocket.right", "右口袋" }, new[] { "loot", "箱子窗口" },
            new[] { "capture", "缴获窗口" }, new[] { "trash", "销毁格" },
        };


        internal static List<string> SceneLines()
        {
            var by = new Dictionary<string, List<string>>();
            var order = new List<string>();
            foreach (GameItem it in DevConsole.CarriedItems())
            {
                if (it == null) continue;
                string at, name;
                try { at = DevLayoutExport.ItemWhere(it); } catch (Exception) { at = "?"; }
                try { name = DevLayoutExport.ItemName(it); } catch (Exception) { name = it.identifier ?? "?"; }
                int n = Math.Max(1, it.unitCount);
                string label = name + "（" + (it.identifier ?? "?") + "）" + (n > 1 ? "×" + n : "");
                List<string> l;
                if (!by.TryGetValue(at, out l)) { l = new List<string>(); by[at] = l; order.Add(at); }
                l.Add(label);
            }
            var res = new List<string>();
            var done = new HashSet<string>();
            foreach (string[] p in ScenePlaces)
            {
                done.Add(p[0]);
                List<string> l;
                by.TryGetValue(p[0], out l);

                if ((l == null || l.Count == 0) && (p[0] == "loot" || p[0] == "capture" || p[0] == "trash")) continue;
                res.Add(PlaceLine(p[1], l));
            }
            foreach (string at in order)
                if (!done.Contains(at)) res.Add(PlaceLine(PlaceName(at), by[at]));
            Battle b = RunSession.Current;
            if (b != null && b.Containers != null)
                foreach (Container c in b.Containers)
                {
                    List<BoxItem> left = null;
                    try { left = RunSession.DevBoxLeft(c.Id); } catch (Exception) { }
                    var names = new List<string>();
                    if (left != null) foreach (BoxItem bi in left) if (bi != null) names.Add(bi.Id + (bi.Units > 1 ? "×" + bi.Units : ""));
                    res.Add(PlaceLine("箱子 " + c.Id + "（" + c.Pos.X + ":" + c.Pos.Y + (c.Searched ? "，搜过" : "，没搜过") + (c.Emptied ? "，搜空" : "") + "）", names));
                }
            else res.Add("箱子：不在战斗房间里，没有箱子");
            return res;
        }


        private static string PlaceName(string at)
        {
            string inner = "";
            int i = at.IndexOf(".in", StringComparison.Ordinal);
            if (i > 0) { inner = at.Substring(i) == ".in" ? "上的东西里" : "上的东西里再里层"; at = at.Substring(0, i); }
            string name = at;
            foreach (string[] p in ScenePlaces) if (p[0] == at) name = p[1];
            if (at == "gear.left") name = "左手格";
            else if (at == "gear.right") name = "右手格";
            else if (at.StartsWith("gear.armor")) name = "护甲格 " + at.Substring("gear.armor".Length);
            else if (at.StartsWith("gear.util")) name = "辅助格 " + at.Substring("gear.util".Length);
            return name + inner;
        }

        private static string PlaceLine(string place, List<string> items)
        {
            if (items == null || items.Count == 0) return place + "：空";
            var sb = new StringBuilder(place + "（" + items.Count + " 件）：");
            for (int i = 0; i < items.Count && i < SceneMaxPerPlace; i++) sb.Append(i > 0 ? "、" : "").Append(items[i]);
            if (items.Count > SceneMaxPerPlace) sb.Append("……还有 ").Append(items.Count - SceneMaxPerPlace).Append(" 件");
            return sb.ToString();
        }


        private static void WriteScene(string stepName, bool toIndex)
        {
            List<string> lines = null;
            ProbeLog.Try("巡检：写场面", () => lines = SceneLines());
            if (lines == null) return;
            ProbeLog.Line("[巡检] 场面（" + stepName + "）：");
            foreach (string x in lines)
            {
                ProbeLog.Line("[巡检] 场面：" + x);
                if (toIndex && _index != null) _index.AppendLine("    场面：" + x);
            }
        }


        private static void SceneIfPrevFailed()
        {
            if (_index == null) return;
            if (_stepMark > _index.Length) _stepMark = 0;
            if (_at > 0 && _at <= _steps.Count && _index.ToString(_stepMark, _index.Length - _stepMark).Contains("自动核对：不对"))
                WriteScene(_steps[_at - 1].Name, true);
            _stepMark = _index.Length;
        }
    }
}



namespace NightRun
{





    internal static partial class DevInspect
    {
        private static void AddStreakSteps()
        {
            _room = "streak";

            MCheck("st-setup", "回目标板，鼠患储藏区出发（今晚没有特殊情况），进第一间有人的房", () =>
            {
                RunSession.DevAbandonRoom();
                RunSession.DevCloseCapture();
                if (!RunSession.DevStage("board", 0)) return "不对：摆不出目标板";
                TargetBoard.DevTonight.Clear();
                TargetBoard.DevTonight[Sites.RatId] = TonightKind.None;
                RunSession.DevSetChallenge(TargetBoard.ById(Sites.RatId), new string[0]);
                if (!RunSession.DevGo(Sites.RatId)) return "不对：出发不了";
                List<RouteNode> rooms = Tonight.Order(RunSession.DevRoute).Where(n => n.Layout != null && n.Kind != RoomKind.Rest).ToList();
                if (rooms.Count < 1) return "不对：没有有人的房";
                if (!GrEnter(rooms[0])) return "不对：" + _why;
                return "对：进了 #" + rooms[0].Id;
            });

            MCheck("st-fail", "地上放一台冰箱，故意判不对（看板 117 自测：连跑两次看摘要里的场面）", () =>
            {
                string why;
                GameItem fridge = RunSession.DevFound("fridge", out why);
                if (fridge == null) return "不对：放不出冰箱（" + why + "）";
                return "不对：故意不过（看板 117 自测组；地上应有冰箱 " + DevSpots.OnGround(fridge) + "）";
            });
        }
    }
}



namespace NightRun
{




    internal static partial class DevInspect
    {
        private const float PerfSeconds = 8f;

        private static void PerfSpan(string slug, string name, System.Func<bool> prepare = null)
        {
            _steps.Add(new Step
            {
                Slug = slug + "-start", Name = name + "：摆好、清零（不截图）", Shot = false, Pause = 3f,
                Stage = () => prepare == null || prepare()
            });
            _steps.Add(new Step
            {
                Slug = slug + "-zero", Name = name + "：清零，等 " + PerfSeconds + " 秒", Shot = false, Pause = PerfSeconds,
                Stage = () => { PerfMeter.Reset(); return true; }
            });
            MCheck(slug, name + "：读数", () =>
            {
                string r = PerfMeter.Report();
                ProbeLog.Line("[性能] " + name + "：" + r);
                return "对（只记数）：" + r;
            });
        }





        private static string PickAsk()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || WindowsHandler.current == null) return "错：没有店或窗口管理";
            System.Collections.Generic.List<GameItem> all = e.GetAllItems();
            GameItem ammo = all.Find(i => i.IsTag("AMMUNITION") && GeneralHelper.IsItemOwned(i));
            GameItem ingot = all.Find(i => i.identifier == IngotRepair.IngotId && GeneralHelper.IsItemOwned(i));
            GameItem plain = all.Find(i => !DragRules.Watches(i) && GeneralHelper.IsItemOwned(i) && i.parentInventory != null);
            var sb = new System.Text.StringBuilder("店里 " + all.Count + " 件，开着的窗口 " + WindowsHandler.current.visibleWindows.Count + " 个");
            foreach (GameItem d in new[] { ammo, ingot, plain })
            {
                if (d == null) continue;
                DragRules.OpenDragged(d);
                for (int round = 0; round < 2; round++)
                {
                    float our0 = DragLag.DevOurMs;
                    int calls0 = DragLag.DevOurCalls, asked = 0, yes = 0;
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    foreach (PixelWindow w in WindowsHandler.current.visibleWindows)
                        yes += GraphUtils.FindChildrenType<GameItem>(w, r =>
                        {
                            asked++;
                            return r.MayHaveValidInventorySlot(d) || r.MayStack(d) || (d.MayTarget(r) && d.CanTarget(r));
                        }, null).Count;
                    double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                    if (round == 0) continue;
                    sb.Append("；拿起 ").Append(d.identifier).Append("：问了 ").Append(asked).Append(" 件、亮 ").Append(yes).Append(" 件，共 ").Append(ms.ToString("0.00"))
                      .Append(" 毫秒，其中长夜的拖放判断 ").Append(DragLag.DevOurCalls - calls0).Append(" 次 ").Append((DragLag.DevOurMs - our0).ToString("0.00")).Append(" 毫秒");
                }
            }
            string s = sb.ToString();
            ProbeLog.Line("[性能] " + s);
            return "对（只记数）：" + s;
        }

        private static void AddPerfSteps()
        {
            _room = "perf";
            KeepAfterLeave = true;
            PerfSpan("perf-night", "夜行里（开跑时的画面）");
            ExpEnter("den-core-1", "性能：战斗画面");
            PerfSpan("perf-battle", "战斗画面挂机");
            PerfSpan("perf-shop", "回店后（测试档原样）", () =>
            {
                BattleView.DevReset();
                if (RunSession.Active) RunSession.DevHomeDirect();
                return true;
            });
            PerfSpan("perf-full", "店里塞满（fillstore all）", () =>
            {
                if (RunSession.Active) return Fail("还没回到店里");
                bool ok;
                var r = new NightRunShared.ConsoleRequest { Cmd = "fillstore" };
                r.Pos.Add("all");
                string said = DevConsoleBag.FillStore(r, out ok);
                EmporiumEntry e = EmporiumEntry.Instance;
                _index.AppendLine("    塞完店里 " + (e != null ? e.GetAllItems().Count : -1) + " 件；" + said.Replace("\n", "；"));
                return ok;
            });
            MCheck("perf-pick", "店里塞满：照原版拿起一件时的几问计时（看板 988）", PickAsk);
            _steps.Add(new Step
            {
                Slug = "perf-clear", Name = "删掉塞进去的东西（不截图）", Shot = false, Pause = 2f,
                Stage = () =>
                {
                    bool ok;
                    var r = new NightRunShared.ConsoleRequest { Cmd = "fillstore" };
                    r.Pos.Add("clear");
                    DevConsoleBag.FillStore(r, out ok);
                    return ok;
                }
            });
        }
    }
}



namespace NightRun
{






    internal static class DevDragBlock
    {
        private const string HarmonyId = "nightrun.dev.dragblock";
        private static Harmony _h;

        public static string Mode { get; private set; } = "off";

        public static string Set(string mode)
        {
            Off();
            if (mode == "off") return "拖放拦截：关";
            if (mode != "may" && mode != "release") return "要 dragblock may / release / off";
            _h = new Harmony(HarmonyId);
            if (mode == "may")
            {
                var no = new HarmonyMethod(typeof(DevDragBlock), nameof(No));
                _h.Patch(AccessTools.Method(typeof(GameItem), "MayTarget"), postfix: no);
                _h.Patch(AccessTools.Method(typeof(GameItem), "CanTarget"), postfix: no);
                _h.Patch(AccessTools.Method(typeof(GameItem), "Target"), prefix: new HarmonyMethod(typeof(DevDragBlock), nameof(Skip)));
            }
            else
                _h.Patch(AccessTools.Method(typeof(ItemMouseDragHandler), "OnEventRelease"), prefix: new HarmonyMethod(typeof(DevDragBlock), nameof(HoldRelease)) { priority = Priority.High });
            Mode = mode;
            ProbeLog.Line("[开发] 拖放拦截：" + mode);
            return "拖放拦截：" + mode;
        }

        public static void Off()
        {
            if (_h != null) _h.UnpatchAll(HarmonyId);
            _h = null;
            Mode = "off";
        }

        private static void No(ref bool __result) { __result = false; }
        private static bool Skip() { return false; }
        private static bool HoldRelease(bool ___isDragging) { return !___isDragging; }
    }






    internal static partial class DevInspect
    {
        private static int _dropFrame;


        private static string DevDrop(GameItem dragged, GameItem target)
        {
            DragLayer.Reset();
            int f = _dropFrame += 10;
            DragLayer.Tick(f, true, dragged, false, x => target);
            if (dragged.MayTarget(target) && dragged.CanTarget(target)) DevTargetDragging(dragged, target);
            DragLayer.Tick(f + 1, true, dragged, true, x => target);
            return DragLayer.Tick(f + 2, false, null, false, x => target) ?? "不是要看的拖放";
        }


        private static void DevTargetDragging(GameItem dragged, GameItem target)
        {
            DragRules.DevSingleDrag = dragged;
            try { dragged.Target(target); }
            finally { DragRules.DevSingleDrag = null; }
        }

        private static void AddDrag450Steps()
        {
            _room = "drag450";
            _rpMade.Clear();
            KeepAfterLeave = true;

            MCheck("dg-night", "夜行途中：护具拖上织物不收，弹'仅能在店内修理'", () =>
            {
                if (!RunSession.Active) return "对：开跑时不在夜行里，这一步跳过";
                GameItem g = RpMake(Abilities.RatGuardId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (g == null || f == null) return "不对：生成不了";
                string got = DevDrop(f, g);
                string want = Loc.T("nightrun.tip.drag_repair_shop", g.GetDisplayName(false));
                bool ok = got == "提示：" + want && RpDur(g).StartsWith("0/");
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + got + "（要 " + want + "）";
            });

            _steps.Add(new Step
            {
                Slug = "dg-home", Name = "回店（不截图）", Shot = false, Pause = 4f,
                Stage = () =>
                {
                    if (RunSession.Active) RunSession.DevHomeDirect();
                    return true;
                }
            });

            MCheck("dg-once", "店里：单件拖动正常松手只修一次、只扣一块织物；拖着时原版调 Target 不修", () =>
            {
                if (RunSession.Active) return "不对：还没回到店里";
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (l == null || f == null) return "不对：生成不了";
                GraphUtils.EmporiumTryAdd(l);
                GraphUtils.EmporiumTryAdd(f);
                f.SetUnitCount(3);
                DragLayer.Reset();
                DragLayer.Tick(1, true, f, false, x => l);
                bool may = f.MayTarget(l), can = f.CanTarget(l);
                DevTargetDragging(f, l);
                string afterTarget = RpDur(l);
                string atRelease = DragLayer.Tick(2, true, f, true, x => l);
                string got = DragLayer.Tick(3, false, null, false, x => l);
                string again = DragLayer.Tick(4, false, null, true, x => l) ?? DragLayer.Tick(5, false, null, false, x => l);
                bool ok = may && can && afterTarget == "0/100" && atRelease == null && got == "做了" && again == null && RpDur(l) == "100/100" && f.unitCount == 2;
                string r = "MayTarget " + may + "、CanTarget " + can + "，原版 Target 后 " + afterTarget + "，下一帧 " + got + "，修后 " + RpDur(l) + "，织物剩 " + f.unitCount + " 份，之后 " + (again ?? "没再动");
                DragLayer.Reset();
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + r;
            });

            MCheck("dg-box", "店里：框选几块织物一起拖到护甲上（原版逐块问 May / Can 再 Target），修满、只扣一块", () =>
            {
                GameItem l = RpMake(GearWindow.ArmorId, true, 0);
                GameItem a = RpMake(LiningRepair.FabricId, true), b = RpMake(LiningRepair.FabricId, true), c = RpMake(LiningRepair.FabricId, true);
                if (l == null || a == null || b == null || c == null) return "不对：生成不了";
                GraphUtils.EmporiumTryAdd(l);
                var fabrics = new[] { a, b, c };
                foreach (GameItem f in fabrics) GraphUtils.EmporiumTryAdd(f);
                int before = 0;
                foreach (GameItem f in fabrics) before += f.unitCount;
                DragLayer.Reset();
                int hit = 0;
                foreach (GameItem f in fabrics)
                    if (f.parentInventory != null && f.MayTarget(l) && f.CanTarget(l)) { f.Target(l); hit++; }
                int after = 0;
                foreach (GameItem f in fabrics)
                    if (f.parentInventory != null) after += f.unitCount;
                bool ok = hit == 1 && before - after == 1 && RpDur(l) == "100/100" && !DragLayer.Busy;
                string r = "修了 " + hit + " 次，织物 " + before + " → " + after + " 块，耐久 " + RpDur(l);
                foreach (GameItem f in fabrics)
                    if (f.parentInventory == null) _rpMade.Remove(f);
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + r;
            });

            MCheck("dg-release", "店里：别的模组让原版松手整个没发生（OnEventRelease 被拦），照样修；嫌疑名单里有它", () =>
            {
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (l == null || f == null) return "不对：生成不了";
                GraphUtils.EmporiumTryAdd(l);
                GraphUtils.EmporiumTryAdd(f);
                DragLayer.Reset();
                try
                {
                    DevDragBlock.Set("release");
                    string suspects = string.Join(" | ", DragSuspects.Collect().ToArray());
                    DragLayer.Tick(1, true, f, false, x => l);
                    DragLayer.Tick(2, true, f, true, x => l);
                    string got = DragLayer.Tick(3, false, null, false, x => l);
                    _rpMade.Remove(f);
                    bool ok = got == "做了" && RpDur(l) == "100/100" && suspects.Contains("ItemMouseDragHandler.OnEventRelease") && suspects.Contains("DevDragBlock");
                    return (ok ? "对" : "不对") + "：" + got + "，修后 " + RpDur(l) + "；名单：" + suspects;
                }
                finally { DevDragBlock.Off(); DragLayer.Reset(); RpCleanup(); }
            });

            MCheck("dg-may", "店里：别的模组让 MayTarget 返回假、Target 跳过原版，照样修", () =>
            {
                GameItem g = RpMake(Abilities.RatGuardId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (g == null || f == null) return "不对：生成不了";
                GraphUtils.EmporiumTryAdd(g);
                GraphUtils.EmporiumTryAdd(f);
                try
                {
                    DevDragBlock.Set("may");
                    bool may = f.MayTarget(g);
                    string got = DevDrop(f, g);
                    _rpMade.Remove(f);
                    bool ok = !may && got == "做了" && RpDur(g) == RunSession.Config.RatGuardDur + "/" + RunSession.Config.RatGuardDur;
                    return (ok ? "对" : "不对") + "：拦住时 MayTarget " + may + "，" + got + "，修后 " + RpDur(g);
                }
                finally { DevDragBlock.Off(); DragLayer.Reset(); RpCleanup(); }
            });

            MCheck("dg-cancel", "拖到一半取消（键还按着拖动没了），之后松手也不修", () =>
            {
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                if (l == null || f == null) return "不对：生成不了";
                GraphUtils.EmporiumTryAdd(l);
                GraphUtils.EmporiumTryAdd(f);
                int units = f.unitCount;
                DragLayer.Reset();
                DragLayer.Tick(1, true, f, false, x => l);
                string a = DragLayer.Tick(2, false, null, false, x => l);
                string b = DragLayer.Tick(3, false, null, true, x => l);
                string c = DragLayer.Tick(4, false, null, false, x => l);
                bool ok = a == null && b == null && c == null && RpDur(l) == "0/100" && f.unitCount == units && !DragLayer.Busy;
                string r = (a ?? b ?? c ?? "没动") + "，耐久 " + RpDur(l);
                DragLayer.Reset();
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + r;
            });

            MCheck("dg-taken", "松手下一帧东西已经没了、挪了地方或还在拖着：让给别的处理，不修", () =>
            {
                var r = new List<string>();
                bool ok = true;
                for (int i = 0; i < 3; i++)
                {
                    GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true);
                    if (l == null || f == null) return "不对：生成不了";
                    GraphUtils.EmporiumTryAdd(l);
                    GraphUtils.EmporiumTryAdd(f);
                    DragLayer.Reset();
                    DragLayer.Tick(1, true, f, false, x => l);
                    DragLayer.Tick(2, true, f, true, x => l);
                    string want;
                    if (i == 0) { f.Destroy(); _rpMade.Remove(f); want = "拖的东西被别的处理拿走，不做"; }
                    else if (i == 1) { l.Destroy(); _rpMade.Remove(l); want = "目标被别的处理拿走，不做"; }
                    else want = "还在拖着，不做";
                    string got = DragLayer.Tick(3, i == 2, i == 2 ? f : null, false, x => l);
                    ok &= got == want && (i == 1 || RpDur(l) == "0/100");
                    r.Add(got ?? "没判");
                    DragLayer.Reset();
                    RpCleanup();
                }
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });

            MCheck("dg-tips", "店里：满的、耐久打光的织物、不是自己的护甲，各弹自己那句，什么都不消耗", () =>
            {
                var r = new List<string>();
                bool ok = true;
                GameItem full = RpMake(GearWindow.ArmorId, true), f1 = RpMake(LiningRepair.FabricId, true);
                GameItem worn = RpMake(GearWindow.ArmorId, true, 0), f2 = RpMake(LiningRepair.FabricId, true);
                GameItem others = RpMake(GearWindow.ArmorId, false, 0), f3 = RpMake(LiningRepair.FabricId, true);
                if (full == null || f1 == null || worn == null || f2 == null || others == null || f3 == null) return "不对：生成不了";
                DurabilityHelper.SetDurability(f2, 0, DurabilityHelper.GetMaxDurability(f2), DurabilityHelper.GetMaxDurability(f2));
                var cases = new[]
                {
                    new { F = f1, L = full, Want = Loc.T("nightrun.tip.drag_repair_full", full.GetDisplayName(false)) },
                    new { F = f2, L = worn, Want = Loc.T("nightrun.tip.drag_repair_used", f2.GetDisplayName(false)) },
                    new { F = f3, L = others, Want = GameText.Mechanic("mech_drag_cant_use_on", f3.GetDisplayName(false), others.GetDisplayName(false)) },
                };
                foreach (var c in cases)
                {
                    string dur = RpDur(c.L);
                    int units = c.F.unitCount;
                    string got = DevDrop(c.F, c.L);
                    ok &= got == "提示：" + c.Want && RpDur(c.L) == dur && c.F.unitCount == units;
                    r.Add(got + "（耐久 " + RpDur(c.L) + "）");
                }
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r);
            });


            MCheck("dg-merge", "子弹、弹壳拖到同种上：倒进目标，满了余数留着，倒空销毁；不同种、目标满了不并，什么都不丢", () =>
            {
                var r = new List<string>();
                bool ok = true;
                string[] ids = { "heavy_pistol_ammo" };
                foreach (string id in ids)
                {
                    bool cas = id == Abilities.CasingId;

                    int per = cas ? GameBridge.CasingCap : GameBridge.PerOfCaliber(10);
                    int na = per * 2 / 5, nb = per * 4 / 5, nc = per / 5, nd = per * 2 / 5;
                    Func<GameItem, int> rounds = it => cas ? GameBridge.CasingRounds(it) : GameBridge.AmmoRounds(it);
                    Action<GameItem, int> set = (it, n) => { if (cas) GameBridge.SetCasingRounds(it, n); else GameBridge.SetAmmoRounds(it, n); };
                    GameItem a = RpMake(id, true), b = RpMake(id, true), c = RpMake(id, true), d = RpMake(id, true), e = RpMake(id, true);
                    if (a == null || b == null || c == null || d == null || e == null) return "不对：生成不了 " + id;
                    foreach (GameItem it in new[] { a, b, c, d, e }) GraphUtils.EmporiumTryAdd(it);
                    set(a, na); set(b, nb);
                    set(c, nc); set(d, nd);
                    string g1 = DevDrop(a, b);
                    bool s1 = g1 == "做了" && rounds(b) == per && rounds(a) == na + nb - per;
                    string g2 = DevDrop(c, d);
                    bool gone = !EmporiumEntry.Instance.GetAllItems().Contains(c);
                    bool s2 = g2 == "做了" && rounds(d) == nc + nd && gone;

                    set(e, 3);
                    int before = rounds(e);
                    GameItem full = RpMake(id, true);
                    GraphUtils.EmporiumTryAdd(full);
                    if (cas) set(full, per);
                    string g3 = DevDrop(e, full);
                    bool s3 = g3 == "提示：" + Loc.T("nightrun.tip.drag_merge_full", full.GetDisplayName(false)) && rounds(e) == before && rounds(full) == per;
                    ok &= s1 && s2 && s3;
                    r.Add(id + "：" + g1 + "（目标 " + rounds(b) + "、剩 " + rounds(a) + "）、" + g2 + "（目标 " + rounds(d) + "、拖的销毁 " + gone + "）、满了 " + g3);
                    RpCleanup();
                }

                GameItem x = RpMake("heavy_pistol_ammo", true), y = RpMake("small_pistol_ammo", true);
                if (x == null || y == null) return "不对：生成不了不同口径";
                GraphUtils.EmporiumTryAdd(x); GraphUtils.EmporiumTryAdd(y);
                GameBridge.SetAmmoRounds(x, 10); GameBridge.SetAmmoRounds(y, 10);
                bool diff = !RoundsMerge.CanMerge(x, y) && GameBridge.AmmoRounds(x) == 10 && GameBridge.AmmoRounds(y) == 10;
                ok &= diff;
                r.Add("不同口径不并 " + diff);
                RpCleanup();
                return (ok ? "对" : "不对") + "：" + string.Join("；", r.ToArray());
            });


            MCheck("dg-flush", "150 件混口径子弹，拿起一发对其余每件问两轮：不落盘，不是同一种的不记日志，第二轮不添行；框选放下只落盘一次", () =>
            {
                string[] ids = { "heavy_pistol_ammo", "heavy_pistol_ammo_p", "heavy_pistol_ammo_nl", "small_pistol_ammo", "shotgun_ammo" };
                const string asked = "原版问了能不能拖到";
                GameItem held = RpMake(ids[0], true);
                if (held == null) return "不对：生成不了子弹";
                GameBridge.SetAmmoRounds(held, 1);
                var others = new List<GameItem>();
                for (int i = 1; i < 150; i++)
                {
                    GameItem it = RpMake(ids[i % ids.Length], true);
                    if (it == null) return "不对：生成不了 " + ids[i % ids.Length];

                    GameBridge.SetAmmoRounds(it, i == 5 ? 1 : GameBridge.PerItemOf(it));
                    DragRules.Attach(it);
                    others.Add(it);
                }
                DragRules.Attach(held);
                ProbeLog.DevPad(500000);
                bool answers = true;
                int flushes = 0, lines1 = 0, lines2 = 0, foreign = 0;
                var ms = new double[2];
                for (int round = 0; round < 2; round++)
                {
                    int lineWas = ProbeLog.DevTail(0, asked).Count, flushWas = Hitch.StatCount[Hitch.Flush];
                    var may = new bool[others.Count];
                    var w = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < others.Count; i++) may[i] = held.MayTarget(others[i]);
                    ms[round] = w.Elapsed.TotalMilliseconds;
                    flushes += Hitch.StatCount[Hitch.Flush] - flushWas;
                    int added = ProbeLog.DevTail(0, asked).Count - lineWas;
                    if (round == 0) lines1 = added; else lines2 = added;
                    for (int i = 0; i < others.Count; i++)
                        answers &= may[i] == (others[i].identifier == held.identifier && others[i] == others[4]);
                }
                foreign = ProbeLog.DevTail(0, asked).Count(s => s.Contains("不是同一种"));

                GameItem full = others[9];
                int before = Hitch.StatCount[Hitch.Flush];
                for (int i = 0; i < 20; i++) held.Target(full);
                int dropFlushes = Hitch.StatCount[Hitch.Flush] - before;
                string r = "问话落盘 " + flushes + " 次；第一轮记 " + lines1 + " 行、第二轮 " + lines2 + " 行；不是同一种的行 " + foreign
                    + "；能不能并答得对 " + answers + "；放下 20 次落盘 " + dropFlushes + " 次；两轮耗时 " + ms[0].ToString("0.0") + "、" + ms[1].ToString("0.0")
                    + " 毫秒（日志 " + (ProbeLog.DevChars / 1000) + " 千字）";
                ProbeLog.Line("[开发] 拿起子弹问话：" + r);
                RpCleanup();
                bool ok = flushes == 0 && lines1 > 0 && lines2 == 0 && foreign == 0 && answers && dropFlushes <= 1;
                return (ok ? "对" : "不对") + "：" + r;
            });

            MCheck("dg-other", "别的拖放不管：拖的不是织物、目标不是能修的护甲", () =>
            {
                GameItem l = RpMake(GearWindow.ArmorId, true, 0), f = RpMake(LiningRepair.FabricId, true), s = RpMake("empty_beer_bottle", true);
                if (l == null || f == null || s == null) return "不对：生成不了";
                DragLayer.Reset();
                DragLayer.Watch(1, true, s, false, x => l);
                bool ignored = !DragLayer.Busy;
                bool ok = ignored && DragRules.Capture(f, s) == null && DragRules.Capture(f, null) == null;
                DragLayer.Reset();
                RpCleanup();
                return ok ? "对：三种都不记" : "不对：记了不该记的";
            });

            MCheck("dg-cost", "量每帧那层的耗时（没在拖、拖着别的东西、松手那帧找鼠标底下）", () =>
            {
                GameItem s = RpMake("empty_beer_bottle", true), f = RpMake(LiningRepair.FabricId, true);
                if (s == null || f == null) return "不对：生成不了";
                DragLayer.Reset();
                const int n = 100000;
                var w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < n; i++) { DragWatch.Look(); DragWatch.LookLate(); }
                long idle = w.ElapsedTicks;
                w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < n; i++) DragLayer.Watch(i, true, s, false, null);
                long other = w.ElapsedTicks;
                w = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 100; i++) DragWatch.UnderCursor(f);
                long ray = w.ElapsedTicks;
                DragLayer.Reset();
                RpCleanup();
                string r = "没在拖每帧 " + DragWatch.DevCost.Micro(idle, n) + " 微秒；拖着别的东西另加 " + DragWatch.DevCost.Micro(other, n) + " 微秒；松手那帧找鼠标底下 " + DragWatch.DevCost.Micro(ray, 100) + " 微秒";
                ProbeLog.Line("[开发] 拖放每帧耗时：" + r);
                return "对：" + r;
            });

            MCheck("dg-stuck", "拖不动的东西记一行原因，只记一次；拖得动的不记", () =>
            {
                GameItem s = RpMake("scrap_metal", true), l = RpMake("scrap_metal", true);
                if (s == null || l == null) return "不对：生成不了";
                if (!GameBridge.DevToGround(s) || !GameBridge.DevToGround(l, s)) return "不对：放不到地面";
                StuckItemLog.Reset();
                bool freeQuiet = !StuckItemLog.Check(s) && StuckItemLog.Last == "";
                l.mayInventoryRemoveItemFunc = (item, inv) => false;
                bool logged = StuckItemLog.Check(l);
                string line = StuckItemLog.Last;
                StuckItemLog.Last = "";
                bool once = StuckItemLog.Check(l) && StuckItemLog.Last == "";
                StuckItemLog.Reset();
                RpCleanup();
                bool ok = freeQuiet && logged && once && line.Contains("原版不让拿") && !line.Contains("读不出");
                return (ok ? "对" : "不对") + "：" + line;
            });

            MCheck("dg-installed", "每帧看松手在跑；嫌疑名单每个方法都查得了", () =>
            {
                bool running = DragWatch.Running;
                string list = string.Join(" | ", DragSuspects.Collect().ToArray());
                bool ok = running && !list.Contains("查不了") && !list.Contains("没找到");
                return (ok ? "对" : "不对") + "：在跑 " + running + "；名单：" + (list.Length == 0 ? "（空）" : list);
            });

            MCheck("dg-scan", "原版模组扫描：长夜没有没声明的权限", () =>
            {
                string text = ModSecurityDebug.Scan(NightRunMod.Id) ?? "";
                bool ok = text.IndexOf("manifest covers everything detected", StringComparison.Ordinal) >= 0;
                return (ok ? "对" : "不对") + "：" + text.Replace("\r", "").Replace("\n", " | ");
            });
        }
    }
}


namespace NightRun
{









    internal static partial class DevInspect
    {
        private static void AddDevCmdSteps()
        {
            _room = "devcmd";
            KeepAfterLeave = false;

            MCheck("dc-dismiss", "遣散当前顾客指令：当前没人、队列清空、能打烊（夜行里没有真的重要人物排队，核对不了那一步）", () =>
            {
                string err0 = ProbeLog.LastError;
                string s = DevCmds.DismissCustomers();
                PlayerStore ps = PlayerStore.Instance;
                bool ok = ps != null && !ps.IsClientPresent() && ps.GetClientInQueueCount() == 0 && ps.CanEndDay() && ProbeLog.LastError == err0;
                return (ok ? "对" : "不对") + "：" + s;
            });

            MCheck("dc-ammo-load", "清空，放原版巢火和一件 .22 普通弹，用指令改成剩 2 发，重读，右手拿枪，回目标板", () =>
            {
                if (!GnReset()) return "不对：" + _why;
                GnSpawn("handmade_pistol");
                GameItem s = GnSpawn("small_pistol_ammo", "dc22");
                if (s == null) return "不对：.22 生成不出来";
                if (!s.IsTag("USE_COUNT_ITEM_TAG")) return "不对：.22 不按发计数（原版枪械拓展没启用？）";
                string said = DevCmds.AmmoLeft(2);
                int cur = s.GetTagReadonly("CURRENT_USE_COUNT_INT").GetInt(), max = s.GetTagReadonly("MAX_USE_COUNT_INT").GetInt();
                if (cur != 2) return "不对：指令没把它改成 2 发（" + cur + "/" + max + "）：" + said;
                GnReread("剩 2 发的 .22", "handmade_pistol");
                string why;
                if (!RunSession.DevHoldGunId("handmade_pistol", "原版巢火", out why)) return "不对：右手拿不上枪：" + why;
                return "对：" + said + "；右手已拿巢火，备弹 " + GnAmmoOf(RunSession.DevStateNow.Ammo, 22) + " 发（还没出发装弹匣）";
            });
            _steps.Add(new Step
            {
                Slug = "dc-ammo-depart", Name = "出发（StartRun 装弹匣）、进一间房，核对手上那一匣和右栏", Shot = false,
                Stage = () =>
                {
                    RunSession.DevAbandonRoom();
                    RouteNode node = null;
                    if (!RunSession.DevGo(Sites.RatId)) return Fail("出发不了");
                    foreach (RouteNode n in RunSession.DevRoute.Nodes) if (n.Layout != null && n.Kind != RoomKind.Rest) { node = n; break; }
                    if (node == null) return Fail("路线上没有房间");
                    Refill();
                    if (!RunSession.DevEnterAny(node.Id)) return Fail("进不了 #" + node.Id);
                    BattleView.DevSettle();
                    _roomOk = true;
                    Battle b = RunSession.Current;
                    HeldItem h = b != null ? b.Player.Hands[1] : null;
                    string r;
                    if (h == null || h.Weapon == null || !h.Weapon.IsGun) r = "不对：进房后右手不是枪";
                    else
                    {

                        int has = 2 * GameBridge.PerOfCaliber(22) / 5, mag = h.Weapon.Magazine, want = System.Math.Min(mag, has), rest = has - want;
                        string text = BattleView.DevHandText(1);
                        int ammo = GnAmmoOf(b.Player.Ammo, 22);
                        bool ok = h.Loaded == want && text.Contains(want + "/" + mag) && text.Contains("备弹 " + rest) && ammo == rest;
                        r = (ok ? "对" : "不对") + "：出发装的一匣 " + h.Loaded + "/" + mag + "（预期 " + want + "：那件剩 2/5 格算 " + has + " 发）；右手格 '" + text + "'（要有 " + want + "/" + mag + " 和 备弹 " + rest + "）；规则里 .22 备弹 " + ammo + " 发";
                    }
                    _index.AppendLine("（不截图）dc-ammo-depart");
                    _index.AppendLine("    自动核对：" + r);
                    ProbeLog.Line("[巡检] 核对：dc-ammo-depart " + r);
                    return true;
                }
            });

            MCheck("dc-pick", "贼窝、扒手出门了：放倒全部、下回合回来、离开、退出再进、再离开、结算", DcPickCheck);
            MCheck("dc-cleanup", "收尾：清掉强制的情况", () => { TargetBoard.DevTonight.Clear(); return "对：已清掉"; });
        }

        private static string DcPickCheck()
        {
            string err0 = ProbeLog.LastError;
            if (!GoWith(Sites.DenId, TonightKind.Pickpockets)) return "不对：" + _why;
            RouteNode node = null;
            foreach (RouteNode n in Tonight.Order(RunSession.DevRoute)) if (n.Layout != null && n.TonightReturners > 0) { node = n; break; }
            if (node == null) return "不对：路线上没有有扒手要回来的房间";
            if (!RunSession.DevEnterAny(node.Id)) return "不对：进不了 #" + node.Id;
            BattleView.DevSettle();
            Battle b = RunSession.Current;
            if (b == null) return "不对：进了房间却没有战斗";
            var sb = new StringBuilder();
            bool ok = true;
            int first = b.Cfg.TonightReturnRound;
            sb.Append("#" + node.Id + " " + node.Kind + "，任务 " + b.Objective + "，要回来 " + b.ReturnersLeft + " 人，回合 " + b.Round + "（正常最早第 " + first + " 回合）");
            ok &= b.ReturnersLeft > 0;

            string d1 = DevCmds.DownAll(false);
            bool cleared = b.Cleared;
            DevCmds.DownAll(true);
            bool objDone = b.ObjectiveDone;
            ok &= cleared && objDone;
            sb.Append("；放倒后清场 " + cleared + "、任务完成 " + objDone + "（" + d1 + "）");

            DevCmds.ReturnNext();
            b.Player.AP = 0;
            BattleView.DevDo(BattleAction.EndTurn());
            BattleView.DevSettle();
            Unit ret = b.Units.FirstOrDefault(u => u.CarriesGoods && !u.Down);
            bool late = ret != null && ret.LateReturner;
            ok &= b.ReturnersArrived == 1 && late && b.Cleared && b.ObjectiveDone && !b.DevReturnNext;
            sb.Append("；结束回合后第 " + b.Round + " 回合回来 " + b.ReturnersArrived + " 人，LateReturner " + late + "，仍清场 " + b.Cleared + "、仍任务完成 " + b.ObjectiveDone + "，开关已清 " + !b.DevReturnNext);

            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            RunSession.DevCloseCapture();
            RouteNode n1 = RunSession.DevRoute != null ? RunSession.DevRoute.Nodes[node.Id] : null;
            bool left = RunSession.Current == null && n1 != null;
            bool done1 = left && n1.Done;
            ok &= left && done1 && n1.TonightExtra == 1 && n1.TonightExtraGoods == 1;
            sb.Append("；离开后出了房间 " + left + "，路线图上这间 Done " + done1 + "，记下回来的人 " + (n1 != null ? n1.TonightExtra : -1) + "、身上带货 " + (n1 != null ? n1.TonightExtraGoods : -1));
            if (!left) return "不对：" + sb;

            if (!RunSession.DevEnterAny(node.Id)) return "不对：" + sb + "；退出再进失败";
            BattleView.DevSettle();
            Battle b2 = RunSession.Current;
            int goods2 = b2 == null ? -1 : b2.Units.Count(u => u.CarriesGoods && !u.Down);
            ok &= goods2 == 1;
            sb.Append("；再进后站着带货的 " + goods2 + " 人（预期 1）");

            DevCmds.DownAll(true);
            BattleView.DevDo(BattleAction.Leave());
            BattleView.DevSettle();
            RunSession.DevCloseCapture();
            bool left2 = RunSession.Current == null;
            bool done2 = RunSession.DevRoute != null && RunSession.DevRoute.Nodes[node.Id].Done;
            ok &= left2 && done2;
            sb.Append("；再离开后出了房间 " + left2 + "，Done " + done2);
            RunSession.DevFinish();
            bool settled = !RunSession.Active && ProbeLog.LastError == err0;
            ok &= settled;
            sb.Append("；结算 " + (settled ? "正常收尾" : "没收尾或有报错：" + ProbeLog.LastError));
            return (ok ? "对" : "不对") + "：" + sb;
        }
    }
}
#endif
