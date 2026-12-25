using System;
using System.Collections.Generic;

namespace NightRun.Rules
{



    public enum WaterGrade { Pure = 0, HighQuality = 1, Base = 2, Ghost = 3, Rust = 4, Gutter = 5 }

    public static class WaterGrades
    {




        public static WaterGrade OfPurity(int purity)
        {
            if (purity >= 9990) return WaterGrade.Pure;
            if (purity >= 9900) return WaterGrade.HighQuality;
            if (purity >= 9800) return WaterGrade.Base;
            if (purity >= 9600) return WaterGrade.Ghost;
            if (purity >= 9000) return WaterGrade.Rust;
            return WaterGrade.Gutter;
        }


        public static string Name(WaterGrade g)
        {
            switch (g)
            {
                case WaterGrade.Pure: return Loc.T("nightrun.term.water_pure");
                case WaterGrade.HighQuality: return Loc.T("nightrun.term.water_high_quality");
                case WaterGrade.Base: return Loc.T("nightrun.term.water_base");
                case WaterGrade.Ghost: return Loc.T("nightrun.term.water_ghost");
                case WaterGrade.Rust: return Loc.T("nightrun.term.water_rust");
                default: return Loc.T("nightrun.term.water_gutter");
            }
        }


        public static bool Visible(WaterGrade g) { return g >= WaterGrade.Rust; }


        public static int GainPct(WaterGrade g, RulesConfig c) { return g <= WaterGrade.Ghost ? 100 : g == WaterGrade.Rust ? c.RustWaterGainPct : 0; }


        public static int SickChance(WaterGrade g, RulesConfig c) { return Harm.Typical(g).SickChance(c); }


        public static int HpLoss(WaterGrade g, RulesConfig c, int drunkMl) { return Harm.Typical(g).HpLoss(c, drunkMl); }


        public static bool Poisons(WaterGrade g, RulesConfig c, int drunkMl) { return Harm.Typical(g).Poisons(c, drunkMl); }
    }







    public struct Harm
    {
        public bool Set;
        public int MicrobeUl, ToxicUl, AlcoholUl, TotalUl;

        public static Harm Of(Mixture m)
        {
            var h = new Harm { Set = true };
            if (m == null) return h;
            h.TotalUl = m.TotalUl;

            h.MicrobeUl = m.Ul("microbe") + m.Ul("catalytic_culture");
            h.ToxicUl = m.Ul("chemical_contaminant") + m.Ul("heavy_metal") + m.Ul("saltpeter") + (int)(m.Ul("black_powder") * 3L / 4)
                + Math.Max(0, m.Ul("chlorine") - (int)((long)h.TotalUl * ChlorineSafeBp / 10000));
            h.AlcoholUl = m.Ul("alcohol");
            h.Laxative = m.Ul("sulfur") > 0 || m.Ul("black_powder") > 0;
            return h;
        }


        public const int ChlorineSafeBp = 200;

        public bool Laxative;





        public static Harm Typical(WaterGrade g)
        {
            int mic, tox;
            switch (g)
            {
                case WaterGrade.Pure: mic = 0; tox = 0; break;
                case WaterGrade.HighQuality: mic = 8; tox = 20; break;
                case WaterGrade.Base: mic = 15; tox = 60; break;
                case WaterGrade.Ghost: mic = 45; tox = 120; break;
                case WaterGrade.Rust: mic = 100; tox = 250; break;
                default: mic = 300; tox = 900; break;
            }
            return new Harm { Set = true, MicrobeUl = mic, ToxicUl = tox, TotalUl = 10000 };
        }


        private bool AtLeast(int part, int bp) { return TotalUl > 0 && part * 10000L >= (long)bp * TotalUl; }


        public int MicrobeBp { get { return TotalUl > 0 ? (int)(MicrobeUl * 10000L / TotalUl) : 0; } }
        public int ToxicBp { get { return TotalUl > 0 ? (int)(ToxicUl * 10000L / TotalUl) : 0; } }


        public bool Sterile(RulesConfig c) { return AtLeast(AlcoholUl, c.SterileAlcoholBp); }


        public int SickChance(RulesConfig c)
        {
            if (Laxative) return 100;
            if (Sterile(c)) return 0;
            if (AtLeast(MicrobeUl, c.SickSureMicrobeBp)) return 100;
            if (AtLeast(MicrobeUl, c.SickMicrobeBp)) return c.GhostSickChance;
            return 0;
        }





        public bool ToxicEnough(RulesConfig c, int drunkMl) { return TotalUl > 0 && drunkMl > 0 && (long)ToxicUl * drunkMl >= (long)c.ToxicMinMl * TotalUl; }


        public int HpLoss(RulesConfig c, int drunkMl) { return AtLeast(ToxicUl, c.ToxicHpLossBp) && ToxicEnough(c, drunkMl) ? c.RustHpLoss : 0; }


