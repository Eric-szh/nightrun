using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // The stream belongs only to the bonus. Nothing here advances Battle.Rng or the route RNG.
    internal sealed class RewardRoll
    {
        ulong state;
        internal RewardRoll(ulong seed) { state = seed; }
        internal int Percent()
        {
            unchecked
            {
                ulong x;
                do {
                    x = (state += 0x9E3779B97F4A7C15UL);
                    x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                    x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                    x ^= x >> 31;
                } while (x < 16); // 2^64 mod 100
                return (int)(x % 100);
            }
        }
    }

    internal sealed class ChallengeReward
    {
        internal const string Core = "system_uncapped_neural_core";
        const string Small = "small_raw_meat", Meat = "raw_meat", Fat = "fat_meat", Offal = "meat_scrap";
        internal readonly int Points, Maximum;
        internal readonly RunDifficulty Difficulty;
        internal readonly bool Ledger, Full;
        internal readonly int Draws, Rare, Good;
        internal readonly string Preview;
        internal ChallengeReward(string site, RunDifficulty difficulty, int points, int maximum)
        {
            if (site!=Sites.RatId && site!=Sites.CartelId) throw new ArgumentException(nameof(site));
            Ledger=site==Sites.CartelId;
            Difficulty=difficulty;
            Maximum=Math.Max(0,maximum);
            Points=Math.Max(0,Math.Min(points,Maximum));
            Full=difficulty==RunDifficulty.Master && Maximum>0 && Points==Maximum;
            string label;
            if (Ledger)
            {
                if (Full) (Draws,Good,Rare)=(3,65,35);
                else if (Points>=19) (Draws,Good,Rare)=(3,60,20);
                else if (Points>=11) (Draws,Good,Rare)=(2,55,10);
                else if (Points>=6) (Draws,Good,Rare)=(2,23,2);
                else (Draws,Good,Rare)=(1,15,0);
                label=$"药品×{Draws} · 稀有{Rare}%";
            }
            else
            {
                Draws=difficulty==RunDifficulty.Master && (Full || Points>=15) ? 2 : 1;
                label=$"肉类礼包×{Draws}";
            }
            Preview=$"悬赏 {Points}/{Maximum} · {label}"+(Full ? " + 高级池" : "");
        }
        internal static ChallengeReward ForRun(Route route, RulesConfig cfg) =>
            new ChallengeReward(route.SiteId,route.Difficulty,Challenge.RewardBasis(route,route.SiteId,cfg),
                Challenge.MaxPoints(route.SiteId,cfg));
        internal static ulong Seed(ulong routeSeed, int node, bool ledger) =>
            routeSeed ^ ((ulong)(uint)node<<32) ^ (ledger ? 0x06CA7E1001UL : 0x060A710001UL);

        internal static string Advanced(int n) =>
            n<1 ? Core : n<5 ? "energy_credit_hyp" : n<7 ? "module_programmer_hypertech" :
            n<17 ? "turbo_booster_adv" : n<30 ? "module_programmer" :
            n<45 ? "module_extractor_advanced" : n<60 ? "module_bay_expansion_kit" :
            n<75 ? "system_module_streamlining" : n<90 ? "system_module_fineness" : "system_module_quality";
        internal string Medicine(int tier,int item)
        {
            if (tier<Rare)
                return item<70 ? "large_purple_injector" : item<90 ? "blue_blood_bag" : "black_injector";
            if (tier<Rare+Good)
                return item<40 ? "blood_bag" : item<75 ? "common_medical" : "salve";
            return item<30 ? "hemostatic_bandage_item" : item<55 ? "topical_bandage_item" :
                item<80 ? "smelling_salt" : "tilapia_skin_graft";
        }
        static void Food(List<string> ids,RunDifficulty level,int n)
        {
            void Add(string id,int count=1) { for(int i=0;i<count;i++) ids.Add(id); }
            if (level==RunDifficulty.Master)
            {
                Add(Meat,n<80?2:n<95?3:4);
                if (n>=40 && n<65) Add(Small,2);
                else if (n>=65 && n<80) Add(Fat,2);
            }
            else if (level==RunDifficulty.Expert)
            {
                if (n<35) Add(Small,3);
                else if(n<55) Add(Small,4);
                else if(n<75) {Add(Meat);Add(Small);}
                else if(n<90) {Add(Small,3);Add(Fat);}
                else Add(Meat,2);
            }
            else if (n<95)
            {
                Add(Small,n>=50 && n<70?2:1);
                if(n>=70) Add(n<85?Offal:Fat);
            }
            else Add(Meat);
        }
        internal List<string> Roll(ulong seed,bool premium)
        {
            var ids=new List<string>();
            var rng=new RewardRoll(seed);
            if (Ledger)
                for(int i=0;i<Draws;i++) ids.Add(Medicine(rng.Percent(),rng.Percent()));
            else
            {
                Food(ids,Difficulty,rng.Percent());
                if(Draws>1) Food(ids,Full || Points>=20 ? RunDifficulty.Expert : RunDifficulty.Normal,rng.Percent());
            }
            if (Full && premium) ids.Add(Advanced(rng.Percent()));
            return ids;
        }
    }
}
