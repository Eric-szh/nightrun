using System;
using System.Collections.Generic;

namespace NightRun
{






















    internal static class GearWindow
    {

        public const string ArmorId = Rules.Abilities.ArmorLiningId;
        public const int MaxArmorLayers = 2;




        internal static bool IsArmorItem(GameItem item) { return item != null && (IsArmorId(item.identifier) || IsPlate(item)); }
        internal static bool IsArmorId(string id)
        {
            return Rules.ArmorDefs.IsLining(id) || id == Rules.Abilities.RatGuardId || id == Rules.Repute.HeadscarfId
                || Rules.ArmorDefs.OwnDef(id) != null;
        }



        internal static bool IsPlate(GameItem item)
        {
            if (item == null) return false;
            return Rules.ArmorDefs.IsOwnPlate(item.identifier) || ArmorHelper.IsPlate(item);
        }


        internal static bool IsVest(GameItem item)
        {
            return item != null && (item.identifier == Rules.ArmorDefs.Vest || ArmorHelper.IsPlateCarrier(item));
        }


        internal static GameItem PlateOfVest(GameItem vest)
        {
            return IsVest(vest) ? ArmorHelper.GetCarriedPlate(vest) : null;
        }


        internal static int PlatesWorn(GameItem except)
        {
            int n = 0;
            for (int k = 0; k < MaxArmorLayers; k++)
            {
                GameItem it = ArmorIn(k);
                if (it == null || it == except) continue;
                if (IsPlate(it)) n++;
                else if (IsVest(it) && PlateOfVest(it) != null) n++;
            }
            return n;
        }


        internal static bool WouldSecondPlate(GameItem item)
        {
            if (item == null) return false;
            bool brings = IsPlate(item) || IsVest(item) && PlateOfVest(item) != null;
            return brings && PlatesWorn(item) >= 1;
        }


        internal static bool VestPlateWouldBeSecond(GameItem vest, GameItem plate)
        {
            if (vest == null || plate == null || !IsPlate(plate)) return false;
            bool inSlot = false;
            for (int k = 0; k < MaxArmorLayers; k++) if (ArmorIn(k) == vest) inSlot = true;
            return inSlot && PlatesWorn(vest) >= 1;
        }







        private sealed class VestGuard
        {
            public GameItem Vest;
            public Func<GameItem, GameInventory, bool> Prev;
            public bool May(GameItem item, GameInventory inv)
            {
                if (Prev != null && !Prev(item, inv)) return false;
                if (VestPlateWouldBeSecond(Vest, item))
                {
                    OnePlateHint(item.name, Vest.name);
                    return false;
                }
                if (!DevForce && IsWorn(Vest) && RunSession.Fighting && !RunSession.GearOpenInRoom)
                {
                    BattleView.GearHint(Rules.Loc.T("nightrun.gear.in_battle", item.name, Vest.name));
                    return false;
                }
                return true;
            }


            public void Hook(GameSlotInventory slot)
            {
                if (slot == null) return;
                if (!Hooked(slot.onSlotAddItemEndFunc)) slot.onSlotAddItemEndFunc += (item, inv, marker) => Moved();
                if (!Hooked(slot.onSlotRemoveItemEndFunc)) slot.onSlotRemoveItemEndFunc += (item, inv, marker) => Moved();
            }

            private static bool Hooked(Delegate d) { if (d != null) foreach (Delegate x in d.GetInvocationList()) if (x.Target is VestGuard) return true; return false; }


            private void Moved()
            {
                if (IsWorn(Vest)) Changed();
            }
        }


        private static bool IsWorn(GameItem item)
        {
            for (int k = 0; k < MaxArmorLayers; k++) if (ArmorIn(k) == item) return true;
            return false;
        }


        internal static bool AttachVestGuard(GameItem vest)
        {
            if (!IsVest(vest)) return false;
            bool any = false;
            foreach (GameInventory inv in PlateInventories(vest))
            {
                Func<GameItem, GameInventory, bool> f = inv.mayInventoryAddItemFunc;
                if (f != null && f.Target is VestGuard) continue;
                var g = new VestGuard { Vest = vest, Prev = f };
                inv.mayInventoryAddItemFunc = g.May;
                g.Hook(inv as GameSlotInventory);
                any = true;
            }
            return any;
        }

        private static void CollectInventories(GraphNodeStorage n, int depth, HashSet<GraphNodeStorage> seen, List<GameInventory> list)
        {
            if (n == null || depth > 6 || !seen.Add(n)) return;
            GameInventory inv = n as GameInventory;
            if (inv != null) { if (!list.Contains(inv)) list.Add(inv); return; }
            List<GraphNodeStorage> kids = n.children;
            if (kids == null) return;
            foreach (GraphNodeStorage k in kids) CollectInventories(k, depth + 1, seen, list);
        }


        internal static List<GameInventory> PlateInventories(GameItem vest)
        {
            var list = new List<GameInventory>();
            if (vest == null) return list;
            var seen = new HashSet<GraphNodeStorage>();
            foreach (GraphNodeStorage c in vest.children) CollectInventories(c, 0, seen, list);
            GameItem plate = PlateOfVest(vest);
            GameInventory pin = plate != null ? plate.parentInventory : null;
            if (pin != null && !list.Contains(pin)) list.Add(pin);
            return list;
        }


        internal static void OnePlateHint(string itemName, string where)
        {
            LockHint(Rules.Loc.T("nightrun.gear.one_plate", itemName, where));
        }

        private static PixelWindow _window;

        public const int FirstArmorSlot = 2;




        public const int FirstUtilitySlot = FirstArmorSlot + MaxArmorLayers;
        private const int SlotCount = FirstUtilitySlot + Rules.Abilities.UtilitySlots;
        private static readonly GameSlotInventory[] _slot = new GameSlotInventory[SlotCount];
        private static readonly MachineryPanel[] _panel = new MachineryPanel[SlotCount];
        private static MachineryPanelRow _row;
        private static int _openW;


        internal static int OpenWidthPixels { get { return _window != null ? _openW : 0; } }


        internal static GameItem ArmorIn(int k) { return k >= 0 && k < MaxArmorLayers ? ItemIn(FirstArmorSlot + k) : null; }


        internal static List<GameItem> ArmorItems()
        {
            var list = new List<GameItem>();
            for (int k = 0; k < MaxArmorLayers; k++) { GameItem it = ArmorIn(k); if (it != null && it.identifier != Rules.Repute.HeadscarfId) list.Add(it); }
            return list;
        }




        internal static List<GameItem> ArmorPieceItems()
        {
            var list = new List<GameItem>();
            foreach (GameItem it in ArmorItems())
            {
                GameItem plate = PlateOfVest(it);
                if (plate != null) list.Add(plate);
                list.Add(it);
            }
            return list;
        }


        internal static GameItem HeadscarfIn()
        {
            for (int k = 0; k < MaxArmorLayers; k++) { GameItem it = ArmorIn(k); if (it != null && it.identifier == Rules.Repute.HeadscarfId) return it; }
            return null;
        }

