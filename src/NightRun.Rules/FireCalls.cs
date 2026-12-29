using System;
using System.Collections.Generic;
using System.Text;

namespace NightRun.Rules
{

    internal enum FireStatus { Stun, Bleed }


    internal sealed class FireResult
    {
        internal const string Fired = "fired", Held = "held", Dud = "dud", Jammed = "jammed", Empty = "empty", Unreachable = "unreachable", Done = "done";
        internal string How = Fired;

        internal int At = -1, Damage;
        internal bool Hit, Down;

        internal readonly List<FireResult> Who = new List<FireResult>();
    }





    internal abstract class FireCalls : AuthorCalls
    {

        private static readonly string[] StatusNames = { "stun", "bleed" };

        protected readonly AttackSpec Spec;
        protected readonly Unit By;

        protected readonly Pull First;

        internal readonly FireModeDef Def;
        protected readonly HeldItem Held;
        private readonly List<FireResult> _results = new List<FireResult>();

        private bool _fresh = true;


        protected bool Read { get; private set; }
        protected bool Rolled { get; private set; }

        protected abstract bool Live { get; }

        protected abstract bool Any { get; }

        protected FireCalls(Battle b, AttackSpec s, Pull first) : base(b, 100 + 8 * Math.Max(0, first.Held.Capacity))
        {
            Spec = s; By = s.By; First = first; Held = first.Held;
            Def = first.Hand < 0 ? FireModes.OwnOf(first.Mode) : b.ModeDef(first.Mode);
        }

        protected override void Say(string why) { FireModes.Say(Def.Id, why); }
        protected override string What { get { return "开火"; } }




        internal bool Threw { get; private set; }


        internal void Run(Dictionary<string, object> ctx)
        {
            Exception thrown = Guard(() => Def.Fire(ctx));
            Threw = thrown != null;
            if (Stopped) FireModes.Say(Def.Id, "动作调得太多，停火");
            if (Stopped ? Live : thrown != null) B.Guns.Failed(Def, "射击模式 " + Def.Id, Stopped ? new NightRunStop() : thrown);
        }


        internal Dictionary<string, object> Situation()
        {
            WeaponSpec w = Held.Weapon;
            var aim = new Dictionary<string, object>(4) { { "x", First.Aim.X }, { "y", First.Aim.Y } };
            if (First.Target != null) aim["id"] = First.Target.Id;
            if (First.Line != null) aim["line"] = new Dictionary<string, object>(2) { { "from", Cell(First.Line.Cells[0]) }, { "to", Cell(First.Line.Cells[First.Line.Cells.Count - 1]) } };
            return new Dictionary<string, object>(16)
            {
                { "shooter", new Dictionary<string, object>(4) { { "id", By.Id }, { "ours", By.IsAlly }, { "x", By.Pos.X }, { "y", By.Pos.Y } } },
                { "gun", new Dictionary<string, object>(6) { { "id", w.Id ?? "" }, { "hand", First.Hand }, { "mode", Def.Id }, { "loaded", Held.Loaded }, { "rounds", PerShot }, { "shape", ShapeName(RowOfGun.Shape) } } },
                { "shots", First.Shots },
                { "aim", aim },
            };
        }


        internal ulong Key(Dictionary<string, object> situation)
        {
            ulong k = FireKey.Of(FireKey.Fire, Def.Source, Def.Id, situation, B, Held.Capacity, Held.Weapon.UnderLoaded);
            if (Held.Weapon.No == 0) return k;
            ActMemo.Mix(ref k, Held.Weapon.No);
            StateBag on = GunStatesState.Of(B.Hero.States, Held.Weapon.No);
            if (on != null) ActMemo.Bag(ref k, on);
            return k;
        }


        internal Dictionary<string, object> WithActions(Dictionary<string, object> ctx)
        {
            ((Dictionary<string, object>)ctx["shooter"])["hero"] = By.Id == Battle.HeroId;
            if (Held.Weapon.No != 0) ModFacts.Mark((Dictionary<string, object>)ctx["gun"], B.Guns.Mods, Def.Source, B.Hero.States, Held.Weapon.No);
            ctx["roll"] = Change(Roll);
            ctx["pull"] = Change(PullAct);
            ctx["shoot"] = Change(ShootAct);
            ctx["result"] = Act(ResultAct);
            ctx["fire_whole"] = Change(WholeAct);
            ctx["fire_line"] = Change(LineAct);
            ctx["look"] = Act(LookAct);
            ctx["status"] = Change(StatusAct);
            ctx["sound"] = Change(SoundAct);
            ctx["sweep_targets"] = Act(SweepAct);
            ctx["preview"] = !Live || B.IsCopy;
            ctx["can_fire_once"] = Act(a => new Dictionary<string, object>(1) { { "yes", Ready(Per(a)) } });
            return ctx;
        }




