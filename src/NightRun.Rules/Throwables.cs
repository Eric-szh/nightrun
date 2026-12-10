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

        public ThrowableDef(ItemKind kind) { Kind = kind; }

        public int Count(RulesConfig c) { return PerThrow == null ? 1 : PerThrow(c); }


        public bool Stuns
        {
            get
            {
                if (Effects != null) foreach (ThrowEffect e in Effects) if (e is FlashFx) return true;
                return false;
            }
        }
    }





    public sealed class ThrowCtx
    {
        public Battle B;
        public Unit Thrower;
        public Pos Center;

        public bool Calm;

        public List<Unit> Hit;

        public List<Unit> Seers;
    }


    public abstract class ThrowEffect
    {

        public virtual void Before(ThrowCtx x) { }

        public virtual void Apply(ThrowCtx x) { }

        public virtual void After(ThrowCtx x) { }
    }


    public sealed class FlashFx : ThrowEffect
    {
        public override void Apply(ThrowCtx x)
        {
            x.Hit = x.B.FlashedBy(x.Center, x.Thrower);
            foreach (Unit u in x.Hit) x.B.FlashStun(u, x.Thrower, x.Center);
        }

        public override void After(ThrowCtx x)
        {
            if (!x.Thrower.IsAlly) return;
            foreach (Unit u in x.Hit) if (!u.Pest && !u.Down) x.B.OnPlayerAttacked(u);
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
        public override void Before(ThrowCtx x) { if (x.Thrower.IsAlly) x.Seers = x.B.SmokeSeers(x.Center); }
        public override void Apply(ThrowCtx x) { x.B.Smoke.Add(new SmokeCloud { Center = x.Center, RoundsLeft = x.B.Cfg.SmokeRounds }); }
        public override void After(ThrowCtx x) { if (x.Seers != null) x.B.SmokeSeenAlert(x.Seers); }
    }


    public sealed class LureFx : ThrowEffect
    {
        private readonly bool _casing;
        public LureFx(bool casing) { _casing = casing; }
        public override void Apply(ThrowCtx x) { { if (_casing) x.B.CasingLanded(x.Center); else x.B.JunkLanded(x.Center); } }
    }

    public static class Throwables
    {

        private static readonly ThrowableDef[] All =
        {
            new ThrowableDef(ItemKind.Flashbang) { ItemId = "flashbang_grenade", NotOnSelf = true, Area = true,
                Effects = new ThrowEffect[] { new FlashFx(), new BangFx(c => c.FlashNoise) } },
            new ThrowableDef(ItemKind.Smoke) { ItemId = "smoke_grenade", Area = true, EnemyVsWatchOnly = true,
                Effects = new ThrowEffect[] { new SmokeFx() } },
            new ThrowableDef(ItemKind.Junk) { Effects = new ThrowEffect[] { new LureFx(false) } },
            new ThrowableDef(ItemKind.Casing) { PerThrow = c => c.CasingPerThrow, Effects = new ThrowEffect[] { new LureFx(true) } },
        };


        public static ThrowableDef Of(ItemKind k)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Kind == k) return All[i];
            return null;
        }


        public static ThrowableDef ByItemId(string id)
        {
            if (id == null) return null;
            for (int i = 0; i < All.Length; i++) if (All[i].ItemId == id) return All[i];
            return null;
        }


        public static IEnumerable<ThrowableDef> WithItemId()
        {
            for (int i = 0; i < All.Length; i++) if (All[i].ItemId != null) yield return All[i];
        }
    }
}
