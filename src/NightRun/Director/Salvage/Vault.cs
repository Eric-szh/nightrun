using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class Vault
    {
        internal const int Swipe=813, PatientId=8901;
    }

    internal sealed partial class Salvage
    {
        internal int GateId=-1;
        internal bool HasVault=>GateId>=0;
        internal Door Gate(Battle b)=>b.Doors[GateId];
        internal Unit Patient;
        internal bool Waiting=>HasVault && Found && !Helped;
        internal bool Awarded;
        internal (bool found,string text) BeforeWalk;
        // Container indices are nonnegative. The recorder retains these flags across return trips.
        internal const int PaidFlag=-813, SavedFlag=-811;
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RoomMemory,int[]> Returns=
            new System.Runtime.CompilerServices.ConditionalWeakTable<RoomMemory,int[]>();
        internal void Remember(Battle b,RoomMemory memory){
            // The first turn on a new board is round 1, regardless of exit round.
            int due=Due>0&&!Sent?1+Math.Max(0,Due-b.Round):0;
            Returns.Remove(memory);
            Returns.Add(memory,new[]{Station.Index(Map),unchecked((int)salt),Sent?1:0,Missing,due,Chassis});
        }
        internal static void Visit(RecVisitor v,RoomMemory memory){
            const string key="NRD08316";
            if(!v.Reading){
                if(Returns.TryGetValue(memory,out var data))v.IA(key,data);
                return;
            }
            var a=v.IA(key,null);
            Returns.Remove(memory);
            if(a!=null&&a.Length==6&&a[0]>=0&&a[0]<Station.All.Length&&
               (a[2]==0||a[2]==1)&&a[3]>=0&&a[3]<=64&&a[4]>=0&&a[4]<=5)
                Returns.Add(memory,a);
        }
        void EnterVault(Battle b,RoomMemory memory){
            GateId=b.Doors.Single(d=>d.Pos==Map.Door).Id;
            Helped=memory?.SearchedContainers.Contains(SavedFlag)==true;
            Found=memory?.SearchedContainers.Contains(-815)==true;
            discoveryShown=Found;
            if(memory?.SearchedContainers.Contains(PaidFlag)==true){
                Gate(b).Open=true; Gate(b).Locked=false;
            }
            if(!Helped){
                Patient=Enemies.Scavenger(Vault.PatientId,Job,b.Cfg,false);
                Patient.Hp=0; Patient.Down=true;
                Patient.Body=BodyState.Bleeding; Patient.Bleeding=true;
                Patient.BleedOutLeft=1;
            }
            Discover(b,0);
        }
    }

    // A multi-cell walk can cross a clear sight line and end behind a wall.
    [HarmonyPatch(typeof(Battle),"NoticeAlong")]
    internal static class VaultWalk {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Unit __0,List<Pos> __1){
            if(__0!=__instance.Player)return;
            var s=Salvage.For(__instance);
            if(s?.HasVault!=true)return;
            s.BeforeWalk=(s.Found,s.Last);
            foreach(var p in __1){
                if(s.Found||s.Helped)break;
                s.CheckSight(__instance,0,p);
            }
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.UndoMove))]
    internal static class UndoVaultWalk {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,bool __result){
            if(!__result)return;
            var s=Salvage.For(__instance);
            if(s?.HasVault==true && s.BeforeWalk.text!=null){
                (s.Found,s.Last)=s.BeforeWalk;
                s.BeforeWalk=default;
            }
        }
    }

    [HarmonyPatch(typeof(Battle),nameof(Battle.Remember))]
    internal static class RememberVault {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,RoomMemory __result){
            var s=Salvage.For(__instance);
            if(s==null||!s.HasVault)return;
            s.Remember(__instance,__result);
            if(s.Found)__result.SearchedContainers.Add(-815);
            if(s.Helped)__result.SearchedContainers.Add(Salvage.SavedFlag);
            if(s.Gate(__instance).Open)__result.SearchedContainers.Add(Salvage.PaidFlag);
        }
    }

    // Let the game draw BodyKey and use the normal bandaging menu, without adding
    // a combatant to enemy AI, bleed timers, clearance checks or kill rewards.
    [HarmonyPatch(typeof(Battle),nameof(Battle.BodyAt))]
    internal static class PatientBody {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,Pos __0,ref Unit __result){
            var s=Salvage.For(__instance);
            if(s!=null && s.Waiting && __0==s.Job)__result=s.Patient;
        }
    }
    [HarmonyPatch(typeof(Battle),nameof(Battle.Find))]
    internal static class PatientLookup {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle __instance,int __0,ref Unit __result){
            if(__0!=Vault.PatientId || __result!=null)return;
            var s=Salvage.For(__instance);
            if(s!=null&&s.Found)__result=s.Patient;
        }
    }
    [HarmonyPatch(typeof(Battle),"DoRescue")]
    internal static class SavePatient {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,BattleAction __1,ref string __3,ref bool __result){
            if(__1.TargetId!=Vault.PatientId || Salvage.For(__instance)?.HasVault!=true || __0==__instance.Player)return true;
            __3="target";__result=false;return false;
        }
        static void Postfix(Battle __instance,BattleAction __1,bool __2,bool __result){
            if(!__result||__2||__1.TargetId!=Vault.PatientId)return;
            var s=Salvage.For(__instance);
            if(s?.Waiting==true && s.Patient.Rescued)s.Helped=true;
        }
    }

    [HarmonyPatch(typeof(Battle),"DoUnlock")]
    internal static class GuardVault {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,BattleAction __1,ref string __3,ref bool __result){
            var s=Salvage.For(__instance);
            if(s==null || !s.HasVault || __1.TargetId!=s.GateId)return true;
            __3="locked";__result=false;return false;
        }
    }

    // Only the dedicated swipe action has permission to enter native DoOpenDoor.
    // Its AP, adjacency, facing, animation and replay all remain native.
    [HarmonyPatch(typeof(Battle),"DoOpenDoor")]
    internal static class SwipeVault {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle __instance,Unit __0,ref int __1,ref string __3,ref bool __result,out Door __state){
            __state=null;
            if(__1!=Vault.Swipe)return true;
            var s=Salvage.For(__instance);
            if(s==null||!s.HasVault)return true;
            if(__0!=__instance.Player||s.Gate(__instance).Open){
                __3="target";__result=false;return false;
            }
            __1=s.GateId;
            __state=s.Gate(__instance);
            __state.Locked=false;
            return true;
        }
        static void Finalizer(Door __state){
            if(__state!=null && !__state.Open)__state.Locked=true;
        }
    }
}
