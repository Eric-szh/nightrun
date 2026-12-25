using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Row = System.Collections.Generic.Dictionary<string, object>;

namespace NightRun.Rules
{





    public static class FoeThinking
    {

        public static bool FoesThinking(this Battle b) { return Holding(b) || b.FriendsThinking(); }


        public static bool FriendsThinking(this Battle b) { return AllyTurns.Waiting(b); }

        private static bool Holding(Battle b) { CommandState s = b.States.Get<CommandState>(); return s != null && s.Waiting; }


        internal static bool FoesThinkingAtDoor(this Battle b) { return b.Round <= 1 && Holding(b); }


        public static void Allow(RoomSetup setup) { if (ModRegistry.Now.Commanders.Length > 0 || ModRegistry.Now.HasMinds) CommandState.Open(setup.States, "", true); }


        public static string[] ThinkingMods(this Battle b)
        {
            var l = new List<string>();
            foreach (FoeReply a in Slots(b)) if (!a.Answered && !l.Contains(a.Source)) l.Add(a.Source);
            return l.ToArray();
        }


        public static int ThinkingSeconds(this Battle b)
        {
            int most = 0;
            foreach (FoeReply a in Slots(b)) most = Math.Max(most, a.Seconds);
            return b.FriendsThinking() ? AllyTurns.Seconds(b, most) : most;
        }





        public static BattleAction? FoesAnswer(this Battle b, bool giveUp, float waited = 0f)
        {
            FoeReply.TellLate();
            if (!b.FoesThinking()) return null;
            List<FoeReply> slots = Slots(b);
            if (b.FriendsThinking()) return AllyTurns.Answer(b, slots, giveUp, waited);
            if (!giveUp) foreach (FoeReply a in slots) if (!a.Answered) return null;
            var orders = new List<FoeOrder>();
            foreach (FoeReply a in slots)
            {
                object back;
                if (a.Take(out back)) orders.AddRange(Commanders.Read(b, a.By, a.Ids, back));
                else Commanders.Say(b, a.What + "：没等到回复，照长夜的打", "（第 " + b.Round + " 回合）");
            }
            b.Running.Waits = null;
            return BattleAction.FoesDecide(FoeOrder.Write(orders));
        }


        public static void StopWaiting(this Battle b)
        {
            foreach (FoeReply a in Slots(b)) a.Close();
            b.Running.Waits = null;
        }

        private static readonly List<FoeReply> None = new List<FoeReply>();
        private static List<FoeReply> Slots(Battle b) { return b.Running.Waits ?? None; }


        internal static void FoesDecide(this Battle b, string orders)
        {
            if (b.FriendsThinking()) { AllyTurns.Resume(b, orders); return; }
            b.States.Get<CommandState>().Go();
            foreach (FoeOrder o in FoeOrder.Parse(orders))
            {
                Unit u = b.Find(o.Who);
                if (u != null && !u.IsAlly && !u.Down) OrderState.Give(b, u, o);
            }
            b.Moments.RoundStart.RunAfter(new BattleCtx(b), Commanders.StepId);
        }
    }


    internal sealed class FoeReply
    {

        private const int Usual = 8, Least = 1, Most = 10;


        internal readonly Commander By;
        internal readonly HashSet<int> Ids;
        internal readonly string What, Source;
        internal int Seconds { get; private set; }
        private readonly object _gate = new object();
        private bool _open = true, _asked, _answered, _closed;
        private object _back;

        internal FoeReply(Commander by, HashSet<int> ids) : this(by.What, by.Source) { By = by; Ids = ids; }
        internal FoeReply(string what, string source) { What = what; Source = source; }


        internal bool Wants { get { return _asked; } }
        internal bool Answered { get { lock (_gate) return _answered; } }


        internal Action<object> Later(int seconds)
        {
            if (!_open) { Late("later 只能在函数里当场叫，这一次不算"); return x => { }; }
            _asked = true;
            Seconds = seconds <= 0 ? Usual : Math.Min(Most, Math.Max(Least, seconds));
            return Answer;
        }


        internal void Shut() { _open = false; }

        private void Answer(object orders)
        {
            object copy = Copy(orders, 0);
            bool late;
            lock (_gate)
            {
                late = _closed || _answered;
                if (!late) { _back = copy; _answered = true; }
            }
            if (late) Late("回晚了，或者回了第二次，不算");
        }


        internal bool Take(out object back)
        {
            lock (_gate) { _closed = true; back = _back; return _answered; }
        }

        internal void Close() { lock (_gate) _closed = true; }


        private static readonly List<string[]> Told = new List<string[]>();
        private void Late(string why) { lock (Told) if (Told.Count < 20) Told.Add(new[] { What, why }); }


        internal static void TellLate()
        {
            string[][] all;
            lock (Told) { if (Told.Count == 0) return; all = Told.ToArray(); Told.Clear(); }
            foreach (string[] t in all) ModRegistry.Say(t[0], t[1]);
        }


        internal static object Copy(object v, int depth)
        {
            if (v == null || v is string || depth > 5) return v is string ? v : null;
            var d = v as Row;
            if (d != null)
            {
                var r = new Row();
                foreach (KeyValuePair<string, object> kv in d) r[kv.Key] = Copy(kv.Value, depth + 1);
                return r;
            }
            var many = v as IEnumerable;
            if (many == null) return v;
            var l = new List<object>();
            foreach (object x in many) l.Add(Copy(x, depth + 1));
            return l;
        }
    }
}
