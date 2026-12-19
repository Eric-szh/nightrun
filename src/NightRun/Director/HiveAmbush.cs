using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    internal static partial class HiveRoad {
        internal sealed class History { internal bool Cooldown,Core; }
        static readonly ConditionalWeakTable<Route,History> Trips=new ConditionalWeakTable<Route,History>();
        internal static History State(Route r)=>Trips.GetOrCreateValue(r);
        internal static int Level(Route r)=>r.Nodes.Sum(n=>HiveAlert.Extra(r,n));
        internal static string AlertNote(Route r)=>Level(r)>0?" · 戒备 "+Level(r)+" 档":"";
        internal static bool Is(CorridorRoom room)=>room?.SiteId==HiveSite.Id&&room.Def!=null&&Defs.Contains(room.Def);
        static int Count(Route r)=>r.CorridorVisits.Values.Count(v=>Is(v.Room));
        static bool Seen(Route r,int i)=>r.CorridorVisits.Values.Any(v=>Is(v.Room)&&v.Room.Index==i);
        static bool ActiveCore(Route r)=>State(r).Core||(HiveLoot.Trips.TryGetValue(r,out var t)&&t.Defended);
        internal static int Risk(Route r,int a,int b,int bp){
            if(r.RatsRouted||RouteNet.IsExit(b)||State(r).Cooldown||
               Count(r)>=(r.Difficulty==RunDifficulty.Normal?2:3)||r.CorridorVisits.ContainsKey(Corridors.SegKey(a,b)))return 0;
            int news=HiveNews.For(r).Code;
            int add=Level(r) switch {1=>300,2=>600,3=>1000,_=>0};
            return Math.Max(0,Math.Min(4000,bp+add+(ActiveCore(r)?500:0)-(news==1?500:news==4?300:0)));
        }
        internal static int Pick(Route route,Rng rng){
            bool high=Level(route)>=3||ActiveCore(route)||route.Nodes.Any(n=>n.AlarmHere);
            int[] weights=high?new[]{30,25,20,25}:new[]{50,30,20,0};
            if(Seen(route,2))weights[2]=0;
            if(Seen(route,3))weights[3]=0;
            int roll=rng.Next(weights.Sum());
            for(int i=0;i<4;i++)if((roll-=weights[i])<0)return i;
            return 0;
        }
        internal static class Score {
            internal static void After(Route r,int a,int battle,RulesConfig c,AmbushScore result){
                if(r?.SiteId!=HiveSite.Id)return;
                result.Bp=Risk(r,a,battle,result.Bp);
                result.P=result.Bp/10000.0;
                result.Band=RouteNet.BandOf(result.Bp,c);
            }
        }
        // RouteNet.Roll and the map preview are pure with respect to our quota.
        // Only a completed encounter or an actual paid road segment changes cooldown.
        internal static class AfterFight {
            internal static void After(Route r,int a,int battle,Battle bt){
                if(r?.SiteId==HiveSite.Id&&bt!=null&&r.CorridorVisits.TryGetValue(Corridors.SegKey(a,battle),out var v)&&Is(v.Room))
                    State(r).Cooldown=true;
            }
        }
        [HarmonyPatch("NightRun.RunSession","NetToll",MethodType.Normal)]
        [HarmonyPatch(new Type[]{typeof(NetMove),typeof(int),typeof(List<int>)})]
        internal static class Paid {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static void Postfix(Route ____route,NetMove __0){
                if(____route?.SiteId==HiveSite.Id&&__0?.Path?.Count>=2)State(____route).Cooldown=false;
            }
        }
        internal static class Lookup {
            internal static void After(string siteId,ref CorridorDef[] result){if(siteId==HiveSite.Id)result=Defs;}
        }
        [ThreadStatic] static Route opening;
        [ThreadStatic] static Team selected;
        [HarmonyPatch("NightRun.RunSession","StartAmbush")]
        internal static class Start {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static void Prefix(Route ____route,out (Route,Team) __state){
                __state=(opening,selected);opening=____route;selected=null;
            }
            static void Finalizer((Route,Team) __state){(opening,selected)=__state;}
        }
        internal static class Kind {
            internal static bool Allow(string siteId,ref double[] probs,ref AmbushKind result){
                if(siteId!=HiveSite.Id)return true;
                result=AmbushKind.Fight;probs=new double[]{0,1,0,0};return false;
            }
        }
        // Respect the native developer layout selector without passing Hive
        // actors to the original site's PersonChar or question dialogue.
        [HarmonyPatch("NightRun.RunSession","KindAllowed")]
        internal static class Allowed {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static void Postfix(string __0,AmbushKind __1,ref bool __result){
                if(__0==HiveSite.Id)__result=__1==AmbushKind.Fight;
            }
        }
        internal static class Layout {
            internal static bool Allow(string siteId,int sourceIndex,int people,ref CorridorRoom result){
                if(siteId!=HiveSite.Id)return true;
                int index=(sourceIndex%Teams.Length+Teams.Length)%Teams.Length;
                int difficulty=Math.Max(0,Math.Min(2,people-2));
                if(opening?.SiteId==HiveSite.Id){
                    selected=Teams[index];difficulty=(int)opening.Difficulty;
                }
                result=Build(index,difficulty);return false;
            }
        }
        internal static class Draw {
            internal static bool Allow(string siteId,Rng rng,ref CorridorRoom result){
                if(siteId!=HiveSite.Id)return true;
                var route=opening?.SiteId==HiveSite.Id?opening:null;
                int index=route==null?0:Pick(route,rng);
                var team=Teams[index];
                if(route!=null)selected=team;
                result=Build(index,(int)(route?.Difficulty??RunDifficulty.Normal));
                return false;
            }
        }
        [HarmonyPatch("NightRun.RunSession","AmbushText")]
        internal static class Message {
            static bool Prepare() => !DirectorHost.UseLegacy;

            static bool Prefix(string __0,ref string __result){
                if(__0!=HiveSite.Id||selected==null)return true;
                __result=selected.Def.Name+" · "+selected.Stop.Group.Name+"，可从另一端脱离。";
                return false;
            }
        }
    }
}
