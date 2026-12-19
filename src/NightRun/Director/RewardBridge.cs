using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal sealed class AiParticipation
    {
        static readonly ConditionalWeakTable<Battle,AiParticipation> Live = new ConditionalWeakTable<Battle,AiParticipation>();
        static readonly ConditionalWeakTable<RouteNode,AiParticipation> Rooms = new ConditionalWeakTable<RouteNode,AiParticipation>();
        internal const string ModId = NightRun.NightRunMod.Id;
        internal const string LegacyId = "local.nightrun_rat_director";

        // Read through until the next normal save. Empty is a valid native value.
        // Never migrate state across slots, write during replay, or erase the legacy record.
        internal static string Read(string key, string fallback) =>
            ModHelper.GetModData(ModId,key,null) ?? ModHelper.GetModData(LegacyId,key,fallback);
        internal int Opportunities, Executed;
        internal bool Claimed, AdvancedGranted;
        internal Route Route;
        internal RouteNode Node;
        internal ChallengeReward Pool;
        int pending = -1;
        CardSchedule next, now;
        bool online;
        internal static AiParticipation Get(Battle b) => b!=null && Live.TryGetValue(b,out var p) ? p : null;

        internal static void Register(Battle b, Route route, RouteNode node, bool dev)
        {
            if (dev || route==null || node==null || !node.Boss || node.Done || node.PrizeJudged ||
                b==null || !b.Boss || b.IsOver || b.BossCleared ||
                (b.LedgerRoom ? route.SiteId!=Sites.CartelId : route.SiteId!=Sites.RatId)) return;
            if (Live.TryGetValue(b,out _)) return;
            var p=Rooms.GetValue(node,_=>new AiParticipation {
                Route=route, Node=node, Pool=ChallengeReward.ForRun(route,b.Cfg)
            });
            if (p.Route!=route || p.Claimed) return;
            p.Reset();
            Live.Add(b,p);
        }
        void Reset() { pending=-1; next=now=null; online=false; }
        internal void Begin(int round) { Reset(); pending=round; }
        internal void Exclude() => Reset();
        internal void Stage(CardSchedule draw,CardSchedule moves,bool valid)
        {
            if (draw.IsFixture || draw.Origin==LedgerOrigin.Playback || pending!=draw.Round-1) return;
            next=draw; now=moves; online=valid;
        }
        internal static bool Applied(Battle b,CardSchedule draw,CardSchedule moves)
        {
            if(draw==null || !ReferenceEquals(draw.Battle,b)) return false;
            if(draw.Current!=null && draw.Current.Values.Any(o=>o.Success && o.Used!=null)) return true;
            foreach(var x in draw.Applied)
            {
                var u=b.Find(x.Key);
                if(draw.IsLedger ? LedgerSelection.Adopted(draw,u,x.Value) :
                    u!=null && !u.Down && u.Cards!=null && u.Cards.DrawnRound==draw.Round &&
                    u.Cards.Drawn==(int)x.Value) return true;
            }
            return moves!=null && moves.Battle==b && (moves.Devours.Values.Any(x=>x.Devoured) ||
                moves.Moves.Values.Any(x=>x.UsedLanding.HasValue && x.UsedLanding==x.ResolvedAt));
        }
        internal void Complete(Battle b)
        {
            if (pending<0 || (b.Round!=pending+1 && !b.IsOver && !b.Cleared)) return;
            try
            {
                Opportunities++;
                if (online && Applied(b,next,now)) Executed++;
            }
            finally { Reset(); }
        }
        internal bool CanAward(Battle b,Route route,RouteNode node) =>
            !Claimed && route!=null && ReferenceEquals(route,Route) && ReferenceEquals(node,Node) &&
            node!=null && node.Boss && b.Boss && b.BossCleared && b.ObjectiveDone &&
            b.Outcome==Outcome.Left && !b.Player.Down;

        internal string Ticket => Route.Seed.ToString("X16")+"-"+Node.Id;
        internal string Key => Pool.Ledger ? "whale_cartel_claim" : "whale_rat_claim";
        internal int Award(IList items,Func<string,object> spawn,Action remember,out bool core)
        {
            core=false;
            if (Claimed || items==null || items.IsReadOnly || items.IsFixedSize) return 0;
            var ids=Pool.Roll(ChallengeReward.Seed(Route.Seed,Node.Id,Pool.Ledger),Pool.Full);
            Claimed=true;
            int count=0;
            foreach(string id in ids)
            {
                try
                {
                    var item=spawn(id);
                    if (item==null) { Director.Warn("无法生成悬赏物品 "+id); continue; }
                    items.Add(item);
                    count++;
                    if (Pool.Full && id==ids[ids.Count-1]) AdvancedGranted=true;
                    if(id==ChallengeReward.Core) core=true;
                }
                catch(Exception e) { Director.Warn("悬赏物品 "+id+" "+e.GetType().Name); }
            }
            if (count==0) Claimed=false;
            else remember();
            return count;
        }
    }

    // OpenCapture also runs outside boss fights. Scope the extra items to this exact
    // call so supplies, the original trophy and the game's ground fallback stay intact.
    [HarmonyPatch("NightRun.RunSession","OpenCapture",MethodType.Normal)]
    internal static class CaptureScope
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Capture == null);

        [ThreadStatic] internal static Battle Current;
        internal static void Prefix(Battle __0,out Battle __state) { __state=Current; Current=__0; }
        internal static void Finalizer(Battle __state) { Current=__state; }
    }

    [HarmonyPatch("NightRun.RunSession","ShowCapture",MethodType.Normal)]
    internal static class RewardBridge
    {
        static bool Prepare() => !DirectorHost.UseLegacy && (NightRunApi.Capture == null);

        internal static void Prefix(string __0,object __1,bool __3,Route ____route,RouteNode ____node,bool ____devRoute)
        {
            try
            {
                if (__3 || ____devRoute || __0!="nightrun.run.capture_title") return;
                var b=CaptureScope.Current;
                var p=AiParticipation.Get(b);
                if (p==null || !p.CanAward(b,____route,____node)) return;
                if(AiParticipation.Read(p.Key,"")==p.Ticket) { p.Claimed=true; return; }
                int count=p.Award(__1 as IList,id=>ModReflect.CallStatic("NightRun.GameBridge","SpawnById",id,0,0),
                    ()=>ModHelper.SetModData(AiParticipation.ModId,p.Key,p.Ticket),out bool core);
                if(count==0) return;
                var msg=$"流窜AI悬赏 · {p.Pool.Points}/{p.Pool.Maximum} 点 · 指挥 {p.Executed}/{p.Opportunities} 轮 · 缴获 +{count}";
                if(core) msg+=" · 神经核心模组（无限制）";
                else if(p.AdvancedGranted) msg+=" · 含高级缓存";
                Director.Notify(msg);
            }
            catch(Exception e) { Director.Warn("发放悬赏失败，保留原版缴获 "+e.GetType().Name); }
        }
    }

    public sealed partial class Director
    {
        internal static void Warn(string text)
        {
            try { ChallengeBridge.Active?.log?.Warning(text); } catch(Exception) {}
        }
        static Action<string> toastInfo;
        internal static void PrepareToast()=>toastInfo??=ModReflect.StaticMethod<Action<string>>(typeof(Battle).Assembly.GetType("NightRun.Toast"),"Info");
        internal static void Notify(string text)
        {
            try
            {
                ChallengeBridge.Active?.log?.Log(text);
                PrepareToast();
                toastInfo(text);
            }
            catch(Exception e) { Warn("原版提示 "+e.GetType().Name); }
        }
        void RegisterReward(Battle b)
        {
            try
            {
                if(!b.Boss || !RunActive() || !IsLiveBoss(b)) return;
                AiParticipation.Register(b,ModReflect.GetStatic<Route>(session,"_route"),
                    ModReflect.GetStatic<RouteNode>(session,"_node"),ModReflect.GetStatic<bool>(session,"_devRoute"));
                AiParticipation.Get(b)?.Begin(b.Round);
            }
            catch(Exception e) { Warn("读取挑战资格失败 "+e.GetType().Name); }
        }
    }
}
