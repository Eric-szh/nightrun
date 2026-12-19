using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector {
    internal static class AccessCard {
        [ThreadStatic] internal static string Requested;
        internal static void Play(BattleAction action,string card=null){
            try {
                Requested=card;
                ModReflect.CallStatic("NightRun.BattleView","Do",action,"当前无法互动");
            } finally {Requested=null;}
        }
        static Func<GameItem,bool> inKnife;
        static Func<Battle> current;
        static bool Available(GameItem item) =>
            !GeneralHelper.IsItemLocked(item) && GeneralHelper.IsItemOwned(item) &&
            !(inKnife??=ModReflect.StaticMethod<Func<GameItem,bool>>("NightRun.KnifeSlots","InKnife"))(item);
        // The native after-hours list includes owned items on the floor.
        // Only traverse the three equipped roots, including nested containers.
        internal static string Read(Battle b,Salvage s,out KeycardPayment department,out KeycardPayment command){
            department=command=null;
            if(HiveStrip.Playback!=0)return "回放中不可刷卡";
            try{
                GameSlotInventory left,back,right;
                if(Practice.Is(b)){
                    var kit=Practice.Current.Bag.Loadout;
                    if(kit==null)return "试战背包未就绪";
                    left=kit.Left;back=kit.Back;right=kit.Right;
                }else{
                    if(Practice.Current!=null || !ReferenceEquals(b,(current??=ModReflect.StaticMethod<Func<Battle>>("NightRun.RunSession","get_Current"))()))
                        return "当前战局不可刷卡";
                    var store=EmporiumEntry.Instance;
                    if(store is null)return "外出背包未就绪";
                    left=store.afterhourPocketSlotInvLeft;back=store.afterhourPocketSlotInvBackpack;right=store.afterhourPocketSlotInvRight;
                }
                var items=new List<GameItem>();
                void Collect(GameSlotInventory slot){
                    if(slot?.childItem!=null)items.AddRange(GraphUtils.FindAllChildrenType<GameItem>(slot,null,null));
                }
                Collect(back);Collect(right);Collect(left);
                KeycardPayment.Read(items,s.Map.Card,Available,out department,out command);
                return null;
            }catch(Exception){
                department=command=null;
                return "无法读取背包，请重新打开背包后再试";
            }
        }
        internal static KeycardPayment Reserve(Battle b,Salvage s){
            if(s==null||!s.HasVault||s.Gate(b).Open)return null;
            bool cmd=Requested==KeycardPayment.Command;
            if(!cmd&&Requested!=s.Map.Card){s.Last="点击封存室门，选择"+s.Map.Dept+"卡或指挥卡";return null;}
            var error=Read(b,s,out var department,out var command);
            var card=cmd?command:department;
            if(card==null)s.Last=error??("缺少可用的"+(cmd?"指挥":s.Map.Dept)+"卡或对应次数");
            return card;
        }
        internal static GameItem FindModule()=>EmporiumEntry.Instance?.GetAllAfterhourOwnedItems()?.FirstOrDefault(i=>i!=null&&i.identifier==CoreDefense.Module&&Available(i));
        internal sealed class Payment { internal GameItem Chip; internal KeycardPayment Card; }
        internal static bool Allow(Battle battle,BattleAction a,ref bool result,out Payment state){
            state=null;
            if(Practice.Is(battle)){result=Practice.Current.Apply(a);return false;}
            if(a.Type==ActionType.Search&&a.TargetId==CoreDefense.Activate&&CoreDefense.For(battle) is CoreDefense core){
                result=false;
                var module=FindModule();
                if(module==null){core.Last="背包缺少密码解序器芯片（指挥）";return false;}
                state=new Payment{Chip=module};return true;
            }
            if(a.Type!=ActionType.OpenDoor||a.TargetId!=Vault.Swipe)return true;
            var s=Salvage.For(battle);
            if(s==null)return true;
            result=false;
            if(s.Gate(battle).Open)return false;
            try{
                var node=ModReflect.GetStatic<RouteNode>("NightRun.RunSession","_node");
                if(!Station.HasSupply(node,s.DoorId,s.Map)){
                    s.Last="封存室未就绪，未扣卡";return false;
                }
                var card=Reserve(battle,s);
                if(card==null)return false;
                state=new Payment{Card=card};return true;
            }catch(Exception e){Director.Warn("门禁检查 "+e.GetType().Name);s.Last="无法读取背包，未扣卡";return false;}
        }
        internal static void After(Battle battle,bool result,Payment state){
            if(!result||state==null)return;
            if(state.Card==null){
                var chip=state.Chip;
                if(CoreDefense.For(battle)?.Elapsed==0){
                    if(chip.unitCount>1){chip.unitCount--;chip.Validate();}else chip.Destroy();
                }
                return;
            }
            Finish(battle,state.Card);
        }
        internal static void Finish(Battle b,KeycardPayment card){
            var s=Salvage.For(b);
            if(s==null||!s.Gate(b).Open)return;
            try {
                if(!card.Pay(b,out int remaining)){s.Last="扣卡状态异常，请检查卡片剩余次数";return;}
                s.Last=s.Map.Dept+"封存室已开 · "+(remaining<0?"卡已消耗":"权限剩余 "+remaining+" 次");
            } catch(Exception e) {Director.Warn("门禁结算 "+e.GetType().Name);s.Last="门禁结算异常，请核对卡片次数";}
        }
    }
    internal static class CoreClick {
        internal static bool Allow(Battle battle,Door d){
            var s=CoreDefense.For(battle);
            if(s==null||s.GateId!=d.Id)return true;
            Director.CoreUse(battle,s,true);return false;
        }
    }
    internal static class BattleOpened {
        [ThreadStatic] internal static Battle Opening;
        internal static void Before(Battle battle,out Battle state){
            state=Opening;
            Opening=Director.HiveAvailable && HiveStrip.Playback==0 && HiveCommand.InDistrict(battle)?battle:null;
            if(Opening!=null && Practice.Current==null)RoomParts.Enter(Opening);
        }
        internal static void After(Battle battle) {
            ChallengeBridge.Active?.TrackBattle(battle);
            HiveStrip.Bind(battle);
        }
        internal static void Restore(Battle state)=>Opening=state;
    }

    internal static class BattleClosed {
        internal static void Before()=>HiveStrip.LeaveRoom();
        internal static void After() {
            FieldMarks.CloseView();
            ChallengeBridge.Active?.TrackBattle(null);
        }
    }

    // Also release the view on session teardown without a normal room exit.
    internal static class BattleSessionEnded {
        internal static void After(bool sourceValue) {
            if(!sourceValue) { SceneWarmup.Cancel(); HiveStrip.Reset(); FieldMarks.CloseView(); ChallengeBridge.Active?.TrackBattle(null); }
        }
    }

    public sealed partial class Director
    {
        private Battle fieldBattle;
        internal static bool CanInsert(Battle b,CoreDefense c,bool door=false){
            if(c.Prep>0){c.Last=c.Prep==2?CoreDefense.Warning:"结束本回合后第一波抵达";return false;}
            if(c.Holding){c.Last="防守仍在进行";return false;}
            if(c.Ready){c.Last="进入南库，搜齐三箱后撤离";return false;}
            if(door||b.Player.Pos!=NorthPlan.Center){c.Last="请站到 L09（12列9行），左键点击中央终端";return false;}
            if(!b.CanApply(BattleAction.Search(CoreDefense.Activate),out var why)){
                c.Last=why=="ap"?"行动点不足":"当前无法启动中央终端";return false;
            }
            return true;
        }
        internal static void CoreUse(Battle b,CoreDefense c,bool door=false){
            if(CanInsert(b,c,door))AccessCard.Play(BattleAction.Search(CoreDefense.Activate));
        }
    }
}
