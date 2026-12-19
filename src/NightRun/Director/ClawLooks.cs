using System;
using System.Collections.Generic;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Room-scoped aliases into the existing view cache. Sprites are owned by the mod loader.
    internal sealed class ClawLooks {
        internal static readonly string[] Keys=BuildKeys();
        static string[] BuildKeys(){
            var a=new string[70];
            for(int i=0;i<14;i++){
                string root=i<5?"nrd_claw"+(i+1):i<8?"nrd_tracker"+(i-4):
                    i<11?"nrd_calibrator"+(i-7):"nrd_breaker"+(i-10);
                a[3*i]=root; a[3*i+1]=root+"_down"; a[3*i+2]=root+"_up";
                a[42+i]=root+"_body"; a[56+i]=root+"_body_r";
            }
            return a;
        }

        readonly Battle battle;
        readonly int offset;
        readonly Dictionary<int,Dir> playbackFacing;
        Dictionary<string,Sprite> view;
        bool nativeOnly;
        readonly Dictionary<int,int> skins=new Dictionary<int,int>(32);
        readonly Dictionary<int,bool> headRight=new Dictionary<int,bool>(16);

        internal ClawLooks(Battle room,ulong seed):this(room,seed,
            ModReflect.GetStatic<Dictionary<int,Dir>>(typeof(Battle).Assembly.GetType(Practice.View),"_visFacing")){}
        internal ClawLooks(Battle room,ulong seed,Dictionary<int,Dir> facing){
            battle=room;offset=(int)(seed%5);
            // HoldFacing updates this dictionary in place. Never query the view in Update.
            playbackFacing=facing;
            foreach(var u in room.Units)
                if(!u.IsAlly && u.Def==EnemyDefs.Thief && (!u.Down||Recovery.Short(room,u))) Assign(u.Id);
        }
        int Assign(int id){
            int slot=Frames.SkinOf(battle,id);
            if(slot<0)slot=(skins.Count+offset)%5;
            skins[id]=slot; return slot;
        }
        internal bool Attach(){
            nativeOnly=true;
            var ui=CustomUIManager.Instance;
            if(ui==null)return false;
            var targets=DistrictArt.Sprites;
            if(targets==null)return false;
            var values=new Sprite[Keys.Length];
            for(int i=0;i<Keys.Length;i++){
                var sprite=ui.GetSprite("nightrun:"+Keys[i],true);
                bool body=i>=42;
                if(sprite==null || sprite.rect.width!=(body?186:144) || sprite.rect.height!=(body?111:177) || targets.ContainsKey(Keys[i]))return false;
                values[i]=sprite;
            }
            view=targets;
            for(int i=0;i<Keys.Length;i++)view.Add(Keys[i],values[i]);
            nativeOnly=false;
            return true;
        }
        internal void Detach(){
            if(view==null)return;
            foreach(string key in Keys)view.Remove(key);
            view=null;
        }
        internal static bool Eligible(Unit u)=>u!=null && !u.IsAlly && u.Id!=Vault.PatientId && u.Def==EnemyDefs.Thief;
        int Slot(int id)=>skins.TryGetValue(id,out var slot)?slot:Assign(id);
        Dir Shown(Unit u)=>playbackFacing!=null && playbackFacing.TryGetValue(u.Id,out var dir)?dir:u.Facing;
        internal string Resolve(Unit u,string native){
            if(nativeOnly||!Eligible(u))return native;
            if(Machines.Of(battle,u)?.Cal==true && native!=null)native=native.Replace("nr_thief_gun","nr_thief");
            int facing;
            switch(native){
                case "nr_thief": facing=0;break;
                case "nr_thief_down":facing=1;break;
                case "nr_thief_up":facing=2;break;
                default:return native; // guns, rescues, bodies, other skins
            }
            // A whole attack resolves before its first visual beat. DrawCells continues
            // drawing the upright object until Topple completes, even with Down set.
            // At this point native FacingKey has skipped the up/down suffix.
            if(u.Down && facing==0){
                Dir shown=Shown(u);
                headRight[u.Id]=shown!=Dir.Left;
                facing=shown==Dir.Up?2:shown==Dir.Down?1:0;
            }
            return Keys[Slot(u.Id)*3+facing];
        }
        internal string ResolveBody(Unit u,string native){
            if(nativeOnly || !Eligible(u) || !u.Down || (native!="nr_thief_body" && native!="nr_body" && native!="nr_thief_body_gun"))return native;
            if((native=="nr_thief_body_gun"||u.Gun?.Weapon?.IsGun==true) && Machines.Of(battle,u)?.Cal!=true)return native;
            int i=Slot(u.Id);
            if(!headRight.TryGetValue(u.Id,out bool right))headRight[u.Id]=right=Shown(u)!=Dir.Left;
            return Keys[(right?56:42)+i];
        }
    }

    [HarmonyPatch("NightRun.BattleView","FacingKey",MethodType.Normal)]
    internal static class TrialClawFacing {
        static bool Prepare() => !DirectorHost.UseLegacy;

        // Leave the existing side flip flag and animation facing untouched.
        static void Postfix(Unit __0,ref string __result){
            var art=HiveStrip.Context?.Looks;
            if(art!=null)__result=art.Resolve(__0,__result);
        }
    }

    // 0.3.5 tries a composed human pose after FacingKey, before drawing the
    // resolved sprite. Keep that fallback only for our own full-body sprites.
    [HarmonyPatch("NightRun.BattleView","PoseLook",MethodType.Normal)]
    internal static class MachinePose {
        static bool Prepare()=> !DirectorHost.UseLegacy && (AccessTools.DeclaredMethod(typeof(Battle).Assembly.GetType(Practice.View),"PoseLook")!=null);
        static bool Prefix(string __5,ref bool __result){
            if(__5==null || !__5.StartsWith("nrd_",StringComparison.Ordinal) || Array.IndexOf(ClawLooks.Keys,__5)<0)return true;
            __result=false;
            return false;
        }
    }

    // BodyKey is called only for the ground layer after the native standing hold.
    // Do not infer a pose from HP or advance the native event queue.
    [HarmonyPatch("NightRun.BattleView","BodyKey",MethodType.Normal)]
    internal static class TrialClawBody {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Unit __0,ref string __result){
            var art=HiveStrip.Context?.Looks;
            if(art!=null)__result=art.ResolveBody(__0,__result);
        }
    }
}
