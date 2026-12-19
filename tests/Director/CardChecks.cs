using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

// Only UI callbacks are substituted. TagSystem and HackedKeycardHelper are the installed game versions.
internal sealed class CardFixture : GameItem
{
    private CardFixture():base("",null) {}
    public bool Destroyed;
    // Model one compartment without constructing a Unity PixelWindow.
    internal GameSlotInventory? Compartment;
    public override System.Collections.Generic.List<GraphNodeStorage> children=>
        Compartment==null?base.children:new System.Collections.Generic.List<GraphNodeStorage>{Compartment};
    public override void Destroy() { Destroyed=true; }
    public override void Validate() { modifiedState=state.Clone(); }
    public static bool SyncTags(GameItem __instance) { __instance.Validate(); return false; }
    public static CardFixture Make(string id)
    {
        var card=(CardFixture)RuntimeHelpers.GetUninitializedObject(typeof(CardFixture));
        card.identifier=id;
        typeof(GameItem).GetField("<unitCount>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(card,1);
        card.state=new TagSystem();
        if(id=="hacked_blank_keycard") card.EnableTag("HACKED_KEYCARD_TAG",true);
        card.Validate();
        return card;
    }
    internal static GameSlotInventory Pocket(GameItem? item=null){
        var slot=(GameSlotInventory)RuntimeHelpers.GetUninitializedObject(typeof(GameSlotInventory));
        if(item!=null){
            if(!item.AddParent(slot))throw new Exception("card attachment");
            typeof(GameSlotInventory).GetField("currentItem",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(slot,item);
        }
        return slot;
    }
}
internal static class CardChecks
{
    const BindingFlags stat=BindingFlags.Static|BindingFlags.NonPublic;
    static void Need(bool value,string reason){if(!value)throw new Exception(reason);}
    internal static void Menu(Assembly mod,Battle b,string? first,string? second,string contains){
        var view=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!;
        var gate=b.Doors.Single();
        var field=view.GetField("_b",stat)!;
        var saved=field.GetValue(null);
        int ap=b.Player.AP;
        try{
            field.SetValue(null,b);
            var info=(string?)view.GetMethod("CartelInfo",stat)!.Invoke(null,new object[]{gate.Pos});
            Need(info!=null&&info.Contains(contains)&&!info.Contains("线缆")&&!info.Contains("撬棍"),"gate hover "+info+" expected "+contains);
            Probe.First=Probe.Second=Probe.HintText=null;Probe.Selected=Probe.SecondAction=null;
            var click=mod.GetType("NightRunRatDirector.VaultMenu")!.GetMethod("Prefix",stat)!;
            Need(!(bool)click.Invoke(null,new object[]{b,gate,gate.Pos})!,"not intercepted");
            if(first==null)Need(Probe.HintText?.Contains(ap==0?"行动点不足":"未携带")==true,"missing reason "+Probe.HintText);
            Need(Probe.First==first&&Probe.Second==second&&(Probe.Selected!=null)==(first!=null)&&
                (Probe.SecondAction!=null)==(second!=null),"gate options "+Probe.First+"/"+Probe.Second+" expected "+first+"/"+second);
            Need(!gate.Open&&gate.Locked&&b.Player.AP==ap,"preview spent AP");
        }finally{field.SetValue(null,saved);}
    }
    internal static void Trial(Assembly mod,object p,Battle room,string id,string dept,int level){
        const BindingFlags inst=BindingFlags.NonPublic|BindingFlags.Instance;
        var type=p.GetType();
        var bag=type.GetField("Bag",inst)!.GetValue(p)!;
        var kit=Activator.CreateInstance(mod.GetType("NightRunRatDirector.TrialLoadout")!,true)!;
        bag.GetType().GetField("Loadout",inst)!.SetValue(bag,kit);
        void Equip(string name,GameItem? item)=>kit.GetType().GetField(name,inst)!.SetValue(kit,item?.parentInventory??CardFixture.Pocket(item));
        var req=mod.GetType("NightRunRatDirector.AccessCard")!.GetField("Requested",stat)!;
        var gate=room.Doors.Single();
        int ap=room.Player.AP;
        bool Swipe(string card){
            req.SetValue(null,card);
            try{return (bool)type.GetMethod("Apply",inst)!.Invoke(p,new object[]{BattleAction.OpenDoor(813)})!;}
            finally{req.SetValue(null,null);}
        }
        string label="刷"+dept+"卡",cmd="刷指挥卡";
        var ordinary=CardFixture.Make(id);
        ordinary.EnableTag("IS_OWNED_TAG",true);ordinary.Validate();
        var multi=CardFixture.Make("hacked_blank_keycard");
        multi.EnableTag("IS_OWNED_TAG",true);multi.Validate();
        var key=HackedKeycardHelper.GetKeycardLockId(id);
        int Charges(string lockId)=>HackedKeycardHelper.GetCharges(multi,lockId);
        const string command="LOCK_ID_COMMAND";
        HackedKeycardHelper.AddCharges(multi,command,20);
        Menu(mod,room,null,null,"未携带");
        Need(!Swipe(id)&&!Swipe("cmd_keycard")&&room.Player.AP==ap,"phantom permissions");
        Equip("Right",multi);
        Menu(mod,room,cmd,null,"20 次");
        Need(!Swipe(id)&&Charges(command)==20,"wrong permission");
        HackedKeycardHelper.AddCharges(multi,command,-20);
        Menu(mod,room,null,null,"未携带");
        Need(!Swipe("cmd_keycard")&&room.Player.AP==ap,"depleted card");
        HackedKeycardHelper.AddCharges(multi,command,20);
        Equip("Right",null);
        // Exercise the pending reward first with no space, then a free pocket.
        var state=mod.GetType("NightRunRatDirector.Salvage")!.GetMethod("For",stat)!.Invoke(null,new object[]{room})!;
        kit.GetType().GetField("pendingCard",inst)!.SetValue(kit,ordinary);
        var pickup=type.GetMethod("PickupCard",inst)!;
        pickup.Invoke(p,new[]{state});
        Need((bool)type.GetField("Drop",inst)!.GetValue(p)!&&ordinary.parentInventory==null,"full bag lost reward");
        Equip("Left",null);
        Probe.Receiver=(GameSlotInventory)kit.GetType().GetField("Left",inst)!.GetValue(kit)!;
        Probe.Free=1;
        try{
            pickup.Invoke(p,new[]{state});pickup.Invoke(p,new[]{state});
            Need(!(bool)type.GetField("Drop",inst)!.GetValue(p)!&&ReferenceEquals(Probe.Receiver.childItem,ordinary),"retry pickup");
        }finally{Probe.Receiver=null;Probe.Tool=null;Probe.Slot=null;}
        Menu(mod,room,label,null,"1 张");
        var pack=CardFixture.Make("backpack_medium");
        pack.Compartment=ordinary.parentInventory as GameSlotInventory??throw new Exception("missing pickup slot");
        Equip("Left",null);Equip("Back",pack);
        Menu(mod,room,label,null,"1 张");
        Equip("Right",multi);
        HackedKeycardHelper.AddCharges(multi,key,2);
        Menu(mod,room,label,cmd,"1 张 + 2 次");
        room.Player.AP=0;
        Menu(mod,room,null,null,"1 张 + 2 次");
        Need(!Swipe(id)&&!ordinary.Destroyed&&Charges(command)==20&&!gate.Open,"no AP");
        room.Player.AP=ap;
        Menu(mod,room,label,cmd,"20 次");
        if(level==2)Equip("Back",null);
        Need(Swipe(level==1?"cmd_keycard":id)&&gate.Open,"trial swipe");
        Need(ordinary.Destroyed==(level==0)&&Charges(command)==(level==1?19:20)&&
            Charges(key)==(level==2?1:2)&&!multi.Destroyed,"wrong debit");
        Need(!Swipe(id)&&room.Player.AP==ap-room.Cfg.CostOther,"duplicate debit");
        Console.WriteLine($"PASS trial gate {dept} level={level} none/command/department/both AP preview debit");
    }
    internal static void Run(Assembly mod,Harmony harmony,Battle b,int door,string dept)
    {
        if(!patched){
            harmony.Patch(typeof(GameItem).GetMethod("ValidateShapeState")!,
                prefix:new HarmonyMethod(typeof(CardFixture).GetMethod("SyncTags")!));
            patched=true;
        }
        var payment=mod.GetType("NightRunRatDirector.KeycardPayment")!;
        var select=payment.GetMethod("Select",stat)!;
        var access=mod.GetType("NightRunRatDirector.AccessCard")!;
        var post=access.GetMethod("Postfix",stat)!;
        var pre=access.GetMethod("Prefix",stat)!;
        const string command="cmd_keycard";
        var skipped=CardFixture.Make(dept);
        object? Pick(string id,params GameItem[] bag)=>select.Invoke(null,new object[]{
            bag,id,(Func<GameItem,bool>)(x=>!ReferenceEquals(x,skipped))});
        void Finish(bool ok,object? req){var type=access.GetNestedType("Payment",BindingFlags.NonPublic)!;var state=Activator.CreateInstance(type)!;type.GetField("Card",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(state,req);post.Invoke(null,new object?[]{b,ok,state});}
        string Key(string id)=>HackedKeycardHelper.GetKeycardLockId(id);
        var multi=CardFixture.Make("hacked_blank_keycard");
        var empty=CardFixture.Make("hacked_blank_keycard");
        var blank=CardFixture.Make("blank_keycard");
        int Balance(string id)=>HackedKeycardHelper.GetCharges(multi,Key(id));
        Need(Pick(dept,empty,blank)==null,"empty card");
        HackedKeycardHelper.AddCharges(multi,Key(command),1);
        HackedKeycardHelper.AddCharges(multi,Key("sci_keycard"),3);
        Need(Pick(dept,multi)==null,"implicit command or wrong type");
        HackedKeycardHelper.AddCharges(multi,Key(dept),2);
        var once=CardFixture.Make(dept);
        object? r=Pick(dept,empty,multi,once);
        Need(r!=null && Balance(dept)==2,"selection cost");
        Finish(false,r); Finish(true,r);
        Need(!once.Destroyed && Balance(dept)==2,"premature commit");
        if(b.Doors.Count>0){
            var d=b.Doors.Single();d.Locked=false;d.Open=true;
        }else b.Containers[door].Searched=true;
        Finish(true,r);
        Need(once.Destroyed && Balance(dept)==2,"ordinary priority");
        r=Pick(dept,skipped,empty,multi);
        Finish(false,r);
        Need(Balance(dept)==2,"failure");
        Finish(true,r);Finish(true,r);
        Need(Balance(dept)==1 && Balance(command)==1 && !skipped.Destroyed,"repeated debit");
        object?[] input={b,BattleAction.Search(door),true,null};
        Need((bool)pre.Invoke(null,input)! && input[3]==null && Balance(dept)==1,"reopened box");
        Finish(true,Pick(dept,multi));
        Need(Balance(dept)==0 && Pick(dept,multi)==null && Balance(command)==1,"last departmental charge");
        Finish(true,Pick(command,multi));
        Need(Balance(command)==0 && Balance("sci_keycard")==3 && !multi.Destroyed,"other permissions");
        HackedKeycardHelper.AddCharges(empty,Key(dept),1);
        Finish(true,Pick(dept,empty));
        Need(!empty.Destroyed && HackedKeycardHelper.GetTotalCharges(empty)==0,"keep empty card");
        HackedKeycardHelper.AddCharges(empty,Key(dept),1);
        Need(Pick(dept,empty)!=null,"refill");
        Console.WriteLine($"PASS keycard {dept} priority empty refill wrong-type manual-command failure reopen duplicate");
    }
    static bool patched;
}
