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
try { Run(args[0],ulong.Parse(args[2]),args[3],args[4]); } catch(Exception ex){ Console.Error.WriteLine(ex); Environment.ExitCode=1; }

static void Run(string dll, ulong seeds,string atlasPath,string output)
{
    const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
    const BindingFlags inst=BindingFlags.NonPublic|BindingFlags.Instance;
    var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    Type T(string name) => mod.GetType("NightRunRatDirector." + name, true)!;
    object Call(string type, string method, params object[] inputs) => T(type).GetMethod(method, stat)!.Invoke(null, inputs)!;
    void Need(bool ok, string text) { if (!ok) throw new Exception(text); }



    var mods=(List<LoadedMod>)typeof(ModLoader).GetField("mods",stat|BindingFlags.Public)!.GetValue(null)!;
    Need(mods.Count==0,"expected isolated process");
    // Production patches assemblies before registering the plugin with ModLoader.
    var harmony=new Harmony("local.nightrun_rat_director.hivetrial");
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
    Need(!(bool)Call("AttackRefresh","get_Supported"),"Bound the view before ModLoader registration");

    mods.Add(new LoadedMod{Assembly=typeof(Battle).Assembly,IsEnabled=true,Manifest=new ModManifest{ID="nightrun"}});
    HiveTestVersion.Configure(mod);
    Tonight.Apply(null!,TonightKind.Crowded,null!,null!);
    var quietRoute=new Route{SiteId=Sites.HiveId,Tonight=TonightKind.Armed};
    Tonight.Apply(quietRoute,TonightKind.Crowded,null!,null!);
    Need(quietRoute.Tonight==TonightKind.None,"hive event override");
    Console.WriteLine("PASS tonight: null route ignored, hive event cleared");
    // Use the installed game's scoped delegate API. In particular OutlineOf
    // has two overloads. No texture or Unity window is needed for binding.
    foreach(int task in new[]{0,1,2})Call("HiveStrip","PrepareSession",task);
    Call("HiveLog","PrepareLine");
    {
        var build=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!.GetMethod("Build",stat)!;
        Need(PatchProcessor.GetOriginalInstructions(build).Any(op=>op.Calls(T("DistrictZoom").GetMethod("Allow",stat)!)),"native zoom missing");
        Call("DistrictZoom","Bind");
        Console.WriteLine("PASS native zoom and native layout binding after registration");
    }
    Call("ResponseLog","PrepareLog");Call("Director","PrepareToast");
    Call("PatientOutline","PrepareScale");Call("PatientOutline","PrepareMark");Call("PatientOutline","PrepareOutline");
    Call("Director","PrepareRescue",false);Call("Director","PrepareRescue",true);Call("DistrictArt","PrepareOutline");
    Console.WriteLine("PASS route delegates after registration, including native OutlineOf(string)");
    T("Station").GetField("Mode",stat)!.SetValue(null,1); // Patrol-only fixture, alarm disabled.
    const BindingFlags all=stat|BindingFlags.Public;
    Type N(string n)=>typeof(Battle).Assembly.GetType("NightRun."+n,true)!;
    harmony.Patch(N("ProbeLog").GetMethod("Line",all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod("Mute")!));
    // Keep both setup actions, omit Unity-only diagnostic output in the isolated CLR.
    harmony.Patch(N("RunSession").GetMethod("RoomSetupFor",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoUnityLog")!));
    // Exercise NightRun's actual FollowEvent and EnsureVisible calculations, not a duplicate.
    var view=N("BattleView");
    Need(PatchProcessor.GetOriginalInstructions(N("RunSession").GetMethod("ShowRoute",all)!)
        .Any(op=>op.Calls(T("SceneWarmup").GetMethod("After",all)!)),"native route warmup");
    foreach(var name in new[]{"Open","BuildMap","Refresh","FacingMark","DrawUnitNow","EnsureCellBoxes","StartPlayback","FlushRebuild","LogEnemies"}){
        var body=PatchProcessor.GetOriginalInstructions(view.GetMethod(name,all)!);
        Need(body.Any(op=>op.operand is MethodInfo m && m.DeclaringType?.Namespace=="NightRunRatDirector" && m.Name!="get_Native"),
            "missing native scene call "+name);
    }
    // Drive the real playback entry while stubbing only the renderer.
    var startPlayback=view.GetMethod("StartPlayback",all)!;
    harmony.Patch(view.GetMethod("StartPlaybackBase",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoScene")!));
    bool checkedPlayback=false;
    // Exercise actual RunSession accessors and the two entry calls. Replace
    // only the UI sprite load and rendering body inside this offline process.
    void EntryCase(Route route,RouteNode node,Battle b){
        var session=N("RunSession");
        var save=new Dictionary<FieldInfo,object?>();
        void Assign(Type type,string field,object value){
            var f=type.GetField(field,all)!;save[f]=f.GetValue(null);f.SetValue(null,value);
        }
        var attach=T("ClawLooks").GetMethod("Attach",inst)!;
        var yes=typeof(Probe).GetMethod("FakeSprites")!;
        var repaint=view.GetMethod("Refresh",all)!;
        var stub=typeof(Probe).GetMethod("CountRepaints")!;
        var live=T("HiveStrip").GetField("Live",stat)!;
        var speech=T("SceneRefresh").GetField("Speech",stat)!;
        var log=(List<string>)view.GetField("_log",all)!.GetValue(null)!;
        var original=log.ToArray();
        Need(live.GetValue(null)==null && speech.GetValue(null)==null,"preexisting scene");
        harmony.Patch(attach,prefix:new HarmonyMethod(yes));
        var renderer=view.GetMethod("RefreshBase",all)!;
        harmony.Patch(renderer,transpiler:new HarmonyMethod(stub));
        try{
            Assign(session,"_active",true);Assign(session,"_route",route);
            Assign(session,"_node",node);Assign(session,"_battle",b);Assign(view,"_b",b);
            log.Clear();
        Need(mod.GetType("NightRunRatDirector.ViewMetrics")==null,"obsolete profiling in release");
        foreach (var name in new[]{"ViewSections","BattleClock","PaintTiming","BeatTiming","DirectorLimit","ZoomTiming"})Need(mod.GetType("NightRunRatDirector."+name)==null,"profiling in release "+name);
            Probe.Repaints=0;
            var faces=view.GetField("_visFacing",all)!.GetValue(null)!;
            Call("HiveStrip","Bind",b,faces);
            Need(live.GetValue(null)!=null,"early binding failed");
            repaint.Invoke(null,new object[]{true});
            Call("HiveStrip","Bind",b,null!);
            Need(Probe.Repaints==1,"extra open redraw");
            speech.SetValue(null,b);
            Call("ResponseLog","StatusLine","鲸歌测试");
            Need(Probe.Repaints==1 && log.SequenceEqual(new[]{"鲸歌测试"}),
                "speech log/merged refresh");
            repaint.Invoke(null,new object[]{true});
            speech.SetValue(null,null);
            repaint.Invoke(null,new object[]{false});
            Need(Probe.Repaints==3,"lost complete or unrelated redraw");
            Console.WriteLine("PASS early room binding, one opening redraw, movement log retained, full and unrelated refresh intact");
        }finally{
            speech.SetValue(null,null);
            Call("HiveStrip","Reset");
            log.Clear();log.AddRange(original);
            foreach(var field in save)field.Key.SetValue(null,field.Value);
            harmony.Unpatch(renderer,stub);harmony.Unpatch(attach,yes);
        }
    }
    var follow=view.GetMethod("FollowEvent",all)!.CreateDelegate<Action<BattleEvent>>();
    var show=view.GetMethod("EnsureVisible",all)!.CreateDelegate<Action<Pos>>();
    var finish=view.GetMethod("FinishPlayback",all)!;
    // Remove rendering-only work in the isolated host. Keep the actual final
    // EnsureVisible call, clear the queue like StopPlayback and run all hooks.
    harmony.Patch(view.GetMethod("FinishPlaybackBase",all)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("CameraTail")!));
    var fields=view.GetFields(all).Where(f=>new[]{"_b","_ox","_oy","_cell","AreaH","_pxMax","_pyMax","_tpx","_tpy","_queue","_playing","_px","_py","_barLift","_moveMode","_dragging","_zoomAnim","_zoomCell","_panReset"}.Contains(f.Name)).ToDictionary(f=>f.Name);
    void Field(string name,object? value)=>fields[name].SetValue(null,value);
    (float X,float Y) Target()=>((float)fields["_tpx"].GetValue(null)!,(float)fields["_tpy"].GetValue(null)!);
    int cameraChecks=0;
    void CameraCase(Battle scene,Unit thief,Pos point,bool hive) {
        Field("_b",scene);Field("_ox",0f);Field("_oy",40f);Field("_cell",160f);
        if(hive&&!checkedPlayback){
            startPlayback.Invoke(null,null);
            Need((bool)Call("AttackRefresh","get_Supported"),"AttackRefresh failed to bind through game ModReflect");
            checkedPlayback=true;
            Console.WriteLine("PASS Harmony StartPlayback + FlushRebuild + LogEnemies before registration, game ModReflect bound on first playback");
        }
        Field("AreaH",640f);Field("_pxMax",1500f);Field("_pyMax",2000f);
        void Reset(){Field("_tpx",27f);Field("_tpy",31f);}
        Reset();
        var initial=Target();
        var enemyMove=new BattleEvent{Type=EventType.Moved,UnitId=thief.Id,To=point};
        var playerMove=new BattleEvent{Type=EventType.Moved,UnitId=scene.Player.Id,To=scene.Player.Pos};
        follow(enemyMove);
        if(cameraChecks==0)Console.WriteLine($"Camera test hive={hive} from={initial} event={point} target={Target()}");
        Need((Target()==initial)==hive,"enemy camera "+Target());
        Reset();follow(new BattleEvent{Type=EventType.MeleeHit,UnitId=thief.Id,TargetId=scene.Player.Id});
        Need((Target()==initial)==hive,"attack camera "+Target());
        Reset();follow(new BattleEvent{Type=EventType.Damaged,UnitId=scene.Player.Id,TargetId=thief.Id});
        if(hive) Need(Target()==initial,"damage moved camera");
        Reset();follow(playerMove);
        Need(Target()!=initial,"player movement lost follow");
        var queue=(List<BattleEvent>)fields["_queue"].GetValue(null)!;
        void Finish(params BattleEvent[] events) {
            Reset();queue.Clear();queue.AddRange(events);Field("_playing",true);
            finish.Invoke(null,null);
            Need(queue.Count==0,"test did not clear queue");
        }
        Finish(enemyMove);
        Need((Target()==initial)==hive,"enemy end camera "+Target());
        Finish();
        Need((Target()==initial)==hive,"empty tail camera");
        Finish(playerMove,enemyMove);
        Need(Target()!=initial,"skipped player movement lost follow");
        Finish(enemyMove);
        Reset();show(scene.Player.Pos);
        Need(Target()!=initial,"explicit camera request blocked");
        Field("_b",null);cameraChecks++;
    }

    var layout=view.GetMethod("Layout",all)!;
    var toView=view.GetMethod("DevCellView",all)!;
    var fromView=view.GetMethod("DevCellAt",all)!;
    var panBy=view.GetMethod("PanBy",all)!;
    // Replay the straight-line PanBy calculation in the offline CLR. The live
    // Unity clock used only for log throttling is unavailable here.
    var panMath=new System.Reflection.Emit.DynamicMethod("PanMath",typeof(void),
        new[]{typeof(float),typeof(float),typeof(string)},view,true);
    var il=panMath.GetILGenerator();
    foreach(var op in Probe.NoUnityClock(PatchProcessor.GetOriginalInstructions(panBy))) {
        switch(op.operand){
            case FieldInfo f: il.Emit(op.opcode,f);break;
            case MethodInfo m: il.Emit(op.opcode,m);break;
            case float n: il.Emit(op.opcode,n);break;
            case null: il.Emit(op.opcode);break;
            default: throw new Exception("PanBy changed: "+op);
        }
    }
    var pan=panMath.CreateDelegate<Action<float,float,string>>();
    var pannable=view.GetMethod("get_Pannable",all)!.CreateDelegate<Func<bool>>();
    var fitCell=view.GetMethod("FitCell",all)!;
    int openingChecks=0;
    void OpeningCase(Battle expedition,int station,int difficulty,ulong seed,string tag) {
        var practice=T("Practice");
        var active=practice.GetField("Current",stat)!;
        var previous=active.GetValue(null);
        var trial=Activator.CreateInstance(practice,inst,null,new object[]{station,difficulty,seed},null)!;
        var trialRoom=(Battle)practice.GetField("Room",inst)!.GetValue(trial)!;
        // Use the same viewport for both modes. FitCell reserves the native
        // label margin. With zero pan limits BuildMap cannot offset the board.
        (float Cell,float X,float Y,float MaxX,float MaxY) Opening(Battle room,float height) {
            Field("_b",room);Field("AreaH",height);Field("_barLift",0f);
            Field("_panReset",true);Field("_zoomCell",0f);
            float fit=(float)fitCell.Invoke(null,new object[]{room.Grid})!;
            float cell=(float)fields["_zoomCell"].GetValue(null)!;
            object[] p={room.Grid,cell,0f,0f,0f,0f};
            layout.Invoke(null,p);
            Need(cell==fit && fit>0,$"{tag} height={height} trial={ReferenceEquals(room,trialRoom)} cell={cell} fit={fit} panY={p[5]}");
            return (cell,(float)p[2],(float)p[3],(float)p[4],(float)p[5]);
        }
        try {
            foreach(float height in new[]{932f,600f,546f,400f}) {
                active.SetValue(null,trial);
                var expected=Opening(trialRoom,height);
                active.SetValue(null,null);
                var actual=Opening(expedition,height);
                Need(actual==expected && actual.MaxX==0 && actual.MaxY==0,$"opening pan {tag} {height}: {actual} vs {expected}");
                Need(actual.Y>=40 && actual.Y-40+expedition.Grid.H*actual.Cell<=height,"vertical clip "+tag);
                if(station==6 && height==932)
                    Console.WriteLine($"Core opening {tag} formal={actual} trial={expected}");
                openingChecks++;
            }
        } finally {
            active.SetValue(null,previous);
            Field("_b",null);Field("_panReset",false);Field("_zoomCell",0f);
        }
    }
    int panelChecks=0,dragChecks=0,noApChecks=0;
    void PanelCase(Battle scene,bool district) {
        Field("_b",scene);Field("_playing",false);Field("_barLift",0f);
        Field("_dragging",false);Field("_zoomAnim",false);
        Field("_panReset",true);Field("_zoomCell",0f);Field("AreaH",400f);
        fitCell.Invoke(null,new object[]{scene.Grid});
        float initial=(float)fields["_zoomCell"].GetValue(null)!;
        if(district)Need(initial>0 && initial*(2*scene.MoveCellsOf(scene.Player)+1)<=374,"opening fit");
        else Need(initial==0,"other site zoom");
        Field("_panReset",false);Field("_zoomCell",87f);
        fitCell.Invoke(null,new object[]{scene.Grid});
        Need((float)fields["_zoomCell"].GetValue(null)! ==87f,"wheel zoom overwritten");
        Field("AreaH",600f);Field("_cell",20f);
        object[] args={scene.Grid,20f,0f,0f,0f,0f};
        layout.Invoke(null,args);
        float origin=(float)args[3];
        Field("_oy",origin);Field("_ox",(float)args[2]);Field("_pxMax",(float)args[4]);Field("_pyMax",(float)args[5]);
        Field("_tpy",0f);Field("_py",0f);Field("_px",0f);Field("_tpx",0f);
        Need(!pannable(),"fit unexpectedly pans");
        Field("_barLift",400f);
        Need(pannable()==district,"lift should temporarily enable pan only for district");
        if(district) {
            float cap=(float)fields["_pyMax"].GetValue(null)!;
            Need(cap>0,"raised limit");
            float expected=origin-40+20*(scene.Player.Pos.Y+1);
            Need(expected-Target().Y<=198,"player behind raised bag");
            pan(0,10000,"test");
            Need(Target().Y==cap && pannable() && Target().Y==cap,"manual pan fought");
            Field("_barLift",0f);
            Need(pannable() && Target().Y==0,"closing should settle");
            Field("_py",0f);
            Need(!pannable(),"full fit should remain still");
        }
        Field("_barLift",0f);Field("_zoomCell",0f);Field("_b",null);panelChecks++;
    }
    int edgeRooms=0,edgeFrames=0,autoFrames=0,manualFrames=0,cellHits=0,blocked=0,missedTop=0,missedBottom=0;
    void Edges(Battle scene,string tag) {
        PanelCase(scene,true);
        Field("_b",scene);Field("_playing",false);
        var g=scene.Grid;
        var hero=scene.Player;
        var original=hero.Pos;
        int reach=scene.MoveReachNow;
        Need(reach>0,"no movement "+tag);
        foreach(var (h,size,lift) in new[]{(932f,60f,0f),(600f,60f,0f),(400f,41f,0f),(600f,90f,0f),
                (932f,60f,360f),(600f,60f,240f),(400f,90f,278f),(600f,20f,0f)}) {
            Field("AreaH",h);Field("_cell",size);Field("_barLift",lift);
            object[] pars={g,size,0f,0f,0f,0f};
            layout.Invoke(null,pars);
            float ox=(float)pars[2],oy=(float)pars[3],mx=(float)pars[4],my=(float)pars[5];
            Field("_ox",ox);Field("_oy",oy);Field("_pxMax",mx);Field("_pyMax",my);
            float usable=h-lift-2;
            foreach(int y in new[]{1,2,4,g.H/2,g.H-5,g.H-3,g.H-2}) {
                var candidates=Enumerable.Range(1,g.W-2).Select(x=>new Pos(x,y))
                    .Where(p=>g.Walkable(p)&&!scene.IsOccupied(p)).OrderBy(p=>Math.Abs(p.X-g.W/2)).ToArray();
                if(candidates.Length==0)continue;
                hero.Pos=candidates[0];
                var choices=scene.ReachableCells(reach).Where(p=>scene.CanApply(BattleAction.Move(p),out _)).ToArray();
                if(choices.Length==0)continue;
                float top=oy-40+Math.Min(y,choices.Min(p=>p.Y))*size;
                float bottom=oy-40+(Math.Max(y,choices.Max(p=>p.Y))+1)*size;
                float mid=oy-40+(y+.5f)*size;
                bool fits=bottom-top<=usable;
                foreach(bool north in new[]{true,false}) {
                    float start=Math.Clamp(mid-(north?1.5f*size+1:h-1.5f*size-1),0,my);
                    Field("_tpx",Math.Clamp(ox+(hero.Pos.X+.5f)*size-760,0,mx));
                    Field("_tpy",start);
                    show(hero.Pos);
                    var target=Target();
                    if(fits && size==60 && lift==0) {
                        int ap=hero.AP;
                        hero.AP=0;
                        Field("_tpy",start);show(hero.Pos);
                        Need(top>=Target().Y && bottom-Target().Y<=usable,"last AP concealed range");
                        hero.AP=ap;noApChecks++;
                    }
                    edgeFrames++;
                    Need(target.Y>=0&&target.Y<=my,"out of range "+tag);
                    if(fits)autoFrames++;else manualFrames++;
                    if(fits && (top-target.Y<0 || bottom-target.Y>usable)){
                        if(top-target.Y<0)missedTop++;
                        if(bottom-target.Y>usable)missedBottom++;
                        if(missedTop+missedBottom==1)Console.WriteLine($"CLIP {tag} view={h} lift={lift} size={size} player={hero.Pos} range={top-target.Y}..{bottom-target.Y} usable={usable}");
                    }
                    Field("_px",target.X);
                    foreach(var dest in choices) {
                        float actualY=fits ? target.Y : Math.Clamp(oy-40+(dest.Y+.5f)*size-usable/2,0,my);
                        if(!fits) {
                            float current=(float)fields["_py"].GetValue(null)!;
                            Need(pannable(),"manual pan unavailable");
                            pan(0,actualY-current,"test");
                            Need(Target().Y==actualY && (float)fields["_py"].GetValue(null)! ==actualY,"native pan clamp");
                            dragChecks++;
                        } else Field("_py",actualY);
                        object vec=toView.Invoke(null,new object[]{dest})!;
                        float vy=(float)vec.GetType().GetField("y")!.GetValue(vec)!;
                        var hit=(Pos)fromView.Invoke(null,new[]{vec})!;
                        Need(hit==dest,"coordinate mismatch "+tag);
                        if(vy-size/2<0 || vy+size/2>usable)blocked++;
                        cellHits++;
                    }
                }
            }
        }
        hero.Pos=original;Field("_b",null);Field("_barLift",0f);
        edgeRooms++;
    }

    var lucky=typeof(SiteLoot).GetMethod("LuckSwap");
    var luxury=typeof(RulesConfig).GetField("LuxurySwapPct");
    if(HiveTestVersion.Current=="0.3.6"){
        Need(lucky!=null && luxury!=null && Harmony.GetPatchInfo(lucky)?.Owners.Contains(harmony.Id)!=true,"0.3.6 LuckSwap must be native");
        Need((bool)T("Director").GetField("Layout353",stat)!.GetValue(null)!,"0.3.6 verified battle layout");
    }
    int Swap(List<BoxItem> items,SiteLootTable? pool,int chance=100) {
        var cfg=new RulesConfig();luxury!.SetValue(cfg,chance);
        return ((List<KeyValuePair<string,string>>)lucky!.Invoke(null,new object?[]{items,pool,new Rng(861),new LootTrip(),cfg})!).Count;
    }
    SiteLootTable ForeignPool(IEnumerable<string> ids)=>new SiteLootTable("outside",ids.Distinct().SelectMany(id=>new object[]{id,1}).ToArray(),
        new object[]{"wrong_pool",1},Array.Empty<object>(),Array.Empty<object>());
    if(Environment.GetEnvironmentVariable("NRD_ROAD")=="1"){
        var rules=new RulesConfig();
        var hive=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
        Need(Corridors.For(hive.Id).Length==4&&Corridors.For(Sites.RatId)==Corridors.Rat,"lookup");
        var move=new NetMove{Path=new List<int>{0,3}};
        var dry=Sites.BuildNet(hive,hive.Maps[0],new Rng(781),0,rules);
        Need(RouteNet.Roll(dry,move,new Rng(1),rules).Stop<0,"unknown road");
        move.Known.Add(0);
        int hits=0;
        int baseBp=RouteNet.Score(dry,0,3,rules).Bp;
        var stream=RouteNet.AmbushRng(dry);
        for(int i=0;i<100000;i++)if(RouteNet.Roll(dry,move,stream,rules).Stop==0)hits++;
        Need(Math.Abs(hits/10d-baseBp)<80&&baseBp>0,"road probability "+hits);
        Console.WriteLine($"PASS roads 100000 hits={hits} expectedBp={baseBp}");
        var setupMethod=N("RunSession").GetMethod("RoomSetupFor",all)!;
        var session=N("RunSession");
        var start=session.GetMethod("StartAmbush",all)!;
        var planType=start.GetParameters()[0].ParameterType;
        var toll=session.GetMethods(all).Single(m=>m.Name=="NetToll"&&m.GetParameters().Length==6);
        var limit=typeof(Probe).GetMethod("RoadToll")!;
        harmony.Patch(toll,prefix:new HarmonyMethod(limit));
        var activeRoute=session.GetField("_route",all)!;
        var amb=session.GetField("_amb",all)!;
        var seenTeams=new int[4];
        var table=T("HiveNews").GetField("Routes",stat)!.GetValue(null)!;
        var newsItems=(Array)T("HiveNews").GetField("All",stat)!.GetValue(null)!;
        try{
            for(int i=0;i<400;i++){
                var route=Sites.BuildNet(hive,hive.Maps[i%2],new Rng((ulong)i+123),i%4,rules);
                table.GetType().GetMethod("Add")!.Invoke(table,new[]{route,newsItems.GetValue(i%6)});
                var level=(RunDifficulty)(i%3);
                RoomBudget.Assign(route,level,rules);
                var options=new List<string>();
                if(i%3!=0)options.Add(i%3==1?Challenge.Expert:Challenge.Master);
                Challenge.Apply(route,options,hive,rules);
                int bp=baseBp+new[]{0,300,600,1000}[i%4]-(i%6==1?500:i%6==4?300:0);
                Need(RouteNet.Score(route,0,3,rules).Bp==bp,"news bp");
                Need(RouteNet.Score(route,3,RouteNet.ExitRef(0),rules).Bp==0,"exit protected");
                if(i%5==0){
                    object state=Call("HiveRoad","State",route);
                    state.GetType().GetField("Core",inst)!.SetValue(state,true);
                    Need(RouteNet.Score(route,0,3,rules).Bp==bp+500,"core risk");
                }
                var p=Activator.CreateInstance(planType,true)!;
                planType.GetField("Move")!.SetValue(p,move);
                planType.GetField("Roll")!.SetValue(p,RouteNet.ForceFirst(route,move,rules));
                planType.GetField("Route")!.SetValue(p,route);
                planType.GetField("To")!.SetValue(p,3);
                activeRoute.SetValue(null,route);amb.SetValue(null,null);
                try{start.Invoke(null,new[]{p});throw new Exception("missing road toll");}
                catch(TargetInvocationException e)when(e.InnerException is Probe.ReachedRoadToll){}
                var a=amb.GetValue(null)!;
                var room=(CorridorRoom)a.GetType().GetField("Room")!.GetValue(a)!;
                var note=(string)a.GetType().GetField("Text")!.GetValue(a)!;
                Need(note.Contains(room.Def.Name)&&room.People==2+i%3&&room.Kind==AmbushKind.Fight,$"native announcement {i} {note} {room.Def.Name} {room.People} {room.Kind} {route.Difficulty}");
                Need(room.Index!=3||i%4==3||i%5==0,"blockade eligibility");
                Need(T("HiveRoad").GetField("opening",stat)!.GetValue(null)==null,"opening leaked");
                seenTeams[room.Index]++;
            }
            Need(seenTeams.All(n=>n>0),"team variety");
            Console.WriteLine("PASS 400 native StartAmbush through NetToll boundary, teams="+string.Join("/",seenTeams));
        }finally{
            activeRoute.SetValue(null,null);amb.SetValue(null,null);
            harmony.Unpatch(toll,limit);
        }
        int cases=0,roadSteps=0;
        foreach(var roadMap in hive.Maps)foreach(int d in new[]{0,1,2})foreach(int grade in new[]{0,1,2,3})foreach(int team in new[]{0,1,2,3}){
            var gen=new Rng((ulong)(200+grade+team));
            var route=Sites.BuildNet(hive,roadMap,gen,grade,rules);
            var keys=new List<string>();
            if(d>0)keys.Add(d==1?Challenge.Expert:Challenge.Master);
            RoomBudget.Assign(route,(RunDifficulty)d,rules);
            Challenge.Apply(route,keys,hive,rules);
            BoxLoot.Plan(route,hive.Id,grade,new LootTrip(),rules,gen,null);
            var before=Scouting.Encode(route);
            Need(RouteNet.Score(route,0,3,rules).Bp==Math.Min(4000,baseBp+new[]{0,300,600,1000}[grade]),"bonus");
            route.Nodes[0].LoudShots=100;
            Need(RouteNet.Score(route,0,3,rules).Bp==4000,"cap");
            var room=Corridors.Build(hive.Id,team,AmbushKind.Fight,2+d);
            var node=new RouteNode{Id=-101,Layer=-1,Kind=RoomKind.Sneak,Danger=2,Layout=room.Layout};
            var visit=new CorridorVisit{Room=room,Node=node,Kind=AmbushKind.Fight};
            route.CorridorVisits[Corridors.SegKey(0,3)]=visit;
            var temp=new Route();temp.Nodes.Add(node);
            BoxLoot.Plan(temp,hive.Id,grade,new LootTrip(),rules,gen,null);
            Need(node.Boxes.Count==(team>=2?1:0)&&Scouting.Encode(route)==before,"road loot");
            if(team>=2 && lucky!=null){
                var bin=node.Boxes[0];
                Need(Swap(bin,ForeignPool(bin.Select(x=>x.Id)))==0,"corridor supplies replaced");
            }
            if(team>=2)Need(node.Boxes[0].Count>0&&node.Boxes[0].All(x=>!(bool)Call("HiveGrants","Blocked",d,x.Id,false)),"illegal loot");
            var rs=(RoomSetup)setupMethod.Invoke(null,new object[]{route,node,new NightRun.Rules.Loadout(),false})!;
            rs.Corridor=true;rs.Objective=RoomObjective.Sneak;rs.Ambush=room.Ambush;
            var b=new Battle(rs,rules,987UL);
            var enemiesHere=b.Units.Where(u=>!u.IsAlly).ToArray();
            string tag=$"team={team} d={d} alert={grade}";
            Need(enemiesHere.Length==2+d&&enemiesHere.All(u=>Call("Machines","Of",b,u)!=null)&&b.HasExit&&b.Containers.Count==node.Boxes.Count,"room "+tag);
            Need((bool)Call("HiveStrip","Matches",route,node,b,b),"strip "+tag);
            if(team==0||team==2)Need(enemiesHere.Any(u=>u.Patrol!=null&&u.Trait==Trait.Patrol),"patrol "+tag+" "+string.Join("/",enemiesHere.Select(x=>x.Trait+" "+x.Mood+" "+x.Patrol?.Length)));
            if(team==1||team==3)Need(enemiesHere.All(u=>u.Mood==Mood.Hostile),"tracking "+tag+" "+string.Join("/",enemiesHere.Select(x=>x.Mood)));
            if(cases==0)EntryCase(route,node,b);
            Need(!b.Boss&&b.Alarm==null&&b.Difficulty==(RunDifficulty)d,"setup "+tag);
            var rec=RoomRecorder.Start(b,rs,987UL,null);
            for(int i=0;i<5&&!b.IsOver;i++)Need(rec.Apply(b,BattleAction.EndTurn()),"turn "+tag);
            var review=RoomReplay.Run(rec.Finish(b,null),null);
            Need(!rec.Broken&&review.Ok&&review.Steps==review.Matched,"road replay "+tag+" "+review.FailWhat);
            roadSteps+=review.Matched;
            Need(RouteNet.Score(route,3,0,rules).Bp==0,"repeat");
            RouteNet.NoteCorridor(route,0,3,b);
            Need(RouteNet.Score(route,0,1,rules).Bp==0,"cooldown");
            Call("HiveRoad+Paid","After",route,move);
            Need(RouteNet.Score(route,0,1,rules).Bp>0,"cooldown lifted");
            for(int i=0;i<100;i++){
                int pick=(int)Call("HiveRoad","Pick",route,gen);
                Need(!(team==2&&pick==2)&&!(team==3&&pick==3)&&!(grade<3&&pick==3),"candidate "+tag);
            }
            route.CorridorVisits[Corridors.SegKey(1,2)]=visit;
            Need((RouteNet.Score(route,0,1,rules).Bp==0)==(d==0),"quota");
            route.CorridorVisits[Corridors.SegKey(2,5)]=visit;
            Need(RouteNet.Score(route,0,1,rules).Bp==0,"final quota");
            cases++;
        }
        Console.WriteLine($"PASS {cases} corridor fights, roadSteps={roadSteps}, replay, recovery, quotas, machines, loot");
        return;
    }
    if(Environment.GetEnvironmentVariable("NRD_ALERT_STORE")=="1"){
        var rules=new RulesConfig();
        var cardType=N("LocationCard");
        var fake=Activator.CreateInstance(cardType)!;
        var id=((SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!).Id;
        cardType.GetField("Id",inst|BindingFlags.Public)!.SetValue(fake,id);
        T("HiveBoard").GetField("card",stat)!.SetValue(null,fake);
        var board=N("TargetBoard");
        foreach(var pair in new[]{(typeof(ModHelper),"GetModDataInt","AlertRead"),(typeof(ModHelper),"SetModDataInt","AlertWrite"),(board,"Today","Today")}){
            harmony.Patch(pair.Item1.GetMethod(pair.Item2,all)!,prefix:new HarmonyMethod(typeof(Probe).GetMethod(pair.Item3)!));
        }
        int Read()=>(int)board.GetMethod("ReadAlert",all)!.Invoke(null,new[]{fake,rules})!;
        foreach(var day in new[]{1,2,3,4,5,6,9,12}){
            Probe.Day=day;
            int alert=Read();
            Need(alert==(day<4?day-1:Math.Max(0,3-(day-3)/3)),"decay "+day);
            var args2=new object[]{fake,alert,rules,null!};
            T("HiveAlertBoard").GetMethod("Before",stat)!.Invoke(null,args2);
            var row=T("HiveAlertBoard").GetField("Current",stat)!.GetValue(null)!;
            var line=(string)row.GetType().GetField("Line",inst)!.GetValue(row)!;
            Console.WriteLine("day="+day+" "+line);
            Need(line.Contains(alert+"档")&&(alert==0||line.Contains((25*alert)+"%"))&&Read()==alert,"row or double count");
            T("HiveAlertBoard").GetMethod("Restore",stat)!.Invoke(null,new[]{args2[3]});
            if(day<=3)board.GetMethod("RecordVisit",all)!.Invoke(null,new object[]{fake,alert,rules});
        }
        Need(Probe.Values.Count==2&&Probe.Values[id+".alert"]==3&&Probe.Values[id+".alert_day"]==3,"storage isolation");
        Console.WriteLine("PASS native read/visit, 3-day decay, visual row data and isolation");
        return;
    }
    if(Environment.GetEnvironmentVariable("NRD_ALERT_BUDGET")=="1"){
        var rules=new RulesConfig();
        var hive=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
        var table=T("HiveLoot").GetField("Trips",stat)!.GetValue(null)!;
        var lookup=table.GetType().GetMethod("TryGetValue")!;

        // Run the native settlement up to the Unity item factory. In particular
        // use the location card's legacy key, not a hard-coded valid site ID.
        var settle=N("RunSession");
        var give=settle.GetMethod("GiveExitGoods",all)!;
        var exitRules=(RulesConfig)settle.GetField("Cfg",all)!.GetValue(null)!;
        harmony.Patch(N("GameBridge").GetMethod("SpawnLootIds",all)!,
                      prefix:new HarmonyMethod(typeof(Probe).GetMethod("ExitSpawn")!));
        void SetExit(string name,object? value)=>settle.GetField(name,all)!.SetValue(null,value);
        int payouts=0,noGift=0;
        foreach(var exitLayout in hive.Maps)foreach(int mode in new[]{0,1,2}){
            var route=Sites.BuildNet(hive,exitLayout,new Rng(61),1,rules);
            RoomBudget.Assign(route,(RunDifficulty)mode,rules);
            Challenge.Apply(route,mode==0?new List<string>():new List<string>{mode==1?Challenge.Expert:Challenge.Master},hive,rules);
            RoomGoods.Assign(route,_=>new[]{"thieves_den"},new Rng(62));
            SetExit("_route",route);
            SetExit("_exitRoute",route);
            SetExit("_rng",new Rng(63));
            foreach(var x in route.Exits){
                var node=route.Nodes[x.Room];
                var saved=node.Goods;
                SetExit("_exitUsed",x.Index);
                if(x.FromEntry){give.Invoke(null,null);noGift++;continue;}
                var category=x.Goods==SiteLoot.ClassMaterial?Sites.RatId:Sites.ScavId;
                var allowed=SiteLoot.ClassItems(category,x.Goods);
                for(int pass=0;pass<20;pass++){
                    try { give.Invoke(null,null);throw new Exception("missing native payout "+exitLayout.Id+" "+x.Goods); }
                    catch(TargetInvocationException e)when(e.InnerException is Probe.ReachedExitSpawn s){
                        Need(s.Ids.Count>0 && s.Ids.Count==exitRules.ExitGoodsItems(hive.Id)
                            && s.Ids.All(id=>allowed.Contains(id)),"exit class/count "+string.Join(",",s.Ids));
                        payouts++;
                    }
                    Need(node.Goods==saved,"exit changed room goods");
                }
            }
            SetExit("_exitUsed",0);
            SetExit("_exitRoute",null);
            give.Invoke(null,null);
            route.SiteId=Sites.DenId;
            SetExit("_exitRoute",route);
            give.Invoke(null,null); // foreign route with invalid key must still grant nothing
        }
        SetExit("_route",null);SetExit("_exitRoute",null);SetExit("_exitUsed",-1);
        Need(payouts==240 && noGift==12,"native exit coverage");
        Console.WriteLine($"PASS native GiveExitGoods through SpawnLootIds, payouts={payouts}, entry exits={noGift}, stale and non-hive isolation");

        int luckyCount=0,matchedStock=0;
        if(lucky!=null){
            var control=new List<BoxItem>{new BoxItem{Id="scrap_metal",Tier=0}};
            Need(Swap(control,ForeignPool(new[]{"scrap_metal"}))==1 && control[0].Id=="wrong_pool","native non-hive swap");
        }
        var field=T("HiveLoot+Trip").GetField("Budget",inst)!;
        foreach(var testLayout in hive.Maps)foreach(int d in new[]{0,1,2}){
            Route Blank(int visit,ulong seed){
                var route=Sites.BuildNet(hive,testLayout,new Rng(seed),visit,rules);
                RoomBudget.Assign(route,(RunDifficulty)d,rules);
                var keys=new List<string>();
                if(d>0)keys.Add(d==1?Challenge.Expert:Challenge.Master);
                Challenge.Apply(route,keys,hive,rules);
                return route;
            }
            long[,] stats=new long[4,4];
            for(ulong z=1;z<=1000;z++){
                string? baseline=null;
                for(int visit=0;visit<4;visit++){
                    var route=Blank(visit,z);
                    BoxLoot.Plan(route,hive.Id,visit,new LootTrip(),rules,new Rng(z),null);
                    object[] read={route,null!};
                    Need((bool)lookup.Invoke(table,read)!,"missing trip");
                    var budget=field.GetValue(read[1])!;
                    int j=0;
                    foreach(string name in new[]{"Before","After","CoreBefore","CoreAfter"})
                        stats[visit,j++]+=(int)budget.GetType().GetField(name,inst)!.GetValue(budget)!;
                    var boxes=route.Nodes.Where(n=>n.Boxes!=null).SelectMany(n=>n.Boxes).ToArray();
                    Need(boxes.Length==22,"box count");
                    var protectedIds=string.Join("|",boxes.SelectMany(b=>b).Where(x=>x.Tier==3||x.Id.EndsWith("_keycard")||x.Id=="crypto_module_cmd").Select(x=>x.Id));
                    baseline??=protectedIds;
                    Need(baseline==protectedIds,"lost cards, modules or jackpot");
                    if(z<=10){
                        var text=Scouting.Encode(route);
                        var check=Blank(visit,z);
                        Need(Scouting.Decode(check,text)&&Scouting.Encode(check)==text,"scout roundtrip");
                        Need(!Scouting.Decode(Blank((visit+1)%4,z),text),"stale scout");
                        BoxLoot.Plan(route,hive.Id,visit,new LootTrip(),rules,new Rng(z+1),null);
                        Need(Scouting.Encode(route)==text,"double reduction");
                        if(lucky!=null){
                            var copy=check.Nodes.Where(n=>n.Boxes!=null).SelectMany(n=>n.Boxes).ToArray();
                            for(int i=0;i<boxes.Length;i++){
                                var bin=boxes[i];
                                var ids=bin.Select(x=>x.Id).ToArray();
                                var oldTier=bin.Select(x=>x.Tier).ToArray();
                                Need(Swap(bin,null,0)==0 && ids.SequenceEqual(bin.Select(x=>x.Id)),"zero luck");
                                int changed=Swap(bin,null);
                                Need(Swap(copy[i],null)==changed && bin.Select(x=>x.Id).SequenceEqual(copy[i].Select(x=>x.Id)),"lucky scout mismatch");
                                Need(bin.Count==ids.Length,"lucky count");
                                int actual=0;
                                for(int k=0;k<ids.Length;k++){
                                    if(ids[k]==bin[k].Id)continue;
                                    Need(oldTier[k]==0 && bin[k].Tier==1 && !ids[k].EndsWith("_keycard") && !ids[k].Contains(".chip.") &&
                                        !bin[k].Id.EndsWith("_keycard") && !bin[k].Id.Contains(".chip.") && bin[k].Id!="crypto_module_cmd" &&
                                        !(bool)Call("HiveGrants","Blocked",d,bin[k].Id,false),"unsafe upgrade "+bin[k].Id);
                                    actual++;
                                }
                                Need(changed==actual,"native upgrade accounting");
                                luckyCount+=actual;matchedStock++;
                            }
                        }

                    }
                }
            }
            for(int a=0;a<4;a++){
                double regular=100d*stats[a,1]/stats[a,0], core=100d*stats[a,3]/stats[a,2];
                Console.WriteLine($"BUDGET {testLayout.Id} difficulty={d} alert={a} seeds=1000 outside={regular:F2}% core={core:F2}%");
                Need(stats[a,0]==stats[0,0]&&stats[a,2]==stats[0,2]&&Math.Abs(regular-(100-25*a))<5&&Math.Abs(core-(100-25*a/2))<5,"budget target");
            }
        }
        if(lucky!=null){
            Need(luckyCount>0 && matchedStock==5280,"0.3.6 native lucky coverage");
            Console.WriteLine($"PASS native LuckSwap upgrades={luckyCount}, matched scout boxes={matchedStock}, protected rewards and non-hive isolation");
        }
        Console.WriteLine("PASS 24000 budgets, 240 scout roundtrips and mismatches");
        return;
    }
    if(Environment.GetEnvironmentVariable("NRD_NEWS_TURNS")=="1"){
        var rules=new RulesConfig();
        var hive=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
        var events=(Array)T("HiveNews").GetField("All",stat)!.GetValue(null)!;
        var registry=T("HiveNews").GetField("Routes",stat)!.GetValue(null)!;
        var setupMethod=N("RunSession").GetMethod("RoomSetupFor",all)!;
        int checkedRooms=0,matched=0;
        foreach(int pct in new[]{25,75})foreach(var newsLayout in hive.Maps)foreach(var diff in new[]{0,1,2})
        foreach(int e in new[]{0,1,2,3,4,5}){
            ulong trialSeed=(ulong)(945+pct+diff);
            var gen=new Rng(trialSeed);
            var route=Sites.BuildNet(hive,newsLayout,gen,0,rules);
            registry.GetType().GetMethod("Add")!.Invoke(registry,new[]{route,events.GetValue(e)});
            RoomBudget.Assign(route,(RunDifficulty)diff,rules);
            var keys=new List<string>{Challenge.Fast};
            if(diff>0)keys.Add(diff==1?Challenge.Expert:Challenge.Master);
            Challenge.Apply(route,keys,hive,rules);
            RoomGoods.Assign(route,_=>new[]{Sites.DenId},gen);
            var options=Call("HiveOptions","Full");
            T("HiveOptions").GetField("Percent",inst)!.SetValue(options,pct);
            var rates=Call("HiveRates","ForRoute",route);
            T("HiveRates").GetField("Profile",inst)!.SetValue(rates,options);
            T("HiveRates").GetField("Mask",inst)!.SetValue(rates,2);
            BoxLoot.Plan(route,hive.Id,0,new LootTrip(),rules,new Rng(trialSeed),null);
            Alarms.Assign(route,rules,gen);
            int elig=0,assigned=0;
            foreach(var room in route.Nodes.Where(x=>x.Kind!=RoomKind.Rest)){
                var rs0=(RoomSetup)setupMethod.Invoke(null,new object[]{route,room,new NightRun.Rules.Loadout(),false})!;
                var b0=new Battle(rs0,rules,trialSeed){RecordEvents=true};
                string msg=$"event {e} {newsLayout.Id} {diff} {pct} {room.Id}";
                var guards=b0.Units.Where(u=>!u.IsAlly).ToArray();
                int standard=(int)Call("HivePatrol","Count",room.Id,(RunDifficulty)diff);
                Need(guards.Length==standard+(e==3?1:e==5&&room.Id==3?2:0)&&b0.PlacementFallbacks==0,"spawn "+msg);
                int calibrators=guards.Count(u=>(int)Call("Frames","Model",b0,u)==2);
                int breakers=guards.Count(u=>(int)Call("Frames","Model",b0,u)==3);
                elig+=guards.Length-breakers-(room.Id==1?1:0)-(e==3?1:0);
                assigned+=calibrators-(e==3?1:0);
                if(e==2&&room.Id<6)Need(guards.Any(u=>u.Intent.Kind==IntentKind.Investigate),"no investigate "+msg);
                var rec0=RoomRecorder.Start(b0,rs0,trialSeed,null);
                for(int turn=0;turn<3&&!b0.IsOver;turn++)Need(rec0.Apply(b0,BattleAction.EndTurn()),"end turn "+msg);
                var check=RoomReplay.Run(rec0.Finish(b0,null),null);
                Need(!rec0.Broken&&check.Ok&&check.Steps==check.Matched,"replay "+msg);
                checkedRooms++;matched+=check.Matched;
            }
            Need(assigned==(elig*pct+50)/100,"replacement quota "+assigned+"/"+elig+" "+pct);
        }
        Console.WriteLine($"PASS news + fast + plates + alarm + early deployment, 25/75%, rooms={checkedRooms}, matchedSteps={matched}");
        return;
    }
            IEnumerable<string> CheckNews(){
            object[] All=((Array)T("HiveNews").GetField("All",stat)!.GetValue(null)!).Cast<object>().ToArray();
            object None=All[0];
            object Pick(HashSet<string> ids)=>Call("HiveNews","Pick",ids);
            string NewsId(object n)=>(string)T("HiveNews").GetField("Id",inst)!.GetValue(n)!;
            object For(Battle b)=>T("HiveNews").GetMethod("For",stat,null,new[]{typeof(Battle)},null)!.Invoke(null,new object[]{b})!;
            void Add(string type,string name,Route route,object data){
                var table=T(type).GetField(name,stat)!.GetValue(null)!;
                table.GetType().GetMethod("Add")!.Invoke(table,new[]{route,data});
            }
            bool Flag(object m,string key)=>(bool)(m.GetType().GetField(key,inst)?.GetValue(m)??m.GetType().GetProperty(key,inst)!.GetValue(m)!);
            var cfg=new RulesConfig();
            var site=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
            foreach(var config in new[]{cfg,new RulesConfig()}){
                Call("NewsRow","EnsureLoot",config);
                var row=config.SiteRow(site.Id);
                Call("NewsRow","EnsureLoot",config);
                if(!ReferenceEquals(row,config.SiteRow(site.Id)))throw new Exception("site row reset");
                for(int alert=0;alert<=3;alert++)
                    if(SiteLoot.AlertValueCutPct(site.Id,alert,config)!=Math.Min(100,alert*config.AlertLootCutPercent))
                        throw new Exception("board alert "+alert);
            }
            yield return "PASS board alert 0..3, 2 configurations";
            var setup=HarmonyLib.AccessTools.Method(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"RoomSetupFor");
            if(Pick(new HashSet<string>{"unrelated"})!=None||Pick(new HashSet<string>{NewsId(All[5]),NewsId(All[1])})!=All[1])
                throw new Exception("news selection");
            int total=0;
            foreach(int visit in Enumerable.Range(0,4))foreach(var map in site.Maps)foreach(int d in new[]{0,1,2})foreach(int pct in new[]{0,50,100}){
                var counts=new int[7];var cal=new int[7];var ranges=new int[7][];var moves=new int[7][];
                foreach(var news in All){
                    var rng=new Rng(8440);
                    var route=Sites.BuildNet(site,map,rng,visit,cfg);
                    var order=map.Id=="district09"?new[]{1,2,4}:new[]{4,5,1};
                    Need(route.Nodes.All(n=>n.Extra==(order.Take(visit).Contains(n.Id)?1:0)),"alert order");
                    Add("HiveNews","Routes",route,news);
                    var level=(RunDifficulty)d;
                    RoomBudget.Assign(route,level,cfg);
                    var keys=new List<string>();
                    if(d!=0)keys.Add(d==1?Challenge.Expert:Challenge.Master);
                    Challenge.Apply(route,keys,site,cfg);
                    RoomGoods.Assign(route,_=>new[]{Sites.DenId},rng);
                    var opt=Activator.CreateInstance(T("HiveOptions"),true)!; T("HiveOptions").GetField("Percent",inst)!.SetValue(opt,pct);
                    var rates=Call("HiveRates","ForRoute",route); T("HiveRates").GetField("Profile",inst)!.SetValue(rates,opt);
                    Add("HiveLoot","Trips",route,Activator.CreateInstance(T("HiveLoot+Trip"),inst,null,new object[]{d,rates,8440UL},null)!);
                    Call("Frames","Begin",route,opt);
                    if(news!=None&&Pick(new HashSet<string>{NewsId(news)})!=news)throw new Exception("news id");
                    for(int i=0;i<7;i++){
                        var node=route.Nodes[i];
                        string tag="alert"+visit+"/"+map.Id+"/"+d+"/"+pct+"/"+Array.IndexOf(All,news)+"/"+i;
                        void Must(bool ok,string msg){if(!ok)throw new Exception(tag+" "+msg);}
                        RoomSetup Make()=>(RoomSetup)setup.Invoke(null,new object[]{route,node,new NightRun.Rules.Loadout(),false})!;
                        var rs=Make();
                        var b=new Battle(rs,cfg,8440);
                        var units=b.Units.Where(u=>Call("Machines","Of",b,u)!=null).OrderBy(u=>u.Id).ToArray();
                        var cc=units.Count(u=>(int)Call("Frames","Model",b,u)==2);
                        Must(b.Difficulty==level&&For(b)==news,"difficulty or news");
                        Must(units.Length==(int)Call("HivePatrol","Count",i,level)+node.Extra+(int)T("HiveNews").GetMethod("Extra",inst)!.Invoke(news,new object[]{i})!,"posts "+units.Length);
                        Must(units.Select(u=>u.Pos).Distinct().Count()==units.Length&&b.PlacementFallbacks==0,"occupancy");
                        if(node.Extra==1){
                            int model=new[]{0,1,3}[Array.IndexOf(order,i)];
                            var last=rs.Placement.People.Last().Pos;
                            var sentry=b.UnitAt(last);
                            Must(sentry!=null&&(int)Call("Frames","Model",b,sentry)==model,"wrong alert model");
                        }
                        if(news==None){
                            counts[i]=units.Length;cal[i]=cc;
                            ranges[i]=units.Select(u=>u.VisionCells).ToArray();
                            moves[i]=units.Select(u=>u.MoveCells).ToArray();
                        }
                        if(Array.IndexOf(All,news)==1)Must(units.Select(u=>u.VisionCells).SequenceEqual(ranges[i].Select(v=>Math.Max(1,v-1))),"vision");
                        if(Array.IndexOf(All,news)==2)Must(units.All(u=>Flag(Call("Machines","Of",b,u),"Alerted")&&Flag(Call("Machines","Of",b,u),"HasClue")&&u.Mood==Mood.Hostile),"search");
                        if(Array.IndexOf(All,news)==3)Must(cc==cal[i]+1&&units.Length==counts[i]+1,"extra calibrator");
                        if(Array.IndexOf(All,news)==4)Must(units.Select(u=>u.MoveCells).SequenceEqual(moves[i].Select(v=>Math.Max(1,v-1))),"movement");
                        if(Array.IndexOf(All,news)==5&&i==3){
                            if(pct==0)Must(units.All(u=>(int)Call("Frames","Model",b,u)==0),"cold default");
                            if(pct==100)Must(cc==units.Length,"cold challenge");
                        }
                        var replay=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs)),cfg,8440);
                        Must(replay.StateFingerprint()==b.StateFingerprint()&&For(replay)==news,"replay");
                        node.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(b.Remember(null),RecCodec.Memory),RecCodec.Memory);
                        var back=new Battle(Make(),cfg,8441);
                        Must(back.Units.Count(u=>Call("Machines","Of",back,u)!=null)==units.Length,"return count");
                        Must(back.Units.Count(u=>Call("Machines","Of",back,u)!=null&&(int)Call("Frames","Model",back,u)==2)==cc,"return models");
                        foreach(var unit in units){
                            var restored=back.Find(unit.Id);
                            Must(restored!=null&&restored.VisionCells==unit.VisionCells&&restored.MoveCells==unit.MoveCells,"return stats");
                        }
                        if(node.Extra>0){
                            var id=b.UnitAt(rs.Placement.People.Last().Pos).Id;
                            node.Memory.GoneUnits.Add(id);
                            var revisit=new Battle(Make(),cfg,8442);
                            Must(revisit.Units.All(u=>u.Id!=id)&&revisit.Units.Count(u=>Call("Machines","Of",revisit,u)!=null)==units.Length-1,"dead sentry returned");
                        }
                        total++;
                    }
                    yield return "alert="+visit+" "+map.Id+" difficulty="+d+" replace="+pct+" news="+Array.IndexOf(All,news)+" rooms=7";
                }
            }
            yield return "PASS rooms="+total+" replay="+total+" returns="+total;
        }
    foreach(var line in CheckNews())Console.WriteLine("[NewsTrial] "+line);
    if(Environment.GetEnvironmentVariable("NRD_NEWS_ONLY")=="1")return;
    var cfg=new RulesConfig();
    var director=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
    void Set(string name,object value)=>T("Director").GetField(name,inst)!.SetValue(director,value);
    // No Unity session in this test host. Exercise the full request path only where it must return early.
    Set("connected",true);
    Set("liveHive",true);
    bool CanRequest(Battle battle)=>(bool)T("Director").GetMethod("CanUseLiveCards",inst)!.Invoke(director,new object[]{battle})!;
    bool Deferred(Battle battle)=>(bool)T("Director").GetMethod("StartHiveJob",inst)!.Invoke(director,new object[]{battle,BattleAction.EndTurn()})!;
    var site=(SiteDef)T("HiveSite").GetField("Site",stat)!.GetValue(null)!;
    Need(Sites.ById(site.Id)==site && site.Name=="改造体据点" && Sites.NameOf(site.Id)==site.Name,"site lookup");
    Need(site.Id=="local.rat_director.hive09" && site.Maps.Select(m=>m.Id).SequenceEqual(new[]{"district09","district09b"}) &&
        site.Maps.Select(m=>m.Name).SequenceEqual(new[]{"环形分拣区","地下输送环"}),"route map titles");
    Need(site.Groups.Select(g=>g.Name).SequenceEqual(new[]{"冷凝管廊","卸货月台","封存货栈","医材冷库","分拣转盘","静音机房","母机中枢"}),"seven room names");
    // Substitute only Unity's sprite load. Exercise the real card and NightRun.Art cache.
    var loadArt=T("DistrictArt").GetMethod("Load",stat)!;
    var mockArt=typeof(Probe).GetMethod("LoadCardArt")!;
    harmony.Patch(loadArt,prefix:new HarmonyMethod(mockArt));
    string Picture(object c)=>(string)N("LocationCard").GetField("Picture",inst|BindingFlags.Public)!.GetValue(c)!;
    Probe.MissingArt=true;
    Need(Picture(Call("HiveSite","Card"))=="nr_card_den","missing art fallback");
    Probe.MissingArt=false;
    var siteCard=Call("HiveSite","Card");
    var artCache=(Dictionary<string,UnityEngine.Sprite>)N("Art").GetField("Cache",all)!.GetValue(null)!;
    Need(Picture(siteCard)=="nrd_card_hive" && ReferenceEquals(Probe.CardSprite,
        N("Art").GetMethod("Get",all)!.Invoke(null,new object[]{Picture(siteCard)})),"native card sprite lookup");
    // Supply tonight's list without a Unity save. Exercise the actual appended
    // card, native selection and re-selection without dispatching StartRun.
    var boardType=N("TargetBoard");
    var cardsGetter=boardType.GetProperty("Cards",all)!.GetGetMethod(true)!;
    var fakeCards=typeof(Probe).GetMethod("FixtureCards")!;
    var choose=boardType.GetMethod("DevSelect",all)!;
    var selectedIndex=boardType.GetField("_selected",all)!;
    var savedIndex=selectedIndex.GetValue(null);
    harmony.Patch(cardsGetter,prefix:new HarmonyMethod(fakeCards));
    try{
        Probe.Tonight=Array.CreateInstance(N("LocationCard"),0);
        Need(!(bool)choose.Invoke(null,new object[]{site.Id})!,"cannot select an absent hive");
        var activeDirector=T("ChallengeBridge").GetField("Active",stat)!;
        var previousDirector=activeDirector.GetValue(null);
        var cardFactory=T("HiveSite").GetMethod("Card",stat)!;
        var fault=typeof(Probe).GetMethod("CardFailure")!;
        var append=boardType.GetMethod("WithDistrict",all)!;
        activeDirector.SetValue(null,director);
        try{
            Need((bool)Call("HiveBoard","get_Enabled"),"hive enabled for failure test");
            harmony.Patch(cardFactory,prefix:new HarmonyMethod(fault));
            try{
                Probe.CardFailures=0;
                var fallback=append.Invoke(null,new object[]{Probe.Tonight});
                Need(Probe.CardFailures==1&&ReferenceEquals(fallback,Probe.Tonight),"preserve native board on failure");
            }finally{harmony.Unpatch(cardFactory,fault);}
            Need(((Array)append.Invoke(null,new object[]{Probe.Tonight})!).Length==1,"retry after card failure");
            Console.WriteLine("PASS board recovery: original deck retained on failure, next append succeeded");
        }finally{activeDirector.SetValue(null,previousDirector);}
        var extended=(Array)Call("HiveBoard","Append",Probe.Tonight);
        Need(extended.Length==1 && Probe.Tonight.Length==0 && (bool)Call("HiveBoard","Is",extended.GetValue(0)!),"appended board identity");
        Need(Picture(extended.GetValue(0)!)=="nrd_card_hive" &&
            Picture(boardType.GetMethod("ById",all)!.Invoke(null,new object[]{site.Id})!)=="nrd_card_hive",
            "appended and restored card picture");
        Need(!artCache.ContainsKey("nr_card_den"),"base card cache untouched");
        Console.WriteLine("PASS Hive card 518x294, native art cache, board append, ById, fallback");
        Probe.Tonight=extended;
        Need((bool)choose.Invoke(null,new object[]{site.Id})! && (bool)Call("HiveBoard","Is",boardType.GetProperty("Selected",all)!.GetValue(null)!),"preselect appended hive");
        Need(N("GearWindow").GetMethod("PutInSlot",all)!.ReturnType==typeof(bool) &&
             N("GameBridge").GetMethod("Claim",all)!.ReturnType==typeof(GameItem) &&
             N("GameBridge").GetMethod("SpawnById",all)!.GetParameters().Length==3,"formal gear APIs");
        foreach(var type in new[]{"ExpeditionEntry","ExpeditionRequest","ExpeditionArrival","ExpeditionBoard","ExpeditionKit"})
            Need(mod.GetType("NightRunRatDirector."+type)==null,"test equipment entry present "+type);
        Console.WriteLine("PASS native board selection, missing card and gear APIs, no test kit or arrival patches");
    }finally{
        harmony.Unpatch(cardsGetter,fakeCards);
        harmony.Unpatch(loadArt,mockArt);
        artCache.Remove("nrd_card_hive");
        selectedIndex.SetValue(null,savedIndex);
        Call("HiveBoard","Reset");
    }
    // The location title comes from Sites.ById. Who is the separate personnel row.
    string CardValue(string key)=>(string)N("LocationCard").GetProperty(key,inst|BindingFlags.Public)!.GetValue(siteCard)!;
    Need(CardValue("Name")==site.Name,"target card title");
    Need(CardValue("Who")=="裂爪、寻迹者、校准者、破障者","patrol types");
    Need(CardValue("Dangers")=="中枢启动后，敌人分批增援","core reinforcements");
    Need(CardValue("Loot")=="需指挥芯片开启中枢，获取中枢物资","command chip hint on the loot row");
    bool pack=N("RunSession").GetMethod("OpenPack",all)!=null;
    var advice=pack?CardValue("Story"):((Func<string>)N("LocationCard").GetField("SuggestText",inst|BindingFlags.Public)!.GetValue(siteCard)!)();
    Need(pack?advice.Contains("分拣站")&&advice.Contains("眩晕或短路后拆解"):advice=="眩晕或短路后拆解","salvage advice");
    Console.WriteLine($"PASS Hive board: {CardValue("Name")} | {CardValue("Who")} | {CardValue("Dangers")} | {CardValue("Loot")} | {advice}");
    Need(Sites.All.Length==(pack?5:4) && Sites.All.All(x=>Sites.ById(x.Id)==x) &&
        Sites.All.Any(x=>x.Id=="nightrun.upper_storage")==pack,"base sites");
    if(Environment.GetEnvironmentVariable("HIVE_DISTRICT_ONLY")=="1"){
        DistrictTests.Run(site,cfg,siteCard);
        return;
    }
    if(Environment.GetEnvironmentVariable("HIVE_LOOT_ONLY")=="1"){ HiveLootTests.Run(mod,site,cfg);return; }
    // A native warehouse move first spots the player at (14,1). A fresh
    // preview seed made the claw hesitate while the live turn hit for 20.
    var sample=RecJson.Obj(RecJson.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(atlasPath)!,"warehouse-preview.json"))));
    var preview=typeof(Battle).GetMethod("PreviewMove",BindingFlags.Instance|BindingFlags.NonPublic)!;
    int verified=0;
    var status=RoomReplay.Run(sample,null,(step,live)=>{
        if(step==12){
            ulong rng=live.RngSig(), state=live.StateFingerprint();
            var move=BattleAction.Move(new Pos(14,1));
            for(int pass=0;pass<2;pass++){
                var sim=(Battle)preview.Invoke(live,new object[]{move})!;
                var claw=sim.Find(1);
                Need(claw.Intent.Card==CardKind.Pursue && sim.CardHitsYou(claw),"warehouse false safe");
                Need(sim.Find(2).Intent.Card==CardKind.Hesitate && !sim.CardHitsYou(sim.Find(2)),"warehouse tracker");
                Need(rng==live.RngSig() && state==live.StateFingerprint(),"preview changed live battle");
                verified++;
            }
        }
        if(step==13)Need(live.Find(1).Intent.Card==CardKind.Pursue && live.CardHitsYou(live.Find(1)),"actual pursuit");
        if(step==14)Need(live.Player.Hp==80,"actual damage");
    });
    Need(verified==2 && status.Ok && status.Matched==14,"warehouse replay "+status.Error+" "+status.FailWhat+" "+status.Actual);
    Console.WriteLine("PASS warehouse preview: two identical warnings, 14/14 steps, live HP 80");
    CoreTrial.Run(mod,site);
    HiveLootTests.Run(mod,site,cfg);
    PhaseOne.Run(mod,harmony,director,site,siteCard);
    PhaseFour.Run(mod,site); PhaseTwo.Run(mod,site); ResponseTrial.Run(mod,site); PhaseThree.Run(mod,site,harmony);
    var setupFor=N("RunSession").GetMethod("RoomSetupFor",all)!;
    var nameOf=N("RunSession").GetMethod("KindName",all)!;
    var tipOf=N("RunSession").GetMethod("CardTip",all)!;
    int rooms=0,steps=0,searches=0,replays=0,roads=0,exits=0,visits=0;
    Need(N("TargetBoard").GetMethod("Button",all)!.GetParameters().Length==10,"board signature");
    // Synthetic unmodified tapes saved by both earlier DLLs on NightRun 0.3.5.1.
    foreach(int patch in new[]{10,11})
    foreach(int dist in patch==10?new[]{2,5}:new[]{5,7}){
        var old=File.ReadAllText(Path.Combine(Path.GetDirectoryName(atlasPath)!,$"breaker084{patch}-{dist}.json"));
        var result=RoomReplay.Run(old,null);
        Need(result.Ok&&result.Matched==result.Steps&&result.Matched==5,"legacy breaker "+dist+" "+result.Error+" "+result.FailWhat);
        Console.WriteLine($"PASS 0.8.4.{patch} breaker replay distance={dist} {result.Matched}/{result.Steps}");
    }
    var atlas=Newtonsoft.Json.Linq.JArray.Parse(File.ReadAllText(atlasPath));
    var traces=new List<object>();
    int quietStarts=0;
    var quietPaths=new[]{
        new[]{new Pos(1,11),new Pos(2,8),new Pos(2,4)}, // B12, C09, C05
        new[]{new Pos(1,10)},new[]{new Pos(1,4)},new[]{new Pos(1,10)},
        new[]{new Pos(1,11)},new[]{new Pos(1,10)}
    };
    var alarms=(Array)T("Station").GetField("All",stat)!.GetValue(null)!;
    int ticks=0,yields=0,turns=0,seen=0,patrolReplays=0,observed=0,spawned=0,previewCount=0;
    T("HiveProgress").GetField("Stage",stat)!.SetValue(null,2);
    T("HiveProgress").GetField("Cap",stat)!.SetValue(null,9);
    var cycle=T("HivePatrol").GetMethod("Cycle",stat)!;
    var departing=T("HivePatrol").GetField("Departing",stat)!;
    var keysFor=N("RunSession").GetMethod("ChallengeKeysFor",all)!;
    List<string> SelectLevel(RunDifficulty requested) {
        var card=Activator.CreateInstance(N("LocationCard"))!;
        N("LocationCard").GetField("Id",inst|BindingFlags.Public)!.SetValue(card,site.Id);
        departing.SetValue(null,card);
        try {
            for(int n=0;n<3;n++) {
                var list=(List<string>)keysFor.Invoke(null,new[]{card})!;
                if(Challenge.DifficultyOf(list)==requested) return list;
                cycle.Invoke(null,null);
            }
            throw new Exception("difficulty "+requested);
        } finally {departing.SetValue(null,null);}
    }
    IEnumerable<ulong> SweepSeeds(){
        if(Environment.GetEnvironmentVariable("NRD_SWEEP")!="1"){
            for(ulong seed=1;seed<=seeds;seed++) yield return seed;
            yield break;
        }
        // Balance the first native integration suite by both maps and all three entrances.
        var counts=new int[2,3];
        for(ulong seed=1;counts.Cast<int>().Min()<10;seed++){
            Need(seed<10000,"incomplete map coverage");
            var route=Sites.Generate(site.Id,new Rng(seed),0,cfg);
            int map=Array.IndexOf(new[]{"district09","district09b"},route.MapId);
            if(counts[map,route.Entry]>=10) continue;
            counts[map,route.Entry]++;
            yield return seed;
        }
        Console.WriteLine("PASS balanced sweep 2 maps x 3 entries x 10 seeds");
    }
    if(Environment.GetEnvironmentVariable("NRD_SWEEP")=="1") seeds=60;
    int platedRooms=0;
    // Legal full sweeps from each entry, without clearing rubble or using locked shortcuts.
    bool ValidRoll(Route route,NetMove mv){
        var result=RouteNet.Roll(route,mv,RouteNet.AmbushRng(route),cfg);
        return (result.Stop<0||mv.Known.Contains(result.Stop))&&result.Segs.All(seg=>mv.Known.Contains(seg))
            &&result.Scores.All(score=>score.Bp>=0&&score.Bp<=4000)
            &&(result.Stop<0||result.Rolls.Last()<result.Scores.Last().Bp);
    }
    var ring=new[]{new[]{0,3,7,1,2,5,4,6},new[]{1,7,0,3,2,5,4,6},new[]{2,5,4,6,1,7,0,3}};
    var belt=new[]{new[]{0,3,7,5,2,1,4,6},new[]{1,4,6,0,3,7,5,2},new[]{2,5,7,3,0,1,4,6}};
    foreach(var level in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
    foreach(ulong seed in SweepSeeds()) {
        Call("HiveOptions","Decode","0,1,10,1,0,20,2,0,30,3,0",true);
        var rng=new Rng(seed);
        // The atlas below has only baseline patrols. All four actual garrison levels are exercised in CheckNews.
        var r=Sites.Generate(site.Id,rng,0,cfg);
        RoomBudget.Assign(r,level,cfg);
        Tonight.Apply(r,TonightKind.Crowded,site,cfg);
        Challenge.Apply(r,SelectLevel(level),site,cfg); Need(r.Difficulty==level,"difficulty mismatch");
        RoomGoods.Assign(r,_=>new[]{Sites.DenId},rng);
        bool plating=seed>1&&Environment.GetEnvironmentVariable("HIVE_PLATE_ROUTES")=="1";
        if(Environment.GetEnvironmentVariable("HIVE_NATIVE_ROUTES")=="1"){
            var choices=(int[])T("HiveRates").GetField("flags",stat)!.GetValue(null)!;
            choices[(int)level]=plating?2:0;
            r.ChallengeCap=Challenge.MaxPoints(site.Id,cfg);Need(r.ChallengeCap==33,"live max");
            BoxLoot.Plan(r,site.Id,0,new LootTrip(),cfg,new Rng(seed),null);
            choices[(int)level]=0;
        }
        departing.SetValue(null,siteCard);
        try { Alarms.Assign(r,cfg,rng); } finally {departing.SetValue(null,null);}
        // A change after departure must not affect this trip.
        Need((bool)Call("HiveOptions","Decode",((int)level)+",100,1,0,100,1,0,100,1,0",false),"change all profiles after departure");
        Need(r.Nodes.Count==8 && r.Core==r.Nodes[4] && r.Nodes[6].Boss && r.Nodes[7].Kind==RoomKind.Rest && r.Exits.Count==4,"route layout");
        Need(r.Tonight==TonightKind.None && r.Nodes.All(x=>x.Alarm==null && x.Extra==0),"spawn source");
        Need(RouteNet.Options(r,cfg).SequenceEqual(new[]{r.Entry}),"first choices");
        Need(RouteNet.ExitHere(r)<0 && r.Exits.All(e=>RouteNet.ExitMove(r,e.Index,cfg).Path==null),"early exit");
        Need(SiteLoot.For(Sites.DenId)!=null,"loot");
        RoomSetup Setup(RouteNode n,bool done) => (RoomSetup)setupFor.Invoke(null,new object[]{r,n,new NightRun.Rules.Loadout(),done})!;
        foreach(var index in (r.MapId=="district09"?ring:belt)[r.Entry]){
            var n=r.Nodes[index];
            string label=(string)nameOf.Invoke(null,new object[]{n})!;
            var tip=(string)tipOf.Invoke(null,new object[]{r,n})!;
            Need(label.Contains("·") && tip.Contains(label),"label missing "+label);
            Need(r.RubbleGate(n)==null && RouteNet.Options(r,cfg).Contains(index),"unreachable "+label);
            var travel=RouteNet.Move(r,index,cfg);
            Need(travel.Path!=null && ValidRoll(r,travel),"encounter "+label);
            roads+=travel.Known.Count;
            r.Enter(n);
            if(index==7){
                Need(label=="休整·废弃维护站" && n.Layout==null && n.Boxes==null && !n.Done,"maintenance stop");
                n.Done=true;
                continue;
            }
            var rs=Setup(n,false);
            if(seed==1)PhaseFive.Return(mod,cfg,n,()=>Setup(n,n.Done),index,level);
            Need(rs.SiteId==site.Id && !rs.Boss && rs.Difficulty==level,"setup");
            Need(rs.Private==(index==2||index==3) && rs.Dark==(index==0||index==5),"room rules");
            var def=atlas[index]!;
            var rows=def["rows"]!.ToObject<string[]>()!;
            int count=new[]{3,4,3,4,5,4,6}[index]+(int)level;
            var slots=def["slots"]!.Take(count).ToArray();
            var tracks=slots.Select(x=>x["coords"]!.Select(p=>new Pos((int)p[0]!, (int)p[1]!)).ToArray()).ToArray();
            var start=slots.Select(x=>(int)x["start"]!).ToArray();
            var tag=$"{level} {label} seed={seed}";
            Need(rs.Map.Select(x=>x.Replace('t','.')).SequenceEqual(rows)&&rows.SequenceEqual(n.Layout.Map),"grid "+tag);
            Need(rs.Objective==(index==1||index==4?RoomObjective.Clear:index==0||index==5?RoomObjective.Sneak:RoomObjective.Fetch),"objective "+tag);
            if(index<6)foreach(bool armed in new[]{false,true}){
                var opening=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                var station=alarms.GetValue(index)!;
                var bell=(Pos)station.GetType().GetField("Bell",inst)!.GetValue(station)!;
                opening.Alarm=armed?new RoomAlarm{Cell=bell,State=AlarmState.Armed}:null;
                var board=new Battle(opening,cfg,seed){RecordEvents=true};
                var openingRec=RoomRecorder.Start(board,opening,seed,null);
                var labelStart=tag+" alarm="+armed;
                Need(board.AlarmBlocks(bell)==armed,"start alarm "+labelStart);
                foreach(var p in quietPaths[index]){
                    Need(board.Round==1 && openingRec.Apply(board,BattleAction.Move(p)) && board.Player.Pos==p,
                        "opening move "+p+" "+labelStart);
                    Need(board.Stats.Spotted==0,"seen while moving "+labelStart);
                }
                if(board.Round==1)Need(openingRec.Apply(board,BattleAction.EndTurn()),"opening turn "+labelStart);
                Need(board.Round==2 && board.Stats.Spotted==0 && board.Units.All(u=>u.IsAlly||u.Mood==Mood.Unaware),
                    "seen after opening "+labelStart);
                var review=RoomReplay.Run(openingRec.Finish(board,null),null);
                Need(!openingRec.Broken&&review.Ok&&review.Steps==review.Matched,"opening replay "+labelStart);
                quietStarts++;
            }
            var sim=new Battle(rs,cfg,seed);
            if(!checkedPlayback)EntryCase(r,n,sim);
            var enemies=sim.Units.Where(x=>!x.IsAlly).ToArray();
            if(plating){
                foreach(var enemy in enemies)PlateTests.CheckKit(enemy,(int)level,(int)Call("Frames","Model",sim,enemy));
                platedRooms++;
            }else Need(enemies.All(e=>e.Kit==null),"no plate when disabled");
            if(seed==1) {
                OpeningCase(sim,index,(int)level,seed,tag);
                var edge=tracks.Where(p=>p.Length>1).SelectMany(p=>p).OrderByDescending(p=>p.Y).First();
                CameraCase(sim,enemies.OrderByDescending(u=>u.Pos.Y).First(),edge,true);
                Edges(new Battle(Setup(n,false),cfg,seed),tag);
                var controlSetup=Setup(n,false);controlSetup.SiteId=Sites.DenId;
                var control=new Battle(controlSetup,cfg,seed);
                PanelCase(control,false);
                CameraCase(control,control.Units.Where(u=>!u.IsAlly).OrderByDescending(u=>u.Pos.Y).First(),edge,false);
            }
            int walkers=tracks.Count(path=>path.Length>1);
            Need(enemies.Length==count && enemies.All(u=>u.Def==EnemyDefs.Thief && u.Brain==EnemyDefs.Thief.Brain && !u.FeelsPain && u.Pain==0 && u.Mood==Mood.Unaware) &&
                sim.PlacementFallbacks==0 && !sim.ObjectiveDone && sim.HasExit && !sim.Boss && sim.Reinforcements==0,"initial "+tag);
            Need(tip.Contains($"巡逻 {walkers} 人 · 原地观察 {count-walkers} 人"),"difficulty tip "+tag);
            var units=tracks.Select((path,k)=>enemies.Single(x=>x.Pos==path[start[k]])).ToArray();
            int Skin(Battle battle,int id)=>(int)Call("Frames","SkinOf",battle,id);
            if(seed==1) {
                var encoded=RecCodec.EncodeSetup(rs);
                Need(encoded.Contains("NRD083"),"setup recording "+tag);
                var replaySetup=RecCodec.DecodeSetup(encoded);
                var setupClone=new Battle(replaySetup,cfg,seed);
                var pre=sim.Clone(88);
                var expected=(int[])Call("Frames","Draw",r.Seed,index,(int)level,Call("HiveOptions","Default"),-1);
                for(int j=0;j<count;j++){
                    var uid=units[j].Id;
                    int model=Skin(sim,uid);
                    Need(model==expected[j] && model==Skin(pre,uid) && model==Skin(setupClone,uid),"identity / seed / clone "+tag+" slot "+j+" got "+model+" expected "+expected[j]);
                }
            }
            var posts=units.ToDictionary(u=>u.Id,u=>u.Pos);
            var ends=new int[count];var idle=new int[count];var changed=new bool[count];
            for(int k=0;k<count;k++) {
                var path=tracks[k];var u=units[k];
                Need(path.All(p=>rows[p.Y][p.X]=='.' && sim.Grid.Walkable(p)) && path.Distinct().Count()==path.Length,"bad lane "+tag);
                Need((int)u.Facing==(int)slots[k]["face"]! && u.Trait==(path.Length==1?Trait.Look:Trait.Patrol),"role "+tag);
            }
            // Isolate native Plan/Act from the global idle alert clock and the 40-round limit.
            // The shopkeeper stays at the real entrance. Vision and tile occupancy still apply.
            var frames=new List<int[][]>();
            int[][] Frame()=>units.Select(x=>new[]{x.Pos.X,x.Pos.Y,(int)x.Facing}).ToArray();
            frames.Add(Frame()); int waits=0;
            for(int round=0;round<60;round++) {
                var claims=new HashSet<int>();
                foreach(var u in units) u.Brain.Plan(sim,u,claims);
                foreach(var u in enemies) {
                    int k=Array.IndexOf(units,u);
                    var path=tracks[k];int old=Array.IndexOf(path,u.Pos);
                    var face=u.Facing;var before=u.Pos;
                    sim.NextVision(u,out var next,out var facing);
                    u.Brain.Act(sim,u);
                    Need(u.Pos==next && u.Facing==facing,"preview "+tag+" "+k);
                    previewCount++;
                    Need(u.Mood==Mood.Unaware && sim.Stats.Spotted==0,$"seen {tag} turn={round} unit={k} at={u.Pos}");
                    int now=Array.IndexOf(path,u.Pos);
                    Need(now>=0 && Math.Abs(now-old)<=cfg.PatrolCells && sim.Grid.Walkable(u.Pos) && sim.Units.Count(x=>x.Pos==u.Pos)==1,"off path / collision "+tag);
                    if(path.Length==1) {
                        Need(u.Pos==before && (u.Facing==face || (int)u.Facing==((int)face+1)%4),"observer "+tag);
                        changed[k]|=u.Facing!=face;
                    } else {
                        int dir=u.PatrolIndex==1?1:-1;
                        int limit=Math.Min(cfg.PatrolCells,dir>0?path.Length-1-old:old);
                        Need((now-old)*dir>=0,"wrong way "+tag);
                        if(Math.Abs(now-old)<limit) {
                            Need(sim.IsOccupied(path[now+dir]),"short move "+tag);
                            waits++;
                        }
                        idle[k]=now==old?idle[k]+1:0;
                        Need(idle[k]<3,"jam "+tag);
                        if(now==0)ends[k]|=1;
                        if(now==path.Length-1)ends[k]|=2;
                    }
                }
                sim.Round++;ticks++;frames.Add(Frame());
            }
            for(int k=0;k<count;k++) Need(tracks[k].Length==1?changed[k]:ends[k]==3,"missing turn / end "+tag+" "+k);
            yields+=waits;spawned+=count;observed+=count-walkers;
            if(seed==1){
                var previous=n.Memory;
                n.Memory=sim.Remember(null);
                n.Memory=RecCodec.Decode<RoomMemory>(RecCodec.Encode(n.Memory,RecCodec.Memory),RecCodec.Memory);
                var re=RecCodec.DecodeSetup(RecCodec.EncodeSetup(Setup(n,true)));
                var back=new Battle(re,cfg,seed+400);
                foreach(var unit in units) {
                    var restored=back.Units.Single(x=>x.Id==unit.Id);
                    Need(Skin(back,unit.Id)==Skin(sim,unit.Id)&&unit.Pos==restored.Pos&&unit.Facing==restored.Facing&&unit.PatrolIndex==restored.PatrolIndex,"revisit state "+tag+" "+unit.Id);
                }
                n.Memory.GoneUnits.Add(units[0].Id);
                var reduced=new Battle(Setup(n,true),cfg,seed+500);
                Need(reduced.Units.All(x=>x.Id!=units[0].Id)&&units.Skip(1).All(x=>Skin(reduced,x.Id)==Skin(sim,x.Id)),"removed identity "+tag);
                n.Memory=new RoomMemory();
                var legacy=new Battle(Setup(n,true),cfg,seed);
                Need(legacy.Units.All(x=>Skin(legacy,x.Id)==-1),"no legacy reroll");
                n.Memory=previous;
            }
            if(seed<=3) traces.Add(new {seed,index,level=(int)level,frames,waits});
            // Default rule clock, normal actions, full recording, no forced AI outcome.
            var liveSetup=Setup(n,false);
            var live=new Battle(liveSetup,cfg,seed){RecordEvents=true};
            if(seed==1){
                var station=(int)Call("DistrictArt","StationOf",live);
                Need(station==index && (string)Call("DistrictArt","Theme",station)==(index==6?"c":"b"),"art group "+tag);
                var paint=(Dictionary<string,byte[]>)T("StationPaint").GetField("Panels",stat)!.GetValue(null)!;
                var layer=paint[new[]{"duct","dock","shelves","cryo","rotor","relay","heart"}[index]];
                var cells=string.Concat(rows);
                int max=(int)T("StationPaint").GetField("Count",stat)!.GetRawConstantValue()!;
                Need(cells.Length==layer.Length,"art size "+tag);
                for(int z=0;z<cells.Length;z++){
                    bool terminal=index==6&&z/23==7&&z%23>=10&&z%23<=12;
                    Need((layer[z]>0)==(cells[z]=='#') && (terminal?layer[z]==255:layer[z]<=max),"panel "+z+" "+tag);
                }
                if(index==6){
                    string? Prompt(params bool[] args)=>(string?)Call("ChipConsole","Prompt",args.Cast<object>().ToArray());
                    Need(Prompt(false,false,false,true,true)==null && Prompt(false,false,true,true,true)=="左键点击终端装入芯片"&&
                         Prompt(false,false,true,true,false)=="缺少指挥芯片" && Prompt(false,false,true,false,true)=="行动点不足"&&
                         Prompt(true,true,true,true,false)=="中枢已启动"&&Prompt(true,false,true,true,false)==null,"terminal states");
                }
                Console.WriteLine($"PASS Art {index} {level} paint={layer.Length} walls={layer.Count(v=>v>0)}");
            }


            var film=RoomRecorder.Start(live,liveSetup,seed,null);
            Need(!CanRequest(live) && !Deferred(live),"AI before detection "+tag);
            for(int j=0;j<8;j++) {
                Need(film.Apply(live,BattleAction.EndTurn()) && !film.Broken,"idle "+tag);
                Need(live.Stats.Spotted==0 && live.Units.All(u=>u.IsAlly || u.Mood==Mood.Unaware),"unsafe entrance "+tag+" "+j);
                turns++;
            }
            for(int j=0;j<24 && !live.IsOver && live.Stats.Spotted==0;j++){
                var goal=live.Units.Where(u=>!u.IsAlly).OrderBy(u=>live.Grid.Distance(live.Player.Pos,u.Pos)).First().Pos;
                var q=new Queue<Pos>();var prev=new Dictionary<Pos,Pos>();var from=live.Player.Pos;
                prev[from]=from;q.Enqueue(from);Pos target=from;
                while(q.Count>0) {
                    var cur=q.Dequeue();
                    if(live.Grid.Adjacent(cur,goal)){target=cur;break;}
                    foreach(var delta in live.Grid.Steps) {
                        var at=cur+delta;
                        if(live.Grid.Walkable(at)&&!live.IsOccupied(at)&&!prev.ContainsKey(at)){prev[at]=cur;q.Enqueue(at);}
                    }
                }
                while(target!=from && prev[target]!=from)target=prev[target];
                var action=BattleAction.Move(target);
                if(target==from || !live.CanApply(action,out _))action=BattleAction.EndTurn();
                Need(film.Apply(live,action) && !film.Broken,"approach "+tag);
                Call("HiveCommand","Allows",live);
            }
            Need(live.Stats.Spotted>0,"no detection on approach "+tag);
            seen++;
            for(int j=0;j<3 && !live.IsOver;j++){
                Need(film.Apply(live,BattleAction.EndTurn()) && !film.Broken,"after detection "+tag);
                Call("HiveCommand","Allows",live);
            }
            var playback=RoomReplay.Run(film.Finish(live,null),null);
            Need(playback.Ok && playback.Steps==playback.Matched && playback.Steps>=8,"patrol playback "+tag+" "+playback.FailWhat+" "+playback.Error);
            patrolReplays++;
            if(seed==1) Console.WriteLine($"PASS {tag} patrol={walkers} look={count-walkers} yield={waits} spotted={live.Stats.Spotted}");
            // Rebuild from native room memory. A removed thief must stay gone
            // without shifting other identities, posts or patrol endpoints.
            for(int removed=1;removed<=count;removed+=count-1) {
                var resume=Setup(n,false);
                resume.Memory=new RoomMemory();
                resume.Memory.GoneUnits=new HashSet<int>(enemies.Take(removed).Select(u=>u.Id));
                var revisit=new Battle(resume,cfg,seed);
                var remaining=revisit.Units.Where(u=>!u.IsAlly && !u.Down && !u.Escaped).ToArray();
                Need(remaining.Length==count-removed && remaining.All(u=>enemies.Skip(removed).Any(old=>old.Id==u.Id && posts[old.Id]==u.Pos && old.Trait==u.Trait)),"respawn "+tag);
                if(rs.Objective==RoomObjective.Clear)
                    Need(revisit.ObjectiveDone==(removed==count),"clear condition "+tag);
            }
            // Separately test objectives, exits, return visits and subtitle gating after clearing.
            RoomSetup Empty(bool revisiting) {
                var empty=Setup(n,revisiting);
                empty.Map=n.Layout.Map;empty.Placement=null;
                if(empty.Objective==RoomObjective.Clear)empty.Objective=RoomObjective.Sneak;
                return empty;
            }
            rs=Empty(false);
            // The empty-room traversal starts after the timed defense, which is tested independently.
            if(index==6){rs.Memory=new RoomMemory();rs.Memory.SearchedContainers.Add(-821);}
            var b=new Battle(rs,cfg,seed){RecordEvents=true};
            Need(b.Units.Count==1 && b.Units[0].IsAlly && b.Reinforcements==0 && b.HasExit && b.Holes.Count==0,"unexpected spawn");
            Need(!b.ObjectiveDone && !b.BossCleared && !(bool)Call("HiveSite","Is",b),"empty auto win or live director");
            Need(!(bool)Call("HiveCommand","Allows",b),"quiet room allowed command");
            if(seed==1){
                // Only mutate a disposable battle, never a generated room or a recording.
                var test=new Battle(Empty(false),cfg,seed);
                bool Allowed() => (bool)Call("HiveCommand","Allows",test);
                Need(!Allowed() && !Deferred(test),"offline only "+label);
                string? Cue(bool end) => (string?)Call("HiveCommand","AfterAction",test,end);
                bool stealth=index!=1 && index!=4;
                var line=Cue(false);
                Need((line!=null)==stealth && Cue(true)==null,"arrival/cooldown "+label);
                test.Round+=3;
                Need(Cue(true)==null,"early repeat "+label);
                test.Round++;
                var second=Cue(true);
                Need((second!=null)==stealth && (second==null || second!=line),"second line "+label);
                var actor=new Unit{Id=75,Kind=EnemyDefs.Thief.Kind,Hp=10,MaxHp=10,Mood=Mood.Unaware};
                test.Units.Add(actor);
                Need(!Allowed(),"unaware "+label);
                actor.Mood=Mood.Challenging;
                actor.SawYou=true;
                test.Stats.Spotted++;
                Need(!Allowed() && !Deferred(test),"challenge "+label);
                typeof(Battle).GetMethod("BecomeHostile",inst|BindingFlags.Public)!.Invoke(test,new object[]{actor});
                Need(Allowed()==stealth && Allowed()==stealth && Cue(true)==null,"exposure "+label);
                Need(!CanRequest(b),"different room "+label);
                Set("liveHive",false);
                Need(!CanRequest(test),"opt out "+label);
                Set("liveHive",true);
                Set("connected",false);
                Need(!CanRequest(test),"offline "+label);
                Set("connected",true);
                actor.Mood=Mood.Unaware;
                Need(!Allowed() && !Deferred(test),"quiet again "+label);
                actor.Mood=Mood.Hostile;
                Need(!Allowed(),"stale detection "+label);
                test.Boss=true;
                Need(Allowed()==(index==6),"final battle identity "+label);
                actor.Down=true;
                Need(!Allowed(),"resolved "+label);
                var other=new Battle(Empty(false),cfg,seed);
                Need(!(bool)Call("HiveCommand","Allows",other),"state leak "+label);
            }
            int marked=b.Containers.Count(c=>c.Marked);
            Need(marked==(index==6?3:rs.Private?2:0) && n.Goods==Sites.DenId,"boxes "+label+" "+marked);
            var rec=RoomRecorder.Start(b,rs,seed,null);
            void Do(BattleAction act){
                if(!b.CanApply(act,out var reason)){
                    Need(rec.Apply(b,BattleAction.EndTurn()),"end "+label); steps++;
                    Need(b.CanApply(act,out reason),"action "+label+" "+act.Type+" "+reason);
                }
                Need(rec.Apply(b,act) && !rec.Broken,"recorder "+rec.Error);
                Need(b.Units.Count==1 && !b.Player.Down,"spawned "+label);
                Need(!CanRequest(b) && !Deferred(b),"unexpected command "+label);
                steps++;
            }
            void Walk(Pos goal,bool near){
                var g=b.Grid;
                var seen=new Dictionary<Pos,Pos>();
                var start=b.Player.Pos;
                seen.Add(start,start);
                var q=new Queue<Pos>();q.Enqueue(start);
                var dest=start;
                bool found=false;
                while(q.Count>0) {
                    var cur=q.Dequeue();
                    if(near?g.Adjacent(cur,goal):cur==goal){dest=cur;found=true;break;}
                    foreach(var p in new[]{new Pos(cur.X+1,cur.Y),new Pos(cur.X-1,cur.Y),new Pos(cur.X,cur.Y+1),new Pos(cur.X,cur.Y-1)})
                        if(g.Walkable(p)&&!b.ClosedDoorAt(p)&&!seen.ContainsKey(p)&&!b.IsOccupied(p)){seen[p]=cur;q.Enqueue(p);}
                }
                Need(found,"unreachable cell "+goal+" "+label);
                var path=new List<Pos>();
                for(var p=dest;p!=start;p=seen[p])path.Add(p);
                path.Reverse();
                int size=Math.Max(1,b.MoveCellsOf(b.Player));
                for(int i=0;i<path.Count;i+=size)Do(BattleAction.Move(path[Math.Min(i+size,path.Count)-1]));
                Need(b.Player.Pos==dest,"movement "+label);
            }
            var locked=b.Doors.Single();
            Walk(locked.Pos,true);
            if(index==6)Need(locked.Open&&!locked.Locked&&!b.CanApply(BattleAction.OpenDoor(locked.Id),out _),"completed legacy core auto-open "+tag);
            else Do(BattleAction.OpenDoor(813));
            Need(locked.Open,"unlock "+tag);
            foreach(var c in b.Containers.OrderBy(c=>c.Marked)){
                Walk(c.Pos,true);
                if(c.Marked) Need(!b.ObjectiveDone,"early fetch");
                Do(BattleAction.Search(c.Id));
                Need(c.Searched,"search");searches++;
            }
            if(marked>0) Need(b.ObjectiveDone,"fetch incomplete");
            Walk(b.Exit,false);
            Need(b.ObjectiveDone && !b.BossCleared,"goal "+label);
            Do(BattleAction.Leave());
            Need(b.IsOver,"leave");
            var tape=rec.Finish(b,null);
            Need(!tape.Contains("hive_director_v1"),"network order");
            var replay=RoomReplay.Run(tape,null);
            Need(replay.Ok&&replay.Steps==replay.Matched,"replay "+label+" "+replay.FailWhat+" "+replay.Error);
            replays++;rooms++;
            n.Done=b.ObjectiveDone;
            n.Memory=b.Remember(n.Memory);
            RouteNet.NoteRoom(n,b);
            var again=new Battle(Empty(true),cfg,seed);
            Need(again.Units.Count==1 && again.ObjectiveDone && again.Containers.All(c=>c.Searched || c.Emptied),"revisit "+label);
            visits++;

        }
        Need(r.Finished && r.Nodes.All(n=>n.Done),"completion");
        // Also backtrack when the generated sweep happened to visit only adjacent rooms.
        var returnTrip=RouteNet.Move(r,r.Entry,cfg);
        Need(returnTrip.Path!=null && returnTrip.Known.Count>0 && ValidRoll(r,returnTrip),"surveyed return");
        roads+=returnTrip.Known.Count;
        r.Enter(r.Nodes[r.Entry]);
        for(int i=0;i<r.Exits.Count;i++){
            var travel=RouteNet.ExitMove(r,i,cfg);
            Need(travel.Path!=null && ValidRoll(r,travel),"exit path");
            r.Enter(r.Nodes[r.Exits[i].Room]);
            Need(RouteNet.ExitHere(r)==i,"extraction");
            exits++;
        }
    }
    Console.WriteLine($"Edge scenes={edgeRooms} frames={edgeFrames} fit={autoFrames} manual={manualFrames} cellChecks={cellHits} clippedTop={missedTop} clippedBottom={missedBottom} blocked={blocked}");
    Need(quietStarts==36*(int)seeds,"stealth coverage");
    Need(checkedPlayback,"No playback exercised after registration");
    Console.WriteLine($"PASS silent starts and replays={quietStarts} six maps, three tiers, alarm off/on");
    Need(edgeRooms==21&&autoFrames>0&&manualFrames>0&&cellHits>0&&missedTop+missedBottom+blocked==0,"movement region covered");
    Need(panelChecks==42&&dragChecks>0&&noApChecks>0,"panel coverage"); Console.WriteLine($"PASS panels={panelChecks} nativePan={dragChecks} lastAP={noApChecks}");
    Need(openingChecks==7*3*4,"opening coverage"); Console.WriteLine($"PASS opening formal/trial pairs={openingChecks}");
    Need(cameraChecks==42,"camera coverage"); Console.WriteLine($"PASS camera scenes={cameraChecks}");
    Need(exits==12*(int)seeds && visits==rooms && rooms==21*(int)seeds && replays==rooms && roads>0,"coverage");
    if(output!="-") File.WriteAllText(output,Newtonsoft.Json.JsonConvert.SerializeObject(traces));
    Need(patrolReplays==rooms && seen>0,"patrol coverage");
    Console.WriteLine($"PASS Native thieves={spawned} observers={observed} patrols={spawned-observed} isolatedRounds={ticks} previews={previewCount} yields={yields} entranceTurns={turns} approachSpotted={seen} liveReplays={patrolReplays}");
    if(platedRooms>0)Console.WriteLine($"PASS plated route rooms={platedRooms} native equipment with mid-route switch disabled");
    DistrictTests.Run(site,cfg,siteCard);
    Console.WriteLine($"PASS Hive command cases=21 layouts=7 routes={seeds*3} rooms={rooms} replays={replays} searches={searches} actions={steps} revisits={visits} knownSegments={roads} exits={exits}");
}
public static class Probe {
    public static int CardFailures;
    public static void CardFailure(){CardFailures++;throw new InvalidOperationException("Injected card failure");}
    public sealed class ReachedExitSpawn : Exception{
        public readonly List<string> Ids;
        public ReachedExitSpawn(List<string> ids){Ids=ids;}
    }
    public static void ExitSpawn(List<string> __0)=>throw new ReachedExitSpawn(__0);

