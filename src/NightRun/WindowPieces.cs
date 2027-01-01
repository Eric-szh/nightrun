using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{





    internal abstract class WindowPieces
    {

        private readonly string _tag, _winName, _what, _stay;

        internal PixelWindow Window;
        internal GameGridInventory Grid;

        internal bool Adding, Closing, Unlock;

        internal readonly List<GameItem> InBox = new List<GameItem>();

        internal readonly List<GameItem> Pending = new List<GameItem>();

        internal readonly List<GameItem> NoRoom = new List<GameItem>();

        internal readonly List<GameItem> Taken = new List<GameItem>();
        internal readonly Dictionary<GameItem, LootCover> Covers = new Dictionary<GameItem, LootCover>();

        internal readonly Dictionary<GameItem, float> Dur = new Dictionary<GameItem, float>();
        internal Action<GameItem> OnTaken, OnReturned;

        internal readonly List<string> PlanOrder = new List<string>();

        private readonly List<GameItem> _maybeTaken = new List<GameItem>();
        private readonly List<GameItem> _shownNow = new List<GameItem>();
        private int _token;
        private GameItem _active;
        private float _activeEnd;

        protected WindowPieces(string tag, string winName, string what, string stay) { _tag = tag; _winName = winName; _what = what; _stay = stay; }




        protected abstract bool Mine(GameItem item);

        protected abstract void Adopt(GameItem piece, GameItem from);

        protected abstract void Disown(GameItem shell);

        protected abstract void Announce(GameItem item);

        protected abstract void Place();

        protected abstract void ForgetMore();

        protected virtual int TierOf(GameItem item) { return 0; }

        protected virtual string NameOf(GameItem item) { return item.identifier; }

        protected virtual bool Accepts(GameItem item) { return Mine(item); }

        protected virtual bool Arrived(GameItem item) { return Mine(item); }

        protected virtual bool Drop(GameItem item) { return false; }

        protected virtual void Showed(GameItem item) { }

        protected virtual void Chime(GameItem item) { }

        protected virtual void MergedInside(GameItem item) { }

        protected virtual bool TookOwn(GameItem item) { return false; }



        internal bool IsOpen { get { return Window != null; } }


        internal bool Emptied { get { return Window != null && Grid != null && (Grid.childItems == null || Grid.childItems.Count == 0) && NoRoom.Count == 0; } }


        internal bool Holds(GameItem item)
        {
            if (Window == null || Grid == null || Grid.childItems == null) return false;
            foreach (GameItem top in Grid.childItems)
                if (top != null && (top == item || top.FindAllChildItems().Contains(item))) return true;
            return false;
        }


        internal bool Shown(GameItem item) { return Window != null && !Adding && !Closing && InBox.Contains(item); }

        internal bool Within(GameItem item) { return Shown(item) || (Window != null && !Adding && !Closing && item != null && InBox.Exists(top => GameBridge.Kids(top, "窗口里的包").Contains(item))); }


        internal static void OpenSound() { NightSfx.Original("OPEN_CASE_PLASTIC1", "OPEN_CASE_PLASTIC"); }


        internal List<GameItem> Items() { var l = new List<GameItem>(InBox); l.AddRange(Pending); return l; }

        internal bool AllRevealed { get { return Window != null && Pending.Count == 0 && Covers.Count == 0; } }

        internal bool Taking { get { return _maybeTaken.Count > 0; } }

        internal float SecondsLeft
        {
            get
            {
                float s = 0f;
                foreach (GameItem it in Pending)
                {
                    if (it == _active) s += Mathf.Max(0f, _activeEnd - Time.unscaledTime);
                    else { float d; Dur.TryGetValue(it, out d); s += d + LootWindow.RevealGap; }
                }
                return s;
            }
        }




        internal void Begin()
        {
            _token++;
            Reset();
            Adding = false; Closing = false; Unlock = false;
        }

        private void Reset()
        {
            Window = null; Grid = null; _active = null;
            InBox.Clear(); Pending.Clear(); NoRoom.Clear(); Taken.Clear(); _maybeTaken.Clear(); _shownNow.Clear(); Covers.Clear(); Dur.Clear();
            OnTaken = null; OnReturned = null;
            ForgetMore();
        }


        internal static int[] SizeOf(GameItem it)
        {
            try
            {
                GridShape s = it.modifiedShape ?? it.shape;
                return s != null ? new[] { s.width, s.height } : null;
            }
            catch (Exception e) { ProbeLog.Line("!! " + it.identifier + " 量不出占几格: " + e.Message); return null; }
        }

        internal void MakeGrid(int w, int h)
        {
            Grid = new GameGridInventory(w, h);
            Grid.mayInventoryAddItemFunc = (item, inv) => Adding || (item != null && Accepts(item));
            Grid.mayInventoryRemoveItemFunc = (item, inv) => Unlock || item == null || !Covers.ContainsKey(item);
            Grid.onSlotRemoveItemEndFunc = (item, inv, marker) => Removed(item);
            Grid.onSlotAddItemEndFunc = (item, inv, marker) => Added(item);
        }

        internal void Show(string title, string role, Action takeAll, Action close)
        {
            Window = new PixelWindow(true, title, WindowStyle.Machinery);
            MachineryPanel panel = MachineHelper.Panel(Loc.T("nightrun.battle.box_label"), Grid, role, true);
            TakeAll.Attach(Window, panel, takeAll, role + "_takeall");
            Window.closeCallback = () => ProbeLog.Try("关" + _winName, close);
            Window.Validate();
            Window.Show();
            DropWatch.Attach(Window.rectTransform, () => Grid);
        }


        internal void Replace() { if (Window != null) ProbeLog.Try("摆" + _winName, Place); }




        internal void PlaceAtOpen(GameItem it, bool shown)
        {
            var before = new HashSet<GameItem>();
            if (Grid.childItems != null) foreach (GameItem c in Grid.childItems) before.Add(c);
            int left = GraphUtils.TryAcceptAll(Grid, it, -1);
            var placed = new List<GameItem>();
            if (it.parentInventory == (GameInventory)Grid) placed.Add(it);

            if (Grid.childItems != null)
                foreach (GameItem c in Grid.childItems)
                    if (c != null && c != it && !before.Contains(c) && !Mine(c)) { Adopt(c, it); placed.Add(c); }
            if (it.parentInventory != (GameInventory)Grid)
            {
                if (left <= 0)
                {

                    Disown(it);
                    ProbeLog.Line(_tag + " " + it.identifier + " 叠进了格子里已有的同种物品");
                    ProbeLog.Try("销毁叠进去的空壳", it.Destroy);
                }
                else if (!Drop(it))
                {
                    NoRoom.Add(it);
                    ProbeLog.Line(_tag + " " + it.identifier + " 格子放不下（剩 " + left + " 份），" + _stay);
                }
            }
            foreach (GameItem p in placed)
            {
                PlanOrder.Add(NameOf(p));
                if (shown) { InBox.Add(p); Showed(p); _shownNow.Add(p); continue; }
                Pending.Add(p);
                Dur[p] = LootWindow.RevealSeconds(p.GetBaseValue(), TierOf(p));
                Cover(p);
            }
        }


        internal int AnnounceShown()
        {
            int n = _shownNow.Count;
            foreach (GameItem it in new List<GameItem>(_shownNow)) { GameItem x = it; ProbeLog.Try("揭晓过的" + _what, () => Announce(x)); }
            _shownNow.Clear();
            return n;
        }

        internal void Cover(GameItem it)
        {
            LootCover cover = null;
            ProbeLog.Try("盖上载入中", () => cover = LootCover.Attach(it));
            if (cover != null) Covers[it] = cover;
        }


        internal void Uncover(GameItem it)
        {
            LootCover cover;
            if (!Covers.TryGetValue(it, out cover)) return;
            Covers.Remove(it);
            if (cover != null) ProbeLog.Try("揭开载入中", cover.Remove);
        }


        internal void TakeOut(GameItem it)
        {
            Uncover(it);
            if (Grid != null && it.parentInventory == (GameInventory)Grid) ProbeLog.Try("从" + _winName + "的格子里拿出来", () => Grid.Expel(it));
        }



        internal void StartReveal() { StartNext(_token, LootWindow.RevealLead); }


        private void StartNext(int token, float lead)
        {
            _active = null;
            if (token != _token || Window == null) return;
            if (Pending.Count == 0) { ProbeLog.Line(_tag + " 全部揭晓（格子里 " + InBox.Count + " 件）"); return; }
            GameItem it = Pending[0];
            float d = Dur[it];
#if !NR_RELEASE
            if (LootWindow.DevFastReveal) lead = d = 0f;
#endif
            _active = it;
            _activeEnd = Time.unscaledTime + lead + d;
            LootCover cover;
            if (Covers.TryGetValue(it, out cover) && cover != null) cover.Begin(Time.unscaledTime + lead, d);
            ModHelper.Delay(NightRunMod.Id, lead + d, () => ProbeLog.Try("揭晓" + _what, () => RevealOne(token, it)));
        }

        private void RevealOne(int token, GameItem it)
        {
            if (token != _token || Window == null) return;

            if (!Pending.Remove(it)) { if (_active == it) StartNext(token, LootWindow.RevealGap); return; }
            _active = null;
            LootCover cover;
            if (it.parentInventory == (GameInventory)Grid && Covers.TryGetValue(it, out cover) && cover != null)
            {
                Covers.Remove(it);
                ProbeLog.Try("揭晓动效", () => cover.Reveal(TierOf(it) >= (int)LootTier.Hot));
            }
            else Uncover(it);
            if (it.parentInventory != (GameInventory)Grid)
            {
                NoRoom.Add(it);
                ProbeLog.Line("!! " + _tag + " 揭晓时 " + it.identifier + " 已经不在格子里，" + _stay);
            }
            else
            {
                InBox.Add(it);
                Showed(it);
                Chime(it);
                NightSfx.Original(it.soundDragEnd, null);
                Announce(it);
            }
            StartNext(token, LootWindow.RevealGap);
        }



        private void Added(GameItem item)
        {
            if (Adding || Closing || item == null || InBox.Contains(item) || Pending.Contains(item)) return;
            if (!Arrived(item)) return;
            Landed(item);
            RunSession.LootLanded(item);

            if (!Taken.Remove(item)) return;
            ProbeLog.Line(_tag + " 放回 " + item.identifier + "（" + item.name + "）");
            if (OnReturned != null) ProbeLog.Try("放回" + _what, () => OnReturned(item));
        }


        protected void Landed(GameItem item) { InBox.Add(item); _maybeTaken.Remove(item); }


        private void Removed(GameItem item)
        {
            if (Closing || Adding || item == null || !InBox.Remove(item)) return;
            if (item == Merging) { MergedInside(item); return; }
            _maybeTaken.Add(item);
            ModHelper.Delay(NightRunMod.Id, 0.15f, () => ProbeLog.Try("拿走" + _what, () => SettleTaken(item)));
        }


        internal bool Split(GameItem from, GameItem piece)
        {
            if (Window == null || Closing || !InBox.Contains(from)) return false;
            Adopt(piece, from);
            _maybeTaken.Add(piece);
            _origins[piece] = new Origin { From = from, Units = from.unitCount + piece.unitCount };
            WaitLanded(piece);
            return true;
        }


        private void WaitLanded(GameItem piece)
        {
            ModHelper.Delay(NightRunMod.Id, 0.15f, () =>
            {
                if (!_maybeTaken.Contains(piece)) return;
                if (piece.unitCount > 0 && piece.parentInventory == null) { WaitLanded(piece); return; }
                ProbeLog.Try("拆出来的一份", () => SettleTaken(piece));
            });
        }


        private void SettleTaken(GameItem item)
        {
            if (!_maybeTaken.Remove(item) || InBox.Contains(item)) return;
            if (Grid != null && item.parentInventory == (GameInventory)Grid) { InBox.Add(item); RunSession.LootLanded(item); return; }
            if (WentBack(item) || TookOwn(item)) return;
            ProbeLog.Line(_tag + " 拿走 " + item.identifier + "（" + item.name + "）×" + Math.Max(1, item.unitCount));
            Taken.Add(item);
            if (OnTaken != null) OnTaken(item);
        }

        internal void SettleAll() { foreach (GameItem it in new List<GameItem>(_maybeTaken)) SettleTaken(it); }




        internal void SettleNow(GameItem item)
        {
            if (Window == null || Closing || item == null || !_maybeTaken.Contains(item)) return;
            if (item.unitCount <= 0 || item.parentInventory == null || item.parentInventory == (GameInventory)Grid) return;
            SettleTaken(item);
        }


        internal void TakeAllNow()
        {
            if (Window == null) return;
            int ground;
            int left = TakeAll.Move(InBox, Grid, _tag, out ground);
            SettleAll();
            RunSession.TakeAllReport(ground, left);
        }





        internal GameItem DragFirstOut(out string where)
        {
            where = "";
            if (Window == null || InBox.Count == 0) return null;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return null;
            GameItem it = InBox[0];
            BodySpot spot = GameBridge.PutOnBody(it, left => left <= 0 && it.parentInventory != (GameInventory)Grid);
            if (spot != BodySpot.None) where = GameBridge.BodyName(spot);
            if (where == "" && e.afterhourInventory != null && GraphUtils.TryAcceptAll(e.afterhourInventory, it, -1) <= 0 && it.parentInventory != (GameInventory)Grid) where = "地面";
            SettleAll();
            return where == "" ? null : it;
        }




        internal void StartClose()
        {
            SettleAll();
            Closing = true;
            _token++;
        }


        internal void EndClose()
        {
            PixelWindow w = Window;
            Reset();
            if (w != null)
            {

                w.closeCallback = null;
                ProbeLog.Try("藏" + _winName, () => w.Hide());
                ModHelper.Delay(NightRunMod.Id, 0.5f, () => ProbeLog.Try("销毁" + _winName, w.Destroy));
            }
            Closing = false;
        }




        internal static GameItem Merging;





        private struct Origin { public GameItem From; public int Units; }
        private static readonly Dictionary<GameItem, Origin> _origins = new Dictionary<GameItem, Origin>();


        private static bool WentBack(GameItem piece)
        {
            Origin o;
            if (!_origins.TryGetValue(piece, out o)) return false;
            _origins.Remove(piece);
            return piece.unitCount <= 0 && o.From != null && o.From.unitCount >= o.Units;
        }

        internal static void Clear() { _origins.Clear(); }
    }
}
