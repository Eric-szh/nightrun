using System;
using System.Collections.Generic;

namespace NightRun.Rules
{








    public sealed partial class Battle
    {

        public int GruntCountFor(RoomSetup setup, int cells)
        {
            if (!Cfg.EnemyTiers || !Cfg.GruntRooms || setup.BudgetGuns != null || setup.Boss || setup.Dummies || setup.SiteId == null) return 0;
            if (setup.MercZone >= MercZones.ChaserFast) return 0;
            if (setup.SiteId != Sites.ScavId && setup.SiteId != Sites.DenId && setup.SiteId != Sites.CartelId && setup.SiteId != Sites.UpperId) return 0;
            int n = setup.Core || cells >= Cfg.GruntLargeFrom ? Cfg.GruntsLarge : cells >= Cfg.GruntMediumFrom ? Cfg.GruntsMedium : Cfg.GruntsSmall;
            if (Difficulty != RunDifficulty.Normal) n += Cfg.GruntsHardExtra;
            return Math.Max(0, n);
        }


        public int GruntsPlaced;


        private int _gruntWant = -1, _gruntAnchor;


        public const int GruntSneakTrials = 8;


        private int PlaceGrunts(RoomSetup setup)
        {
            int cells, things;
            LayoutRules.Crowd(setup.Map, out things, out cells);
            int want = GruntCountFor(setup, cells);
            if (want <= 0) return 0;
            int hand = 0, handGuns = 0;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Pest) continue;
                hand++;
                if (u.Gun != null) handGuns++;
            }
            if (hand == 0) return 0;
            int anchor = 0;
            RoomMemory mem = setup.Memory;
            if (setup.GruntAnchor >= 0) { anchor = setup.GruntAnchor; want = Math.Min(want, setup.GruntLimit); }

