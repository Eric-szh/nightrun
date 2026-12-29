using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class MomentStep<TCtx>
    {

        public readonly string Id;

        public readonly bool Core;

        public readonly string Source;

        public readonly string Owner;

        public readonly string Name;

        public Action<TCtx> Do { get; private set; }

        public readonly bool FromGame;

        public readonly Func<TCtx, object> Look;

        public MomentStep(string id, Action<TCtx> act, string owner = null, bool core = false, Func<TCtx, object> look = null, string name = null, string source = StatLines.OwnSource)
        {
            Id = id; Do = act; FromGame = act == null; Owner = owner; Core = core; Look = look; Name = name; Source = source;
        }

        internal void Bind(Action<TCtx> act)
        {
            if (!FromGame) throw new InvalidOperationException("这一步规则层自己做，不用接：" + Id);
            Do = act;
        }
    }

    public interface IMomentCtx
    {

        bool Stop { get; set; }

        long Key { get; }

        MomentRuns Running { get; }

        void Try(string id, Action act);
    }


    public class MomentRuns
    {
        private readonly List<KeyValuePair<object, long>> _in = new List<KeyValuePair<object, long>>(4);


        internal bool Enter(object moment, long key)
        {
            for (int i = 0; i < _in.Count; i++) if (ReferenceEquals(_in[i].Key, moment) && _in[i].Value == key) return false;
            _in.Add(new KeyValuePair<object, long>(moment, key));
            return true;
        }


        internal bool Inside(object moment) { return _in.Exists(x => ReferenceEquals(x.Key, moment)); }


        internal void Leave() { _in.RemoveAt(_in.Count - 1); }
    }


    public sealed class Moment<TCtx> where TCtx : IMomentCtx
    {
        public readonly string Id;

        public readonly bool GuardOwn;
        public readonly MomentStep<TCtx>[] Steps;

        internal Func<TCtx, MomentStep<TCtx>, bool> Want;

        internal Action<TCtx, MomentStep<TCtx>> Before, After;

        public Moment(string id, bool guardOwn, params MomentStep<TCtx>[] steps)
        {
            Id = id; GuardOwn = guardOwn; Steps = steps;
            for (int i = 0; i < steps.Length; i++)
                for (int k = 0; k < i; k++)
                    if (steps[k].Id == steps[i].Id) throw new InvalidOperationException("时机 " + id + " 里有两步都叫 " + steps[i].Id);
        }


        public MomentStep<TCtx> Find(string id)
        {
            foreach (MomentStep<TCtx> s in Steps) if (s.Id == id) return s;
            return null;
        }

        public void Run(TCtx c) { Run(c, 0); }


        internal void RunAfter(TCtx c, string id) { Run(c, Array.FindIndex(Steps, s => s.Id == id) + 1); }

        private void Run(TCtx c, int from)
        {
            if (!c.Running.Enter(this, c.Key))
            {

#if NR_RELEASE
                return;
#else
                throw new InvalidOperationException("时机套着叫：" + (c.Key == 0 ? Id : Id + "#" + c.Key));
#endif
            }
            try
            {
                c.Stop = false;
                for (int i = from; i < Steps.Length && !c.Stop; i++)
                {
                    MomentStep<TCtx> s = Steps[i];
                    if (s.Do != null && (Want == null || Want(c, s)))
                    {
                        if (Before != null) Before(c, s);
                        if (GuardOwn || s.Source != StatLines.OwnSource) Guarded(s, c);
                        else s.Do(c);
                    }
                    if (After != null) After(c, s);
                }
            }
            finally { c.Running.Leave(); }
        }


        private static void Guarded(MomentStep<TCtx> s, TCtx c) { c.Try(s.Id, () => s.Do(c)); }
    }
}
