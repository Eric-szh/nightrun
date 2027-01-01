using System;
using NightRun.Rules;
using UnityEngine;
using System.Collections.Generic;

namespace NightRun
{

    internal abstract class WindowShell<TPieces> where TPieces : WindowPieces, new()
    {
        protected static readonly TPieces P = new TPieces();

        public static bool IsOpen { get { return P.IsOpen; } }
        internal static bool Emptied { get { return P.Emptied; } }
        internal static bool Holds(GameItem item) { return P.Holds(item); }
        internal static bool Shown(GameItem item) { return P.Shown(item); }
        internal static bool Within(GameItem item) { return P.Within(item); }
        internal static void SettleNow(GameItem item) { P.SettleNow(item); }
        internal static void TakeAllNow() { P.TakeAllNow(); }
        internal static void Replace() { P.Replace(); }
        internal static PixelWindow Window { get { return P.Window; } }
        internal static GameGridInventory DevGrid { get { return P.Grid; } }
        internal static int DevShown { get { return P.InBox.Count; } }
        internal static int DevPending { get { return P.Pending.Count; } }
        internal static int DevCovered { get { return P.Covers.Count; } }
        internal static int DevTakenCount { get { return P.Taken.Count; } }
        internal static bool DevIsCovered(GameItem it) { return it != null && P.Covers.ContainsKey(it); }
        internal static bool DevRevealed { get { return P.AllRevealed; } }
        internal static bool DevTaking { get { return P.Taking; } }
        internal static float DevSecondsLeft { get { return P.SecondsLeft; } }
        internal static List<GameItem> DevItems() { return P.Items(); }
        internal static GameItem DevDragFirstOut(out string where) { return P.DragFirstOut(out where); }
    }
}
