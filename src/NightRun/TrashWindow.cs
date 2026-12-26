using System;
using System.Collections.Generic;
using UnityEngine;
using NightRun.Rules;

namespace NightRun
{












    internal static class TrashWindow
    {
        private const string Role = "nightrun_trash", ButtonRole = "nightrun_trash_button";

        private const int MinColumnW = 64, ButtonH = 24;

        private static PixelWindow _window;
        private static GameSlotInventory _slot;
        private static MachineryPanel _slotPanel, _buttonPanel;
        private static MachineryPanelRow _row;
        private static MachineryButton _button;
        private static bool _docked;
        private static float _scale = 1f;
        private static int _token;
        private static bool _busy;
        private static GameItem _held;
        private static string _sig = "";
        private static string _lastRefuse = "";


        internal static GameItem Item { get { return _slot != null ? _slot.childItem : null; } }


        internal static bool Shown { get { return _window != null && _window.IsVisible(); } }

        internal static PixelWindow Window { get { return _window; } }

        internal static bool IsButton(object element) { return _button != null && ReferenceEquals(element, _button); }
        internal static MachineryButton Button { get { return _button; } }
        internal static GameSlotInventory Slot { get { return _slot; } }




        internal static void Sync(bool show)
        {
            bool board = TargetBoard.IsOpen;
            if (_window == null)
            {
                if (board || !BagDock.Night || !(RouteView.IsOpen || BattleView.IsOpen || SummaryView.IsOpen)) return;
                Open();
                if (_window == null) return;
            }
            bool want = show && !board;
            bool was = _docked;
            _docked = want;
            if (_window.rectTransform == null) return;
            if (!want && _window.IsVisible()) _window.Hide();
            else if (want && !_window.IsVisible()) { _window.Show(); _sig = ""; }
            if (was != want) GearWindow.Replace();
        }

        private static void Open()
        {
            _token++;
            _window = new PixelWindow(false, Loc.T("nightrun.trash.title"), WindowStyle.Machinery);

            _slot = new DropAtMouseSlot(3, 3);
            _slot.SetTooltipName(Loc.T("nightrun.trash.title"));
            _slot.mayInventoryAddItemFunc = (item, inv) => MayAdd(item);
            _slot.onSlotAddItemEndFunc = (item, inv, marker) => ProbeLog.Try("销毁格子放进东西", () => Added());
            _slot.onSlotRemoveItemEndFunc = (item, inv, marker) => ProbeLog.Try("销毁格子拿走东西", () => Removed());

            _slotPanel = MachineHelper.Panel(null, _slot, Role, true);
            _button = new MachineryButton(Loc.T("nightrun.trash.button"), () => OnButton(), -1, ButtonH);
            _buttonPanel = new MachineryPanel((string)null, _button, ButtonRole);

            _slotPanel.SetMinWidth(MinColumnW);
            _buttonPanel.SetMinWidth(MinColumnW);
            _row = new MachineryPanelRow(new[] { _slotPanel, _buttonPanel }).SetColumns(1);
            _window.Attach(_row);
            _window.Validate();
            _window.Show();

            RectTransform rt = _window.rectTransform;
            if (rt != null) rt.anchoredPosition = new Vector2(-20000f, 0f);
            _docked = true;
            _held = null;
            _scale = 1f;
            _sig = "";
            ApplyButton();
            ProbeLog.Line("[销毁] 销毁窗口已打开（" + _window.widthPixels + "×" + _window.heightPixels + "）");
        }