        public bool Poisons(RulesConfig c, int drunkMl) { return AtLeast(ToxicUl, c.ToxicPoisonBp) && ToxicEnough(c, drunkMl); }
    }


    public struct DrinkResult
    {
        public int Ml;
        public int Gained;
        public int HpLost;
        public bool GotSick;
        public bool WasSick;
        public bool GotPoisoned;
        public int SickChance;
        public WaterGrade Grade;
    }







    public sealed class Needs
    {
        public int Fed;
        public int Water;

        public bool Sick;

        public bool Poisoned;




        public int AppetiteRooms;





        public bool Chewing;

        public int SparingRooms, LuckRooms;

        public int NextHeal;

        public static Needs Start(RulesConfig c) { return new Needs { Fed = c.FedStart, Water = c.WaterStart }; }




        public static bool OnAt(int tier, bool denSeen, RulesConfig c) { return denSeen || tier >= c.NeedsFromTier; }

        public static bool OnAt(int tier, RulesConfig c) { return OnAt(tier, false, c); }

        public Needs Clone() { return (Needs)MemberwiseClone(); }





        public static Needs BeforeDeparture(Needs pre, RulesConfig c) { return pre ?? Start(c); }





        public static Needs Depart(Needs pre, int tier, RulesConfig c) { return Depart(pre, OnAt(tier, c), c); }

        public static Needs Depart(Needs pre, bool on, RulesConfig c)
        {
            if (!on) return null;
            return pre != null ? pre.Clone() : Start(c);
        }

        public bool Hungry(RulesConfig c) { return Fed > 0 && Fed < c.HungryBelow; }
        public bool Starving { get { return Fed <= 0; } }
        public bool Thirsty(RulesConfig c) { return Water > 0 && Water < c.ThirstyBelow; }
        public bool Dehydrated { get { return Water <= 0; } }


        public bool AppetiteSuppressed { get { return AppetiteRooms > 0; } }




        public int ScaledFed(int baseAmount, RulesConfig c)
        {
            int chew = Chewing ? c.ZeroChewSlotFedPct : 100;
            if (SparingRooms <= 0) return baseAmount * chew / 100;
            return (baseAmount * chew * (100 - c.SparingPct) + 5000) / 10000;
        }


        public int RoomWater(RulesConfig c) { return SparingRooms > 0 ? (c.WaterPerRoom * (100 - c.SparingPct) + 50) / 100 : c.WaterPerRoom; }


        public int RoomFed(RulesConfig c) { return ScaledFed(c.FedPerRoom, c); }


        public int RoundFed(RulesConfig c) { return ScaledFed(c.FedPerRound, c); }

        public int HungerPenalty(RulesConfig c) { return AppetiteSuppressed ? 0 : Starving ? c.StarvingHitPenalty : Hungry(c) ? c.HungryHitPenalty : 0; }
        public int ThirstPenalty(RulesConfig c) { return Dehydrated ? c.DehydratedHitPenalty : Thirsty(c) ? c.ThirstyHitPenalty : 0; }
        public int SickPenalty(RulesConfig c) { return Sick ? c.SickHitPenalty : 0; }


        public int HitPenalty(RulesConfig c) { return HungerPenalty(c) + ThirstPenalty(c) + SickPenalty(c); }


        public int ApLoss(RulesConfig c) { return Starving && !AppetiteSuppressed ? c.StarvingApLoss : 0; }





        public bool CanSuppress(RulesConfig c, out string why)
        {
            why = null;

            if (AppetiteRooms >= c.ZeroChewRooms) { why = "already"; return false; }
            return true;
        }


        public void SuppressAppetite(RulesConfig c) { AppetiteRooms = c.ZeroChewRooms; }


        public void LeaveRoom()
        {
            if (AppetiteRooms > 0) AppetiteRooms--;
            if (SparingRooms > 0) SparingRooms--;
            if (LuckRooms > 0) LuckRooms--;
        }





        public List<KeyValuePair<string, int>> States(RulesConfig c)
        {
            var list = new List<KeyValuePair<string, int>>();

            if (AppetiteSuppressed) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_appetite"), 0));
            else if (Starving) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_starving"), c.StarvingHitPenalty));
            else if (Hungry(c)) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_hungry"), c.HungryHitPenalty));
            if (Dehydrated) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_dehydrated"), c.DehydratedHitPenalty));
            else if (Thirsty(c)) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_thirsty"), c.ThirstyHitPenalty));
            if (Sick) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_sick"), c.SickHitPenalty));
            if (Poisoned) list.Add(new KeyValuePair<string, int>(Loc.T("nightrun.term.state_poisoned"), 0));
            return list;
        }





