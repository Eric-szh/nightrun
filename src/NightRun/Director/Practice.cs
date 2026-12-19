using System;
using NightRun.Rules;
using TestKit=NightRun.Rules.Loadout;

namespace NightRunRatDirector {
    // Never start or assign RunSession. Keep the trial inventories separate from the shop.
    internal sealed class Practice {
        internal const string View="NightRun.BattleView";
        // CartelPush was introduced alongside the new dressing rules in 0.3.4.
        // Detect the loaded rules in both Unity and the isolated test harness.
        internal static readonly bool NewDressings = Enum.IsDefined(typeof(CardKind), "CartelPush");
        // Only populated by the separate offline rules harness.
        internal static Practice Current=null;
        internal ClawLooks Looks;
        internal readonly StripTrial Strip = new StripTrial();
        internal readonly TrialBag Bag = new TrialBag();
        internal bool StorageOpen=>Strip.Open||Bag.Open;
        internal readonly Battle Room;
        internal readonly TestKit Kit;
        internal readonly RulesConfig Config;
        internal int Modules=1;
        internal bool Drop;
        internal static bool Is(Battle b)=>b!=null && ReferenceEquals(Current?.Room,b);
        // Wrap an existing battle without constructing a trial kit or replacing Current.
        internal readonly bool Exploring;
        internal Practice(Battle room,StripTrial strip){
            Exploring=true;Room=room;Strip=strip;Bag.Exploring=true;
        }
        internal Practice(int k,int level,ulong seed):this(k,level,seed,-2){}
        internal Practice(int k,int level,ulong seed,int model):this(k,level,seed,model,false){}
        internal Practice(int k,int level,ulong seed,int model,bool control){
            Config=new RulesConfig();
            var w=GunMods.Spec("smg",Array.Empty<string>(),Config);
            Kit=new TestKit{Right=HeldItem.Of(w)};
            if(control&&model>=-1){
                // This is a rules-only option in the isolated drill. No inventory item is minted.
                var zap=HeldItem.Of(Weapons.Melee("stun_gun",WeaponClass.Shock,Config));
                zap.Loaded=zap.Cap=8;
                Kit.Left=zap;
                w=GunMods.Spec("handmade_pistol",Array.Empty<string>(),Config);
                Kit.Right=HeldItem.Of(w);
            }
            Kit.Ammo[AmmoKeys.Key(w.Caliber,AmmoKind.Standard)]=120;
            Kit.Items[(int)ItemKind.BasicBandage]=6;
            Kit.Items[(int)ItemKind.Flashbang]=6;
            Kit.Items[(int)ItemKind.HemoBandage]=3;
            Kit.Items[(int)(NewDressings?ItemKind.OintmentBandage:ItemKind.BloodBag)]=2;
            var def=HiveDistrict.Stops[k];
            var rs=new RoomSetup{SiteId=HiveSite.Id,Difficulty=(RunDifficulty)level,Loadout=Kit,
                Private=def.Group.Layouts[0].Private,Dark=def.Group.Kind==RoomKind.Sneak,
                Objective=def.Group.Kind==RoomKind.Fetch?RoomObjective.Fetch:def.Group.Kind==RoomKind.Clear?RoomObjective.Clear:RoomObjective.Sneak};
            if(k!=6 && (model==-2||HiveOptions.At(level).Alarm))rs.Alarm=new RoomAlarm{Cell=Station.All[k].Bell,State=AlarmState.Armed};
            HivePatrol.Prepare(k,rs);
            if(model>=-1){Frames.Trial(rs,k,seed,model);HiveModifiers.Trial(rs);}
            Room=new Battle(rs,Config,seed){RecordEvents=true};
        }
        internal void PickupCard(Salvage s){
            if(!Drop||!Is(Room)||!ReferenceEquals(Salvage.For(Room),s))return;
            try{
                if(!Bag.Loadout.CollectCard(s.Map.Card)){
                    s.Last="背包和口袋已满 · 腾出空间后拾卡";
                    s.SetRescueNotice(s.Last);
                    return;
                }
                Drop=false;
                s.SetRescueNotice(null);
                s.Last="已拾取"+s.Map.Dept+"钥匙卡";
            }catch(Exception e){
                Director.Warn("试战拾卡 "+e.GetType().Name);
                s.Last="未能拾取钥匙卡，请检查背包后重试";
                s.SetRescueNotice(s.Last);
            }
        }
        internal bool Apply(BattleAction a){
            var s=Salvage.For(Room);
            bool swipe=a.Type==ActionType.OpenDoor&&a.TargetId==Vault.Swipe;
            bool module=a.Type==ActionType.Search&&a.TargetId==CoreDefense.Activate;
            if(swipe&&!Is(Room))return false;
            var payment=swipe?AccessCard.Reserve(Room,s):null;
            if(swipe&&payment==null)return false;
            if(module&&Modules<=0){
                if(CoreDefense.For(Room) is CoreDefense core)core.Last="缺少指挥芯片";
                return false;
            }
            a.ActorId=Room.Player.Id;
            if(!Room.Apply(a))return false;
            if(swipe)AccessCard.Finish(Room,payment);
            if(module)Modules--;
            if(a.Type==ActionType.Rescue&&a.TargetId==Vault.PatientId&&s?.Helped==true&&!s.Awarded){
                s.Awarded=Drop=true;s.Last="钥匙卡已掉落 · 请原地拾取";
                s.SetRescueNotice("救援成功！"+s.Map.Dept+"钥匙卡已掉落，请原地拾取。");
            }
            return true;
        }
    }
}