        internal static void Close()
        {
            if (_window == null) return;
            _token++;
            _busy = true;
            try
            {
                GameItem left = Item;
                if (left != null)
                {
                    ProbeLog.Line("[销毁] !! 离开时格子里的 " + left.identifier + " 哪儿都放不下，随离开丢掉");
                    ProbeLog.Try("丢掉销毁格子里放不下的", () => { left.CloseContentWindow(true); left.Destroy(); });
                }
                PixelWindow w = _window;
                w.Hide();

                ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁\"销毁\"窗口", () => { if (w.rectTransform != null) w.Destroy(); }));
            }
            catch (Exception e) { ProbeLog.Line("!! 关销毁窗口出错: " + e.GetType().Name + ": " + e.Message); }
            finally { _busy = false; }
            Drop();
        }


        internal static void Forget()
        {
            _token++;
            Drop();
        }

        private static void Drop()
        {
            _window = null;
            _slot = null;
            _slotPanel = null;
            _buttonPanel = null;
            _row = null;
            _button = null;
            _held = null;
            _docked = false;
            _busy = false;
            _scale = 1f;
            _sig = "";
            _lastRefuse = "";
            _spot = null;
        }




        internal static float RowWidth { get { return _window != null && _docked ? _window.widthPixels : 0f; } }
        internal static float RowHeight { get { return _window != null && _docked ? _window.heightPixels : 0f; } }
        internal static float Scale { get { return _scale; } }


        internal static void SetRowScale(float scale)
        {
            _scale = scale > 0f ? scale : 1f;
            Follow();
        }


        internal static void FitHeight(int bagHeight)
        {
            if (_window == null || _row == null) return;
            if (_fitFor == bagHeight && _fitGot == _window.heightPixels) return;
            int before = _window.heightPixels;
            foreach (MachineryPanel p in new[] { _slotPanel, _buttonPanel })
            {
                if (p.content != null) p.content.ResizePixels(0, 0);
                p.ResizePixels(0, 0);
            }
            _row.Validate();
            _window.Validate();
            int extra = bagHeight - _window.heightPixels;
            if (extra > 0)
            {
                _slotPanel.ResizePixels(_slotPanel.widthPixels, _slotPanel.heightPixels + extra);
                _row.Validate();
                _window.Validate();
            }
            if (_window.heightPixels < bagHeight) _window.ResizePixels(_window.widthPixels, bagHeight);
            _fitFor = bagHeight;
            _fitGot = _window.heightPixels;
            ProbeLog.Line("[销毁] 销毁窗口高 " + before + " → " + _window.heightPixels + "（背包窗口 " + bagHeight + "），宽 " + _window.widthPixels
                + "；格子栏 " + _slotPanel.widthPixels + "×" + _slotPanel.heightPixels + "，按钮栏 " + _buttonPanel.widthPixels + "×" + _buttonPanel.heightPixels);
        }

        private static int _fitFor, _fitGot;

        private static Vector2? _spot;


        internal static void SetSpot(Vector2? pos) { _spot = pos; }


        internal static void Follow()
        {
            if (_window == null || !_docked) return;
            RectTransform rt = _window.rectTransform;
            PixelWindow bag = BagDock.Bag;
            RectTransform b = bag != null ? bag.rectTransform : null;
            if (rt == null || b == null) return;
            Vector2 bp = b.anchoredPosition;
            if (bp == Vector2.zero && !_spot.HasValue) return;
            float sb = b.localScale.x;
            if (Mathf.Abs(rt.localScale.x - _scale) > 0.0005f) rt.localScale = new Vector3(_scale, _scale, 1f);
            var pos = _spot.HasValue ? _spot.Value : new Vector2(bp.x + bag.widthPixels * sb, bp.y - bag.heightPixels * sb + _window.heightPixels * _scale);
            if (rt.anchoredPosition == pos) return;
            rt.anchoredPosition = pos;
            if (!BagDrag.Moved) ProbeLog.Line("[销毁] 销毁窗口摆到 " + pos + "，大小 " + _window.widthPixels + "×" + _window.heightPixels + "，缩放 " + _scale.ToString("0.###"));
        }


        internal static void Tick()
        {
            if (_window == null || !_docked) return;
            if (_window.rectTransform == null) { Forget(); return; }
            PixelWindow bag = BagDock.Bag;
            RectTransform b = bag != null ? bag.rectTransform : null;

            if (BagDock.HiddenByOthers(bag))
            {
                if (_window.IsVisible()) { _window.Hide(); ProbeLog.Line("[销毁] 外出窗口被藏起来了（别的 mod），销毁窗口跟着藏"); }
                return;
            }
            bool back = false;
            if (!_window.IsVisible()) { _window.Show(); _sig = ""; back = true; }


            if (back) ModHelper.Delay(NightRunMod.Id, 0.02f, () => ProbeLog.Try("关闭按钮跟着回来", () => BagCloseButton.Refresh("外出窗口被别的 mod 放回来")));
            if (b == null) return;
            Vector2 ap = b.anchoredPosition;
            string sig = bag.widthPixels + "|" + bag.heightPixels + "|" + ap.x + "|" + ap.y + "|" + b.localScale.x;

            PixelWindow pocket = BagDock.SplitPocket;
            if (pocket != null && pocket.rectTransform != null) sig += "|p" + pocket.IsVisible() + "|" + pocket.rectTransform.anchoredPosition + "|" + pocket.widthPixels + "|" + pocket.heightPixels;
            if (sig != _sig)
            {
                _sig = sig;
                GearWindow.Replace();
            }
            Follow();
        }




        private static readonly string[] StoryItems = { "luxury_supply_crate", "self_refilling_neuroactive_perfume" };







        internal static string RefuseKey(GameItem item)
        {
            if (GeneralHelper.IsHazardousWaste(item)) return "nightrun.trash.hazard";
            if (Array.IndexOf(StoryItems, item.identifier) >= 0) return "nightrun.trash.important";
            if (item.IsTag("BACKPACK_TAG")) return DirectChildCount(item) > 0 ? "nightrun.trash.bag_filled" : null;
            if (item.IsTag("CONTAINER_TAG") || ItemPlaces.LockedShut(item)) return null;
            return item.IsTag("IMPORTANT_TAG") ? "nightrun.trash.important" : null;
        }


        private static bool MayAdd(GameItem item)
        {
            try
            {
                if (item == null || !GeneralHelper.IsItemOwned(item)) return false;

                if (LootWindow.Holds(item) || CaptureWindow.Holds(item)) return false;
                if (_slot != null && _slot.childItem != null && _slot.childItem != item) return false;
                string key = RefuseKey(item);
                if (key == null) return true;
                Refuse(item, Loc.T(key, item.name), key);
                return false;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [销毁] 格子判断出错: " + e.GetType().Name + ": " + e.Message);
                return false;
            }
        }


        private static void Refuse(GameItem item, string text, string key)
        {
            bool first = _lastRefuse != item.uniqueId + key;
            _lastRefuse = item.uniqueId + key;
            if (first) ProbeLog.Line("[销毁] 拒收 " + item.identifier + "（uniqueId " + item.uniqueId + "）：" + text);
            RunSession.TrashHint(text, first);
        }



        private static void Added()
        {
            GameItem item = Item;
            if (item == null) return;
            _held = item;
            _lastRefuse = "";
            ProbeLog.Line("[销毁] 放入 " + item.identifier + "（uniqueId " + item.uniqueId + "，" + Math.Max(1, item.unitCount) + " 份）");
            RunSession.TrashTook(item);
            Changed();
            ProbeLog.Flush();
        }

        private static void Removed()
        {
            GameItem item = _held;
            _held = Item;
            ApplyButton();
            if (_busy || item == null) return;
            if (Item == item) return;
            ProbeLog.Line("[销毁] 拿出 " + item.identifier + "（uniqueId " + item.uniqueId + "）");

            int token = _token;
            Drugs.Later(() => { if (token == _token) RunSession.TrashGaveBack(item); });
            Changed();
        }

        private static void Changed()
        {
            ApplyButton();

            _fitFor = 0;
            GearWindow.Replace();
            int token = _token;
            foreach (float t in new[] { 0.05f, 0.3f })
                ModHelper.Delay(NightRunMod.Id, t, () => { if (token == _token) ProbeLog.Try("销毁窗口重排", () => { _fitFor = 0; GearWindow.Replace(); ApplyButton(); }); });
            ProbeLog.Try("销毁窗口变了，重画", RunSession.TrashChanged);
        }

        private static void ApplyButton()
        {
            if (_button != null) _button.SetDisabled(Item == null);
        }







        private static string ConfirmText(GameItem item)
        {
            if (ItemPlaces.LockedShut(item)) return Loc.T("nightrun.trash.confirm_locked", item.name);
            if (item.IsTag("BACKPACK_TAG")) return Loc.T("nightrun.trash.confirm_bag", item.name);
            if (!item.IsTag("CONTAINER_TAG")) return null;
            int n = DirectChildCount(item);
            return n > 0 ? Loc.T("nightrun.trash.confirm_items", item.name, n) : null;
        }


        private static int DirectChildCount(GameItem item)
        {
            int n = 0;
            foreach (GameItem c in item.FindAllChildItems())
                if (c != null && c != item && c.parentInventory != null && c.parentInventory.GetParentItem() == item) n++;
            return n;
        }


        private static void Press()
        {
            GameItem item = Item;
            if (item == null) return;
            string ask = ConfirmText(item);
            if (ask == null) { DestroyHeld(); return; }
            GenericConfirmationUIManager g = GenericConfirmationUIManager.Instance;
            if (g == null) { ProbeLog.Line("!! [销毁] 原版确认框拿不到，不销毁"); return; }
            int token = _token;
            ProbeLog.Line("[销毁] 弹确认框：" + ask);
            g.OpenPanel(ask, Loc.T("nightrun.trash.button"), Loc.T("nightrun.run.confirm_cancel"),
                () => ProbeLog.Try("确认后销毁", () => { if (token == _token && Item == item) DestroyHeld(); ProbeLog.Flush(); }),
                () => ProbeLog.Line("[销毁] 确认框点了取消，东西留在格子里"));
        }


        private static void OnButton()
        {
            int token = _token;
            ModHelper.Delay(NightRunMod.Id, 0.02f, () => { if (token == _token) ProbeLog.Try("销毁", Press); ProbeLog.Flush(); });
        }


        internal static string DestroyHeld()
        {
            GameItem item = Item;
            if (item == null) return null;
            string id = item.identifier, name = item.name, sound = item.soundDragEnd, uid = item.uniqueId.ToString();
            int units = Math.Max(1, item.unitCount);
            List<Dictionary<string, object>> told = RunSession.TrashAppraise(item);
            _busy = true;
            try
            {
                item.CloseContentWindow(true);
                RunSession.TrashForgetDestroyed(item);
                item.Destroy();
            }
            finally { _busy = false; }
            _held = Item;
            ProbeLog.Line("[销毁] 销毁 " + id + "（" + name + "，uniqueId " + uid + "，" + units + " 份）" + (Item == null ? "" : " !! 格子里还有东西"));
            PlaySound("trash_close", sound);
            Changed();
            foreach (Dictionary<string, object> one in told) ModApi.Send("item_destroyed", one);
            return id;
        }

        private static void PlaySound(string id, string fallback)
        {
            AudioManager am = AudioManager.Instance;
            if (am == null) return;
            if (!string.IsNullOrEmpty(id) && am.CanPlay(id)) { am.Play(id); return; }
            if (!string.IsNullOrEmpty(fallback) && am.CanPlay(fallback)) am.Play(fallback);
        }







        internal static void PutBack(string why)
        {
            GameItem item = Item;
            if (item == null) return;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return;
            Func<bool> stuck = () => _slot != null && _slot.childItem == item;
            string where = null;
            _busy = true;
            try
            {
                ProbeLog.Try("销毁格子放回地面", () => GraphUtils.TryAcceptAll(e.afterhourInventory, item, -1));
                if (!stuck()) where = "地面";
                if (where == null)
                {
                    GameItem bag = e.afterhourPocketSlotInvBackpack != null ? e.afterhourPocketSlotInvBackpack.childItem : null;
                    if (bag != null && bag != item) ProbeLog.Try("销毁格子放回背包", () => GraphUtils.TryAcceptAll(bag, item, -1));
                    if (!stuck()) where = "背包";
                }
                if (where == null)
                    foreach (GameSlotInventory pocket in new[] { e.afterhourPocketSlotInvLeft, e.afterhourPocketSlotInvRight })
                    {
                        if (pocket == null || pocket.childItem != null) continue;
                        ProbeLog.Try("销毁格子放回口袋", () => pocket.TryAcceptAll(item));
                        if (!stuck()) { where = "口袋"; break; }
                    }
            }
            finally { _busy = false; }
            _held = Item;
            ProbeLog.Line("[销毁] " + why + "：格子里的 " + item.identifier + "（uniqueId " + item.uniqueId + "）" + (where != null ? "挪回" + where : " !! 地面、背包、口袋都放不下"));
            if (where != null)
            {
                RunSession.TrashGaveBack(item);
                Changed();
            }
            ProbeLog.Flush();
        }




        internal static bool DevPut(GameItem item, out string why)
        {
            why = "";
            if (_window == null || _slot == null) { why = "销毁窗口没开"; return false; }
            if (item == null) { why = "没有这一件"; return false; }
            if (_slot.childItem != null) { why = "格子里已经有 " + _slot.childItem.identifier; return false; }
            _slot.TryAcceptAll(item);
            if (_slot.childItem != item)
            {
                string key = RefuseKey(item);
                why = "原版格子没收下" + (key != null ? "：" + Loc.T(key, item.name) : "（归属 " + GeneralHelper.IsItemOwned(item) + "）");
                return false;
            }
            return true;
        }


        internal static bool DevPress(out string what)
        {
            if (_window == null) { what = "销毁窗口没开"; return false; }
            if (Item == null) { what = "格子空着，按钮是灰的"; return false; }
            what = "按了\"销毁\"（" + Item.identifier + "）";
            OnButton();
            return true;
        }


        internal static string DevState()
        {
            if (_window == null) return "trash.window=没有";
            RectTransform rt = _window.rectTransform;
            GameItem item = Item;
            return "trash.window=" + (_window.IsVisible() ? "显示" : "收起") + " pos=" + (rt != null ? rt.anchoredPosition.ToString() : "?")
                + " size=" + _window.widthPixels + "x" + _window.heightPixels + " scale=" + (rt != null ? rt.localScale.x.ToString("0.###") : "?")
                + " item=" + (item != null ? item.identifier + "×" + Math.Max(1, item.unitCount) : "-")
                + " button=" + (_button == null ? "?" : _button.isDisabled ? "灰" : "可点");
        }
    }
}
