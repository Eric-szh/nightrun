using System;
using UnityEngine;

namespace NightRun
{







    internal static class DragLayer
    {
        private sealed class Gesture
        {
            public GameItem Item;
            public GameInventory Parent;
            public int Units, ReleasedAt;
            public DragRules.Drop Drop;
        }

        private static Gesture _drag;
        private static Gesture _judge;


        public static bool Busy { get { return _drag != null || _judge != null; } }


        public static void Reset() { _drag = null; _judge = null; }


        public static void Watch(int frame, bool dragging, GameItem item, bool released, Func<GameItem, GameItem> under)
        {

            if (_drag != null && !released && (!dragging || item != _drag.Item)) _drag = null;
            if (_drag == null && dragging && item != null && DragRules.Watches(item))
            {
                DragRules.OpenDragged(item);
                _drag = new Gesture { Item = item, Parent = item.parentInventory, Units = item.unitCount };
            }
            if (_drag == null || !released) return;
            Gesture g = _drag;
            _drag = null;
            DragRules.Drop d = DragRules.Capture(g.Item, under(g.Item));
            if (d == null) return;

            d.Parent = g.Parent;
            d.Units = g.Units;
            g.Drop = d;
            g.ReleasedAt = frame;
            _judge = g;
        }


        public static string Judge(int frame, bool dragging, GameItem item)
        {
            if (_judge == null || frame <= _judge.ReleasedAt) return null;
            Gesture g = _judge;
            _judge = null;
            if (dragging && item == g.Item)
            {
                ProbeLog.Line("[" + g.Drop.Rule.Tag + "] 松手后这件还在拖着（别的处理接着在用），长夜不做。" + DragSuspects.Short());
                ProbeLog.Flush();
                return "还在拖着，不做";
            }
            string got = DragRules.Finish(g.Drop);
            ProbeLog.Flush();
            return got;
        }


        public static string Tick(int frame, bool dragging, GameItem item, bool released, Func<GameItem, GameItem> under)
        {
            Watch(frame, dragging, item, released, under);
            return Judge(frame, dragging, item);
        }
    }






    [DefaultExecutionOrder(-10000)]
    internal class DragWatch : MonoBehaviour
    {
        private static GameObject _go;
        private static bool _warned;
        private static readonly Func<GameItem, GameItem> Under = UnderCursor;


        internal static void Boot()
        {
            if (_go != null) return;
            _go = new GameObject("nightrun_drag_watch");
            DontDestroyOnLoad(_go);
            _go.AddComponent<DragWatch>();
        }

        internal static void Remove()
        {
            if (_go != null) Destroy(_go);
            _go = null;
            DragLayer.Reset();
            HandFull.Reset();
        }

        internal static bool Running { get { return _go != null && _go.activeInHierarchy; } }


        internal static bool Dragging()
        {
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            ItemMultiSelectHandler m = ItemMultiSelectHandler.current;
            return (h != null && h.IsDraggingItem) || (m != null && m.IsGroupDragging);
        }


        internal static GameItem UnderCursor(GameItem dragged)
        {
            GameItemElement element = dragged as GameItemElement;
            return RenderHandler.RaycastElement<GameItemElement>((Vector2)Input.mousePosition, element != null ? element.fakeBackground : null);
        }

        internal static void Look()
        {
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            bool dragging = h != null && h.IsDraggingItem;
            DragLag.Frame(Time.unscaledDeltaTime, dragging, dragging ? h.GetCurrentItem() : null);
            if (dragging) ReturnLedger.PlayerHolds(h.GetCurrentItem());
            MedStack.OnDrag(dragging ? h.GetCurrentItem() : null);

            bool released = (dragging || DragLayer.Busy) && h != null && Application.isFocused && Input.GetKeyUp(h.key);
            if (released && dragging)
            {
                GameItem current = h.GetCurrentItem();
                HandFull.Release(Time.frameCount, current, HandFull.HandUnderCursor(current));
            }
            DragLayer.Watch(Time.frameCount, dragging, dragging ? h.GetCurrentItem() : null, released, Under);
            StuckItemLog.Look(h);
        }

        internal static void LookLate()
        {
            if (!DragLayer.Busy && !HandFull.Busy) return;
            ItemMouseDragHandler h = ItemMouseDragHandler.current;
            bool dragging = h != null && h.IsDraggingItem;
            GameItem current = dragging ? h.GetCurrentItem() : null;
            DragLayer.Judge(Time.frameCount, dragging, current);
            HandFull.Judge(Time.frameCount, dragging, current);
        }

        private void Update() { Guard(false); }

        private void LateUpdate() { Guard(true); }

        private static void Guard(bool late)
        {
            long perf = PerfMeter.Now();
            try
            {
#if !NR_RELEASE
                long from = System.Diagnostics.Stopwatch.GetTimestamp();
                bool before = DragLayer.Busy;
                if (late) LookLate(); else Look();
                DevCost.Add(System.Diagnostics.Stopwatch.GetTimestamp() - from, late, before || DragLayer.Busy, DragLayer.Busy);
#else
                if (late) LookLate(); else Look();
#endif
            }
            catch (Exception e)
            {
                DragLayer.Reset();
                HandFull.Reset();
                if (_warned) return;
                _warned = true;
                ProbeLog.Line("!! [拖放] 每帧看松手出错（只记这一次），别的照常: " + e);
                ProbeLog.Flush();
            }
            PerfMeter.Add("盯拖放", perf);
        }

#if !NR_RELEASE

        internal static class DevCost
        {
            private static long _frame, _idle, _idleTicks, _drag, _dragTicks, _dragMax;
            private static bool _watched;

            internal static void Add(long ticks, bool late, bool watched, bool still)
            {
                _frame += ticks;
                _watched |= watched;
                if (!late) return;
                if (!_watched) { _idle++; _idleTicks += _frame; }
                else
                {
                    _drag++;
                    _dragTicks += _frame;
                    if (_frame > _dragMax) _dragMax = _frame;
                    if (!still)
                    {
                        ProbeLog.Line("[开发] 拖放每帧耗时：这次盯着拖了 " + _drag + " 帧，平均 " + Micro(_dragTicks, _drag) + " 微秒，最长一帧 " + Micro(_dragMax, 1)
                            + " 微秒；没在盯的 " + _idle + " 帧平均 " + Micro(_idleTicks, _idle) + " 微秒");
                        ProbeLog.Flush();
                        _drag = _dragTicks = _dragMax = 0;
                    }
                }
                _frame = 0;
                _watched = false;
            }

            internal static string Micro(long ticks, long count)
            {
                return count == 0 ? "-" : (ticks * 1000000.0 / System.Diagnostics.Stopwatch.Frequency / count).ToString("0.###");
            }
        }
#endif
    }
}