        private static bool IsArmorSlot(int index) { return index >= FirstArmorSlot && index < FirstArmorSlot + MaxArmorLayers; }

        private static bool IsUtilitySlot(int index) { return index >= FirstUtilitySlot && index < SlotCount; }


        internal static List<GameItem> UtilityItems()
        {
            var list = new List<GameItem>();
            for (int i = FirstUtilitySlot; i < SlotCount; i++) { GameItem it = ItemIn(i); if (it != null) list.Add(it); }
            return list;
        }


        internal static List<GameItem> SlotItems()
        {
            var list = new List<GameItem>();
            for (int i = 0; i < SlotCount; i++) { GameItem it = ItemIn(i); if (it != null) list.Add(it); }
            return list;
        }


        internal static PixelWindow DevWindow { get { return _window; } }

        internal static PixelWindow Window { get { return _window; } }

        internal static GameSlotInventory DevSlot(int i) { return i >= 0 && i < SlotCount ? _slot[i] : null; }
        internal const int DevSlotCount = SlotCount;
        private static readonly UnityEngine.UI.Image[] _ghost = new UnityEngine.UI.Image[2];
        private static readonly string[] _ghostOf = new string[2];
        private static Carried _carried;
        private static Action<int, int, int> _onChanged;
        private static bool _closing;

        private static bool _silent;





        internal static bool TakeFromHand(int hand, GameItem item)
        {
            if (hand < 0 || hand > 1 || _window == null || _slot[hand] == null || item == null || _slot[hand].childItem != item) return false;
            bool expelled = false;
            _silent = true;
            try
            {
                ProbeLog.Try("关上手里那件的内容窗口", () => item.CloseContentWindow(true));
                expelled = _slot[hand].Expel(item);
            }
            finally { _silent = false; }
            ProbeLog.Try("装备格提示", UpdateTooltips);
            ProbeLog.Try("双手持握灰图", UpdateGhosts);
            return expelled && item.parentInventory == null;
        }

        public static void Open(Carried carried, Action<int, int, int> onChanged)
        {
            Close(true);
            _carried = carried;
            _onChanged = onChanged;
            _closing = false;
            _docked = true;



            _window = new PixelWindow(false, NightRun.Rules.Loc.T("nightrun.gear.title"), WindowStyle.Machinery);

            string armorLabel = NightRun.Rules.Loc.T("nightrun.gear.armor");

            string utilLabel = NightRun.Rules.Loc.T("nightrun.gear.utility");
            string[] labels = { HandLabel(0), HandLabel(1), armorLabel, armorLabel, utilLabel, utilLabel };
            string[] roles = { "nightrun_left", "nightrun_right", "nightrun_armor", "nightrun_armor2", "nightrun_utility", "nightrun_utility2" };
            var panels = new MachineryPanel[_slot.Length];
            for (int i = 0; i < _slot.Length; i++)
            {
                int index = i;


                var slot = new DropAtMouseSlot(3, 3);

                slot.SetTooltipName(IsUtilitySlot(i) ? NightRun.Rules.Loc.T("nightrun.gear.slot_tip_utility", labels[i]) : NightRun.Rules.Loc.T("nightrun.gear.slot_tip", labels[i]));
                slot.mayInventoryAddItemFunc = (item, inv) => MayAdd(index, item);

                if (index < 2) slot.mayInventoryRemoveItemFunc = (item, inv) => MayRemove(index, item);

                if (index == FirstUtilitySlot) slot.mayInventoryRemoveItemFunc = (item, inv) => !MyArm.Is(item);
                slot.onSlotAddItemEndFunc = (item, inv, marker) => Changed();
                slot.onSlotRemoveItemEndFunc = (item, inv, marker) => Changed();
                _slot[i] = slot;
                panels[i] = MachineHelper.Panel(labels[i], slot, roles[i], true);
                _panel[i] = panels[i];
            }
            for (int h = 0; h < 2; h++) { _ghost[h] = null; _ghostOf[h] = null; }





            int[] order = { 0, 1, FirstUtilitySlot, FirstArmorSlot, FirstArmorSlot + 1, FirstUtilitySlot + 1 };
            var shown = new MachineryPanel[order.Length];
            for (int k = 0; k < order.Length; k++) shown[k] = panels[order[k]];
            _row = new MachineryPanelRow(shown).SetColumns(3);
            _window.Attach(_row);
            _window.Validate();
            _openW = _window.widthPixels;
            _window.Show();
            UpdateTooltips();
            ProbeLog.Try("双手持握灰图", UpdateGhosts);
            _triedH = -1;



            _placed = false;
            _waitTries = 0;
            UnityEngine.RectTransform mr = _window.rectTransform;
            if (mr != null) { _homePos = mr.anchoredPosition; mr.anchoredPosition = new UnityEngine.Vector2(-20000f, 0f); }
            Place();

            if (BagDock.Night && BagDock.Current == BagDock.Mode.Collapsed) { _docked = false; _window.Hide(); }

            _watchToken++;
            Watch(_watchToken);
            ProbeLog.Line("[装备] 装备窗口已打开：左手、右手、两个护甲格、两个辅助格，三列（" + _window.widthPixels + "×" + _window.heightPixels + "）");
        }

        private static int _watchToken;
        private static bool _docked = true;






        internal static void Dock(bool show)
        {
            bool was = _docked;
            _docked = show;
            if (_window == null) return;
            if (show && !was) _setBagPos = null;
            if (!show && _window.IsVisible()) _window.Hide();
            else if (show && !_window.IsVisible()) { _window.Show(); _setBagPos = null; Place(); }
        }



        internal static string DevRect()
        {
            if (_window == null || _window.rectTransform == null) return "";
            UnityEngine.RectTransform r = _window.rectTransform;
            return "（左上角 " + r.anchoredPosition + "，" + _window.widthPixels + "×" + _window.heightPixels + "，缩放 " + r.localScale.x.ToString("0.###")
                + "，拖过的位置 " + (GearDrag.DevPos.HasValue ? GearDrag.DevPos.Value.ToString() : "无") + "）";
        }

        internal static bool DevShown { get { return _window != null && _window.IsVisible(); } }

        private static int _triedH = -1;
        private static bool _placed;
        private static int _waitTries;
        private static UnityEngine.Vector2 _homePos;
        private const int PlaceWaitMax = 150;

        private static void Watch(int token)
        {
            if (token != _watchToken || _window == null || _closing) return;

            if (_window.rectTransform == null)
            {
                ProbeLog.Try("丢下没收尾的夜行", () => RunSession.ForgetStale("装备窗口跟着场景没了"));
                return;
            }
            ProbeLog.Try("看装备窗口", () =>
            {


                bool othersHid = _docked && BagDock.HiddenByOthers(BagDock.Bag);
                if (othersHid && _window.IsVisible())
                {
                    _window.Hide();
                    ProbeLog.Line("[装备] 外出窗口被藏起来了（别的 mod），装备窗口跟着藏");
                }
                else if (!othersHid && !_window.IsVisible() && _docked)
                {
                    _window.Show();
                    ProbeLog.Line("[装备] 装备窗口被关掉了，已重新显示");
                    ProbeLog.Flush();
                }
                GearDrag.SaveIfDirty();
                Place();
                if (!_placed && ++_waitTries >= PlaceWaitMax)
                {
                    _placed = true;
                    if (_window.rectTransform != null) _window.rectTransform.anchoredPosition = _homePos;
                    ProbeLog.Line("[装备] 等了约 3 秒还量不到原版背包窗口的位置，装备窗口放回原来的位置 " + _homePos);
                    ProbeLog.Flush();
                }
            });
            ModHelper.Delay(NightRunMod.Id, _placed ? 0.5f : 0.02f, () => Watch(token));
        }

























