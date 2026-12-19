using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

















    public sealed partial class Battle
    {
        private Rng _gear;
        private static Rng GearRng(ulong seed) { return new Rng(seed ^ 0x9E3779B97F4A7C15UL); }


        private int _shotPenalty;




        private void RollGrenades()
        {
            if (Dummies) return;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Gun == null) continue;
                if (!_gear.Percent(Cfg.GunmanGrenadeChance)) continue;
                u.Grenade = _gear.Percent(Cfg.GunmanGrenadeFlashPct) ? (int)ItemKind.Flashbang : (int)ItemKind.Smoke;
            }

            foreach (Unit u in Units) RollUnderGrenade(u);
        }


        public List<ItemDrop> ItemDrops()
        {
            var list = new List<ItemDrop>();
            foreach (Unit u in Units)
                if (!u.IsAlly && (u.Down || u.Panicked) && u.Grenade >= 0 && LeavesItem(u, 0x4752454E44524FUL)) list.Add(new ItemDrop { UnitId = u.Id, Item = (ItemKind)u.Grenade });
            CarryDrops(list);
            return list;
        }





        public List<PlateDrop> PlateDrops()
#if NIGHTRUN_HOST
        {
            if (!NRD.DirectorHost.Native) return PlateDropsBase();
            List<PlateDrop> outcome = PlateDropsBase();
            NRD.MachinePlateDrops.After(this, outcome);
            return outcome;
        }

        private List<PlateDrop> PlateDropsBase()
