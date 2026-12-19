using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Invalidate just the affected body cell on discovery and on treatment.
    [HarmonyPatch("NightRun.BattleView","CellSigs",MethodType.Normal)]
    internal static class PatientCell {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(Battle ____b,int[] __0){
            var s=Salvage.For(____b);
            if(s?.Waiting==true)__0[____b.Grid.Index(s.Job)]^=0x35d318;
        }
    }
    [HarmonyPatch("NightRun.BattleView","Target",MethodType.Normal)]
    internal static class PatientTarget {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle ____b,int ____targetId,ref Unit __result){
            if(____targetId!=Vault.PatientId)return true;
            var s=Salvage.For(____b);
            if(s?.Waiting!=true)return true;
            __result=s.Patient;
            return false;
        }
    }
    [HarmonyPatch("NightRun.BattleView","Name",MethodType.Normal)]
    internal static class PatientName {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(Battle ____b,int __0,ref string __result){
            if(__0!=Vault.PatientId||Salvage.For(____b)?.HasVault!=true)return true;
            __result="受伤的拾荒者";return false;
        }
    }
    [HarmonyPatch("NightRun.Rules.Loc","TN",MethodType.Normal)]
    internal static class PatientMenu {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Postfix(string __0,object[] __2,ref string __result){
            if(__0=="nightrun.battle.menu_bleeding" && __2?.Length>0 && __2[0] as string=="受伤的拾荒者")
                __result="受伤的拾荒者 · 需要包扎";
        }
    }
    // HoverInfo asks CartelInfo before falling back to the generic locked-door help.
    [HarmonyPatch("NightRun.BattleView","CartelInfo",MethodType.Normal)]
    internal static class VaultTip {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static string Stock(KeycardPayment card)=>card?.Stock??"无可用权限";
        static void Postfix(Battle ____b,Pos __0,ref string __result){
            if(__result!=null||____b==null)return;
            var core=CoreDefense.For(____b);
            if(core!=null && __0==NorthPlan.Gate && !core.Gate(____b).Open){
                __result="<b>南库门</b>\n完成母机中枢防守后自动开启，无需刷卡。\n阻挡通行和视线。";
                return;
            }
            var s=Salvage.For(____b);
            if(s==null||!s.HasVault||__0!=s.Map.Door||s.Gate(____b).Open)return;
            var error=AccessCard.Read(____b,s,out var dept,out var cmd);
            var line="<b>"+s.Map.Dept+"封存室 · 已上锁</b>\n";
            if(error==null){
                line+="<color=#89E6DF>"+s.Map.Dept+"卡</color>　"+Stock(dept)
                    +"\n<color=#89E6DF>指挥卡</color>　"+Stock(cmd)+"\n";
                if(dept==null&&cmd==null)error="未携带可用的"+s.Map.Dept+"卡或指挥卡。";
            }
            __result=line+(error==null?"相邻左键选择，消耗 "+____b.Cfg.CostOther+" 行动点。\n优先消耗普通卡 1 张，否则扣对应权限 1 次。"
                :"<color=#FF8075>"+error+"</color>")+"\n阻挡通行和视线。";
        }
    }
    [HarmonyPatch("NightRun.BattleView","ClickLock",MethodType.Normal)]
    internal static class VaultMenu {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Hint(Salvage s,string text){
            s.Last="";
            ModReflect.SetStatic(Practice.View,"_hint",text);
            ModReflect.CallStatic(Practice.View,"Refresh",false);
        }
        static bool Prefix(Battle ____b,Door __0,Pos __1){
            var s=Salvage.For(____b);
            if(s==null||!s.HasVault||__0.Id!=s.GateId)return true;
            var a=BattleAction.OpenDoor(Vault.Swipe);
            if(!____b.CanApply(a,out var why)){
                Hint(s,why=="ap"?"行动点不足":"请靠近"+s.Map.Dept+"封存室门口");return false;
            }
            var error=AccessCard.Read(____b,s,out var dept,out var cmd);
            if(error!=null||dept==null&&cmd==null){
                Hint(s,error??("未携带可用的"+s.Map.Dept+"卡或指挥卡"));return false;
            }
            s.Last="";
            void Swipe(string card){
                if(____b.IsOver||!ReferenceEquals(____b,ModReflect.GetStatic<Battle>(Practice.View,"_b"))||
                   s.Gate(____b).Open||!____b.CanApply(a,out _))return;
                AccessCard.Play(a,card);
            }
            bool both=dept!=null&&cmd!=null;
            Action command=()=>Swipe(KeycardPayment.Command);
            Action first=dept!=null?(Action)(()=>Swipe(s.Map.Card)):command;
            ModReflect.CallStatic(Practice.View,"OpenMenu",__1,s.Map.Dept+"封存室",
                dept!=null?"刷"+s.Map.Dept+"卡":"刷指挥卡",first,
                both?"刷指挥卡":null,both?command:null,-1,false);
            return false;
        }
    }

    internal sealed partial class Salvage {
        // Only the live HUD consumes discovery. Simulations and room memory carry
        // the game flags but never a pending or visible banner.
        bool discoveryShown,showingDiscovery;
        string rescueText;
        float rescueUntil,rescueLeft=TrialBag.WarningSeconds;
        internal bool HasRescueNotice=>rescueText!=null||(!discoveryShown&&Waiting);
        internal void SetRescueNotice(string message){
            rescueText=message;
            showingDiscovery=false;
            rescueUntil=0;
            rescueLeft=TrialBag.WarningSeconds;
        }
        internal string RescueNotice(float now,bool blocked){
            if((showingDiscovery&&!Waiting)||(rescueUntil>0&&now>=rescueUntil))
                SetRescueNotice(null);
            if(blocked){
                // A higher-priority warning pauses the timer without reissuing the hint.
                if(rescueUntil>0)rescueLeft=rescueUntil-now;
                rescueUntil=0;
                return null;
            }
            if(!discoveryShown&&Waiting){
                discoveryShown=showingDiscovery=true;
                rescueText="发现受伤的拾荒者！靠近并为其包扎，可获得本房间的"+Map.Dept+"钥匙卡。";
            }
            if(rescueText!=null&&rescueUntil==0)rescueUntil=now+rescueLeft;
            return rescueText;
        }
    }

    // Follow RunSession.OnBartered's ground/held routing, without rolling its random barter table.
    [HarmonyPatch("NightRun.BattleView","RecApply",MethodType.Normal)]
    internal static class PatientReward {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static readonly ConditionalWeakTable<Battle,GameItem> Pending=new ConditionalWeakTable<Battle,GameItem>();
        delegate List<GameItem> Ground(List<string> ids,string source,out int lost);
        static void Postfix(Battle ____b,BattleAction __0,bool __result){
            if(!__result||____b==null||Practice.Is(____b)||HiveStrip.Playback!=0)return;
            // Retry only on a successful action in the same active room, never on idle frames.
            if(__0.Type!=ActionType.Rescue||__0.TargetId!=Vault.PatientId){
                if(!____b.IsOver && Pending.TryGetValue(____b,out _) &&
                   ReferenceEquals(____b,ModReflect.GetStatic<Battle>("NightRun.RunSession","Current")) &&
                   Salvage.For(____b) is Salvage site)Retry(____b,site);
                return;
            }
            var s=Salvage.For(____b);
            if(s==null||!s.HasVault||!s.Helped||s.Awarded)return;
            try {
                if(!ReferenceEquals(____b,ModReflect.GetStatic<Battle>("NightRun.RunSession","Current")))return;
                s.Awarded=true;
                s.Last=Drop(____b,s.Map.Card);
            }catch(Exception ex){
                Director.Warn("救援交付 "+ex.GetType().Name);
                s.Last="已救援 · 钥匙卡交付异常，请检查地面和背包";
                s.SetRescueNotice(s.Last);
            }
        }
        internal static bool Retry(Battle b,Salvage s){
            if(!Pending.TryGetValue(b,out _))return false;
            try { s.Last=Drop(b,s.Map.Card); }
            catch(Exception ex){
                Director.Warn("领取暂存卡 "+ex.GetType().Name);
                s.Last="取卡失败，请核对地面和背包";
                s.SetRescueNotice(s.Last);
            }
            return true;
        }
        internal static string Drop(Battle b,string card){
            var site=Salvage.For(b);
            string name=site.Map.Dept+"钥匙卡";
            const string session="NightRun.RunSession", bridge="NightRun.GameBridge";
            var spawn=ModReflect.StaticMethod<Ground>(bridge,"SpawnLootIds");
            var loot=ModReflect.GetStatic<List<GameItem>>(session,"_loot");
            var held=ModReflect.GetStatic<List<GameItem>>(session,"_barterHeld");
            Pending.TryGetValue(b,out var previous);
            if(previous!=null && !held.Contains(previous)){
                Pending.Remove(b);
                site.SetRescueNotice("暂存卡已由长夜处理");
                return "暂存卡已由长夜处理";
            }
            var got=spawn(new List<string>{card},"nightrun.barter",out _);
            if(got!=null && got.Count>0){
                loot.AddRange(got);
                if(previous!=null){
                    Pending.Remove(b);
                    held.Remove(previous);
                    previous.Destroy();
                }
                ModReflect.CallStatic(session,"RegisterFound",got);
                HiveLog.Write(b,"[战斗] "+(previous==null?"救援成功，":"")+name+"已掉落。");
                site.SetRescueNotice((previous==null?"救援成功！拾荒者留下了一张":"已掉落")+name+"，请从地面拾取。");
                return "已掉落"+name+" · 请从地面拾取";
            }
            if(previous==null){
                var spare=ModReflect.CallStatic(bridge,"SpawnById",card,0,0) as GameItem;
                if(spare==null)throw new InvalidOperationException(card);
                held.Add(spare);
                Pending.Add(b,spare);
                HiveLog.Write(b,"[战斗] 救援成功，地面已满，"+name+"已暂存。");
            }
            site.SetRescueNotice((previous==null?"救援成功！":"")+"地面已满，"+name+"已暂存，腾出地面空间后再行动即可掉落。");
            return "地面已满 · 钥匙卡已暂存，腾出地面空间后再行动即可掉落";
        }
    }
}