        private static UnityEngine.Vector2 SlideBag(PixelWindow bag, UnityEngine.Vector2 bp)
        {
            UnityEngine.RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as UnityEngine.RectTransform : null;
            if (canvas == null || host.localScale.x <= 0f) return bp;
            float canvasW = canvas.rect.width, scale = host.localScale.x;
            if (ForeignManaged(bag, bp)) return bp;
            float home = (int)canvasW / 2.1f - bag.widthPixels / 2;
            bool side = RouteView.IsOpen || BattleView.IsOpen;
            float limit = side ? (SideCol.SlabLeft - SideCol.Gap - 960f) * scale + canvasW / 2f : canvasW - 2f;
            float gw = _window.widthPixels, gh = _window.heightPixels, bw = bag.widthPixels, bh = bag.heightPixels;
            float hf = gh > bh && gh > 0f ? bh / gh : 1f;
            float s = gw * hf + bw > 0f ? UnityEngine.Mathf.Min(1f, (limit - 2f) / (gw * hf + bw)) : 1f;

            float tw = TrashWindow.RowWidth, th = TrashWindow.RowHeight;
            float tf = th > bh && th > 0f ? bh / th : 1f;
            float rowLimit = tw > 0f && BagDock.Current == BagDock.Mode.Open ? canvasW - 2f : limit;
            if (tw > 0f) s = UnityEngine.Mathf.Min(s, (rowLimit - 2f) / (gw * hf + bw + tw * tf));
            if (s < MinRowScale) s = MinRowScale;
            float sb = s, sg = s * hf;
            bool rescaled = SetScale(bag.rectTransform, sb) | SetScale(_window.rectTransform, sg);
            DevRowScale = s;
            TrashWindow.SetRowScale(sb * tf);
            if (BagDrag.Moved)
            {

                _setBagScale = sb;
                _setBagPos = null;
                DevBagSlid = 0f;
                return bp;
            }
            float right = UnityEngine.Mathf.Min(limit - bw * sb, rowLimit - bw * sb - tw * s * tf);
            float want = UnityEngine.Mathf.Min(UnityEngine.Mathf.Max(home, 2f + gw * sg), right);


            float wantY = -((int)canvas.rect.height - bh * sb);
            _setBagScale = sb;
            if (UnityEngine.Mathf.Abs(want - bp.x) < 0.01f && UnityEngine.Mathf.Abs(wantY - bp.y) < 0.01f && !rescaled) return bp;
            var np = new UnityEngine.Vector2(want, wantY);
            bag.rectTransform.anchoredPosition = np;
            _setBagPos = np;
            DevBagSlid = want - home;

            string slid = "[装备] 装备窗口 " + _window.widthPixels + "×" + _window.heightPixels + "，原版背包窗口 " + bag.widthPixels + "×" + bag.heightPixels + " 从 x " + bp.x + " 挪到 " + want
                + "（原版的位置 " + home + "，右边最多到 " + UnityEngine.Mathf.Round(limit) + (side ? "，右栏开着" : "") + (tw > 0f ? "，销毁窗口宽 " + tw + "、整排右边最多到 " + UnityEngine.Mathf.Round(rowLimit) : "") + "）"
                + (s < 0.999f || hf < 0.999f ? "；一排放不下，背包窗口缩到 " + sb.ToString("0.###") + "、装备窗口缩到 " + sg.ToString("0.###") : "；不缩");
            if (LogDedupe.Changed("装备窗口挪背包", slid)) ProbeLog.Line(slid);
            return np;
        }





        internal static float LayoutTop(PixelWindow bag)
        {
            UnityEngine.RectTransform rt = bag.rectTransform;
            if (BagDrag.Moved) return BagDrag.HomeY(bag, 1f);

            return UnityEngine.Mathf.Max(rt.anchoredPosition.y, rt.anchoredPosition.y + bag.heightPixels * (1f - rt.localScale.y));
        }
















        private static bool ForeignManaged(PixelWindow bag, UnityEngine.Vector2 bp)
        {
            UnityEngine.RectTransform rt = bag.rectTransform;
            if (!_foreign)
            {
                if (ModHelper.IsModRunning(ContainerResizeModId)) _foreign = true;
                else if (UnityEngine.Mathf.Abs(rt.localScale.x - _setBagScale) > 0.0005f) _foreign = true;
                else if (_setBagPos.HasValue && (bp - _setBagPos.Value).sqrMagnitude > 0.0001f) { if (++_posMismatch >= 3) _foreign = true; }
                if (!_foreign) return false;
                ProbeLog.Line("[装备] " + (ModHelper.IsModRunning(ContainerResizeModId) ? ContainerResizeModId + " 在跑，背包窗口归它管" : "背包窗口的缩放或位置被别处改了（第 " + _posMismatch + " 次）")
                    + "（缩放 " + rt.localScale.x.ToString("0.###") + "，位置 " + bp + "，我们上次设的缩放 " + _setBagScale.ToString("0.###")
                    + (_setBagPos.HasValue ? "、位置 " + _setBagPos.Value : "") + "）；之后不再挪、缩背包窗口，装备窗口贴在它左边、放不下就自己缩");
            }
            float sb = rt.localScale.x;
            float gw = _window.widthPixels, gh = _window.heightPixels, bh = bag.heightPixels * sb;
            float sg = gh > 0f ? UnityEngine.Mathf.Min(sb, bh / gh) : sb;
            if (gw > 0f) sg = UnityEngine.Mathf.Min(sg, (bp.x - 2f) / gw);
            if (sg < MinRowScale) sg = MinRowScale;
            if (SetScale(_window.rectTransform, sg))
            {

                string split = "[装备] 背包窗口归别处管：左上角 " + bp + "、缩放 " + sb.ToString("0.###") + "；装备窗口 " + _window.widthPixels + "×" + _window.heightPixels + " 缩到 " + sg.ToString("0.###");
                if (LogDedupe.Changed("装备窗口缩到（别处管）", split)) ProbeLog.Line(split);
            }
            DevRowScale = sb;

            float tw = TrashWindow.RowWidth, th = TrashWindow.RowHeight;
            float st = th > 0f ? UnityEngine.Mathf.Min(sb, bh / th) : sb;
            UnityEngine.RectTransform canvas = Ui.Host() != null ? Ui.Host().parent as UnityEngine.RectTransform : null;
            if (canvas != null && tw > 0f) st = UnityEngine.Mathf.Min(st, (canvas.rect.width - 2f - bp.x - bag.widthPixels * sb) / tw);
            TrashWindow.SetRowScale(UnityEngine.Mathf.Max(MinRowScale, st));
            return true;
        }