#endif
        {
            var list = new List<PlateDrop>();
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Kit == null || (!u.Panicked && (!u.Down || u.Escaped)) || !LeavesItem(u, 0x504C415445UL)) continue;
                foreach (ArmorPiece p in u.Kit.Pieces)
                    if (p.Plate && p.Dur > 0) list.Add(new PlateDrop { UnitId = u.Id, PlateId = p.Id, Dur = p.Dur });
            }
            return list;
        }





        private bool LeavesItem(Unit u, ulong salt)
        {
            int pct = Cfg.GunDropChance * Math.Max(0, u.LootPct) / 100;
            return (int)(Placements.Mix(GunSeedFor(u.Id), salt) % 100UL) < pct;
        }




        public int WatchHandFor(int prefer = -1)
        {
            if (HasWatchGun(prefer)) return prefer;
            for (int h = 0; h < ActingAlly.Hands.Length; h++) if (HasWatchGun(h)) return h;
            return -1;
        }

        private bool HasWatchGun(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            HeldItem held = ActingAlly.Hands[hand];
            return held != null && held.Weapon != null && held.Weapon.IsGun && held.Weapon.RedDot;
        }





        public int CounterHandFor(int prefer = -1)
        {
            if (HasCounterWeapon(prefer)) return prefer;
            for (int h = 0; h < ActingAlly.Hands.Length; h++) if (HasCounterWeapon(h)) return h;
            if (ActingAlly.UtilityBlade != null && ActingAlly.UtilityBlade.IsMelee && ActingAlly.UtilityBlade.Counter) return Abilities.SlotHand;
            return -1;
        }


        public WeaponSpec CounterWeapon(int hand) { return CounterWeapon(ActingAlly, hand); }


        public WeaponSpec CounterWeapon(Unit p, int hand)
        {
            WeaponSpec w = hand == Abilities.SlotHand ? p.UtilityBlade
                         : hand >= 0 && hand < p.Hands.Length && p.Hands[hand] != null ? p.Hands[hand].Weapon : null;
            return w != null && w.IsMelee && w.Counter ? w : null;
        }

        private bool HasCounterWeapon(int hand)
        {
            if (hand < 0 || hand >= ActingAlly.Hands.Length) return false;
            HeldItem held = ActingAlly.Hands[hand];
            return held != null && held.Weapon != null && held.Weapon.IsMelee && held.Weapon.Counter;
        }




        private bool DoWatch(Unit actor, int prefer, bool dry, out string why, bool snipe = false, int targetId = 0)
        {

            ActionType type = snipe ? ActionType.Snipe : ActionType.Watch;
            int h = snipe ? SnipeHandFor(prefer) : WatchHandFor(prefer);
            if (h < 0) { why = "nosight"; return false; }
            HeldItem held = actor.Hands[h];
            if (held.Weapon.UnderNow) { if (held.Weapon.UnderLoaded <= 0) { why = "underempty"; return false; } }
            else
            {
                if ((why = held.FireBlock) != null) return false;
            }
            if (actor.Watching) { why = "already"; return false; }
            if (actor.AttackRound == Round) { why = "attacked"; return false; }
            if (!CanPay(type, h, out why)) return false;
            Unit t = snipe && targetId > 0 ? Find(targetId) : null;
            if (snipe && (t != null ? !SnipeCandidate(t) : targetId > 0 || !dry)) { why = "target"; return false; }
            if (dry) return true;
            Pay(type, h);
            actor.Watching = true;
            actor.WatchHand = h;
            actor.WatchTarget = snipe ? t.Id : 0;
            Emit(EventType.Watching, actor.Id, 0, h, actor.Pos, actor.Pos);
            ReactToStance(actor);
            return true;
        }




        private bool DoRetaliate(Unit actor, int prefer, bool dry, out string why)
        {
            if (BothHandsOnGun) { why = "twohand"; return false; }
            int h = CounterHandFor(prefer);
            if (h < 0) { why = "nocounter"; return false; }
            if (actor.Retaliating) { why = "already"; return false; }

            if (!CanPay(ActionType.Retaliate, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Retaliate);
            actor.Retaliating = true;
            actor.CounterHand = h;
            Emit(EventType.Retaliating, actor.Id, 0, h, actor.Pos, actor.Pos);
            ReactToStance(actor);
            return true;
        }


        internal void Attacked()
        {
            ActingAlly.AttackRound = Round;
            CaffeineSwing();
            if (ActingAlly.Watching) LoseStance(ActingAlly, 0, 1);

            if (ActingAlly.Guarding) LoseStance(ActingAlly, 2, 1);
        }




        private void LoseStance(Unit p, int kind, int cause)
        {
            if (kind == 0) { if (!p.Watching) return; p.Watching = false; p.WatchHand = -1; p.WatchTarget = 0; }
            else if (kind == 1) { if (!p.Retaliating) return; p.Retaliating = false; p.CounterHand = -1; }
            else { if (!p.Guarding) return; p.Guarding = false; p.GuardHand = -1; }
            Emit(EventType.StanceLost, p.Id, cause, kind, p.Pos, p.Pos);
        }





        public bool WatchTriggeredBy(Unit u) { return WatchTriggers(Player, u, false, Player.WatchTarget != 0); }


        private Unit WatcherFor(Unit u)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && WatchTriggers(Units[i], u)) return Units[i];
            return null;
        }


        private bool WatchTriggers(Unit p, Unit u, bool anyIntent = false, bool marked = false)
        {
            if (!p.Watching || p.Down || p.StunTurns > 0 || u == null || u.IsAlly || u.Down) return false;

            if (marked ? p.WatchTarget != u.Id : p.WatchTarget != 0) return false;
            if (u.Mood != Mood.Hostile && !u.Pest) return false;
            switch (anyIntent ? IntentKind.Pursue : u.Intent.Kind)
            {
                case IntentKind.Pursue: case IntentKind.Charge: case IntentKind.Sweep: case IntentKind.Fire: case IntentKind.Reposition:
                case IntentKind.AlarmRun: case IntentKind.AlarmPull: case IntentKind.Throw:
                case IntentKind.Dash:
                case IntentKind.Devour:
                case IntentKind.LockOn: case IntentKind.Zone: case IntentKind.Unleash: case IntentKind.Snatch: case IntentKind.Flee:
                    break;
                default: return false;
            }
            HeldItem held = p.WatchHand >= 0 && p.WatchHand < p.Hands.Length ? p.Hands[p.WatchHand] : null;
            if (!ReadyToFire(held)) return false;
            if (BipodBlocks(p, u)) return false;
            string gwhy;
            if (held.Weapon.FiresGrenade && !GrenadeReach(p.Pos, u.Pos, GrenadeKindOf(held), out gwhy)) return false;
            return CanSee(ShotOrigin(p, p.Pos, u.Pos), u.Pos);
        }


        private void React(Unit p, Unit u)
        {
            int hand = p.WatchHand;
            HeldItem held = p.Hands[hand];
            Pos origin = ShotOrigin(p, p.Pos, u.Pos);
            p.Watching = false;
            p.WatchHand = -1;
            p.WatchTarget = 0;
            Emit(EventType.Reacted, p.Id, u.Id, hand, p.Pos, u.Pos);
            int acting = _actingAllyId;
            _actingAllyId = p.Id;
            _shotPenalty = Cfg.WatchHitPenalty;
            int kills = Stats.Kills;
            Pos aim = u.Pos;
            try { FireAt(hand, held, u, origin, false); }
            finally { _shotPenalty = 0; _actingAllyId = acting; }
            bool kicked = SettleKick(p, aim, false, held);

            if (held.Weapon.PartFx.WatchChains && Stats.Kills > kills && !kicked && !p.Down && ReadyToFire(held)) { p.Watching = true; p.WatchHand = hand; }
        }




        private void WatchNewHostiles(HashSet<int> seen)
        {
            for (int i = 0; i < Units.Count && !IsOver; i++)
            {
                Unit u = Units[i];
                if (u.IsAlly || u.Down || u.Mood != Mood.Hostile || seen.Contains(u.Id)) continue;
                seen.Add(u.Id);
                for (int j = 0; j < Units.Count; j++)
                {
                    Unit p = Units[j];
                    if (p.IsAlly && WatchTriggers(p, u, true)) { React(p, u); break; }
                }
            }
        }


        private void AfterEnemyMove(Unit u)
        {
            if (IsOver) return;
            Unit w = WatcherFor(u);
            if (w != null) React(w, u);
        }


        private void Counter(Unit u, Unit p)
        {
            if (!p.Retaliating || p.Down || IsOver || u.Down || p.StunTurns > 0) return;
            if (p.FeelsPain && p.Pain >= Cfg.PainMax) return;
            if (!Grid.Adjacent(u.Pos, p.Pos) || BothHandsOnGunOf(p)) return;
            int hand = p.CounterHand;
            WeaponSpec w = CounterWeapon(p, hand);
            if (w == null) return;
            p.Retaliating = false;
            p.CounterHand = -1;
            Emit(EventType.Countered, p.Id, u.Id, hand, p.Pos, u.Pos);
            int acting = _actingAllyId;
            _actingAllyId = p.Id;
            try { Strike(w, u); }
            finally { _actingAllyId = acting; }
        }






        private void ReactToStance(Unit p)
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Mood != Mood.Hostile || u.Grenade < 0 || u.StunTurns > 0) continue;
                if (u.Intent.Kind == IntentKind.Throw || u.Id == AlarmRunnerId) continue;
                if (Throwables.Of((ItemKind)u.Grenade).EnemyVsWatchOnly && !p.Watching) continue;
                if (!CanSee(u.Pos, p.Pos) || !Grid.Within(u.Pos, p.Pos, Cfg.ThrowRange) || InBlast(p.Pos, u.Pos)) continue;
                if (!Grid.LineOfSight(u.Pos, p.Pos, ClosedDoorAt)) continue;
                u.Intent = new Intent { Kind = IntentKind.Throw, Dest = p.Pos, TargetId = p.Id };
                u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                Emit(EventType.Intent, u.Id, p.Id, (int)IntentKind.Throw, u.Pos, p.Pos);
            }
        }






        internal void EnemyThrow(Unit u)
        {
            if (u.Down || u.Grenade < 0 || SnipeNow(u)) return;
            Pos c = u.Intent.Dest;
            if (!Grid.InBounds(c) || !Grid.Within(u.Pos, c, Cfg.ThrowRange) || (c != u.Pos && !Grid.LineOfSight(u.Pos, c, ClosedDoorAt)))
            {
                Emit(EventType.EnemyThrowVoid, u.Id, 0, u.Grenade, u.Pos, c);
                return;
            }
            ItemKind item = (ItemKind)u.Grenade;
            u.Grenade = -1;
            u.Facing = DirUtil.Toward(u.Pos, c, u.Facing);
            Emit(EventType.EnemyThrown, u.Id, 0, (int)item, u.Pos, c);
            RunThrow(Throwables.Of(item), u, c);
        }




        public int DazzlePenalty(Unit u) { return u != null && !u.IsAlly && u.Dazzled ? Cfg.DazzleHitPenalty : 0; }


        public int DazzleBonus(Unit u) { return u != null && !u.IsAlly && u.Dazzled ? Cfg.DazzleYourHitBonus : 0; }






        private bool DoDazzle(Unit actor, int targetId, bool dry, out string why)
        {
            Unit t = Find(targetId);
            if (!actor.UtilityLight) { why = "nolight"; return false; }
            if (t == null || t.IsAlly || t.Down) { why = "target"; return false; }
            if (t.Dazzled) { why = "already"; return false; }
            if (Grid.RangeCells(actor.Pos, t.Pos) > Cfg.DazzleRange) { why = "far"; return false; }
            if (!CanSee(actor.Pos, t.Pos)) { why = "sight"; return false; }

            bool watching = t.Mood == Mood.Hostile || t.Pest;
            if (!Sees(t, actor.Pos, watching, Math.Max(Cfg.DazzleRange, t.VisionCells))) { why = "facing"; return false; }
            if (t.DazzledRound > 0 && t.DazzledRound == Round - 1) { why = "tired"; return false; }
            if (!CanPay(ActionType.Dazzle, out why)) return false;
            if (dry) return true;
            Pay(ActionType.Dazzle);
            actor.Facing = DirUtil.Toward(actor.Pos, t.Pos, actor.Facing);
            t.Dazzled = true;
            t.DazzledRound = Round;
            Emit(EventType.Dazzled, actor.Id, t.Id, Cfg.DazzleHitPenalty, actor.Pos, t.Pos);
            if (!t.Pest) OnPlayerAttacked(t);
            return true;
        }




        public int TrapsInHand { get { return Math.Max(0, ActingAlly.Traps - Traps.Count); } }


        public Trap TrapAt(Pos p)
        {
            foreach (Trap t in Traps) if (t.Pos == p) return t;
            return null;
        }




        private bool DoSetTrap(Unit actor, Pos c, bool dry, out string why)
        {
            if (TrapsInHand <= 0) { why = "notrap"; return false; }
            if (!Grid.InBounds(c) || !Grid.Walkable(c) || ClosedDoorAt(c) || AlarmBlocks(c) || TrapAt(c) != null) { why = "target"; return false; }
            if (!Grid.Adjacent(actor.Pos, c)) { why = "reach"; return false; }
            if (UnitAt(c) != null) { why = "occupied"; return false; }
            if (!NeedAp(TrapSetCost, out why)) return false;
            if (dry) return true;
            actor.AP -= TrapSetCost;
            Traps.Add(new Trap { Pos = c });
            actor.Facing = DirUtil.Toward(actor.Pos, c, actor.Facing);
            Emit(EventType.TrapSet, actor.Id, 0, 0, actor.Pos, c);
            return true;
        }


        private bool DoTakeTrap(Unit actor, Pos c, bool dry, out string why)
        {
            Trap t = TrapAt(c);
            if (t == null) { why = "target"; return false; }
            if (c != actor.Pos && !Grid.Adjacent(actor.Pos, c)) { why = "reach"; return false; }
            if (!NeedAp(TrapTakeCost, out why)) return false;
            if (dry) return true;
            actor.AP -= TrapTakeCost;
            Traps.Remove(t);
            Emit(EventType.TrapTaken, actor.Id, 0, 0, actor.Pos, c);
            return true;
        }


        private Trap ArmedTrapFor(Unit u, Pos c)
        {
            if (u == null || u.IsAlly || !u.Pest) return null;
            foreach (Trap t in Traps) if (!t.Sprung && t.Pos == c) return t;
            return null;
        }





        private Trap TrapOnPath(Unit u, Pos from, Pos to, int budget, ref int steps)
        {
            if (u == null || !u.Pest || from == to) return null;
            bool any = false;
            foreach (Trap t in Traps) if (!t.Sprung) any = true;
            if (!any) return null;
            int[] parent = new int[Grid.Count];
            int[] dist = Grid.Flood(from, _occupied, budget, parent);
            int ti = Grid.Index(to), start = Grid.Index(from);
            if (dist[ti] <= 0) return null;
            var path = new List<Pos>();
            for (int i = ti; i != start && path.Count <= Grid.Count; i = parent[i]) path.Add(Grid.At(i));
            path.Reverse();
            for (int k = 0; k < path.Count; k++)
            {
                Trap t = ArmedTrapFor(u, path[k]);
                if (t != null) { steps = k + 1; return t; }
            }
            return null;
        }


        private void Spring(Unit u, Trap t)
        {
            t.Sprung = true;
            Emit(EventType.TrapSprung, u.Id, 0, 0, t.Pos, t.Pos);
            int acting = _actingAllyId;
            _actingAllyId = Player.Id;
            try { Hurt(u, Math.Max(1, u.Hp), WeaponClass.Blunt); }
            finally { _actingAllyId = acting; }
        }
    }
}
