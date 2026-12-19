using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using NightRun.Rules;

if (args.Length != 5) throw new ArgumentException("Pass the companion DLL and game Managed directory.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(args[1], name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
try{Run(args[0],ulong.Parse(args[2]),args[3],args[4]);}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}

static void Run(string dll, ulong seeds,string atlasPath,string output)
{
    const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
    var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    Type T(string name) => mod.GetType("NightRunRatDirector." + name, true)!;
    object Call(string type, string method, params object[] inputs) => T(type).GetMethod(method, stat)!.Invoke(null, inputs)!;
    void Need(bool ok, string text) { if (!ok) throw new Exception(text); }


    // Supply the two real manifest dependencies in the isolated test process.
    var mods=(List<LoadedMod>)typeof(ModLoader).GetField("mods",stat|BindingFlags.Public)!.GetValue(null)!;
    Need(mods.Count==0,"expected isolated process");
    mods.Add(new LoadedMod{Assembly=typeof(Battle).Assembly,IsEnabled=true,Manifest=new ModManifest{ID="nightrun"}});

    var harmony=new Harmony("local.nightrun_rat_director.hivetrial");
    HiveTestVersion.Configure(mod);
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    harmony.CreateClassProcessor(mod.GetType("NightRun.ReturnStoreAddPatch",true)!).Patch();
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();

    const BindingFlags all=stat|BindingFlags.Public;
    Type N(string n)=>typeof(Battle).Assembly.GetType("NightRun."+n,true)!;
    var battleView=N("BattleView");
    var currentView=battleView.GetField("_b",all)!;
    foreach(var name in new[]{"Allow","Hint"})
        harmony.Patch(T("VaultMenu").GetMethod(name,stat)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("OmitUi")!));
    foreach(var name in new[]{"Menu","Hint"})
        harmony.Patch(T("StripTrial").GetMethod(name,stat)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("OmitUi")!));
    harmony.Patch(T("StripGrid").GetMethod("get_AllRemoved",BindingFlags.Instance|BindingFlags.NonPublic)!,
        prefix:new HarmonyMethod(typeof(Probe).GetMethod("ReadMachine")!));
    harmony.Patch(N("ProbeLog").GetMethod("Line",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("Mute")!));
    // Keep both setup actions, omit Unity-only diagnostic output in the isolated CLR.
    harmony.Patch(N("RunSession").GetMethod("RoomSetupFor",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoUnityLog")!));
    const BindingFlags priv=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    object Field(object o,string name)=>o.GetType().GetField(name,priv)!.GetValue(o)!;
    object Invoke(object o,string name,params object[] args)=>o.GetType().GetMethod(name,priv)!.Invoke(o,args)!;
    harmony.Patch(T("TrialBag").GetMethod("FailureNotice",priv)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("Notice")!));
    harmony.Patch(T("TrialLoadout").GetMethods(priv).Single(m=>m.Name.StartsWith("<BindFlash>") && m.ReturnType==typeof(void)),transpiler:new HarmonyMethod(typeof(Probe).GetMethod("FixedFrame")!));
    harmony.Patch(battleView.GetMethod("BeginThrow",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoRefresh")!));
    harmony.Patch(typeof(GameItemElement).GetMethod("Validate",priv,Type.EmptyTypes)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoRender")!));
    // Run the installed game's real GraphUtils.TryAcceptAll and GameItem.AddParent.
    // Only slot selection and the physical UI transfer are simulated.
    var findSlot=typeof(GameGridInventory).GetMethod("TryFindOneValidInventorySlot",new[]{typeof(GameItem)})!;
    var transfer=typeof(SlotMarker).GetMethod("TryAcceptOnce",new[]{typeof(int)})!;
    var slotFind=typeof(GameSlotInventory).GetMethod("TryFindOneValidInventorySlot",new[]{typeof(GameItem)})!;
    var slotStub=typeof(Probe).GetMethod("FindEquipmentSlot")!;
    harmony.Patch(slotFind,prefix:new HarmonyMethod(slotStub));
    var findStub=typeof(Probe).GetMethod("FindToolSlot")!;
    var transferStub=typeof(Probe).GetMethod("PutTool")!;
    harmony.Patch(findSlot,prefix:new HarmonyMethod(findStub));
    harmony.Patch(transfer,prefix:new HarmonyMethod(transferStub));
    try{
        GameItem OneTool(int amount=1){
            var item=(GameItem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameItemElement));
            typeof(GameItem).GetField("<unitCount>k__BackingField",priv)!.SetValue(item,amount);
            return item;
        }
        var tray=(GameGridInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
        Probe.Tray=tray;
        bool Place(GameItem tool)=>(bool)Call("StripGrid","PlaceTool",tray,tool);
        foreach(var label in new[]{"parts_organizer","wire_spooler","scrap_compactor"}){
            Probe.Free=1;var tool=OneTool();
            Need(Place(tool)&&ReferenceEquals(tool.parentInventory,tray)&&Probe.Free==0,"successful tool transfer "+label);
            Need(!Place(tool),"no double placement");
        }
        var blocked=OneTool();
        Need(!Place(blocked)&&blocked.parentInventory==null,"full tray must fail");
        Probe.Free=1;Need(!Place(OneTool(2)),"partially placed stack must fail");
        Probe.Free=1;Probe.SkipAttach=true;
        Need(!Place(OneTool()),"zero remainder without parent must fail");
        Need(!Place(OneTool(0)),"empty tool must fail");
        Probe.SkipAttach=false;
        int discarded=0;
        Action<GameItem> destroy=x=>{
            Need(x.parentInventory==null,"cannot destroy placed object");
            discarded+=x.unitCount;
        };
        int Drop(GameItem item)=>(int)Call("TrialBag","Deposit",tray,item,destroy);
        Probe.Free=1;var ok=OneTool();
        Need(Drop(ok)==0 && ReferenceEquals(ok.parentInventory,tray) && discarded==0,"ground success");
        var full=OneTool(3);
        Need(Drop(full)==3 && discarded==3,"full ground");
        Probe.Free=1;var split=OneTool(4);
        Need(Drop(split)==3 && discarded==6 && Probe.Free==0,"only destroy remainder");
        Probe.Free=1;
        Need(Drop(OneTool())==0 && discarded==6,"reuse ground space");
        Need((bool)Call("TrialMachineYield","Allow",tray,ok),"normal inventories unaffected");
        Console.WriteLine("PASS trial ground: full, partial stack, freed slot, placed items protected, ordinary routing");
        Console.WriteLine("PASS native TryAcceptAll: full tray, partial, missing parent, empty and duplicate");
        var kitType=T("TrialLoadout");
        var ids=(string[])kitType.GetField("Tools",stat)!.GetValue(null)!;
        Need(ids.SequenceEqual(new[]{"parts_organizer","wire_spooler","scrap_compactor","module_extractor_advanced"}),"toolbox loadout order");
        var box=OneTool();
        var tags=new TagSystem();
        typeof(GameItem).GetField("<modifiedState>k__BackingField",priv)!.SetValue(box,tags);
        tags.GetTag("TOOLBOX_UNLOCKED_SLOTS_INT").Enable().SetInt(3);
        Need(ToolboxHelper.GetUnlockedSlots(box)==3,"stock slot count");
        tags.GetTag("TOOLBOX_UNLOCKED_SLOTS_INT").SetInt(ids.Length);
        Need(ToolboxHelper.GetUnlockedSlots(box)==4,"trial slot count");
        foreach(string id in ids){
            var slot=(GameSlotInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameSlotInventory));
            Probe.Receiver=slot;Probe.Free=1;
            var item=OneTool();
            typeof(GameItem).GetField("itemTypes",priv)!.SetValue(item,new List<string>{"TOOL"});
            Need(ToolboxHelper.IsToolboxCompatible(item),"native tool check "+id);
            Need((bool)Call("TrialLoadout","Accept",slot,item)&&ReferenceEquals(slot.childItem,item),"slot "+id);
            Need(!(bool)Call("TrialLoadout","Accept",slot,OneTool()),"occupied "+id);
        }
        var accessKit=Activator.CreateInstance(kitType,true)!;
        var pocket=(GameSlotInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameSlotInventory));
        kitType.GetField("Right",priv)!.SetValue(accessKit,pocket);
        Probe.Receiver=pocket;Probe.Free=1;
        var key=OneTool();
        var state=new TagSystem();
        state.GetTag("HACKED_KEYCARD_TAG").Enable();
        state.GetTag("IS_OWNED_TAG").Enable();
        foreach(string name in new[]{"state","modifiedState"})
            typeof(GameItem).GetField("<"+name+">k__BackingField",priv)!.SetValue(key,state);
        typeof(GameItem).GetField("<identifier>k__BackingField",priv)!.SetValue(key,"hacked_blank_keycard");
        // No Unity shape renderer is available for this uninitialized fixture.
        var refresh=typeof(GameItem).GetMethod("ValidateShapeState",priv,Type.EmptyTypes)!;
        var noShape=typeof(Probe).GetMethod("NoRender")!;
        harmony.Patch(refresh,transpiler:new HarmonyMethod(noShape));
        try{kitType.GetMethod("EquipAccess",priv)!.Invoke(accessKit,new object[]{key});}
        finally{harmony.Unpatch(refresh,noShape);}
        Need(ReferenceEquals(pocket.childItem,key)&&ReferenceEquals(key.parentInventory,pocket)&&
            ReferenceEquals(kitType.GetField("Access",priv)!.GetValue(accessKit),key)&&
            HackedKeycardHelper.GetCharges(key,"LOCK_ID_COMMAND")==20,"right pocket trial card");
        Console.WriteLine("PASS Card right pocket placement and 20 command charges");
        Probe.Receiver=null;
        Console.WriteLine("PASS trial toolbox: native 3 to 4 slots, compatibility, four transfers, occupied guards, advanced extractor #4");
    }finally{
        harmony.Unpatch(slotFind,slotStub);harmony.Unpatch(findSlot,findStub);harmony.Unpatch(transfer,transferStub);
        Probe.Tray=null;Probe.Tool=null;Probe.Slot=null;Probe.SkipAttach=false;
    }
    var cfg=new RulesConfig();
    var site=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
    // Real public factories; stub only the private Unity widget constructor.
    var creator=typeof(RuinedMachineHelper).GetMethod("CreateRuinedMachine",all)!;
    var creatorSpy=typeof(Probe).GetMethod("RecordSize")!;
    harmony.Patch(creator,prefix:new HarmonyMethod(creatorSpy));
    try{
        for(int model=0;model<4;model++){
            Probe.Size=-1;
            Call("StripGrid","Create",model);
            int expectedSize=new[]{0,1,1,2}[model];
            Need(Probe.Size==expectedSize,"native machine constructor");
            var wh=((int,int))typeof(RuinedMachineHelper).GetMethod("GetGridSize",all)!.Invoke(null,new object[]{expectedSize})!;
            Need(wh==(9+expectedSize,7+expectedSize),"panel grid size");
        }
    }finally{harmony.Unpatch(creator,creatorSpy);}
    Console.WriteLine("PASS Phase3 D01 native factories and grid sizing 9x7 / 10x8 / 10x8 / 11x9 (Unity rendering stubbed)");
    var currentPractice=T("Practice").GetField("Current",stat)!;
    var oldPractice=currentPractice.GetValue(null);
    var previousView=currentView.GetValue(null);
    try{
        for(int difficulty=0;difficulty<3;difficulty++)for(int model=0;model<4;model++){
            var ctx=Activator.CreateInstance(T("Practice"),priv,null,new object[]{0,difficulty,834UL,model,true},null)!;
            var scene=(Battle)Field(ctx,"Room");
            currentPractice.SetValue(null,ctx);currentView.SetValue(null,scene);
            T("Practice").GetField("Looks",priv)!.SetValue(ctx,Activator.CreateInstance(T("ClawLooks"),priv,null,new object[]{scene,834UL},null));
            var body=scene.UnitAt(new Pos(5,8))!;var controller=Field(ctx,"Strip");
            scene.Dark=false;scene.Player.Pos=new Pos(4,8);
            body.Hp=1;
            typeof(Battle).GetMethod("Hurt",priv)!.Invoke(scene,new object[]{body,8,WeaponClass.Shock,false,0,false,-1,false,false,default(ArmorStrike)});
            bool OkBody()=>(bool)Call("StripTrial","Allowed",ctx,body);
            Need(OkBody()&&body.Down,"body available");
            void BodyClick(){
                Probe.First=null; Probe.Second=null;Probe.Title=null; Probe.Selected=null;
                Need(!(bool)Call("StripMenu","Allow",5,8,true,scene,false,false,null!,-1,null!,false,0),"body handled");
            }
            BodyClick();
            Need(Probe.Title==new[]{"裂爪","寻迹者","校准者","破障者"}[model]+" · 短路瘫痪"&&Probe.First=="拆解机体"&&Probe.Second==null,"body menu");
            var grid=Invoke(controller,"State",body);
            controller.GetType().GetField("Grid",priv)!.SetValue(controller,grid);
            controller.GetType().GetField("Target",priv)!.SetValue(controller,body);
            Call("TrialTamper","Postfix",true,grid);
            Need(!OkBody()&&(bool)Invoke(controller,"AbortFailed",ctx)&&Field(controller,"Grid")==null,"abort immediately");
            BodyClick();
            Need(Probe.First==null&&!OkBody(),"locked body");
            scene.Round++;BodyClick();
            Need(Probe.First==null&&!OkBody()&&(bool)Call("MachineSelfDestruct","Armed",scene,body),"never restore an armed panel");
        }
    }finally{currentPractice.SetValue(null,oldPractice);currentView.SetValue(null,previousView);}
    Console.WriteLine("PASS Phase3 D01/D07 shorted context menu, tamper lock, no retry next turn x12");
    // Actual finish predicate and Battle.Search dispatch, including a fixed,
    // unlocked reader. Only the Unity inventory objects use synthetic contents.
    {
        GameItem Item(string id,params string[] tags){
            var item=(GameItem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameItemElement));
            var state=new TagSystem();
            foreach(string t in tags)state.GetTag(t).Enable();
            foreach(string f in new[]{"state","modifiedState"})
                typeof(GameItem).GetField("<"+f+">k__BackingField",priv)!.SetValue(item,state);
            foreach(string f in new[]{"identifier","name"})
                typeof(GameItem).GetField("<"+f+">k__BackingField",priv)!.SetValue(item,id);
            return item;
        }
        GameGridInventory Panel(List<GameItem> contents){
            var g=(GameGridInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
            typeof(GameGridInventory).GetField("items",priv)!.SetValue(g,contents);
            return g;
        }
        void PutField(object o,string name,object val)=>o.GetType().GetField(name,priv)!.SetValue(o,val);
        var predicate=T("StripGrid").GetMethod("get_AllRemoved",priv)!;
        var fake=typeof(Probe).GetMethod("ReadMachine")!;
        harmony.Unpatch(predicate,fake);
        try{
            for(int level=0;level<3;level++)
            foreach(bool shorted in new[]{false,true})
            foreach(bool occupied in new[]{true,false}){
                var ctx=Activator.CreateInstance(T("Practice"),priv,null,new object[]{5,level,834UL,3,true},null)!;
                var b=(Battle)Field(ctx,"Room");var strip=Field(ctx,"Strip");
                currentPractice.SetValue(null,ctx);currentView.SetValue(null,b);
                PutField(ctx,"Looks",Activator.CreateInstance(T("ClawLooks"),priv,null,new object[]{b,834UL},null)!);
                var t=b.Units.First(u=>!u.IsAlly&&(int)Call("Frames","Model",b,u)==3);
                var pos=new Pos(5,7);
                Need(b.Grid.Walkable(pos)&&(!b.IsOccupied(pos)||b.UnitAt(pos)==t),"F08 test cell");
                t.Pos=pos;b.Round=5;
                b.Player.Pos=Enumerable.Range(0,b.Grid.Count).Select(b.Grid.At).First(q=>b.Grid.Walkable(q)&&!b.IsOccupied(q)&&
                    Math.Max(Math.Abs(q.X-pos.X),Math.Abs(q.Y-pos.Y))==1&&b.CanSee(q,pos));
                if(shorted)t.Hp=1;
                typeof(Battle).GetMethod("Hurt",priv)!.Invoke(b,new object[]{t,shorted?8:0,WeaponClass.Shock,false,0,false,-1,false,false,default(ArmorStrike)});
                Need(t.Down==shorted&&(bool)Call("StripTrial","Allowed",ctx,t),"F08 control");
                var grid=Invoke(strip,"State",t);
                Need((int)Field(grid,"Model")==3,"breaker model");
                var mach=Item("machine","RUINED_MACHINE_POPULATED_TAG","RUINED_MACHINE_REVEALED_TAG","RUINED_CACHE_REVEALED_TAG");
                var reader=Item("rm_card_swiper","RUINED_COMPONENT_TAG","RUINED_CARD_SWIPER_TAG","LOCKED_CONTAINER_TAG");
                var state=(TagSystem)typeof(GameItem).GetField("<state>k__BackingField",priv)!.GetValue(reader)!;
                state.GetTag("LOCK_ID").Enable().SetString("LOCK_ID_MED");
                state.GetTag("LOCK_STATUS").Enable().SetBool(true);
                var outer=new List<GameItem>{Item("armour","RUINED_COMPONENT_TAG","RUINED_REINFORCED_PANEL_TAG")};
                var inner=new List<GameItem>{reader,Item("cover","RUINED_COMPONENT_TAG","RUINED_ACCESS_PANEL_TAG","RUINED_REMOVED_TAG")};
                var cache=new List<GameItem>{Item("last-reward")};
                PutField(grid,"machine",mach);PutField(grid,"outer",Panel(outer));
                PutField(grid,"inner",Panel(inner));PutField(grid,"cache",Panel(cache));
                PutField(strip,"Target",t);PutField(strip,"Grid",grid);PutField(strip,"confirming",true);
                var act=BattleAction.Search((int)T("StripTrial").GetField("FinishId",stat)!.GetRawConstantValue()!);
                act.ActorId=b.Player.Id;
                int before=b.Stats.Kills;
                bool Ready()=>b.CanApply(act,out _);
                Need(!Ready(),"locked reader even if no cover");
                state.GetTag("LOCK_STATUS").SetBool(false);
                int hp=t.Hp;
                Need(!Ready(),"unclaimed last cache reward must block F08 completion");
                Need(!(bool)Invoke(ctx,"Apply",act)&&t.Hp==hp&&b.Stats.Kills==before&&
                     !(bool)Field(Call("Machines","Of",b,t),"Stripped"),"blocked commit preserves target");
                Invoke(grid,"UpdateProgress");
                var cacheHint=grid.GetType().GetProperty("ProgressHint",priv)!;
                Need(((string)cacheHint.GetValue(grid)!).Contains("第三层剩 1"),"last reward hint");
                Need(((string)Invoke(grid,"ProgressLog")).Contains("第三层=1 首个待处理=last-reward"),"cache progress");
                Need(ReferenceEquals(Invoke(strip,"State",t),grid)&&cache.Count==1,"retained cache");
                // Simulate dropping the last module into the native single-item
                // trash slot while no backpack or ground space is available.
                var loadout=Activator.CreateInstance(T("TrialLoadout"),true)!;
                var bag=Field(ctx,"Bag");
                PutField(bag,"Loadout",loadout);
                var trash=Field(loadout,"Trash");
                var slot=(GameSlotInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameSlotInventory));
                PutField(trash,"Slot",slot);
                var reward=cache.Single();
                string Trash(object context)=>(string)Call("StripGrid","TrashSnapshot",context);
                string Line(string stage)=>(string)Invoke(grid,"ReportLine",ctx,t,stage);
                void SetItem(GameItem i,string key,object value)=>
                    typeof(GameItem).GetField("<"+key+">k__BackingField",priv)!.SetValue(i,value);
                Need(Trash(ctx)=="销毁槽=空 数量=0","empty trial trash");
                var nativeSlot=N("TrashWindow").GetField("_slot",all)!;
                var previousSlot=nativeSlot.GetValue(null);
                try{
                    var real=Activator.CreateInstance(T("Practice"),priv,null,new object[]{b,strip},null)!;
                    nativeSlot.SetValue(null,null);
                    Need(Trash(real)=="销毁槽=未创建","no native window is different from empty");
                    var other=(GameSlotInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameSlotInventory));
                    nativeSlot.SetValue(null,other);
                    Need(Trash(real)=="销毁槽=空 数量=0","empty native trash");
                    var block=Item("compacted_scrap_metal","COMPACTED_MATERIAL_TAG");
                    SetItem(block,"unitCount",1);
                    SetItem(block,"name","废金属包");
                    ((TagSystem)typeof(GameItem).GetField("<state>k__BackingField",priv)!.GetValue(block)!)
                        .GetTag("COMPACTED_MATERIAL_COUNT_INT").Enable().SetInt(17);
                    PutField(other,"currentItem",block);
                    Need(Trash(real)=="销毁槽=有物品 名称=废金属包 ID=compacted_scrap_metal 数量=1 包内数量=17","native compressed amount");
                    Need(Trash(ctx)=="销毁槽=空 数量=0","trial never reads native slot");
                }finally{nativeSlot.SetValue(null,previousSlot);}
                SetItem(reward,"name","测试\n模块");
                SetItem(reward,"unitCount",3);
                PutField(slot,"currentItem",reward);cache.Clear();
                Need(Trash(ctx)=="销毁槽=有物品 名称=测试 模块 ID=last-reward 数量=3","stack and single-line name");
                Need((bool)predicate.Invoke(grid,null)!&&Ready(),"staged item is outside machine");
                Need(b.Stats.Kills==before&&t.Hp==hp,"dry run preserves target");
                PutField(slot,"currentItem",null!);cache.Add(reward);
                Need(!Ready(),"returning module to cache still blocks");
                cache.Clear();PutField(slot,"currentItem",reward);
                Need(Ready()&&b.Stats.Kills==before,"occupied disposal slot allows dry run");
                var screw=Item("screw","RUINED_COMPONENT_TAG","RUINED_SCREW_TAG");
                outer.Add(screw);cache.Clear();
                Need(!Ready(),"a real screw still blocks after the last pickup");
                Invoke(grid,"UpdateProgress");
                var hint=grid.GetType().GetProperty("ProgressHint",priv)!;
                Need(((string)hint.GetValue(grid)!).Contains("外层剩 1")&&((string)hint.GetValue(grid)!).Contains("screw"),"remaining screw hint");
                outer.Remove(screw);
                inner.Add(Item("module"));
                Need(!Ready(),"loose item still present");
                Invoke(grid,"UpdateProgress");
                Need(((string)hint.GetValue(grid)!).Contains("内层剩 1"),"inner hint");
                inner.RemoveAt(inner.Count-1);
                Invoke(grid,"UpdateProgress");
                Need(hint.GetValue(grid)==null,"no stale hint");
                Need(((string)Invoke(grid,"ProgressLog")).Contains("外层剩余=0 内层剩余=0 第三层=0"),"reader excluded from log");
                Need(Ready()&&t.Down==shorted&&b.Stats.Kills==before,"F08 unmodified dry run");
                Need(Field(grid,"TrashAtCommit")==null,"no snapshot on rejected or preview actions");
                SetItem(reward,"unitCount",level+1);
                if(!occupied)PutField(slot,"currentItem",null!);
                var previous=ItemMultiSelectHandler.current;
                var multi=(ItemMultiSelectHandler)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ItemMultiSelectHandler));
                var drag=typeof(ItemMultiSelectHandler).GetField("state",priv)!;
                drag.SetValue(multi,Enum.Parse(drag.FieldType,"GroupDragging"));
                try{
                    ItemMultiSelectHandler.current=multi;
                    Need(!Ready()&&!(bool)Invoke(ctx,"Apply",act)&&Field(grid,"TrashAtCommit")==null&&
                        t.Hp==hp&&b.Stats.Kills==before,"group drag cannot commit a kill");
                }finally{ItemMultiSelectHandler.current=previous;}
                Need(Ready(),"group release allows settling");
                Need((bool)Invoke(ctx,"Apply",act),"F08 native commit");
                Need(t.Down&&t.Hp==0&&(shorted||t.Body==BodyState.Dead)&&(bool)Field(Call("Machines","Of",b,t),"Stripped"),"F08 terminal");
                Need(!Ready()&&!(bool)Invoke(ctx,"Apply",act)&&b.Stats.Kills==before+(shorted?0:1),"single kill only");
                Need(ReferenceEquals(slot.childItem,occupied?reward:null),"settlement preserves slot state");
                PutField(slot,"currentItem",occupied?null!:reward);
                var completed=Line("已完成");
                var expected=occupied?"销毁槽=有物品 名称=测试 模块 ID=last-reward 数量="+(level+1):"销毁槽=空 数量=0";
                Need(completed.Contains("操作=已完成")&&completed.EndsWith(expected),
                    "completion reflects commit time even after slot changes: "+completed);
                Need(!Line("第三层余量").Contains("销毁槽")&&!Line("防拆失败").Contains("销毁槽")&&!Line("保留进度").Contains("销毁槽"),
                    "only successful completion reports the slot");
                Console.WriteLine("PASS trash snapshot "+completed);
                Console.WriteLine($"PASS trash occupied={occupied}, all three layers checked, slot preserved level={level} shorted={shorted}");
                Console.WriteLine($"PASS Card F08 MED level={level} shorted={shorted} body={t.Body} kills={before}->{b.Stats.Kills} stripped=true retry=false");
            }
        }finally{
            currentPractice.SetValue(null,oldPractice);currentView.SetValue(null,previousView);
            harmony.Patch(predicate,prefix:new HarmonyMethod(fake));
        }
    }
    var setupFor=N("RunSession").GetMethod("RoomSetupFor",all)!;
    // Model a store with a pinned bag. The real ComputeAreaH and Reserving patches
    // are exercised with Unity-only measurements replaced in this test process.
    harmony.Patch(N("BagDock").GetMethod("get_Split",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("NoSplit")!));
    harmony.Patch(N("BagDock").GetMethod("FreeH",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("BagHeight")!));
    bool Reserved() => (bool)N("BagDock").GetProperty("Reserving",all)!.GetValue(null)!;
    foreach(string type in new[]{"TrialScreen","TrialDesktop","TrialFullHeight","ShowBagInTrial","TrialBagButton","TrialGearPlace","TrialGearWatch"})
        Need(mod.GetType("NightRunRatDirector."+type)==null,"desktop trial patch "+type);
    Need(T("Practice").GetMethod("Open",priv)==null && T("TrialBag").GetMethod("Tick",priv)==null,"test entry still callable");
    Console.WriteLine("PASS no trial canvas, bag overrides, shortcuts or shop entry");
    foreach(var name in new[]{"Build","EnsureGear","Hotkeys"})Need(T("TrialLoadout").GetMethod(name,priv)==null,"retired trial loadout "+name);
    Need(T("Director").GetMethod("TrialMedicine",stat)==null,"test healing entry");
    ItemKind? Medicine(Battle b){
        bool Can(ItemKind k)=>b.CanApply(BattleAction.Use(k),out _);
        bool modern=Enum.IsDefined(typeof(CardKind),"CartelPush");
        if(Can(ItemKind.BasicBandage))return ItemKind.BasicBandage;
        if(modern && b.Player.Hp<b.Player.MaxHp && Can(ItemKind.OintmentBandage))return ItemKind.OintmentBandage;
        if(Can(ItemKind.HemoBandage))return ItemKind.HemoBandage;
        return !modern && Can(ItemKind.BloodBag)?ItemKind.BloodBag:(ItemKind?)null;
    }
    int runs=0,trials=0;
    var oldAtlas=Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(atlasPath)!,"PatrolAtlas08324.json")));
    RoomSetup Archive(RoomSetup rs,int k){
        var copy=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
        copy.Map=oldAtlas[k]!["rows"]!.ToObject<string[]>()!;
        if(k==4)copy.Alarm.Cell=new Pos(9,6);
        int slot=0;
        foreach(var u in copy.Placement.People){
            var spec=oldAtlas[k]!["slots"]![slot++]!;
            var path=spec["coords"]!.Select(q=>new Pos((int)q[0]!, (int)q[1]!)).ToArray();
            u.Pos=u.Origin=path[(int)spec["start"]!];
            u.Patrol=path.Length<2?null:new[]{path[0].X,path[0].Y,path.Last().X,path.Last().Y};
            var line=copy.Map[u.Pos.Y].ToCharArray();line[u.Pos.X]='t';copy.Map[u.Pos.Y]=new string(line);
        }
        return copy;
    }
    Pos[][] newFloor={
        new[]{new Pos(2,6),new Pos(2,10)},new[]{new Pos(1,11)},
        new[]{new Pos(1,5),new Pos(1,13),new Pos(20,13)},
        new[]{new Pos(1,9),new Pos(9,1),new Pos(13,7)},
        new[]{new Pos(1,12),new Pos(7,3),new Pos(15,13)},new[]{new Pos(1,11)},Array.Empty<Pos>()
    };
    Pos[][] opened={
        Array.Empty<Pos>(),new[]{new Pos(10,5)},new[]{new Pos(3,9),new Pos(15,5)},
        new[]{new Pos(12,10),new Pos(6,10),new Pos(15,14)},new[]{new Pos(3,5)},
        new[]{new Pos(3,6),new Pos(14,6)},Array.Empty<Pos>()
    };
    var dockBell=new Pos(8,6);
    var oldDockBell=new Pos(10,8);
    // Walk only. Interactions use native adjacency, with the same-tile exception for rescue.
    // Freeze only the selected posts so the route cost is independent of patrol timing.
    int Via(Battle room,Pos[] blocked,params (Pos cell,bool rescue)[] goals){
        var costs=new Dictionary<Pos,int>{{room.Entry,0}};
        foreach(var goal in goals){
            var next=new Dictionary<Pos,int>();
            foreach(var start in costs){
                var dist=room.Grid.Flood(start.Key,p=>room.ClosedDoorAt(p)||room.AlarmBlocks(p)||blocked.Contains(p),9999,null);
                for(int j=0;j<dist.Length;j++){
                    if(dist[j]<0)continue;
                    var p=room.Grid.At(j);
                    if(!room.Grid.Adjacent(p,goal.cell)&&!(goal.rescue&&p==goal.cell))continue;
                    int value=start.Value+dist[j];
                    if(!next.TryGetValue(p,out int best)||best>value)next[p]=value;
                }
            }
            costs=next;
        }
        return costs.Count==0?-1:costs.Values.Min();
    }
    void CheckOpen(Battle battle,int index,string label){
        if(index==4)Need(battle.Grid.H==16 && battle.Containers.Select(c=>c.Pos).SequenceEqual(new[]{new Pos(2,2),new Pos(14,13),new Pos(21,13)}) &&
            battle.Doors[0].Pos==new Pos(18,13),"rotor C03 O14 V14 S14 "+label);
        if(index==2)Need(battle.Grid.H==17,"shelves row 15 "+label);
        foreach(var tile in opened[index].Select(p=>index==4?new Pos(p.X,p.Y-1):p).Concat(newFloor[index]))
            Need(battle.Grid.Walkable(tile)&&!battle.AlarmBlocks(tile)&&!battle.ClosedDoorAt(tile),"opened "+tile+" "+label);
        if(index==1)Need(battle.Alarm?.Cell==dockBell&&battle.AlarmBlocks(dockBell)&&
            !battle.AlarmBlocks(oldDockBell)&&battle.Grid.Walkable(oldDockBell),"dock I07/K09 "+label);
    }
    // This suite validates armed bell positions, cutting, old cell migration and replay.
    // Explicitly select the alarm challenge at all three difficulties.
    Need((bool)Call("HiveOptions","Decode","0,10,1,0,1,20,2,0,1,30,3,0,1",true),"enable fixed alarms for salvage");
    var jobs=new HashSet<string>();
    for(int level=0;level<3;level++)
    for(ulong seed=1;seed<=seeds;seed++){
        var rng=new Rng(seed);
        var r=Sites.Generate(site.Id,rng,0,cfg);
        RoomBudget.Assign(r,(RunDifficulty)level,cfg);
        Challenge.Apply(r,Challenge.Effective(level==0?Array.Empty<string>():new[]{level==1?"expert":"master"},site.Id),site,cfg);
        RoomGoods.Assign(r,_=>new[]{Sites.DenId},rng);
        Alarms.Assign(r,cfg,rng);
        Call("Frames","Begin",r,Call("HiveOptions","Default"));
        for(int k=0;k<7;k++){
            string tag=$"level={level} seed={seed} k={k}";
            var node=r.Nodes[k];
            if(k==1 && seed==2) node.Alarm.Cell=oldDockBell;
            if(k==4 && seed==2) node.Alarm.Cell=new Pos(11,6); // prior to 0.8.2.23
            if(k==5 && seed==2) node.Alarm.Cell=new Pos(11,4); // legacy route
            node.Boxes=BoxLoot.Marks(node.Layout).Select(mark=>new List<BoxItem>{new BoxItem{Id="old"}}).ToList();
            var rs=(RoomSetup)setupFor.Invoke(null,new object[]{r,node,new NightRun.Rules.Loadout{WireCutter=true},false})!;
            var b=new Battle(rs,cfg,seed){RecordEvents=true};
            var s=Call("Salvage","For",b);var core=Call("CoreDefense","For",b);
            if(seed==1)VaultFlow.CheckNativeLog(mod,b,node);
            if(level==0&&seed==1)Console.WriteLine($"setup {k} {b.Grid.W}x{b.Grid.H} doors={b.Doors.Count} alarm={b.Alarm!=null} containers={b.Containers.Count}/{node.Boxes.Count}");
            Need(b.Grid.W<=23&&b.Grid.H<=17&&b.Doors.Count==1&&b.Doors[0].Locked&&!b.Doors[0].Open,tag+" lock");
            Need(b.Difficulty==(RunDifficulty)level&&b.Containers.Count==node.Boxes.Count,"box count "+tag);
            var reach=b.Grid.Flood(b.Entry,p=>b.AlarmBlocks(p)||b.ClosedDoorAt(p),9999,null);
            Need((reach[b.Grid.Index(b.Exit)]<0)==(k==6),"exit "+tag);
            Need(b.Units.Where(u=>!u.IsAlly).All(u=>!b.CanSee(u.Pos,b.Entry)),"spawn exposed "+tag);
            Need((b.Alarm!=null)==(k!=6),"alarm "+tag);runs++;
            CheckOpen(b,k,tag);
            foreach(var tile in opened[k].Select(p=>k==4?new Pos(p.X,p.Y-1):p).Concat(newFloor[k]))
                Need(reach[b.Grid.Index(tile)]>=0,"disconnected new floor "+tag);
            if(seed==1 && k<6){
                var archivedSetup=Archive(rs,k);
                var scene=new Battle(archivedSetup,cfg,seed){RecordEvents=true};
                var key=(string)Call("HiveCommand","ArtKey",scene,k);
                var paint=(Dictionary<string,byte[]>)T("StationPaint").GetField("Panels",stat)!.GetValue(null)!;
                Need(key.EndsWith("_legacy")&&paint[key].Length==scene.Grid.Count&&
                    (int)Call("DistrictArt","StationOf",scene)==k&&Call("Salvage","For",scene)!=null,"old layout registration "+tag);
                if(k==4)Need(scene.Alarm.Cell==new Pos(9,6)&&scene.Doors[0].Pos==new Pos(18,14)&&scene.Containers[1].Pos==new Pos(15,14),"legacy rotor "+tag);
                var film24=RoomRecorder.Start(scene,archivedSetup,seed,null);
                for(int j=0;j<8;j++){
                    Need(film24.Apply(scene,BattleAction.EndTurn())&&scene.Stats.Spotted==0,"legacy movement "+tag);
                    var slots24=oldAtlas[k]!["slots"]!;
                    foreach(var spec in slots24.Take(scene.Units.Count(u=>!u.IsAlly))){
                        Need(spec["coords"]!.Any(q=>scene.Units.Any(u=>!u.IsAlly&&u.Pos==new Pos((int)q[0]!, (int)q[1]!))),"legacy track "+tag);
                    }
                }
                var back24=RoomReplay.Run(film24.Finish(scene,null),null);
                Need(!film24.Broken&&back24.Ok&&back24.Steps==back24.Matched,"legacy replay "+tag);
                Console.WriteLine("PASS 0.8.3.24 recording "+tag);
            }
            if(seed==1&&opened[k].Length>0){
                var legacy=Archive(rs,k);var archived=legacy.Map;
                foreach(var tile in opened[k]){
                    var line=archived[tile.Y].ToCharArray();
                    Need(line[tile.X]=='.',"unexpected replacement "+tag);
                    line[tile.X]='h';archived[tile.Y]=new string(line);
                }
                var stop=Call("HiveDistrict","Find",node);
                Need((bool)Call("HivePatrol","Matches",stop,archived),"pre-0.8.3.15 layout "+tag);
                var baseline24=new Battle(Archive(rs,k),cfg,seed);
                legacy.Map=archived;
                if(k==1)legacy.Alarm.Cell=oldDockBell;
                var prior=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(legacy)),cfg,seed);
                Need(Call("Salvage","For",prior)!=null&&(bool)Call("HiveCommand","InDistrict",prior)
                    &&opened[k].All(t=>prior.Grid.Get(t)==Terrain.HalfCover),"archived terrain "+tag);
                if(k==1)Need(prior.AlarmBlocks(oldDockBell)&&!prior.AlarmBlocks(dockBell),"archive alarm "+tag);
                if(level==2&&k>=3){
                    Pos[] posts=k==3?new[]{new Pos(7,6),new Pos(16,4),new Pos(13,9)}:
                        k==4?new[]{new Pos(11,4),new Pos(18,8),new Pos(4,4)}:
                        new[]{new Pos(10,7),new Pos(7,2),new Pos(18,4)};
                    Need(posts.All(p=>baseline24.Units.Any(u=>!u.IsAlly&&u.Pos==p)),"observer positions "+tag);
                    int Distance(Battle room)=>k==3?Via(room,posts,(new Pos(16,15),false)):
                        k==4?Via(room,posts,(new Pos(2,4),true),(new Pos(18,14),false)):
                        Via(room,posts,(new Pos(2,3),false));
                    int before=Distance(prior),after=Distance(baseline24);
                    Need(before==(k==4?88:-1)&&after==(k==3?21:k==4?46:17),"occupied route "+tag+" "+before+" -> "+after);
                    Console.WriteLine($"PASS stationary posts {tag} previous={before} now={after}");
                }
                if(opened[k].Length>1){
                    var tile=opened[k][0];var line=archived[tile.Y].ToCharArray();
                    line[tile.X]='.';archived[tile.Y]=new string(line);
                    Need(!(bool)Call("HivePatrol","Matches",stop,archived),"hybrid terrain "+tag);
                }
            }
            if(k==1&&seed==1){
                Need(node.Alarm.Cell==dockBell&&reach[b.Grid.Index(b.Exit)]==26,"dock exit "+tag);
                var field=b.AlarmField();
                Need(b.Units.Where(u=>!u.IsAlly).All(u=>field[b.Grid.Index(u.Pos)]>=0),"dock alarm path "+tag);
                foreach(var access in new[]{new Pos(8,5),new Pos(9,6)}){
                    Need(field[b.Grid.Index(access)]==0&&reach[b.Grid.Index(access)]>=0,"dock access "+tag);
                    var cut=b.Clone(85);cut.Player.Pos=access;cut.Player.AP=30;
                    Need(cut.Apply(BattleAction.CutAlarm())&&cut.Alarm.State==AlarmState.Cut,"dock cut "+tag);
                    var ring=b.Clone(86);var runner=ring.Units.First(u=>!u.IsAlly);
                    runner.Pos=access;Invoke(ring,"PlanAlarm",runner,new HashSet<int>());Invoke(ring,"ActAlarm",runner);
                    Need(ring.Alarm.State==AlarmState.Rung&&ring.AlarmRungHere&&ring.Units.Count>b.Units.Count,"dock ring "+tag);
                    // Prediction clones have no HiveCommand association. Use a fresh route battle for live logging.
                    var alarmRoom=new Battle(rs,cfg,seed){RecordEvents=true};
                    var guard=alarmRoom.Units.First(u=>!u.IsAlly);
                    guard.Pos=access;Invoke(alarmRoom,"PlanAlarm",guard,new HashSet<int>());
                    VaultFlow.CheckAlarm(alarmRoom,()=>Invoke(alarmRoom,"ActAlarm",guard));
                }
                Console.WriteLine($"PASS native log dock alarm {b.Difficulty} x2, actual arrivals");
                foreach(var from in Enumerable.Range(0,b.Grid.Count).Where(i=>reach[i]>=0).Select(b.Grid.At)){
                    var baseline=b.Grid.Flood(from,p=>b.ClosedDoorAt(p),9999,null);
                    var active=b.Grid.Flood(from,p=>b.AlarmBlocks(p)||b.ClosedDoorAt(p),9999,null);
                    for(int j=0;j<baseline.Length;j++)
                        if(j!=b.Grid.Index(dockBell))Need(active[j]==baseline[j],"I07 detour "+from+" "+b.Grid.At(j)+" "+tag);
                }
                foreach(var choke in new[]{new Pos(8,13),new Pos(9,13),new Pos(10,13)}){
                    var alternate=b.Grid.Flood(b.Entry,p=>b.AlarmBlocks(p)||b.ClosedDoorAt(p)||p==choke,9999,null);
                    Need(alternate[b.Grid.Index(b.Exit)]>=0,"dock single point "+tag);
                }
                var original=node.Alarm;
                foreach(var state in new[]{AlarmState.Armed,AlarmState.Cut,AlarmState.Rung}){
                    node.Alarm=new RoomAlarm{Cell=oldDockBell,State=state};
                    var migrated=(RoomSetup)setupFor.Invoke(null,new object[]{r,node,new NightRun.Rules.Loadout{WireCutter=true},false})!;
                    Need(migrated.Alarm.Cell==dockBell&&node.Alarm.Cell==dockBell&&migrated.Alarm.State==state&&node.Alarm.State==state,"dock old state "+state+" "+tag);
                }
                node.Alarm=original;
                Console.WriteLine("PASS dock I07, K09 clear, same all-pairs distances, ring/cut from I06 and J07, prior states "+tag);
            }
            if(b.Alarm!=null){
                var point=b.Alarm.Cell;
                Need(b.Grid.Steps.Any(step=>{
                    var near=point+step;
                    return near.X>=0 && near.Y>=0 && near.X<b.Grid.W && near.Y<b.Grid.H &&
                        reach[b.Grid.Index(near)]>=0 && b.Grid.Walkable(near) && !b.AlarmBlocks(near);
                }),"alarm approach "+tag);
            }
            if(k==4){
                var bell=new Pos(9,5);var access=new Pos(10,5);
                Need(b.Alarm?.Cell==bell && node.Alarm?.Cell==bell && b.AlarmBlocks(bell),"rotor alarm "+tag);
                Need(!b.Grid.Walkable(new Pos(11,7)),"rotor center wall "+tag);
                foreach(var pos in new[]{access,new Pos(11,4),new Pos(11,5),new Pos(11,6),new Pos(10,7),new Pos(12,7)})
                    Need(b.Grid.Walkable(pos)&&reach[b.Grid.Index(pos)]>=0&&!b.AlarmBlocks(pos),"rotor open "+pos+" "+tag);
                var noAlarm=b.Grid.Flood(b.Entry,p=>b.ClosedDoorAt(p),9999,null);
                for(int j=0;j<b.Grid.Count;j++)
                    if(noAlarm[j]>=0 && j!=b.Grid.Index(bell))Need(reach[j]>=0,"rotor blocked "+j+" "+tag);
                var field=b.AlarmField();
                Need(field[b.Grid.Index(access)]==0&&b.Units.Where(u=>!u.IsAlly).All(u=>field[b.Grid.Index(u.Pos)]>=0),"rotor alarm path "+tag);
                if(seed==1){
                    var cut=b.Clone(85);cut.Player.Pos=access;cut.Player.AP=30;
                    Need(cut.Apply(BattleAction.CutAlarm())&&cut.Alarm.State==AlarmState.Cut,"rotor cut "+tag);
                    var ring=b.Clone(86);var runner=ring.Units.First(u=>!u.IsAlly);
                    runner.Pos=access;Invoke(ring,"PlanAlarm",runner,new HashSet<int>());Invoke(ring,"ActAlarm",runner);
                    Need(ring.Alarm.State==AlarmState.Rung && ring.AlarmRungHere && ring.Units.Count>b.Units.Count,"rotor ring "+tag);
                    var rows=Archive(rs,k).Map;rows[5]="#..h....###.###.......#";rows[8]="#....#....###....#..E.#";
                    var stop=Call("HiveDistrict","Find",node);
                    Need((bool)Call("HivePatrol","Matches",stop,rows),"legacy rotor map "+tag);
                    rows[8]="#....#....##.....#..E.#";
                    Need(!(bool)Call("HivePatrol","Matches",stop,rows),"unrelated map "+tag);
                    var original=node.Alarm;
                    foreach(var priorBell in new[]{new Pos(11,6),new Pos(9,6)})
                    foreach(var state in new[]{AlarmState.Armed,AlarmState.Cut,AlarmState.Rung}){
                        node.Alarm=new RoomAlarm{Cell=priorBell,State=state};
                        var migrated=(RoomSetup)setupFor.Invoke(null,new object[]{r,node,new NightRun.Rules.Loadout{WireCutter=true},false})!;
                        Need(migrated.Alarm.Cell==bell&&migrated.Alarm.State==state&&node.Alarm.State==state,"rotor old state "+state+" "+tag);
                    }
                    node.Alarm=original;
                }
            }
            if(k==2){
                foreach(var pos in new[]{new Pos(18,5),new Pos(18,6),new Pos(18,7)})
                    Need(b.Grid.Walkable(pos) && reach[b.Grid.Index(pos)]>=0 && !b.AlarmBlocks(pos),"shelves S06-S08 "+tag);
            }
            if(k==5){
                var bell=new Pos(1,6);
                Need(b.Alarm?.Cell==bell && node.Alarm?.Cell==bell && b.AlarmBlocks(bell),"relay alarm "+tag);
                Need(reach[b.Grid.Index(new Pos(1,5))]>=0 && reach[b.Grid.Index(new Pos(2,6))]>=0,"relay alarm access "+tag);
                foreach(var pos in new[]{new Pos(9,4),new Pos(10,4),new Pos(11,4),new Pos(11,5),new Pos(11,6)})
                    Need(reach[b.Grid.Index(pos)]>=0 && !b.AlarmBlocks(pos),"relay bend "+tag);
                var noAlarm=b.Grid.Flood(b.Entry,p=>b.ClosedDoorAt(p),9999,null);
                for(int j=0;j<b.Grid.Count;j++)
                    if(noAlarm[j]>=0 && j!=b.Grid.Index(bell))Need(reach[j]>=0,"relay blocked "+j+" "+tag);
            }
            if(k<6){
                Need(s!=null&&core==null,"missing rescue "+tag);
                var job=(Pos)Field(s!,"Job");jobs.Add(k+" "+job);
                int id=(int)Field(s!,"DoorId");var map=Field(s!,"Map");
                if(seed==1&&level==0)CardChecks.Run(mod,harmony,b.Clone(825),id,(string)Field(map,"Card"));
                Need(node.Boxes[id][0].Id==(string)Field(map,"Supply"),"supply "+tag);
                Need(reach[b.Grid.Index(job)]>=0&&!(bool)Field(s!,"Found"),"visible job "+tag);
                var noticeMethod=s!.GetType().GetMethod("RescueNotice",priv);
                string? Notice(object site,float time,bool blocked=false)=>
                    noticeMethod?.Invoke(site,new object[]{time,blocked}) as string;
                Need(Notice(s!,0)==null,"no rescue notice through walls "+tag);
                var preview=b.Clone(911);
                preview.Player.Pos=job;
                var predicted=Call("Salvage","For",preview);
                Invoke(predicted,"Discover",preview,0);
                Need(Notice(predicted,1)==null&&Notice(s!,1)==null,"preview leaked rescue notice "+tag);
                b.Player.Pos=job;Invoke(s!,"Discover",b,0);
                Need(Notice(s!,2,true)==null,"self-destruct must win "+tag);
                string expected="发现受伤的拾荒者！靠近并为其包扎，可获得本房间的"+Field(map,"Dept")+"钥匙卡。";
                Need(Notice(s!,10)==expected && Notice(s!,15.9f)==expected,"deferred discovery "+tag);
                Need(Notice(Call("Salvage","For",b.Clone(912)),15.9f)==null,"clone copied active discovery "+tag);
                Invoke(s!,"Discover",b,0);
                Need(Notice(s!,16)==null,"discovery repeated or did not expire "+tag);
                var saved=rs.Memory;
                rs.Memory=b.Remember(null);
                var back=new Battle(rs,b.Cfg,seed);
                rs.Memory=saved;
                var returned=Call("Salvage","For",back);
                Need((bool)Field(returned,"Found")&&Notice(returned,17)==null,"return visit repeated discovery "+tag);
                b.Player.Items[0]=2;b.Player.AP=30;
                Need(b.BodyAt(job)?.Id==8901&&b.Apply(BattleAction.Rescue(8901,ItemKind.BasicBandage))&&b.Player.Items[0]==1,"rescue "+tag);
                Need(!b.Apply(BattleAction.Rescue(8901,ItemKind.BasicBandage))&&b.Player.Items[0]==1,"repeat rescue "+tag);
                Need(Notice(s!,18)==null,"unrecorded rescue emitted loot prompt "+tag);
                var gate=b.Doors[0];var chest=b.Containers[id];var a=BattleAction.OpenDoor(813);
                Pos Beside(Pos p,bool outside)=>Enumerable.Range(0,b.Grid.Count).Select(j=>b.Grid.At(j)).First(t=>b.Grid.Adjacent(t,p)&&b.Grid.Walkable(t)&&!b.ClosedDoorAt(t)&&((reach[b.Grid.Index(t)]>=0)==outside));
                b.Player.Pos=Beside(chest.Pos,false);Need(!b.Apply(BattleAction.Search(id)),"bypass "+tag);
                b.Player.Pos=Beside(gate.Pos,true);
                Need(!b.Apply(BattleAction.OpenDoor(gate.Id))&&b.CanApply(a,out _)&&gate.Locked,"locked "+tag);
                Need(b.Apply(a)&&gate.Open&&!b.Apply(a),"open "+tag);
                b.Player.Pos=Beside(chest.Pos,false);Need(b.Apply(BattleAction.Search(id)),"loot "+tag);
                Need(b.Remember(null).SearchedContainers.Contains(-813),"persist "+tag);
                if(k==2&&level==0&&seed==1)VaultFlow.Run(mod,harmony,rs,node,seed);
            }else{
                Need(core!=null&&s==null,"core missing");
                if(seed==1)VaultFlow.Terminal(mod,harmony,rs,node,level,seed);
                b.Player.AP=40;
                var start=BattleAction.Search(814);var open=BattleAction.OpenDoor(0);
                Need(!b.Apply(start)&&!b.ObjectiveDone&&b.Player.Pos==b.Entry&&b.CanApply(BattleAction.Leave(),out _),"return by entrance "+tag);
                b.Player.Pos=new Pos(11,8);var n=b.Units.Count;
                Need(!b.CanApply(BattleAction.Leave(),out _),"cannot walk out from terminal "+tag);
                Need(b.Units.Where(u=>!u.IsAlly).All(u=>(int)Call("Frames","Model",b,u)!=3),"premature guard "+tag);
                Need(b.CanApply(start,out _)&&(int)Field(core!,"Elapsed")==-1&&b.Apply(start),"activate "+tag);
                Need(!b.Apply(start)&&b.Units.Count==n&&!b.Apply(open),"activation delay "+tag);
                Need(b.Apply(BattleAction.EndTurn())&&b.Units.Count==n&&!b.Apply(open)&&b.Player.AP==cfg.ActionPoints,"full preparation "+tag);
                Need(b.Apply(BattleAction.EndTurn())&&b.Units.Count>n&&!b.Apply(start),"wave "+tag);
                var copy=b.Clone(90);Need((int)Field(Call("CoreDefense","For",copy),"Elapsed")==0,"clone");
                if(level==0 && seed==1){
                    // An occupied F02 must retain the original round-three breaker until free.
                    var defense=Call("CoreDefense","For",copy);
                    var gate=new Pos(5,1);
                    copy.Player.Pos=gate;
                    for(int j=0;j<2;j++){copy.Round++;Invoke(defense,"Tick",copy);}
                    Need(((int)Field(defense,"Pending")&15)==1,"occupied F02 queues one guard");
                    var saved=copy.Remember(null);
                    var restore=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                    restore.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(saved,RecCodec.Memory),RecCodec.Memory);
                    var again=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(restore)),cfg,seed);
                    var restored=Call("CoreDefense","For",again);
                    Need((int)Field(restored,"Elapsed")==2&&((int)Field(restored,"Pending")&15)==1,"pending F02 memory");
                    Need(again.Units.Count==copy.Units.Count,"live guards retained "+again.Units.Count+"/"+copy.Units.Count);
                    again.Player.Pos=new Pos(11,11);again.Round++;Invoke(restored,"Tick",again);
                    var rejoined=again.UnitAt(gate);
                    Need(rejoined!=null&&(int)Call("Frames","Model",again,rejoined)==3&&rejoined.MoveCells==3&&
                        rejoined.MaxHp==160&&again.DeckList(rejoined).Count==7,"rejoined guard identity");
                    int expectedCount=again.Units.Count;
                    Invoke(restored,"Tick",again);
                    Need(again.Units.Count==expectedCount&&again.Units.Select(x=>x.Id).Distinct().Count()==expectedCount,"no duplicate IDs");
                    Console.WriteLine("PASS Phase4 B02 F02 blocked, memory codec, restore guards, original slot and identity, single delivery");
                    var held=copy.Clone(91);
                    held.Player.Pos=new Pos(11,11);held.Round++;
                    var heldCore=Call("CoreDefense","For",held);
                    Invoke(heldCore,"Tick",held);
                    var delayed=held.UnitAt(gate);
                    Need(delayed!=null && (int)Call("Frames","Model",held,delayed)==3 && ((int)Field(heldCore,"Pending")&15)==0,"deferred breaker still F02");
                    Need(((int)Field(defense,"Pending")&15)==1,"queue unaffected by clone");
                    copy.Round+=1;Invoke(defense,"Tick",copy);
                    copy.Round+=1;Invoke(defense,"Tick",copy);
                    copy.Round+=1;Invoke(defense,"Tick",copy);
                    Need((int)Field(defense,"Pending")==0&&copy.Units.Skip(n).All(x=>x.Pos!=gate),"abandon blocked queue at end");
                    Console.WriteLine("PASS F02 blocked, delayed breaker preserved, clone, queue cleared");
                }
                b.Player.Pos=new Pos(11,11);
                for(int t=0;t<level+5;t++){
                    Need(!b.Apply(open)&&b.Doors[0].Locked,"early door "+tag);
                    // Unobstructed budget fixture. A downed body physically blocks the next deployment.
                    foreach(var u in b.Units.Where(u=>!u.IsAlly)){u.Hp=0;u.Escaped=true;u.Down=true;u.Body=BodyState.Fled;}
                    Need(b.Apply(BattleAction.EndTurn())&&!b.IsOver&&((int)Field(core!,"Elapsed"))==t+1,"hold "+t+" "+tag+" "+b.Outcome+" hp="+b.Player.Hp+" alert="+b.AlertLevel);
                }
                var brought=b.Units.Skip(n).ToList();
                int guards=brought.Count(u=>(int)Call("Frames","Model",b,u)==3);
                Need(guards==level+1 && brought.Count==new[]{8,12,15}[level],"guard replacements "+guards+"/"+brought.Count+" "+tag);
                Need(brought.All(a=>a.MoveCells==3&&a.Cards!=null&&a.MaxHp==((int)Call("Frames","Model",b,a)==3?160:70)*(5+level)/5),"guard stats "+tag);
                if(seed==1)Console.WriteLine("PASS defense gate budget "+level+" guards="+guards+" entries="+brought.Count);
                Need(b.Doors[0].Open&&!b.Doors[0].Locked&&!b.Apply(open)&&b.Player.AP==cfg.ActionPoints,"automatic free door "+tag);
                Need(!b.ObjectiveDone&&!b.Apply(BattleAction.Leave()),"no early exit "+tag);
                b.Player.AP=20;
                foreach(var box in b.Containers.Where(x=>x.Marked)){b.Player.Pos=new Pos(box.Pos.X,box.Pos.Y-1);Need(b.Apply(BattleAction.Search(box.Id)),"loot "+tag);}
                b.Player.Pos=b.Exit;Need(b.Apply(BattleAction.Leave())&&b.IsOver,"exit "+tag);
            }
            if(seed==1){
                var p=Activator.CreateInstance(T("Practice"),priv,null,new object[]{k,level,seed},null)!;
                // Standalone exercise of the real trial action/kill path, without a Unity renderer.
                foreach(bool tamper in new[]{false,true}){
                var stripRun=Activator.CreateInstance(T("Practice"),priv,null,tamper?new object[]{k,level,seed,0}:new object[]{k,level,seed},null)!;
                Need(!ReferenceEquals(Field(p,"Bag"),Field(stripRun,"Bag")),"per-trial inventory");
                var sb=(Battle)Field(stripRun,"Room");
                var currentStrip=T("Practice").GetField("Current",stat)!;
                currentStrip.SetValue(null,stripRun);
                try{
                    var ss=Field(stripRun,"Strip");
                    var tar=sb.Units.First(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief&&!u.Down);
                    var me=sb.Player;
                    bool Ok()=> (bool)Call("StripTrial","Allowed",stripRun,tar);
                    bool Adj(Pos pos)=> (bool)Call("StripTrial","InReach",me.Pos,pos);
                    for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++)
                        Need(Adj(new Pos(me.Pos.X+dx,me.Pos.Y+dy))==(Math.Max(Math.Abs(dx),Math.Abs(dy))==1),"8-way range");
                    Need(!Ok(),"no skin, no strip");
                    T("Practice").GetField("Looks",priv)!.SetValue(stripRun,Activator.CreateInstance(T("ClawLooks"),priv,null,new object[]{sb,seed},null));
                    Need(me.Items[(int)ItemKind.Flashbang]==6,"trial flash kit");
                    var floor=Enumerable.Range(0,sb.Grid.Count).Select(i=>sb.Grid.At(i)).Where(c=>sb.Grid.Walkable(c)&&!sb.IsOccupied(c)).ToList();
                    var pair=(from cell in floor where sb.CanApply(BattleAction.Throw(ItemKind.Flashbang,cell),out _) && !Adj(cell)
                              from near in floor where Math.Abs(near.X-cell.X)==1 && Math.Abs(near.Y-cell.Y)==1 && sb.CanSee(near,cell)
                              && sb.CanApply(BattleAction.Move(near),out _)
                              orderby Math.Abs(near.X-me.Pos.X)+Math.Abs(near.Y-me.Pos.Y)
                              select (cell,near)).First();
                    tar.Pos=pair.cell;
                    Need(!Ok(),"not stunned");
                    currentView.SetValue(null,sb);
                    void RightClick(string first,string? second){
                        Probe.First=null;Probe.Selected=null;
                        Need(!(bool)Call("StripMenu","Allow",tar.Pos.X,tar.Pos.Y,true,sb,false,false,null!,-1,null!,false,0),"menu handled");
                        Need(Probe.First==first&&Probe.Second==second&&Probe.Selected!=null,"menu "+first);
                    }
                    RightClick("攻击",null);
                    var testBag=Field(stripRun,"Bag");
                    var loadout=Activator.CreateInstance(T("TrialLoadout"),true)!;
                    testBag.GetType().GetField("Loadout",priv)!.SetValue(testBag,loadout);
                    void BagOpen(bool value)=>testBag.GetType().GetField("<Open>k__BackingField",priv)!.SetValue(testBag,value);
                    var testPack=(GameGridInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
                    GameItem FakeItem(int n){
                        var item=(GameItem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameItemElement));
                        typeof(GameItem).GetField("<unitCount>k__BackingField",priv)!.SetValue(item,n);
                        Need(item.AddParent(testPack),"pack parent");
                        return item;
                    }
                    var flash=FakeItem(3);
                    Invoke(loadout,"BindFlash",flash);
                    var piece=FakeItem(3);
                    N("SplitItemPatch").GetMethod("Postfix",all)!.Invoke(null,new object[]{flash,piece});
                    Need(!flash.canActivateSlotItemFunc(flash,testPack,null),"no activation outside bag");
                    BagOpen(true);
                    Need(flash.mayActivateSlotItemFunc(flash,testPack,null) && piece.canActivateSlotItemFunc(piece,testPack,null),"split inherits activation");

                    flash.onActivateSlotItemFunc(flash,testPack,null);
                    Need(ReferenceEquals(Probe.Requested,flash),"activate chosen physical stack");
                    Need(!(bool)Invoke(loadout,"BeginFlash",stripRun,FakeItem(1)),"unrelated item");
                    var priorAP=me.AP;
                    bool Activate()=> (bool)Invoke(loadout,"BeginFlash",stripRun,flash);
                    var doneField=battleView.GetField("_throwDone",all)!;
                    Need(Activate() && doneField.GetValue(null) is Action,"native target selection");
                    Need(!(bool)Call("HiveFlash","Pending",sb),"desktop uses its own bag");
                    battleView.GetMethod("ClearPending",all)!.Invoke(null,new object[]{"testCancel"});
                    Need(doneField.GetValue(null)==null&&flash.unitCount==3&&me.Items[(int)ItemKind.Flashbang]==6&&me.AP==priorAP,"cancel is free");
                    Need(Activate(),"resume aiming");
                    var consume=(Action)doneField.GetValue(null)!;
                    battleView.GetMethod("ClearPending",all)!.Invoke(null,new object[]{"testCommit"});
                    BagOpen(false);
                    Need((bool)Invoke(stripRun,"Apply",BattleAction.Throw(ItemKind.Flashbang,tar.Pos)),"native flash "+tag);
                    consume();consume();
                    Need(flash.unitCount==2 && piece.unitCount==3 && me.Items[(int)ItemKind.Flashbang]==5,"exactly one from selected stack");
                    Need(tar.StunTurns>0 && !Ok(),"far stunned cannot strip "+tag);
                    var beforePos=me.Pos;var ap=me.AP;
                    RightClick("拆解 · 需靠近","攻击");
                    Probe.Selected!();
                    Need(((string)battleView.GetProperty("_hint",all)!.GetValue(null)!).Contains("手动") && Field(ss,"Grid")==null,"far feedback");
                    for(int i=0;i<5;i++)Need(!Ok(),"manual only");
                    Need(me.Pos==beforePos&&me.AP==ap,"no auto approach");
                    Need((bool)Invoke(stripRun,"Apply",BattleAction.Move(pair.near))&&me.Pos==pair.near,"manual move "+tag);
                    ap=me.AP;
                    Need(Ok(),"diagonal accepted "+tag);
                    RightClick("拆解机体","攻击");
                    var stale=Probe.Selected!;
                    tar.StunTurns=0;stale();
                    Need(Field(ss,"Grid")==null&&me.AP==ap&&me.Pos==pair.near,"stale click");
                    tar.StunTurns=0;tar.ShockStunned=true;Need(!Ok(),"stale shock flag");
                    tar.StunTurns=1;
                    var progress=Invoke(ss,"State",tar);
                    void SetS(string name,object val)=>ss.GetType().GetField(name,priv)!.SetValue(ss,val);
                    bool Counts(bool component,bool removed,bool reinforced,bool reader,bool locked=false)
                        =>(bool)Call("StripGrid","Counts",component,removed,reinforced,reader,locked);
                    Need(Counts(true,false,false,false)&&Counts(false,false,false,false),"live module and removable loot");
                    Need(!Counts(true,true,false,false)&&!Counts(true,false,true,false)&&!Counts(true,false,false,true),"removed, reinforced and unlocked fixtures");
                    Need(Counts(true,false,false,true,true),"locked reader blocks completion");
                    bool Complete(bool populated,bool revealed,bool outer,bool inner,bool cacheEmpty=true)
                        =>(bool)Call("StripGrid","Cleared",populated,revealed,outer,inner,cacheEmpty);
                    foreach(int mask in Enumerable.Range(0,32))
                        Need(Complete((mask&1)>0,(mask&2)>0,(mask&4)>0,(mask&8)>0,(mask&16)>0)==(mask==31),"machine gates");
                    SetS("Target",tar);SetS("Grid",progress);SetS("confirming",true);
                    int id=(int)T("StripTrial").GetField("FinishId",stat)!.GetRawConstantValue()!;
                    var perform=BattleAction.Search(id);perform.ActorId=me.Id;
                    Probe.Complete=Complete(true,false,true,true);
                    Need(!sb.CanApply(perform,out _)&&!tar.Down,"internal must be revealed");
                    Invoke(ss,"End",stripRun);
                    Need(ReferenceEquals(progress,Invoke(ss,"State",tar)),"same machine on resume");
                    Need(!ReferenceEquals(progress,Invoke(ss,"State",me)),"separate machines");
                    var receiver=(GameGridInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
                    var otherGrid=(GameGridInventory)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
                    var collector=progress.GetType().GetField("catcher",priv)!;
                    collector.SetValue(progress,receiver);
                    Need((bool)Invoke(progress,"IsCollector",receiver)&&!(bool)Invoke(progress,"IsCollector",otherGrid),"only matching collector");
                    collector.SetValue(progress,null);
                    SetS("Target",tar);SetS("Grid",progress);SetS("confirming",true);
                    Probe.Complete=Complete(true,true,true,false);
                    Need(!sb.CanApply(perform,out _),"internal still has modules");
                    Probe.Complete=Complete(true,true,false,true);
                    Need(!sb.CanApply(perform,out _),"outer still has modules");
                    Probe.Complete=Complete(true,true,true,true);
                    // Model native removal after Prefix and before Postfix.
                    progress.GetType().GetField("outer",priv)!.SetValue(progress,testPack);
                    var fire=T("TrialTamper").GetMethod("Prefix",stat)!;
                    object? Snapshot(GameItem part){
                        object?[] args={new List<GameItem>{part},null};
                        fire.Invoke(null,args);
                        return args[1];
                    }
                    var foreign=FakeItem(1);
                    typeof(GameItem).GetField("<parentInventory>k__BackingField",priv)!.SetValue(foreign,otherGrid);
                    Need(Snapshot(foreign)==null,"foreign grid ignored");
                    var component=FakeItem(1);
                    var owner=Snapshot(component)!;
                    Need(ReferenceEquals(owner,progress),"machine before removal");
                    Call("TrialTamper","Postfix",false,owner);
                    Need(Ok() && sb.CanApply(perform,out _),"normal removal");
                    if(tamper){
                    var healthBefore=tar.Hp;var killsBefore=sb.Stats.Kills;
                    typeof(GameItem).GetField("<parentInventory>k__BackingField",priv)!.SetValue(component,null);
                    Call("TrialTamper","Postfix",true,owner);
                    Need(!Ok() && !sb.CanApply(perform,out _) && !tar.Down,"failure blocks same-frame kill");
                    Probe.Alert=null;
                    Need((bool)Invoke(ss,"AbortFailed",stripRun)&&Field(ss,"Grid")==null&&Field(ss,"Target")==null,"exit on failure");
                    Need(Probe.Alert=="你触发了防拆装置，拆解失败！ 自毁已启动，下回合敌方行动结束后原地自爆。无法中断！" && !(bool)Invoke(ss,"AbortFailed",stripRun),"failure notice once");
                    Need(tar.Hp==healthBefore&&!tar.Down&&me.AP==ap&&sb.Stats.Kills==killsBefore,"no death or penalty");
                    Need((bool)Call("StripMenu","Allow",tar.Pos.X,tar.Pos.Y,true,sb,false,false,null!,-1,null!,false,0),"no custom retry on armed target");
                    void Signal(EventType evt,int actor)=>typeof(Battle).GetMethod("Emit",priv)!.Invoke(sb,new object[]{evt,actor,0,0,tar.Pos,tar.Pos});
                    Signal(EventType.StunShrugged,tar.Id);Signal(EventType.Flashed,me.Id);
                    Need(!Ok(),"resisted control and other targets remain locked");
                    Signal(k%2==0?EventType.Flashed:EventType.Stunned,tar.Id);
                    Need(!Ok() && !sb.CanApply(perform,out _) && tar.StunTurns==0,"fresh signal cannot unlock");
                    continue;
                    }
                    Need(Ok() && ReferenceEquals(progress,Invoke(ss,"State",tar)),"untampered panel");
                    SetS("Target",tar);SetS("Grid",progress);SetS("confirming",true);
                    tar.StunTurns=0;Need(!sb.CanApply(perform,out _),"recheck control");
                    tar.StunTurns=1;
                    me.Pos=beforePos;Need(!sb.CanApply(perform,out _),"recheck range");me.Pos=pair.near;
                    foreach(var other in sb.Units.Where(e=>!e.IsAlly&&e!=tar))other.Down=true;
                    Need(sb.CanApply(perform,out _)&&!tar.Down,"preview nonmutating");
                    int kills=sb.Stats.Kills;
                    Need((bool)Invoke(stripRun,"Apply",perform),"trial commit "+tag);
                    Need(tar.Down&&tar.Hp==0&&!tar.Bleeding&&tar.Body==BodyState.Dead&&sb.Stats.Kills==kills+1,"death "+tag);
                    Need(!sb.CanApply(perform,out _)&&me.AP==ap&&me.Pos==pair.near,"one commit, no movement");
                    if(k==4)Need(sb.Cleared&&sb.ObjectiveDone,"last guard must clear");
                    Console.WriteLine("PASS disassembly "+tag+" bag activation / cancel / consume once / manual range / layers / death");
                }finally{currentView.SetValue(null,null);currentStrip.SetValue(null,null);}
                }
                Console.WriteLine("PASS tamper abort / immune / no retry "+tag);
                var room=(Battle)Field(p,"Room");
                CheckOpen(room,k,"practice "+tag);
                if(k==4)Need(room.Alarm.Cell==new Pos(9,5)&&!room.AlarmBlocks(new Pos(11,6))&&room.Grid.Walkable(new Pos(10,7))&&!room.Grid.Walkable(new Pos(11,7))&&room.Grid.Walkable(new Pos(12,7)),"trial rotor "+tag);
            if(k==5)Need(room.Alarm.Cell==new Pos(1,6)&&!room.AlarmBlocks(new Pos(11,4)),"trial relay "+tag);
                var active=T("Practice").GetField("Current",stat)!;
                Need(Reserved(),"store reserves space");
                var nativeHeight=(float)N("BattleView").GetMethod("ComputeAreaH",all)!.Invoke(null,new object[]{1f,0f})!;
                active.SetValue(null,p);
                var art=Activator.CreateInstance(T("ClawLooks"),priv,null,new object[]{room,seed},null)!;
                var looks=T("Practice").GetField("Looks",priv)!;
                looks.SetValue(p,art);
                var enemies=room.Units.Where(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief&&!u.Down).ToList();
                Need(enemies.Count>=3,"missing eligible trial units "+tag);
                var facing=N("BattleView").GetMethod("FacingKey",all)!;
                var distinct=new HashSet<string>();
                foreach(var unit in enemies){
                    var original=unit.Facing;
                    unit.Facing=Dir.Left;
                    object[] inputs={unit,"nr_thief",true};
                    var key=(string)facing.Invoke(null,inputs)!;
                    Need(key.StartsWith("nrd_claw")&&(bool)inputs[2],"left "+tag);
                    unit.Facing=Dir.Right;inputs[2]=false;
                    Need((string)facing.Invoke(null,inputs)! == key&&!(bool)inputs[2],"right "+tag);
                    unit.Facing=original;
                    distinct.Add(key);
                    foreach(string end in new[]{"_up","_down"})
                       Need((string)Invoke(art,"Resolve",unit,"nr_thief"+end)==key+end,"turn "+tag);
                    Need((string)Invoke(art,"Resolve",unit,"nr_thief_gun")=="nr_thief_gun","gun");
                    unit.Down=true;
                    var shown=(Dictionary<int,Dir>)Field(art,"playbackFacing");
                    foreach(var dir in new[]{Dir.Left,Dir.Right,Dir.Up,Dir.Down}){
                        unit.Facing=dir;
                        inputs[2]=dir==Dir.Left;
                        string suffix=dir==Dir.Up?"_up":dir==Dir.Down?"_down":"";
                        Need((string)facing.Invoke(null,inputs)! == key+suffix && (bool)inputs[2]==(dir==Dir.Left),"held upright "+tag);
                        shown[unit.Id]=dir==Dir.Up?Dir.Down:Dir.Up;
                        Need((string)facing.Invoke(null,inputs)! == key+(dir==Dir.Up?"_down":"_up"),"held facing "+tag);
                        shown.Remove(unit.Id);
                        Need((string)facing.Invoke(null,inputs)! == key+suffix,"final standing frame "+tag);
                        unit.Facing=dir==Dir.Left?Dir.Right:Dir.Left;
                        var lying=(string)Invoke(art,"ResolveBody",unit,"nr_thief_body");
                        Need(lying==key+(dir==Dir.Left?"_body":"_body_r"),"body orientation "+tag);
                    }
                    Need((string)Invoke(art,"ResolveBody",unit,"nr_thief_body_gun")=="nr_thief_body_gun","gun body");
                    unit.Down=false;unit.Facing=original;
                }
                Need(distinct.Count==Math.Min(enemies.Count,5),"rotation "+tag);
                Need((string)Invoke(art,"Resolve",room.Player,"nr_player")=="nr_player","player");
                looks.SetValue(p,null);
                var oldDir=enemies[0].Facing;enemies[0].Facing=Dir.Right;
                Need((string)facing.Invoke(null,new object[]{enemies[0],"nr_thief",false})! == "nr_thief","baseline "+tag);
                enemies[0].Facing=oldDir;
                Console.WriteLine($"PASS claw {tag} enemies={enemies.Count} designs={distinct.Count}");
                Need(Reserved(),"native bag space must remain reserved");
                var area=(float)N("BattleView").GetMethod("ComputeAreaH",all)!.Invoke(null,new object[]{1f,0f})!;
                Need(area==nativeHeight && area>0,"native bag height changed");
                object[] zoom={room,true,0f,53f};
                Call("HiveOpeningScale","After",zoom);
                Need((float)zoom[2]==53f,"fit whole map");
                zoom[2]=80f;Call("HiveOpeningScale","After",zoom);
                Need((float)zoom[2]==80f,"retain manual zoom");
                zoom[1]=false;zoom[2]=0f;Call("HiveOpeningScale","After",zoom);
                Need((float)zoom[2]==0f,"no reset on rebuild");
                active.SetValue(null,null);
                Need(Reserved(),"restore store");
                var w=room.WeaponInHand(1);
                Need(w!=null&&w.Id=="smg"&&w.Caliber==10&&room.Player.Items[0]==6&&room.MyAmmoAt(AmmoKeys.Key(10,AmmoKind.Standard))==120,"kit "+tag);
                var med=room.Clone(room.Rng.State);
                med.Player.AP=20;
                med.Player.Hp=Math.Max(1,med.Player.MaxHp-30);
                med.Player.Bleeding=true;
                Need(Medicine(med)==ItemKind.BasicBandage,"medical basic "+tag);
                med.Player.Items[(int)ItemKind.BasicBandage]=0;
                if(typeof(RulesConfig).GetField("HemoBandageTemp")!=null){
                    Need(med.Player.Items[(int)ItemKind.OintmentBandage]==2 && med.Player.Items[(int)ItemKind.BloodBag]==0,"trial kit "+tag);
                    Need(Medicine(med)==ItemKind.OintmentBandage,"medical healing priority "+tag);
                    Need(med.Apply(BattleAction.Use(ItemKind.OintmentBandage)),"native regeneration "+tag);
                    med.Player.Hp=med.Player.MaxHp;
                    Need(Medicine(med)==ItemKind.HemoBandage,"medical protection "+tag);
                    Need(med.Apply(BattleAction.Use(ItemKind.HemoBandage)),"native protection "+tag);
                }else{
                    Need(med.Player.Items[(int)ItemKind.BloodBag]==2,"legacy kit "+tag);
                    Need(Medicine(med)==ItemKind.HemoBandage,"legacy medicine "+tag);
                }
                Array.Clear(med.Player.Items);
                Need(Medicine(med)==null,"empty medicine "+tag);
                Need(T("Practice").GetMethod("Equipment",priv)==null && T("Practice").GetMethod("Detach",priv)==null &&
                     T("Practice").GetMethod("Restore",priv)==null,"offline kit touches native view "+tag);
                Need(room.MyHand(1).Loaded==room.MyHand(1).Capacity,"full mag");
                room.MyHand(1).Loaded=0;room.Player.AP=20;
                Need(room.Apply(BattleAction.Reload(1))&&room.MyHand(1).Loaded>0&&room.MyAmmoAt(AmmoKeys.Key(10,AmmoKind.Standard))<120,"trial reload "+tag);
                if(k==6){
                    var f=T("Practice").GetField("Current",stat)!;f.SetValue(null,p);
                    room.Player.Pos=new Pos(11,8);
                    Need((bool)Invoke(p,"Apply",BattleAction.Search(814))&&!(bool)Invoke(p,"Apply",BattleAction.Search(814))&&(int)Field(p,"Modules")==0,"test module");
                    f.SetValue(null,null);
                }
                if(k<6){
                    var field=T("Practice").GetField("Current",stat)!;field.SetValue(null,p);
                    var sv=Call("Salvage","For",room);room.Player.Pos=(Pos)Field(sv,"Job");Invoke(sv,"Discover",room,0);
                    Need((bool)Invoke(p,"Apply",BattleAction.Rescue(8901,ItemKind.BasicBandage))&&(bool)Field(p,"Drop"),"practice rescue");
                    var prompt=Invoke(sv,"RescueNotice",1f,false) as string;
                    Need(prompt=="救援成功！"+Field(Field(sv,"Map"),"Dept")+"钥匙卡已掉落，请原地拾取。","trial rescue replaces discovery "+tag);
                    var door=room.Doors[0];
                    room.Player.Pos=Enumerable.Range(0,room.Grid.Count).Select(z=>room.Grid.At(z)).First(t=>room.Grid.Adjacent(t,door.Pos)&&room.Grid.Walkable(t)&&reach[room.Grid.Index(t)]>=0);
                    var mapInfo=Field(sv,"Map");
                    harmony.Patch(slotFind,prefix:new HarmonyMethod(slotStub));
                    harmony.Patch(transfer,prefix:new HarmonyMethod(transferStub));
                    try{CardChecks.Trial(mod,p,room,(string)Field(mapInfo,"Card"),(string)Field(mapInfo,"Dept"),level);}
                    finally{harmony.Unpatch(slotFind,slotStub);harmony.Unpatch(transfer,transferStub);}
                    Need(Invoke(sv,"RescueNotice",2f,false)==null,"stale trial notice "+tag);
                    field.SetValue(null,null);
                }
                // A fresh arena lets native Hurt settle several hits before rendering.
                var hitTrial=Activator.CreateInstance(T("Practice"),priv,null,new object[]{k,level,seed},null)!;
                var arena=(Battle)Field(hitTrial,"Room");
                var hitArt=Activator.CreateInstance(T("ClawLooks"),priv,null,new object[]{arena,seed},null)!;
                looks.SetValue(hitTrial,hitArt);active.SetValue(null,hitTrial);
                var targets=arena.Units.Where(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief).ToList();
                var free=Enumerable.Range(0,arena.Grid.Count).Select(x=>arena.Grid.At(x)).First(pos=>arena.Grid.Walkable(pos)&&!arena.IsOccupied(pos)&&arena.BodyAt(pos)==null);
                targets.Add((Unit)Call("Salvage","AddEnemy",arena,free,true));
                var bodyKey=N("BattleView").GetMethod("BodyKey",all)!;
                var cache=(System.Collections.IDictionary)N("Art").GetField("Cache",all)!.GetValue(null)!;
                // No Unity renderer here. A null cache entry exercises native nr_body fallback.
                cache["nr_thief_body"]=null;
                var hurt=typeof(Battle).GetMethod("Hurt",priv)!;
                foreach(var victim in targets){
                    victim.Facing=(victim.Id%2==0)?Dir.Left:Dir.Right;
                    string Stand()=>(string)facing.Invoke(null,new object[]{victim,"nr_thief",true})!;
                    string skin=Stand();
                    Need(skin.StartsWith("nrd_claw"),"claw ensure "+tag);
                    arena.Events.Clear();
                    void Damage(int n)=>hurt.Invoke(arena,new object?[]{victim,n,WeaponClass.Gun,false,0,false,-1,false,false,null});
                    Damage(4);Damage(6);
                    Need(!victim.Down && Stand()==skin && arena.Events.Count(e=>e.Type==EventType.Damaged)>=2,"nonlethal "+tag);
                    Damage(victim.Hp+15);
                    Need(victim.Down && arena.Events.Any(e=>e.Type==EventType.UnitDown) && arena.BodyAt(victim.Pos)==victim,"fell "+tag);
                    Need(Stand()==skin,"pending fatal hit "+tag);
                    string body=(string)bodyKey.Invoke(null,new object[]{victim})!;
                    Need(body==skin+(victim.Facing==Dir.Left?"_body":"_body_r"),"mismatched corpse "+body+" "+tag);
                    looks.SetValue(hitTrial,null);
                    Need((string)bodyKey.Invoke(null,new object[]{victim})! == "nr_body","original mode "+tag);
                    looks.SetValue(hitTrial,hitArt);
                }
                if(k<6){
                    var patient=(Unit)Field(Call("Salvage","For",arena),"Patient");
                    Need((string)bodyKey.Invoke(null,new object[]{patient})! == "nr_body","patient body "+tag);
                }
                cache.Remove("nr_thief_body");
                active.SetValue(null,null);
                Console.WriteLine($"PASS hit-to-body {tag} units={targets.Count} including reinforcement");
                trials++;
            }
        }
    }
    // Real route fixtures use the game recorder. No trial kit or temporary loadout.
    int liveRuns=0, liveFailures=0;
    var dock=N("BagDock");
    harmony.Patch(battleView.GetMethod("ThrowAt",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("ThrowUI")!));
    harmony.Patch(N("GameBridge").GetMethod("ConsumeOne",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("CountOne")!));
    harmony.Patch(dock.GetMethod("get_Night",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("NightActive")!));
    harmony.Patch(dock.GetMethod("Sync",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("SyncDock")!));
    harmony.Patch(T("HiveFlash").GetMethod("HideContents",stat)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("HideOwned")!));
    var manual=dock.GetField("_manualOpen",all)!;
    var setting=dock.GetField("_setting",all)!;
    var holds=(HashSet<string>)dock.GetField("_holds",all)!.GetValue(null)!;
    string DockMode()=>dock.GetProperty("Current",all)!.GetValue(null)!.ToString()!;
    bool Waiting(Battle room)=>(bool)Call("HiveFlash","Pending",room);
    harmony.Patch(T("HiveFlash").GetMethod("Tick",stat)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("ReadButtons")!));
    void ReleaseAim(bool held=false){Probe.Held=held;Call("HiveFlash","Tick");}
    void StopAim()=>battleView.GetMethod("ClearPending",all)!.Invoke(null,new object[]{"testCancel"});
    var hs=T("HiveStrip");
    var fieldLive=hs.GetField("Live",stat)!;
    var liveId=(int)hs.GetField("Base",stat)!.GetRawConstantValue()!;
    var session=N("RunSession");
    var sessionFields=new[]{"_route","_node","_battle","_active"}.Select(x=>session.GetField(x,all)!).ToArray();
    var priorSession=sessionFields.Select(x=>x.GetValue(null)).ToArray();
    var tip=T("Practice").GetField("Current",stat)!;
    try{
        Need(tip.GetValue(null)==null,"desktop leaked");
        foreach(bool tamper in new[]{false,true})
        for(int level=0;level<3;level++){
            var rng=new Rng(1985);
            var route=Sites.Generate(site.Id,rng,0,cfg);
            RoomBudget.Assign(route,(RunDifficulty)level,cfg);
            RoomGoods.Assign(route,_=>new[]{Sites.DenId},rng);
            Alarms.Assign(route,cfg,rng);
            if(tamper)Call("Frames","Begin",route,Call("HiveOptions","Default"));
            Need(route.Nodes.Count(n=>n.Kind!=RoomKind.Rest)==7,"seven salvage rooms");
            foreach(var node in route.Nodes.Where(n=>n.Kind!=RoomKind.Rest)){
                var rs=(RoomSetup)setupFor.Invoke(null,new object[]{route,node,new NightRun.Rules.Loadout(),false})!;
                var live=new Battle(rs,cfg,1985){RecordEvents=true};
                var film=RoomRecorder.Start(live,rs,1985,null);
                var hero=live.Player;
                var tar=live.Units.First(u=>!u.IsAlly && u.Def==EnemyDefs.Thief&&!u.Down);
                var near=Enumerable.Range(0,live.Grid.Count).Select(live.Grid.At)
                    .First(c=>live.Grid.Walkable(c)&&!live.IsOccupied(c)&&Math.Max(Math.Abs(c.X-tar.Pos.X),Math.Abs(c.Y-tar.Pos.Y))==1&&live.CanSee(c,tar.Pos));
                hero.Pos=near;tar.StunTurns=1;
                var clone=live.Clone(135);
                Need((bool)Call("HiveStrip","Matches",route,node,live,live),"route match");
                Need(!(bool)Call("HiveStrip","Matches",route,node,clone,live),"clone rejected");
                Need(!(bool)Call("HiveStrip","Matches",route,null!,live,live),"no corridor");
                var act=BattleAction.Search(liveId+tar.Id);act.ActorId=hero.Id;
                Need(!live.CanApply(act,out _),"no session");
                currentView.SetValue(null,live);
                var sf=new object[]{route,node,live,true};
                for(int i=0;i<sf.Length;i++)sessionFields[i].SetValue(null,sf[i]);
                Call("HiveStrip","Bind",live,null!);
                var ctx=fieldLive.GetValue(null)!;
                Need(ctx!=null&&ReferenceEquals(Field(ctx,"Room"),live)&&Field(ctx,"Looks")!=null,"live bind");
                Need((string)Invoke(Field(ctx!,"Looks"),"Resolve",tar,"nr_thief")=="nr_thief","no sprite provider must retain native art");
                Need((bool)Field(ctx!,"Exploring")&&Field(Field(ctx!,"Bag"),"Loadout")==null&&tip.GetValue(null)==null,"no issued items");
                int used=0;
                Action spend=()=>used++;
                bool BeginAim(ItemKind kind,Action? consume)=>(bool)battleView.GetMethod("BeginThrow",all)!.Invoke(null,new object?[]{kind,consume,null})!;
                var throwDone=battleView.GetField("_throwDone",all)!;
                int apStart=hero.AP;
                setting.SetValue(null,true);
                manual.SetValue(null,true);
                Need(DockMode()=="Open","manual bag before activation");
                int pushes=Probe.SyncCount, hides=Probe.HideCount;
                hero.AP=0;
                Need(!BeginAim(ItemKind.Flashbang,spend)&&!Waiting(live)&&DockMode()=="Open","short AP leaves bag alone");
                hero.AP=apStart;
                Need(BeginAim(ItemKind.Smoke,spend)&&!Waiting(live),"ignore other items");StopAim();
                Need(BeginAim(ItemKind.Flashbang,null)&&!Waiting(live),"ignore non-bag selection");StopAim();
                Need(BeginAim(ItemKind.Flashbang,spend)&&Waiting(live),"arm for release");
                ReleaseAim(true);
                Need(Waiting(live)&&DockMode()=="Open","wait until release");
                StopAim();ReleaseAim();
                Need(!Waiting(live)&&DockMode()=="Open"&&Probe.SyncCount==pushes,"early cancel");
                Need(BeginAim(ItemKind.Flashbang,spend),"arm again");
                ReleaseAim();ReleaseAim();
                Need(!Waiting(live)&&DockMode()=="Collapsed"&&Probe.SyncCount==pushes+1&&Probe.HideCount==hides+1,"close once");
                Need(ReferenceEquals(throwDone.GetValue(null),spend)&&used==0&&hero.AP==apStart,"native callback untouched");
                StopAim();
                Need(DockMode()=="Collapsed"&&throwDone.GetValue(null)==null&&used==0&&hero.AP==apStart,"no item spent on cancel");
                Need(BeginAim(ItemKind.Flashbang,spend),"already closed");ReleaseAim();StopAim();
                Need(DockMode()=="Collapsed","never toggle open");
                holds.Add("test-hold");
                Need(DockMode()=="Open"&&BeginAim(ItemKind.Flashbang,spend),"automatic open");ReleaseAim();
                Need(DockMode()=="Collapsed","held bag hidden");StopAim();
                Need(DockMode()=="Open"&&holds.Remove("test-hold"),"restore automatic reason");
                setting.SetValue(null,false);
                Need(DockMode()=="Pinned"&&BeginAim(ItemKind.Flashbang,spend),"pinned bag");ReleaseAim();
                Need(DockMode()=="Collapsed"&&!(bool)setting.GetValue(null)!,"temporary only");
                StopAim();
                Need(DockMode()=="Pinned"&&used==0,"restore pin on cancel");
                setting.SetValue(null,true);
                int flashStart=hero.Items[(int)ItemKind.Flashbang];
                hero.Items[(int)ItemKind.Flashbang]=2;
                var sampleFlash=Mock(2);
                var legal=Enumerable.Range(0,live.Grid.Count).Select(live.Grid.At).First(pos=>live.CanApply(BattleAction.Throw(ItemKind.Flashbang,pos),out _));
                var illegal=Enumerable.Range(0,live.Grid.Count).Select(live.Grid.At).Last(pos=>!live.CanApply(BattleAction.Throw(ItemKind.Flashbang,pos),out _));
                var throwAt=battleView.GetMethod("ThrowAt",all)!;
                setting.SetValue(null,false);
                Probe.Spent=null;Probe.Debits=0;
                Probe.Commit=a=>{StopAim();return live.Clone(742).Apply(a);};
                Need(!(bool)session.GetMethod("OnItemUsed",all)!.Invoke(null,new object[]{ItemKind.Flashbang,sampleFlash})! && Waiting(live),"bag defers debit");
                ReleaseAim();
                throwAt.Invoke(null,new object[]{illegal});
                Need(DockMode()=="Collapsed"&&throwDone.GetValue(null)!=null&&Probe.Debits==0,"invalid cell keeps aim");
                throwAt.Invoke(null,new object[]{legal});
                Need(DockMode()=="Pinned"&&throwDone.GetValue(null)==null&&Probe.Debits==1&&ReferenceEquals(sampleFlash,Probe.Spent),"debit selected stack once and restore");
                hero.Items[(int)ItemKind.Flashbang]=flashStart;
                setting.SetValue(null,true);
                var strip=Field(ctx!,"Strip");
                var grid=Invoke(strip,"State",tar);
                void Select(){
                    strip.GetType().GetField("Target",priv)!.SetValue(strip,tar);
                    strip.GetType().GetField("Grid",priv)!.SetValue(strip,grid);
                    strip.GetType().GetField("confirming",priv)!.SetValue(strip,true);
                }
                Need((bool)Call("StripTrial","Allowed",ctx!,tar),"allowed live");
                Need(!live.CanApply(act,out _),"no forged finish");
                Select();Probe.Complete=false;
                Need(!live.CanApply(act,out _),"incomplete");
                Probe.Complete=true;
                Need(live.CanApply(act,out _)&&!tar.Down&&!clone.CanApply(act,out _),"dry no mutation or clone");
                if(tamper){
                var beforeHp=tar.Hp;var beforeAP=hero.AP;
                Call("TrialTamper","Postfix",true,grid);
                Need(!live.CanApply(act,out _) && (bool)Invoke(strip,"AbortFailed",ctx!),"tamper abort");
                Need(!tar.Down&&tar.Hp==beforeHp&&hero.AP==beforeAP,"no penalty");
                Need(!(bool)Call("StripTrial","Allowed",ctx!,tar),"repeat denied");
                Call("TrialRestun","After",live,EventType.Stunned,tar.Id);
                Need(!(bool)Call("StripTrial","Allowed",ctx!,tar),"restun cannot unlock");
                hero.Hp=hero.MaxHp=1000;
                int detonation=VaultFlow.StartLog();
                Need(film.Apply(live,BattleAction.EndTurn())&&!tar.Down&&tar.StunTurns==0,"first end");
                Need(film.Apply(live,BattleAction.EndTurn())&&tar.Down&&tar.Body==BodyState.Dead,"second end");
                var proof=RoomReplay.Run(film.Finish(live,null),null);
                var explosions=VaultFlow.FinishLog(detonation);
                Need(explosions.Count(x=>x.StartsWith("[战斗] ") && x.EndsWith(" 自毁。"))==1,
                    "detonation logged once "+string.Join(" / ",explosions));
                Need(!film.Broken&&proof.Ok&&proof.Matched==proof.Steps,"detonation replay "+node.Id+" "+proof.Error+" "+proof.FailWhat);
                Call("HiveStrip","LeaveRoom");liveFailures++;continue;
                }
                Invoke(strip,"End",ctx!);
                setting.SetValue(null,false);
                Need(BeginAim(ItemKind.Flashbang,spend),"leave while aiming");ReleaseAim();
                Need(DockMode()=="Collapsed","hidden when leaving");
                Call("HiveStrip","LeaveRoom");
                Need(DockMode()=="Pinned"&&!Waiting(live),"restore on exit");
                StopAim();setting.SetValue(null,true);
                Need(fieldLive.GetValue(null)==null && !live.CanApply(act,out _),"close");
                manual.SetValue(null,true);
                Need(BeginAim(ItemKind.Flashbang,spend)&&!Waiting(live)&&DockMode()=="Open","unbound battle untouched");
                StopAim();manual.SetValue(null,false);
                Call("HiveStrip","Bind",live,null!);
                var again=fieldLive.GetValue(null)!;
                Need(ReferenceEquals(strip,Field(again,"Strip"))&&ReferenceEquals(grid,Invoke(strip,"State",tar)),"keep progress on revisit");
                Select();
                var wrong=BattleAction.Search(liveId+tar.Id+1);wrong.ActorId=hero.Id;
                Need(!live.CanApply(wrong,out _),"foreign target");
                int kills=live.Stats.Kills;
                Need(film.Apply(live,act)&&!film.Broken,"native recorded strip");
                Need(tar.Down&&tar.Body==BodyState.Dead&&live.Stats.Kills==kills+1&&!live.CanApply(act,out _),"once only");
                var tape=film.Finish(live,null);
                var play=RoomReplay.Run(tape,null);
                Need(play.Ok&&play.Matched==play.Steps,"live replay "+node.Id+" "+play.Error+" "+play.FailWhat);
                Need((int)hs.GetField("Playback",stat)!.GetValue(null)! ==0,"replay isolation");
                if(liveRuns==0){
                    var part=CardFixture.Make("scrap_metal");
                    var broughtPart=CardFixture.Make("scrap_metal");
                    var existing=new HashSet<GameItem>{broughtPart};
                    var registered=new List<GameItem>();
                    int grab=VaultFlow.StartLog();
                    for(int repeat=0;repeat<2;repeat++)
                        Call("HiveStrip","Register",new GameItem[]{part,broughtPart},existing,registered);
                    var receipt=VaultFlow.FinishLog(grab);
                    Need(receipt.Where(x=>x.StartsWith("[缴获]")).SequenceEqual(new[]{
                        $"[缴获] 拿走 scrap_metal（{part.name??part.identifier}）×1"}),"new loot only "+string.Join(" / ",receipt));
                    Console.WriteLine("PASS native log disassembly loot once, carried part excluded");
                    VaultFlow.CheckTransfer(mod,harmony,part);
                }
                Call("HiveStrip","LeaveRoom");
                liveRuns++;
            }
            Call("HiveStrip","Reset");
        }
        GameItem Mock(int n){
            var it=(GameItem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameItemElement));
            typeof(GameItem).GetField("<unitCount>k__BackingField",priv)!.SetValue(it,n);return it;
        }
        var brought=Mock(1);var prev=Mock(1);var unpacked=Mock(1);var packed=Mock(1);
        var gained=(List<GameItem>)Call("HiveStrip","NewItems",new[]{brought,prev,unpacked,packed,packed,Mock(0)},new HashSet<GameItem>{brought},new List<GameItem>{prev});
        Need(gained.SequenceEqual(new[]{unpacked,packed}),"loot delta");
        var before=new HashSet<GameItem>{brought};
        var split=Mock(1);
        hs.GetField("prior",stat)!.SetValue(null,before);
        Call("HiveStrip","Split",brought,split);
        hs.GetField("prior",stat)!.SetValue(null,null);
        var actualLoot=(List<GameItem>)session.GetField("_loot",all)!.GetValue(null)!;
        var snapshot=actualLoot.ToArray();
        try{
            actualLoot.Add(prev);
            var owned=new[]{brought,split,prev,unpacked,packed,packed,Mock(0)};
            Call("HiveStrip","Register",owned,before,actualLoot);
            Call("HiveStrip","Register",owned,before,actualLoot);
            Need(actualLoot.Skip(snapshot.Length).SequenceEqual(new[]{prev,unpacked,packed}),"native loot once, split stays owned");
            Console.WriteLine("PASS native loot list, repeated registration, carried split excluded");
            SettlementTrial.Run(harmony,session,actualLoot,actualLoot.Skip(snapshot.Length).ToArray(),new[]{brought,split});
        }finally{actualLoot.Clear();actualLoot.AddRange(snapshot);}
    }finally{
        Call("HiveStrip","Reset");currentView.SetValue(null,null);
        for(int i=0;i<priorSession.Length;i++)sessionFields[i].SetValue(null,priorSession[i]);
    }
    Need(liveRuns==21&&liveFailures==21,"live coverage");
    Console.WriteLine($"PASS native log {liveFailures} detonations with replay, once each");
    Console.WriteLine("PASS 21 armed live failures with two end turns and matched replay");
    Console.WriteLine($"PASS Hive flash bag targeting {liveRuns} rooms, release, failure, cancel, retry, held, pinned, unbound, invalid/valid cell, one debit callback, exit cleanup");
    Console.WriteLine("PASS Hive live disassembly 21 rooms with recorder, replay, progress, tamper, no free kit, loot delta");
    Console.WriteLine($"PASS maps={runs} trials={trials} candidates={jobs.Count}");
}

