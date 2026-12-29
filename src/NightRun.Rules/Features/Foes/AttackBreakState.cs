using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class AttackBreakState : UnitState
    {

        public bool WindUp { get; private set; }

        public bool Gun { get; private set; }

        private AttackBreakState(bool windUp, bool gun) { WindUp = windUp; Gun = gun; }
        internal static AttackBreakState Empty() { return new AttackBreakState(false, false); }

        public override string Id { get { return "attack_break"; } }
        public override Ends Ends { get { return Ends.Round; } }
        public override bool Blank { get { return false; } }
        public override BattleState Copy() { return new AttackBreakState(WindUp, Gun); }
        public override void Visit(RecVisitor v) { WindUp = v.B("WindUp", WindUp); Gun = v.B("Gun", Gun); }


        internal override bool StopsAttack(Battle b, Unit u) { return (WindUp || !Charging(u)) && (!Gun || b.IntentFires(u)); }

        private static bool Charging(Unit u) { return u.Intent.Kind == IntentKind.WindUp || u.Intent.Kind == IntentKind.Unleash; }





        internal static string Put(Battle b, Unit u, bool windUp, bool gun)
        {
            bool fires = b.IntentFires(u), big = Charging(u) && (fires || !gun);
            if (big && !windUp) return "wind_up";
            if (gun && !b.CaptainHoldsFire(u) && !fires) return "gun";
            AttackBreakState s = u.State<AttackBreakState>();
            if (s != null && (s.WindUp || !windUp) && (!s.Gun || gun)) return null;
            u.States.Put(new AttackBreakState(windUp || s != null && s.WindUp, gun && (s == null || s.Gun)));
            b.Emit(EventType.AttackBroken, u.Id, 0, big || !b.IntentHarms(u) ? 1 : 0, u.Pos, u.Pos);
            if (big) b.BreakWindUp(u);
            if (u.Id != b._actingUnitId && Recast(b, u)) b.EmitIntent(u);
            return null;
        }


        internal static bool Recast(Battle b, Unit u)
        {
            AttackBreakState s = u.State<AttackBreakState>();
            if (s == null || !s.Gun || u.Intent.Kind == IntentKind.WindUp || !s.StopsAttack(b, u)) return false;
            Unit t = b.TargetFor(u);
            if (!b.Grid.Adjacent(u.Pos, t.Pos))
            {
                t = b.Units.Find(x => x.IsAlly && !x.Down && b.Grid.Adjacent(u.Pos, x.Pos));
                FoeTargets.Set(b, u, t);
                if (t == null || b.TargetFor(u) != t) return false;
            }
            if (u.Cards != null) u.Cards.DropAim();
            b.PlanButt(u, u.Pos, t.Pos, t.Id, t.Pos);
            return true;
        }
    }

    internal abstract partial class UnitCalls
    {




        private Dictionary<string, object> BreakAttack(Dictionary<string, object> a)
        {
            Unit t = Target(a);
            if (B.IsOver) return No("over");
            if (t == null || t.IsAlly || t.Down) return No("target");
            object only;
            bool gun = a.TryGetValue("only", out only) && only != null;
            if (gun && Shut("break_attack 的 only")) return No("closed");
            if (gun && only as string != "gun") { Say("break_attack 的 only 只收 gun，没断"); return No("only"); }
            string why = AttackBreakState.Put(B, t, Yes(a, "wind_up"), gun);
            if (why != null) return No(why);
            Note("break_attack", t);
            return Ok(true);
        }
    }
}