        public int EnterRoom(RulesConfig c)
        {
            Fed = Math.Max(0, Fed - RoomFed(c));
            Water = Math.Max(0, Water - RoomWater(c));
            int hp = 0;
            if (Dehydrated) hp += c.DehydratedHpPerRoom;
            if (Poisoned) hp += c.PoisonHpPerRoom;
            return hp;
        }





        public void Toll(int fed, int water, out int fedSpent, out int waterSpent)
        {
            int f0 = Fed, w0 = Water;
            Fed = Math.Max(0, Fed - Math.Max(0, fed));
            Water = Math.Max(0, Water - Math.Max(0, water));
            fedSpent = f0 - Fed;
            waterSpent = w0 - Water;
        }


        public void RoundPassed(RulesConfig c) { Fed = Math.Max(0, Fed - RoundFed(c)); }


        public bool CanEat(int kcal, RulesConfig c, out string why, bool anyway = false)
        {
            why = null;
            if (kcal <= 0) { why = "nokcal"; return false; }
            if (Fed >= c.FedMax && !anyway) { why = "full"; return false; }
            return true;
        }

        public int Eat(int kcal, RulesConfig c)
        {
            int before = Fed;
            Fed = Math.Min(c.FedMax, Fed + Math.Max(0, kcal));
            return Fed - before;
        }






        public int DrinkMl(int available, WaterGrade g, bool whole, RulesConfig c, bool chilled = false, bool anyway = false)
        {
            int need = c.WaterMax - Water;
            if (need <= 0 && !anyway) return 0;
            if (whole) return available > 0 ? available : c.PremiumWaterMl;
            if (available <= 0) return 0;
            if (anyway) return available;
            int pct = GainPct(g, c) * (chilled ? c.ChilledWaterPct : 100) / 100;
            int want = pct > 0 ? (need * 100 + pct - 1) / pct : need;
            return Math.Min(available, want);
        }

        private static int GainPct(WaterGrade g, RulesConfig c) { return WaterGrades.GainPct(g, c); }


        public bool CanDrink(int available, WaterGrade g, bool whole, RulesConfig c, out string why, bool anyway = false)
        {
            why = null;
            if (Water >= c.WaterMax && !anyway) { why = "full"; return false; }
            if (!whole && available <= 0) { why = "empty"; return false; }
            return true;
        }






        public DrinkResult Drink(int available, WaterGrade g, bool whole, RulesConfig c, Rng rng, Harm h = default(Harm), bool immune = false, bool chilled = false, bool noPoison = false, bool anyway = false)
        {
            var r = new DrinkResult { Grade = whole ? WaterGrade.Pure : g };
            r.Ml = DrinkMl(available, r.Grade, whole, c, chilled, anyway);
            if (r.Ml <= 0) return r;
            int gain = whole ? r.Ml : r.Ml * GainPct(r.Grade, c) / 100;
            if (chilled) gain = gain * c.ChilledWaterPct / 100;
            After(ref r, gain, whole ? Harm.Typical(WaterGrade.Pure) : h.Set ? h : Harm.Typical(r.Grade), c, rng, immune, r.Ml, noPoison);
            return r;
        }





        public DrinkResult TakeWater(int ml, WaterGrade g, RulesConfig c, Rng rng, Harm h = default(Harm), bool immune = false, int drunkMl = 0, bool chilled = false, bool noPoison = false)
        {
            var r = new DrinkResult { Grade = g, Ml = ml };
            if (ml <= 0) return r;
            int gain = WaterGain(ml, g, chilled, c);
            After(ref r, gain, h.Set ? h : Harm.Typical(g), c, rng, immune, drunkMl > 0 ? drunkMl : ml, noPoison);
            return r;
        }


        public int WaterGain(int ml, WaterGrade g, bool chilled, RulesConfig c)
        {
            int gain = ml * GainPct(g, c) / 100;
            return chilled ? gain * c.ChilledWaterPct / 100 : gain;
        }


        private void After(ref DrinkResult r, int gain, Harm h, RulesConfig c, Rng rng, bool immune, int drunkMl, bool noPoison)
        {
            int before = Water;
            Water = Math.Min(c.WaterMax, Water + gain);
            r.Gained = Water - before;
            r.WasSick = Sick;
            int chance = immune ? 0 : h.SickChance(c);
            r.SickChance = chance;
            if (!Sick && chance > 0)
            {
                bool won = chance >= 100 || rng.Percent(chance);
#if !NR_RELEASE
                DevTape.Roll(null, TapeKind.Sick, chance, 100, won);
#endif
                if (won) { Sick = true; r.GotSick = true; }
            }
            r.HpLost = h.HpLoss(c, drunkMl);
            if (!noPoison && h.Poisons(c, drunkMl) && !Poisoned) { Poisoned = true; r.GotPoisoned = true; }
        }


        public bool Cure(bool dry)
        {
            if (!Sick) return false;
            if (!dry) Sick = false;
            return true;
        }
    }
}
