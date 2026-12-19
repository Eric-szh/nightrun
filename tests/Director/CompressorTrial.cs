using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MC=MaterialCompactorHelper;

class CompressorTrial {
    const BindingFlags F=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static Assembly plugin=null!;
    static Type Mod(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
    static T Blank<T>()=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    static void Set(object obj,Type owner,string name,object value)=>owner.GetField("<"+name+">k__BackingField",F)!.SetValue(obj,value);
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static GameGridInventory Grid(int width=6,int height=3){
        var g=Blank<GameGridInventory>();
        typeof(GameGridInventory).GetField("items",F)!.SetValue(g,new List<GameItem>());
        Set(g,typeof(GameGridInventory),"inventoryShape",new GridShapeBuilder(width,height).SetDataFill(0).SetDataOutside(1).Build());
        return g;
    }
    static List<GameItem> Items(GameGridInventory g)=>(List<GameItem>)typeof(GameGridInventory).GetField("items",F)!.GetValue(g)!;
    static Dictionary<GameItem,GameGridInventory> pockets=new();
    static HashSet<GameItem> gone=new();
    static bool roll=true;
    static int rolls, lastChance;
    static GameGridInventory collector=null!,floor=null!;
    static GameItem Make(string id,params string[] tags){
        GameItem i=Blank<GameItemElement>();
        TagSystem state=new TagSystem();
        foreach(var name in tags.Append("IS_OWNED_TAG")) state.GetTag(name).Enable();
        foreach(var (name,val) in new (string,object)[]{("state",state),("modifiedState",state),("identifier",id),("unitCount",1),("unitValue",7L),("modifiedShape",new GridShapeBuilder(1,1).SetDataFill(1))})
            Set(i,typeof(GameItem),name,val);
        typeof(GameItem).GetField("itemTypes",F)!.SetValue(i,new List<string>{tags.Contains("MATERIAL_COMPACTOR_TOOL_TAG")?"TOOL":"MATERIAL"});
        return i;
    }
    static GameItem Tool(string id,bool single=false){
        var t=Make(id,"MATERIAL_COMPACTOR_TOOL_TAG");pockets[t]=Grid();
        if(single)t.EnableTag("WIRE_SPOOLER_SINGLE_WIRE_TAG",false);
        Check(ToolboxHelper.IsToolboxCompatible(t),"toolbox "+id);
        return t;
    }
    static void Attach(GameGridInventory g,GameItem i,int x,int size){
        Set(i,typeof(GameItem),"modifiedShape",new GridShapeBuilder(size,size).SetDataFill(1).SetPosition(x,0));
        Check(i.AddParent(g),"attach");Items(g).Add(i);
    }
    static bool Create(string __0,ref GameItem __result){
        __result=packed.Contains(__0)?Make(__0,"COMPACTED_MATERIAL_TAG"):Make(__0);
        return false;
    }
    static bool Pocket(GameItem __0, ref GameGridInventory __result){
        __result=pockets[__0];return false;
    }
    static bool Destroy(GameItem __instance){
        Check(gone.Add(__instance),"double destroy");
        if(__instance.parentInventory is GameGridInventory g)Items(g).Remove(__instance);
        if(__instance.parentInventory is GameSlotInventory slot)
            typeof(GameSlotInventory).GetField("currentItem",F)!.SetValue(slot,null);
        Set(__instance,typeof(GameItem),"parentInventory",null!);return false;
    }
    static bool Roll(int __0,ref bool __result){lastChance=__0;rolls++;__result=roll;return false;}
    static int bagLimit=int.MaxValue;
    static bool Find(GameGridInventory __instance,GameItem __0,ref SlotMarker __result){
        if(blocked.Contains(__instance)||(__instance==bagGrid&&Items(bagGrid).Count>=bagLimit)){__result=null!;return false;}
        var slot=Blank<SlotMarker>();slot.inventory=__instance;slot.item=__0;slot.numTransfer=1;__result=slot;return false;
    }
    static bool Put(SlotMarker __instance,ref int __result){
        if(__instance.inventory is GameSlotInventory dst){
            var item=__instance.item;
            Check(dst.childItem==null,"refuse swap");
            if(item.parentInventory is GameGridInventory srcGrid)Check(Items(srcGrid).Remove(item),"equipment source");
            typeof(GameSlotInventory).GetField("currentItem",F)!.SetValue(dst,item);
            Set(item,typeof(GameItem),"parentInventory",dst);
            __result=1;return false;
        }
        var g=(GameGridInventory)__instance.inventory;
        if(g==floor&&mergeInto!=null){
            var unit=__instance.item;
            Check(unit.identifier==mergeInto.identifier&&unit.unitCount==1,"merge compatible");
            Set(mergeInto,typeof(GameItem),"unitCount",mergeInto.unitCount+1);
            Set(unit,typeof(GameItem),"unitCount",0);__result=1;return false;
        }
        bool inside=pockets.ContainsValue(g);
        Check(inside||ReferenceEquals(g,floor)||ReferenceEquals(g,bagGrid),"unexpected destination");
        if(g==bagGrid&&__instance.item.parentInventory is GameGridInventory src){
            Check(Items(src).Remove(__instance.item),"missing item at source");
            Set(__instance.item,typeof(GameItem),"parentInventory",null!);
        }
        if(inside)Check(Items(g).Count<2 && packed.Contains(__instance.item.identifier),"pocket overflow");
        Attach(g,__instance.item,Items(g).Count*(inside?3:1),inside?3:1);__result=1;return false;
    }
    static bool Drop(GameItem __0){
        Action<GameItem> deny=_=>throw new Exception("unexpected discard");
        int left=(int)Mod("TrialBag").GetMethod("Deposit",F)!.Invoke(null,new object[]{floor,__0,deny})!;
        Check(left==0,"floor balance");return false;
    }
    static bool Skip()=>false;
    // The fallback checks all transforms. Fix only their enumeration order
    // and replace the Unity renderer's final insertion for this offline probe.
    static bool FixedTransforms(ref List<(int,bool)> __result){
        __result=new();
        for(int turn=0;turn<4;turn++){__result.Add((turn,false));__result.Add((turn,true));}
        return false;
    }
    static bool AddPlaced(GameGridInventory __instance,GameItem __0,ref bool __result){
        Check(__0.AddParent(__instance),"cache parent");
        Items(__instance).Add(__0);__result=true;return false;
    }
    static void CachePlacement(){
        var helper=typeof(RuinedMachineHelper);
        var place=helper.GetMethod("TryPlaceShape",F)!;
        var packed=helper.GetMethod("TryPlacePacked",F)!;
        var transform=helper.GetMethod("TransformedShape",F)!;
        // Controlled example, not a reconstruction of any saved room.
        GameItem Loot(int index){
            var item=Make(index==0?"node_medium":index%2==1?"turbo_booster":"common_electronic");
            Set(item,typeof(GameItem),"modifiedShape",new GridShapeBuilder(index==0?1:3,2).SetDataFill(1));
            return item;
        }
        void PutAt(GameGridInventory g,int index,int x,int y,int rotation){
            var item=Loot(index);
            var shape=transform.Invoke(null,new object[]{item,x,y,rotation,false})!;
            Check((bool)place.Invoke(null,new object[]{g,item,shape})!,"cache placement "+index);
        }
        var fragmented=Grid(4,9);
        PutAt(fragmented,0,0,0,0);
        PutAt(fragmented,1,1,1,0);
        PutAt(fragmented,2,0,4,0);
        PutAt(fragmented,3,1,7,0);
        foreach(int index in new[]{4,5})
            Check(!(bool)packed.Invoke(null,new object?[]{fragmented,Loot(index),null})!,"no contiguous shape fits");
        Check(Items(fragmented).Count==4,"fragmented count");
        var compact=Grid(4,9);
        PutAt(compact,0,0,0,0);
        PutAt(compact,1,2,0,1);
        PutAt(compact,2,0,3,1);
        PutAt(compact,3,2,3,1);
        PutAt(compact,4,0,6,1);
        PutAt(compact,5,2,6,1);
        Check(Items(compact).Count==6,"all six fit when arranged");
        Console.WriteLine("PASS native cache 4x9: 16 cells free but no 3x2 or 2x3 placement, same six fit after rearranging");
    }
    static HashSet<GameGridInventory> blocked=new();
    static GameGridInventory bagGrid=null!;
    static int spills;
    static bool Spill(){spills++;return false;}
    static bool BagSlot(GameItem __instance,GameItem __0,ref SlotMarker __result){
        if(__instance.identifier=="stun_gun")return SlotFind(socket,__0,ref __result);
        Check(__instance.identifier is "backpack_medium" or "backpack_large","unexpected pack destination");
        return Find(bagGrid,__0,ref __result);
    }
    static GameItem? mergeInto;
    static void QuietNotice(object bag,string text,bool alarm){}
    static readonly HashSet<PixelWindow> visible=new();
    static bool Visible(PixelWindow window)=>visible.Contains(window);
    static void Bind(object __instance,PixelWindow __0){
        var registered=(List<PixelWindow>)Mod("TrialPair").GetField("windows",F)!.GetValue(__instance)!;
        Check(!registered.Contains(__0),"duplicate raycaster registration");
        registered.Add(__0);
    }
    // Substitute the two rendering calls at their call sites. Unity's
    // InternalCall methods cannot execute inside an offline .NET process.
    static IEnumerable<CodeInstruction> OfflineWindows(IEnumerable<CodeInstruction> code){
        foreach(var ins in code){
            if(ins.operand is MethodInfo m){
                if((m.Name=="Log"||m.Name=="LogWarning")&&m.DeclaringType==typeof(UnityEngine.Debug)){
                    ins.opcode=OpCodes.Pop;ins.operand=null;
                }else if(m.Name=="get_Dragging"&&m.DeclaringType==Mod("StripGrid")){
                    ins.opcode=OpCodes.Ldc_I4_0;ins.operand=null;
                }else if(m.Name=="Notify"&&m.DeclaringType==Mod("TrialBag")){
                    ins.opcode=OpCodes.Call;ins.operand=typeof(CompressorTrial).GetMethod("QuietNotice",F);
                }else if(m.Name=="IsVisible"||m.Name=="EnableWindow"){
                    ins.opcode=OpCodes.Call;
                    ins.operand=typeof(CompressorTrial).GetMethod(m.Name=="IsVisible"?"Visible":"Bind",F);
                }
            }
            yield return ins;
        }
    }
    static void WindowsTest(object kit,string[] ids){
        var pt=Mod("TrialPair");
        var windows=new List<PixelWindow>();
        foreach(string id in ids){
            var tool=id==ids[3]?Make(id):Tool(id);
            var window=Blank<PixelWindow>();windows.Add(window);
            Set(tool,typeof(GameItem),"contentWindow",window);
            kit.GetType().GetMethod("TrackTool",F)!.Invoke(kit,new[]{tool});
        }
        foreach(string mode in new[]{"machine","bag","reopened machine"}){
            var pair=Activator.CreateInstance(pt,true)!;
            pt.GetField("owner",F)!.SetValue(pair,kit);
            var registered=(List<PixelWindow>)pt.GetField("windows",F)!.GetValue(pair)!;
            void Scan()=>pt.GetMethod("SyncCompressors",F)!.Invoke(pair,null);
            visible.Clear();visible.Add(windows[3]);Scan();
            Check(registered.Count==0,"hidden tools or extractor registered");
            for(int i=0;i<3;i++){
                visible.Add(windows[i]);Scan();Scan();
                Check(registered.SequenceEqual(windows.Take(i+1)),"tool input registration "+mode);
            }
            Console.WriteLine("PASS storage input registration x3, visible only, once per window "+mode);
        }
    }
    static void ClickTest(object trash,GameItem cargo){
        var manager=Blank<InputActionManager>();
        var handler=Blank<SelectableElementHandler>();
        var drag=Blank<ItemMouseDragHandler>();
        var multi=Blank<ItemMultiSelectHandler>();
        var original=new List<InputActionHandler>{multi,drag,handler,Blank<ItemQuickTransferHandler>()};
        manager.actionHandlers=original;
        var filter=Mod("StoreItemInput");
        var args=new object?[]{manager,null};
        Check((bool)filter.GetMethod("Prefix",F)!.Invoke(null,args)!,"storage input allowed");
        Check(manager.actionHandlers.Any(x=>ReferenceEquals(x,handler)),"trial input dropped native button handler");
        Check(manager.actionHandlers.Any(x=>ReferenceEquals(x,multi)),"trial input dropped native multi-select handler");
        Check(manager.actionHandlers.Count==3&&ReferenceEquals(manager.actionHandlers[0],multi)&&
            ReferenceEquals(manager.actionHandlers[1],drag)&&ReferenceEquals(manager.actionHandlers[2],handler),
            "keep native multi-select, drag and button order, block unrelated window shortcuts");
        var tt=trash.GetType();
        var window=Blank<PixelWindow>();visible.Add(window);
        tt.GetField("Window",F)!.SetValue(trash,window);
        var button=Blank<MachineryButton>();
        tt.GetField("button",F)!.SetValue(trash,button);
        typeof(MachineryButton).GetField("callback",F)!.SetValue(button,tt.GetMethod("Press",F)!.CreateDelegate(typeof(Action),trash));
        var ht=typeof(SelectableElementHandler);
        var hit=ht.GetField("testHit",F)!;
        void Hover(object? target){
            hit.SetValue(null,target);
            ht.GetMethod("OnEventUpdate",F)!.Invoke(handler,null);
        }
        void Event(string name)=>ht.GetMethod("OnEvent"+name,F)!.Invoke(handler,new object?[]{null});
        void Click(){Hover(button);Event("Press");Event("Release");}
        tt.GetMethod("Reset",F)!.Invoke(trash,null);
        Hover(button);Event("Press");Hover(null);Event("Release");
        Check(button.text=="销毁"&&!gone.Contains(cargo),"release outside cancels click");
        Click();
        Check(button.text=="确认销毁"&&!gone.Contains(cargo),"first click only asks for confirmation");
        Click();
        Check(gone.Contains(cargo)&&button.text=="销毁","native release destroys once");
        filter.GetMethod("Finalizer",F)!.Invoke(null,args);
        Check(ReferenceEquals(manager.actionHandlers,original),"restore original input");
        tt.GetField("button",F)!.SetValue(trash,null);
        Console.WriteLine("PASS storage input native button hover, release outside, press, confirm, restore");
    }
    static void TrashTest(object kit,object practice){
        var kitType=Mod("TrialLoadout");
        var trash=kitType.GetField("Trash",F)!.GetValue(kit)!;
        var tt=trash.GetType();
        var slot=Blank<GameSlotInventory>();
        tt.GetField("Slot",F)!.SetValue(trash,slot);
        tt.GetField("owner",F)!.SetValue(trash,kit);
        var strip=Mod("Practice").GetField("Strip",F)!.GetValue(practice)!;
        var grid=Mod("StripTrial").GetField("Grid",F)!.GetValue(strip)!;
        Mod("StripGrid").GetField("cache",F)!.SetValue(grid,chamber);
        bool Can(GameItem i)=>(bool)tt.GetMethod("Accepts",F)!.Invoke(trash,new object[]{i,grid})!;
        bool Press()=>(bool)tt.GetMethod("Confirm",F)!.Invoke(trash,null)!;
        void Move(GameItem i,GameInventory? to){
            if(i.parentInventory is GameGridInventory from)Items(from).Remove(i);
            else if(i.parentInventory==slot)typeof(GameSlotInventory).GetField("currentItem",F)!.SetValue(slot,null);
            if(to==slot)typeof(GameSlotInventory).GetField("currentItem",F)!.SetValue(slot,i);
            else if(to is GameGridInventory g)Items(g).Add(i);
            Set(i,typeof(GameItem),"parentInventory",to!);
            tt.GetMethod("Reset",F)!.Invoke(trash,null);
        }
        var cargo=Make("turbo_booster");
        Move(cargo,Grid());Check(!Can(cargo),"foreign inventory");
        Move(cargo,floor);Check(Can(cargo),"manual floor cleanup");
        GeneralHelper.SetItemOwned(cargo,false);
        Check(!Can(cargo),"non-owned item");GeneralHelper.SetItemOwned(cargo,true);
        foreach(var denied in new[]{Make("hacked_blank_keycard"),Make("story","IMPORTANT_TAG"),
            ((List<GameItem>)kitType.GetField("issued",F)!.GetValue(kit)!).First()}){
            Move(denied,floor);Check(!Can(denied),"protected "+denied.identifier);Move(denied,null);
        }
        blocked.Add(bagGrid);blocked.Add(floor);
        var other=Make("loose-module");
        Move(other,floor);Move(cargo,chamber);
        Check(Can(cargo),"cache to trash without any free cells");
        Move(cargo,slot);
        Check(!Can(other)&&!Press()&&!gone.Contains(cargo),"pending, no replace");
        Move(cargo,chamber);
        Check(!Press()&&!gone.Contains(cargo)&&Items(chamber).Count==1,"cancel keeps last module");
        Move(cargo,slot);
        Check(!Press()&&!gone.Contains(cargo),"cancel cleared old confirmation");
        tt.GetMethod("Reset",F)!.Invoke(trash,null);
        Check(!Press()&&!gone.Contains(cargo),"reopening clears old confirmation");
        ClickTest(trash,cargo);
        Check(gone.Contains(cargo)&&slot.childItem==null&&!Press(),"destroy exactly once");
        Check(Items(floor).Single()==other&&Items(bagGrid).Count==0&&Items(chamber).Count==0,"full stores unchanged");
        Check(spills==0,"no dispatch to shop");
        Console.WriteLine("PASS trash native refusal, protected gear, full floor+bag, cancel/reopen, confirm once, store isolation");
        blocked.Clear();Items(floor).Clear();
    }
    static void UnpackTest(object practice,string[] ids,Harmony h){
        var kitType=Mod("TrialLoadout");
        var kit=Activator.CreateInstance(kitType,true)!;
        var bag=Mod("Practice").GetField("Bag",F)!.GetValue(practice)!;
        Mod("TrialBag").GetField("Loadout",F)!.SetValue(bag,kit);
        kitType.GetField("Ground",F)!.SetValue(kit,floor);
        var pack=Make("backpack_medium","BACKPACK_TAG");
        kitType.GetField("Pack",F)!.SetValue(kit,pack);
        bagGrid=Grid();
        var patch=plugin.GetType("NightRunRatDirector.TrialUnpack");
        Check(patch!=null,"requires isolated trial unpack patch");
        h.CreateClassProcessor(patch!).Patch();
        var dll=typeof(CompressorTrial);
        h.Patch(typeof(MC).GetMethod("TakeOneOut",F)!,transpiler:new HarmonyMethod(dll.GetMethod("Silent",F)!));
        for(int j=0;j<6;j++){
            var tool=Tool(ids[j%3]);
            var pocket=pockets[tool];
            Set(pocket,typeof(GameInventory),"parent",tool);
            Attach(Grid(),tool,0,1);
            ((List<GameItem>)kitType.GetField("issued",F)!.GetValue(kit)!).Add(tool);
            for(int i=0;i<3;i++)Check(MC.TryAbsorb(tool,Make(raw[j])),"prepare "+raw[j]);
            var block=Items(pocket).Single();
            blocked.Add(pocket);blocked.Add(floor);blocked.Add(bagGrid);
            MC.TakeOneOut(block);
            Check(spills==0,"unpack reached store overflow while trial inventories full");
            Check(MC.GetCount(block)==3&&block.unitValue==21&&Items(floor).Count==0,"full preserves bundle");
            blocked.Remove(floor);
            MC.TakeOneOut(block);
            Check(MC.GetCount(block)==2&&block.unitValue==14&&Items(floor).Single().identifier==raw[j],"unpack to trial floor");
            Items(floor).Clear();
            blocked.Add(floor);blocked.Remove(bagGrid);
            MC.TakeOneOut(block);
            Check(MC.GetCount(block)==1&&block.unitValue==7&&Items(bagGrid).Single().identifier==raw[j],"unpack to trial bag");
            Items(bagGrid).Clear();
            Items(pocket).Remove(block);Set(block,typeof(GameItem),"parentInventory",null!);
            Attach(floor,block,0,3);
            MC.TakeOneOut(block);
            Check(gone.Contains(block)&&Items(floor).Count==0&&Items(bagGrid).Single().unitValue==7,"last unit from loose block");
            Items(bagGrid).Clear();blocked.Clear();
            Console.WriteLine("PASS unpack full/no loss, floor, backpack, loose last unit "+raw[j]);
        }
        var source=Tool(ids[2]);
        var storage=pockets[source];
        Set(storage,typeof(GameInventory),"parent",source);
        ((List<GameItem>)kitType.GetField("issued",F)!.GetValue(kit)!).Add(source);
        Check(MC.TryAbsorb(source,Make(raw[2])),"prepare merge");
        var last=Items(storage).Single();
        mergeInto=Make(raw[2]);Attach(floor,mergeInto,0,1);
        MC.TakeOneOut(last);
        Check(mergeInto.unitCount==2&&gone.Contains(last)&&Items(floor).Count==1,"merge consumed exactly one");
        mergeInto=null;Items(floor).Clear();
        var prefix=patch!.GetMethod("Prefix",F)!;
        Check((bool)prefix.Invoke(null,new[]{Make(packed[1],"COMPACTED_MATERIAL_TAG")})!,"unrelated source untouched");
        Mod("Practice").GetField("Current",F)!.SetValue(null,null);
        Check((bool)prefix.Invoke(null,new[]{last})!,"normal game untouched");
        Mod("Practice").GetField("Current",F)!.SetValue(null,practice);
        Console.WriteLine("PASS merge into stack consumes one, nontrial falls through");
        TrashTest(kit,practice);
        WindowsTest(kit,ids);
    }
    static bool BagAllows(GameItem __instance,ref bool __result){
        __result=__instance.identifier=="backpack_medium";return false;
    }
    static string receipt="";
    static void RecordTransfer(object __instance){
        object Read(object row,string name)=>row.GetType().GetField(name,F)!.GetValue(row)!;
        var rows=((System.Collections.IEnumerable)Read(__instance,"rows")).Cast<object>().ToList();
        int Total(string key)=>rows.Sum(r=>(int)Read(r,key));
        int asked=Total("Requested"),moved=Total("Moved");
        receipt=((bool)Read(__instance,"group")?"框选":"单拖")+$" 选中={rows.Count} 总数量={asked} 转移数量={moved} 背包实收={Total("ToPack")} 未转移={asked-moved} "+
            string.Join(",",rows.Select(r=>Read(r,"Id")+" "+Read(r,"From")+"→"+string.Join("+",(List<string>)Read(r,"Places"))));
    }
    static void GroupTest(object practice){
        var bag=Mod("Practice").GetField("Bag",F)!.GetValue(practice)!;
        var kit=Mod("TrialBag").GetField("Loadout",F)!.GetValue(bag)!;
        var pack=(GameItem)kit.GetType().GetField("Pack",F)!.GetValue(kit)!;
        var back=Blank<GameSlotInventory>();
        typeof(GameSlotInventory).GetField("currentItem",F)!.SetValue(back,pack);
        Set(pack,typeof(GameItem),"parentInventory",back);
        Set(bagGrid,typeof(GameInventory),"parent",pack);
        kit.GetType().GetField("Back",F)!.SetValue(kit,back);
        kit.GetType().GetMethod("BindGroupDrop",F)!.Invoke(kit,null);
        var ht=typeof(ItemMultiSelectHandler);
        var handler=Blank<ItemMultiSelectHandler>();
        foreach(var field in ht.GetFields(F).Where(f=>!f.IsStatic&&f.FieldType.IsGenericType))
            field.SetValue(handler,Activator.CreateInstance(field.FieldType));
        var state=ht.GetField("state",F)!;
        var selected=(List<GameItemElement>)ht.GetField("selectedItems",F)!.GetValue(handler)!;
        var key=UnityEngine.KeyCode.Mouse0;
        ht.GetField("key",F)!.SetValue(handler,key);
        void Release()=>ht.GetMethod("OnEventRelease",F)!.Invoke(handler,new object[]{new HashSet<UnityEngine.KeyCode>{key}});
        void Select(IEnumerable<GameItem> items){
            Check(!handler.HasSelection&&selected.Count==0,"stale selection");
            // The offline fixture supplies the rectangle hits and skips the visual drag ghosts.
            selected.AddRange(items.Cast<GameItemElement>());
            state.SetValue(handler,Enum.Parse(state.FieldType,"Banding"));
            Release();
            Check(handler.HasSelection&&!handler.IsGroupDragging&&state.GetValue(handler)!.ToString()=="Selected","band release");
            state.SetValue(handler,Enum.Parse(state.FieldType,"GroupDragging"));
            Check(handler.IsGroupDraggingItem(selected[0]),"native group not active");
        }
        void DropGroup(){
            Release();
            Check(!handler.HasSelection&&selected.Count==0,"drop must clear selection");
        }
        var saved=ItemMultiSelectHandler.current;
        try{
            ItemMultiSelectHandler.current=handler;
            foreach(var src in new[]{floor,chamber})
            foreach(var target in new[]{"icon","slot","open"}){
                ht.GetField("testItem",F)!.SetValue(null,target=="icon"?pack:null);
                ht.GetField("testInventory",F)!.SetValue(null,target=="slot"?back:target=="open"?bagGrid:null);
                var loot=Enumerable.Range(0,3).Select(x=>Make("group-"+x)).ToArray();
                Check(Items(src).Count==0&&Items(bagGrid).Count==0,"fixture not empty");
                for(int i=0;i<loot.Length;i++)Attach(src,loot[i],i,1);
                Check(back.TryFindOneValidInventorySlot(loot[0])==null,"single drag must not use group route");
                Select(loot);
                Check(handler.Cancel()&&!handler.HasSelection&&Items(src).SequenceEqual(loot),"cancel changed source");
                foreach(var count in new[]{0,1,3}){
                    bagLimit=count;
                    int before=Items(src).Count;
                    receipt="";
                    Select(Items(src));
                    DropGroup();
                    int got=count+before-3;
                    string origin=src==floor?"地面":"第三层";
                    Check(receipt.Contains($"框选 选中={before} 总数量={before} 转移数量={got} 背包实收={got} 未转移={3-count}")&&
                          receipt.Contains(origin+"→")&&receipt.Contains("group-2"),"transfer receipt "+receipt);
                    Check(Items(bagGrid).SequenceEqual(loot.Take(count))&&Items(src).SequenceEqual(loot.Skip(count)),
                        "partial transfer "+target+" limit="+count);
                    Check(Items(src).All(i=>i.parentInventory==src)&&Items(bagGrid).All(i=>i.parentInventory==bagGrid)&&
                        back.childItem==pack&&spills==0,"source, equipment or spill changed");
                }
                Items(bagGrid).Clear();
                Console.WriteLine($"PASS native group {(src==floor?"floor":"cache")} to {target} cancel, full, 1/3, retry 3/3");
            }
            var foreign=Make("other");Attach(Grid(),foreign,0,1);
            Select(new[]{foreign});
            Check(back.TryFindOneValidInventorySlot(foreign)==null&&handler.Cancel(),"foreign group routed");
            var owned=Make("owned");Attach(floor,owned,0,1);
            Select(new[]{owned,pack});
            Check(back.TryFindOneValidInventorySlot(owned)==null&&handler.Cancel(),"pack cannot receive own selection");
            var observe=Mod("InventoryTransfer");
            var start=observe.GetMethod("Begin",F)!;
            var pending=Mod("HiveStrip").GetField("Playback",F)!;
            pending.SetValue(null,1);
            try{Check(start.Invoke(null,new object?[]{null,owned,1})==null,"replay must not observe inventory");}
            finally{pending.SetValue(null,0);}
            Set(owned,typeof(GameItem),"unitCount",5);
            var stack=Make("owned");Attach(bagGrid,stack,0,1);
            var op=start.Invoke(null,new object?[]{null,owned,4});
            var part=Blank<SlotMarker>();part.item=owned;part.targetItem=stack;
            Set(owned,typeof(GameItem),"unitCount",3);
            Set(stack,typeof(GameItem),"unitCount",3);
            observe.GetMethod("Accepted",F)!.Invoke(null,new object[]{part,2});
            observe.GetMethod("Finish",F)!.Invoke(op,new object?[]{null});
            Check(receipt.Contains("单拖 选中=1 总数量=4 转移数量=2 背包实收=2 未转移=2")&&
                receipt.Contains("地面→背包×2")&&observe.GetField("active",F)!.GetValue(null)==null,"stack receipt "+receipt);
            Console.WriteLine("PASS Phase5 native group receipts x18, simulated partial stack receipt, replay isolation");
        }finally{ItemMultiSelectHandler.current=saved;bagLimit=int.MaxValue;}
    }
    static GameSlotInventory socket=null!;
    static bool SlotFind(GameSlotInventory __instance,GameItem __0,ref SlotMarker __result){
        Check(__instance.childItem==null,"never route a new item into a used slot");
        var s=Blank<SlotMarker>();s.inventory=__instance;s.item=__0;s.numTransfer=1;__result=s;
        return false;
    }
    static IEnumerable<CodeInstruction> Stub(IEnumerable<CodeInstruction> _,MethodBase original){
        var ret=((MethodInfo)original).ReturnType;
        if(ret!=typeof(void))yield return new CodeInstruction(ret==typeof(bool)?OpCodes.Ldc_I4_0:OpCodes.Ldnull);
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static IEnumerable<CodeInstruction> Silent(IEnumerable<CodeInstruction> code){
        int pending=0;
        foreach(var ins in code){
            if(ins.operand is MethodInfo m&&m.DeclaringType?.Name=="EmporiumAudioPlayer"&&m.Name=="get_Instance")pending=3;
            if(pending>0){pending--;ins.opcode=OpCodes.Nop;ins.operand=null;}
            yield return ins;
        }
    }
    static readonly string[] raw={"nuts_metal","wire","scrap_metal","common_electronic","printer_plastic","junk"};
    static readonly string[] packed={"screw_box","wire_spool","compacted_scrap_metal","common_electronic_tray","filament_spool","compacted_junk"};
    static readonly string[] parts={"RUINED_SCREW_TAG","RUINED_WIRE_TAG","RUINED_STRUCTURAL_PANEL_TAG"};
    static int Count(GameItem t,string id)=>Items(pockets[t]).Where(i=>i.identifier==id).Sum(i=>MC.GetCount(i));
    static GameGridInventory panel=null!;
    static GameItem Part(int k,int x=0){var part=Make("fixture"+k,parts[k],"RUINED_COMPONENT_TAG");Attach(panel,part,x,1);return part;}
    static GameGridInventory chamber=null!;
    static bool Locate(GameItem __0,string __1,ref GameGridInventory __result){
        __result=__1=="rm_cache_grid"?chamber:panel;return false;
    }
    static bool Fill(GameGridInventory __0){
        Check(ReferenceEquals(chamber,__0)&&Items(chamber).Count==0,"one cache roll");
        Attach(chamber,Make("fixture-cache-reward"),0,1);return false;
    }
    static bool Take(GameGridInventory __instance,GameItem __0,ref bool __result){
        Check(ReferenceEquals(chamber,__instance) && Items(chamber).Remove(__0),"expel cache fixture");
        Set(__0,typeof(GameItem),"parentInventory",null!);__result=true;return false;
    }
    static void CardTest(object practice,object grid,string[] ids){
        var kitType=Mod("TrialLoadout");
        var kit=Activator.CreateInstance(kitType,true)!;
        var bag=Mod("Practice").GetField("Bag",F)!.GetValue(practice)!;
        var bt=Mod("TrialBag");
        var gt=Mod("StripGrid");
        bt.GetField("Loadout",F)!.SetValue(bag,kit);
        kitType.GetField("Ground",F)!.SetValue(kit,floor);
        string id=(string)kitType.GetField("AccessId",F)!.GetValue(null)!;
        Check(id=="hacked_blank_keycard","native card id");
        var card=Make(id,"HACKED_KEYCARD_TAG");
        kitType.GetMethod("ChargeAccess",F)!.Invoke(null,new object[]{card});
        kitType.GetField("Access",F)!.SetValue(kit,card);
        string cmd="LOCK_ID_COMMAND";
        int Remaining()=>HackedKeycardHelper.GetCharges(card,cmd);
        Check(Remaining()==20,"command charge count");
        string? Track()=>(string?)gt.GetMethod("TrackReader",F)!.Invoke(grid,new[]{bag});
        string? Hint()=>(string?)gt.GetProperty("AccessHint",F)!.GetValue(grid);
        var hk=typeof(HackedKeycardHelper);
        bool May(GameItem r)=>(bool)hk.GetMethod("MayUseOn",F)!.Invoke(null,new[]{card,r})!;
        var codes=new[]{"LOCK_ID_MED","LOCK_ID_ENG","LOCK_ID_SER","LOCK_ID_SEC",cmd};
        var actual=(((string,int)[])typeof(RuinedMachineHelper).GetField("CACHE_LOCKS",F)!.GetValue(null)!).Select(x=>x.Item1);
        Check(codes.OrderBy(x=>x).SequenceEqual(actual.OrderBy(x=>x)),"native cache lock coverage");
        int n=0;
        foreach(bool multiple in new[]{false,true})foreach(string code in codes){
            var mach=Make("fixture-machine","RUINED_MACHINE_V2_TAG","RUINED_MACHINE_POPULATED_TAG");
            Attach(collector,mach,0,1);
            chamber=Grid();panel=Grid();panel.identifier="rm_internal_grid";
            Set(panel,typeof(GameInventory),"parent",mach);
            Set(chamber,typeof(GameInventory),"parent",mach);
            grid=Activator.CreateInstance(gt,true)!;
            var current=Mod("Practice").GetField("Strip",F)!.GetValue(practice)!;
            Mod("StripTrial").GetField("Grid",F)!.SetValue(current,grid);
            gt.GetField("machine",F)!.SetValue(grid,mach);
            gt.GetField("inner",F)!.SetValue(grid,panel);
            gt.GetField("outer",F)!.SetValue(grid,Grid());
            gt.GetField("cache",F)!.SetValue(grid,chamber);
            gt.GetField("catcher",F)!.SetValue(grid,collector);
            var reader=Make("rm_card_swiper");
            RuinedMachineHelper.InitCardSwiper(reader,code);
            GeneralHelper.SetItemOwned(reader,false);
            Attach(panel,reader,0,1);
            var cover=Make("rm_access_panel_small","RUINED_COMPONENT_TAG","RUINED_ACCESS_PANEL_TAG");
            Attach(panel,cover,1,1);
            var press=Tool(ids[2]);
            Check(Track()==null&&!May(reader),"no early access");
            mach.EnableTag("RUINED_MACHINE_REVEALED_TAG",false);
            bt.GetField("Exploring",F)!.SetValue(bag,true);
            Check(Track()==null&&!May(reader),"no grant in live exploration");
            bt.GetField("Exploring",F)!.SetValue(bag,false);
            Check(Track()!.Contains(code)&&May(reader)&&Hint()!.Contains("门禁卡"),"reader targeting "+code);
            Check(RuinedMachineHelper.IsLockedSwiper(reader)&&!MC.CanToolTarget(press,cover),"locked cover "+code);
            Check(!(bool)gt.GetProperty("AllRemoved",F)!.GetValue(grid)!,"no early completion");
            Check(HackedKeycardHelper.PickCharge(card,reader)==cmd,"permission "+code);
            HackedKeycardHelper.UseOnLock(card,reader);
            Check(!RuinedMachineHelper.IsLockedSwiper(reader)&&mach.IsTag("RUINED_MACHINE_TAMPERED_TAG"),"unlock callback "+code);
            HackedKeycardHelper.UseOnLock(card,reader);
            Check(Remaining()==20-++n&&Track()!.Contains("已解锁")&&Track()==null,"one charge "+code);
            Check(!mach.IsTag("RUINED_CACHE_REVEALED_TAG")&&MC.CanToolTarget(press,cover),"manual pry "+code);
            Check(!(bool)gt.GetProperty("AllRemoved",F)!.GetValue(grid)!,"swipe alone must not kill "+code);
            MC.OnToolTarget(press,cover);
            Check(mach.IsTag("RUINED_CACHE_REVEALED_TAG")&&Track()!.Contains("第三层")&&Hint()==null,"native cache "+code);
            var loot=Items(chamber).Single();
            bool Clear()=>(bool)gt.GetProperty("AllRemoved",F)!.GetValue(grid)!;
            void Collect()=>gt.GetMethod("Collect",F)!.Invoke(grid,new object[]{bag});
            bool Changed()=>(bool)gt.GetMethod("UpdateProgress",F)!.Invoke(grid,null)!;
            if(multiple){
                var extra=Make("second-reward");
                Attach(chamber,extra,1,1);
                Check(!Clear()&&Changed()&&!Changed(),"two rewards block, log once");
                Collect();
                Check(Items(chamber).Count==2&&Items(floor).Count==0,"no automatic transfer");
                bt.GetMethod("From",F)!.Invoke(bag,new object[]{chamber,extra});
                Check(ReferenceEquals(Items(floor).Single(),extra),"partial pickup");
                Items(floor).Clear();
            }
            Check(!Clear()&&Changed()&&!Changed(),"last reward blocks, log once "+code);
            Collect();Collect();
            Check(ReferenceEquals(Items(chamber).Single(),loot)&&Items(floor).Count==0&&!Clear(),"no auto pickup");
            bt.GetMethod("From",F)!.Invoke(bag,new object[]{chamber,loot});
            Check(Items(chamber).Count==0&&ReferenceEquals(Items(floor).Single(),loot),"manual pickup");
            Check(!RuinedMachineHelper.HasUnopenedSection(mach)&&RuinedMachineHelper.IsRemoved(cover),"nothing sealed");
            int Rank(GameItem i)=>(int)typeof(RuinedMachineHelper).GetMethod("GetAutoPartRank",F)!.Invoke(null,new[]{i})!;
            Check(Items(panel).All(i=>Rank(i)<0),"native considers panel clear");
            bool clear=(bool)gt.GetProperty("AllRemoved",F)!.GetValue(grid)!;
            Console.WriteLine($"Card manual {code} cache=0 readerRank={Rank(reader)} coverRemoved=true allRemoved={clear}");
            Check(clear,"empty cache and unlocked reader must allow completion");
            Check(Changed()&&!Changed(),"empty cache logged once");
            Collect();
            Check(Items(floor).Count==1,"manual reward not duplicated");
            Items(floor).Clear();Items(collector).Clear();
            Console.WriteLine($"PASS Card {code} unlock, cover, cache={(multiple?2:1)} blocked until empty, no automatic transfer; remaining={Remaining()}");
        }
        var small=Activator.CreateInstance(gt,true)!;
        gt.GetField("machine",F)!.SetValue(small,Make("no-cache","RUINED_MACHINE_POPULATED_TAG","RUINED_MACHINE_REVEALED_TAG"));
        foreach(string field in new[]{"outer","inner","cache"})gt.GetField(field,F)!.SetValue(small,Grid());
        Check((bool)gt.GetProperty("AllRemoved",F)!.GetValue(small)!,"no third layer required");
        Console.WriteLine("PASS no cache section: empty small machine completes");
        var last=Make("rm_card_swiper");
        RuinedMachineHelper.InitCardSwiper(last,cmd);
        HackedKeycardHelper.AddCharges(card,cmd,-Remaining());
        HackedKeycardHelper.UseOnLock(card,last);
        Check(Remaining()==0&&RuinedMachineHelper.IsLockedSwiper(last),"empty card refused");
        Console.WriteLine("PASS Card empty refused, no early access, live reader unchanged");
    }
    static void Main(string[] args){
        AssemblyLoadContext.Default.Resolving+=(ctx,n)=>{var path=Path.Combine(args[1],n.Name+".dll");return File.Exists(path)?ctx.LoadFromAssemblyPath(path):null;};
        Run(args[0]);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run(string path){
        plugin=AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        var ids=(string[])Mod("TrialLoadout").GetField("Tools",F)!.GetValue(null)!;
        Check(ids.SequenceEqual(new[]{"parts_organizer","wire_spooler","scrap_compactor","module_extractor_advanced"}),"loadout");
        var h=new Harmony("local.nrd.test.compression");
        void Hook(Type t,string name,string handler,params Type[] sig){
            var m=t.GetMethod(name,F,null,sig,null)??throw new Exception(t+"."+name);
            h.Patch(m,transpiler:new HarmonyMethod(typeof(CompressorTrial).GetMethod("Stub",F)!),prefix:new HarmonyMethod(typeof(CompressorTrial).GetMethod(handler,F)!));
        }
        Hook(typeof(GameItemElement),"Validate","Skip");
        Hook(typeof(GameItem),"ValidateShapeState","Skip");
        Hook(typeof(GameItemElement),"Destroy","Destroy");
        Hook(typeof(DirectoryMaster),"Item","Create",typeof(string),typeof(bool));
        Hook(typeof(MC),"GetGrid","Pocket",typeof(GameItem));
        Hook(typeof(GameGridInventory),"TryFindOneValidInventorySlot","Find",typeof(GameItem));
        Hook(typeof(SlotMarker),"TryAcceptOnce","Put",typeof(int));
        Hook(typeof(RuinedMachineHelper),"RevealInternal","Skip",typeof(GameItem));
        Hook(typeof(RNG),"Roll","Roll",typeof(int));
        Hook(Mod("TrialBag"),"Drop","Drop",typeof(GameItem));
        h.CreateClassProcessor(plugin.GetType("NightRun.ReturnStoreAddPatch",true)!).Patch();
        foreach(var m in new[]{"OnScrewdriverUsed","OnWireCutterUsed","OnWireSpoolerUsed","OnWelderUsed","PryAccessPanel","OnToolTarget"})
            h.Patch((m=="OnToolTarget"?typeof(MC):typeof(RuinedMachineHelper)).GetMethod(m,F)!,transpiler:new HarmonyMethod(typeof(CompressorTrial).GetMethod("Silent",F)!));
        collector=Grid();floor=Grid();panel=Grid();
        var mach=Make("fixture-machine","RUINED_MACHINE_V2_TAG");
        Attach(collector,mach,0,1);Set(panel,typeof(GameInventory),"parent",mach);
        var practice=RuntimeHelpers.GetUninitializedObject(Mod("Practice"));
        var strip=Activator.CreateInstance(Mod("StripTrial"),true)!;
        var grid=Activator.CreateInstance(Mod("StripGrid"),true)!;
        Mod("Practice").GetField("Current",F)!.SetValue(null,practice);
        Mod("Practice").GetField("Strip",F)!.SetValue(practice,strip);
        Mod("Practice").GetField("Bag",F)!.SetValue(practice,Activator.CreateInstance(Mod("TrialBag"),true));
        Mod("StripTrial").GetField("Grid",F)!.SetValue(strip,grid);
        Mod("StripGrid").GetField("catcher",F)!.SetValue(grid,collector);
        Console.WriteLine("MODE desktop trial");
        Test(ids);
        Mod("Practice").GetField("Current",F)!.SetValue(null,null);
        var live=Activator.CreateInstance(Mod("Practice"),F,null,new object?[]{null,strip},null)!;
        Mod("HiveStrip").GetField("Live",F)!.SetValue(null,live);
        Check((bool)Mod("Practice").GetField("Exploring",F)!.GetValue(live)!,"exploration mode");
        var bag=Mod("Practice").GetField("Bag",F)!.GetValue(live)!;
        Check(Mod("TrialBag").GetField("Loadout",F)!.GetValue(bag)==null,"free tool leak");
        Items(panel).Clear();Items(floor).Clear();pockets.Clear();gone.Clear();roll=true;
        Console.WriteLine("MODE live exploration, simulated carried tools");
        Test(ids);
        Mod("HiveStrip").GetField("Live",F)!.SetValue(null,null);
        Mod("Practice").GetField("Current",F)!.SetValue(null,practice);
        Hook(typeof(GameGridInventory),"Expel","Take",typeof(GameItem));
        Hook(typeof(RuinedMachineHelper),"ApplyCardSwiperSprite","Skip",typeof(GameItem));
        Hook(typeof(RuinedMachineHelper),"ApplyCacheVisibility","Skip",typeof(GameItem));
        Hook(typeof(RuinedMachineHelper),"FindGrid","Locate",typeof(GameItem),typeof(string));
        Hook(typeof(RuinedMachineHelper),"PopulateCache","Fill",typeof(GameGridInventory),typeof(int),typeof(int));
        h.Patch(typeof(HackedKeycardHelper).GetMethod("UseOnLock",F)!,transpiler:new HarmonyMethod(typeof(CompressorTrial).GetMethod("Silent",F)!));
        Items(floor).Clear();Items(collector).Clear();
        CardTest(practice,grid,ids);
        Hook(typeof(GraphUtils),"EmporiumTryAdd","Spill",typeof(GraphNodeStorage),typeof(GameItem));
        Hook(typeof(GameItem),"TryFindOneValidInventorySlot","BagSlot",typeof(GameItem));
        Hook(Mod("TrialUnpack"),"Report","Skip",Mod("TrialBag"),typeof(string),typeof(int),typeof(string));
        h.Patch(Mod("TrialTrash").GetMethod("Press",F)!,transpiler:new HarmonyMethod(typeof(CompressorTrial).GetMethod("OfflineWindows",F)!));
        h.Patch(Mod("TrialPair").GetMethod("SyncCompressors",F)!,transpiler:new HarmonyMethod(typeof(CompressorTrial).GetMethod("OfflineWindows",F)!));
        UnpackTest(practice,ids,h);
        Hook(typeof(RuinedMachineHelper),"GetPlacementTransforms","FixedTransforms",typeof(GameItem));
        Hook(typeof(GameGridInventory),"UncheckedAccept","AddPlaced",typeof(GameItem));
        CachePlacement();
        Hook(typeof(GameItem),"MayHaveValidInventorySlot","BagAllows",typeof(GameItem));
        h.Patch(Mod("InventoryTransfer").GetMethod("Finish",F)!,postfix:new HarmonyMethod(typeof(CompressorTrial).GetMethod("RecordTransfer",F)!));
        h.CreateClassProcessor(Mod("TransferAccepted")).Patch();
        h.CreateClassProcessor(Mod("GroupTransfer")).Patch();
        GroupTest(practice);
        Mod("Practice").GetField("Current",F)!.SetValue(null,null);
        Check(plugin.GetType("NightRunRatDirector.ExpeditionKit")==null &&
            plugin.GetType("NightRunRatDirector.ExpeditionEntry")==null,"no equipment grant on live runs");
        Console.WriteLine("PASS no live kit grant or equipment entry");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Test(string[] ids){
        for(int k=0;k<3;k++){
            var tool=Tool(ids[k]);
            var p=Part(k);
            for(int j=0;j<3;j++)Check(MC.CanToolTarget(Tool(ids[j]),p)==(j==k),"target "+j+"/"+k);
            roll=true; rolls=0;
            MC.OnToolTarget(tool,p);
            Check(k==0?RuinedMachineHelper.IsRemoved(p):gone.Contains(p),"not removed "+k);
            Console.WriteLine($"diagnostic roll={rolls} floor={Items(floor).Count} items={string.Join(",",Items(pockets[tool]).Select(q=>q.identifier))} cnt={Count(tool,packed[k])}");
            Check(Count(tool,packed[k])==1&&Items(floor).Count==0,"not compressed "+ids[k]);
            Check(k==2?rolls==0:rolls==1&&lastChance==(k==0?25:35),"drop odds");
            Console.WriteLine($"PASS {ids[k]} removed and packed {packed[k]}, rolls={rolls}");
            Items(panel).Clear();
            if(k!=2){
                roll=false;var no=Part(k);MC.OnToolTarget(tool,no);
                Check(Count(tool,packed[k])==1&&Items(floor).Count==0&&(k==0?RuinedMachineHelper.IsRemoved(no):gone.Contains(no)),"no yield");
                Items(panel).Clear();roll=true;
            }
            for(int n=2;n<=41;n++){
                var x=Part(k); MC.OnToolTarget(tool,x); Items(panel).Clear();
                Check(Count(tool,packed[k])==Math.Min(40,n)&&Items(floor).Count==Math.Max(n-40,0),"balance "+k+"/"+n);
                Check(Items(pockets[tool]).Sum(i=>i.unitValue)==Math.Min(40,n)*7,"value");
            }
            Check(Items(floor).Single().identifier==raw[k],"wrong overflow");Items(floor).Clear();
            Console.WriteLine("PASS 1..40, value and #41 to TrialBag "+ids[k]);
        }
        for(int j=0;j<6;j++){
            var tool=Tool(ids[j%3]);
            var item=Make(raw[j]);Check(MC.CanToolTarget(tool,item),"loose "+j);
            MC.OnToolTarget(tool,item);Check(gone.Contains(item)&&Count(tool,packed[j])==1,"manual "+j);
            Check(!MC.TryAbsorb(Tool(ids[(j+1)%3]),Make(raw[j])),"wrong tool");
            Console.WriteLine($"PASS loose {raw[j]} -> {packed[j]}");
        }
        foreach(bool single in new[]{false,true}){
            Items(panel).Clear();var spool=Tool(ids[1],single);
            var first=Part(1,0);Part(1,1);Part(1,2);Part(1,5);
            MC.OnToolTarget(spool,first);
            Check(Count(spool,packed[1])==(single?1:3)&&Items(panel).Count==(single?3:1),"wire mode "+single);
            Console.WriteLine("PASS connected wires single="+single);
        }
        Items(panel).Clear();
        var cover=Make("fixture-cover","RUINED_COMPONENT_TAG","RUINED_ACCESS_PANEL_TAG");
        Attach(panel,cover,0,1);
        var press=Tool(ids[2]);
        Check(MC.CanToolTarget(press,cover),"free cover");
        MC.OnToolTarget(press,cover);
        Check(RuinedMachineHelper.IsRemoved(cover)&&Count(press,packed[2])==1,"cover yield");
        Console.WriteLine("PASS unlocked access panel removal and compression");
        for(int k=0;k<3;k++){
            var tool=Tool(ids[k]);
            for(int i=0;i<20;i++)foreach(int j in new[]{k,k+3}){
                var loose=Make(raw[j]);Check(MC.CanToolTarget(tool,loose),"mixed admission");
                MC.OnToolTarget(tool,loose);
                Check(gone.Contains(loose)&&Count(tool,packed[j])==i+1,"mixed");
            }
            Check(Items(pockets[tool]).Count==2,"two blocks");
            var surplus=Make(raw[k]);Check(!MC.CanToolTarget(tool,surplus),"no more room");
            MC.OnToolTarget(tool,surplus);Check(!gone.Contains(surplus),"reject without loss");
            Console.WriteLine("PASS mixed 20+20, manual refusal without loss "+ids[k]);
        }
        Console.WriteLine("PASS compression suite");
    }
}
