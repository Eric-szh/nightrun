namespace NightRun.Rules
{
    public sealed partial class Battle
    {




        public Unit TargetFor(Unit enemy) { return FoeTargets.Of(this, enemy); }







        internal static string RootedWhy(Unit u) { return PinRules.Stuck(u) ? "他被友方拖着，走不了" : null; }
        internal static bool Rooted(Unit u) { return RootedWhy(u) != null; }

        internal bool CannotStep(Unit u) { return WaylayCutNow(u) || Rooted(u); }

        internal bool PinPlans(Unit u, System.Collections.Generic.HashSet<int> claimed, CardKind same)
        {
            Rng keep = _rng, replan = _replan;

            if (ReferenceEquals(_rng, _replan) && PinRules.Stuck(u)) _rng = _replan = ReplanRng(Placements.Mix(_gunSeed, (ulong)(Round * 4096 + u.Id)));
            try { return PinRules.Plan(this, u, claimed, same); }
            finally { _rng = keep; _replan = replan; }
        }

        internal bool PinActs(Unit u) { return PinRules.Act(this, u); }



        internal bool ClearedSaid { get { return _clearedAnnounced && Cleared && !ChasersAtDoor; } }

        internal void NoUndo() { _undo = null; }

        private void StayersRemember(RoomMemory m) { AllyItems.Remember(this, m); }





        internal bool AnyoneElse { get { return RatsInHoles > 0 || ChasersAtDoor || Units.Exists(u => !u.IsAlly && !u.Down && !u.Escaped && !u.Surrendered && !u.Pest); } }


        private void TargetsGone() { FoeTargets.RefreshAll(this); }






        public static bool IsComrade(Unit a, Unit b)
        {
            if (a == null || b == null || a == b || a.IsAlly != b.IsAlly) return false;
            return a.IsAlly || (!a.Pest && !b.Pest && a.Identity == b.Identity && a.FactionId == b.FactionId);
        }
    }

    public sealed partial class RoomMemory
    {

        public AllyStart[] Allies;
    }
}