            else if (mem != null && mem.GruntWant >= 0) { anchor = mem.GruntAnchor; want = mem.GruntWant; }
            else if (setup.Core && setup.Objective != RoomObjective.Clear)
            {
                if (!SearchGrunts(setup, ref want, ref anchor)) want = 0;
            }
            else return PlaceGruntsAt(setup, want, GruntGuns(setup, want, hand, handGuns), 0);
            _gruntWant = want;
            _gruntAnchor = anchor;
            if (want <= 0) return 0;
            return PlaceGruntsAt(setup, want, GruntGuns(setup, want, hand, handGuns), anchor);
        }

        private static int GruntGuns(RoomSetup setup, int want, int hand, int handGuns)
        {
            return setup.SiteId != Sites.ScavId ? (want * handGuns + hand / 2) / hand : 0;
        }





        private bool SearchGrunts(RoomSetup setup, ref int want, ref int anchor)
        {
            RulesConfig still = Cfg.Clone();
            still.MaxRounds = 0;
            still.LookTurnChance = 0;
            still.Stealth = false;
            int trials = 0;

            if (!TrySneak(setup, still, 0, 0, 0)) return true;
            for (int n = want; n >= 1 && trials < GruntSneakTrials; n--)
                for (int a = 0; a < 3 && trials < GruntSneakTrials; a++)
                {
                    trials++;
                    if (TrySneak(setup, still, n, a, n)) { want = n; anchor = a; return true; }
                }
            return false;
        }


        private static bool TrySneak(RoomSetup setup, RulesConfig still, int limit, int anchor, int need)
        {
            RoomSetup t = setup.Clone();
            t.GruntAnchor = anchor; t.GruntLimit = limit;
            t.Memory = null;
            t.Loadout = new Loadout { Left = HeldItem.Of(Weapons.Melee("pipe_weapon", WeaponClass.Blunt, still)), Worn = new[] { ArmorDefs.New(ArmorDefs.Lining, still) } };
            Battle b;
            try { b = new Battle(t, still, 1); }
            catch (Exception) { return false; }
            if (b.GruntsPlaced < need) return false;
            return LayoutRules.SneakPath(b, RoomBudget.SneakRounds, RoomBudget.SneakStates, out _, out _);
        }

        private int PlaceGruntsAt(RoomSetup setup, int want, int wantGuns, int anchor)
        {
            int[] fromEntry = Grid.Flood(Entry, p => AlarmBlocks(p) || ClosedDoorAt(p), 9999, null);
            var cands = new List<int>();
            for (int i = 0; i < Grid.Count; i++)
            {
                Pos c = Grid.At(i);
                if (fromEntry[i] < 2 || !Grid.Walkable(c) || IsOccupied(c) || c == Entry || (HasExit && c == Exit)) continue;
                cands.Add(i);
            }
            cands.Sort((a, b) => fromEntry[b] != fromEntry[a] ? fromEntry[b].CompareTo(fromEntry[a]) : a.CompareTo(b));

            var placed = new List<Unit>();
            Dir look = Dir.Left;
            int skip = anchor;
            for (int k = 0; k < want; k++)
            {
                int pick = -1;
                if (placed.Count > 0)
                    foreach (int i in cands)
                    {
                        Pos c = Grid.At(i);
                        if (IsOccupied(c) || CrowdedGrunt(c)) continue;
                        bool near = false;
                        foreach (Unit g in placed) if (Math.Abs(g.Pos.X - c.X) <= 1 && Math.Abs(g.Pos.Y - c.Y) <= 1) near = true;
                        if (near) { pick = i; break; }
                    }
                if (pick < 0)
                    foreach (int i in cands)
                    {
                        Pos c = Grid.At(i);
                        if (IsOccupied(c) || CrowdedGrunt(c)) continue;
                        if (placed.Count == 0 && skip-- > 0) continue;
                        pick = i;
                        break;
                    }
                if (pick < 0) break;
                Pos at = Grid.At(pick);
                if (placed.Count == 0) look = DirUtil.Toward(at, Entry, Dir.Left);
                bool gun = k >= want - wantGuns;
                Unit u = MakeGrunt(setup.SiteId, _nextId++, at, gun, k);
                u.Facing = look;
                Units.Add(u);
                placed.Add(u);
            }
            return placed.Count;
        }





        private void ApplyGruntLoot()
        {
            int grunts = 0, rest = 0;
            foreach (Unit u in Units)
            {
                if (u.IsAlly || u.Pest) continue;
                if (IsGrunt(u)) grunts++; else rest++;
            }
            if (grunts == 0 || rest == 0) return;
            int pct = Math.Max(1, 100 * rest / (rest + grunts));
            foreach (Unit u in Units) if (!u.IsAlly && !u.Pest) u.LootPct = pct;
        }


        private Unit MakeGrunt(string siteId, int id, Pos at, bool gun, int index)
        {
            Unit u = BuildGrunt(siteId, id, at, gun, index);
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Shotgun) u = BuildGrunt(siteId, id, at, false, index);
            bool armed = u.Gun != null;
            int hp = siteId == Sites.ScavId ? Cfg.GruntHpCamp
                : siteId == Sites.UpperId ? (armed ? Cfg.GruntHpUpperGun : Cfg.GruntHpUpperMelee)
                : (armed ? Cfg.GruntHpDenGun : Cfg.GruntHpDenMelee);
            var rng = new Rng(Placements.Mix(GunSeedFor(id), 0x4752554E54UL));
            hp += (rng.Next(3) - 1) * Cfg.GruntHpSwing;
            u.MaxHp = u.Hp = Math.Max(1, hp);
            u.Tier = -1;
            return u;
        }

        private Unit BuildGrunt(string siteId, int id, Pos at, bool gun, int index)
        {
            if (siteId == Sites.CartelId) return Cartel.Soldier(id, at, Cfg, gun, _rng, GunSeedFor(id), Firepower);
            if (siteId == Sites.UpperId)
            {
                char[] guns = { Merc.PistolChar, Merc.SmgChar, Merc.RifleChar };
                char ch = gun ? guns[(int)(GunSeedFor(id) % (ulong)guns.Length)] : Merc.MeleeChar;
                return Merc.Soldier(id, at, Cfg, ch, _rng, GunSeedFor(id), 0);
            }
            if (siteId == Sites.DenId) return gun ? DenGunThief(id, at, Enemies.Nestfire(Cfg)) : (index % 2 == 0 ? Enemies.Thief(id, at, Cfg) : Enemies.KnifeThief(id, at, Cfg));
            return Enemies.Scavenger(id, at, Cfg, false);
        }


        private bool CrowdedGrunt(Pos c)
        {
            foreach (Unit u in Units)
                if (!u.Down && !IsGrunt(u) && Math.Abs(u.Pos.X - c.X) <= 1 && Math.Abs(u.Pos.Y - c.Y) <= 1) return true;
            if (Math.Abs(Entry.X - c.X) <= 1 && Math.Abs(Entry.Y - c.Y) <= 1) return true;
            if (HasExit && Math.Abs(Exit.X - c.X) <= 1 && Math.Abs(Exit.Y - c.Y) <= 1) return true;
            if (Alarm != null && Math.Abs(Alarm.Cell.X - c.X) <= 1 && Math.Abs(Alarm.Cell.Y - c.Y) <= 1) return true;
            foreach (ShutterSwitch s in Switches) if (Math.Abs(s.Pos.X - c.X) <= 1 && Math.Abs(s.Pos.Y - c.Y) <= 1) return true;
            return false;
        }
    }
}
