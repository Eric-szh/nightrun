using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

















    public sealed partial class Battle
    {
        private Rng _gear;
        private static Rng GearRng(ulong seed) { return new Rng(seed ^ 0x9E3779B97F4A7C15UL); }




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
            foreach (Unit u in Units) FoeDrops(u, list);
            return list;
        }


        private void FoeDrops(Unit u, List<ItemDrop> list)
        {
            AuthorFoe f = u.IsAlly ? null : u.Def.Theirs;
            if (f == null || f.Drops.Length == 0 || (!u.Panicked && (!u.Down || u.Escaped))) return;
            for (int i = 0; i < f.Drops.Length; i++)
                if ((int)(Placements.Mix(GunSeedFor(u.Id), 0x464F4544524F50UL + (ulong)i) % 100UL) < f.Drops[i].Pct) list.Add(new ItemDrop { UnitId = u.Id, ItemId = f.Drops[i].ItemId });
        }





        public List<PlateDrop> PlateDrops()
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




        internal int WatchHandFor(Unit by, int prefer = -1)
        {
            if (HasWatchGun(by, prefer)) return prefer;
            for (int h = 0; h < by.Hands.Length; h++) if (HasWatchGun(by, h)) return h;
            return -1;
        }
        public int WatchHandFor(int prefer = -1) { return WatchHandFor(Player, prefer); }

        private bool HasWatchGun(Unit by, int hand)
        {
            if (hand < 0 || hand >= by.Hands.Length) return false;
            HeldItem held = by.Hands[hand];
            return held != null && held.Weapon != null && held.Weapon.IsGun && held.Weapon.RedDot;
        }





        internal int CounterHandFor(Unit by, int prefer = -1)
        {
            if (HasCounterWeapon(by, prefer)) return prefer;
            for (int h = 0; h < by.Hands.Length; h++) if (HasCounterWeapon(by, h)) return h;
            if (by.UtilityBlade != null && by.UtilityBlade.IsMelee && by.UtilityBlade.Counter) return Abilities.SlotHand;
            return -1;
        }
        public int CounterHandFor(int prefer = -1) { return CounterHandFor(Player, prefer); }


        public WeaponSpec CounterWeapon(int hand) { return CounterWeapon(Player, hand); }


        public WeaponSpec CounterWeapon(Unit p, int hand)
        {
            WeaponSpec w = hand == Abilities.SlotHand ? p.UtilityBlade
                         : hand >= 0 && hand < p.Hands.Length && p.Hands[hand] != null ? p.Hands[hand].Weapon : null;
            return w != null && w.IsMelee && w.Counter ? w : null;
        }

        private bool HasCounterWeapon(Unit by, int hand)
        {
            if (hand < 0 || hand >= by.Hands.Length) return false;
            HeldItem held = by.Hands[hand];
            return held != null && held.Weapon != null && held.Weapon.IsMelee && held.Weapon.Counter;
        }





        internal int Attacked(Unit by, bool shot = false)
        {
            by.AttackRound = Round;
            int nth = CaffeineSwing(by);
            if (!shot) NonShotState.Mark(by);
            if (by.Watching && !shot) LoseStance(by, 0, 1);

            if (by.Guarding) LoseStance(by, 2, 1);
            return nth;
        }




        private void LoseStance(Unit p, int kind, int cause)
        {
            if (kind == 0)
            {
                if (!p.Watching) return;
                bool counted = WatchStance.On(p, Round);
                p.Watching = false; p.WatchHand = -1; p.WatchTarget = 0;
                if (!counted) return;
            }
            else if (kind == 1) { if (!p.Retaliating) return; p.Retaliating = false; p.CounterHand = -1; }
            else { if (!p.Guarding) return; p.Guarding = false; p.GuardHand = -1; }
            Emit(EventType.StanceLost, p.Id, cause, kind, p.Pos, p.Pos);
        }





        public bool WatchTriggeredBy(Unit u) { return WatchTriggers(Player, u, false, Player.WatchTarget != 0); }


        internal Unit WatcherFor(Unit u)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].IsAlly && WatchTriggers(Units[i], u)) return Units[i];
            return null;
        }


        private bool WatchTriggers(Unit p, Unit u, bool anyIntent = false, bool marked = false)
        {
            if (!WatchStance.On(p, Round) || p.Down || p.StunTurns > 0 || u == null || u.IsAlly || u.Down) return false;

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


        internal void React(Unit p, Unit u)
        {
            int hand = p.WatchHand;
            HeldItem held = p.Hands[hand];
            AttackSpec shot = AttackSpecs.Watch(this, p, u, hand);
            if (!FireModes.CanFireOnce(held, ModeDef(shot.First.Mode)) || !AttackResolver.WouldFire(this, shot)) return;
            p.Watching = false;
            p.WatchHand = -1;
            p.WatchTarget = 0;
            Emit(EventType.Reacted, p.Id, u.Id, hand, p.Pos, u.Pos);
            int kills = Stats.Kills;
            bool kicked = ResolveAttack(AttackSpecs.Watch(this, p, u, hand)).Kicked;

            if (held.Weapon.PartFx.WatchChains && Stats.Kills > kills && !kicked && !p.Down && ReadyToFire(held)) { p.Watching = true; p.WatchHand = hand; }
        }




        internal void WatchNewHostiles(HashSet<int> seen)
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
            ResolveAttack(AttackSpecs.Reaction(this, p, w, u));
        }






        private void ReactToStance(Unit p)
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Down || u.Mood != Mood.Hostile || u.Grenade < 0 || u.StunTurns > 0) continue;
                if (u.Intent.Kind == IntentKind.Throw || u.Id == AlarmRunnerId) continue;
                if (Throwables.Of((ItemKind)u.Grenade).EnemyVsWatchOnly && !WatchStance.On(p, Round)) continue;
                if (!CanSee(u.Pos, p.Pos) || !Grid.Within(u.Pos, p.Pos, Throwables.RangeOf((ItemKind)u.Grenade, Cfg)) || InBlast(p.Pos, u.Pos)) continue;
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
            if (!Grid.InBounds(c) || !Grid.Within(u.Pos, c, Throwables.RangeOf((ItemKind)u.Grenade, Cfg)) || (c != u.Pos && !Grid.LineOfSight(u.Pos, c, ClosedDoorAt)))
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




        internal int TrapsInHandOf(Unit by) { return Math.Max(0, by.Traps - Traps.Count); }
        public int TrapsInHand { get { return TrapsInHandOf(Player); } }


        public Trap TrapAt(Pos p)
        {
            foreach (Trap t in Traps) if (t.Pos == p) return t;
            return null;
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
            ResolveAttack(AttackSpecs.Trap(this, Hero, u, t));
        }
    }
}