        protected abstract int Loaded { get; }

        protected abstract bool Ready(int per);

        protected abstract bool Finished { get; }

        protected abstract int Open { get; }
        protected abstract void Close();

        protected abstract int Pull(int n, int per, bool jam, Unit[] plan, out bool runaway);
        protected abstract FireResult Shoot(Unit t, int hitAdd, int dmgPct);

        protected abstract FireResult Whole(Pull q);
        protected abstract FireResult Line(Pull q);
        protected abstract bool Status(Unit t, FireStatus what, int turns);

        protected virtual bool Landed(FireResult r, Unit t) { return r.Who.Exists(o => o.At == t.Id && o.Hit); }

        protected abstract bool Hang(Unit t, ModStateDef what, Dictionary<string, object> vars);

        protected virtual void AskedField() { }


        internal void Finish() { Close(); }



        protected override Dictionary<string, object> Roll(Dictionary<string, object> a)
        {
            Dictionary<string, object> r = base.Roll(a);
            Rolled = true;
            return r;
        }

        private Dictionary<string, object> PullAct(Dictionary<string, object> a)
        {
            bool runaway;
            object v;
            int[] ids = a.TryGetValue("plan", out v) ? v as int[] : null;
            Unit[] plan = null;
            if (ids != null && ids.Length > 0)
            {
                plan = new Unit[ids.Length];
                for (int i = 0; i < ids.Length; i++) plan[i] = Person(ids[i]) ?? First.Target;
            }
            int can = PullNow(Num(a, "n", 1), Per(a), !a.TryGetValue("jam", out v) || !(v is bool) || (bool)v, plan, out runaway);
            return new Dictionary<string, object>(2) { { "can", can }, { "runaway", runaway } };
        }

        private bool Can(int per)
        {
            bool ok = _fresh && Loaded >= per || Ready(per);
            _fresh = false;
            return ok;
        }


        private int PullNow(int n, int per, bool jam, Unit[] plan, out bool runaway)
        {
            runaway = false;
            Close();
            if (First.Rule.Shape != AttackShape.Bullets || First.Target == null || Finished || !Can(per)) return 0;
            n = Math.Min(n, Loaded / per);
            return n < 1 ? 0 : Pull(n, per, jam, plan, out runaway);
        }

        private Dictionary<string, object> ShootAct(Dictionary<string, object> a)
        {
            object v;
            a.TryGetValue("target", out v);
            return Note(ShootNow(Person(v), Clamp(Num(a, "hit_add", 0), -1000, 1000), Clamp(Num(a, "dmg_pct", 100), 0, GunFields.MaxPct)));
        }

        private FireResult ShootNow(Unit t, int hitAdd, int dmgPct)
        {
            if (Open <= 0) return new FireResult { How = FireResult.Done };
            if (!CanHit(t)) return new FireResult { How = FireResult.Unreachable };
            return Shoot(t, hitAdd, dmgPct);
        }

        private Dictionary<string, object> ResultAct(Dictionary<string, object> a)
        {
            Read = true;
            int i = Num(a, "shot", -1);
            if (i < 0 || i >= _results.Count) return new Dictionary<string, object>(1) { { "fired", FireResult.Unreachable } };
            FireResult r = _results[i];
            Dictionary<string, object> d = Told(r);
            var who = new Dictionary<string, object>[r.Who.Count];
            for (int k = 0; k < who.Length; k++) who[k] = Told(r.Who[k]);
            d["who"] = who;
            return d;
        }

        private static Dictionary<string, object> Told(FireResult r)
        {
            return new Dictionary<string, object>(6) { { "fired", r.How }, { "at", r.At }, { "hit", r.Hit }, { "damage", r.Damage }, { "down", r.Down } };
        }

        private Dictionary<string, object> Note(FireResult r)
        {
            _results.Add(r);
            return new Dictionary<string, object>(1) { { "shot", _results.Count - 1 } };
        }

        private Dictionary<string, object> WholeAct(Dictionary<string, object> a)
        {
            object v;
            a.TryGetValue("target", out v);
            return Note(WholeNow(v));
        }