        private static float _setBagScale = 1f;
        private static UnityEngine.Vector2? _setBagPos;
        private static int _posMismatch;
        private static bool _foreign;


        private const string ContainerResizeModId = "eotn_container_window_resize";


        internal static bool ForeignBag
        {
            get
            {

                return _foreign || ModHelper.IsModRunning(ContainerResizeModId)
                    || ModHelper.IsModRunning("local.container.window.scale") || ModHelper.IsModRunning("afterhour_ground_drag");
            }
        }


        internal static void BagPlacedByPlayer() { _setBagPos = null; }


        private const float MinRowScale = 0.6f;


        private static bool SetScale(UnityEngine.RectTransform rt, float s)
        {
            if (rt == null || UnityEngine.Mathf.Abs(rt.localScale.x - s) < 0.0005f && UnityEngine.Mathf.Abs(rt.localScale.y - s) < 0.0005f) return false;
            rt.localScale = new UnityEngine.Vector3(s, s, 1f);
            return true;
        }


        internal static float DevBagSlid;


        internal static bool DevForeign { get { return _foreign; } }


        internal static void DevCloseLikeLeave() { Close(true); }


        internal static void DevReopen() { Open(_carried, _onChanged); }


        internal static float DevRowScale = 1f;


        internal static void Replace() { if (_window != null && !_closing) Place(); }

        private static void Place()
        {
            ProbeLog.Try("摆装备窗口", () =>
            {
                PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
                if (bag == null || _window == null) return;
                UnityEngine.RectTransform b = bag.rectTransform, m = _window.rectTransform;
                if (b == null || m == null) return;



                BagDrag.Apply(bag);
                GearDrag.Tick(_window);

                if (GearDrag.Moved) { PlaceDragged(bag); _placed = true; return; }
                UnityEngine.Vector2 bp = b.anchoredPosition;

                if (BagDock.Split)
                {
                    ProbeLog.Try("销毁窗口撑高", () => TrashWindow.FitHeight(_window.heightPixels));
                    PlaceBesideSplit(bag);
                    if (TargetBoard.IsOpen) TargetBoard.Follow();
                    _placed = true;
                    return;
                }
                TrashWindow.SetSpot(null);
                if (bp == UnityEngine.Vector2.zero && !BagDrag.Moved) return;




                if (_window.heightPixels != bag.heightPixels && _triedH != bag.heightPixels)
                {
                    _triedH = bag.heightPixels;
                    int before = _window.heightPixels;
                    _window.ResizePixels(_window.widthPixels, bag.heightPixels);
                    ProbeLog.Line("[装备] 装备窗口高 " + before + " 撑到背包窗口的 " + bag.heightPixels + "，结果 " + _window.heightPixels);
                }




                ProbeLog.Try("销毁窗口撑高", () => TrashWindow.FitHeight(bag.heightPixels));
                bp = SlideBag(bag, bp);
                if (BagDrag.Moved) { PlaceBesideMoved(bag); _placed = true; return; }
                TrashWindow.Follow();

                if (TargetBoard.IsOpen) TargetBoard.Follow();

                float sb = b.localScale.x, sg = m.localScale.x;
                var pos = new UnityEngine.Vector2(UnityEngine.Mathf.Max(2f, bp.x - _window.widthPixels * sg), bp.y - bag.heightPixels * sb + _window.heightPixels * sg);
                _placed = true;
                if (m.anchoredPosition == pos) return;
                m.anchoredPosition = pos;
                ProbeLog.Line("[装备] 背包窗口 左上角 " + bp + " 大小 " + bag.widthPixels + "x" + bag.heightPixels
                    + "；装备窗口 大小 " + _window.widthPixels + "x" + _window.heightPixels + " 摆到 " + pos);
                ProbeLog.Flush();
            });
        }






        internal static void KeepAboveBag()
        {
            PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
            if (_window == null || bag == null) return;
            UnityEngine.RectTransform m = _window.rectTransform, b = bag.rectTransform;
            if (m == null || b == null || m.parent != b.parent) return;
            int at = b.GetSiblingIndex();
            if (m.GetSiblingIndex() > at || !_window.IsVisible() || !bag.IsVisible()) return;
            UnityEngine.Vector2 mp = m.anchoredPosition, bp = b.anchoredPosition;
            bool apart = mp.x + _window.widthPixels * m.localScale.x <= bp.x + 1f || bp.x + bag.widthPixels * b.localScale.x <= mp.x + 1f
                || mp.y - _window.heightPixels * m.localScale.y >= bp.y - 1f || bp.y - bag.heightPixels * b.localScale.y >= mp.y - 1f;
            if (!apart) m.SetSiblingIndex(at);
        }


        internal static void AfterReset() { _triedH = -1; Replace(); }




        private static void PlaceDragged(PixelWindow bag)
        {
            UnityEngine.RectTransform m = _window.rectTransform;
            UnityEngine.RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as UnityEngine.RectTransform : null;
            float canvasW = canvas != null && canvas.rect.width > 1f ? canvas.rect.width : 959f;
            SetScale(m, 1f);
            DevRowScale = 1f;
            float gw = _window.widthPixels, gh = _window.heightPixels;
            UnityEngine.Vector2 pos = GearDrag.Where(gw, gh);
            ProbeLog.Try("销毁窗口撑高", () => TrashWindow.FitHeight(_window.heightPixels));
            float tw = TrashWindow.RowWidth, th = TrashWindow.RowHeight;
            float tx = pos.x + gw;
            if (tx + tw > canvasW) tx = UnityEngine.Mathf.Max(0f, pos.x - tw);
            TrashWindow.SetRowScale(1f);
            TrashWindow.SetSpot(tw > 0f ? new UnityEngine.Vector2(tx, pos.y - gh + th) : (UnityEngine.Vector2?)null);
            TrashWindow.Follow();
            if (TargetBoard.IsOpen) TargetBoard.Follow();
            if (m.anchoredPosition != pos) m.anchoredPosition = pos;
        }




        private static void PlaceBesideMoved(PixelWindow bag)
        {
            UnityEngine.RectTransform b = bag.rectTransform, m = _window.rectTransform;
            UnityEngine.RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as UnityEngine.RectTransform : null;
            float canvasW = canvas != null && canvas.rect.width > 1f ? canvas.rect.width : 959f;
            float sb = b.localScale.x, sg = m.localScale.x;
            float left = b.anchoredPosition.x, right = left + bag.widthPixels * sb;
            float bottom = b.anchoredPosition.y - bag.heightPixels * sb;
            float gw = _window.widthPixels * sg, gh = _window.heightPixels * sg;
            float tw = TrashWindow.RowWidth, th = TrashWindow.RowHeight;
            float ts = th > bag.heightPixels && th > 0f ? sb * bag.heightPixels / th : sb;
            tw *= ts; th *= ts;
            float gx, tx;
            if (left - gw >= 0f)
            {
                gx = left - gw;
                tx = right + tw <= canvasW ? right : gx - tw;
            }
            else
            {
                gx = right;
                tx = right + gw + tw <= canvasW ? right + gw : right;
                if (tx == right) gx = right + tw;
            }
            var pos = new UnityEngine.Vector2(gx, bottom + gh);
            TrashWindow.SetSpot(tw > 0f ? new UnityEngine.Vector2(tx, bottom + th) : (UnityEngine.Vector2?)null);
            TrashWindow.Follow();
            if (TargetBoard.IsOpen) TargetBoard.Follow();
            if (m.anchoredPosition != pos) m.anchoredPosition = pos;
        }









