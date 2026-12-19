using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{













    internal static class StoreShelf
    {

        public static bool IsOpen { get; private set; }

        private static PixelWindow _window;
        private static Vector2 _origPos;
        private static bool _hasOrigPos;
        private static Vector2 _lastWant = new Vector2(float.NaN, float.NaN);

        private static readonly HashSet<GameItem> _restricted = new HashSet<GameItem>();
        private static GameObject _barHolder;
        private static int _token;
        private static Action _onClosed;

        private static Action<RectTransform, Action<RectTransform>> _bar;
        private static Func<string> _barKey;
        private static string _barShown;
        private const float GapAboveBag = 6f;

        private sealed class Wrap
        {
            public GameInventory Inv;
            public GameItem Owner;
            public Func<GameItem, GameInventory, bool> Orig, Ours;
        }
        private static readonly List<Wrap> _wrapped = new List<Wrap>();
        private static readonly HashSet<GameItem> _baseline = new HashSet<GameItem>();
        private static readonly HashSet<string> _ids = new HashSet<string>();





        private static bool IsShelfItem(GameItem item)
        {
            if (item == null) return false;
            if (_restricted.Contains(item)) return true;
            if (_ids.Contains(item.identifier) && !_baseline.Contains(item)) { _restricted.Add(item); return true; }
            return false;
        }



        public static bool WindowActive { get { return IsOpen && _window != null && _window.rectTransform != null && _window.rectTransform.gameObject.activeInHierarchy; } }
        internal static PixelWindow DevWindow { get { return IsOpen ? _window : null; } }

        internal static List<GameItem> DevItems()
        {
            EmporiumEntry s = EmporiumEntry.Instance;
            return IsOpen && s != null && s.invElement != null ? new List<GameItem>(s.invElement.childItems) : new List<GameItem>();
        }

        internal static GameGridInventory DevGrid { get { EmporiumEntry s = EmporiumEntry.Instance; return IsOpen && s != null ? s.invElement : null; } }
        internal static int DevWrapped { get { return _wrapped.Count; } }

        internal static string DevHint { get; private set; } = "";
        internal static bool DevIsRestricted(GameItem it) { return it != null && _restricted.Contains(it); }








        internal static void TakeOut(GameItem it)
        {
            if (it == null) return;
            _restricted.Add(it);
            HomeReturn.Remember(it);
        }


        internal static void PutBack(GameItem it)
        {
            if (it == null) return;
            _restricted.Remove(it);
            HomeReturn.Forget(it);
        }

        internal static List<GameItem> InMain(EmporiumEntry store)
        {
            var list = new List<GameItem>();
            if (store == null || store.invElement == null || store.invElement.childItems == null) return list;
            foreach (GameItem top in new List<GameItem>(store.invElement.childItems))
            {
                if (top == null) continue;
                list.Add(top);
                foreach (GameItem c in GameBridge.Kids(top, "库存：主库存里的"))
                {
                    if (c == null || c.parentInventory == null) continue;
                    if (GameBridge.InsideGear(c) || GameBridge.BehindLock(c)) continue;
                    list.Add(c);
                }
            }
            return list;
        }


        private static bool UnderMain(EmporiumEntry store, GameItem it)
        {
            if (store == null || store.invElement == null || it == null) return false;
            GameInventory inv = it.parentInventory;
            for (int d = 0; inv != null && d < 12; d++)
            {
                if (inv == (GameInventory)store.invElement) return true;
                GameItem owner = inv.GetParentItem();
                if (owner == null) return false;
                inv = owner.parentInventory;
            }
            return false;
        }





        public static bool Open(Action onClosed, Action<RectTransform, Action<RectTransform>> bar = null, Func<string> barKey = null)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || IsOpen || store.invWindow == null || store.invWindow.rectTransform == null) return false;
            _onClosed = onClosed;
            _bar = bar; _barKey = barKey; _barShown = null;

            _baseline.Clear();
            ProbeLog.Try("库存：记下身上本来带的", () =>
            {
                foreach (GameItem b in store.GetAllAfterhourOwnedItems()) { if (b == null) continue; _baseline.Add(b); foreach (GameItem c in b.FindAllChildItems()) if (c != null) _baseline.Add(c); }
                foreach (GameItem g in GearWindow.Items()) if (g != null) _baseline.Add(g);
            });
            var all = new List<GameItem>();
            ProbeLog.Try("库存：记下主库存里的东西", () => all = InMain(store));
            _ids.Clear();
            DevHint = "";
            foreach (GameItem it in all)
            {
                if (it == null || _baseline.Contains(it)) continue;
                _ids.Add(it.identifier);
                _restricted.Add(it);
                HomeReturn.Remember(it);
            }
            _window = store.invWindow;
            _hasOrigPos = false;
            ProbeLog.Try("库存：记下主库存窗口原来的位置", () => { _origPos = _window.rectTransform.anchoredPosition; _hasOrigPos = true; });
            _lastWant = new Vector2(float.NaN, float.NaN);
            IsOpen = true;

            ProbeLog.Try("库存：背包跟着打开", () => BagDock.Hold("store", true));
            ProbeLog.Try("库存：亮出主库存窗口", () =>
            {
                _window.rectTransform.gameObject.SetActive(true);
                _window.Show();
                _window.ToFront();
            });
            Place();
            WinReport.Note("库存窗口", _window);
            ProbeLog.Try("库存：行数和放不下的物品", () => ReportGrid(store, all));
            ProbeLog.Try("库存：开关条", DrawBar);
            ProbeLog.Try("库存：包住地面", InstallWrappers);
            _token++;
            int token = _token;
            ModHelper.Delay(NightRunMod.Id, 0.3f, () => Watch(token));
            ProbeLog.Line("[库存] 打开库存窗口（原版主库存）：里面 " + all.Count + " 件（最外面一层 " + store.invElement.childItems.Count + " 件），记下原处；" + Describe());
            return true;
        }





        private static void ReportGrid(EmporiumEntry store, List<GameItem> all)
        {
            GameGridInventory grid = store.invElement;
            GridShape shape = grid != null ? grid.inventoryShape : null;
            if (shape == null) { ProbeLog.Line("[库存] 格子形状读不到（invElement.inventoryShape 为空）"); return; }
            int cols = shape.width, rows = shape.height, area = 0, n = 0;
            var bad = new List<string>();
            foreach (GameItem top in new List<GameItem>(grid.childItems))
            {
                if (top == null) continue;
                n++;
                GridShape s = top.modifiedShape;
                if (s == null) { bad.Add(top.identifier + "（没有形状）"); continue; }
                area += s.width * s.height;
                if (s.minX < 0 || s.minY < 0 || s.maxX >= cols || s.maxY >= rows)
                    bad.Add(top.identifier + "（uniqueId " + top.uniqueId + "，占 " + s.minX + "," + s.minY + " 到 " + s.maxX + "," + s.maxY + "）");
            }
            ProbeLog.Line("[库存] 格子 " + cols + " 列 × " + rows + " 行（共 " + cols * rows + " 格），最外层 " + n + " 件占 " + area + " 格（含装在里面的一共 " + all.Count + " 件）；窗口 "
                + _window.widthPixels + "×" + _window.heightPixels + " 像素；放不下 " + bad.Count + " 件" + (bad.Count > 0 ? "：" + string.Join("、", bad.GetRange(0, Mathf.Min(10, bad.Count)).ToArray()) : ""));
        }


        internal static int PosX(GameItem it) { GridShape s = it != null ? it.modifiedShape : null; return s != null ? s.minX : -1; }
        internal static int PosY(GameItem it) { GridShape s = it != null ? it.modifiedShape : null; return s != null ? s.minY * 100 + s.orientation * 2 + (s.flipped ? 1 : 0) : -1; }





        public static void Forget()
        {
            IsOpen = false;
            _token++;
            _polling = false;
            DestroyBar();
            _window = null; _hoverItem = null; _onClosed = null; _hasOrigPos = false; DevHint = "";
            _ids.Clear(); _baseline.Clear(); _wrapped.Clear(); _restricted.Clear();
            _bar = null; _barKey = null;
        }





        public static void Close(string why)
        {
            bool was = IsOpen;
            IsOpen = false;
            _token++;
            if (was) ProbeLog.Try("库存：背包收回", () => BagDock.Hold("store", false));
            ProbeLog.Try("库存：还回地面的收东西判断", RemoveWrappers);
            DestroyBar();
            EmporiumEntry store = EmporiumEntry.Instance;
            int home = 0, outside = 0;
            if (was && store != null)
            {
                ProbeLog.Try("库存：在家的忘掉原处", () =>
                {
                    foreach (GameItem it in new List<GameItem>(_restricted))
                    {
                        if (it == null) continue;
                        if (UnderMain(store, it)) { HomeReturn.Forget(it); _restricted.Remove(it); home++; }
                        else outside++;
                    }
                });
                ProbeLog.Try("库存：收起箱子打开的内容窗口", () =>
                {
                    foreach (GameItem it in InMain(store))
                        if (it != null && it.contentWindow != null && it.contentWindow.IsVisible()) it.contentWindow.Hide();
                });
                PixelWindow w = _window;
                ProbeLog.Try("库存：藏回主库存窗口", () =>
                {
                    if (w == null || w.rectTransform == null) return;
                    if (_hasOrigPos) w.rectTransform.anchoredPosition = _origPos;
                    w.rectTransform.gameObject.SetActive(false);
                });
            }
            _window = null;
            _hasOrigPos = false;
            _ids.Clear();
            _baseline.Clear();
            _onClosed = null;
            _bar = null; _barKey = null;
            if (was) WinReport.Closed("库存窗口");
            if (was) ProbeLog.Line("[库存] 收起库存窗口（" + why + "）：还在主库存里的 " + home + " 件，拿出来的 " + outside + " 件（记着原处）");
        }





        internal static string Restore(GameItem it)
        {
            string where;
            if (HomeReturn.TryOrigin(it, out where)) return "原处";
            HomeReturn.Kind kind = HomeReturn.SendToStore(it, x => x.parentInventory == null || GameBridge.OnGround(x), false, out where);
            if (kind != HomeReturn.Kind.Lost)
            {
                ProbeLog.Line("[库存] " + it.identifier + " 原处放不下，放进了" + where);
                if (kind == HomeReturn.Kind.Counter || kind == HomeReturn.Kind.Crate) HomeReturn.Note(it, kind, where);
                return "店里别处";
            }
            ModHelper.MoveItemToAfterhours(it);
            bool onGround = EmporiumEntry.Instance != null && it.parentInventory == (GameInventory)EmporiumEntry.Instance.afterhourInventory;
            ProbeLog.Line("!! [库存] " + it.identifier + (onGround ? " 店里放不回去，放到了地面" : " 哪里都放不下"));
            return onGround ? "地面" : "没放回去";
        }



        private static void InstallWrappers()
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null || store.afterhourInventory == null) return;

            int freed = 0;
            for (int i = _wrapped.Count - 1; i >= 0; i--)
            {
                Wrap w = _wrapped[i];
                if (w.Owner == null || GameBridge.OnGround(w.Owner)) continue;
                try { if (w.Inv.mayInventoryAddItemFunc == w.Ours) w.Inv.mayInventoryAddItemFunc = w.Orig; } catch (Exception) { }
                _wrapped.RemoveAt(i);
                freed++;
            }
            var targets = new List<KeyValuePair<GameInventory, GameItem>>();
            targets.Add(new KeyValuePair<GameInventory, GameItem>(store.afterhourInventory, null));

            if (store.afterhourInventory.childItems != null)
                foreach (GameItem g in new List<GameItem>(store.afterhourInventory.childItems))
                {
                    var inner = new List<GameInventory>();
                    InnerInventories(g, inner, 0);
                    foreach (GameInventory gi in inner) targets.Add(new KeyValuePair<GameInventory, GameItem>(gi, g));
                }
            int added = 0;
            foreach (KeyValuePair<GameInventory, GameItem> t in targets)
            {
                GameInventory inv = t.Key;
                if (inv == null || _wrapped.Exists(w => w.Inv == inv)) continue;
                Func<GameItem, GameInventory, bool> orig = inv.mayInventoryAddItemFunc;
                Func<GameItem, GameInventory, bool> ours = (item, i) =>
                {
                    bool mine = false;
                    try { mine = item != null && IsShelfItem(item); } catch (Exception) { }
                    if (mine) { Refuse(item); return false; }
                    return orig == null || orig(item, i);
                };
                inv.mayInventoryAddItemFunc = ours;
                _wrapped.Add(new Wrap { Inv = inv, Owner = t.Value, Orig = orig, Ours = ours });
                added++;
            }
            if (added > 0 || freed > 0) ProbeLog.Line("[库存] 地面和地上东西的格子新包了 " + added + " 个、还回 " + freed + " 个（共 " + _wrapped.Count + " 个）：从库存来的东西不能放到地面");
        }




        private static void InnerInventories(GraphNodeStorage node, List<GameInventory> into, int depth)
        {
            if (node == null || depth > 10 || node.children == null) return;
            foreach (GraphNodeStorage c in node.children)
            {
                if (c == null) continue;
                var gi = c as GameInventory;
                if (gi != null)
                {
                    if (!into.Contains(gi)) into.Add(gi);
                    if (gi.childItems != null) foreach (GameItem it in gi.childItems) InnerInventories(it, into, depth + 1);
                }
                else if (!(c is GameItem)) InnerInventories(c, into, depth + 1);
            }
        }


        internal static List<GameInventory> DevInner(GameItem it)
        {
            var l = new List<GameInventory>();
            InnerInventories(it, l, 0);
            return l;
        }

        private static void RemoveWrappers()
        {
            int n = 0;
            foreach (Wrap w in _wrapped)
            {
                try
                {

                    if (w.Inv.mayInventoryAddItemFunc == w.Ours) { w.Inv.mayInventoryAddItemFunc = w.Orig; n++; }
                }
                catch (Exception e) { ProbeLog.Line("!! [库存] 还回格子的函数出错：" + e.GetType().Name + ": " + e.Message); }
            }
            _wrapped.Clear();
            if (n > 0) ProbeLog.Line("[库存] 还回 " + n + " 个格子原来的收东西判断");
        }



        private static float _hoverAt = -10f;
        private static GameItem _hoverItem;
        private static bool _polling;

        private static void Refuse(GameItem item)
        {
            if (UnityEngine.Input.GetMouseButton(0))
            {
                _hoverAt = Time.unscaledTime; _hoverItem = item;
                if (!_polling) { _polling = true; int token = _token; ModHelper.Delay(NightRunMod.Id, 0.05f, () => PollRelease(token)); }
                return;
            }
            ShowRefuse(item);
        }

        private static void PollRelease(int token)
        {
            if (token != _token || !IsOpen) { _polling = false; return; }
            if (UnityEngine.Input.GetMouseButton(0)) { ModHelper.Delay(NightRunMod.Id, 0.05f, () => PollRelease(token)); return; }
            _polling = false;
            GameItem item = _hoverItem;
            if (item == null || Time.unscaledTime - _hoverAt > 0.15f) return;
            bool onBody = false;
            ProbeLog.Try("库存：松手后看东西在不在身上", () => { onBody = GameBridge.OnBody(item); });
            if (!onBody) ShowRefuse(item);
        }

        private static void ShowRefuse(GameItem item)
        {
            string text = Loc.T("nightrun.run.shelf_refuse", item != null ? item.name : "");
            ProbeLog.Line("[库存] 拒收：" + text);
            DevHint = text;
            Toast.Bad(text);
        }



        private static void Watch(int token)
        {
            if (token != _token || !IsOpen) return;
            ProbeLog.Try("库存：守位置", Place);
            ProbeLog.Try("库存：上面那一条跟着变", () => { if (_barKey != null && _barKey() != _barShown) DrawBar(); });
            ProbeLog.Try("库存：包新放上地面的格子", InstallWrappers);
            ModHelper.Delay(NightRunMod.Id, 0.3f, () => Watch(token));
        }







        public static int SweepToStore(bool keep = false)
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            int n = 0;
            if (store != null && _restricted.Count > 0)
            {
                var inGear = new HashSet<GameItem>(GearWindow.Items());
                foreach (GameItem it in new List<GameItem>(_restricted))
                {
                    if (it == null) continue;
                    if (inGear.Contains(it))
                    {
                        ProbeLog.Line("[库存] 出发清扫：从库存来的 " + it.identifier + "（uniqueId " + it.uniqueId + "）在装备格里，带出门，不送回");
                        continue;
                    }
                    bool ground = GameBridge.OnGround(it);
                    bool loose = it.parentInventory == null && it.unitCount > 0 && !GameBridge.OnBody(it);
                    bool mouse = loose && OnMouse(it);


                    if (loose && !mouse)
                    {
                        ProbeLog.Line("[库存] 出发清扫：从库存来的 " + it.identifier + " 已经用掉了（不在任何格子里、也不在鼠标上），不送回店里");
                        HomeReturn.Forget(it);
                        _restricted.Remove(it);
                        continue;
                    }
                    if (!ground && !mouse)
                    {

                        ProbeLog.Line("[库存] 出发清扫：从库存来的 " + it.identifier + "（uniqueId " + it.uniqueId + "）不在地面也不在鼠标上（"
                            + (GameBridge.OnBody(it) ? "在背包或口袋里，带出门" : "位置不明：parentInventory " + (it.parentInventory != null ? "有" : "无")) + "），不送回");
                        continue;
                    }
                    GameItem x = it;
                    ProbeLog.Try("库存：清扫 " + x.identifier, () =>
                    {
                        string name = HomeReturn.NameOf(x), where;
                        Func<GameItem, bool> stillOut = y => y.parentInventory == null || GameBridge.OnGround(y);
                        HomeReturn.Kind kind = HomeReturn.TryOrigin(x, out where) ? HomeReturn.Kind.Origin : HomeReturn.SendToStore(x, stillOut, false, out where);
                        HomeReturn.NoteName(name, kind, where);
                        ProbeLog.Line("[库存] 出发清扫：从库存来的 " + x.identifier + "（" + name + "，uniqueId " + x.uniqueId + "）" + (ground ? "在地面上" : "在鼠标上") + "，"
                            + (kind != HomeReturn.Kind.Lost ? "已送回店里（" + kind + "）：" + where : "!! 送不回店里"));
                        if (kind != HomeReturn.Kind.Lost) { n++; if (keep) _restricted.Remove(x); }
                    });
                }
            }
            if (!keep) _restricted.Clear();
            return n;
        }


        private static bool OnMouse(GameItem it)
        {
            if (DeadItems.IsDead(it)) return false;
            bool held = false;
            ProbeLog.Try("库存：看鼠标上拿着什么", () =>
            {
                ItemMouseDragHandler one = ItemMouseDragHandler.current;
                ItemMultiSelectHandler many = ItemMultiSelectHandler.current;
                held = (one != null && one.IsDraggingItem && one.GetCurrentItem() == it) || (many != null && many.IsGroupDraggingItem(it));
            });
            return held;
        }


        internal static List<GameItem> RestrictedNow() { return new List<GameItem>(_restricted); }


        public static void Unrestrict(List<GameItem> items)
        {
            if (items == null) return;
            foreach (GameItem it in items) _restricted.Remove(it);
        }


        public static bool IsFromShelf(GameItem it) { return it != null && _restricted.Contains(it); }


        internal static void MarkSplit(GameItem from, GameItem piece)
        {
            if (from == null || piece == null || !_restricted.Contains(from)) return;
            _restricted.Add(piece);
        }







        private static void Place()
        {
            PixelWindow bag;
            if (_window == null || _window.rectTransform == null) return;
            Vector2 want;
            if (BagDock.Split)
            {

                PixelWindow ground = BagDock.Bag;
                if (ground == null || !ground.IsVisible() || BagDock.Current == BagDock.Mode.Collapsed) return;
                PixelWindow gear = GearWindow.Window;
                RectTransform g = gear != null && gear.IsVisible() ? gear.rectTransform : null;
                float baseY = g != null ? g.anchoredPosition.y : -BagDock.CanvasH();
                float top = Mathf.Min(0f, baseY + _window.heightPixels + GapAboveBag);
                float left = Mathf.Max(g != null ? g.anchoredPosition.x : 0f, BagDock.SplitRightOf(top, baseY + GapAboveBag) + 2f);
                want = new Vector2(left, top);
            }
            else
            {
                if (!BagDock.ShownBag(out bag)) return;

                Vector2 bp = BagDrag.Moved ? new Vector2(BagDrag.HomeX(bag), BagDrag.HomeY(bag, 1f)) : bag.rectTransform.anchoredPosition;
                float x = bp.x + Mathf.Max(0f, (bag.widthPixels - _window.widthPixels) / 2f);

                x = Mathf.Max(0f, x);
                float y = Mathf.Min(0f, bp.y + _window.heightPixels + GapAboveBag);
                want = new Vector2(x, y);
            }
            if ((want - _lastWant).sqrMagnitude < 0.01f) return;
            _lastWant = want;
            _window.rectTransform.anchoredPosition = want;
            PixelWindow b0 = BagDock.Bag;
            ProbeLog.Line("[库存] 库存窗口摆到 " + want + "（背包窗口左上角 " + (b0 != null && b0.rectTransform != null ? b0.rectTransform.anchoredPosition.ToString() : "?") + (BagDock.Split ? "，拆开的，摆在装备窗口上面" : "") + "）");
            WinReport.Note("库存窗口", _window);
        }



        internal static void RedrawBar() { if (IsOpen) ProbeLog.Try("库存：重画开关条", DrawBar); }

        private static void DrawBar()
        {
            DestroyBar();
            RectTransform design = Ui.Layer("nightrun_shelfbar", out _barHolder);
            if (design == null) return;
            if (_bar != null)
            {
                _barShown = _barKey != null ? _barKey() : null;
                _bar(design, made => WinReport.Note("库存开关条", made));
                return;
            }
            const float w = 420f, rowH = 36f;
            const float h = Ui.WinTop + rowH + Ui.WinPad;
            RectTransform win = Ui.Window(design, "shelfbar", Mathf.Round((1920f - w) / 2f), 24f, w, h, Loc.T("nightrun.run.shelf_open"));
            WinReport.Note("库存开关条", win);
            float inner = w - 2f * Ui.WinPad;
            Ui.Button(win, Ui.WinPad, Ui.WinTop, inner, rowH, Loc.T("nightrun.run.shelf_close"), 15f, () =>
                ModHelper.Delay(NightRunMod.Id, 0.05f, () => { if (_onClosed != null) _onClosed(); }));
        }

        private static void DestroyBar()
        {
            if (_barHolder != null) UnityEngine.Object.Destroy(_barHolder);
            _barHolder = null;
        }


        public static string Describe()
        {
            if (!IsOpen || _window == null || _window.rectTransform == null) return "没有窗口";
            RectTransform r = _window.rectTransform;
            Canvas cv = r.GetComponentInParent<Canvas>();
            return "原版主库存，大小 " + _window.widthPixels + "×" + _window.heightPixels + "，anchored " + r.anchoredPosition + "，缩放 " + r.lossyScale.x.ToString("0.##")
                + "，在场景里激活 " + r.gameObject.activeInHierarchy + "，画布 " + (cv != null ? cv.name : "无");
        }
    }
}
