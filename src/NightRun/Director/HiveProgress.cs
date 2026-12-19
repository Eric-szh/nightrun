using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // NightRun has no boss record key for a fifth location. Keep its progression
    // per save in our own namespace; the window and route read the same values.
    internal static class HiveProgress {
        const string Record="hive.challenge.progress.v1", Selection="hive.challenge.native.v1";
        internal static int Stage,Cap;
        internal static string Selected="";
        internal static void Clear(){Stage=Cap=0;Selected="";}
        internal static void Load(){
            Clear();
            string Read(string k)=>AiParticipation.Read(k,"");
            var raw=Read(Record);
            var parts=raw.Split(',');
            if(parts.Length==2 && int.TryParse(parts[0],out int d)&&d>=1&&d<=3&&
               int.TryParse(parts[1],out int cap)&&cap>=0){Stage=d;Cap=Maximum(Config);}
            else if(raw.Length==0){
                // Only a formal payout receipt is evidence of an old clear. Do not
                // infer progress from a difficulty preference or item possession.
                try{Stage=HiveChipSettlement.PriorClear();}
                catch(Newtonsoft.Json.JsonException){Director.Warn("旧芯片凭据不可读，未据此解锁挑战");}
                if(Stage>0)Cap=Maximum(Config);
            }
            Selected=Read(Selection);
        }
        internal static RulesConfig Config=>ModReflect.GetStatic<RulesConfig>("NightRun.RunSession","Cfg")??new RulesConfig();
        // Drive the real Expert picker to the last usable level. Its automatic
        // Tough/Fierce levels already belong to the bundle and must not be added twice.
        internal static int Maximum(RulesConfig cfg){
            var pick=new ChallengePick(HiveSite.Id,new[]{Challenge.Expert},int.MaxValue,false,false,true,cfg);
            foreach(var row in Challenge.All){
                if(row.IsDifficulty||Fixed(row.Key)||!pick.Usable(row))continue;
                if(row.MaxLevel==1){
                    if(pick.LevelNow(row.Key)==0)pick.Toggle(row.Key);
                }else for(int i=pick.LevelNow(row.Key);i<row.MaxLevel;i++)
                    if(!pick.Step(row.Key,1))break;
            }
            return pick.Points()+HiveOptions.Full().Points+HiveRates.ArmorPoints;
        }
        internal static int Limit(RulesConfig cfg)=>Stage==0?0:Maximum(cfg);
        internal static int CurrentLimit=>Limit(Config);
        internal static RunDifficulty Allowed(RunDifficulty d)=>Stage<(int)d?RunDifficulty.Normal:d;
        internal static bool Fixed(string key)=>key==Challenge.Crowded || key==Challenge.Armor;
        internal static List<string> Keys(RunDifficulty d){
            if(Stage==0)return new List<string>();
            d=Allowed(d);
            var keys=Challenge.Parse(Selected).Where(x=>!Fixed(Challenge.KeyOf(x))&&
                Challenge.KeyOf(x)!=Challenge.Expert&&Challenge.KeyOf(x)!=Challenge.Master).ToList();
            if(d!=RunDifficulty.Normal)keys.Add(d==RunDifficulty.Expert?Challenge.Expert:Challenge.Master);
            return Challenge.Effective(keys,HiveSite.Id);
        }
        internal static void SaveSelection()=>ModHelper.SetModData(AiParticipation.ModId,Selection,Selected);
        internal static void Cleared(HiveLoot.Trip trip,RulesConfig cfg){
            if(!trip.Formal||!trip.Defended||trip.ProgressRecorded)return;
            HiveOptions.Load();
            int stage=Math.Max(Stage,1+trip.Rules.Level);
            int cap=Maximum(cfg);
            try {
                ModHelper.SetModData(AiParticipation.ModId,Record,stage+","+cap);
                bool raised=cap>Cap,master=Stage<2&&stage>=2;
                Stage=stage;Cap=cap;trip.ProgressRecorded=true;
                if(raised||master)Director.Notify("改造体据点 · 下趟挑战上限 "+cap+" 点"+(master?" · 大师已解锁":""));
            }catch(Exception ex){Director.Warn("据点挑战进度保存失败 "+ex.GetType().Name);}
        }
    }
    [HarmonyPatch(typeof(Challenge),nameof(Challenge.MaxPoints))]
    internal static class HiveMaximum {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __0,RulesConfig __1,ref int __result){
            if(__0!=HiveSite.Id)return true;
            __result=HiveProgress.Maximum(__1??HiveProgress.Config);
            return false;
        }
    }
    [HarmonyPatch]
    internal static class HiveCleared {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<System.Reflection.MethodBase> TargetMethods(){
            yield return AccessTools.Method("NightRun.RunSession:BossClearedAt",new[]{typeof(string)});
            yield return AccessTools.Method("NightRun.RunSession:BossClearedAt",new[]{typeof(string),typeof(RunDifficulty)});
        }
        static bool Prefix(string __0,object[] __args,ref bool __result){
            if(__0!=HiveSite.Id)return true;
            HiveOptions.Load();
            __result=HiveProgress.Stage>(__args.Length==1?0:(int)(RunDifficulty)__args[1]);
            return false;
        }
    }
    [HarmonyPatch("NightRun.RunSession","ChallengeCapAt")]
    internal static class HiveLimit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __0,ref int __result){
            if(__0!=HiveSite.Id)return true;
            HiveOptions.Load();__result=HiveProgress.CurrentLimit;return false;
        }
    }
    internal readonly struct HiveScore {
        internal readonly int Total,Cap,Paid;
        internal HiveScore(int native,int cap,HiveRates rates){
            Cap=Math.Max(0,cap);
            Total=native+rates.Points;
            Paid=Math.Min(Cap,Total);
        }
        internal static HiveScore Of(Route route,HiveRates rates,RulesConfig cfg)=>
            new HiveScore(Challenge.Total(route.Challenge,HiveSite.Id,cfg),route.ChallengeCap,rates);
        internal int Hundredths(int count,RulesConfig cfg)=>Challenge.ExtraPct(Paid,HiveSite.Id,cfg)*count/100;
        internal string Preview(int count,RulesConfig cfg)=>
            "每箱约多 "+(Hundredths(count,cfg)/100d).ToString("0.##")+" 件";
    }
}