        private static void PlaceBesideSplit(PixelWindow bag)
        {
            UnityEngine.RectTransform b = bag.rectTransform, m = _window.rectTransform;
            UnityEngine.RectTransform host = Ui.Host();
            var canvas = host != null ? host.parent as UnityEngine.RectTransform : null;
            float canvasW = canvas != null && canvas.rect.width > 1f ? canvas.rect.width : 959f;
            float canvasH = BagDock.CanvasH();
            float gw = _window.widthPixels, gh = _window.heightPixels, tw = TrashWindow.RowWidth, th = TrashWindow.RowHeight;
            float rowW = gw + tw, rowH = UnityEngine.Mathf.Max(gh, th);
            float bagTop = b.anchoredPosition.y, bagBottom = bagTop - bag.heightPixels * b.localScale.y;


            float room = tw > 0f ? 24f : 0f;
            float bottom = UnityEngine.Mathf.Clamp(bagBottom, -canvasH, -rowH - room);
            float s = 1f;
            float left = BagDock.SplitRightOf(bottom + rowH, bottom) + 2f;
            string where = "地面窗口右边";
            if (left + rowW > canvasW - 2f)
            {
                float bagLeft = b.anchoredPosition.x;
                if (bagLeft - 2f >= rowW) { left = bagLeft - rowW; where = "地面窗口左边（右边放不下）"; }
                else
                {
                    s = UnityEngine.Mathf.Max(MinRowScale, UnityEngine.Mathf.Min(1f, (canvasW - 2f - left) / rowW));
                    if (left + rowW * s > canvasW - 2f) left = UnityEngine.Mathf.Max(2f, canvasW - 2f - rowW * s);
                    where = "右边放不下，缩到 " + s.ToString("0.###") + "、贴画布右边";
                }
            }
            SetScale(m, s);
            DevRowScale = s;
            var pos = new UnityEngine.Vector2(left, bottom + gh * s);
            TrashWindow.SetSpot(new UnityEngine.Vector2(left + gw * s, bottom + th * s));
            TrashWindow.SetRowScale(s);
            if (m.anchoredPosition == pos) return;
            m.anchoredPosition = pos;
            ProbeLog.Line("[装备] 外出窗口被别的 mod 拆开：地面窗口左上角 " + b.anchoredPosition + " 大小 " + bag.widthPixels + "x" + bag.heightPixels
                + "，装备窗口 " + gw + "×" + gh + " 摆到 " + pos + "（" + where + "，底边 " + UnityEngine.Mathf.Round(bottom) + "），销毁窗口 " + tw + "×" + th + " 接在右边");
            ProbeLog.Flush();
        }





        public static void Forget()
        {
            _watchToken++;
            _window = null;
            _row = null;
            _carried = null;
            _onChanged = null;
            _closing = false;
            _placed = false; _triedH = -1; _waitTries = 0;
            DevRowScale = 1f;
            _setBagScale = 1f; _setBagPos = null; _posMismatch = 0; _foreign = false;
            for (int i = 0; i < _slot.Length; i++) { _slot[i] = null; _panel[i] = null; }
            for (int h = 0; h < 2; h++) { _ghost[h] = null; _ghostOf[h] = null; }
        }


        public static void Close(bool returnItems)
        {
            if (_window == null) return;
            _closing = true;
            _watchToken++;
            GearDrag.SaveIfDirty();
            try
            {
                if (returnItems)
                {
                    foreach (GameItem item in Items())
                    {
                        string what = item.identifier, where = null, name = HomeReturn.NameOf(item);
                        HomeReturn.Kind kind = HomeReturn.Kind.Lost;
                        ProbeLog.Try("送回 " + what, () => kind = SendHome(item, out where));
                        HomeReturn.NoteName(name, kind, where);
                        ProbeLog.Line("[装备] 格子里的 " + what + (kind != HomeReturn.Kind.Lost ? " 已送走（" + kind + "）：" + where : " !! 哪儿都放不下，留在装备格里会跟着窗口没了"));
                    }
                }
                _window.Hide();
                _window.Destroy();

                PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
                if (bag != null && bag.rectTransform != null && !_foreign) SetScale(bag.rectTransform, 1f);
                DevRowScale = 1f;
                _setBagScale = 1f; _setBagPos = null; _posMismatch = 0; _foreign = false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 关装备窗口出错: " + e.GetType().Name + ": " + e.Message);
            }
            _window = null;
            _docked = true;
            for (int i = 0; i < _slot.Length; i++) { _slot[i] = null; _panel[i] = null; }
            for (int h = 0; h < 2; h++) { _ghost[h] = null; _ghostOf[h] = null; }
            _closing = false;
        }










        private static HomeReturn.Kind SendHome(GameItem item, out string where)
        {
            return HomeReturn.SendToStore(item, InSlots, true, out where);
        }







        internal static void TransferPocketsFirst()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            foreach (GameSlotInventory s in new[] { e.afterhourPocketSlotInvBackpack, e.afterhourPocketSlotInvRight, e.afterhourPocketSlotInvLeft })
            {
                GameItem it = s != null ? s.childItem : null;
                if (it == null) continue;
                string name = HomeReturn.NameOf(it);
                e.TryAddToPlayerInv(it);
                bool stay = s.childItem == it;



                if (stay)
                {
                    string where2;
                    HomeReturn.Kind kind2 = HomeReturn.SendToStore(it, x => s.childItem == x, false, out where2);
                    HomeReturn.NoteName(name, kind2, where2);
                    ProbeLog.Line("[回店] " + it.identifier + " 店里三处放不下，" + (s == e.afterhourPocketSlotInvBackpack ? "背包槽" : "口袋") + "不留：" + kind2 + " " + where2);
                    continue;
                }
                HomeReturn.NoteName(name, HomeReturn.Kind.Store, HomeReturn.PlaceName(it.parentInventory));
                ProbeLog.Line("[回店] " + it.identifier + " 照原版的顺序先搬回店里");
            }
            SendExtraPocketsHome();
        }







        private static void SendExtraPocketsHome()
        {
            foreach (GameSlotInventory s in GameBridge.ExtraPockets())
            {
                GameItem it = s.childItem;
                if (it == null) continue;
                string name = HomeReturn.NameOf(it), where;
                HomeReturn.Kind kind = HomeReturn.SendToStore(it, x => s.childItem == x, false, out where);
                HomeReturn.NoteName(name, kind, where);
                ProbeLog.Line("[回店] 额外口袋里的 " + it.identifier + "：" + kind + " " + where);
            }
        }

