using System;
using System.Linq;
using System.Collections.Generic;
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
    internal static class VaultWalk {
        internal static void After(Battle battle,Unit walker,List<Pos> path){
            if(walker!=battle.Player)return;
            var s=Salvage.For(battle);
            if(s?.HasVault!=true)return;
            s.BeforeWalk=(s.Found,s.Last);
            foreach(var p in path){
                if(s.Found||s.Helped)break;
                s.CheckSight(battle,0,p);
            }
        }
    }
    internal static class UndoVaultWalk {
        internal static void After(Battle battle,bool result){
            if(!result)return;
            var s=Salvage.For(battle);
            if(s?.HasVault==true && s.BeforeWalk.text!=null){
                (s.Found,s.Last)=s.BeforeWalk;
                s.BeforeWalk=default;
            }
        }
    }

    internal static class RememberVault {
        internal static void After(Battle battle,RoomMemory result){
            var s=Salvage.For(battle);
            if(s==null||!s.HasVault)return;
            s.Remember(battle,result);
            if(s.Found)result.SearchedContainers.Add(-815);
            if(s.Helped)result.SearchedContainers.Add(Salvage.SavedFlag);
            if(s.Gate(battle).Open)result.SearchedContainers.Add(Salvage.PaidFlag);
        }
    }

    // Let the game draw BodyKey and use the normal bandaging menu, without adding
    // a combatant to enemy AI, bleed timers, clearance checks or kill rewards.
    internal static class PatientBody {
        internal static void After(Battle battle,Pos p,ref Unit result){
            var s=Salvage.For(battle);
            if(s!=null && s.Waiting && p==s.Job)result=s.Patient;
        }
    }
    internal static class PatientLookup {
        internal static void After(Battle battle,int id,ref Unit result){
            if(id!=Vault.PatientId || result!=null)return;
            var s=Salvage.For(battle);
            if(s!=null&&s.Found)result=s.Patient;
        }
    }
    internal static class SavePatient {
        internal static bool Allow(Battle battle,Unit actor,BattleAction a,ref string why,ref bool result){
            if(a.TargetId!=Vault.PatientId || Salvage.For(battle)?.HasVault!=true || actor==battle.Player)return true;
            why="target";result=false;return false;
        }
        internal static void After(Battle battle,BattleAction a,bool dry,bool result){
            if(!result||dry||a.TargetId!=Vault.PatientId)return;
            var s=Salvage.For(battle);
            if(s?.Waiting==true && s.Patient.Rescued)s.Helped=true;
        }
    }

    internal static class GuardVault {
        internal static bool Allow(Battle battle,BattleAction a,ref string why,ref bool result){
            var s=Salvage.For(battle);
            if(s==null || !s.HasVault || a.TargetId!=s.GateId)return true;
            why="locked";result=false;return false;
        }
    }

    // Only the dedicated swipe action has permission to enter native DoOpenDoor.
    // Its AP, adjacency, facing, animation and replay all remain native.
    internal static class SwipeVault {
        internal static bool Allow(Battle battle,Unit actor,ref int doorId,ref string why,ref bool result,out Door state){
            state=null;
            if(doorId!=Vault.Swipe)return true;
            var s=Salvage.For(battle);
            if(s==null||!s.HasVault)return true;
            if(actor!=battle.Player||s.Gate(battle).Open){
                why="target";result=false;return false;
            }
            doorId=s.GateId;
            state=s.Gate(battle);
            state.Locked=false;
            return true;
        }
        internal static void Restore(Door state){
            if(state!=null && !state.Open)state.Locked=true;
        }
    }
}
