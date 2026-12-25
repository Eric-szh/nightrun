using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public enum Habit { Alcohol = 0, Nicotine = 1, Narcotic = 2 }


    public struct LiquidPart
    {
        public string Id;
        public int Ul;
        public double Lethality;
        public double Euphoria;
    }





    public sealed class Mixture
    {

        public static readonly string[] WaterParts = { "water", "organic_waste", "microbe", "physical_contaminant", "chemical_contaminant", "mineral", "heavy_metal", "chlorine", "microplastic" };

        public readonly List<LiquidPart> Parts = new List<LiquidPart>();

        public Mixture Add(string id, int ul, double lethality = 0, double euphoria = 0)
        {
            if (ul > 0) Parts.Add(new LiquidPart { Id = id, Ul = ul, Lethality = lethality, Euphoria = euphoria });
            return this;
        }

        public int Ul(string id)
        {
            int n = 0;
            foreach (LiquidPart p in Parts) if (p.Id == id) n += p.Ul;
            return n;
        }

        public int TotalUl { get { int n = 0; foreach (LiquidPart p in Parts) n += p.Ul; return n; } }
        public int TotalMl { get { return TotalUl / 1000; } }
        public int WaterUl { get { return Ul("water"); } }

        public static bool IsWaterPart(string id) { return Array.IndexOf(WaterParts, id) >= 0; }


        public int ImpurityUl { get { int n = 0; foreach (LiquidPart p in Parts) if (p.Id != "water" && IsWaterPart(p.Id)) n += p.Ul; return n; } }


        public bool OnlyWater { get { foreach (LiquidPart p in Parts) if (!IsWaterPart(p.Id)) return false; return true; } }





        public int WaterPurity
        {
            get
            {
                long w = WaterUl, all = w + ImpurityUl;
                return all > 0 ? (int)(w * 10000 / all) : 0;
            }
        }

        public WaterGrade WaterGrade { get { return WaterGrades.OfPurity(WaterPurity); } }


        public int Lethal { get { double s = 0; foreach (LiquidPart p in Parts) s += p.Ul * p.Lethality; return (int)Math.Floor(s + 1e-6); } }


        public int Euphoria { get { double s = 0; foreach (LiquidPart p in Parts) s += p.Ul * p.Euphoria; return (int)Math.Floor(s + 1e-6); } }




        public Mixture Portion(int ml)
        {
            var m = new Mixture();
            int total = TotalUl;
            if (total <= 0 || ml <= 0) return m;
            if (ml >= TotalMl) { m.Parts.AddRange(Parts); return m; }
            long take = ml * 1000L;
            foreach (LiquidPart p in Parts)
            {
                int ul = (int)(p.Ul * take / total);
                if (ul > 0) m.Parts.Add(new LiquidPart { Id = p.Id, Ul = ul, Lethality = p.Lethality, Euphoria = p.Euphoria });
            }
            return m;
        }
    }





    public sealed class Dose
    {
        public ItemKind Item;

        public int Ml;
        public bool Emptied;

        public int Alcohol, Nicotine;

        public int Booze, Smoke;




        public int DreamDust, Fanta, Oxymo, Nomore, Caffeine;

        public bool CaffeineClean;

        public int Bonus;

        public bool Void;


        public Dose WithoutCaffeine() { var d = (Dose)MemberwiseClone(); d.Caffeine = 0; return d; }

        public int Kcal;

        public int Lethal, Euphoria;

        public int WaterMl;
        public WaterGrade Grade;

        public Harm Harm;

        public FoodFx Fx;
        public int SynapseUl;
        public bool Charcoal, ImmuneSerum, Steroid;


        public int Dep(Habit h, RulesConfig c)
        {
            switch (h)
            {
                case Habit.Alcohol: return Alcohol;
                case Habit.Nicotine: return Nicotine;
                default: return (DreamDust > 0 ? c.DreamDustLevel : 0) + (Fanta > 0 ? c.FantaLevel : 0) + (Oxymo > 0 ? c.OxymoLevel : 0);
            }
        }
    }


    public struct IntakeResult
    {
        public bool Done;
        public int Relief;
        public bool Cleared;
        public bool Void;
        public int HitAdded;
        public int LockRounds;
        public bool LockRoom;
        public int Daze;
        public bool Hold;
        public int Over;
        public int OverdoseHp;
        public int KcalGained;
        public DrinkResult Water;
        public FxResult Fx;
        public bool Cured;
        public bool Toxic;
        public bool Lethal;
        public bool GotPoisoned;
        public bool Down;
        public bool Revived;
    }





    public sealed class Intake
    {

        public int RoomBooze, NextBooze;

        public int RoomSmoke, NextSmoke;

        public int LockRounds;

        public bool LockRoom, NextLockRoom;

        public int Daze, NextDaze;

        public bool Poisoned;

        public int MildPoison;

        public bool BlueBlood;

        public int ImmuneRooms;
        public bool Immune { get { return ImmuneRooms != 0; } }


        public int SerumRooms, SteroidRooms;


        public void Immunize(int actual)
        {
            if (actual == 0) ImmuneRooms = -1;
            else if (actual == 2 && ImmuneRooms == 0) ImmuneRooms = 1;
        }


        public void ImmunePass()
        {
            if (ImmuneRooms > 0) ImmuneRooms--;
            if (SerumRooms > 0) SerumRooms--;
            if (SteroidRooms > 0) SteroidRooms--;
        }


        public bool NaloxoneUseful
        {
            get
            {
                return MildPoison > 0 || RoomBooze > 0 || NextBooze > 0 || DreamLayers > 0 || NextDreamLayers > 0 || FantaLayers > 0 || NextFantaLayers > 0
                    || OxymoLayers > 0 || NextOxymoLayers > 0 || CaffeineLayers > 0 || LockRounds > 0 || LockRoom || NextLockRoom || FantaHoldUntil > 0 || NextFantaHold > 0;
            }
        }


        public void Naloxone(RulesConfig c)
        {
            MildPoison = 0; RoomBooze = 0; NextBooze = 0;
            DreamLayers = 0; DreamUntil = 0; NextDreamLayers = 0; NextDreamUntil = 0;
            FantaLayers = 0; FantaUntil = 0; NextFantaLayers = 0; NextFantaUntil = 0;
            OxymoLayers = 0; NextOxymoLayers = 0; LockRounds = 0; LockRoom = false; NextLockRoom = false;
            FantaHoldUntil = 0; NextFantaHold = 0;
            CaffeineLayers = 0; CaffeineUntil = 0;
            Recount(c);
        }


        public int DreamLayers, DreamUntil, FantaLayers, FantaUntil, CaffeineLayers, CaffeineUntil;

        public int OxymoLayers;
        public int NextDreamLayers, NextDreamUntil, NextFantaLayers, NextFantaUntil, NextOxymoLayers;

        public int FantaHoldUntil, NextFantaHold;


        public int BoozeHit(RulesConfig c) { return RoomBooze * c.AlcoholHitPerLayer; }

        public bool PainLocked { get { return LockRounds > 0 || LockRoom; } }


        public bool Numb { get { return OxymoLayers > 0 && LockRounds > 0; } }


        public int NumbCut(RulesConfig c) { return Numb ? OxymoLayers * c.OxymoNumbCut : 0; }


        public int MoveBonus(RulesConfig c) { return DreamLayers * c.DreamDustMoveBonus; }


        public bool Holding(int round) { return FantaHoldUntil > 0 && round <= FantaHoldUntil; }


        public void Recount(RulesConfig c)
        {
            Daze = DreamLayers * c.DazeHitMild + FantaLayers * c.DazeHitExtreme + OxymoLayers * c.DazeHitWeak;
            NextDaze = NextDreamLayers * c.DazeHitMild + NextFantaLayers * c.DazeHitExtreme + NextOxymoLayers * c.DazeHitWeak;
        }


        public bool TurnEnded(int round, RulesConfig c)
        {
            bool any = false;
            if (DreamLayers > 0 && DreamUntil <= round) { DreamLayers = 0; DreamUntil = 0; any = true; }
            if (FantaLayers > 0 && FantaUntil <= round) { FantaLayers = 0; FantaUntil = 0; any = true; }
            if (CaffeineLayers > 0 && CaffeineUntil <= round) { CaffeineLayers = 0; CaffeineUntil = 0; any = true; }
            if (any) Recount(c);
            return any;
        }


        public bool RoundPassed(RulesConfig c)
        {
            if (LockRounds <= 0) return false;
            LockRounds--;
            if (LockRounds > 0 || OxymoLayers <= 0) return false;
            OxymoLayers = 0;
            Recount(c);
            return true;
        }

        public Intake Clone() { return (Intake)MemberwiseClone(); }


        public Intake EnterRoom()
        {
            Intake n = Clone();
            n.RoomBooze = NextBooze; n.NextBooze = 0;
            n.RoomSmoke = NextSmoke; n.NextSmoke = 0;
            n.LockRoom = NextLockRoom; n.NextLockRoom = false;
            n.DreamLayers = NextDreamLayers; n.DreamUntil = NextDreamUntil; n.NextDreamLayers = 0; n.NextDreamUntil = 0;
            n.FantaLayers = NextFantaLayers; n.FantaUntil = NextFantaUntil; n.NextFantaLayers = 0; n.NextFantaUntil = 0;
            n.OxymoLayers = LockRounds > 0 ? NextOxymoLayers : 0; n.NextOxymoLayers = 0;
            n.FantaHoldUntil = NextFantaHold; n.NextFantaHold = 0;
            n.CaffeineLayers = 0; n.CaffeineUntil = 0;
            n.Daze = NextDaze; n.NextDaze = 0;
            return n;
        }


        public Intake LeaveRoom()
        {
            Intake n = Clone();
            n.RoomBooze = 0; n.RoomSmoke = 0; n.LockRoom = false; n.Daze = 0;
            n.DreamLayers = 0; n.DreamUntil = 0; n.FantaLayers = 0; n.FantaUntil = 0; n.CaffeineLayers = 0; n.CaffeineUntil = 0;
            n.OxymoLayers = 0; n.FantaHoldUntil = 0;
            n.ImmunePass();
            return n;
        }
    }






    public static class Substances
    {

        public static bool Is(ItemKind k) { return k >= ItemKind.RedBeer && k <= ItemKind.Liquid; }


        public static bool BetweenRoomsOnly(ItemKind k) { return k == ItemKind.Cigarettes; }




        public static Dose ItemDose(ItemKind k, double purity, Mixture comp, RulesConfig c)
        {
            var d = new Dose { Item = k };
            if (comp != null) { d.Lethal = comp.Lethal; d.Euphoria = comp.Euphoria; }
            switch (k)
            {
                case ItemKind.RedBeer: d.Alcohol = c.BeerLevel; d.Booze = c.BeerLayers; break;
                case ItemKind.Nudka: d.Alcohol = c.NudkaLevel; d.Booze = c.NudkaLayers; break;
                case ItemKind.Cigarettes: d.Nicotine = c.CigaretteLevel; d.Smoke = 1; break;
                case ItemKind.DreamDust: d.DreamDust = ItemLayers(purity, c.DreamDustItemUl, c.DreamDustUlPerLayer); d.Void = d.DreamDust == 0; break;
                case ItemKind.FantaPill: d.Fanta = ItemLayers(purity, c.FantaItemUl, c.FantaUlPerLayer); d.Void = d.Fanta == 0; break;
                case ItemKind.Oxymo: d.Oxymo = 1; break;
                case ItemKind.Nomore: d.Nomore = ItemLayers(purity, c.NomoreItemUl, c.NomoreUlPerLayer); d.Void = d.Nomore == 0; break;
                case ItemKind.Caffeine:
                    d.Caffeine = Math.Min(1, ItemLayers(purity, c.CaffeineItemUl, c.CaffeineUlPerLayer));
                    d.Void = d.Caffeine == 0;
                    d.CaffeineClean = !d.Void && purity >= c.CaffeineCleanPurity;
                    break;
            }
            return d;
        }


        public static int ItemLayers(double purity, int itemUl, int perLayer)
        {
            if (purity < 0) return 1;
            if (perLayer <= 0) return 0;
            long ul = (long)Math.Floor(purity * itemUl / 100.0 + 1e-6);
            return (int)(ul / perLayer);
        }


        public static bool HasDrug(Mixture m)
        {
            return m != null && (m.Ul("dream_cap_extract") > 0 || m.Ul("fanta") > 0 || m.Ul("caffeine") > 0 || m.Ul("nomore") > 0);
        }


        public static bool HasBooze(Mixture m, RulesConfig c) { return m != null && m.Ul("alcohol") >= c.AlcoholUlPerLayer; }







        public static int DrinkMl(Needs n, Mixture m, RulesConfig c, bool chilled = false, Usage use = Usage.Auto)
        {
            int total = m == null ? 0 : m.TotalMl;
            if (total <= 0) return 0;
            if (use == Usage.All) return total;
            if (use == Usage.Fill && n != null && !HasDrug(m) && !HasBooze(m, c)) return FillMl(n, m, c, total);
            if (n == null || m.WaterUl <= 0 || HasDrug(m) || HasBooze(m, c)) return total;
            int need = c.WaterMax - n.Water;
            if (need <= 0) return 0;
            int pct = WaterGrades.GainPct(m.WaterGrade, c) * (chilled ? c.ChilledWaterPct : 100) / 100;
            long wantWater = pct > 0 ? (need * 100L + pct - 1) / pct : need;
            long wantUl = (wantWater * 1000L * m.TotalUl + m.WaterUl - 1) / m.WaterUl;
            return (int)Math.Min(total, (wantUl + 999) / 1000);
        }


        private static int FillMl(Needs n, Mixture m, RulesConfig c, int total)
        {
            int need = c.FedMax - n.Fed;
            if (need <= 0) return 0;
            if (LiquidDose(m, total, c).Kcal <= need) return total;
            int lo = 1, hi = total;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (LiquidDose(m, mid, c).Kcal >= need) hi = mid; else lo = mid + 1;
            }
            return lo;
        }






        public static Dose LiquidDose(Mixture whole, int ml, RulesConfig c)
        {
            Mixture m = whole.Portion(ml);
            var d = new Dose
            {
                Item = ItemKind.Liquid, Ml = ml, Emptied = ml >= whole.TotalMl,
                Booze = m.Ul("alcohol") / c.AlcoholUlPerLayer,
                Alcohol = m.Ul("alcohol") >= c.AlcoholUlPerLayer ? (m.Ul("alcohol") + c.AlcoholUlPerLevel / 2) / c.AlcoholUlPerLevel : 0,
                Caffeine = m.Ul("caffeine") / c.CaffeineUlPerLayer,
                DreamDust = m.Ul("dream_cap_extract") / c.DreamDustUlPerLayer,
                Fanta = m.Ul("fanta") / c.FantaUlPerLayer,
                Nomore = m.Ul("nomore") / c.NomoreUlPerLayer,
                Kcal = (int)((m.Ul("starch") + m.Ul("sugar") + (long)m.Ul("protein")) * c.CarbKcalPerMl / 1000 + (long)m.Ul("fat") * c.FatKcalPer10Ml / 10000),
                Lethal = m.Lethal, Euphoria = m.Euphoria,
                WaterMl = m.WaterUl / 1000, Grade = whole.WaterGrade, Harm = Harm.Of(whole)
            };
            int protein = m.Ul("protein");
            bool charcoal = m.Ul("char") >= c.CharcoalUl;
            if (charcoal)
            {
                d.Charcoal = true;
                d.Harm.MicrobeUl /= 2; d.Harm.ToxicUl /= 2;
                d.Kcal /= 2; protein /= 2;
                d.Booze /= 2; d.Alcohol /= 2; d.Caffeine /= 2; d.DreamDust /= 2; d.Fanta /= 2; d.Nomore /= 2;
            }
            d.Fx.Sweet = m.Ul("sugar") + m.Ul("wine_extract") >= c.MixSweetMl * 1000;
            if (m.Ul("protein") >= c.MixProteinMl * 1000) d.Fx.Heal = FoodTraits.ProteinHeal((int)((long)protein * c.CarbKcalPerMl / 1000), c);
            d.Fx.Greasy = m.Ul("fat") >= c.MixFatMl * 1000;
            d.Fx.Unappetizing = charcoal || m.Ul("sulfur") > 0 || m.Ul("saltpeter") > 0 || m.Ul("black_powder") > 0;
            d.SynapseUl = m.Ul("synaprest");
            d.ImmuneSerum = m.Ul("livestock_immunity") >= c.ImmuneSerumUl;
            d.Steroid = m.Ul("livestock_steroid") >= c.SteroidUl;
            return d;
        }


        public static int FantaHoldEnd(bool inRoom, int round, RulesConfig c) { return (inRoom ? round : 1) + c.FantaHoldRounds; }


        public static int Relief(Dose d, RulesConfig c)
        {
            int r = 0;
            r += d.Booze * c.AlcoholPainPerLayer;
            r += d.Smoke * c.CigarettePainRelief;
            r += d.DreamDust * c.DreamDustPainPerLayer;
            r += d.Oxymo * c.OxymoPainRelief;
            r += d.Nomore * c.NomorePainPerLayer;
            return r;
        }


        public static int ReliefOnCut(Dose d, RulesConfig c)
        {
            return d.Booze * c.AlcoholPainPerLayer + d.Smoke * c.CigarettePainRelief + d.DreamDust * c.DreamDustPainPerLayer + d.Nomore * c.NomorePainPerLayer;
        }


        public static int OverLayers(int hanging, int add, int safe)
        {
            if (add <= 0) return 0;
            return Math.Max(0, Math.Min(add, hanging + add - safe));
        }


        public static int WouldOver(Dose d, Intake st, bool inRoom, int round, RulesConfig c)
        {
            st = st ?? new Intake();
            int n = 0;
            if (inRoom)
            {
                n += OverLayers(st.DreamUntil >= round ? st.DreamLayers : 0, d.DreamDust, c.DreamDustSafeLayers);
                n += OverLayers(st.FantaUntil >= round ? st.FantaLayers : 0, d.Fanta, c.FantaSafeLayers);
                n += OverLayers(st.LockRounds > 0 ? st.OxymoLayers : 0, d.Oxymo, c.OxymoSafeLayers);
                n += OverLayers(st.CaffeineUntil >= round ? st.CaffeineLayers : 0, d.Caffeine, c.CaffeineSafeLayers);
                n += OverLayers(st.RoomBooze, d.Booze, c.AlcoholSafeLayers);
            }
            else
            {
                n += OverLayers(st.NextDreamLayers, d.DreamDust, c.DreamDustSafeLayers);
                n += OverLayers(st.NextFantaLayers, d.Fanta, c.FantaSafeLayers);
                n += OverLayers(st.NextOxymoLayers, d.Oxymo, c.OxymoSafeLayers);
                n += OverLayers(st.NextBooze, d.Booze, c.AlcoholSafeLayers);
                n += OverLayers(st.NextSmoke, d.Smoke, c.CigaretteSafeLayers);
            }
            return n;
        }


        public static int MildPoisonHp(Intake st, RulesConfig c)
        {
            return st != null ? st.MildPoison * c.MildPoisonHpPerRoom : 0;
        }


        public static int HitPenalty(Dose d, RulesConfig c) { return d.Booze * c.AlcoholHitPerLayer; }


        public static int DazeTier(int euphoria, RulesConfig c)
        {
            if (euphoria >= c.EuphoriaExtreme) return 4;
            if (euphoria >= c.EuphoriaStrong) return 3;
            if (euphoria >= c.EuphoriaMild) return 2;
            if (euphoria >= c.EuphoriaWeak) return 1;
            return 0;
        }


        public static int DazeHit(int tier, RulesConfig c)
        {
            switch (tier)
            {
                case 1: return c.DazeHitWeak;
                case 2: return c.DazeHitMild;
                case 3: return c.DazeHitStrong;
                case 4: return c.DazeHitExtreme;
                default: return 0;
            }
        }


        public static string DazeName(int tier)
        {
            switch (tier)
            {
                case 1: return Loc.T("nightrun.term.daze_weak");
                case 2: return Loc.T("nightrun.term.daze_mild");
                case 3: return Loc.T("nightrun.term.daze_strong");
                case 4: return Loc.T("nightrun.term.daze_extreme");
                default: return "";
            }
        }






        public static IntakeResult Take(Dose d, ref int pain, Needs needs, Intake st, bool inRoom, RulesConfig c, Rng rng)
        {
            return Take(d, ref pain, needs, st, inRoom, 0, c, rng);
        }


        public static IntakeResult Take(Dose d, ref int pain, Needs needs, Intake st, bool inRoom, int round, RulesConfig c, Rng rng)
        {
            var r = new IntakeResult { Done = true, Void = d.Void };

            if (d.Charcoal)
            {
                r.Cured = st.Poisoned || (needs != null && needs.Poisoned);
                st.Poisoned = false;
                if (needs != null) needs.Poisoned = false;
            }
            if (d.ImmuneSerum) st.SerumRooms = c.ImmuneSerumRooms;
            if (d.Steroid) st.SteroidRooms = c.SteroidRooms;
            bool serum = st.SerumRooms > 0 && d.Item == ItemKind.Liquid;
            r.Over = WouldOver(d, st, inRoom, round, c);
            int until = (inRoom ? round : 1) + Math.Max(1, c.LayerRounds) - 1;
            int before = pain;
            pain = Math.Max(0, pain - Relief(d, c));
            if (d.Fanta > 0)
            {
                pain = 0;
                r.Cleared = true;
                r.LockRoom = true;
                r.Hold = true;
                int hold = FantaHoldEnd(inRoom, round, c);
                if (inRoom) { st.LockRoom = true; st.FantaHoldUntil = hold; }
                else { st.NextLockRoom = true; st.NextFantaHold = hold; }
            }
            r.Relief = before - pain;
            if (inRoom)
            {
                if (d.DreamDust > 0) { st.DreamLayers = (st.DreamUntil >= round ? st.DreamLayers : 0) + d.DreamDust; st.DreamUntil = until; }
                if (d.Fanta > 0) { st.FantaLayers = (st.FantaUntil >= round ? st.FantaLayers : 0) + d.Fanta; st.FantaUntil = until; }
                if (d.Oxymo > 0) st.OxymoLayers = (st.LockRounds > 0 ? st.OxymoLayers : 0) + d.Oxymo;
                if (d.Caffeine > 0) { st.CaffeineLayers = (st.CaffeineUntil >= round ? st.CaffeineLayers : 0) + d.Caffeine; st.CaffeineUntil = until; }
            }
            else
            {

                if (d.DreamDust > 0) { st.NextDreamLayers += d.DreamDust; st.NextDreamUntil = until; }
                if (d.Fanta > 0) { st.NextFantaLayers += d.Fanta; st.NextFantaUntil = until; }
                if (d.Oxymo > 0) st.NextOxymoLayers += d.Oxymo;
            }
            int dazeBefore = inRoom ? st.Daze : st.NextDaze;
            st.Recount(c);
            r.Daze = (inRoom ? st.Daze : st.NextDaze) - dazeBefore;
            if (r.Over > 0)
            {
                r.OverdoseHp = r.Over * c.OverdoseHpPerLayer;
                st.MildPoison++;
            }
            int hit = HitPenalty(d, c);
            if (hit > 0)
            {
                r.HitAdded = hit;
            }
            if (inRoom) st.RoomBooze += d.Booze;
            else { st.NextBooze += d.Booze; st.NextSmoke += d.Smoke; }
            if (d.Oxymo > 0)
            {
                st.LockRounds = c.OxymoLockRounds;
                r.LockRounds = c.OxymoLockRounds;
            }
            if (needs != null && d.Kcal > 0) r.KcalGained = needs.Eat(d.Kcal, c);
            if (needs != null && d.WaterMl > 0) r.Water = needs.TakeWater(d.WaterMl, d.Grade, c, rng, d.Harm, st.Immune || serum, d.Ml, d.Fx.Chilled, serum);
            if (d.Fx.Any) r.Fx = FoodTraits.Apply(d.Fx, needs, ref pain, c);
            r.Lethal = d.Lethal >= c.LethalFrom;
            r.Toxic = d.Lethal >= c.ToxicFrom;
            if (r.Toxic && !serum)
            {

                if (needs != null) { if (!needs.Poisoned) { needs.Poisoned = true; r.GotPoisoned = true; } }
                else if (!st.Poisoned) { st.Poisoned = true; r.GotPoisoned = true; }
            }
            return r;
        }


        public static bool Poisoned(Needs needs, Intake st) { return (needs != null && needs.Poisoned) || (st != null && st.Poisoned); }
    }





    public static class Dependence
    {
        public static bool Reached(int value, RulesConfig c) { return value >= c.DependenceMax; }


        public static void Add(int[] dep, Dose d, RulesConfig c, out List<Habit> reached) { Add(dep, d, c, out reached, 1); }


        public static void Add(int[] dep, Dose d, RulesConfig c, out List<Habit> reached, int mul)
        {
            reached = new List<Habit>();
            for (int h = 0; h < 3; h++)
            {
                int add = d.Dep((Habit)h, c) * Math.Max(1, mul);
                if (add <= 0) continue;
                int before = dep[h];
                dep[h] = Math.Min(c.DependenceMax, Math.Max(0, before) + add);
                if (!Reached(before, c) && Reached(dep[h], c)) reached.Add((Habit)h);
            }
        }


        public static int Mul(Passive p, RulesConfig c) { return UtilityDefs.Fx(p).DependUp ? Math.Max(1, c.PillboxDependMul) : 1; }


        public static List<Habit> Clear(int[] dep, int n)
        {
            var cleared = new List<Habit>();
            for (int i = 0; i < n; i++)
            {
                int best = -1;
                for (int h = 0; h < dep.Length; h++) if (dep[h] > 0 && (best < 0 || dep[h] > dep[best])) best = h;
                if (best < 0) break;
                dep[best] = 0;
                cleared.Add((Habit)best);
            }
            return cleared;
        }


        public static void Night(int[] dep, RulesConfig c)
        {
            for (int h = 0; h < dep.Length; h++) dep[h] = Math.Max(0, dep[h] - c.DependenceNightly);
        }


        public static string Name(Habit h) { return h == Habit.Alcohol ? Loc.T("nightrun.term.habit_alcohol") : h == Habit.Nicotine ? Loc.T("nightrun.term.habit_nicotine") : Loc.T("nightrun.term.habit_narcotic"); }
    }
}
