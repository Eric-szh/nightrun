using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NightRun.Rules;

// Native recorded actions in one room. Stand in for Unity's item creation,
// ground grid and backpack, keeping real item tags and card payment logic.
public static class VaultFlow {
    // Keep only a short, in-memory excerpt from the real ProbeLog. Never flush it to disk.
    public static bool Capture;
    static readonly Type LogType=typeof(Battle).Assembly.GetType("NightRun.ProbeLog",true)!;
    static readonly Action<string> Emit=AccessTools.Method(LogType,"Line").CreateDelegate<Action<string>>();
    static System.Text.StringBuilder Buffer=>(System.Text.StringBuilder)AccessTools.Field(LogType,"Buffer").GetValue(null)!;
    static string[] Lines(int start)=>Buffer.ToString(start,Buffer.Length-start)
        .Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Substring(14)).ToArray();
    public static int StartLog(){Capture=true;return Buffer.Length;}
    public static string[] FinishLog(int start){
        Capture=false;
        try{return Lines(start);}
        finally{Buffer.Length=start;}
    }
    public static void CheckAlarm(Battle room,Action ring){
        var current=AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.RunSession"),"_battle");
        var display=AccessTools.Field(typeof(Battle).Assembly.GetType("NightRun.BattleView"),"_b");
        var old=current.GetValue(null);var shown=display.GetValue(null);
        int before=room.Units.Count,mark=StartLog();
        string[] entries;
        try{current.SetValue(null,room);display.SetValue(null,room);ring();}
        finally{current.SetValue(null,old);display.SetValue(null,shown);entries=FinishLog(mark);}
        int arrived=room.Units.Count-before;
        Need(arrived>0&&entries.Where(x=>x.StartsWith("[警报]")).SequenceEqual(new[]{
            $"[警报] 增援抵达 {arrived} 人"}),"actual alarm arrivals "+string.Join(" / ",entries));
    }
    public static bool SkipDebug()=>false;
    public static void CheckTransfer(Assembly mod,Harmony harmony,GameItem part){
        var type=mod.GetType("NightRunRatDirector.InventoryTransfer",true)!;
        var write=AccessTools.Method(type,"Write");
        var skip=typeof(VaultFlow).GetMethod(nameof(SkipDebug))!;
        var game=EmporiumEntry.Instance;
        var old=game.afterhourInventory;
        CardFixture.Pocket(part);
        var target=(SlotMarker)RuntimeHelpers.GetUninitializedObject(typeof(SlotMarker));
        target.item=part;
        target.inventory=game.afterhourInventory=(GameGridInventory)RuntimeHelpers.GetUninitializedObject(typeof(GameGridInventory));
        harmony.Patch(write,prefix:new HarmonyMethod(skip));
        int mark=StartLog();
        string[] entries;
        try{
            foreach(int phase in new[]{0,1,2}){
                var op=AccessTools.Method(type,"Begin").Invoke(null,new object?[]{null,part,1});
                Need(op!=null,"transfer begin");
                if(phase>0)AccessTools.Method(type,"Accepted").Invoke(null,new object[]{target,1});
                AccessTools.Method(type,"Finish").Invoke(op,new object?[]{phase==1?new Exception("cancel"):null});
            }
        }finally{
            entries=FinishLog(mark);game.afterhourInventory=old;
            harmony.Unpatch(write,skip);
        }
        Need(entries.SequenceEqual(new[]{"[库存] scrap_metal 从其他容器移至地面×1"}),"successful transfer only "+string.Join(" / ",entries));
        Console.WriteLine("PASS native log inventory transfer, ignored failed and empty moves");
    }
    public static void CheckNativeLog(Assembly mod,Battle b,RouteNode node){
        var session=typeof(Battle).Assembly.GetType("NightRun.RunSession",true)!;
        var view=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!;
        var current=AccessTools.Field(session,"_battle");var location=AccessTools.Field(session,"_node");
        var display=AccessTools.Field(view,"_b");
        var old=current.GetValue(null);var oldNode=location.GetValue(null);var oldView=display.GetValue(null);
        var playback=AccessTools.Field(mod.GetType("NightRunRatDirector.HiveStrip"),"Playback");
        var saved=playback.GetValue(null);
        int start=Buffer.Length;
        try{
            current.SetValue(null,b);location.SetValue(null,node);display.SetValue(null,b);
            Capture=true;
            var stop=AccessTools.Method(mod.GetType("NightRunRatDirector.HiveDistrict"),"Find").Invoke(null,new object[]{node})!;
            var group=(LayoutGroup)AccessTools.Field(stop.GetType(),"Group").GetValue(stop)!;
            string room=$"[房间] #{node.Id} {AccessTools.Field(stop.GetType(),"Label").GetValue(stop)} 种子 7 布局 ? 难度 {b.Difficulty} 挑战 无 戒备 0";
            string other="[房间] #99 普通 种子 7 布局 ? 难度 Normal 挑战 无 戒备 0";
            string plain="[战斗] 你移动到 (1,2)";
            var fingerprint=b.StateFingerprint();var rng=b.RngSig();
            Emit(room);Emit(other);Emit(plain);
            var lines=Lines(start);
            Need(lines.SequenceEqual(new[]{room.Replace("布局 ?","布局 "+group.Slug),other,plain}),
                "native room layout must use existing field only: "+string.Join(" / ",lines));
            int cursor=Buffer.Length;
            var log=AccessTools.Method(view,"LogEnemies");
            log.Invoke(null,null);
            var enemy=Lines(cursor);
            Need(enemy.All(x=>!x.StartsWith("[敌情] thief#")),"raw thief identity in district");
            Need(enemy.Length>1,"empty enemy log");
            var salvage=AccessTools.Method(mod.GetType("NightRunRatDirector.Salvage"),"For").Invoke(null,new object[]{b});
            int damaged=salvage==null?-1:(int)AccessTools.Field(salvage.GetType(),"Chassis").GetValue(salvage)!;
            foreach(var u in b.Units.Where(u=>!u.IsAlly && u.Kind=="thief")){
                var raw="[敌情] "+b.EnemyLogLine(u);
                string suffix=raw.Substring("[敌情] thief".Length);
                string model=u.Id==damaged?"改造体·残损巡守":
                    (string)AccessTools.Method(mod.GetType("NightRunRatDirector.Frames"),"NameOf").Invoke(null,new object[]{b,u})!;
                Need(enemy.Count(x=>x=="[敌情] "+model+suffix)==1,"changed native fields or duplicate "+raw);
                int mark=Buffer.Length;
                Emit($"[敌情] thief#{u.Id} (5,6) 倒下");
                Emit($"[战斗] 位置：你 (2,3)，小偷{u.Id} (5,6) Unaware None");
                Need(Lines(mark).SequenceEqual(new[]{$"[敌情] {model}#{u.Id} (5,6) 倒下",
                    $"[战斗] 位置：你 (2,3)，{model}{u.Id} (5,6) Unaware None"}),"down or position "+model);
            }
            cursor=Buffer.Length;
            log.Invoke(null,null);
            Need(Buffer.Length==cursor,"native enemy deduplication");
            CheckBatch(mod,b,group.Slug,view,current,playback,enemy);
            string rawDown="[敌情] thief#1 (5,6) 倒下";
            var write=AccessTools.Method(mod.GetType("NightRunRatDirector.HiveLog"),"Write")
                .CreateDelegate<Action<Battle,string>>();
            write(b.Clone(133),"[战斗] 预测副本");
            display.SetValue(null,null);write(b,"[战斗] 旧画面");display.SetValue(null,b);
            playback.SetValue(null,1);Emit(room);Emit(rawDown);
            write(b,"[战斗] 回放");
            playback.SetValue(null,0);current.SetValue(null,null);Emit(room);Emit(rawDown);
            Need(Lines(cursor).SequenceEqual(new[]{room,rawDown,room,rawDown}),"non-live log changed");
            Need(b.StateFingerprint()==fingerprint&&b.RngSig()==rng,"logging changed game state");
            Console.WriteLine($"PASS native log {group.Slug} {b.Difficulty} enemies={enemy.Length} existing fields, unchanged RNG");
        }finally{
            Capture=false;Buffer.Length=start;playback.SetValue(null,saved);
            current.SetValue(null,old);location.SetValue(null,oldNode);display.SetValue(null,oldView);
        }
    }
    // Compare identical full changes, retaining the native timestamp and buffer.
    // Reset only the isolated runner's dedup dictionary, outside the timed scope.
    static void CheckBatch(Assembly mod,Battle b,string slug,Type view,FieldInfo current,FieldInfo playback,string[] expected){
        var invoke=AccessTools.Method(view,"LogEnemies").CreateDelegate<Action>();
        var last=(Dictionary<int,string>)AccessTools.Field(view,"_enemyLogLast").GetValue(null)!;
        var buffer=Buffer;
        int cursor=buffer.Length;
        int thiefCount=b.Units.Count(u=>!u.IsAlly && u.Kind=="thief");
        var scope=AccessTools.Field(mod.GetType("NightRunRatDirector.EnemyLogBatch"),"Active");
        var elapsed=new long[31];
        long allocated=0;
        for(int i=-2;i<elapsed.Length;i++){
            buffer.Length=cursor;last.Clear();
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            invoke();
            long delta=System.Diagnostics.Stopwatch.GetTimestamp()-start;
            if(i>=0){elapsed[i]=delta;allocated+=GC.GetAllocatedBytesForCurrentThread()-bytes;}
            Need(Lines(cursor).SequenceEqual(expected),"enemy log lost contents or ordering");
        }
        Need(AccessTools.Field(scope.FieldType,"Battle").GetValue(scope.GetValue(null))==null,"leaked enemy scope");
        Array.Sort(elapsed);
        double us=elapsed[elapsed.Length/2]*1e6/System.Diagnostics.Stopwatch.Frequency;
        Console.WriteLine($"BENCH enemy {slug} {b.Difficulty} rows={expected.Length-1} medianUs={us:F2} bytes={allocated/elapsed.Length}");
        try{
            foreach(bool replay in new[]{true,false}){
                playback.SetValue(null,replay?1:0);
                current.SetValue(null,replay?b:b.Clone(133));
                buffer.Length=cursor;last.Clear();invoke();
                var raw=Lines(cursor);
                Need(raw.Length==expected.Length && raw.Count(x=>x.StartsWith("[敌情] thief#"))==thiefCount,
                    "replay or different session inherited an enemy log scope");
            }
            Need(AccessTools.Field(scope.FieldType,"Battle").GetValue(scope.GetValue(null))==null,"non-live scope retained");
        }finally{buffer.Length=cursor;current.SetValue(null,b);playback.SetValue(null,0);}
    }
    static readonly List<GameItem> bag=new();
    static int drops;
    static bool full;
    static void Need(bool ok,string what){if(!ok)throw new Exception(what);}
    public static bool Spawn(List<string> __0,string __1,ref int __2,ref List<GameItem> __result){
        Need(__0.Single()=="sec_keycard"&&__1=="nightrun.barter","trade item");
        drops++;__2=full?1:0;
        __result=full?new List<GameItem>():new List<GameItem>{CardFixture.Make(__0[0])};
        return false;
    }
    public static bool Spare(string __0,ref GameItem __result){__result=CardFixture.Make(__0);return false;}
    public static bool SkipBackpackMetadata()=>false;
    public static bool Bag(ref List<GameItem> __result){__result=bag;return false;}
    public static void SkipClickLog(string label,Action write){}
    public static IEnumerable<CodeInstruction> NoClickLog(IEnumerable<CodeInstruction> code){
        foreach(var op in code){
            if(op.operand is MethodInfo m&&m.DeclaringType?.Name=="ProbeLog"&&m.Name=="Try")
                op.operand=typeof(VaultFlow).GetMethod("SkipClickLog");
            yield return op;
        }
    }
    // Run after the vault case installs its bag and native RecApply probes.
    // Capture menu callbacks instead of constructing Unity widgets.
    public static void Terminal(Assembly mod,Harmony harmony,RoomSetup setup,RouteNode node,int level,ulong seed){
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        const BindingFlags inst=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        var view=typeof(Battle).Assembly.GetType("NightRun.BattleView",true)!;
        var session=typeof(Battle).Assembly.GetType("NightRun.RunSession",true)!;
        Type Plugin(string n)=>mod.GetType("NightRunRatDirector."+n,true)!;
        var practice=Plugin("Practice");
        void Set(Type t,string field,object? value)=>t.GetField(field,flags)!.SetValue(null,value);
        var click=view.GetMethod("CartelClick",flags)!.CreateDelegate<Func<Pos,bool>>();
        var info=view.GetMethod("CartelInfo",flags)!.CreateDelegate<Func<Pos,string?>>();
        var left=view.GetMethod("OnCellClick",flags)!.CreateDelegate<Action<int,int,bool>>();
        var apply=view.GetMethod("RecApply",flags)!.CreateDelegate<Func<BattleAction,bool>>();
        if(level==0){
            harmony.Patch(view.GetMethod("OnCellClick",flags)!,transpiler:new HarmonyMethod(typeof(VaultFlow).GetMethod("NoClickLog")!));
            var ui=new HarmonyMethod(typeof(Probe).GetMethod("OmitUi")!);
            var terminal=mod.GetType("NightRunRatDirector.TerminalMenu");
            if(terminal!=null)harmony.Patch(terminal.GetMethod("Postfix",flags)!,transpiler:ui);
            harmony.Patch(Plugin("AccessCard").GetMethod("Play",flags)!,transpiler:ui);
        }
        Pos socket=new Pos(11,8),center=new Pos(11,7);
        Action Menu(int x){
            Probe.Selected=null;
            left(x,7,false);
            Need(Probe.Selected!=null&&Probe.Title!.Contains("中央终端")&&Probe.First!.Contains("装入指挥芯片")&&Probe.Second==null,"terminal native menu "+x);
            return Probe.Selected!;
        }
        var trial=Activator.CreateInstance(practice,inst,null,new object[]{6,level,seed},null)!;
        var modules=practice.GetField("Modules",inst)!;
        var b=(Battle)practice.GetField("Room",inst)!.GetValue(trial)!;
        var cfg=new RulesConfig{ActionPoints=100};
        var live=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(setup)),cfg,seed){RecordEvents=true};
        var film=RoomRecorder.Start(live,RecCodec.DecodeSetup(RecCodec.EncodeSetup(setup)),seed,null);
        CardFixture Owned(string key,int count){
            var item=CardFixture.Make(key);
            item.EnableTag("IS_OWNED_TAG",true);
            typeof(GameItem).GetField("<unitCount>k__BackingField",inst)!.SetValue(item,count);
            item.Validate();bag.Add(item);return item;
        }
        try{
            Probe.TerminalApply=apply;
            Set(practice,"Current",trial);Set(view,"_b",b);
            Need(info(new Pos(11,12))?.Contains("自动开启")==true,"south door hover");
            Need(!click(socket)&&!click(new Pos(9,7))&&!click(new Pos(13,7)),"don't intercept movement");
            Probe.Selected=null;
            Need(click(center)&&Probe.Selected==null,"too far");
            Need(info(center)!.Contains("L09")&&info(center)!.Contains("芯片"),"hover instructions");
            b.Player.Pos=socket;b.Player.AP=0;
            Need(click(center)&&Probe.Selected==null,"insufficient AP");
            b.Player.AP=8;
            Menu(10);Menu(11);Menu(12);
            Need(b.Player.AP==8&&(int)modules.GetValue(trial)! ==1,"inspection or cancel spent chip");
            var stale=Menu(10);Set(view,"_b",live);stale();Set(view,"_b",b);
            var moved=Menu(11);b.Player.Pos=b.Entry;moved();b.Player.Pos=socket;
            var empty=Menu(12);modules.SetValue(trial,0);empty();
            Need(b.Player.AP==8&&b.CanApply(BattleAction.Search(814),out _),"stale/moved/empty committed");
            modules.SetValue(trial,1);
            var confirm=Menu(11);confirm();confirm();
            Need((int)modules.GetValue(trial)! ==0&&b.Player.AP==8-b.Cfg.CostOther&&info(center)!.Contains("已装入"),"trial payment");
            Probe.Selected=null;Need(click(center)&&Probe.Selected==null,"repeated menu");
            Set(practice,"Current",null);Set(view,"_b",live);
            Set(session,"_battle",live);Set(session,"_node",node);Set(session,"_recBattle",live);Set(session,"_rec",film);
            var path=live.Grid.Flood(socket,p=>p!=live.Player.Pos&&live.IsOccupied(p),9999,null);
            while(live.Player.Pos!=socket){
                int d=path[live.Grid.Index(live.Player.Pos)];
                Need(d>0,"socket path");
                var step=live.Grid.Steps.Select(v=>v+live.Player.Pos).First(p=>path[live.Grid.Index(p)]==d-1);
                Need(apply(BattleAction.Move(step)),"walk to socket");
            }
            int before=live.Player.AP,steps=film.Steps;
            var card=Owned("cmd_keycard",1);
            Menu(10)();
            Need(live.Player.AP==before&&!card.Destroyed&&film.Steps==steps,"keycard substituted for chip");
            int count=level==1?2:1;
            var chip=Owned("crypto_module_cmd",count);
            var insert=Menu(12);
            Need(!chip.Destroyed&&chip.unitCount==count,"debit on preview");
            insert();insert();
            Need(live.Player.AP==before-cfg.CostOther&&film.Steps==steps+1&&!card.Destroyed&&
                (count==1?chip.Destroyed:!chip.Destroyed&&chip.unitCount==1),"live single debit");
            var replay=RoomReplay.Run(film.Finish(live,null),_=>cfg);
            Need(!film.Broken&&replay.Ok&&replay.Matched==replay.Steps&&
                 (count==1?chip.Destroyed:chip.unitCount==1),"terminal replay "+replay.Error+" "+replay.FailWhat);
            Console.WriteLine($"PASS terminal tier={level} K08:L08:M08 hover, cancel, stale, range, AP, chip vs card, trial, live stack={count}, replay={replay.Matched}");
        }finally{
            bag.Clear();Probe.TerminalApply=null;Probe.Selected=null;
            Set(practice,"Current",null);Set(view,"_b",null);
            foreach(var key in new[]{"_battle","_node","_recBattle","_rec"})Set(session,key,null);
        }
    }
    public static void Run(Assembly mod,Harmony harmony,RoomSetup setup,RouteNode node,ulong seed){
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        Type Nr(string name)=>typeof(Battle).Assembly.GetType("NightRun."+name,true)!;
        Type Plugin(string name)=>mod.GetType("NightRunRatDirector."+name,true)!;
        var session=Nr("RunSession");var view=Nr("BattleView");
        void Set(Type t,string key,object? v)=>t.GetField(key,flags)!.SetValue(null,v);
        void Fake(Type t,string original,string fake)=>harmony.Patch(AccessTools.Method(t,original),
            prefix:new HarmonyMethod(typeof(VaultFlow).GetMethod(fake)!));
        Fake(Nr("GameBridge"),"SpawnLootIds","Spawn");
        Fake(Nr("GameBridge"),"SpawnById","Spare");
        Fake(typeof(EmporiumEntry),"GetAllAfterhourOwnedItems","Bag");
        Set(typeof(EmporiumEntry),"<Instance>k__BackingField",RuntimeHelpers.GetUninitializedObject(typeof(EmporiumEntry)));
        var cfg=new RulesConfig{ActionPoints=100};
        setup.Loadout.Items[0]=1;
        var b=new Battle(setup,cfg,seed){RecordEvents=true};
        var state=Plugin("Salvage").GetMethod("For",flags)!.Invoke(null,new object[]{b})!;
        var job=(Pos)AccessTools.Field(state.GetType(),"Job").GetValue(state)!;
        var film=RoomRecorder.Start(b,setup,seed,null);
        var loot=(List<GameItem>)session.GetField("_loot",flags)!.GetValue(null)!;
        var held=(List<GameItem>)session.GetField("_barterHeld",flags)!.GetValue(null)!;
        Set(session,"_battle",b);Set(session,"_recBattle",b);Set(session,"_rec",film);
        Set(session,"_node",node);
        Set(view,"_b",b);
        harmony.Patch(view.GetMethod("RecApply",flags)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoUnityLog")!));
        var apply=view.GetMethod("RecApply",flags)!.CreateDelegate<Func<BattleAction,bool>>();
        int moves=0;
        void Walk(Pos dest){
            for(int i=0;i<80 && b.Player.Pos!=dest;i++){
                var distance=b.Grid.Flood(dest,p=>p!=b.Player.Pos && b.IsOccupied(p),9999,null);
                int here=distance[b.Grid.Index(b.Player.Pos)];
                Need(here>0,"no walk "+b.Player.Pos+" to "+dest);
                var step=Enumerable.Range(0,b.Grid.Count).Select(n=>b.Grid.At(n)).First(p=>
                    distance[b.Grid.Index(p)]==here-1&&b.Grid.Adjacent(b.Player.Pos,p)&&b.CanApply(BattleAction.Move(p),out _));
                Need(apply(BattleAction.Move(step)),"walk "+step+" "+Nr("ProbeLog").GetField("LastError",flags)!.GetValue(null)+" "+film.Error);moves++;
            }
            Need(b.Player.Pos==dest,"path");
        }
        int logStart=StartLog();
        Walk(job);
        // A direct trip from the target board never opens the AI settings or calls Bind.
        var director=RuntimeHelpers.GetUninitializedObject(Plugin("Director"));
        AccessTools.Field(director.GetType(),"fieldBattle").SetValue(director,b);
        var banner=AccessTools.Method(director.GetType(),"RescueBanner")
            .CreateDelegate<Func<Battle,float,bool,string?>>(director);
        string? Notice(float time,bool blocked=false)=>banner(b,time,blocked);
        Need(banner(b.Clone(91),0,false)==null,"other room consumed rescue notice");
        Set(Plugin("HiveStrip"),"Playback",1);
        try{Need(Notice(0)==null,"replay consumed rescue notice");}
        finally{Set(Plugin("HiveStrip"),"Playback",0);}
        Need(AccessTools.Field(director.GetType(),"view").GetValue(director)==null,"expected unbound view");
        try{
            Set(view,"_introOn",true);
            Need(Notice(0)==null,"intro must defer discovery");
            Set(view,"_introOn",false);
            Set(view,"_playing",true);
            for(int i=0;i<32846;i++)Need(Notice(i/32846f)==null,"animation must defer discovery");
        }finally{
            Set(view,"_introOn",false);
            Set(view,"_playing",false);
        }
        Need(Notice(1)?.Contains("发现受伤的拾荒者")==true,"walking discovery");
        Need(!(bool)AccessTools.Field(director.GetType(),"ready").GetValue(director)!,"rescue initialized AI");
        Console.WriteLine("PASS unbound rescue HUD: other room, replay, intro, 32846 playback checks, idle discovery without AI");
        var patient=b.BodyAt(job);
        Need(patient!=null && patient.Id==8901,"native body");
        Set(view,"_targetId",8901);
        Need(view.GetMethod("Target",flags)!.Invoke(null,null)==patient,"view target");
        var rescue=BattleAction.Rescue(8901,ItemKind.BasicBandage);
        Need(apply(rescue)&&b.Player.Items[0]==0,"recorded rescue");
        Need(loot.Count==1&&drops==1&&held.Count==0,"ground "+drops+" "+AccessTools.Field(state.GetType(),"Last").GetValue(state));
        Need(Notice(2,true)==null,"rescue overwrote hazard");
        Need(Notice(10)=="救援成功！拾荒者留下了一张治安钥匙卡，请从地面拾取。","live reward prompt");
        Need(Notice(16)==null,"rescue notice duration");
        Need(!apply(rescue)&&drops==1,"duplicate");
        Need(Notice(17)==null,"failed rescue repeated notice");
        Set(view,"_targetId",-1);
        Walk(new Pos(20,4));
        var gate=b.Doors.Single();
        var swipe=BattleAction.OpenDoor(813);
        CardChecks.Menu(mod,b,null,null,"未携带");
        Set(Plugin("AccessCard"),"Requested","sec_keycard");
        Need(!apply(swipe)&&gate.Locked,"ground card spent before pickup");
        var card=(CardFixture)loot.Single();
        card.EnableTag("IS_OWNED_TAG",true);card.Validate();bag.Add(card);
        Need(EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Count==1,"owned list");
        Need(card.identifier=="sec_keycard" && GeneralHelper.IsItemOwned(card)&&!GeneralHelper.IsItemLocked(card),"item state "+card.identifier+" "+GeneralHelper.IsItemOwned(card));
        Need((bool)Plugin("AccessCard").GetMethod("Available",flags)!.Invoke(null,new object[]{card})!,"available");
        CardChecks.Menu(mod,b,null,null,"未携带");
        var multi=CardFixture.Make("hacked_blank_keycard");
        multi.EnableTag("IS_OWNED_TAG",true);multi.Validate();
        HackedKeycardHelper.AddCharges(multi,"LOCK_ID_COMMAND",3);
        EmporiumEntry.Instance.afterhourPocketSlotInvRight=CardFixture.Pocket(multi);
        CardChecks.Menu(mod,b,"刷指挥卡",null,"3 次");
        Need(!apply(swipe)&&gate.Locked,"department request spent command");
        EmporiumEntry.Instance.afterhourPocketSlotInvLeft=CardFixture.Pocket(card);
        CardChecks.Menu(mod,b,"刷治安卡","刷指挥卡","3 次");
        HackedKeycardHelper.AddCharges(multi,"LOCK_ID_COMMAND",-3);
        CardChecks.Menu(mod,b,"刷治安卡",null,"1 张");
        Need(apply(swipe)&&gate.Open&&card.Destroyed,"live swipe "+AccessTools.Field(state.GetType(),"Last").GetValue(state));
        EmporiumEntry.Instance.afterhourPocketSlotInvLeft=EmporiumEntry.Instance.afterhourPocketSlotInvRight=null;
        bag.Clear();Set(Plugin("AccessCard"),"Requested",null);
        Walk(new Pos(20,1));
        var box=b.Containers.Single(c=>c.Pos==new Pos(21,1));
        Need(apply(BattleAction.Search(box.Id))&&box.Searched,"native search");
        var items=BoxLoot.Of(node,box.Id);
        Need(items.Single().Id=="crypto_module_sec"&&items.Single().Units==1,"vault supply");
        Fake(session,"MarkBackpackTaken","SkipBackpackMetadata");
        harmony.Patch(session.GetMethod("OnBoxTaken",flags)!,transpiler:new HarmonyMethod(typeof(Probe).GetMethod("NoUnityLog")!));
        var prize=CardFixture.Make(items.Single().Id);
        session.GetMethod("OnBoxTaken",flags)!.Invoke(null,new object[]{prize});
        session.GetMethod("OnBoxClosed",flags)!.Invoke(null,new object[]{node,box.Id,new List<BoxItem>()});
        Need(loot.Contains(prize)&&box.Emptied,"native loot settlement");
        Need(!apply(BattleAction.Search(box.Id))&&BoxLoot.Of(node,box.Id).Count==0,"empty");
        var tape=film.Finish(b,null);int beforeReplay=Buffer.Length;var replay=RoomReplay.Run(tape,_=>cfg);
        Need(beforeReplay==Buffer.Length,"replayed live probe entries");
        Need(!film.Broken&&replay.Ok&&replay.Steps==replay.Matched&&drops==1,"vault replay "+film.Error+" "+replay.FailWhat+" "+replay.Error);
        setup.Memory=b.Remember(null);
        var again=new Battle(setup,cfg,seed);
        Need(again.Doors.Single().Open&&again.Containers[box.Id].Emptied&&again.BodyAt(job)==null&&BoxLoot.Of(node,box.Id).Count==0,"refarm");
        full=true;
        Plugin("PatientReward").GetMethod("Drop",flags)!.Invoke(null,new object[]{b,"sec_keycard"});
        Need(held.Single().identifier=="sec_keycard"&&loot.Count==2,"ground full");
        Need(Notice(17)=="救援成功！地面已满，治安钥匙卡已暂存，腾出地面空间后再行动即可掉落。","first held card prompt");
        var retry=Plugin("PatientReward").GetMethod("Retry",flags)!;
        var pending=(CardFixture)held.Single();
        bool Retry()=>(bool)retry.Invoke(null,new object[]{b,state})!;
        var after=Plugin("PatientReward").GetMethod("Postfix",flags)!;
        void Act(bool success)=>after.Invoke(null,new object[]{b,BattleAction.Move(job),success});
        Act(true);
        Need(held.Single()==pending&&!pending.Destroyed,"duplicate hold");
        Need(Notice(18)?.Contains("治安钥匙卡已暂存，腾出地面空间后再行动即可掉落")==true,"held card prompt");
        full=false;
        Act(false);
        Set(session,"_battle",again);Act(true);Set(session,"_battle",b);
        Need(held.Single()==pending&&!pending.Destroyed&&loot.Count==2,"blocked or inactive action retried");
        Act(true);Act(true);
        Need(pending.Destroyed&&held.Count==0&&loot.Count==3&&!Retry(),"single automatic retry pickup");
        Need(Notice(19)?.Contains("治安钥匙卡，请从地面拾取")==true,"stale held card prompt");
        Need(Notice(21,true)==null&&Notice(25,true)==null,"hazard preempts active rescue");
        Need(Notice(27)?.Contains("地面拾取")==true&&Notice(30.9f)!=null&&Notice(31)==null,
            "resume only the remaining four seconds");
        var entries=FinishLog(logStart);
        Need(entries.Count(x=>x=="[战斗] 发现受伤的拾荒者。")==1,"single discovery log");
        Need(entries.Count(x=>x=="[战斗] 救援成功，治安钥匙卡已掉落。")==1,"single rescue log");
        Need(entries.Count(x=>x=="[战斗] 救援成功，地面已满，治安钥匙卡已暂存。")==1,"held card dedupe");
        Need(entries.Count(x=>x=="[战斗] 治安钥匙卡已掉落。")==1,"retry log");
        Need(entries.Where(x=>x.StartsWith("[刷卡]")).SequenceEqual(new[]{
            $"[刷卡] 当场扣掉一张 sec_keycard（uniqueId {card.uniqueId}，原有 1 张）"}),"successful swipe only");
        Need(!entries.Any(x=>x.Contains("长夜指挥")||x.Contains("热量=")||x.Contains("线索=")),"raw diagnostics leaked");
        int debit=StartLog();
        HackedKeycardHelper.AddCharges(multi,"LOCK_ID_COMMAND",2);
        var selected=Plugin("KeycardPayment").GetMethod("Select",flags)!.Invoke(null,
            new object[]{new GameItem[]{multi},"cmd_keycard",(Func<GameItem,bool>)(_=>true)})!;
        var pay=AccessTools.Method(selected.GetType(),"Pay");
        object[] payment={b,0};
        Need((bool)pay.Invoke(selected,payment)! && (int)payment[1]==1 && !(bool)pay.Invoke(selected,payment)!,"single charge");
        Need(FinishLog(debit).SequenceEqual(new[]{
            $"[刷卡] 破解卡扣一次 LOCK_ID_COMMAND（uniqueId {multi.uniqueId}，原有 2 次，剩 1 次）"}),"charge receipt");
        Console.WriteLine("PASS native log rescue, held, retry, card and charge debit once, no replay writes");
        foreach(var key in new[]{"_battle","_recBattle","_rec","_node"})Set(session,key,null);
        Set(view,"_b",null);
        Console.WriteLine($"PASS vault moves={moves} medical=1 ground=1 swipe=1 loot=crypto_module_sec replay={replay.Matched} full-ground=held+retry revisit=empty notices=discovery+priority+reward+held+retry");
    }
}
