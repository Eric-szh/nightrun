using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{










    internal static class GearCase
    {
        public const string Id = "nightrun.gearcase";
        public const string Sprite = "nightrun_gearcase";
        public const int BasePages = 3;
        public const int MaxPages = 6;
        public const int FirstKitPages = 2;
        public const int Slots = 6;
        public const int Price = 300;
        public const int MedW = 4, MedH = 3;
        private const string PageTag = "nightrun.gearcase_page";
        private const string ExtraTag = "nightrun.gearcase_extra";
        private const string NamesTag = "nightrun.gearcase_names";


        internal sealed class Parts
        {
            public GameItem Item;
            public PixelWindow Window;
            public MachineryTabs Tabs;
            public bool Showing, Fitting;
            public readonly List<MachineryPanelRow> Rows = new List<MachineryPanelRow>();
            public readonly List<MachineryPanel[]> Panels = new List<MachineryPanel[]>();
            public readonly GameSlotInventory[,] Slot = new GameSlotInventory[MaxPages, GearCase.Slots];
            public readonly GameGridInventory[] Med = new GameGridInventory[MaxPages];
            public readonly TwoHandGhost[,] Ghost = new TwoHandGhost[MaxPages, 2];
        }

        private static readonly Dictionary<PixelWindow, Parts> _parts = new Dictionary<PixelWindow, Parts>();

        public static bool Is(GameItem item) { return item != null && item.identifier == Id; }

        public static Parts Of(GameItem item)
        {
            Parts p;
            if (!Is(item) || item.contentWindow == null || !_parts.TryGetValue(item.contentWindow, out p)) return null;
            p.Item = item;
            return p;
        }

        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Sprite);
            item.name = Loc.T("nightrun.gearcase.name");
            item.shortDescription = Loc.T("nightrun.gearcase.desc");
            item.unitValue = Price;
            AudioHelper.InitArmour(item);
            ProbeLog.Try("装备箱：建格子", () => Build(item));
            DragRules.Attach(item);
            return item;
        }

        private static void Build(GameItem item)
        {
            if (item.contentWindow != null) return;
            var p = new Parts { Item = item, Tabs = new MachineryTabs() };
            for (int page = 0; page < BasePages; page++) AddPage(p, page);
            p.Tabs.onChanged = i => ProbeLog.Try("装备箱：换页", () => { if (!p.Showing) SetPage(p.Item, i); });
            p.Tabs.onRenameRequest = i => ProbeLog.Try("装备箱：改页名", () => Rename(p, i));
            PixelWindow w = new PixelWindow(true, item.name, WindowStyle.Machinery);
            w.Attach(p.Tabs);
            item.SetContentWindow(w);
            p.Window = w;
            _parts[w] = p;
            w.openCallback = () => ProbeLog.Try("装备箱：打开", () => Show(p));
            w.AddInventoryStateChangeAction(() => ProbeLog.Try("装备箱：铺满", () => { UpdateHands(p); Fit(p); }));
            Show(p);
        }

        private static void AddPage(Parts p, int page)
        {
            string armor = Loc.T("nightrun.gear.armor"), util = Loc.T("nightrun.gear.utility");
            string[] labels = { Loc.T("nightrun.gear.left"), Loc.T("nightrun.gear.right"), armor, armor, util, util };
            var slots = new MachineryPanel[Slots];
            for (int i = 0; i < Slots; i++)
            {
                int index = i;
                var slot = new GameSlotInventory(3, 3, false, false);
                slot.mayInventoryAddItemFunc = (it, inv) => Accepts(index, it) && HandFree(p, page, index, it, true) && PlateFree(p, page, index, it, true);
                slot.maxSlotAddItemFunc = (it, inv, at) => Accepts(index, it) && HandFree(p, page, index, it, false) && PlateFree(p, page, index, it, false) ? 1 : 0;
                if (i < 2)
                {
                    p.Ghost[page, i] = new TwoHandGhost();
                    slot.onSlotAddItemEndFunc = (it, inv, marker) => ProbeLog.Try("装备箱：双手持握", () => { UpdateHands(p); Fit(p); });
                    slot.onSlotRemoveItemEndFunc = (it, inv, marker) => ProbeLog.Try("装备箱：双手持握", () => { UpdateHands(p); Fit(p); });
                }
                p.Slot[page, i] = slot;
                slots[i] = MachineHelper.Panel(labels[i], slot, "nightrun_case_" + page + "_" + i, true);
            }
            var med = new GameGridInventory(MedW, MedRows(p.Item));
            med.mayInventoryAddItemFunc = (it, inv) => AcceptsMed(it);
            p.Med[page] = med;
            MachineryPanel medPanel = MachineHelper.Panel(Loc.T("nightrun.gearcase.med_grid_label"), med, "nightrun_case_" + page + "_med", true);

            var panels = new[] { slots[0], slots[1], slots[4], medPanel, slots[2], slots[3], slots[5] };
            var row = new MachineryPanelRow(panels).SetColumns(4);
            p.Panels.Add(panels);
            p.Rows.Add(row);
            p.Tabs.AddTab(PageName(p.Item, page), row);
        }





        private static bool HandFree(Parts p, int page, int index, GameItem it, bool say)
        {
            if (index > 1) return true;
            try
            {
                GameItem there = p.Slot[page, 1 - index].childItem;
                if (there == null || there == it) return true;
                string why = GearWindow.TwoHandText(index, it, there, GameBridge.NeedsTwoHands(there, RunSession.Cfg), GameBridge.NeedsTwoHands(it, RunSession.Cfg));
                if (why == null) return true;
                if (say) SayRefuse(p, page, index, it, why);
                return false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 装备箱双手判断出错: " + e.GetType().Name + ": " + e.Message);
                return true;
            }
        }


        internal static bool ArmorPairOf(GameItem item, out GameItem a, out GameItem b)
        {
            a = b = null;
            GameInventory inv = item != null ? item.parentInventory : null;
            if (inv == null) return false;
            foreach (Parts p in _parts.Values)
                for (int page = 0; page < MaxPages; page++)
                {
                    GameSlotInventory first = p.Slot[page, GearWindow.FirstArmorSlot], second = p.Slot[page, GearWindow.FirstArmorSlot + 1];
                    if (inv != first && inv != second) continue;
                    a = first.childItem;
                    b = second.childItem;
                    return true;
                }
            return false;
        }





        private static bool PlateFree(Parts p, int page, int index, GameItem it, bool say)
        {
            if (index != 2 && index != 3) return true;
            try
            {
                if (!GearWindow.WouldSecondPlate(it, p.Slot[page, 2].childItem, p.Slot[page, 3].childItem)) return true;
                if (say) SayRefuse(p, page, index, it, Loc.T("nightrun.gear.one_plate", it.name, Loc.T("nightrun.gear.armor")));
                return false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 装备箱护甲板判断出错: " + e.GetType().Name + ": " + e.Message);
                return true;
            }
        }



        private static Parts _sayParts; private static int _sayPage, _sayIndex; private static GameItem _sayItem; private static string _sayWhy;
        private static float _sayAt; private static bool _sayPolling;

        private static void SayRefuse(Parts p, int page, int index, GameItem it, string why)
        {
            if (!UnityEngine.Input.GetMouseButton(0)) { Toast.Bad(why); return; }
            _sayParts = p; _sayPage = page; _sayIndex = index; _sayItem = it; _sayWhy = why; _sayAt = UnityEngine.Time.unscaledTime;
            if (_sayPolling) return;
            _sayPolling = true;
            ModHelper.Delay(NightRunMod.Id, 0.05f, SayPoll);
        }

        private static void SayPoll()
        {
            if (UnityEngine.Input.GetMouseButton(0)) { ModHelper.Delay(NightRunMod.Id, 0.05f, SayPoll); return; }
            _sayPolling = false;
            ProbeLog.Try("装备箱：松手后弹拒收原因", () =>
            {

                if (_sayItem == null || UnityEngine.Time.unscaledTime - _sayAt > 0.15f) return;
                GameSlotInventory slot = _sayParts.Slot[_sayPage, _sayIndex];
                if (slot != null && slot.childItem == _sayItem) return;
                Toast.Bad(_sayWhy);
            });
            _sayItem = null; _sayParts = null;
        }


        private static void UpdateHands(Parts p)
        {
            for (int page = 0; page < p.Panels.Count; page++)
                for (int h = 0; h < 2; h++)
                {
                    GameSlotInventory slot = p.Slot[page, h];
                    if (slot == null) continue;
                    GameItem there = p.Slot[page, 1 - h].childItem;
                    GameItem gun = there != null && GameBridge.NeedsTwoHands(there, RunSession.Cfg) ? there : null;
                    string label = Loc.T(h == 0 ? "nightrun.gear.left" : "nightrun.gear.right");
                    p.Ghost[page, h].Update(slot, p.Panels[page][h], label, gun, "装备箱第 " + (page + 1) + " 页" + (h == 0 ? "左手" : "右手"));
                    slot.SetTooltipName(gun != null ? Loc.T("nightrun.gear.slot_tip_twohand", label, gun.name) : Loc.T("nightrun.gear.slot_tip", label));
                }
        }





        private static void Fit(Parts p)
        {
            if (p.Fitting) return;
            p.Fitting = true;
            try
            {
                for (int k = 0; k < p.Rows.Count; k++)
                {
                    foreach (MachineryPanel m in p.Panels[k]) { m.SetMinWidth(0); m.ResizePixels(0, 0); }
                    p.Rows[k].Validate();
                }
                p.Tabs.Validate();
                int full = p.Tabs.widthPixels;
                for (int k = 0; k < p.Rows.Count; k++)
                {
                    int gap = full - p.Rows[k].widthPixels;
                    if (gap <= 0) continue;
                    MachineryPanel top = p.Panels[k][0], bottom = p.Panels[k][4];
                    int to = System.Math.Max(top.widthPixels, bottom.widthPixels) + gap;
                    top.SetMinWidth(to);
                    bottom.SetMinWidth(to);
                    top.Validate();
                    bottom.Validate();
                    p.Rows[k].Validate();
                }
                p.Tabs.Validate();
                p.Window.Validate();
            }
            finally { p.Fitting = false; }
        }


        public static int PageCount(GameItem item)
        {
            if (!Is(item) || !item.IsTag(ExtraTag)) return BasePages;
            int v = item.GetTagReadonly(ExtraTag).GetInt();
            return BasePages + (v < 0 ? 0 : v > MaxPages - BasePages ? MaxPages - BasePages : v);
        }




        internal static int MedRows(GameItem item)
        {
            int extra = PageCount(item) - BasePages;
            return MedH + (extra <= 0 ? 0 : extra - 1);
        }


        private static void ResizeMeds(Parts p)
        {
            int rows = MedRows(p.Item);
            foreach (GameGridInventory med in p.Med)
                if (med != null && med.inventoryShape.height != rows) med.SetShape(MedW, rows);
        }


        internal static void EnsurePages(GameItem item)
        {
            Parts p = Of(item);
            if (p == null) return;
            int want = PageCount(item);
            ResizeMeds(p);
            if (p.Tabs.count >= want) return;
            p.Showing = true;
            try { while (p.Tabs.count < want) AddPage(p, p.Tabs.count); }
            finally { p.Showing = false; }
            Fit(p);
        }


        internal static bool Expand(GameItem item, GameItem kit)
        {
            if (!Is(item) || kit == null || PageCount(item) >= MaxPages || Of(item) == null) return false;
            int extra = PageCount(item) - BasePages;
            int next = System.Math.Min(MaxPages - BasePages, extra + (extra == 0 ? FirstKitPages : 1));
            item.ModifyTag(ExtraTag, t => t.Enable().SetInt(next));
            EnsurePages(item);
            item.unitValue += kit.unitValue;
            kit.Destroy();
            ProbeLog.Line("[装备箱] 扩建到 " + PageCount(item) + " 页");
            return true;
        }

        private static string[] Names(GameItem item)
        {
            var names = new string[MaxPages];
            string raw = item != null && item.IsTag(NamesTag) ? item.GetTagReadonly(NamesTag).GetString() : "";
            string[] got = (raw ?? "").Split('\n');
            for (int k = 0; k < MaxPages; k++) names[k] = k < got.Length ? got[k] : "";
            return names;
        }

        internal static string PageName(GameItem item, int page)
        {
            string n = Names(item)[page];
            return n.Trim().Length > 0 ? n : Loc.T("nightrun.gearcase.tab", page + 1);
        }

        internal static void SetPageName(GameItem item, int page, string name)
        {
            Parts p = Of(item);
            if (p == null || page < 0 || page >= p.Tabs.count) return;
            string clean = (name ?? "").Replace('\n', ' ').Trim();
            if (clean.Length > 12) clean = clean.Substring(0, 12);
            string[] names = Names(item);
            names[page] = clean;
            string joined = string.Join("\n", names);
            item.ModifyTag(NamesTag, t => t.Enable().SetString(joined));
            p.Tabs.SetCaption(page, PageName(item, page));
            Fit(p);
        }

        private static void Rename(Parts p, int page)
        {
            LabelerBlueUIManager ui = LabelerBlueUIManager.Instance;
            if (ui == null) return;
            ui.OpenUI(Names(p.Item)[page], s => SetPageName(p.Item, page, s), () => SetPageName(p.Item, page, ""), 12);
        }


        internal static bool Accepts(int i, GameItem it)
        {
            if (it == null || Is(it) || !GeneralHelper.IsItemOwned(it)) return false;
            if (i < 2) return HandItem(it);
            if (i < 4) return GearWindow.IsArmorItem(it);
            return GameBridge.IsUtilityItem(it) && !ArmorDefs.IsLining(it.identifier) && !MyArm.Is(it);
        }


        internal static bool AcceptsMed(GameItem it)
        {
            if (it == null || !GeneralHelper.IsItemOwned(it)) return false;
            int key;
            return it.IsGameItemType("MEDICAL") || GameBridge.AmmoKeyOf(it, out key);
        }

        private static bool HandItem(GameItem it)
        {
            WeaponClass cls;
            return GameBridge.IsGunItem(it) || GameBridge.TryMeleeClass(it, out cls)
                || it.identifier == "flashlight" || it.identifier == Abilities.RiotShieldId;
        }


        public static int Page(GameItem item)
        {
            if (!Is(item) || !item.IsTag(PageTag)) return 0;
            int v = item.GetTagReadonly(PageTag).GetInt();
            return v < 0 || v >= PageCount(item) ? 0 : v;
        }

        public static void SetPage(GameItem item, int page)
        {
            Parts p = Of(item);
            if (p == null || page < 0 || page >= PageCount(item)) return;
            item.ModifyTag(PageTag, t => t.Enable().SetInt(page));
            Show(p);
            ProbeLog.Line("[装备箱] 选第 " + (page + 1) + " 页");
        }

        private static void Show(Parts p)
        {
            EnsurePages(p.Item);
            p.Showing = true;
            try
            {
                for (int k = 0; k < p.Tabs.count; k++) p.Tabs.SetCaption(k, PageName(p.Item, k));
                p.Tabs.Select(Page(p.Item));
            }
            finally { p.Showing = false; }
            ProbeLog.Try("装备箱：双手持握", () => UpdateHands(p));
            Fit(p);
        }


        internal sealed class Rule : DragRule
        {
            public override string Tag { get { return "扩建装备箱"; } }
            public override bool IsDragged(GameItem d) { return d.identifier == StorageExpansionHelper.IDENTIFIER; }
            public override bool IsTarget(GameItem t) { return Is(t); }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active && PageCount(t) < MaxPages; }
            public override bool Do(GameItem d, GameItem t) { return Expand(t, d); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "标签页满了"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                return RunSession.Active ? Loc.T("nightrun.gearcase.kit_shop") : Loc.T("nightrun.gearcase.kit_full", MaxPages);
            }
        }


        public static bool Inside(GameItem item)
        {
            GameInventory inv = item != null ? item.parentInventory : null;
            for (int d = 0; inv != null && d < 12; d++)
            {
                GameItem owner = inv.GetParentItem();
                if (owner == null) return false;
                if (Is(owner)) return true;
                inv = owner.parentInventory;
            }
            return false;
        }


        public static GameItem InStore()
        {
            foreach (GameItem it in StoreShelf.InMain(EmporiumEntry.Instance))
                if (Is(it)) return it;
            return null;
        }


        public static void Prune()
        {
            var dead = new List<PixelWindow>();
            foreach (KeyValuePair<PixelWindow, Parts> kv in _parts) if (kv.Value.Item == null || DeadItems.IsDead(kv.Value.Item)) dead.Add(kv.Key);
            foreach (PixelWindow w in dead) _parts.Remove(w);
        }
    }


    [HarmonyPatch(typeof(StorageExpansionHelper), "RestoreTabs")]
    internal static class GearCaseRestorePatch
    {
        private static void Postfix(GameItem item)
        {
            if (GearCase.Is(item)) ProbeLog.Try("装备箱：读档建页", () => GearCase.EnsurePages(item));
            if (TurretItem.Is(item)) ProbeLog.Try("炮塔：读档摆零件盘", () => TurretItem.Reshape(item));
        }

        private static Exception Cleanup(Exception ex)
        {
            if (ex != null)
            {
                ProbeLog.Line("!! 装备箱读档建页的补丁没装上，扩建出来的页读档后挂不回东西: " + ex.GetType().Name + ": " + ex.Message);
                ProbeLog.Flush();
            }
            return null;
        }
    }
}
