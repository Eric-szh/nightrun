#if !NR_RELEASE
using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum TapeKind
    {
        Hit, Dodge, Jam, Crit, Bleed, Comrade, Pierce, Luck,
        Wire, ShutterPry, Junk, Sick,
        Damage,
        Extra,
        Ap,
    }




    public sealed class TapeNote
    {
        public Battle B;
        public TapeKind Kind;

        public int Attack, Pull, Depth;

        public int Shot = -1;

        public string Rule;

        public int ById = -1, OnId = -1;

        public Pos OnAt;

        public int Chance, Of;
        public bool Won;

        public int ToHp, Pain, Stun;

        public int Cut;
        public bool Crit;

        public BodyPart On;

        public bool Front;

        public int Ap, Stamina, FreeSteps;
        public ApWhy Why;

        public ulong Calm;
    }





    public static class DevTape
    {
        private struct Frame { public Battle B; public int ById, Attack, Pull, Shot; public string Rule; public bool Crit; public BodyPart On; }

        [ThreadStatic] private static List<TapeNote> _notes;
        [ThreadStatic] private static List<Frame> _in;
        [ThreadStatic] private static int _attacks;


        [ThreadStatic] public static string Refused;


        [ThreadStatic] public static int RolledInRehearsal;

        internal static void Rehearsed(Battle sim, ulong dice) { if (sim.RngSig() != dice) RolledInRehearsal++; }

        public static bool On { get { return _notes != null; } }


        public static ulong CalmPrint(Battle b)
        {
            if (b == null) return 0;
            ulong h = 14695981039346656037UL;
            foreach (Unit u in b.Units)
            {
                if (u.IsAlly || u.Mood == Mood.Hostile) continue;
                h = (h ^ (ulong)(uint)u.Id) * 1099511628211UL;
                h = (h ^ (ulong)(int)u.Mood) * 1099511628211UL;
            }
            return h;
        }

        public static void Begin() { _notes = new List<TapeNote>(); _in = new List<Frame>(); _attacks = 0; Refused = null; }

        public static void End() { _notes = null; _in = null; }


        public static List<TapeNote> Of(Battle b)
        {
            var r = new List<TapeNote>();
            if (_notes != null) foreach (TapeNote n in _notes) if (b == null || n.B == null || ReferenceEquals(n.B, b)) r.Add(n);
            return r;
        }

        internal static void Enter(Battle b, Unit by, AttackRule r) { if (On) _in.Add(new Frame { B = b, ById = by != null ? by.Id : -1, Attack = ++_attacks, Pull = 1, Shot = -1, Rule = r.Name }); }

        internal static void NextPull(AttackRule r) { if (On && _in.Count > 0) { Frame f = _in[_in.Count - 1]; f.Pull++; f.Shot = -1; f.Rule = r.Name; _in[_in.Count - 1] = f; } }

        internal static void Leave() { if (On && _in.Count > 0) _in.RemoveAt(_in.Count - 1); }


        internal static void Now(AttackRule r, int shot = -1, BodyPart on = BodyPart.None)
        {
            if (!On || _in.Count == 0) return;
            Frame f = _in[_in.Count - 1];
            f.Rule = r.Name; f.On = on;
            if (shot >= 0) f.Shot = shot;
            _in[_in.Count - 1] = f;
        }


        internal static bool Did(bool ok, string why) { Refused = ok ? null : why; return ok; }

        internal static bool Wire(Battle b, Unit by, bool won) { return Roll(b, TapeKind.Wire, b.Cfg.LockWireChance, 100, won, null, by); }


        internal static bool Roll(Battle b, TapeKind k, int chance, int of, bool won, Unit on = null, Unit by = null)
        {
            if (!On) return won;
            TapeNote n = New(b, k, on);
            if (by != null) n.ById = by.Id;
            n.Chance = chance; n.Of = of; n.Won = won;
            if (k == TapeKind.Crit && n.Depth > 0) { Frame f = _in[_in.Count - 1]; f.Crit = won; _in[_in.Count - 1] = f; }
            if (k == TapeKind.Luck && won && n.Depth > 0) { Frame f = _in[_in.Count - 1]; f.Crit = false; _in[_in.Count - 1] = f; }
            return won;
        }

        internal static void Extra(Battle b, Unit t, int pain, int stun)
        {
            if (!On || pain == 0 && stun == 0) return;
            TapeNote n = New(b, TapeKind.Extra, t);
            n.Pain = pain; n.Stun = stun;
        }

        internal static void Damage(Battle b, Unit t, int toHp, int cut, int pain, int stun)
        {
            if (!On) return;
            TapeNote n = New(b, TapeKind.Damage, t);
            n.ToHp = toHp; n.Cut = cut; n.Pain = pain; n.Stun = stun;
            if (n.Depth == 0) return;
            Unit by = b.Find(n.ById);
            n.Front = by != null && Battle.InFront(t, by.Pos);
            Frame f = _in[_in.Count - 1];
            n.Crit = f.Crit; n.On = f.On;
            f.Crit = false;
            _in[_in.Count - 1] = f;
        }

        internal static void Adjusted(Battle b, Unit u, int ap, int stamina, int freeSteps, ApWhy why)
        {
            if (!On || ap == 0 && stamina == 0 && freeSteps == 0) return;
            TapeNote n = New(b, TapeKind.Ap, u);
            n.Ap = ap; n.Stamina = stamina; n.FreeSteps = freeSteps; n.Why = why;
        }

        private static TapeNote New(Battle b, TapeKind k, Unit on)
        {
            var n = new TapeNote { B = b, Kind = k, OnId = on != null ? on.Id : -1, OnAt = on != null ? on.Pos : default(Pos), Calm = CalmPrint(b) };
            if (_in.Count > 0)
            {
                Frame f = _in[_in.Count - 1];
                n.ById = f.ById; n.Attack = f.Attack; n.Pull = f.Pull; n.Depth = _in.Count; n.Shot = f.Shot; n.Rule = f.Rule;
            }
            _notes.Add(n);
            return n;
        }
    }
}
#else
namespace NightRun.Rules
{

    internal static class DevTape
    {
        internal static bool Did(bool ok, string why) { return ok; }

        internal static void Rehearsed(Battle sim, ulong dice) { }

        internal static bool Wire(Battle b, Unit by, bool won) { return won; }
    }
}
#endif
