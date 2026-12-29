using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public enum Ends
    {

        TurnEnd,

        Acted,

        Round,

        Room,

        Trip
    }





    public abstract class BattleState
    {

        public abstract string Id { get; }
        public abstract Ends Ends { get; }
        public abstract BattleState Copy();

        public abstract void Visit(RecVisitor v);

        public abstract bool Blank { get; }

        internal virtual bool OnEnd(Battle b, Unit u) { return true; }

        internal virtual BattleState Carry() { return Ends == Ends.Trip ? Copy() : null; }
    }


    public abstract class UnitState : BattleState
    {

        internal virtual bool StopsAttack(Battle b, Unit u) { return false; }
    }


    public abstract class RoomState : BattleState { }





    public sealed class StateBag
    {
        private List<BattleState> _list;

        public StateBag() { }
        public StateBag(params BattleState[] states) { foreach (BattleState s in states) Put(s); }

        public int Count { get { return _list == null ? 0 : _list.Count; } }
        public BattleState this[int i] { get { return _list[i]; } }

        public T Get<T>() where T : BattleState
        {
            if (_list == null) return null;
            for (int i = 0; i < _list.Count; i++)
            {
                T s = _list[i] as T;
                if (s != null) return s;
            }
            return null;
        }


        public void Put(BattleState s)
        {
            if (!(s is ModState) && StateDefs.IndexOf(s.Id) < 0) throw new InvalidOperationException("状态没登记：" + s.Id);
            if (_list == null) _list = new List<BattleState>(2);
            int i = 0;
            while (i < _list.Count && Order(_list[i], s) < 0) i++;
            if (i < _list.Count && _list[i].Id == s.Id) _list[i] = s;
            else _list.Insert(i, s);
        }


        public static int Order(BattleState a, BattleState b)
        {
            bool ma = a is ModState, mb = b is ModState;
            return ma != mb ? (ma ? 1 : -1) : ma ? string.CompareOrdinal(a.Id, b.Id) : StateDefs.IndexOf(a.Id) - StateDefs.IndexOf(b.Id);
        }


        internal ModState Find(string id)
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                ModState s = _list[i] as ModState;
                if (s == null) return null;
                if (s.Id == id) return s;
            }
            return null;
        }


        internal bool Drop(string id)
        {
            ModState s = Find(id);
            if (s != null) RemoveAt(_list.IndexOf(s));
            return s != null;
        }


        internal void EndMods(Ends when)
        {
            for (int i = Count - 1; i >= 0 && _list[i] is ModState; i--) if (_list[i].Ends == when) RemoveAt(i);
            GunStatesState guns = Get<GunStatesState>();
            if (guns != null) guns.Sweep(this, when);
        }

        public void Drop<T>() where T : BattleState
        {
            for (int i = Count - 1; i >= 0; i--) if (_list[i] is T) RemoveAt(i);
        }

        public StateBag Copy()
        {
            var b = new StateBag();
            if (_list == null) return b;
            b._list = new List<BattleState>(_list.Count);
            for (int i = 0; i < _list.Count; i++) b._list.Add(_list[i].Copy());
            return b;
        }


        internal StateBag Carry()
        {
            var b = new StateBag();
            for (int i = 0; i < Count; i++)
            {
                BattleState s = _list[i].Carry();
                if (s != null && !s.Blank) b.Put(s);
            }
            return b;
        }


        internal void DropListed()
        {
            for (int i = Count - 1; i >= 0; i--) if (!StateDefs.OldKeys(_list[i])) RemoveAt(i);
        }


        internal void End<T>(Battle b, Unit u) where T : BattleState
        {
            T s = Get<T>();
            if (s != null && (s.OnEnd(b, u) || s.Blank) && _list != null) _list.Remove(s);
            if (Count == 0) _list = null;
        }

        private void RemoveAt(int i)
        {
            _list.RemoveAt(i);
            if (_list.Count == 0) _list = null;
        }
    }
}
