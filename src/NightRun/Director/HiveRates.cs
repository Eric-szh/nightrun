using System;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    internal sealed class HiveRates {
        internal const int Slow=1,Armor=2,Alert=4,Quick=8,Surge=16;
        const string Key="hive.loot.challenges.v1";
        // Bits 1/4/8/16 are reserved for playback of older battle setups only.
        internal const int ArmorPoints=2;
        static int[] flags=new int[3];
        static int value=100,count=100;
        internal int Mask,V,C;
        internal bool Native,LegacyHp,LegacyPlateSpeed;
        internal HiveOptions Profile;
        internal HiveRates(int mask,int v,int c){Mask=mask;V=v;C=c;}
        internal HiveRates WithProfile(HiveOptions profile){Profile=profile;return this;}
        internal static HiveRates At(int d)=>new HiveRates(flags[d]&Armor,value,count).WithProfile(HiveOptions.At(d));
        static readonly ConditionalWeakTable<Route,HiveRates> Chosen=new ConditionalWeakTable<Route,HiveRates>();
        internal static HiveRates ForRoute(Route route)=>Chosen.GetValue(route,r=>{
            int d=(int)r.Difficulty;
            var choice=r.ChallengeCap>0?At(d):new HiveRates(0,value,count).WithProfile(HiveOptions.Default());
            choice.Native=true;
            return choice;
        });
        internal static void Clear(){flags=new int[3];value=count=100;}
        internal static void Load(){
            Clear();
            var data=AiParticipation.Read(Key,"").Split(',');
            if(data.Length!=5)return;
            var x=new int[5];
            for(int i=0;i<x.Length;i++)if(!int.TryParse(data[i],out x[i])||x[i]<0||x[i]>(i<2?300:31))return;
            if(x[0]<25||x[1]<25)return;
            value=x[0];count=x[1];
            for(int d=0;d<3;d++)if(HiveProgress.Stage>0&&HiveProgress.Stage>=d)flags[d]=x[d+2]&Armor;
        }
        internal static void Save()=>ModHelper.SetModData(AiParticipation.ModId,Key,value+","+count+","+string.Join(",",flags));
        internal int Points=>Profile.Points+((Mask&Armor)!=0?ArmorPoints:0);
        internal string Summary=>"掉落 "+V+"% · 件数 "+C+"%";
        internal sealed class Draft {
            readonly int[] bits=(int[])flags.Clone();
            int v=value,c=count;
            internal HiveRates Pick(int d,HiveOptions profile)=>new HiveRates(bits[d]&Armor,v,c).WithProfile(profile);
            internal void Commit(){
                flags=(int[])bits.Clone();value=v;count=c;
                var preview=AccessTools.Field("NightRun.RunSession:_previewKey");
                preview?.SetValue(null,null);
            }
            internal void Plates(int d)=>bits[d]^=Armor;
            internal void Reset(int d){bits[d]=0;v=c=100;}
            internal void Adjust(bool isValue,int by){
                int Next(int n)=>by==0?100:Math.Max(25,Math.Min(300,n+by*5));
                if(isValue)v=Next(v);else c=Next(c);
            }
        }
    }
    internal static class HiveModifiers {
        static readonly ConditionalWeakTable<RoomSetup,HiveRates> Setups=new ConditionalWeakTable<RoomSetup,HiveRates>();
        static readonly ConditionalWeakTable<Battle,HiveRates> Rooms=new ConditionalWeakTable<Battle,HiveRates>();
        // Keep the saved challenge toggle unchanged. Only recordings distinguish
        // legacy health, 0.8.3.30 plate speed, and the current one-cell penalty.
        const int NativeFlag=32,PlateFlag=64,OneCellFlag=128;
        internal static void Prepare(Route route,RoomSetup rs){
            if(route.SiteId!=HiveSite.Id||!HiveLoot.Trips.TryGetValue(route,out var t))return;
            // Never let the native distributed challenge give another plate at spawn.
            rs.EnemyArmored=rs.EnemyArmoredFrom=0;
            Setups.GetValue(rs,_=>t.Rates);
        }
        internal static void Trial(RoomSetup rs){
            if((HiveRates.At((int)rs.Difficulty).Mask&HiveRates.Armor)!=0)
                Setups.GetValue(rs,_=>new HiveRates(HiveRates.Armor,100,100));
        }
        internal static void Codec(RecVisitor visitor,RoomSetup rs){
            if(visitor.Reading){
                var a=visitor.IA("NRD08322",null);
                if(a==null||a.Length!=1||a[0]<=0||a[0]>255)return;
                int code=a[0];
                Setups.GetValue(rs,_=>new HiveRates(code&31,100,100){Native=(code&NativeFlag)!=0,
                    LegacyHp=(code&(PlateFlag|HiveRates.Armor))==HiveRates.Armor,
                    LegacyPlateSpeed=(code&(PlateFlag|OneCellFlag))==PlateFlag});
            }else if(Setups.TryGetValue(rs,out var x)&&(x.Native||x.Mask!=0)){
                int plate=(x.Mask&HiveRates.Armor)!=0&&!x.LegacyHp?PlateFlag:0;
                if(plate!=0&&!x.LegacyPlateSpeed)plate|=OneCellFlag;
                visitor.IA("NRD08322",new[]{x.Mask|(x.Native?NativeFlag:0)|plate});
            }
        }
        internal static void Attach(Battle b,RoomSetup rs){
            HiveNews.Attach(b,rs);
            if(rs==null||!Setups.TryGetValue(rs,out var rates))return;
            Rooms.GetValue(b,_=>rates);
            if(rs.Memory==null&&Has(b,HiveRates.Alert)&&!HivePatrol.Matches(HiveDistrict.Stops[6],rs.Map))
                b.AlertSolid+=Math.Max(0,(b.Cfg.AlertBarMax+3)/4-b.AlertLevel);
        }
        internal static bool Has(Battle b,int mask)=>b!=null&&Rooms.TryGetValue(b,out var x)&&(x.Mask&mask)!=0;
        internal static void Copy(Battle b,Battle copy){HiveNews.Copy(b,copy);if(Rooms.TryGetValue(b,out var x))Rooms.GetValue(copy,_=>x);}
        internal static bool Native(Battle b)=>b!=null&&Rooms.TryGetValue(b,out var x)&&x.Native;
        internal static int Walk(Battle b,Unit u,int cells,bool charge=false){
            if(cells<=0)return cells;
            bool low=HiveNews.For(b).Code==4;
            if(!Rooms.TryGetValue(b,out var rates))return low?Math.Max(1,cells-1):cells;
            // Only raw model/card ranges enter here. MoveOf and a committed
            // action limit already include the adjustment and must not re-enter.
            if((rates.Mask&HiveRates.Armor)!=0&&Battle.IsHeavy(u)){
                int cut=MachinePlates.HeavyPenalty;
                if(rates.LegacyPlateSpeed){
                    var c=b.Cfg;
                    cut=charge?c.ChargeCellsNoArmor-c.ChargeCellsHeavy:c.MoveCellsNoArmor-c.MoveCellsHeavy;
                }
                cells=Math.Max(1,cells-Math.Max(0,cut));
            }
            if(rates.Native)cells+=b.EnemyMoveBonus;
            return low?Math.Max(1,cells-1):cells;
        }
        internal static void Boost(Battle b,Unit u,int kind){
            if(HiveNews.For(b).Code==1)u.VisionCells=Math.Max(1,u.VisionCells-1);
            if(!Rooms.TryGetValue(b,out var rates)){u.MoveCells=Walk(b,u,u.MoveCells);return;}
            // The model just replaced the native placeholder stats, including on a revisit.
            if(rates.Native)u.MaxHp=u.Hp=Math.Max(1,(u.MaxHp*b.EnemyHpPct+50)/100);
            if((rates.Mask&HiveRates.Armor)!=0){
                if(rates.LegacyHp)u.MaxHp=u.Hp=(115*u.MaxHp+99)/100;
                else MachinePlates.Equip(b,u,kind);
            }
            u.MoveCells=Walk(b,u,u.MoveCells);
        }
        internal static int[][] Waves(Battle b){
            int d=(int)b.Difficulty;
            var waves=NorthPlan.Waves[d];
            if(!Has(b,HiveRates.Surge))return waves;
            int r=new[]{1,4,2}[d];
            var copy=(int[][])waves.Clone();
            copy[r]=waves[r].Concat(new[]{0}).ToArray();
            return copy;
        }
    }
    [HarmonyPatch(typeof(Battle),"DoSearch")]
    internal static class HiveCarefulSearch {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [HarmonyPriority(Priority.First)]
        static bool Prefix(Battle __instance,Unit __0,int __1,bool __2,ref string __3,ref bool __result,out bool __state){
            __state=false;
            if(!HiveModifiers.Has(__instance,HiveRates.Slow)||__1<0||__1>=__instance.Containers.Count)return true;
            var c=__instance.Containers[__1];
            if(c.Searched||c.Emptied||c.Remains)return true;
            if(__0.AP<=__instance.Cfg.CostOther){__3="ap";__result=false;return false;}
            __state=!__2;
            return true;
        }
        static void Postfix(Unit __0,bool __result,bool __state){if(__state&&__result)__0.AP--;}
    }
    [HarmonyPatch("NightRun.ModSettings","LootValuePct")]
    internal static class HiveValueSetting {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(string __0,ref int __result){if(__0==HiveSite.Id)__result=HiveRates.At(0).V;}
    }
    [HarmonyPatch("NightRun.ModSettings","LootCountPct")]
    internal static class HiveCountSetting {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(string __0,ref int __result){if(__0==HiveSite.Id)__result=HiveRates.At(0).C;}
    }
}