        private FireResult WholeNow(object target)
        {
            Close();
            Unit t = Person(target);
            Pos c;
            if (t != null) c = t.Pos;
            else if (!Spot(target, out c)) return new FireResult { How = FireResult.Unreachable };
            if (Finished) return new FireResult { How = FireResult.Done };
            AttackRule row = RowOfGun;
            if (row.Shape == AttackShape.Bullets)
            {
                if (!CanHit(t)) return new FireResult { How = FireResult.Unreachable };
                var all = new FireResult { At = t.Id };
                bool runaway;
                int can = PullNow(First.Shots, PerShot, true, null, out runaway);
                if (can == 0 && !runaway) all.How = Held.Jammed ? FireResult.Jammed : FireResult.Empty;
                for (int i = 0; i < can; i++)
                {
                    FireResult r = Shoot(t, 0, 100);
                    all.Hit |= r.Hit; all.Down |= r.Down; all.Damage += r.Damage;
                    all.Who.AddRange(r.Who);
                }
                Close();
                return all;
            }
            if (!Can(1)) return new FireResult { How = Held.Jammed ? FireResult.Jammed : FireResult.Empty };
            bool same = t == First.Target && c == First.Aim && First.Line == null;
            if (!same && !Reaches(row, t, c)) return new FireResult { How = FireResult.Unreachable };
            return Whole(same && !Any ? null : AttackSpecs.Again(B, By, First, t, c));
        }

        private bool Reaches(AttackRule row, Unit t, Pos c)
        {
            AskedField();
            Pos origin;
            string why;
            if (t != null && (t.IsAlly || t == By || B.BipodBlocks(By, t))) return false;
            if (row.Shape == AttackShape.Shell || row.Shape == AttackShape.UnderShell) { if (!B.GrenadeReach(By.Pos, c, Battle.GrenadeKindOf(Held), out why)) return false; }
            return B.CanAimAt(By, c, out origin);
        }

        private Dictionary<string, object> LineAct(Dictionary<string, object> a)
        {
            object from, to;
            a.TryGetValue("from", out from);
            a.TryGetValue("to", out to);
            return Note(LineNow(from, to));
        }

        private FireResult LineNow(object from, object to)
        {
            Close();
            Pos p, q;
            if (!Def.Ground || !Spot(from, out p) || !Spot(to, out q)) return new FireResult { How = FireResult.Unreachable };
            if (Finished) return new FireResult { How = FireResult.Done };
            if (!Can(PerShot)) return new FireResult { How = Held.Jammed ? FireResult.Jammed : FireResult.Empty };
            BandPlan asked = First.Line;
            if (!Any && asked != null && ((asked.Cells[0] == p && asked.Cells[asked.Cells.Count - 1] == q) || (asked.Cells[0] == q && asked.Cells[asked.Cells.Count - 1] == p))) return Line(First);

            if (Math.Max(Math.Abs(p.X - q.X), Math.Abs(p.Y - q.Y)) >= MgBand.Shots(B.Cfg, Held.Weapon, Loaded / PerShot)) return new FireResult { How = FireResult.Unreachable };
            AskedField();
            BandPlan plan = MgBand.Plan(B, By, First.Hand, p, q);
            return plan.Why != null ? new FireResult { How = FireResult.Unreachable } : Line(AttackSpecs.BandPull(B, Spec, First, plan));
        }

        protected override Dictionary<string, object> LookAct(Dictionary<string, object> a)
        {
            if (_results.Count > 0) Read = true;
            return base.LookAct(a);
        }

        private Dictionary<string, object> StatusAct(Dictionary<string, object> a)
        {
            object v;
            a.TryGetValue("target", out v);
            Unit t = Person(v);
            string what = a.TryGetValue("what", out v) ? v as string : null;
            bool struck = t != null && _results.Exists(r => Landed(r, t));
            int which = Array.IndexOf(StatusNames, what);
            ModStateDef own = which >= 0 ? null : Def.StateOf(B.Guns.Mods, what);
            bool known = which >= 0 || (own != null && own.On == StateOn.Unit);
            if (!known) Say("status 不认识 " + (what ?? "null") + "，只有 stun、bleed 和自己登过的人身状态");
            bool can = known && struck && !t.Down && !t.IsAlly;
            if (!can || own == null) return One("ok", can && Status(t, (FireStatus)which, Clamp(Num(a, "turns", 1), 1, 99)));
            a.TryGetValue("vars", out v);
            return One("ok", Hang(t, own, v as Dictionary<string, object>));
        }

