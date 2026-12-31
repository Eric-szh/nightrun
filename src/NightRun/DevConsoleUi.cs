#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Text;
using NightRunShared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightRun
{




    internal static class DevConsoleUi
    {



        internal sealed class Target
        {
            public GameObject Go;
            public string Name, Type, Path, Where;
            public bool Usable;
            public Selectable Sel;
            public UiButton Ui;
            public Rect R;
        }


        private static List<Target> Targets()
        {
            var list = new List<Target>();
            foreach (Selectable s in UnityEngine.Object.FindObjectsOfType<Selectable>())
            {
                if (s == null || !s.IsActive() || !s.IsInteractable()) continue;
                AddSel(list, s);
            }
            foreach (UiButton u in UnityEngine.Object.FindObjectsOfType<UiButton>())
            {
                if (u == null || !u.isActiveAndEnabled) continue;
                RectTransform rt = u.transform as RectTransform;
                Rect r;
                if (rt == null || !DevLayoutExport.DevVisible(rt, out r)) continue;
                string name = u.Label != null ? DevLayoutExport.DevStrip(u.Label.text).Trim() : "";
                if (name == "" && !string.IsNullOrEmpty(u.DevName)) name = DevLayoutExport.DevStrip(u.DevName).Trim();
                if (name == "" && u.Icon != null && u.Icon.sprite != null) name = "icon:" + u.Icon.sprite.name;
                if (name == "") name = DevLayoutExport.DevPath(rt, 2);
                list.Add(new Target { Go = u.gameObject, Name = name, Type = "UiButton", Usable = u.Usable, Ui = u, R = r, Path = DevLayoutExport.DevPath(rt, 3), Where = DevLayoutExport.DevWhere(rt) });
            }
            foreach (Selectable s in UnityEngine.Object.FindObjectsOfType<Selectable>())
            {
                if (s == null || !s.IsActive() || s.IsInteractable()) continue;
                AddSel(list, s);
            }
            return list;
        }

        private static void AddSel(List<Target> list, Selectable s)
        {
            RectTransform rt = s.transform as RectTransform;
            Rect r;
            if (rt == null || !DevLayoutExport.DevVisible(rt, out r)) return;
            string name = DevLayoutExport.DevTextUnder(rt);
            if (name == "") name = s.gameObject.name;
            list.Add(new Target { Go = s.gameObject, Name = name, Type = DevLayoutExport.DevKind(s), Usable = s.IsInteractable(), Sel = s, R = r, Path = DevLayoutExport.DevPath(rt, 3), Where = DevLayoutExport.DevWhere(rt) });
        }

        internal static string Line(int i, Target t)
        {
            return "cand|" + i + "|" + t.Name.Replace("|", "/") + "|type=" + t.Type + "|usable=" + (t.Usable ? "1" : "0")
                   + "|" + Mathf.RoundToInt(t.R.x) + "," + Mathf.RoundToInt(t.R.y) + "," + Mathf.RoundToInt(t.R.width) + "," + Mathf.RoundToInt(t.R.height) + "|" + t.Where;
        }





        internal static Target Pick(ConsoleRequest r, string[] only, out string why)
        {
            why = null;
            string name = r.Get("name") ?? r.P(0);
            if (string.IsNullOrEmpty(name)) { why = "要按钮的名字：click <名字> [path=物体名链片段] [type=Button|Toggle|InputField|UiButton] [n=第几个]（名字看 layout kind=button）"; return null; }
            name = name.Trim();
            int n = r.Int("n", 0);
            int hash = name.LastIndexOf('#');
            int hn;
            if (n == 0 && hash > 0 && int.TryParse(name.Substring(hash + 1), out hn)) { n = hn; name = name.Substring(0, hash); }
            string path = r.Get("path"), type = r.Get("type");
            List<Target> all = Targets();
            var pool = new List<Target>();
            foreach (Target t in all)
            {
                if (only != null && Array.IndexOf(only, t.Type) < 0) continue;
                if (type != null && !string.Equals(t.Type, type, StringComparison.OrdinalIgnoreCase)) continue;
                if (path != null && (t.Where ?? "").IndexOf(path, StringComparison.OrdinalIgnoreCase) < 0) continue;
                pool.Add(t);
            }
            var hit = pool.FindAll(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase) || string.Equals(t.Go.name, name, StringComparison.OrdinalIgnoreCase));
            string how = "整名";
            if (hit.Count == 0) { hit = pool.FindAll(t => t.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0); how = "名字里含"; }
            if (hit.Count == 1 && n <= 1) return hit[0];
            if (hit.Count > 0 && n >= 1 && n <= hit.Count) return hit[n - 1];
            var sb = new StringBuilder();
            if (hit.Count == 0)
            {
                sb.Append("找不到叫\"").Append(name).Append("\"的按钮").Append(only != null ? "（只找 " + string.Join("/", only) + "）" : "").Append('\n');
                sb.Append("click 只管我们的 UiButton 和 Unity 标准控件（Button、Toggle、InputField…）；原版像素按钮（layout 里 type=MachineryButton / SelectableElement / other）、物品格子不归它，留给真鼠标\n");
                hit = pool;
                sb.Append("现在画面上能找的（前 30 个）：\n");
            }
            else sb.Append(how).Append("\"").Append(name).Append("\"有 ").Append(hit.Count).Append(" 个").Append(n > 0 ? "，没有第 " + n + " 个" : "").Append("：加 n=第几个（从 1 数）或 path= 区分\n");
            for (int i = 0; i < hit.Count && i < 30; i++) sb.Append(Line(i + 1, hit[i])).Append('\n');
            why = sb.ToString();
            return null;
        }

        internal static Vector2 Center(Target t)
        {

            return new Vector2(t.R.x + t.R.width * 0.5f, Screen.height - (t.R.y + t.R.height * 0.5f));
        }






        private static readonly string[] ModPanelDeny = { "button_activate", "button_autosort", "button_unsubscribe", "button_open_folder" };

        private static bool InModPanel(GameObject go)
        {
            ModUIManager m = ModUIManager.Instance;
            return m != null && m.panel != null && go.transform.IsChildOf(m.panel.transform) && Array.IndexOf(ModPanelDeny, go.name) >= 0;
        }



        private static Target _found;








        internal static string Click(ConsoleRequest r, out bool ok)
        {
            ok = false;
            EventSystem es = EventSystem.current;
            if (es == null) return "没有 EventSystem（EventSystem.current 是空）";
            string why = null;
            long perf = PerfMeter.Now();
            Target t = _found != null && _found.Go != null ? _found : Pick(r, null, out why);
            _found = null;
            PerfMeter.Add("其中控制台找按钮", perf);
            if (t == null) return why;
            if (r.Flag("find", false)) { _found = t; ok = true; return Line(1, t); }
            if (InModPanel(t.Go))
                return "不点这个：模组界面的启用 / 停用、自动排序原版只认玩家（ModLoader.SetModEnabled、ReorderMods 标了 ModRestricted(\"loader-target\")，运行时 ModLoader.RequireNoMod 按调用栈拒绝 mod 发起的调用）；" +
                       "取消订阅、打开模组文件夹也不替人点。换开关用 mod open <id> 选中那一行，再用真鼠标点\n" + Line(1, t);

            var sb = new StringBuilder();
            sb.Append(Line(1, t)).Append('\n');
            Vector2 pos = Center(t);
            var ped = new PointerEventData(es) { position = pos, pressPosition = pos, button = PointerEventData.InputButton.Left, eligibleForClick = true, useDragThreshold = true };
            var hits = new List<RaycastResult>();
            es.RaycastAll(ped, hits);
            GameObject want = ExecuteEvents.GetEventHandler<IPointerClickHandler>(t.Go);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            GameObject got = top != null ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) : null;
            bool force = r.Flag("force", false);
            if (got != want)
            {
                string topDesc = top == null ? "（射线什么都没打到：按钮不接射线，或画面上被不接射线的东西盖着）" : DevLayoutExport.DevPath(top.transform, 3) + (got != null ? "（接点击的是 " + DevLayoutExport.DevPath(got.transform, 2) + "）" : "");
                if (!force) return sb.Append("被挡住：按钮中心最上面是 ").Append(topDesc).Append("。玩家这时点下去点不到它；要照点加 force=1\n").ToString();
                sb.Append("force=1：按钮中心最上面是 ").Append(topDesc).Append("，照样发给这个按钮\n");
            }
            if (hits.Count > 0) { ped.pointerCurrentRaycast = hits[0]; ped.pointerPressRaycast = hits[0]; }

            bool before = t.Sel is Toggle ? ((Toggle)t.Sel).isOn : false;

            GameObject press = ExecuteEvents.ExecuteHierarchy(t.Go, ped, ExecuteEvents.pointerDownHandler);
            if (press == null) press = want;
            ped.pointerPress = press;
            ped.rawPointerPress = t.Go;
            ped.clickTime = Time.unscaledTime;
            ped.clickCount = 1;

            ExecuteEvents.Execute(press, ped, ExecuteEvents.pointerUpHandler);
            bool clicked = want != null && press == want && ExecuteEvents.Execute(want, ped, ExecuteEvents.pointerClickHandler);
            ped.pointerPress = null;
            ped.rawPointerPress = null;
            sb.Append("sent=pointerDown,pointerUp").Append(clicked ? ",pointerClick" : "（没有接点击的物体，没发 pointerClick）").Append('\n');
            ProbeLog.Line("[控制台] click " + t.Type + " \"" + t.Name + "\" usable=" + (t.Usable ? "1" : "0") + (clicked ? "" : " 没发点击") + "（" + t.Path + "）");

            if (t.Sel != null && !t.Usable)
                return sb.Append("按钮不可用（interactable=0 或上层 CanvasGroup 关了交互）：照玩家点的发了事件，Unity 的 ").Append(t.Type).Append(" 自己不响应\n").ToString();
            if (t.Sel is Toggle) sb.Append("toggle=").Append(before ? "1" : "0").Append(" → ").Append(((Toggle)t.Sel).isOn ? "1" : "0").Append('\n');
            if (t.Ui != null && !t.Usable) sb.Append("这个 UiButton 暗着（Usable=0）：玩家点了照样调 OnClick、由界面在提示行说为什么不行，这一下也照发了\n");
            if (t.Type == "InputField") sb.Append("输入框点中了；往里填字用 type\n");
            ok = clicked;
            if (!clicked) sb.Append("没点成：这个控件不接 pointerClick\n");
            else sb.Append("点了。按钮做的事可能下一帧才生效，用 state / layout 看结果\n");
            return sb.ToString();
        }









        internal static string Type(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string text;
            if (!r.Kv.TryGetValue("text", out text)) text = r.P(1);
            if (text == null) return "要填的字：type <输入框名字> text=<字> [submit=1]（text= 空着是清空）";
            string why;
            Target t = Pick(r, new[] { "InputField" }, out why);
            if (t == null) return why;
            if (InModPanel(t.Go)) return "不碰这个控件（见 click 的说明）";
            if (!t.Usable) return "输入框不可用（interactable=0）：玩家也点不进去\n" + Line(1, t);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(t.Go);
            bool submit = r.Flag("submit", false);
            string before, after;
            TMP_InputField tmp = t.Sel as TMP_InputField;
            InputField legacy = t.Sel as InputField;
            if (tmp != null)
            {
                before = tmp.text;
                tmp.text = text;
                after = tmp.text;
                tmp.onEndEdit.Invoke(after);
                if (submit) tmp.onSubmit.Invoke(after);
            }
            else if (legacy != null)
            {
                before = legacy.text;
                legacy.text = text;
                after = legacy.text;
                legacy.onEndEdit.Invoke(after);
                if (submit) return "Unity 旧版 InputField 没有单独的 onSubmit，只发了 onEndEdit\ntext=" + before + " → " + after;
            }
            else return "这个控件不是输入框：" + Line(1, t);
            ProbeLog.Line("[控制台] type \"" + t.Name + "\"：" + before + " → " + after + (submit ? "（回车）" : ""));
            ok = true;
            return Line(1, t) + "\ntext=" + before + " → " + after + (after != text ? "\n输入框按自己的规矩改了字（contentType / characterLimit）" : "") + "\nsent=onValueChanged,onEndEdit" + (submit ? ",onSubmit" : "");
        }













        internal static string Move(ConsoleRequest r, out bool ok)
        {
            return MoveCore(r, out ok, false);
        }


        internal static string MoveCore(ConsoleRequest r, out bool ok, bool fromShelf)
        {
            ok = false;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "不在游戏里，没有物品";
            int uid;
            string us = r.Get("uid") ?? r.P(0);

            string byIdName = r.Get("id");
            GameItem byId = byIdName != null ? DevConsole.FindById(byIdName) : null;
            if (byIdName != null && byId == null) return "找不到 id=" + byIdName + " 的物品";
            if (byId != null) us = byId.uniqueId.ToString();
            if (us == null || !int.TryParse(us, out uid)) return "要物品编号：move <uid> <去处>（或 move id=<物品id> <去处>，找第一件）；去处 ground / backpack（背包里面）/ packslot（背包槽）/ pocket.left / pocket.right / gear.left / gear.right / gear.armor1 / gear.armor2 / gear.util1 / gear.util2 / trash（销毁格子）/ inventory（店里主库存）/ into=<容器的 uid>";
            GameItem it = DevConsole.FindByUid(uid);
            if (it == null) return "找不到 uid=" + uid + " 的物品（items where=all 看编号）";
            string to = (r.Get("to") ?? (byId != null ? r.P(0) : r.P(1)) ?? "").Trim().ToLowerInvariant();
            int intoUid = r.Int("into", 0);

            GraphNodeStorage node = null;
            GameInventory inv = null;
            GameItem box = null;
            string label;
            if (intoUid != 0)
            {
                box = DevConsole.FindByUid(intoUid);
                if (box == null) return "找不到 into=" + intoUid + " 的容器";
                if (box == it) return "不能放进自己";
                node = box;
                label = "into:" + box.identifier + "(" + intoUid + ")";
            }
            else
            {
                switch (to)
                {
                    case "ground": case "地面": inv = e.afterhourInventory; break;
                    case "packslot": case "背包槽": inv = e.afterhourPocketSlotInvBackpack; break;
                    case "pocket.left": case "口袋1": inv = e.afterhourPocketSlotInvLeft; break;
                    case "pocket.right": case "口袋2": inv = e.afterhourPocketSlotInvRight; break;
                    case "trash": case "销毁": inv = TrashWindow.Slot; break;
                    case "inventory": case "库存":
                        if (RunSession.Active) return "夜行里不能放进店里的主库存";
                        inv = e.invElement;
                        break;
                    case "backpack": case "背包":
                        box = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                        if (box == null) return "背包槽里没有背包";
                        if (box == it) return "这件就是背包槽里的背包";
                        node = box;
                        break;
                    default:
                        if (to.StartsWith("gear."))
                        {
                            inv = GearSlot(to);
                            if (inv == null) return "没有装备格 " + to + "（装备窗口只在夜行里开着；格子名 gear.left / gear.right / gear.armor1 / gear.armor2 / gear.util1 / gear.util2）";
                            break;
                        }
                        return "去处不认识：" + to + "（ground / backpack / packslot / pocket.left / pocket.right / gear.* / inventory / into=<uid>）";
                }
                if (node == null)
                {
                    if (inv == null) return "去处 " + to + " 现在没有（窗口没建）";
                    node = inv;
                }
                label = to;
            }

            string from = Where(it);


            if (RunSession.Active && !fromShelf && !RunPlace(from))
                return "夜行里玩家拿不到这件（在 " + from + "，不是这一趟带着、搜到的）；要一件新的用 spawn <id> where=pocket.left，它照搜箱子登记、接双击\n" + DevConsole.Row(it);

            bool may = box != null ? GeneralHelper.MayPlayerInsertInto(box) : GeneralHelper.MayPlayerInsertInto(inv);
            if (!may) return "原版不让玩家往这里放（GeneralHelper.MayPlayerInsertInto 返回假：不是自己的东西）\n" + DevConsole.Row(it);
            GameSlotInventory slot = inv as GameSlotInventory;
            if (slot != null && slot.childItem != null && slot.childItem != it)
                return "格子占着：" + slot.childItem.identifier + "（uid " + slot.childItem.uniqueId + "）。原版拖放不互换，先把它挪走\n" + DevConsole.Row(it);
            if (it.parentInventory == inv && inv != null) { ok = true; return "已经在 " + label + "\n" + DevConsole.Row(it); }

            int units = Math.Max(1, it.unitCount);
            GameInventory fromParent = it.parentInventory;
            int left = GraphUtils.TryAcceptAll(node, it, -1);
            string now = Where(it);

            bool moved = now != from || it.parentInventory != fromParent;
            ProbeLog.Line("[控制台] move " + it.identifier + "（uniqueId " + uid + "）" + from + " → " + label + "：剩 " + left + " 份没放下，现在在 " + now);
            var sb = new StringBuilder();
            sb.Append("from=").Append(from).Append("\nto=").Append(label).Append("\nleft=").Append(left).Append(" 份没放下（共 ").Append(units).Append(" 份）\n");
            sb.Append("#item|uid|id|count|rounds|at|name|scale\n").Append(DevConsole.Row(it)).Append('\n');
            sb.Append("走的是：GeneralHelper.MayPlayerInsertInto → GraphUtils.TryAcceptAll → SlotMarker.TryAcceptOnce（玩家拖放落下的同一个函数和格子回调；拖起、按鼠标位置挑格不走，不证明拖放手势）\n");
            ok = left <= 0 && moved;
            if (!ok) sb.Insert(0, left > 0 && !moved ? "没放进去：格子不收（mayInventoryAddItemFunc 拒了、放不下或行动点不够，看 log）\n" : "没全放进去：剩下的还在原处，或被拆成了几件（items id= 看）\n");
            return sb.ToString();
        }





        internal static string ModScan(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string id = r.Get("id") ?? r.P(0) ?? "nightrun";
            string text;
            try { text = ModSecurityDebug.Scan(id); }
            catch (Exception e) { return "原版 ModSecurityDebug.Scan 抛了异常：" + e.GetType().Name + ": " + e.Message; }
            ok = !string.IsNullOrEmpty(text) && text.IndexOf("Cannot scan", StringComparison.Ordinal) < 0 && text.IndexOf("No mod with ID", StringComparison.Ordinal) < 0;
            ProbeLog.Line("[控制台] modscan " + id + "：" + (text ?? "").Replace("\n", " | ").Replace("\r", ""));
            return text ?? "";
        }


        private static bool RunPlace(string where)
        {
            if (string.IsNullOrEmpty(where)) return false;
            string w = where;
            int dot = w.IndexOf(".in", StringComparison.Ordinal);
            if (dot > 0) w = w.Substring(0, dot);
            return w == "ground" || w == "backpack" || w == "pocket.left" || w == "pocket.right" || w == "loot" || w == "capture" || w == "trash" || w.StartsWith("gear.");
        }

        private static string Where(GameItem it)
        {
            try { return DevLayoutExport.ItemWhere(it); } catch (Exception) { return "?"; }
        }

        private static GameSlotInventory GearSlot(string name)
        {
            for (int i = 0; i < GearWindow.DevSlotCount; i++)
            {
                string n = i == 0 ? "gear.left" : i == 1 ? "gear.right"
                    : i >= GearWindow.FirstArmorSlot && i < GearWindow.FirstUtilitySlot ? "gear.armor" + (i - GearWindow.FirstArmorSlot + 1)
                    : "gear.util" + (i - GearWindow.FirstUtilitySlot + 1);
                if (n == name) return GearWindow.DevSlot(i);
            }
            return null;
        }












        internal static string Mod(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string what = (r.P(0) ?? "list").ToLowerInvariant();
            string id = r.Get("id") ?? r.P(1);
            switch (what)
            {
                case "list":
                {
                    var sb = new StringBuilder();
                    sb.Append("#mod|id|enabled|running|trust|approved|source|name|error\n");
                    List<LoadedMod> mods = ModLoader.Mods;
                    if (mods != null)
                        foreach (LoadedMod m in mods)
                        {
                            if (m == null || m.Manifest == null) continue;
                            ModTrustRecord rec = null;
                            try { rec = ModTrust.Get(m.Manifest.ID); } catch (Exception) { }
                            sb.Append("mod|").Append(m.Manifest.ID).Append('|').Append(ModLoader.IsModEnabled(m.Manifest.ID) ? "1" : "0").Append('|').Append(m.IsEnabled ? "1" : "0")
                              .Append('|').Append(m.TrustState).Append('|').Append(rec != null ? "1 " + rec.approvedAt : "0").Append('|').Append(m.Source)
                              .Append(m.WorkshopId != 0 ? ":" + m.WorkshopId : "").Append('|').Append((m.Manifest.Name ?? "").Replace("|", "/")).Append('|').Append((m.LoadError ?? "").Replace("|", "/").Replace("\n", " ")).Append('\n');
                        }
                    sb.Append("restart_required=").Append(ModLoader.RestartRequired ? "1" : "0").Append('\n');
                    sb.Append("enabled 是存档里的开关（下次开游戏用），running 是这次开游戏时有没有加载；approved 是 modTrust 里有没有批准记录");
                    ok = true;
                    return sb.ToString();
                }
                case "open":
                {
                    ModUIManager ui = ModUIManager.Instance;
                    if (ui == null) return "没有模组界面（ModUIManager.Instance 是空；它在主菜单）";
                    ui.OpenPanel();
                    if (!string.IsNullOrEmpty(id))
                    {
                        if (ModLoader.Mods == null || ModLoader.Mods.Find(m => m != null && m.Manifest != null && m.Manifest.ID == id) == null) return "打开了模组界面，但没有 id 是 " + id + " 的 mod（mod list 看）";
                        ui.OnModElementClicked(id, null);
                    }
                    ok = true;
                    return "打开了模组界面" + (id != null ? "，选中了 " + id + "（enabled=" + (ModLoader.IsModEnabled(id) ? "1" : "0") + "）" : "") +
                           "。启用、停用要真鼠标点界面上的按钮（layout kind=button 看位置），控制台点不了：原版只认玩家（见 mod enable 的说明）";
                }
                case "enable":
                case "disable":
                {
                    bool on = what == "enable";
                    string state = "";
                    if (!string.IsNullOrEmpty(id))
                    {
                        LoadedMod m = ModLoader.Mods != null ? ModLoader.Mods.Find(x => x != null && x.Manifest != null && x.Manifest.ID == id) : null;
                        ModTrustRecord rec = null;
                        try { rec = ModTrust.Get(id); } catch (Exception) { }
                        state = m == null ? "没有 id 是 " + id + " 的 mod（mod list 看）\n"
                            : "现在：" + id + " enabled=" + (ModLoader.IsModEnabled(id) ? "1" : "0") + " running=" + (m.IsEnabled ? "1" : "0") + " approved=" + (rec != null ? "1" : "0") + "\n";
                    }
                    return state + "做不到：原版不让 mod " + (on ? "启用" : "停用") + "别的 mod。ModLoader.SetModEnabled / ApproveAndEnable、ModTrust.Approve / Revoke 都标了 [ModRestricted(\"loader-target\")]" +
                           "（\"enables or disables mods, which only the player does\"）：DLL 里引用它们整个 mod 加载时被拒；运行时 ModLoader.RequireNoMod 按调用栈拒绝 mod 发起的调用，替玩家点模组界面的按钮也一样被拒。\n" +
                           "要换开关：在主菜单 mod open <id> 打开模组界面并选中那一行，用真鼠标点一下启用 / 停用（停用会撤掉批准记录；启用时原版 CheckEnable 不要求确认就直接批准，要确认会弹框），然后重启游戏才生效（SetModEnabled 设 RestartRequired）。启用别人的 mod 前先扫 DLL";
                }
                default:
                    return "mod 只认 list / open <id> / enable <id> / disable <id>";
            }
        }




        private const string PowderGrams = "VGE_POWDER_GRAMS_INT", PowderCap = "VGE_POWDER_CAPACITY_INT", PowderSchema = "VGE_POWDER_SCHEMA_INT";






        internal static string Powder(ConsoleRequest r, int value, out bool ok)
        {
            ok = false;
            int uid = r.Int("uid", 0);
            GameItem it = DevConsole.FindByUid(uid);
            if (it == null) return "找不到 uid=" + uid + " 的物品（items id=gunpowder 看编号）";
            if (!it.IsTag(PowderGrams) || !it.IsTag(PowderSchema))
                return it.identifier + " 没有 " + PowderGrams + " / " + PowderSchema + " 标签：不是原版枪械拓展的火药，或是还没换算过的旧罐子（指一下它的提示框，那个 mod 会自己换算）\n" + DevConsole.Row(it);
            int cap = it.IsTag(PowderCap) ? it.GetTagReadonly(PowderCap).GetInt() : int.MaxValue;
            int before = it.GetTagReadonly(PowderGrams).GetInt();
            int v = Math.Max(0, Math.Min(value, cap));
            it.ModifyTag(PowderGrams, t => t.Enable().SetInt(v));
            int now = it.GetTagReadonly(PowderGrams).GetInt();
            ProbeLog.Line("[控制台] 火药 " + it.identifier + "（uniqueId " + uid + "）" + before + " → " + now + " 克（容量 " + (cap == int.MaxValue ? "?" : cap.ToString()) + "）");
            ok = now == v;
            return "powder=" + before + " → " + now + " 克（容量 " + (cap == int.MaxValue ? "?" : cap.ToString()) + "）" + (v != value ? "，" + value + " 超出容量，按容量算" : "") +
                   "\n价钱没跟着改（它的 SetGrams 会按克数重算，那个 mod 下次倒火药时自己算）\n" + DevConsole.Row(it);
        }







        internal static string GunClass(ConsoleRequest r, string mark, out bool ok)
        {
            ok = false;
            int uid = r.Int("uid", 0);
            GameItem it = DevConsole.FindByUid(uid);
            if (it == null) return "找不到 uid=" + uid + " 的物品（items 看编号）";
            if (string.IsNullOrEmpty(mark)) return "set gunclass <pistol|smg|shotgun|rifle|sniper|mg> uid=<编号> [one_hand=1] [fire=N] [acc=N] [ergo=N]";
            it.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(mark));
            if (r.Int("one_hand", 0) == 1) it.ModifyTag(GameBridge.GunOneHandTag, t => t.Enable());
            if (r.Int("revolver", 0) == 1) it.ModifyTag(GameBridge.GunRevolverTag, t => t.Enable());
            int fire = r.Int("fire", -1), acc = r.Int("acc", -1);
            if (fire >= 0) it.ModifyTag("GUN_CURRENT_FIREPOWER_TAG", t => t.Enable().SetInt(fire));
            if (acc >= 0) it.ModifyTag("GUN_CURRENT_ACCURACY_TAG", t => t.Enable().SetInt(acc));
            int ergo = r.Int("ergo", -1);
            if (ergo >= 0) it.ModifyTag("GUN_CURRENT_ERGONOMICS_TAG", t => t.Enable().SetInt(ergo));
            ProbeLog.Line("[控制台] " + it.identifier + "（uniqueId " + uid + "）挂类别 " + mark + "，火力 " + GameBridge.Tag(it, "GUN_CURRENT_FIREPOWER_TAG") + " 精准度 " + GameBridge.Tag(it, "GUN_CURRENT_ACCURACY_TAG") + " 人机工效 " + GameBridge.Tag(it, "GUN_CURRENT_ERGONOMICS_TAG"));
            ok = true;
            return "gunclass=" + mark + " 火力=" + GameBridge.Tag(it, "GUN_CURRENT_FIREPOWER_TAG") + " 精准度=" + GameBridge.Tag(it, "GUN_CURRENT_ACCURACY_TAG") + " 人机工效=" + GameBridge.Tag(it, "GUN_CURRENT_ERGONOMICS_TAG") + "\n" + DevConsole.Row(it);
        }








        internal static string History(ConsoleRequest r, int n, out bool ok)
        {
            ok = false;
            int uid = r.Int("uid", 0);
            GameItem it = DevConsole.FindByUid(uid);
            if (it == null) return "找不到 uid=" + uid + " 的物品（items 看编号）";
            n = Math.Max(0, Math.Min(n, 40));
            string[] kinds = (r.Get("kinds") ?? "c,l,r,m").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string k in kinds)
                if (k != "c" && k != "l" && k != "r" && k != "m") return "kinds 只认 c / l / r / m（逗号分隔）：" + k;
            if (kinds.Length == 0) return "kinds 不能空";
            int b = r.Int("b", 0);
            int before = it.IsTag("VGE_HIST_N_INT") ? it.GetTagReadonly("VGE_HIST_N_INT").GetInt() : 0;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < n; i++)
            {
                string text = kinds[i % kinds.Length] + "," + (i + 1) + "," + b;
                it.ModifyTag("VGE_HIST_" + i + "_STRING", t => t.Enable().SetString(text));
                sb.Append(i).Append('=').Append(text).Append(' ');
            }
            it.ModifyTag("VGE_HIST_N_INT", t => t.Enable().SetInt(n));
            int now = it.GetTagReadonly("VGE_HIST_N_INT").GetInt();
            ProbeLog.Line("[控制台] 经历 " + it.identifier + "（uniqueId " + uid + "）" + before + " → " + now + " 条");
            ok = now == n;
            return "history=" + before + " → " + now + " 条：" + sb.ToString().TrimEnd() + "\n" + DevConsole.Row(it);
        }
    }
}
#endif