        private static bool InSlots(GameItem item)
        {
            foreach (GameSlotInventory s in _slot) if (s != null && s.childItem == item) return true;
            return false;
        }






        public static List<GameItem> Items()
        {
            var list = new List<GameItem>();
            foreach (GameSlotInventory s in _slot)
            {
                GameItem item = s != null ? s.childItem : null;
                if (item != null) list.Add(item);
            }
            return list;
        }


        public static GameItem ItemIn(int index)
        {
            return index >= 0 && index < _slot.Length && _slot[index] != null ? _slot[index].childItem : null;
        }








        public static bool DevPut(int hand, GameItem item, out string why)
        {
            why = "";

            if (hand < 0 || hand >= _slot.Length || _window == null || _slot[hand] == null) { why = "装备窗口没开"; return false; }
            if (item == null) { why = "这件东西没有对应的原版物品"; return false; }
            GameSlotInventory slot = _slot[hand];
            if (slot.childItem == item) return true;

            int other = hand < 2 ? 1 - hand : IsArmorSlot(hand) ? (FirstArmorSlot * 2 + 1) - hand : (FirstUtilitySlot * 2 + 1) - hand;
            if (other >= 0 && _slot[other] != null && _slot[other].childItem == item) ModHelper.MoveItemToAfterhours(item);
            if (slot.childItem != null)
            {
                GameItem old = slot.childItem;
                ModHelper.MoveItemToAfterhours(old);
                if (slot.childItem != null) { why = "格子里原来的 " + old.identifier + " 拿不出来"; return false; }
            }
            slot.TryAcceptAll(item);
            if (slot.childItem != item)
            {
                why = "原版格子没收下（TryAcceptAll 之后格子里" + (slot.childItem == null ? "是空的" : "是 " + slot.childItem.identifier) + "）";
                return false;
            }
            return true;
        }





        internal static bool PutInSlot(int index, GameItem item)
        {
            if (item == null || _window == null || index < 0 || index >= _slot.Length || _slot[index] == null || _slot[index].childItem != null) return false;
            _slot[index].TryAcceptAll(item);
            return _slot[index].childItem == item;
        }


        internal static bool DevForce;


        internal static bool DevMayAdd(int index, GameItem item) { return _window != null && MayAdd(index, item); }


