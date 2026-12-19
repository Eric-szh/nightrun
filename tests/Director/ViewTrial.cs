using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

AssemblyLoadContext.Default.Resolving += (_, n) => {
    var p=Path.Combine(args[1], n.Name+".dll");
    return File.Exists(p)?AssemblyLoadContext.Default.LoadFromAssemblyPath(p):null;
};
Check.Run(args[0],args[2]);

static class Check {
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static Type Native(string name)=>typeof(Battle).Assembly.GetType("NightRun."+name,true)!;
    static int builds,lights,marks,flushes;
    static int[] keys=new int[KeyCards.Slots], fabric=Array.Empty<int>();
    static int[] grenades=new int[4];
    static bool held,open=true,cutter,wire,spool,crowbar,laser;
    static bool Cutter()=>cutter;
    static bool Mouse(int _) => held;
    static bool Laser()=>laser;
    static bool Tool(string id) => id=="wire" ? wire : id=="wire_spool" ? spool : id=="crowbar" && crowbar;
    static int Casings()=>0;
    static int[] Grenades()=>grenades.ToArray();
    static int[] Keys()=>keys.ToArray();
    static int[] Fabrics()=>fabric.ToArray();
    static void Mark(string why){Need(why=="工具","native record marker");marks++;}
    static void Flush()=>flushes++;
    static void Full()=>builds++;
    static void Paint(bool scene){Need(!scene,"expected lightweight refresh");lights++;}
    static void Need(bool value,string message){if(!value)throw new Exception(message);}
    // Substitute external state providers and count rendered work, leaving the
    // installed WatchRoomTools branches and key/fabric assignments in place.
    static IEnumerable<CodeInstruction> Inputs(IEnumerable<CodeInstruction> instructions){
        foreach(var op in instructions){
            if(op.operand is MethodInfo m){
                var sub=(m.DeclaringType?.Name,m.Name) switch{
                    ("Input","GetMouseButton")=>nameof(Mouse),
                    ("GameBridge","CountCasings")=>nameof(Casings),
                    ("RunSession","HasCarried")=>nameof(Tool),
                    ("RunSession","HasCutter")=>nameof(Cutter),
                    ("GameBridge","HasLaserPen")=>nameof(Laser),
                    ("GameBridge","CountKeyCards")=>nameof(Keys),
                    ("GameBridge","CountGrenades25By")=>nameof(Grenades),
                    ("GameBridge","FabricPcts")=>nameof(Fabrics),
                    ("RunSession","RecMark")=>nameof(Mark),
                    ("RunSession","RecFlush")=>nameof(Flush),
                    _=>null};
                if(sub!=null)op.operand=typeof(Check).GetMethod(sub,S);
            }
            yield return op;
        }
    }
    static IEnumerable<CodeInstruction> Count(IEnumerable<CodeInstruction> instructions,MethodBase __originalMethod){
        bool redraw=__originalMethod.Name=="Refresh";
        if(redraw)yield return new CodeInstruction(OpCodes.Ldarg_0);
        yield return CodeInstruction.Call(typeof(Check),redraw?nameof(Paint):nameof(Full));
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static bool Mute()=>false;
    static bool IsOpen(ref bool __result){__result=open;return false;}
    internal static void Run(string file,string record){
        var mod=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(file));
        HiveTestVersion.Configure(mod);
        var mods=(List<LoadedMod>)typeof(ModLoader).GetField("mods",S)!.GetValue(null)!;
        mods.Add(new LoadedMod{Assembly=typeof(Battle).Assembly,IsEnabled=true,Manifest=new ModManifest{ID="nightrun",ModVersion=HiveTestVersion.Current}});

        var rs=Native("RunSession");var v=Native("BattleView");
        var h=new Harmony("test.view");
        // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) h.CreateClassProcessor(patchType).Patch();
        HarmonyMethod Handler(string n)=>new HarmonyMethod(typeof(Check).GetMethod(n,S)!);
        h.Patch(Native("ProbeLog").GetMethod("Line",S)!,prefix:Handler(nameof(Mute)));
        h.Patch(v.GetMethod("get_IsOpen",S)!,prefix:Handler(nameof(IsOpen)));
        foreach(string n in new[]{"Reopen","Refresh"})h.Patch(v.GetMethod(n,S)!,transpiler:Handler(nameof(Count)));
        // 0.3.5.2 moved both inventory queries into HasWire. Keep the native
        // short circuit and replace only its calls into the store inventory.
        var hasWire=rs.GetMethod("HasWire",S);
        if(HiveTestVersion.Current is not ("0.3.5" or "0.3.5.1"))Need(hasWire!=null,"wire spool binding");
        if(hasWire!=null)h.Patch(hasWire,transpiler:Handler(nameof(Inputs)));
        var watch=rs.GetMethod("WatchRoomTools",S)!;
        h.Patch(watch,transpiler:Handler(nameof(Inputs)));
        var tick=watch.CreateDelegate<Action>();
        void Set(string n,object? x)=>rs.GetField(n,S)!.SetValue(null,x);
        var view=v.GetField("_b",S)!;
        var hive=mod.GetType("NightRunRatDirector.HiveCommand")!.GetMethod("InDistrict",S)!;
        int count=0,doors=0,expectedFull=0,rooms=0;
        void Room(RoomSetup setup,ulong seed,JArray steps){
            rooms++;
            var battle=new Battle(setup,new RulesConfig(),seed);
            Need((bool)hive.Invoke(null,new object[]{battle})!,"unregistered district");
            var kit=setup.Loadout;
            keys=kit.Keys.ToArray();fabric=kit.FabricPcts?.ToArray()??Array.Empty<int>();
            grenades=kit.Grenades25By?.ToArray()??new int[4];
            wire=kit.Wire;cutter=kit.WireCutter;crowbar=kit.Crowbar;laser=kit.LaserPen;
            Set("_battle",battle);Set("_state",kit);Set("_toolsBattle",null);view.SetValue(null,battle);
            battle.Player.Items[(int)ItemKind.Casing]=0;
            tick();Need(marks==count,"unchanged inventory");
            JToken? prev=null;
            foreach(var s in steps){
                if((string?)s["why"]=="工具"){
                    // A tool marker can update the battle alone. A missing block
                    // retains all of its values. False flags are omitted within a block.
                    var player=s["set"]?["u0"] as JObject;
                    var board=s["set"]?["b"] as JObject;
                    Need(player!=null || board!=null,"tool event missing both u0 and b");
                    var before=(wire,cutter,crowbar,laser);
                    var oldGrenades=grenades;
                    if(board!=null){
                        wire=(bool?)board["HasWire"]??false;
                        cutter=(bool?)board["HasWireCutter"]??false;
                        crowbar=(bool?)board["HasCrowbar"]??false;
                    }
                    if(player!=null){
                        // An empty card balance is omitted from a complete player section.
                        // Preserve all recorded counters in UI input, including extended key slots.
                        keys=player["Keys"]?.ToObject<int[]>()??new int[KeyCards.Slots];
                        fabric=player["FabricPcts"]?.ToObject<int[]>()??Array.Empty<int>();
                        grenades=player["Grenades25By"]?.ToObject<int[]>()??new int[4];
                        laser=(bool?)player["LaserPen"]??false;
                    }
                    bool full=before!=(wire,cutter,crowbar,laser)||!oldGrenades.SequenceEqual(grenades);
                    if(full)expectedFull++;
                    held=true;tick();held=false;
                    Need(marks==count,"drag should defer");
                    tick();count++;tick();
                    Need(battle.Player.Keys.SequenceEqual(keys)&&battle.Player.FabricPcts.SequenceEqual(fabric),"sync");
                    Need(battle.HasWire==wire&&battle.HasWireCutter==cutter&&battle.HasCrowbar==crowbar&&
                        battle.Player.LaserPen==laser&&battle.Player.Grenades25By.SequenceEqual(grenades),"tool sync");
                    Need(marks==count&&flushes==count,"record exactly once");
                    Need(builds==expectedFull&&lights==count-expectedFull,"wrong refresh for tool change");
                    if((int?)prev?["a"]?["TargetId"]==813)doors++;
                }
                prev=s;
            }
        }
        if(record=="-"){
            // A reproducible fixture without copying any player's save or replay.
            var site=(SiteDef)mod.GetType("NightRunRatDirector.HiveSite")!.GetField("Site",S)!.GetValue(null)!;
            var setup=new RoomSetup{SiteId=site.Id,Map=site.Groups[0].Layouts[0].Map,
                Loadout=new NightRun.Rules.Loadout{Keys=new int[KeyCards.Slots],FabricPcts=Array.Empty<int>(),Grenades25By=new int[4]}};
            var one=new int[KeyCards.Slots];one[0]=1;
            Room(setup,815,JArray.FromObject(new object[]{
                new {why="工具",set=new {u0=new {Keys=one}}},
                new {a=new {TargetId=813}},
                new {why="工具",set=new {u0=new {FabricPcts=Array.Empty<int>()}}},
                new {why="工具",set=new {b=new {HasWire=true}}},
                new {why="工具",set=new {u0=new {FabricPcts=new[]{100}}}},
                new {why="工具",set=new {b=new {},u0=new {Keys=one}}}
            }));
            Need(count==5&&doors==1&&builds==2&&lights==3,"synthetic tool coverage");
            if(hasWire!=null){
                var b=(Battle)view.GetValue(null)!;
                // WatchRoomTools updates the live battle and its cache. The
                // room entry loadout must remain unchanged for replay.
                bool Synced(bool value)=>b.HasWire==value && (bool)rs.GetField("_toolWire",S)!.GetValue(null)! == value && !setup.Loadout.Wire;
                Need(Synced(false)&&!wire,"empty wire slot");
                spool=true;held=true;tick();held=false;
                Need(!b.HasWire&&marks==count,"spool drag defers");
                tick();count++;expectedFull++;
                Need(Synced(true)&&builds==expectedFull&&marks==count&&flushes==count,"spool alone");
                wire=true;tick();spool=false;tick();
                Need(Synced(true)&&builds==expectedFull&&marks==count&&flushes==count,"interchangeable wires");
                wire=false;tick();count++;expectedFull++;
                Need(Synced(false)&&builds==expectedFull&&marks==count&&flushes==count,"last wire removed");
                Console.WriteLine("PASS wire spool alone, drag deferral, swap without extra event, last wire removed");
            }
        }else{
            var root=JToken.Parse(File.ReadAllText(record));
            if(root is not JObject run || run["rooms"] is not JArray list)
                throw new InvalidDataException("Expected a NightRun end record with rooms, not simulation traces.");
            foreach(var tape in list.Select(x=>x["replay"]).OfType<JObject>()){
                var setup=RecCodec.DecodeSetup(tape["setup"]!.ToString(Newtonsoft.Json.Formatting.None));
                Room(setup,ulong.Parse((string)tape["seed"]!), (JArray)tape["steps"]!);
            }
            Need(count>0&&doors>0,"expected a recorded tool change and card swipe");
        }
        Console.WriteLine($"rooms={rooms} tools={count} swipes={doors} mark={marks} flush={flushes} full={builds} light={lights}");
        cutter=!cutter; keys[0]++;tick();Need(builds==expectedFull+1,"mixed change must rebuild");
        open=false;keys[0]++;tick();Need(builds==expectedFull+2,"closed view");open=true;
        view.SetValue(null,null);keys[0]++;tick();Need(builds==expectedFull+3,"disconnected view");
        var outside=(Battle)RuntimeHelpers.GetUninitializedObject(typeof(Battle));
        view.SetValue(null,outside);Set("_battle",outside);
        outside.Player=new Unit{Items=new int[128],Keys=keys.ToArray()};keys[0]++;
        tick();Need(builds==expectedFull+4&&lights==count-expectedFull,"native fallback");
        Console.WriteLine("PASS tool refresh and fallback");
    }
}

