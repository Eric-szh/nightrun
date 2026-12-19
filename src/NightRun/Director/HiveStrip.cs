using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector {
    // Practice.Current is reserved for offline rule tests. Only the disassembly
    // patches use Context, so a live action always passes through the native recorder.
    internal static class HiveStrip {
        const string Session="NightRun.RunSession";
        internal static Practice Live;
        internal static Practice Context=>Practice.Current??Live;
        internal static bool Owns(Battle b)=>b!=null&&ReferenceEquals(Context?.Room,b);
        static Route route;
        static readonly Dictionary<RouteNode,StripTrial> rooms=new Dictionary<RouteNode,StripTrial>();
        internal static bool Matches(Route r,RouteNode node,Battle b,Battle active){
            return b!=null && ReferenceEquals(b,active) && !b.IsOver && r?.SiteId==HiveSite.Id &&
                ((HiveDistrict.Find(node)!=null && r.Nodes.Contains(node) &&
                  (Salvage.For(b)!=null||CoreDefense.For(b)!=null)) ||
                 (node?.Layout?.Corridor==true && Machines.Active(b) &&
                  r.CorridorVisits.Values.Any(v=>ReferenceEquals(v.Node,node)&&HiveRoad.Is(v.Room))));
        }
        static Func<bool> active;
        static Func<Route> routeNow;
        static Func<RouteNode> roomNow;
        internal static void PrepareSession(int step){
            var type=typeof(Battle).Assembly.GetType(Session);
            if(step==0)active??=ModReflect.StaticMethod<Func<bool>>(type,"get_Active");
            if(step==1)routeNow??=ModReflect.StaticMethod<Func<Route>>(type,"get_DevRoute");
            if(step==2)roomNow??=ModReflect.StaticMethod<Func<RouteNode>>(type,"get_RoomNode");
        }
        internal static void Bind(Battle b,Dictionary<int,Dir> facing=null){
            if(Practice.Current!=null||Playback!=0||b==null||Live?.Room==b||!HiveSite.Is(b))return;
            try{
                if(!Director.HiveAvailable)return;
                for(int i=0;i<3;i++)PrepareSession(i);
                if(!active())return;
                var r=routeNow();
                var n=roomNow();
                if(!Matches(r,n,b,HiveLog.Current()))return;
                Enter(r,n,b);
                var looks=facing==null?new ClawLooks(b,(ulong)n.Id):new ClawLooks(b,(ulong)n.Id,facing);
                // Keep the room identity for KindName even if the texture
                // provider is unavailable. Resolve then preserves native art.
                Live.Looks=looks;
                if(!looks.Attach())Director.Warn("据点机型贴图不可用，保留原貌");
                else {
                    if(facing==null)ModReflect.CallStatic(NightRunTypes.View,"Refresh",true);
                }
            }catch(Exception e){Director.Warn("据点拆解初始化 "+e.Message);}
        }
        internal static void Enter(Route r,RouteNode n,Battle b){
            if(!ReferenceEquals(route,r)){Reset();route=r;}
            else if(Live!=null)LeaveRoom();
            if(!rooms.TryGetValue(n,out var strip))rooms.Add(n,strip=new StripTrial());
            Live=new Practice(b,strip);
        }
        internal static void LeaveRoom(){
            HiveFlash.End();
            var p=Live;
            if(p==null)return;
            try{p.Strip.End(p);}
            catch(Exception e){Director.Warn("据点拆解收尾 "+e.Message);}
            finally{Live=null;p.Looks?.Detach();}
        }
        internal static void Reset(){
            LeaveRoom();
            foreach(var s in rooms.Values)s.DisposeSaved();
            rooms.Clear();route=null;
        }

        // Compare inventory only at machine open/close. This includes manual
        // transfers and compressed packages which bypass the loose-item tray.
        static HashSet<GameItem> prior;
        static bool held;
        internal static void Split(GameItem source,GameItem piece){
            if(piece!=null && prior!=null && prior.Contains(source))prior.Add(piece);
        }
        internal static void StartItems(){
            var owned=EmporiumEntry.Instance?.GetAllAfterhourOwnedItems();
            if(owned==null)throw new InvalidOperationException("外出背包不可用");
            prior=new HashSet<GameItem>(owned);
            held=true;
            ModReflect.CallStatic(NightRunTypes.Dock,"Hold","nrd_strip",true);
        }
        internal static List<GameItem> NewItems(IEnumerable<GameItem> now,HashSet<GameItem> before,List<GameItem> loot){
            var seen=new HashSet<GameItem>(loot);
            return now.Where(i=>i!=null && i.unitCount>0 && !before.Contains(i) && seen.Add(i)).ToList();
        }
        internal static void Register(IEnumerable<GameItem> owned,HashSet<GameItem> before,List<GameItem> loot){
            var got=NewItems(owned,before,loot);
            if(got.Count==0)return;
            loot.AddRange(got);
            ModReflect.CallStatic(NightRunTypes.Session,"RecMark","拆解回收");
            try{
                ModReflect.CallStatic(NightRunTypes.Session,"RegisterFound",got);
                if(Live!=null)foreach(var item in got)HiveLog.Salvaged(Live.Room,item);
            }
            finally{ModReflect.CallStatic(NightRunTypes.Session,"RecFlush");}
        }
        // Record the state delta through native Sync just like other external inventory changes.
        // No fictitious Search, AP cost, or inventory callback during replay.
        internal static void Tamper(Battle b,Unit target){
            bool record=false;
            try{
                record=Live?.Room==b&&b!=null&&Playback==0&&
                    ReferenceEquals(b,ModReflect.GetStatic<Battle>(NightRunTypes.Session,"Current"));
                if(record)ModReflect.CallStatic(NightRunTypes.Session,"RecMark","触发防拆自毁");
            }catch(Exception e){Director.Warn("防拆录制标记 "+e.Message);}
            Recovery.Fail(b,target);
            if(record)try{ModReflect.CallStatic(NightRunTypes.Session,"RecFlush");}
                catch(Exception e){Director.Warn("防拆录制同步 "+e.Message);}
        }
        internal static void EndItems(){
            if(prior==null&&!held)return;
            var before=prior; prior=null;
            try{
                if(before==null||Live==null||!ReferenceEquals(route,ModReflect.GetStatic<Route>(NightRunTypes.Session,"_route")))return;
                var owned=EmporiumEntry.Instance?.GetAllAfterhourOwnedItems();
                if(owned==null)return;
                var loot=ModReflect.GetStatic<List<GameItem>>(NightRunTypes.Session,"_loot");
                Register(owned,before,loot);
            }catch(Exception e){Director.Warn("据点拆出物登记 "+e.Message);}
            finally{
                if(held){held=false;ModReflect.CallStatic(NightRunTypes.Dock,"Hold","nrd_strip",false);}
            }
        }

        // A live finish carries the target id. Replays reproduce only the rules
        // transition and cannot access the inventory or any currently open grid.
        internal const int Base=910000;
        [ThreadStatic] internal static int Playback;
        [ThreadStatic] internal static Unit Replaying;
        internal static bool Search(Battle b,Unit actor,int id,bool dry,out string why){
            why="target";
            if(Live!=null&&ReferenceEquals(Live.Room,b))
                return Live.Strip.Target?.Id==id&&Live.Strip.Commit(Live,actor,dry,out why);
            if(Playback==0||!HiveSite.Is(b)||actor!=b.Player||b.IsOver||actor.Down)return false;
            var t=b.Units.FirstOrDefault(x=>x.Id==id);
            if(!Recovery.Ready(b,t))return false;
            why=null;if(dry)return true;
            Replaying=t;
            try{return StripTrial.Resolve(b,t);}finally{Replaying=null;}
        }
    }
    [HarmonyPatch("NightRun.RunSession","Leave",MethodType.Normal)]
    internal static class HiveStripLeave {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix()=>HiveStrip.Reset();
    }
    [HarmonyPatch(typeof(RoomReplay),nameof(RoomReplay.Run),new[]{typeof(Dictionary<string,object>),typeof(Func<IDictionary<string,string>,RulesConfig>),typeof(Action<int,Battle>)})]
    internal static class HiveStripReplay {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(out CardSchedule __state){
            __state=DrawFromPatch.Schedule;
            DrawFromPatch.Schedule=null;
            HiveStrip.Playback++;
        }
        static void Finalizer(CardSchedule __state){
            HiveStrip.Playback--;
            DrawFromPatch.Schedule=__state;
        }
    }
}