        private static bool MayAdd(int index, GameItem item)
        {
            try
            {
                if (item == null || _carried == null || !GeneralHelper.IsItemOwned(item)) return false;



                if (IsArmorSlot(index))
                {
                    if (!IsArmorItem(item)) return false;
                    if (WouldSecondPlate(item))
                    {
                        OnePlateHint(item.name, Rules.Loc.T("nightrun.gear.armor"));
                        return false;
                    }
                    if (DevForce || !RunSession.Fighting || RunSession.GearOpenInRoom) return true;
                    BattleView.GearHint(Rules.Loc.T("nightrun.gear.in_battle", item.name, Rules.Loc.T("nightrun.gear.armor")));
                    return false;
                }

                if (IsUtilitySlot(index))
                {
                    if (MyArm.Is(ItemIn(index)) && item != ItemIn(index)) { MyArm.OccupiedHint(); return false; }
                    if (!GameBridge.IsUtilityItem(item) || Rules.ArmorDefs.IsLining(item.identifier)) return false;
                    if (DevForce || !RunSession.Fighting || RunSession.GearOpenInRoom) return true;
                    BattleView.GearHint(Rules.Loc.T("nightrun.gear.in_battle", item.name, Rules.Loc.T("nightrun.gear.utility")));
                    return false;
                }



                bool lightPick = false;
                if (!DevForce && RunSession.LightLocked)
                {
                    GameItem back = RunSession.LightTakenBack;
                    if (ItemIn(0) != null || ItemIn(1) != null || back != null && item != back)
                    {


                        if (item != ItemIn(index) && (item != back || ItemIn(index) == null)) LockHint(Rules.Loc.T("nightrun.gear.light_locked_in", item.name, HandLabel(index)));
                        return false;
                    }
                    lightPick = true;
                }
                int option = _carried.OptionOf(item);

                if (option < 0) option = RunSession.RegisterForHand(item);
                if (option < 0) return false;
                if (lightPick && !Rules.Challenge.LightLetsPick(0, _carried.Options[option].Held != null && _carried.Options[option].Held.Weapon != null))
                {
                    LockHint(Rules.Loc.T("nightrun.gear.light_locked_in", item.name, HandLabel(index)));
                    return false;
                }


                string clash = TwoHandWhy(index, item, _carried.Options[option].Held);
                if (clash != null)
                {

                    GameItem occupant = ItemIn(index);
                    if (occupant == null || occupant == item)
                    {
                        if (RunSession.Fighting) BattleView.GearHint(clash); else RunSession.GearHint(clash);
                    }
                    return false;
                }

                return !RunSession.Fighting || BattleView.CanEquip(index, _carried.Options[option].Held);
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 装备格子判断出错: " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }






        private static bool MayRemove(int index, GameItem item)
        {
            try
            {
                if (item == null || _closing || DevForce || !RunSession.LightLocked) return true;
                GameItem back = RunSession.LightTakenBack;
                if (back != null && item != back) return true;

                if (UnityEngine.Input.anyKey) LockHint(Rules.Loc.T("nightrun.gear.light_locked_out", item.name, HandLabel(index)));
                return false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 装备格子取出判断出错: " + e.GetType().Name + ": " + e.Message);
                return true;
            }
        }





        internal static int HandPanelAt(UnityEngine.Vector2 screen)
        {
            if (_window == null || !_window.IsVisible()) return -1;
            for (int h = 0; h < 2; h++)
            {
                MachineryPanel p = _panel[h];
                UnityEngine.RectTransform rt = p != null ? p.rectTransform : null;
                if (rt == null) continue;
                UnityEngine.Canvas c = rt.GetComponentInParent<UnityEngine.Canvas>();
                UnityEngine.Camera cam = c != null && c.rootCanvas.renderMode != UnityEngine.RenderMode.ScreenSpaceOverlay ? c.rootCanvas.worldCamera : null;
                UnityEngine.Vector2 at;
                if (UnityEngine.RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, cam, out at)
                    && at.x >= 0f && at.x <= p.widthPixels && at.y <= 0f && at.y >= -p.heightPixels) return h;
            }
            return -1;
        }


        internal static bool IsGearWindow(PixelWindow window) { return window != null && window == _window; }


        internal static MachineryPanel DevHandPanel(int hand) { return hand < 0 || hand > 1 ? null : _panel[hand]; }





        internal static void HandFullHint(int hand, GameItem item, GameItem there)
        {
            LockHint(RunSession.LightLocked && item != RunSession.LightTakenBack ?Rules.Loc.T("nightrun.gear.light_locked_in", NoBreak(item.name), HandLabel(hand))
                : Rules.Loc.T("nightrun.gear.hand_full", NoBreak(item.name), HandLabel(hand), NoBreak(there.name)));
        }





        internal static void GuardGrip(GameItem gun)
        {
            foreach (GameItem child in gun.FindAllChildItems())
            {
                if (child == null || child.identifier != Rules.GunParts.PistolGripId) continue;
                GameInventory slot = child.parentInventory;
                object done;
                if (slot == null || _gripSlots.TryGetValue(slot, out done)) return;
                _gripSlots.Add(slot, gun);
                Func<GameItem, GameInventory, bool> was = slot.mayInventoryRemoveItemFunc;
                slot.mayInventoryRemoveItemFunc = (item, inv) => MayPullGrip(gun, item) && (was == null || was(item, inv));
                return;
            }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameInventory, object> _gripSlots
            = new System.Runtime.CompilerServices.ConditionalWeakTable<GameInventory, object>();

        private static bool MayPullGrip(GameItem gun, GameItem item)
        {
            try
            {
                if (item == null || item.identifier != Rules.GunParts.PistolGripId || _carried == null) return true;
                int hand = ItemIn(0) == gun ? 0 : ItemIn(1) == gun ? 1 : -1;
                if (hand < 0) return true;
                GameItem there = ItemIn(1 - hand);
                if (there == null || there == gun) return true;

                if (UnityEngine.Input.anyKey) LockHint(Rules.Loc.T("nightrun.gear.grip_twohand", NoBreak(item.name), NoBreak(gun.name), HandLabel(1 - hand), NoBreak(there.name)));
                return false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! 拆握把判断出错: " + e.GetType().Name + ": " + e.Message);
                return true;
            }
        }

        internal static void LockHint(string why)
        {
            if (RunSession.Fighting) BattleView.GearHint(why); else RunSession.GearHint(why);
        }


        private static string HandLabel(int hand) { return hand == 0 ? Rules.Loc.T("nightrun.gear.left") : Rules.Loc.T("nightrun.gear.right"); }


        private static string LogHand(int hand) { return hand == 0 ? "左手" : "右手"; }






        internal static string TwoHandWhy(int index, GameItem item, Rules.HeldItem held)
        {
            if (index < 0 || index > 1 || item == null || _carried == null) return null;
            int other = 1 - index;
            GameItem there = ItemIn(other);
            if (there == null || there == item) return null;
            int o = _carried.OptionOf(there);
            Rules.HeldItem otherHeld = o >= 0 ? _carried.Options[o].Held : null;

            if (Rules.TwoHands.Of(otherHeld)) return Rules.Loc.T("nightrun.gear.twohand_other", NoBreak(item.name), HandLabel(index), HandLabel(other), NoBreak(there.name));
            if (Rules.TwoHands.Of(held)) return Rules.Loc.T("nightrun.gear.twohand_self", NoBreak(item.name), HandLabel(index), HandLabel(other), NoBreak(there.name));
            return null;
        }


        internal static string NoBreak(string name) { return RunSession.Fighting && !string.IsNullOrEmpty(name) ? "<nobr>" + name + "</nobr>" : name; }




        private static void UpdateTooltips()
        {
            for (int i = 0; i < 2; i++) if (_slot[i] != null) _slot[i].SetTooltipName(TooltipFor(i));
        }

        private static string TooltipFor(int hand)
        {
            GameItem there = ItemIn(1 - hand);
            int o = there == null || _carried == null ? -1 : _carried.OptionOf(there);
            bool blocked = o >= 0 && Rules.TwoHands.Of(_carried.Options[o].Held);
            if (blocked) return Rules.Loc.T("nightrun.gear.slot_tip_twohand", HandLabel(hand), there.name);

            if (RunSession.LightLocked && there != null) return Rules.Loc.T("nightrun.gear.slot_tip_light", HandLabel(hand));
            return Rules.Loc.T("nightrun.gear.slot_tip", HandLabel(hand));
        }


        internal static void RefreshHandTips()
        {
            if (_window != null) ProbeLog.Try("装备格提示", UpdateTooltips);
        }


        internal static string DevTooltip(int hand) { return hand < 0 || hand > 1 || _slot[hand] == null ? "" : TooltipFor(hand); }


        private static GameItem TwoHandedInOther(int hand)
        {
            GameItem there = ItemIn(1 - hand);
            int o = there == null || _carried == null ? -1 : _carried.OptionOf(there);
            return o >= 0 && Rules.TwoHands.Of(_carried.Options[o].Held) ? there : null;
        }
















        private static void UpdateGhosts()
        {
            if (_window == null) return;
            bool relayout = false;
            for (int hand = 0; hand < 2; hand++)
            {
                GameSlotInventory slot = _slot[hand];
                if (slot == null) continue;
                GameItem gun = TwoHandedInOther(hand);

                string label = gun != null ? Rules.Loc.T("nightrun.gear.twohand_label") : HandLabel(hand);
                MachineryPanel panel = _panel[hand];
                if (panel != null && panel.label != null && panel.label.GetText() != label)
                {
                    panel.SetLabel(label);
                    relayout = true;
                }

                string want = null;
                if (gun != null && slot.childItem == null && !gun.useSpriteFromMod
                    && !string.IsNullOrEmpty(gun.spriteAtlasPath) && !string.IsNullOrEmpty(gun.spritePath))
                    want = gun.spriteAtlasPath + "|" + gun.spritePath;
                if (want == _ghostOf[hand]) continue;
                _ghostOf[hand] = null;

                if (want != null)
                {
                    UnityEngine.Sprite s = RenderHandler.TryLoadFromAtlas(gun.spriteAtlasPath, gun.spritePath);
                    UnityEngine.UI.Image g = s == null ? null : GhostImage(hand, slot);
                    if (s == null) ProbeLog.Line("[装备] 双手持握灰图：原版图集里找不到 " + want);
                    else if (g == null) ProbeLog.Line("[装备] 双手持握灰图：" + LogHand(hand) + "格里没找到和格子一样大的底板（格子 " + slot.widthPixels + "×" + slot.heightPixels + "）");
                    else
                    {
                        g.sprite = s;
                        g.color = new UnityEngine.Color(GhostLight, GhostLight, GhostLight, GhostAlpha);
                        g.enabled = true;
                        _ghostOf[hand] = want;
                        ProbeLog.Line("[装备] " + LogHand(hand) + "格画双手持握灰图 " + want + "（图 " + s.rect.width + "×" + s.rect.height
                            + "，格子 " + slot.widthPixels + "×" + slot.heightPixels + "）");
                    }
                }
                else if (_ghost[hand] != null && _ghost[hand].enabled)
                {
                    _ghost[hand].enabled = false;
                    ProbeLog.Line("[装备] " + LogHand(hand) + "格收掉双手持握灰图");
                }
            }
            if (relayout) ProbeLog.Line("[装备] 手的格子标签或灰图变了");
        }


        private const float GhostLight = 0.75f, GhostAlpha = 0.65f, GhostInset = 1f;












        private static void Relayout() { Relayout("当场"); }

        private static void Relayout(string when)
        {
            if (_window == null || _row == null) return;
            int before = _window.widthPixels;
            var sizes = new System.Text.StringBuilder();
            for (int i = 0; i < _panel.Length; i++)
                if (_panel[i] != null)
                    sizes.Append(" 栏" + i + " " + _panel[i].widthPixels + "/" + (_panel[i].content != null ? _panel[i].content.widthPixels : 0)
                        + "/" + (_slot[i] != null ? _slot[i].widthPixels : 0));
            foreach (MachineryPanel p in _panel)
            {
                if (p == null) continue;


                if (p.content != null) p.content.ResizePixels(0, 0);
                p.ResizePixels(0, 0);
            }
            _row.Validate();
            _window.Validate();
            Place();
            if (_window.widthPixels != before)
                ProbeLog.Line("[装备] 装备窗口重排（" + when + "）：宽 " + before + " → " + _window.widthPixels + "；重排前 栏宽/进料口宽/格子宽" + sizes);
        }





        private static void RelayoutSoon()
        {
            ProbeLog.Try("重排装备窗口", Relayout);
            int token = _watchToken;
            foreach (float t in new[] { 0.05f, 0.3f })
            {
                string when = t + " 秒后";
                ModHelper.Delay(NightRunMod.Id, t, () =>
                {
                    if (token != _watchToken || _closing) return;
                    ProbeLog.Try("重排装备窗口", () => Relayout(when));
                });
            }
        }

        private static string Round1(float v) { return (UnityEngine.Mathf.Round(v * 10f) / 10f).ToString(); }


        internal static string DevWindowInfo(out int width, out int openWidth, out bool overlap)
        {
            width = _window != null ? _window.widthPixels : 0;
            openWidth = _openW;
            overlap = false;
            PixelWindow bag = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.afterhourWindow : null;
            if (bag == null || _window == null || bag.rectTransform == null || _window.rectTransform == null) return "量不到";

            float sg = _window.rectTransform.localScale.x, sb = bag.rectTransform.localScale.x;
            float right = _window.rectTransform.anchoredPosition.x + _window.widthPixels * sg, bagLeft = bag.rectTransform.anchoredPosition.x;
            float top = _window.rectTransform.anchoredPosition.y, bagTop = bag.rectTransform.anchoredPosition.y;
            float bagRight = bagLeft + bag.widthPixels * sb;

            overlap = right > bagLeft + 0.5f || top > bagTop + 0.5f;
            return "宽 " + width + "（刚开时 " + openWidth + "），缩放 " + sg.ToString("0.###") + "，右边 " + Round1(right) + "，顶边 " + Round1(top)
                + "；背包窗口左边 " + Round1(bagLeft) + "、右边 " + Round1(bagRight) + "、顶边 " + Round1(bagTop) + "，缩放 " + sb.ToString("0.###");
        }





        private static UnityEngine.UI.Image GhostImage(int hand, GameSlotInventory slot)
        {
            if (_ghost[hand] != null) return _ghost[hand];
            float w = slot.widthPixels, h = slot.heightPixels;
            UnityEngine.RectTransform host = null;
            foreach (UnityEngine.UI.Image img in slot.handler.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                UnityEngine.Vector2 d = img.rectTransform.sizeDelta;
                if (UnityEngine.Mathf.Abs(d.x - w) < 0.5f && UnityEngine.Mathf.Abs(d.y - h) < 0.5f) host = img.rectTransform;
            }
            if (host == null) return null;
            var go = new UnityEngine.GameObject("nightrun_twohand_ghost", typeof(UnityEngine.RectTransform));
            var rt = go.GetComponent<UnityEngine.RectTransform>();
            rt.SetParent(host, false);
            rt.anchorMin = UnityEngine.Vector2.zero;
            rt.anchorMax = UnityEngine.Vector2.one;
            rt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
            rt.offsetMin = new UnityEngine.Vector2(GhostInset, GhostInset);
            rt.offsetMax = new UnityEngine.Vector2(-GhostInset, -GhostInset);
            var g = go.AddComponent<UnityEngine.UI.Image>();
            g.preserveAspect = true;
            g.raycastTarget = false;
            g.enabled = false;
            _ghost[hand] = g;
            ProbeLog.Line("[装备] " + LogHand(hand) + "格的灰图挂在 " + host.name + " 下（" + w + "×" + h + "）");
            return g;
        }





        internal static string DevUtilityInfo(out bool threeCols)
        {
            threeCols = false;
            if (_window == null) return "装备窗口没开";
            var c = new UnityEngine.Vector3[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                if (_slot[i] == null || _slot[i].handler == null) return "第 " + i + " 格没建";
                c[i] = _slot[i].handler.transform.position;
            }
            float tol = 2f;
            int u1 = FirstUtilitySlot, u2 = FirstUtilitySlot + 1;


            int a1 = FirstArmorSlot, a2 = FirstArmorSlot + 1;
            threeCols = c[0].x < c[1].x - tol && c[1].x < c[u1].x - tol && c[a1].x < c[a2].x - tol && c[a2].x < c[u2].x - tol
                     && c[a1].y < c[0].y - tol
                     && UnityEngine.Mathf.Abs(c[u1].y - c[0].y) < UnityEngine.Mathf.Abs(c[u1].y - c[a1].y)
                     && UnityEngine.Mathf.Abs(c[u2].y - c[a1].y) < UnityEngine.Mathf.Abs(c[u2].y - c[0].y);
            var parts = new List<string>();
            for (int i = u1; i <= u2; i++)
            {
                string label = _panel[i] != null && _panel[i].label != null ? _panel[i].label.GetText() : "?";
                GameItem it = ItemIn(i);
                parts.Add("辅助格 " + (i - u1 + 1) + " 标签 '" + label + "'，放着 " + (it != null ? it.identifier : "无"));
            }
            return string.Join("；", parts.ToArray()) + "；" + (threeCols ? "三列两行" : "不是三列两行") + "（格子中心 x：" + c[0].x.ToString("0") + "、" + c[1].x.ToString("0") + "、" + c[u1].x.ToString("0") + "）";
        }


        internal static string DevHandSlot(int hand)
        {
            if (hand < 0 || hand > 1 || _panel[hand] == null) return "";
            string label = _panel[hand].label != null ? _panel[hand].label.GetText() : "";
            bool shown = _ghost[hand] != null && _ghostOf[hand] != null && _ghost[hand].enabled && _ghost[hand].sprite != null;
            return label + "；" + (shown ? "灰图 " + _ghostOf[hand] : "无灰图");
        }

        private static void Changed()
        {
            for (int k = 0; k < MaxArmorLayers; k++) { GameItem worn = ArmorIn(k); if (worn != null) ProbeLog.Try("背心板槽回调", () => AttachVestGuard(worn)); }
            ProbeLog.Try("装备格提示", UpdateTooltips);
            ProbeLog.Try("双手持握灰图", UpdateGhosts);
            if (!_closing) RelayoutSoon();
            if (_closing || _silent || _carried == null || _onChanged == null) return;
            ProbeLog.Try("装备变了", () =>
            {
                int left = _slot[0] != null ? _carried.OptionOf(_slot[0].childItem) : -1;
                int right = _slot[1] != null ? _carried.OptionOf(_slot[1].childItem) : -1;

                int layers = Math.Min(MaxArmorLayers, ArmorItems().Count);
                _onChanged(left, right, layers);
            });
            ProbeLog.Flush();
        }
    }
}
