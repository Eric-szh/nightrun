using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static class AskQueue
    {
        private sealed class Ask { internal TalkDef Def; internal Action<int> Done; }
        private static readonly Queue<Ask> _next = new Queue<Ask>();

        internal static bool IsOpen { get { return DialogBox.IsOpen || Counter.IsOpen || ReceiptBox.IsOpen; } }


        internal static void Show(TalkDef def, Action<int> done)
        {
            _next.Enqueue(new Ask { Def = def, Done = done });
            Next();
        }


        internal static void Next()
        {
            while (!IsOpen && _next.Count > 0)
            {
                Ask a = _next.Dequeue();
                var counter = a.Def as CounterDef;
                var slip = a.Def as ReceiptDef;
                if (slip != null) ReceiptBox.Open(slip);
                else if (counter != null) Counter.Open(counter, a.Done);
                else DialogBox.Open((DialogDef)a.Def, a.Done);
            }
        }


        internal static void Drop(string why)
        {
            _next.Clear();
            DialogBox.Drop();
            ReceiptBox.Drop();
            Counter.Close(why);
        }


        internal static void Forget()
        {
            _next.Clear();
            DialogBox.Drop();
            ReceiptBox.Drop();
            Counter.Forget();
        }
    }
}