        private Dictionary<string, object> SweepAct(Dictionary<string, object> a)
        {
            if (_results.Count > 0) Read = true;
            object v;
            a.TryGetValue("target", out v);
            Unit t = Person(v);
            if (t == null) return new Dictionary<string, object>(1) { { "targets", new int[0] } };
            AskedField();
            Unit[] who = B.SweepOrder(By, First.Origin, t, Clamp(Num(a, "n", 1), 1, Math.Max(1, Math.Max(Held.Capacity, First.Shots))));
            var ids = new int[who.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = who[i].Id;
            return new Dictionary<string, object>(1) { { "targets", ids } };
        }




        protected int PerShot { get { return Def.RoundsOn(Held.Weapon); } }


        protected bool UnderBarrel { get { return RowOfGun.Shape == AttackShape.UnderShell; } }


        private AttackRule RowOfGun { get { return First.Line == null ? First.Rule : AttackRules.ForGun(Held.Weapon, GunUse.Plain); } }


        internal override Unit Person(object v)
        {
            Unit u = base.Person(v);
            var d = v as Dictionary<string, object>;
            if (d != null) d.TryGetValue("id", out v);
            return First.Target != null && v is int && First.Target.Id == (int)v ? First.Target : u;
        }


        private bool CanHit(Unit t)
        {
            if (t == null) return false;
            if (t == First.Target) return true;
            AskedField();
            return !t.IsAlly && t != By && t.Pos != First.Origin && B.CanSee(First.Origin, t.Pos) && !B.BipodBlocks(By, t);
        }

        private int Per(Dictionary<string, object> a) { int n = Num(a, "rounds", 0); return n <= 0 ? PerShot : Math.Min(n, GunFields.MaxShots); }

        private static string ShapeName(AttackShape s)
        {
            switch (s)
            {
                case AttackShape.Pellets: return "pellets";
                case AttackShape.Shell: return "shell";
                case AttackShape.UnderShell: return "under";
                case AttackShape.Barrels: return "barrels";
                default: return "bullets";
            }
        }
    }





    internal struct FireKey
    {
        private ulong _h;

        internal const string Fire = "fire";


        internal static ulong Of(string moment, string source, string id, Dictionary<string, object> situation, Battle b, int capacity, int under)
        {
            var k = new FireKey { _h = 14695981039346656037UL };
            k.Text(moment); k.Text(source); k.Text(id);
            k.Value(situation);
            k.Int(capacity); k.Int(under);
            k.Field(b);
            return k._h;
        }


        internal static ulong Of(string source, string id, Dictionary<string, object> situation)
        {
            var k = new FireKey { _h = 14695981039346656037UL };
            k.Text(source); k.Text(id); k.Value(situation);
            return k._h;
        }


        internal static int AimOf(Unit u) { return u.IsAlly ? (u.Aimed ? u.AimOnId : 0) : u.Intent.TargetId; }


        internal static int ArmorOf(Unit u) { return u.Kit != null ? u.Kit.Dur : 0; }

        private void Field(Battle b)
        {
            foreach (Unit u in b.Units)
            {
                Int(u.Id); Int(u.Pos.X); Int(u.Pos.Y); Byte(u.Down ? 't' : 'f'); Int(u.Hp); Int(ArmorOf(u)); Int(AimOf(u));
            }
        }

        private void Byte(int c) { unchecked { _h = (_h ^ (byte)c) * 1099511628211UL; } }

        private void Digits(int n)
        {
            if (n < 0) Byte('-');
            uint v = n < 0 ? (uint)-(long)n : (uint)n, p = 1;
            while (v / p >= 10) p *= 10;
            for (; p > 0; p /= 10) Byte('0' + (int)(v / p % 10));
        }

        private void Int(int n) { Byte('i'); Digits(n); Byte(';'); }

        private void Text(string s)
        {
            byte[] raw = Encoding.UTF8.GetBytes(s);
            Byte('s'); Digits(raw.Length); Byte(':');
            foreach (byte c in raw) Byte(c);
        }

        private void Value(object v)
        {
            if (v == null) { Byte('n'); Byte(';'); return; }
            if (v is int) { Int((int)v); return; }
            if (v is bool) { Byte((bool)v ? 't' : 'f'); Byte(';'); return; }
            var s = v as string;
            if (s != null) { Text(s); return; }
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                var keys = new string[d.Count];
                d.Keys.CopyTo(keys, 0);
                Array.Sort(keys, StringComparer.Ordinal);
                Byte('d'); Digits(keys.Length); Byte('{');
                foreach (string k in keys) { Text(k); Value(d[k]); }
                Byte('}');
                return;
            }
            var a = v as Array;
            if (a == null) throw new ArgumentException("局面里不该有 " + v.GetType().Name);
            Byte('a'); Digits(a.Length); Byte('[');
            foreach (object o in a) Value(o);
            Byte(']');
        }
    }
}
