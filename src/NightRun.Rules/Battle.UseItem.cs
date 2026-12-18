using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public enum CarryKind { None = 0, Bandage = 1, Oxymo = 2, Nudka = 3, Energy = 4, Flash = 5 }


    public static class MercZones
    {
        public const int None = 0, Lobby = 1, Med = 2, Sec = 3, Eng = 4, Ser = 5, ChaserFast = 6, ChaserSlow = 7, Gate = 8;



        public static CarryKind[] Carries(int zone)
        {
            switch (zone)
            {
                case Lobby: return new[] { CarryKind.Nudka };
                case Med: return new[] { CarryKind.Bandage, CarryKind.Oxymo };
                case Sec: return new[] { CarryKind.Flash, CarryKind.Bandage };
                case Eng: return new[] { CarryKind.Energy, CarryKind.Nudka };
                case Ser: return new[] { CarryKind.Nudka, CarryKind.Energy };
                case ChaserFast: return new[] { CarryKind.Energy };
                case ChaserSlow: return new[] { CarryKind.Oxymo };
                case Gate: return new[] { CarryKind.Flash, CarryKind.Bandage };
            }
            return new CarryKind[0];
        }


        public static int OfTheme(string theme)
        {
            if (theme == UpperStorage.ThemeLobby) return Lobby;
            if (theme == UpperStorage.ThemeMed || theme == UpperStorage.ThemeMedOut) return Med;
            if (theme == UpperStorage.ThemeSec || theme == UpperStorage.ThemeSecOut) return Sec;
            if (theme == UpperStorage.ThemeEng || theme == UpperStorage.ThemeEngOut) return Eng;
            if (theme == UpperStorage.ThemeSer || theme == UpperStorage.ThemeSerOut) return Ser;
            return None;
        }


        public static string ItemId(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Bandage: return "hemostatic_bandage_item";
                case CarryKind.Oxymo: return "pink_injector";
                case CarryKind.Nudka: return "nudka";
                case CarryKind.Energy: return Abilities.EnergyDrinkId;
                case CarryKind.Flash: return "flashbang_grenade";
            }
            return null;
        }


        public static string IdOf(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Bandage: return "bandage";
                case CarryKind.Oxymo: return "oxymo";
                case CarryKind.Nudka: return "nudka";
                case CarryKind.Energy: return "energy";
                case CarryKind.Flash: return "flash";
            }
            return "none";
        }
    }

    public sealed partial class Battle
    {

        public int MercZone;


        public CarryKind CarryOf(Unit u)
        {
            if (u == null || u.IsAlly || u.Def == null || u.Def.Family != EnemyFamily.Merc) return CarryKind.None;
            if (IsCaptain(u)) return CarryKind.None;
            CarryKind[] list = MercZones.Carries(MercZone);
            if (list.Length == 0) return CarryKind.None;
            ulong h = Placements.Mix(GunSeedFor(u.Id), 0x434152525955UL);
            return list[(int)(h % (ulong)list.Length)];
        }


        public CarryKind CarryLeft(Unit u)
        {
            CarryKind k = CarryOf(u);
            return k != CarryKind.None && (u.Cards == null || !u.Cards.CarryUsed) ? k : CarryKind.None;
        }

        private bool UseCardAllowed(Unit u, CarryKind k, Unit p)
        {
            switch (k)
            {
                case CarryKind.Bandage:
                    if (u.Dressing != null && u.Dressing.Wrapped) return false;
                    return u.Bleeding || u.Hp * 100 <= u.MaxHp * Cfg.UseBandageHpPct;
                case CarryKind.Oxymo: return u.Pain >= Cfg.UseOxymoPain;
                case CarryKind.Nudka: return u.Pain >= Cfg.UseNudkaPain && !(u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.IsGun && u.Gun.Loaded > 0);
                case CarryKind.Energy: return Cheb(u.Pos, p.Pos) >= Cfg.UseEnergyDist;
                case CarryKind.Flash:
                    return Cheb(u.Pos, p.Pos) >= 2 && Cheb(u.Pos, p.Pos) <= Cfg.UseFlashRange && CanSee(u.Pos, p.Pos) && Throwables.Of(ItemKind.Flashbang) != null;
            }
            return false;
        }


        private bool UseItemUsable(Unit u)
        {
            CarryKind k = CarryLeft(u);
            if (k == CarryKind.None) return false;
            return UseCardAllowed(u, k, TargetFor(u));
        }


        private void ApplyUseItem(Unit u, CardKind k, CardDef c, HashSet<int> claimed)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            CarryKind ck = CarryLeft(u);
            if (ck == CarryKind.Flash)
            {
                u.Intent = new Intent { Kind = IntentKind.Zone, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = u.Pos };
                s.WindUpAt = p.Pos;
                u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
                claimed.Add(Grid.Index(u.Pos));
                return;
            }
            Pos spot;
            RelocateSpot(u, p.Pos, UseMove(u, c), out spot);
            u.Intent = new Intent { Kind = IntentKind.Relocate, Card = k, From = u.Pos, PlanAt = p.Pos, HasPlanAt = true, TargetId = p.Id, Dest = spot };
            claimed.Add(Grid.Index(spot));
        }

        private int UseMove(Unit u, CardDef c) { return Math.Min(Cfg.UseItemMove, CardMove(u, c)); }


        private List<Pos> UseItemCells(Unit u)
        {
            var l = new List<Pos>();
            if (CarryLeft(u) != CarryKind.Flash) return l;
            Pos center = u.Cards != null ? u.Cards.WindUpAt : u.Pos;
            foreach (Pos q in Square(center, 1)) l.Add(q);
            return l;
        }


        private void ActUseItem(Unit u, CardDef c)
        {
            Unit p = TargetFor(u);
            CardState s = CardsOf(u);
            CarryKind ck = CarryLeft(u);
            if (ck == CarryKind.None) return;
            if (ck == CarryKind.Flash)
            {
                Pos center = s.WindUpAt;
                ThrowableDef def = Throwables.Of(ItemKind.Flashbang);
                u.Facing = DirUtil.Toward(u.Pos, center, u.Facing);
                if (def == null || !Grid.InBounds(center) || !Grid.Within(u.Pos, center, Cfg.ThrowRange) || (center != u.Pos && !Grid.LineOfSight(u.Pos, center, ClosedDoorAt)))
                {
                    Emit(EventType.EnemyThrowVoid, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, center);
                    return;
                }
                s.CarryUsed = true;
                Emit(EventType.EnemyThrown, u.Id, 0, (int)ItemKind.Flashbang, u.Pos, center);
                RunThrow(def, u, center);
                return;
            }
            EnemyMoveToward(u, u.Intent.Dest, UseMove(u, c));
            if (u.Down || IsOver) return;
            u.Facing = DirUtil.Toward(u.Pos, p.Pos, u.Facing);
            if (!UseCardAllowed(u, ck, p) && ck != CarryKind.Energy) { return; }
            s.CarryUsed = true;
            switch (ck)
            {
                case CarryKind.Bandage:
                {
                    int before = TempOf(u);
                    u.Bleeding = false;
                    u.Dressing = Dressing.Apply(u.Dressing, Cfg.UseBandageTemp, 0, false);
                    Emit(EventType.Dressed, u.Id, before, TempOf(u) - before, u.Pos, u.Pos);
                    break;
                }
                case CarryKind.Oxymo:
                    u.Pain = Math.Max(0, u.Pain - Cfg.UseOxymoCut);
                    s.NumbUntil = Math.Max(s.NumbUntil, Round + Math.Max(1, Cfg.UseOxymoRounds));
                    break;
                case CarryKind.Nudka:
                    u.Pain = Math.Max(0, u.Pain - Cfg.UseNudkaCut);
                    s.Nudka = true;
                    break;
                case CarryKind.Energy:
                    s.EnergyUntil = Round + Math.Max(1, Cfg.UseEnergyRounds);
                    break;
            }
            Emit(EventType.HardCardFx, u.Id, (int)ck, (int)CardKind.UseItem, u.Pos, u.Pos);
        }


        private int EnergyBonus(Unit u, CardDef c)
        {
            return u.Cards != null && u.Cards.EnergyUntil >= Round && Round > 0 && c.Move > 0 && c.Mode != CardMode.Flee ? Cfg.UseEnergyCells : 0;
        }


        private bool NudkaOn(Unit u, CardDef c) { return u.Cards != null && u.Cards.Nudka && c != null && !c.IsGun; }


        private void CarryDrops(List<ItemDrop> list)
        {
            foreach (Unit u in Units)
            {
                if (u.IsAlly || (!u.Down && !u.Panicked)) continue;
                CarryKind k = CarryLeft(u);
                if (k == CarryKind.None || !LeavesItem(u, 0x434152525944524FUL)) continue;
                list.Add(new ItemDrop { UnitId = u.Id, Item = k == CarryKind.Flash ? ItemKind.Flashbang : ItemKind.BasicBandage, ItemId = MercZones.ItemId(k), Carry = k });
            }
        }
    }
}