// Execute only the native loot-retention block in the isolated CLR. Do not run
// the shop, wound/economy/save callbacks, or invoke Unity destruction.
static class SettlementTrial {
    static readonly List<GameItem> removed=new();
    public static bool Destroy(GameItemElement __instance){removed.Add(__instance);return false;}
    public static void LootOnly(string key,Action callback){if(key=="丢掉战利品")callback();}
    public static IEnumerable<CodeInstruction> Isolate(IEnumerable<CodeInstruction> instructions){
        var code=instructions.ToList();
        int start=code.FindIndex(i=>i.opcode==System.Reflection.Emit.OpCodes.Stsfld&&i.operand is FieldInfo f&&f.Name=="_lostGear");
        if(start<0||code[start+2].operand is not FieldInfo field||field.Name!="down")throw new Exception("native retention start");
        int stop=code.FindIndex(start+3,i=>i.opcode==System.Reflection.Emit.OpCodes.Ldsfld&&i.operand is FieldInfo f&&f.Name=="_state");
        if(stop<0||!code.Skip(start).Take(stop-start).Any(i=>i.operand as string=="丢掉战利品"))throw new Exception("retention branch");
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0);
        for(int j=start+3;j<stop;j++){
            var op=code[j];
            if(op.operand is MethodInfo mi&&mi.DeclaringType?.Name=="ProbeLog"&&mi.Name=="Try")op.operand=typeof(SettlementTrial).GetMethod("LootOnly");
            yield return op;
        }
        var ret=new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
        ret.labels.AddRange(code[stop].labels);
        yield return ret;
    }
    public static void Run(Harmony h,Type session,List<GameItem> loot,GameItem[] earned,GameItem[] own){
        var finish=session.GetMethod("FinishRun",BindingFlags.Static|BindingFlags.NonPublic)!;
        var destroy=typeof(GameItemElement).GetMethod("Destroy",Type.EmptyTypes)!;
        var slice=typeof(SettlementTrial).GetMethod("Isolate")!;
        var guard=typeof(SettlementTrial).GetMethod("Destroy")!;
        var saved=loot.ToArray();loot.Clear();loot.AddRange(earned);removed.Clear();
        try{
            h.Patch(destroy,prefix:new HarmonyMethod(guard));
            h.Patch(finish,transpiler:new HarmonyMethod(slice));
            finish.Invoke(null,new object[]{false});
            if(!loot.SequenceEqual(earned)||removed.Count!=0)throw new Exception("extract retention");
            finish.Invoke(null,new object[]{true});
            if(loot.Count!=0||!removed.SequenceEqual(earned)||removed.Intersect(own).Any())throw new Exception("down removal");
            finish.Invoke(null,new object[]{true});
            if(!removed.SequenceEqual(earned))throw new Exception("duplicate loss");
            Console.WriteLine("PASS Phase3 D02 native FinishRun loot branch in isolation: extract keeps 3, down loses 3 once, own/split excluded");
        }finally{
            h.Unpatch(finish,slice);h.Unpatch(destroy,guard);
            loot.Clear();loot.AddRange(saved);removed.Clear();
        }
    }
}
public static class Probe {
    public static IEnumerable<CodeInstruction> NoRender(IEnumerable<CodeInstruction> code){yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);}
    public static void NoRefreshUI(bool full){}
    public static IEnumerable<CodeInstruction> NoRefresh(IEnumerable<CodeInstruction> code){
        foreach(var ins in code){
            if(ins.operand is MethodInfo m && m.Name=="Refresh" && m.DeclaringType?.Name=="BattleView")
                ins.operand=typeof(Probe).GetMethod("NoRefreshUI");
            yield return ins;
        }
    }
    public static string? Alert;
    public static GameItem? Requested;
    public static void Queue(object bag,GameItem item)=>Requested=item;
    public static IEnumerable<CodeInstruction> FixedFrame(IEnumerable<CodeInstruction> code){
        foreach(var ins in code){
            if(ins.operand is MethodInfo m && m.Name=="RequestFlash"){
                ins.operand=typeof(Probe).GetMethod("Queue");ins.opcode=System.Reflection.Emit.OpCodes.Call;
            }
            yield return ins;
        }
    }
    public static bool Notice(string __0){Alert=__0;return false;}

    public static GameSlotInventory? Receiver;
    public static bool FindEquipmentSlot(GameSlotInventory __instance,GameItem __0,ref SlotMarker? __result){
        if(!ReferenceEquals(__instance,Receiver))return true;
        Tool=__0;
        Slot=(SlotMarker)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SlotMarker));
        Slot.numTransfer=1;__result=Slot;return false;
    }
    public static GameGridInventory? Tray;
    public static SlotMarker? Slot;
    public static GameItem? Tool;
    public static int Free;
    public static bool SkipAttach;
    public static bool FindToolSlot(GameGridInventory __instance,GameItem __0,ref SlotMarker? __result){
        if(!ReferenceEquals(__instance,Tray))return true;
        Tool=__0;
        Slot=Free<=0 ? null : (SlotMarker)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(SlotMarker));
        if(Slot!=null)Slot.numTransfer=1;
        __result=Slot;return false;
    }
    public static bool PutTool(SlotMarker __instance,int __0,ref int __result){
        if(!ReferenceEquals(__instance,Slot))return true;
        if(__0<1||Free<=0)throw new Exception("bad transfer");
        if(Receiver!=null){
            if(!Tool!.AddParent(Receiver))throw new Exception("slot attachment");
            typeof(GameSlotInventory).GetField("currentItem",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(Receiver,Tool);
        }else if(Tool!.unitCount>1){
            typeof(GameItem).GetField("<unitCount>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(Tool,Tool.unitCount-1);
        }else if(!SkipAttach&&!Tool.AddParent(Tray!))throw new Exception("attach failed");
        Free--;__result=1;return false;
    }
    public static bool Complete;
    public static bool ReadMachine(ref bool __result){__result=Complete;return false;}
    public static IEnumerable<CodeInstruction> OmitUi(IEnumerable<CodeInstruction> code,MethodBase __originalMethod){
        foreach(var ins in code){
            if(ins.operand is MethodInfo m&&m.DeclaringType==typeof(ModReflect)&&m.Name=="CallStatic")
                ins.operand=typeof(Probe).GetMethod(m.GetParameters()[0].ParameterType==typeof(Type)?"InterceptType":"Intercept");
            if(__originalMethod.DeclaringType?.Name=="VaultMenu"&&ins.operand is MethodInfo set&&set.DeclaringType==typeof(ModReflect)&&set.Name=="SetStatic"&&
               set.GetParameters()[0].ParameterType==typeof(string))
                ins.operand=typeof(Probe).GetMethod("SetHint");
            yield return ins;
        }
    }
    public static string? HintText;
    public static void SetHint(string type,string member,object value){
        if(type!="NightRun.BattleView"||member!="_hint")throw new Exception(type+"."+member);
        HintText=(string)value;
    }
    public static string? First,Second,Title;
    public static int Size;
    public static bool RecordSize(int __0,ref GameItem __result){Size=__0;__result=null!;return false;}
    public static Action? Selected,SecondAction;
    public static Func<BattleAction,bool>? TerminalApply;
    public static object? InterceptType(Type type,string method,object[] args){
        if(type.Assembly!=typeof(Battle).Assembly)throw new Exception("Unexpected UI assembly");
        return Intercept(type.FullName!,method,args);
    }
    public static object? Intercept(string type,string method,object[] args){
        var m=typeof(Battle).Assembly.GetType(type,true)!.GetMethod(method,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)!;
        if(m.GetParameters().Length!=args.Length)throw new Exception("bad signature "+method);
        if(method=="Refresh")return null;
        if(method=="Do"&&TerminalApply!=null)return TerminalApply((BattleAction)args[0]);
        if(method=="OpenMenu"){
            Title=(string)args[1];First=(string)args[2];Selected=(Action)args[3];Second=(string)args[4];SecondAction=(Action?)args[5];return null;
        }
        return ModReflect.CallStatic(type,method,args);
    }
    public static bool NoSplit(ref bool __result){__result=false;return false;}
    public static bool BagHeight(ref float __result){__result=500f;return false;}
    public static int FieldKeys;

    public static bool FieldUp(int key){FieldKeys++;return false;}
    public static IEnumerable<CodeInstruction> NoKeys(IEnumerable<CodeInstruction> code){
        foreach(var op in code){
            if(op.operand is MethodInfo m && m.DeclaringType?.FullName=="UnityEngine.Input" &&
                (m.Name=="GetKey"||m.Name=="GetKeyDown"))
                op.operand=typeof(Probe).GetMethod("FieldUp");

            yield return op;
        }
    }
    public static IEnumerable<CodeInstruction> ViewStateOnly(IEnumerable<CodeInstruction> code,MethodBase original){
        var ops=code.ToList();
        int index=ops.FindIndex(x=>x.opcode==System.Reflection.Emit.OpCodes.Stsfld &&
            x.operand is FieldInfo f && f.Name=="_b");
        if(index<1)throw new Exception("battle lifecycle changed");
        if(original.Name=="Open"){
            if(ops[0].operand is not MethodInfo m || m.Name!="Close")throw new Exception("missing close");
            yield return new CodeInstruction(ops[0].opcode,ops[0].operand);
        }
        for(int i=index-1;i<=index;i++)yield return new CodeInstruction(ops[i].opcode,ops[i].operand);
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    public static void DoSetup(string name,Action action)=>action();
    public static IEnumerable<CodeInstruction> NoUnityLog(IEnumerable<CodeInstruction> code) {
        foreach(var inst in code) {
            if(inst.operand is MethodInfo method && method.DeclaringType?.FullName=="NightRun.ProbeLog" && method.Name=="Try")
                inst.operand=typeof(Probe).GetMethod("DoSetup");
            yield return inst;
        }
    }
    public static Func<BattleAction,bool>? Commit;
    public static int Debits;
    public static GameItem? Spent;
    public static bool CountOne(GameItem __2){Spent=__2;Debits++;return false;}
    public static bool ApplyThrow(BattleAction a,string why)=>Commit!(a);
    public static IEnumerable<CodeInstruction> ThrowUI(IEnumerable<CodeInstruction> code){
        foreach(var ins in NoUnityLog(NoRefresh(code))){
            if(ins.operand is MethodInfo m && m.Name=="Do" && m.DeclaringType?.Name=="BattleView")
                ins.operand=typeof(Probe).GetMethod("ApplyThrow");
            yield return ins;
        }
    }
    public static bool Held;
    public static IEnumerable<CodeInstruction> ReadButtons(IEnumerable<CodeInstruction> code){
        foreach(var ins in code){
            if(ins.operand is MethodInfo m && m.Name=="MouseHeld"){
                ins.opcode=System.Reflection.Emit.OpCodes.Ldsfld;
                ins.operand=typeof(Probe).GetField("Held");
            }
            yield return ins;
        }
    }
    public static int SyncCount,HideCount;
    public static bool NightActive(ref bool __result){__result=true;return false;}
    public static bool SyncDock(){SyncCount++;return false;}
    public static bool HideOwned(){HideCount++;return false;}
    public static bool Mute(string __0)=>VaultFlow.Capture && !__0.StartsWith("!!",StringComparison.Ordinal);
}
