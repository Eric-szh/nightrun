using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    internal enum CopyKind
    {

        Real,

        Frame,

        Copy
    }


    [Flags]
    internal enum HeldPart
    {
        None = 0,

        Hurt = 1,

        Aim = 2,

        Mask = 4,

        Body = 8,

        Stun = 16,

        Hands = 32,

        Place = 64,

        Plan = 128,

        Whole = 256,

        Dying = 512,

        Intent = 1024,

        Down = Body | Dying
    }













    public sealed class ShownTape
    {
        private sealed class Held
        {
            internal int Id;
            internal HeldPart Parts;

            internal Unit Was;
            internal int Mask;
        }

        private readonly List<Battle> _frames = new List<Battle>();
        private readonly List<Held> _held = new List<Held>();
        private readonly List<KeyValuePair<HeldItem, int>> _pegs = new List<KeyValuePair<HeldItem, int>>();
        private readonly List<KeyValuePair<HeldItem, FireMode>> _modes = new List<KeyValuePair<HeldItem, FireMode>>();


        private readonly Dictionary<Battle, List<KeyValuePair<string, string>>> _texts = new Dictionary<Battle, List<KeyValuePair<string, string>>>();
        private readonly Dictionary<int, ShownDiff> _changed = new Dictionary<int, ShownDiff>();


        public Battle Start { get; private set; }

        public int First { get; private set; }

        public int Count { get { return _frames.Count; } }

        public readonly List<string> Left = new List<string>();

        public string Failed { get; private set; }

        public static bool Strict;
        private bool _closed;

        public Action<Battle, Battle> Taken;


        public Battle At(int ev)
        {
            int i = ev - First;
            if (i < 0 || _frames.Count == 0) return Start;
            return _frames[Math.Min(i, _frames.Count - 1)];
        }


        public ShownDiff Changed(int ev)
        {
            ShownDiff d;
            if (_changed.TryGetValue(ev, out d)) return d;
            Battle was = At(ev - 1), now = At(ev);
            return _changed[ev] = ShownDiff.Between(was, TextOf(was), now, TextOf(now));
        }

        private List<KeyValuePair<string, string>> TextOf(Battle frame)
        {
            List<KeyValuePair<string, string>> t;
            if (!_texts.TryGetValue(frame, out t)) _texts[frame] = t = frame.RecordSections();
            return t;
        }

        private void Forget()
        {
            if (_texts.Count > 0) _texts.Clear();
            if (_changed.Count > 0) _changed.Clear();
        }


        public void Begin(Battle b)
        {
            Clear();
            Failed = null;
            First = b.Events.Count;
            Start = Shoot(b);
        }


        public void Close(Battle b)
        {
            Left.Clear();
            foreach (Held h in _held) Left.Add(h.Id + " 号的 " + h.Parts);
            foreach (KeyValuePair<HeldItem, int> p in _pegs) Left.Add("弹数 " + (p.Key.Weapon != null ? p.Key.Weapon.Id : "?"));
            foreach (KeyValuePair<HeldItem, FireMode> p in _modes) Left.Add("射击模式 " + p.Key.Weapon.Id);
            _held.Clear();
            _pegs.Clear();
            _modes.Clear();
            _closed = false;
            Retake(b);
            _closed = true;
        }


        public void Clear()
        {
            Forget();
            _frames.Clear();
            _held.Clear();
            _pegs.Clear();
            _modes.Clear();
            Start = null;
            First = 0;
            _closed = false;
        }




        internal void OnEmit(Battle b)
        {
            if (Start == null || _closed) return;
            Forget();
            Battle f = Shoot(b);
            if (f != null) _frames.Add(f);
        }


        internal void Retake(Battle b)
        {
            if (_frames.Count == 0 || _closed) return;
            Forget();
            Battle f = Shoot(b);
            if (f != null) _frames[_frames.Count - 1] = f;
        }


        private Battle Shoot(Battle b)
        {
            try { return Frame(b); }
            catch (Exception e) { Drop(Start == null ? "照开头那张" : "照相", b, e); return null; }
        }


        private void Drop(string step, Battle b, Exception e)
        {
            if (Strict) throw new InvalidOperationException("照相抛错", e);
            Clear();
            Failed = step + "，第 " + b.Events.Count + " 件事" + (b.Events.Count > 0 ? "（" + b.Events[b.Events.Count - 1].Type + "）" : "") + "：" + e;
        }


        internal void Hold(Battle b, Unit u, HeldPart parts)
        {
            if (Start == null) return;
            foreach (Held h in _held) if (h.Id == u.Id) parts &= ~h.Parts;
            if (parts == HeldPart.None) return;
            Unit was = null;
            if (parts != HeldPart.Whole)
            {
                try
                {
                    was = u.Clone();
                    was.OwnWeapons();
                }
                catch (Exception e) { Drop("按住 " + u.Id + " 号的 " + parts, b, e); return; }
            }
            _held.Add(new Held { Id = u.Id, Parts = parts, Was = was, Mask = b.MaskDur });
        }


        internal void Release(Unit u, HeldPart parts)
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                if (_held[i].Id != u.Id) continue;
                _held[i].Parts &= ~parts;
                if (_held[i].Parts == HeldPart.None) _held.RemoveAt(i);
            }
        }


        internal void Peg(HeldItem gun, int loaded)
        {
            if (Start == null) return;
            Unpeg(gun);
            _pegs.Add(new KeyValuePair<HeldItem, int>(gun, loaded));
        }

        internal void Unpeg(HeldItem gun)
        {
            for (int i = _pegs.Count - 1; i >= 0; i--) if (_pegs[i].Key == gun) _pegs.RemoveAt(i);
        }


        internal void PegMode(HeldItem gun, FireMode mode) { if (Start != null) _modes.Add(new KeyValuePair<HeldItem, FireMode>(gun, mode)); }

        internal void UnpegMode(HeldItem gun) { _modes.RemoveAll(p => p.Key == gun); }



        private Battle Frame(Battle b)
        {
            Battle f = b.Clone(1UL, false);
            f.Kind = CopyKind.Frame;
            f.Guns.Settle();
            foreach (Unit u in b.Units) OneInBothHands(u, f.Find(u.Id));
            foreach (Unit u in b.Units)
            {
                Unit to = f.Find(u.Id);
                HeldItem shown;
                foreach (KeyValuePair<HeldItem, int> p in _pegs) if ((shown = Same(u, to, p.Key)) != null) shown.Loaded = p.Value;
                foreach (KeyValuePair<HeldItem, FireMode> p in _modes) if ((shown = Same(u, to, p.Key)) != null) shown.Weapon.Mode = p.Value;
            }
            foreach (Held h in _held) PutBack(f, h);
            if (Taken != null && _held.Count + _pegs.Count + _modes.Count == 0) Taken(b, f);
            return f;
        }


        private static void OneInBothHands(Unit u, Unit shown)
        {
            if (u.Hands == null || u.Hands.Length < 2 || u.Hands[0] == null || u.Hands[1] == null) return;
            if (u.Hands[0] == u.Hands[1]) shown.Hands[1] = shown.Hands[0];
            else if (u.Hands[0].Weapon != null && u.Hands[0].Weapon == u.Hands[1].Weapon) shown.Hands[1].Weapon = shown.Hands[0].Weapon;
        }


        public static Battle Own(Battle frame)
        {
            Battle f = frame.Clone(1UL, false);
            f.Kind = CopyKind.Frame;
            foreach (Unit u in f.Units) Own(u, frame.Find(u.Id));
            return f;
        }


        internal static void Own(Unit u, Unit from)
        {
            OneInBothHands(from, u);
            if (u.UtilityBlade != null) u.UtilityBlade = u.UtilityBlade.Clone();
        }


        private static HeldItem Same(Unit u, Unit shown, HeldItem it)
        {
            if (shown == null) return null;
            if (u.Gun == it) return shown.Gun;
            if (u.Gun2 == it) return shown.Gun2;
            if (u.Hands != null) for (int i = 0; i < u.Hands.Length; i++) if (u.Hands[i] == it) return shown.Hands[i];
            return null;
        }


        private static void PutBack(Battle f, Held h)
        {
            Unit u = f.Find(h.Id), was = h.Was;
            if (u == null) return;
            if ((h.Parts & HeldPart.Whole) != 0) { f.Units.Remove(u); return; }
            if ((h.Parts & HeldPart.Hurt) != 0) { u.Hp = was.Hp; u.Pain = was.Pain; }
            if ((h.Parts & HeldPart.Aim) != 0) { u.Aimed = was.Aimed; u.AimStacks = was.AimStacks; }
            if ((h.Parts & HeldPart.Mask) != 0) f.MaskDur = h.Mask;
            if ((h.Parts & HeldPart.Body) != 0) { u.Down = was.Down; u.Body = was.Body; }
            if ((h.Parts & HeldPart.Dying) != 0) { u.BleedOutLeft = was.BleedOutLeft; u.Intent = was.Intent; u.States = was.States.Copy(); }
            if ((h.Parts & HeldPart.Stun) != 0) u.StunTurns = was.StunTurns;
            if ((h.Parts & HeldPart.Intent) != 0) u.Intent = was.Intent;
            if ((h.Parts & HeldPart.Hands) != 0)
            {
                u.Hands = new HeldItem[was.Hands.Length];
                for (int i = 0; i < u.Hands.Length; i++) u.Hands[i] = was.Hands[i] == null ? null : was.Hands[i].Owned();
            }
            if ((h.Parts & HeldPart.Place) != 0) { u.Pos = was.Pos; u.Facing = was.Facing; }
            if ((h.Parts & HeldPart.Plan) != 0)
            {
                u.Facing = was.Facing; u.Intent = was.Intent;
                u.Cards = was.Cards == null ? null : was.Cards.Clone();
            }
        }
    }
}