    public sealed class ReachedRoadToll : Exception{}
    public static void RoadToll()=>throw new ReachedRoadToll();
    public static int Day;
    public static readonly Dictionary<string,int> Values=new();
    public static bool Today(ref int __result){__result=Day;return false;}
    public static bool AlertRead(string __1,int __2,ref int __result){__result=Values.GetValueOrDefault(__1,__2);return false;}
    public static bool AlertWrite(string __1,int __2){Values[__1]=__2;return false;}
    public static bool FakeSprites(ref bool __result){__result=true;return false;}
    public static int Repaints;
    public static void Repaint()=>Repaints++;
    public static IEnumerable<CodeInstruction> CountRepaints(IEnumerable<CodeInstruction> code){
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,typeof(Probe).GetMethod("Repaint"));
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    public static IEnumerable<CodeInstruction> NoScene(IEnumerable<CodeInstruction> code) {
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    public static bool MissingArt;
    public static readonly UnityEngine.Sprite CardSprite=(UnityEngine.Sprite)
        System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UnityEngine.Sprite));
    public static bool LoadCardArt(string __0,int __1,int __2,ref UnityEngine.Sprite __result) {
        if(MissingArt || __0!="nrd_card_hive" || __1!=518 || __2!=294)
            throw new InvalidOperationException("Unavailable card illustration");
        __result=CardSprite;
        return false;
    }
    public static Array Tonight=null!;
    public static bool FixtureCards(ref object __result){__result=Tonight;return false;}
    public static object NewCard(string name,object[] args) {
        if(name!="NightRun.LocationCard" || args.Length!=0)throw new Exception(name);
        return Activator.CreateInstance(typeof(Battle).Assembly.GetType(name,true)!)!;
    }

    public static void SetCard(object card,string field,object value) =>
        card.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!.SetValue(card,value);
    public static IEnumerable<CodeInstruction> OfflineCard(IEnumerable<CodeInstruction> code) {
        foreach(var op in code) {
            if(op.operand is MethodInfo method && method.DeclaringType?.Name=="ModReflect") {
                if(method.Name=="New") op.operand=typeof(Probe).GetMethod("NewCard");
                if(method.Name=="Set") op.operand=typeof(Probe).GetMethod("SetCard");
            }
            yield return op;
        }
    }
    public static IEnumerable<CodeInstruction> NoUnityClock(IEnumerable<CodeInstruction> code) {
        foreach(var op in code) {
            if(op.operand is MethodInfo m && m.Name=="get_unscaledTime" && m.DeclaringType?.FullName=="UnityEngine.Time"){
                op.opcode=System.Reflection.Emit.OpCodes.Ldc_R4; op.operand=0f;
            }
            yield return op;
        }
    }

    public static IEnumerable<CodeInstruction> CameraTail(IEnumerable<CodeInstruction> code) {
        var ops=code.ToList();
        int i=ops.FindIndex(op=>op.operand is MethodInfo m && m.Name=="EnsureVisible");
        if(i<3 || ops[i-3].operand is not FieldInfo b || b.Name!="_b")
            throw new Exception("Native camera tail changed");
        var view=b.DeclaringType!;
        var stat=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldc_I4_0);
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Stsfld,view.GetField("_playing",stat)!);
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldsfld,view.GetField("_queue",stat)!);
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Callvirt,typeof(List<BattleEvent>).GetMethod("Clear")!);
        for(int j=i-3;j<=i;j++)yield return new CodeInstruction(ops[j].opcode,ops[j].operand);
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
    public static bool Mute()=>false;
}
