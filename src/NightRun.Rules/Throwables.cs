using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public sealed class ThrowableDef
    {
        public readonly ItemKind Kind;

        public string ItemId;

        public Func<RulesConfig, int> PerThrow;

        public bool NotOnSelf;

        public bool Area;

        public bool EnemyVsWatchOnly;

        public ThrowEffect[] Effects;

        public int Range, Ap, Rounds;

        public int Stamina;

        public int Damage;

        public int Radius = 1;

        public int RangeOf(RulesConfig c) { return Range > 0 ? Range : Throwables.BaseRange(c); }
        public int ApOf(RulesConfig c) { return Ap > 0 ? Ap : Throwables.BaseAp(c); }
        public int StunTurnsOf(RulesConfig c) { return Rounds > 0 ? Rounds : c.FlashStunTurns; }
        public int SmokeRoundsOf(RulesConfig c) { return Rounds > 0 ? Rounds : c.SmokeRounds; }

        public ThrowableDef(ItemKind kind) { Kind = kind; }

        public int Count(RulesConfig c) { return PerThrow == null ? 1 : PerThrow(c); }


        public bool Stuns { get { return Has<FlashFx>(); } }

        public bool Smokes { get { return Has<SmokeFx>(); } }
        public bool Blasts { get { return Has<BlastFx>(); } }
        public bool Lures { get { return Has<LureFx>(); } }

        public bool Walks { get { if (Effects != null) foreach (ThrowEffect e in Effects) if (e.Walks) return true; return false; } }


        internal string Refuse(Battle b, Pos c)
        {
            if (Effects != null) foreach (ThrowEffect e in Effects) { string why = e.Refuse(b, c); if (why != null) return why; }
            return null;
        }

        private bool Has<T>() where T : ThrowEffect
        {
            if (Effects != null) foreach (ThrowEffect e in Effects) if (e is T) return true;
            return false;
        }
    }





    public sealed class ThrowCtx
    {
        public Battle B;
        public ThrowableDef Def;
        public Unit Thrower;
        public Pos Center;

        public bool Calm;

        public List<Unit> Hit;

        public List<Unit> Seers;
    }


    public abstract class ThrowEffect
    {

        internal virtual string Refuse(Battle b, Pos c) { return null; }

        public virtual bool Walks { get { return false; } }

        internal virtual Unit Walker(Battle b, Pos c, out List<Pos> path, out List<Pos> schedule) { path = null; schedule = null; return null; }

        public virtual void Before(ThrowCtx x) { }

        public virtual void Apply(ThrowCtx x) { }

        public virtual void After(ThrowCtx x) { }

        internal virtual IEnumerable<AttackSpec> Attacks(ThrowCtx x) { yield break; }
    }


    public sealed class FlashFx : ThrowEffect
    {
        public override void Apply(ThrowCtx x)
        {
            x.Hit = x.B.FlashedBy(x.Center, x.Thrower, x.Def.Radius);
            foreach (Unit u in x.Hit) x.B.ResolveAttack(Attack(x, u));
        }

        private static AttackSpec Attack(ThrowCtx x, Unit u) { return AttackSpecs.Flash(x.B, x.Thrower, x.Center, u, x.Def.StunTurnsOf(x.B.Cfg)); }

        internal override IEnumerable<AttackSpec> Attacks(ThrowCtx x)
        {
            foreach (Unit u in x.B.FlashedBy(x.Center, x.Thrower, x.Def.Radius)) yield return Attack(x, u);
        }

        public override void After(ThrowCtx x)
        {
            if (!x.Thrower.IsAlly) return;
            foreach (Unit u in x.Hit) if (!u.Pest && !u.Down) x.B.OnPlayerAttacked(u, x.Thrower);
        }
    }


    public sealed class BangFx : ThrowEffect
    {
        private readonly Func<RulesConfig, int> _level;
        public BangFx(Func<RulesConfig, int> level) { _level = level; }
        public override void Before(ThrowCtx x) { x.Calm = x.B.AnyoneCalmNear(x.Center); }
        public override void After(ThrowCtx x) { x.B.MakeNoise(_level(x.B.Cfg), x.Center, NoiseKind.Bang, x.Calm); }
    }


    public sealed class SmokeFx : ThrowEffect
    {
        public override void Before(ThrowCtx x) { if (x.Thrower.IsAlly) x.Seers = x.B.SmokeSeers(x.Center, x.Def.Radius); }
        public override void Apply(ThrowCtx x) { x.B.Smoke.Add(new SmokeCloud { Center = x.Center, Radius = x.Def.Radius, RoundsLeft = x.Def.SmokeRoundsOf(x.B.Cfg) }); x.B.Tape?.Retake(x.B); }
        public override void After(ThrowCtx x) { if (x.Seers != null) x.B.SmokeSeenAlert(x.Seers); }
    }


    public sealed class LureFx : ThrowEffect
    {
        private readonly bool _casing;
        public LureFx(bool casing) { _casing = casing; }
        public override void Apply(ThrowCtx x) { { if (_casing) x.B.CasingLanded(x.Center); else x.B.JunkLanded(x.Center); } }
        public override bool Walks { get { return _casing; } }
        internal override Unit Walker(Battle b, Pos c, out List<Pos> path, out List<Pos> schedule)
        {
            path = null; schedule = null;
            return _casing ? b.PreviewCasingWalk(c, out path, out schedule) : null;
        }
    }





    public sealed class GiftFx : ThrowEffect
    {
        public const string ItemId = "nightrun.empty_gift";

        internal override string Refuse(Battle b, Pos c)
        {
            if (!b.Grid.Walkable(c) || b.IsOccupied(c) || b.Containers.Exists(k => k.Pos == c)) return "target";
            return b.LaserLureTarget(c) != null && b.GiftTarget(c) == null ? "target" : b.LaserLureTarget(c) == null ? "unseen" : null;
        }
        public override void Apply(ThrowCtx x) { x.B.GiftLanded(x.Center); }
        public override bool Walks { get { return true; } }
        internal override Unit Walker(Battle b, Pos c, out List<Pos> path, out List<Pos> schedule) { return b.PreviewGiftWalk(c, out path, out schedule); }
    }


    public sealed class BlastFx : ThrowEffect
    {
        public override void Apply(ThrowCtx x) { foreach (AttackSpec s in Attacks(x)) x.B.ResolveAttack(s); }

        internal override IEnumerable<AttackSpec> Attacks(ThrowCtx x) { yield return AttackSpecs.Thrown(x.B, x.Thrower, x.Center, x.Def.Damage, x.Def.Radius); }
    }


    public struct ModThrowSpec
    {
        public string Effect;
        public int? Damage, Range, Radius, Rounds, Ap, Stamina;
    }

    public static class Throwables
    {


        private static readonly ThrowableDef[] Mods = new ThrowableDef[ItemKinds.ModThrowSlots];





        public static ThrowableDef Register(string itemId, string name, ModThrowSpec s, List<string> notes)
        {
            ThrowableDef had = ByItemId(itemId);
            if (had != null) return had;
            ThrowEffect[] fx;
            bool notOnSelf = false, area = true;
            switch (s.Effect)
            {
                case "blast": fx = new ThrowEffect[] { new BlastFx(), new BangFx(c => c.GrenadeNoise) }; notOnSelf = true; break;
                case "flash": fx = new ThrowEffect[] { new FlashFx(), new BangFx(c => c.FlashNoise) }; notOnSelf = true; break;
                case "smoke": fx = new ThrowEffect[] { new SmokeFx() }; break;
                case "noise": fx = new ThrowEffect[] { new LureFx(false) }; area = false; break;
                default: notes.Add("nightrun.throw 写的 \"" + s.Effect + "\" 认不出（只认 blast、flash、smoke、noise），不当投掷物"); return null;
            }
            int slot = 0;
            while (slot < Mods.Length && Mods[slot] != null) slot++;
            if (slot >= Mods.Length) { notes.Add("别的 mod 的投掷物超过 " + Mods.Length + " 种，这一种不认"); return null; }

            ItemKind kind = ItemKinds.ModThrow(slot);
            var d = new ThrowableDef(kind) { ItemId = itemId, Effects = fx, NotOnSelf = notOnSelf, Area = area };
            d.Range = Clamp("throw_range", s.Range, 0, 1, RulesConfig.ModThrowRangeMax, notes);
            d.Ap = Clamp("throw_ap", s.Ap, 0, 1, RulesConfig.ModThrowApMax, notes);
            d.Stamina = Clamp("throw_stamina", s.Stamina, 0, 0, RulesConfig.ModThrowStaminaMax, notes);
            d.Radius = Clamp("throw_radius", s.Radius, 1, 0, RulesConfig.ModThrowRadiusMax, notes);
            if (s.Effect == "flash") d.Rounds = Clamp("throw_rounds", s.Rounds, 0, 1, RulesConfig.ModThrowStunMax, notes);
            if (s.Effect == "smoke") d.Rounds = Clamp("throw_rounds", s.Rounds, 0, 1, RulesConfig.ModThrowSmokeMax, notes);
            if (s.Effect == "blast")
                d.Damage = Clamp("throw_damage", s.Damage, RulesConfig.ModThrowDamageDefault, RulesConfig.ModThrowDamageMin, RulesConfig.ModThrowDamageMax, notes);
            Mods[slot] = d;
            ItemKinds.SetModThrowName(kind, name);
            return d;
        }

        private static int Clamp(string tag, int? v, int missing, int lo, int hi, List<string> notes)
        {
            if (v == null) return missing;
            int r = Math.Min(hi, Math.Max(lo, v.Value));
            if (r != v.Value) notes.Add("nightrun." + tag + " 写的 " + v.Value + " 超出 " + lo + " 到 " + hi + "，按 " + r + " 算");
            return r;
        }




        private static readonly ThrowableDef[] All =
        {
            new ThrowableDef(ItemKind.Flashbang) { ItemId = "flashbang_grenade", NotOnSelf = true, Area = true,
                Effects = new ThrowEffect[] { new FlashFx(), new BangFx(c => c.FlashNoise) } },
            new ThrowableDef(ItemKind.Smoke) { ItemId = "smoke_grenade", Area = true, EnemyVsWatchOnly = true,
                Effects = new ThrowEffect[] { new SmokeFx() } },
            new ThrowableDef(ItemKind.Junk) { Effects = new ThrowEffect[] { new LureFx(false) } },
            new ThrowableDef(ItemKind.Casing) { PerThrow = c => c.CasingPerThrow, Effects = new ThrowEffect[] { new LureFx(true) } },
            new ThrowableDef(ItemKind.EmptyGift) { ItemId = GiftFx.ItemId, Effects = new ThrowEffect[] { new GiftFx() } },
        };


        public static ThrowableDef Of(ItemKind k)
        {
            int slot = ItemKinds.ModThrowSlot(k);
            if (slot >= 0) return Mods[slot];
            for (int i = 0; i < All.Length; i++) if (All[i].Kind == k) return All[i];
            return null;
        }


        public static int BaseRange(RulesConfig c) { return c.ThrowRange; }
        public static int BaseAp(RulesConfig c) { return c.ThrowCost; }


        public static int RangeOf(ItemKind k, RulesConfig c) { ThrowableDef d = Of(k); return d != null ? d.RangeOf(c) : BaseRange(c); }
        public static int ApOf(ItemKind k, RulesConfig c) { ThrowableDef d = Of(k); return d != null ? d.ApOf(c) : BaseAp(c); }


        public static ThrowableDef ByItemId(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < All.Length; i++) if (All[i].ItemId == id) return All[i];
            for (int i = 0; i < Mods.Length; i++) if (Mods[i] != null && Mods[i].ItemId == id) return Mods[i];
            return null;
        }


        public static IEnumerable<ThrowableDef> WithItemId()
        {
            for (int i = 0; i < All.Length; i++) if (All[i].ItemId != null) yield return All[i];
        }
    }
}
