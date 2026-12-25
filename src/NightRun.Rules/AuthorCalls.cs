using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class NightRunStop : Exception
    {
        public NightRunStop() : base("动作调得太多，停下") { }
    }





    internal abstract class AuthorCalls
    {
        private static readonly Dictionary<string, object> NoArgs = new Dictionary<string, object>();

        [ThreadStatic] private static int _inside;
        internal static bool Inside { get { return _inside > 0; } }

        [ThreadStatic] private static int _total;

        private const int MostTotal = 1000;
        internal static void Enter() { if (_inside++ == 0) _total = 0; }
        internal static void Leave() { _inside--; }

        protected readonly Battle B;
        private int _left;
        private bool _over;
        private Exception _broke;


        internal bool Stopped { get; private set; }

        protected AuthorCalls(Battle b, int most) { B = b; _left = most; }

        protected abstract void Say(string why);

        protected abstract string What { get; }


        protected Exception Guard(Action fn)
        {
            Exception thrown = null;
            Enter();
            try { fn(); }
            catch (Exception e) { thrown = e; }
            finally { _over = true; Leave(); }
            if (_broke != null) throw new InvalidOperationException(What + "时出错：" + _broke.Message, _broke);
            return thrown;
        }

        protected Func<Dictionary<string, object>, Dictionary<string, object>> Act(Func<Dictionary<string, object>, Dictionary<string, object>> f)
        {
            return a =>
            {
                if (_over) { Say("函数返回以后又用它的 ctx，不做"); return new Dictionary<string, object>(); }
                if (Stopped || --_left < 0 || _inside > 1 && ++_total > MostTotal) { Stopped = true; throw new NightRunStop(); }
                try { return f(a ?? NoArgs); }
                catch (Exception e) { _broke = _broke ?? e; throw; }
            };
        }



        protected abstract bool Chance(int permille);
        protected abstract void Sound(Pos at, int noise);

        protected virtual Dictionary<string, object> Roll(Dictionary<string, object> a) { return One("yes", Chance(Clamp(Num(a, "chance", 0), 0, 1000))); }

        protected Dictionary<string, object> SoundAct(Dictionary<string, object> a)
        {
            Pos c;
            int noise = Clamp(Num(a, "noise", 0), 0, 1000);
            bool ok = Spot(a, out c) && noise > 0;
            if (ok) Sound(c, noise);
            return One("ok", ok);
        }

        protected virtual Dictionary<string, object> LookAct(Dictionary<string, object> a)
        {
            var units = new Dictionary<string, object>[B.Units.Count];
            for (int i = 0; i < units.Length; i++)
            {
                Unit u = B.Units[i];
                units[i] = new Dictionary<string, object>(9)
                {
                    { "id", u.Id }, { "ours", u.IsAlly }, { "hero", u.Id == Battle.HeroId }, { "controlled", u == B.Player }, { "x", u.Pos.X }, { "y", u.Pos.Y }, { "down", u.Down }, { "hp", u.Hp }, { "armor", FireKey.ArmorOf(u) }, { "aiming", FireKey.AimOf(u) },
                };
            }
            return One("units", units);
        }




        internal virtual Unit Person(object v)
        {
            var d = v as Dictionary<string, object>;
            if (d != null && !d.TryGetValue("id", out v)) return null;
            int? n = ModRegistry.Whole(v);
            return n != null ? B.Find(n.Value) : null;
        }


        protected bool Spot(object v, out Pos c)
        {
            c = default(Pos);
            var d = v as Dictionary<string, object>;
            object v1, v2;
            if (d == null || !d.TryGetValue("x", out v1) || !d.TryGetValue("y", out v2)) return false;
            int? x = ModRegistry.Whole(v1), y = ModRegistry.Whole(v2);
            if (x == null || y == null) return false;
            c = new Pos(x.Value, y.Value);
            return B.Grid.InBounds(c);
        }

        protected static int Num(Dictionary<string, object> a, string key, int none) { object v; return a.TryGetValue(key, out v) ? ModRegistry.Whole(v) ?? none : none; }
        protected static int Clamp(int n, int lo, int hi) { return Math.Max(lo, Math.Min(hi, n)); }
        protected static Dictionary<string, object> One(string key, object v) { return new Dictionary<string, object>(1) { { key, v } }; }
        internal static Dictionary<string, object> Cell(Pos p) { return new Dictionary<string, object>(2) { { "x", p.X }, { "y", p.Y } }; }
    }
}
