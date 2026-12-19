using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

if (args.Length != 2) throw new ArgumentException("Pass the companion DLL and game Managed directory.");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string path = Path.Combine(args[1], name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Run(args[0]);

static void Run(string dll)
{
    const BindingFlags stat = BindingFlags.Static | BindingFlags.NonPublic;
    const BindingFlags inst = BindingFlags.Instance | BindingFlags.NonPublic;
    var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
    Type T(string name) => mod.GetType("NightRunRatDirector." + name, true)!;
    object Call(string type, string method, params object[] inputs) => T(type).GetMethod(method, stat)!.Invoke(null, inputs)!;
    TValue Get<TValue>(object target, string field) => (TValue)target.GetType().GetField(field, inst)!.GetValue(target)!;
    void Set(object target, string field, object value) => target.GetType().GetField(field, inst)!.SetValue(target, value);
    void Need(bool ok, string text) { if (!ok) throw new Exception(text); }
    if (Environment.GetEnvironmentVariable("NIGHTRUN_EXTENSION") is string path)
    {
        var extension=AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        var entry=extension.GetType("NightRun.DirectorOnline.Extension",true)!;
        var instance=Activator.CreateInstance(entry)!;
        var provider=T("Online").GetProperty("Provider",stat)!;
        Need(provider.GetValue(null)==null,"implicit network transport");
        entry.GetMethod("OnEnable")!.Invoke(instance,null);
        var transport=provider.GetValue(null)!;
        Need(transport.GetType().Assembly==extension,"extension binding");
        Set(transport,"pending","offline-test");
        transport.GetType().GetMethod("AcceptProbe")!.Invoke(transport,null);
        Need(Get<string>(transport,"key")=="offline-test" && Get<string>(transport,"pending")==null,"probe transfer");
        entry.GetMethod("OnDisable")!.Invoke(instance,null);
        Need(provider.GetValue(null)==null && Get<string>(transport,"key")==null,"unload clears session");
        entry.GetMethod("OnEnable")!.Invoke(instance,null);
        Need(Get<string>(transport,"key")==null,"re-enable has no credentials");
        entry.GetMethod("OnDisable")!.Invoke(instance,null);
        Console.WriteLine("PASS extension attach, offline probe handoff, unload, credential cleanup, re-enable");
    }
    var fake=new JObject{["card_ids"]=new JArray("sk-private","secret"),["moves"]="bad",["intent"]="private"};
    string stats=(string)Call("CommandLog","Counts",fake,null!);
    Need(stats.Contains("牌=2") && stats.Contains("格式错误") && !stats.Contains("private") && !stats.Contains("secret"),"log privacy");
    var folder=System.IO.Directory.CreateTempSubdirectory("director-check-");
    var logfile=Path.Combine(folder.FullName,"Commands.log");
    var oldfile=Path.Combine(folder.FullName,"Commands.previous.log");
    Func<string,string?> read=file=>File.Exists(Path.Combine(folder.FullName,file))?File.ReadAllText(Path.Combine(folder.FullName,file)):null;
    Action<string,string> write=(file,text)=>File.WriteAllText(Path.Combine(folder.FullName,file),text);
    Call("CommandLog","Append",stats,read,write);
    Call("CommandLog","Append","second",read,write);
    Need(File.ReadAllText(logfile)==stats+Environment.NewLine+"second"+Environment.NewLine,"create and append log");
    File.WriteAllText(logfile,new string('a',1048576));
    Call("CommandLog","Append",stats,read,write);
    Need(File.ReadAllText(logfile).Trim()==stats && new FileInfo(oldfile).Length==1048576,"log rotation");
    File.WriteAllText(logfile,new string('夜',349526));
    Call("CommandLog","Append",stats,read,write);
    Need(File.ReadAllText(logfile).Trim()==stats && File.ReadAllText(oldfile)==new string('夜',349526),"UTF-8 byte rotation");
    File.Delete(logfile);
    File.Delete(oldfile);
    folder.Delete();
    Console.WriteLine("PASS log privacy, counts, malformed field and rotation");
    string Dependency(string? version, bool running = true) =>
        (string)Call("Director", "DependencyError", version!, running);
    bool plateApi = typeof(Battle).GetMethod("PlateDrops",BindingFlags.Public|BindingFlags.Instance)!=null;
    foreach (var v in new[]{"0.3.0","0.3.1","0.3.2","0.3.2.1","0.3.3"," 0.3.3 ","0.3.3.1","0.3.4","0.3.4.1","0.3.4.2",
        "0.3.5"," 0.3.5 ","0.3.5.0","0.3.5.1"," 0.3.5.1 ","0.3.5.2"," 0.3.5.2 ","0.3.5.3"," 0.3.5.4 ","0.3.5.20","0.3.5.100",
        "0.3.6","0.3.6.0"," 0.3.6.1 ","0.3.10","0.3.10.25","0.3.30","0.3.40","0.3.50","0.3.123.456"})
    {
        Need(Dependency(v)=="" && Dependency(v,false)!="", "dependency "+v+" "+Dependency(v));
        bool earlyHive = v.Trim() is "0.3.5" or "0.3.5.0" or "0.3.5.1";
        Need((bool)Call("Director","SupportsHive",v)==(earlyHive || plateApi),"hive API "+v);
    }
    foreach (var v in new[]{"0.3.5.3-beta","0.3.5.20.1","0.3.5.-1","0.3.5.03","0.3.5.+3","0.3.5.","0.3.5.2147483648",
        "0.3.2147483648","0.3.3-beta","0.3.5-beta","0.3","0.3.","0.3..1","0.3.-1","0.3.06","0.3. 6","0.3.6. 1",
        "0.3.6-rc1","0.3.6.1+dev","0.30.5","0.03.6","0.2.9","0.4.0","1.3.5","v0.3.6","0.3.６"})
    {
        Need(Dependency(v).Contains(v) && Dependency(v).Contains("0.3.x"), "unsupported build "+v);
        Need(!(bool)Call("Director","SupportsHive",v),"hive inactive "+v);
    }
    foreach(string? missing in new string?[]{null,"","  "})
        Need(Dependency(missing)!="" && Dependency(missing,false)!="" &&
            !(bool)Call("Director","SupportsHive",missing!),"missing prerequisite");
    Console.WriteLine("PASS 0.3.x and 0.3.x.y, multi-digit versions, malformed versions, series boundaries and runtime capabilities");

    // Bind uses the game's ModReflect in Unity. Verify exact signatures against the supplied DLL here.
    var view = typeof(Battle).Assembly.GetType("NightRun.BattleView", true)!;
    const BindingFlags anyStatic = stat | BindingFlags.Public;
    Need(view.GetMethod("Do", anyStatic, null, new[] {typeof(BattleAction), typeof(string)}, null)?.ReturnType == typeof(bool)
        && view.GetField("_b", anyStatic)?.FieldType == typeof(Battle)
        && view.GetField("_playing", anyStatic)?.FieldType == typeof(bool)
        && view.GetField("_introOn", anyStatic)?.FieldType == typeof(bool)
        && view.GetField("_hand", anyStatic)?.FieldType == typeof(int), "battle view binding");
    Need(typeof(Battle).GetMethod("ApplyCard", inst | BindingFlags.Public, null,
        new[] {typeof(Unit), typeof(CardKind), typeof(HashSet<int>)}, null)?.ReturnType == typeof(void)
        && typeof(Battle).GetField("_claimed", inst)?.FieldType == typeof(HashSet<int>), "card binding");
    var window = typeof(Battle).Assembly.GetType("NightRun.ChallengeWindow", true)!;
    Need(window.GetMethod("Button", anyStatic, null, new[] {typeof(float),typeof(float),typeof(float),typeof(float),
        typeof(string),typeof(bool),typeof(bool),typeof(Action)}, null) != null
        && window.GetMethod("Redraw", anyStatic, null, Type.EmptyTypes, null) != null
        && window.GetField("_pick", anyStatic)?.FieldType == typeof(ChallengePick), "challenge binding");
    Console.WriteLine("PASS NightRun version gate, disabled/missing prerequisite, battle and difficulty bindings");
    var harmony = new Harmony("local.nightrun_rat_director.test050");
    // The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in mod.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
    // Exercise the native 0.3.5.2 opening protection at both decision points.
    // The candidates and the final draw must agree, even for a stale command.
    if(typeof(Battle).GetField("NoTakeRounds",anyStatic) is FieldInfo protectedRounds){
        int limit=(int)protectedRounds.GetValue(null)!;
        Need(limit==1,"native opening protection default");
        foreach(var (deck,card,level) in new[]{
            (DeckKind.ThiefPipe,CardKind.Snatch,RunDifficulty.Normal),
            (DeckKind.ThiefKnife,CardKind.ThiefDisarm,RunDifficulty.Master),
            (DeckKind.Scav,CardKind.ScavPilfer,RunDifficulty.Expert)}){
            var rs=new RoomSetup{Map=Sites.Rat.Group("rat_boss").Layouts.First().Map,
                SiteId=Sites.RatId,Boss=true,Difficulty=level,Loadout=new Loadout()};
            var battle=new Battle(rs,new RulesConfig(),834);
            battle.Grid=new Grid(12,10,false);
            var p=battle.Player;p.Pos=new Pos(4,4);
            p.Items[(int)ItemKind.Flashbang]=1;
            p.Hands=new[]{new HeldItem{Weapon=new WeaponSpec{Id="hatchet"}},new HeldItem()};
            var u=Enemies.Thief(800,new Pos(5,4),battle.Cfg);
            battle.Units.Add(u);
            u.Cards=new CardState{Deck=deck,Pile=new List<int>{(int)card}};
            int Pool()=>((System.Collections.IList)Call("CardSelection","Available",battle,u,null!)).Count;
            bool Draw()=>(bool)Call("CardSelection","Consume",battle,u,u.Cards,card);
            battle.Round=limit;
            Need(!battle.CanDraw(u,card)&&Pool()==0&&!Draw()&&u.Cards.Pile.SequenceEqual(new[]{(int)card}),"opening ban "+card);
            battle.Round++;
            Need(battle.CanDraw(u,card)&&Pool()==1&&Draw()&&u.Cards.Pile.Count==0,"ban lifted "+card);
        }
        Console.WriteLine("PASS opening protection for Snatch, ThiefDisarm and ScavPilfer at offer and draw");
    }
    var slot=T("DrawFromPatch").GetField("Schedule",stat)!;
    foreach(string name in new[]{"Confirm","Close","Button"})
        Need(PatchProcessor.GetOriginalInstructions(typeof(Battle).Assembly.GetType("NightRun.ChallengeWindow")!.GetMethod(name,stat|BindingFlags.Public)!).Any(op=>op.operand is MethodInfo m && m.DeclaringType?.Namespace=="NightRunRatDirector" && m.Name!="get_Native"),name);
    object Method(object target,string method,params object[] args) =>
        target.GetType().GetMethod(method,inst)!.Invoke(target,args)!;

    {
        var body=JObject.Parse(System.Text.Encoding.UTF8.GetString((byte[])Call("DeepSeekRequest","CheckPayload")));
        Need((string?)body["model"]=="deepseek-flash" && (int)body["max_tokens"]! == 8 &&
             body["messages"]!.Count()==1 && !body.ToString().Contains("battle_memory"),"probe request");
        string Check(long code,bool ok,bool timeout,string json)=>(string)Call("DeepSeekRequest","CheckResult",code,ok,timeout,json);
        string validProbe=new JObject{["choices"]=new JArray(new JObject{["message"]=new JObject{["content"]="OK"}})}.ToString();
        Need(Check(200,true,false,validProbe)=="","probe success");
        foreach(var bad in new[]{"{}", "null", "garbage", "[]", validProbe.Replace("OK"," "),validProbe.Replace("OK","").Replace("choices","error")})
            Need(Check(200,true,false,bad)!="","false positive");
        foreach(var pair in new[]{(401,"密钥"),(402,"余额"),(403,"权限"),(429,"频繁"),(503,"繁忙"),(0,"网络"),(400,"400")}) {
            var msg=Check(pair.Item1,false,false,"sensitive_marker");
            Need(msg.Contains(pair.Item2)&&!msg.Contains("sensitive_marker"),"failure mapping");
        }
        Need(Check(0,false,true,"").Contains("超时") && Check(200,false,false,validProbe)!="","transport");
        string notice=(string)T("Director").GetField("OfflineNotice",stat)!.GetRawConstantValue()!;
        var lines=notice.Split('\n');
        Need(lines.Length==3 && lines.Last().Contains("长夜 · 鲸歌联网指挥"),"missing extension name");
        foreach(var dims in new[]{(2560,1600),(640,360),(800,600),(1280,720),(1920,1080),(2560,1440),(3840,2160)}){
            float scale=(float)Call("Director","PanelScale",dims.Item1,dims.Item2);
            Need(scale>=1 && 620*scale<=dims.Item1 && 340*scale<=dims.Item2,"screen fit");
            var size=Math.Ceiling(22*scale);
            Need(lines.All(line=>line.Length*size<=Math.Floor(556*scale)) &&
                 lines.Length*size*1.5<=Math.Floor(120*scale),"offline notice clipping");
        }
        Console.WriteLine("PASS offline notice 7 resolutions, full extension name");
        Need(mod.GetType("NightRunRatDirector.AutoTrial")==null && T("Director").GetMethod("RunFixture",inst)==null &&
            T("Director").GetMethod("DrawExtras",inst)==null && T("Director").GetMethod("OpenLedger",inst)==null,"developer controls");
        // Test the production controller in isolation. Only the network boundary is substituted.
        {
            int started=0,released=0;
            string? answer=null;
            Func<string,(Func<string>,Action)> connect=key=>{
                Need(key=="fake-sample","unexpected key");
                started++;
                return (()=>answer!,()=>released++);
            };
            var d=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
            Set(d,"ready",true);Set(d,"connected",false);Set(d,"connectionError","");
            void Ui(string method) { if(method=="ConfirmKey") Method(d,method,connect); else Method(d,method); }
            Set(d,"initialized",true);Ui("OpenAiSettings");
            Need(Get<bool>(d,"show") && Get<bool>(d,"openedForKey") && started==0,"settings must not auto-connect");
            Ui("DiscardChallenge");Need(!Get<bool>(d,"show"),"challenge close hides settings");
            Ui("OpenAiSettings");Ui("ConfirmKey");
            Need(started==0,"empty key sent");
            Set(d,"keyInput","fake-sample");Ui("ConfirmKey");Ui("ConfirmKey");
            for(int n=0;n<12;n++) Ui("PollProbe");
            Need(started==1 && !Get<bool>(d,"connected"),"pending key activated or duplicate");
            answer="failed";Ui("PollProbe");
            Need(!Get<bool>(d,"connected") && Get<string>(d,"connectionError")=="failed","failure activated key");
            Ui("ConfirmKey");Ui("ClosePanel");Ui("PollProbe");
            Need(!Get<bool>(d,"connected") && Get<string>(d,"keyInput")=="","cancel retained key");
            Ui("OpenPanel");Set(d,"keyInput"," fake-sample ");answer="";
            Ui("ConfirmKey");Ui("PollProbe");Ui("PollProbe");Ui("ConfirmKey");
            Need(started==3 && released==3 && Get<bool>(d,"connected") &&
                 Get<string>(d,"keyInput")=="","accept, wipe or duplicate failure");
            Ui("ClosePanel");Ui("OpenAiSettings");
            Need(Get<bool>(d,"show") && Get<bool>(d,"connected") && started==3,"reopen connected without request");
            Ui("DiscardChallenge");
            Console.WriteLine("PASS AI settings reopen and challenge dismissal without auto-connect");
            Console.WriteLine("PASS connectivity controller: empty, double click, polling, rejection, cancel, success, no resubmit");
        }
        Console.WriteLine("PASS Steam build, probe payload, success, failure codes, empty/bad responses, privacy, 7 panel sizes");
    }
    void Rewards()
    {
        var session=typeof(Battle).Assembly.GetType("NightRun.RunSession")!;
        foreach(var method in new[]{"OpenCapture","ShowCapture"})
            Need(PatchProcessor.GetOriginalInstructions(session.GetMethod(method,stat)!).Any(op=>op.operand is MethodInfo m && m.DeclaringType?.Namespace=="NightRunRatDirector" && m.Name!="get_Native"),"capture hooks");
        object Pool(string site,RunDifficulty d,int pts,int cap)=>Activator.CreateInstance(T("ChallengeReward"),inst,null,
            new object[]{site,d,pts,cap},null)!;
        var rat=Pool(Sites.RatId,RunDifficulty.Master,25,25);
        var ledger=Pool(Sites.CartelId,RunDifficulty.Master,27,27);
        var rng=new Dictionary<string,int>();
        var adv=new Dictionary<string,int>();
        for(int x=0;x<100;x++){
            string prize=(string)Call("ChallengeReward","Advanced",x);
            adv[prize]=adv.GetValueOrDefault(prize)+1;
        }
        Need(adv.Count==10 && adv["system_uncapped_neural_core"]==1 && adv["energy_credit_hyp"]==4 &&
            adv["module_programmer_hypertech"]==2 && adv["module_programmer"]==13 && !adv.ContainsKey("hypertech_electronic"),"weights");
        List<string> Roll(object pool,ulong seed,bool premium)=>(List<string>)Method(pool,"Roll",seed,premium);
        ulong coreSeed=0;int rare=0;
        foreach(var band in new[]{(0,1,0),(5,1,0),(6,2,2),(10,2,2),(11,2,10),(18,2,10),(19,3,20),(26,3,20),(27,3,35)}){
            var bandPool=Pool(Sites.CartelId,RunDifficulty.Master,band.Item1,27);
            Need(Roll(bandPool,4,false).Count==band.Item2 && Get<int>(bandPool,"Rare")==band.Item3,"band "+band.Item1);
            Need(Roll(bandPool,4,true).Count==band.Item2+(band.Item1==27?1:0),"tier "+band.Item1);
        }
        for(ulong i=1;i<=100000;i++){
            ulong seed=(ulong)Call("ChallengeReward","Seed",i,9,true);
            var list=Roll(ledger,seed,true);
            Need(list.Count==4 && adv.ContainsKey(list.Last()),"missing bonus");
            rng[list.Last()]=rng.GetValueOrDefault(list.Last())+1;
            if(list.Last()=="system_uncapped_neural_core")coreSeed=i;
            rare+=list.Take(3).Count(id=>id is "black_injector" or "large_purple_injector" or "blue_blood_bag");
            if(i<500){
                Need(Roll(ledger,seed,false).SequenceEqual(list.Take(3)) && Roll(ledger,seed,true).SequenceEqual(list),"reroll");
                var meat=Roll(rat,seed,true);
                Need(meat.Count>=4 && meat.Count(id=>id=="raw_meat")>=2 && adv.ContainsKey(meat.Last()),"rat drops");
            }
        }
        int hits=rng["system_uncapped_neural_core"];
        Need(hits>850 && hits<1150 && Math.Abs(rare-105000)<1500,"distribution");
        Console.WriteLine($"PASS 100000 draws, neural cores={hits}, rare meds={rare}/300000, all bands + deterministic loot");
        var cfg=new RulesConfig();
        var route=new Route{SiteId=Sites.CartelId,Seed=coreSeed,ChallengeCap=27,Difficulty=RunDifficulty.Master};
        route.Challenge.AddRange(Challenge.Parse("master,crowded:3,armed,tough:5,fierce:5,noinsure,light,armor,meds:3,wound,fast,first,firepower:2"));
        var node=new RouteNode{Boss=true,Id=9};
        var b=(Battle)Harness.Create(0,RunDifficulty.Master);
        var state=b.StateFingerprint();var sig=b.RngSig();
        Call("AiParticipation","Register",b,route,node,true);
        Need(Call("AiParticipation","Get",b)==null,"dev registered");
        Call("AiParticipation","Register",b,route,node,false);
        var p=Call("AiParticipation","Get",b);
        Need(Get<bool>(Get<object>(p,"Pool"),"Full"),"full points not detected");
        Need(state==b.StateFingerprint() && sig==b.RngSig(),"reward changed battle");
        Method(p,"Begin",b.Round); Method(p,"Exclude");
        Need(b.Apply(BattleAction.EndTurn()),"no choice");
        Need(Get<int>(p,"Opportunities")==0,"empty counted");
        Method(p,"Begin",b.Round);
        Need(b.Apply(BattleAction.EndTurn()),"skip");
        Need(Get<int>(p,"Opportunities")==1 && Get<int>(p,"Executed")==0,"skip not counted");
        bool Win()=> (bool)Method(p,"CanAward",b,route,node);
        Need(!Win(),"early award");
        foreach(var u in b.Units.Where(u=>!u.IsAlly))u.Down=true;
        b.Reinforcements=0;b.Holes.Clear();
        b.Outcome=Outcome.PlayerDown; Need(!Win(),"death");
        b.Outcome=Outcome.Timeout;Need(!Win(),"timeout");
        b.Outcome=Outcome.Left;
        Need(Win() && !(bool)Method(p,"CanAward",b,route,new RouteNode{Boss=true}),"wrong node or not cleared");
        foreach(var executedCount in new[]{1,49,50,79,80,100,0}){
            Set(p,"Executed",executedCount);Set(p,"Opportunities",100);
            Need(Win(),"takeover blocked reward "+executedCount);
        }
        var items=new List<string>{"native_prize"};
        int saves=0;
        var failed=new object[]{items,(Func<string,object>)(id=>null!),(Action)(()=>saves++),false};
        Need((int)Method(p,"Award",failed)==0 && saves==0 && items.Count==1 && Win(),"failed spawn must retain original prize and allow retry");
        var args=new object[]{items,(Func<string,object>)(id=>id),(Action)(()=>saves++),false};
        Need((int)Method(p,"Award",args)==4 && (bool)args[3] && items.First()=="native_prize" && items.Last()=="system_uncapped_neural_core","loot append");
        Need(!Win() && (int)Method(p,"Award",args)==0 && saves==1 && items.Count==5,"duplicate");
        Console.WriteLine("PASS takeover 0-100%, full pool at zero, dev/empty/skip, loss, wrong room, native prize retained, one award using simulated items");
        foreach(var bad in new[]{"<color=red>店主</color>","[url]店主","店主 sk-example","店主 (3,4)","店主\n下一轮","刀"+new string('长',27)})
            Need(Call("WhaleLine","Parse",new JObject{["taunt"]=bad})==null,"unsafe text");
        foreach(var wrong in new[]{"拾荒者，欢迎回来。","老板，你还敢来呀。","指挥官，准备就绪。","我是深空当铺的店主。","冒险者，请小心。","店主，下一轮用卡牌。"})
            Need(Call("WhaleLine","Parse",new JObject{["taunt"]=wrong})==null,"identity or leaked plan");
        var liveChat=(Battle)Harness.Create(0,RunDifficulty.Master);
        var safe=Call("WhaleLine","Prepare",liveChat,null!);
        Need(Get<string>(safe,"Taunt").Contains("店主") && Get<string>(safe,"Taunt").Contains("账房"),"missing local voice");
        Need((string)Call("WhaleLine","Cue",liveChat,new[]{"reload"})=="店主刚换弹","wrong action cue");
        var record=new JObject();
        Call("WhaleDialogue","Stage",liveChat,safe);
        Call("WhaleDialogue","Record",liveChat,record);
        var replayChat=(Battle)Harness.Create(0,RunDifficulty.Master);
        Call("WhaleDialogue","Stage",replayChat,Call("WhaleLine","Parse",record["whale_v1"]!));
        foreach(var a in new[]{liveChat,replayChat}){
            a.Round++;a.Player.Hp=1;
            Need(((string)Call("WhaleDialogue","Finish",a,true)).Contains("断讯"),"critical reaction or playback");
        }
        var toggle=T("WhaleDialogue").GetField("Enabled",stat)!;
        string sys=(string)T("LedgerSelection").GetField("Instruction",stat)!.GetRawConstantValue()!;
        string Payload()=>System.Text.Encoding.UTF8.GetString((byte[])Call("DeepSeekRequest","BuildPayload",sys,new JObject(),1472));
        Need(Payload().Contains("深空当铺的店主") && Payload().Contains("赛博朋克AI少女"),"persona missing");
        toggle.SetValue(null,false);
        Need(Call("WhaleLine","Prepare",liveChat,null!)==null && !Payload().Contains("鲸歌") && Payload().Contains("card_ids"),"disabled commentary");
        toggle.SetValue(null,true);
        Console.WriteLine("PASS shopkeeper identity, cue, offline voice, critical health, replay, opt-out");
        var opening=new JObject {["emotion"]="playful",["taunt"]="店主，门又抢戏啦。",["player_win"]="这局学费我认啦。",["player_loss"]="晚安啦，店主。"};
        var line=Call("WhaleLine","Parse",opening);
        var chat=(Battle)Harness.Create(0,RunDifficulty.Master);
        string? Say()=> (string?)Call("WhaleDialogue","Finish",chat,true);
        Call("WhaleDialogue","Stage",chat,line); chat.Round++;
        Need(Say()==(string?)opening["taunt"],"line");
        Call("WhaleDialogue","Stage",chat,line); chat.Round++;
        Need(Say()==null,"repeat");
        chat.Outcome=Outcome.PlayerDown;
        Need(Say()==(string?)opening["player_loss"] && Say()==null,"missing defeat");
        Call("WhaleDialogue","Stage",b,line);
        Need((string?)Call("WhaleDialogue","Finish",b,true)==(string?)opening["player_win"],"missing victory");
        Console.WriteLine("PASS whale dialogue sanitation, repeat suppression, player win and loss");
    }
    Rewards();
    {
        var hold=typeof(Battle).Assembly.GetType("NightRun.Toast",true)!.GetMethod("Hold",stat|BindingFlags.Public)!;
        Need(PatchProcessor.GetOriginalInstructions(hold).Any(op=>op.operand is MethodInfo m && m.DeclaringType?.Namespace=="NightRunRatDirector" && m.Name!="get_Native"),"toast hook");
        // Supply the two native option values without starting a Unity scene.
        harmony.Patch(hold.DeclaringType!.GetMethod("HoldBase",stat)!,prefix:new HarmonyMethod(typeof(SpeechProbe).GetMethod("BaseHold")!));
        float Duration(bool bad=false)=>(float)hold.Invoke(null,new object[]{bad})!;
        foreach(var seconds in new[]{5f,8f}) {
            SpeechProbe.Seconds=seconds;
            Need(Duration()==seconds,"unrelated toast");
            Call("WhaleToast","Show","鲸歌　「测试短评。」",(Action<string>)(_=>{
                Need(Duration()==seconds+2 && Duration(true)==seconds+1,"whale or error timer");
            }));
            Need(Duration()==seconds,"leaked timer");
            try { Call("WhaleToast","Show","测试",(Action<string>)(_=>throw new InvalidOperationException())); }
            catch(TargetInvocationException e) when(e.InnerException is InvalidOperationException) {}
            Need(Duration()==seconds,"timer after exception");
        }
        Console.WriteLine("PASS NightRun.Toast.Hold: 5->7, 8->10; regular, errors and exception cleanup");
        bool Same(string a,string b)=>(bool)Call("WhaleVoice","Similar",a,b);
        Need(Same("店主，门又抢戏啦。","哎呀，门又抢戏了呢！"),"filler");
        Need(Same("店主，心跳也得收利息啦。","时间开始计息了哦。"),"same metaphor");
        Need(Same("店主，你的脚步声真好听。","你的脚步声可真好听呢！"),"small edit");
        Need(!Same("换弹这一拍，静得让人心慌。","你换弹的声音比钟还准。"),"shared action");
        var pools=(Dictionary<string,string[]>)T("WhaleVoice").GetField("Pools",stat)!.GetValue(null)!;
        foreach(string local in pools.Values.SelectMany(x=>x))
            Need(Call("WhaleLine","Parse",new JObject{["taunt"]=local})!=null,"unreplayable "+local);
        foreach(bool critical in new[]{false,true}) {
            var reactions=new HashSet<string>();
            for(int n=0;n<4;n++){
                var live=(Battle)Harness.Create(0,RunDifficulty.Master);
                var copy=(Battle)Harness.Create(0,RunDifficulty.Master);
                var packet=new JObject();
                Call("WhaleDialogue","Stage",live,Call("WhaleLine","Prepare",live,null!));
                Call("WhaleDialogue","Record",live,packet);
                Call("WhaleDialogue","Stage",copy,Call("WhaleLine","Parse",packet["whale_v1"]!));
                foreach(var fight in new[]{live,copy}) { fight.Round++; fight.Player.Hp=critical ? 1 : fight.Player.MaxHp/2; }
                var speech=(string)Call("WhaleDialogue","Finish",live,true);
                Need(pools[critical?"critical":"heavy"].Contains(speech) && reactions.Add(speech),"special reaction repeat");
                Need(speech==(string)Call("WhaleDialogue","Finish",copy,true),"special reaction replay");
            }
        }
        Console.WriteLine("PASS 4 critical + 4 heavy reactions across battles, including playback");
        var trial=(Battle)Harness.Create(0,RunDifficulty.Master);
        var msgs=new List<string>();
        for(int i=0;i<7;i++){
            Call("BattleMemory","Begin",trial);
            Set(Call("BattleMemory","Get",trial),"playerActions",new[]{"guard"});
            var repeated=Call("WhaleLine","Parse",new JObject{["taunt"]=i%2==0 ? "店主，心跳也得收利息啦。" : "时间开始计息了哦。"});
            var prepared=Call("WhaleLine","Prepare",trial,repeated);
            Call("WhaleDialogue","Stage",trial,prepared);
            trial.Round++;
            var spoken=(string)Call("WhaleDialogue","Finish",trial,true);
            Need(!string.IsNullOrEmpty(spoken)&&!msgs.Any(x=>Same(x,spoken)),"stale voice "+spoken);
            msgs.Add(spoken);
        }
        Need(msgs[0].Contains("利息") && msgs.Skip(1).All(x=>pools["guard"].Contains(x)),"wrong topic");
        Console.WriteLine("PASS "+pools.Values.Sum(x=>x.Length)+" local lines, 7 repeated inputs: "+string.Join(" / ",msgs));
    }
    foreach(var raw in new[]{"", "null","{}", "{bad", "{\"choices\":[]}","{\"choices\":[{\"message\":{\"content\":[]}}]}"}){
        Need(Call("DeepSeekRequest","Decode",raw,1L,null!)==null,"bad envelope");
    }
    string valid=new JObject{["choices"]=new JArray(new JObject{["message"]=new JObject{["content"]="{\"taunt\":\"店主，账单还热着呢。\"}"}})}.ToString();
    Need(((JObject)Call("DeepSeekRequest","Decode",valid,1L,null!))["taunt"]!=null,"valid envelope");
    Console.WriteLine("PASS valid response and six malformed HTTP 200 responses");
    harmony.Patch(T("WhaleDialogue").GetMethod("Finish",stat)!,postfix:new HarmonyMethod(typeof(SpeechProbe).GetMethod("Capture")!));
    foreach(bool ledger in new[]{false,true}){
        int count=0,steps=0,orders=0,applied=0,accepted=0,spoken=0;
        foreach(var level in new[]{RunDifficulty.Normal,RunDifficulty.Expert,RunDifficulty.Master})
        foreach(var map in (ledger?Sites.CartelSite.Group("cartel_boss"):Sites.Rat.Group("rat_boss")).Layouts)
        for(ulong seed=1;seed<=10;seed++){
            var rs=new RoomSetup{Map=map.Map,Boss=true,SiteId=ledger?Sites.CartelId:Sites.RatId,Difficulty=level,Switches=map.Switches,Reinforcements=map.Reinforcements,Loadout=new Loadout()};
            var b=new Battle(rs,new RulesConfig(),seed){RecordEvents=true};
            if(seed==1){
                var plan=ledger?Call("Director","MakeLedgerSchedule",b,false):Call("Director","MakeSchedule",b,b.Round+1,false);
                var job=Activator.CreateInstance(T("Director").GetNestedType("CardJob",inst)!,inst,null,
                    new object[]{plan,BattleAction.EndTurn()},null)!;
                bool Fresh(Battle current)=>(bool)Method(job,"Unchanged",current);
                Need(Fresh(b)&&!Fresh(b.Clone(91)),"same board, different instance");
                if(typeof(Unit).GetField("QuickDrawRound") is FieldInfo quick){
                    var before=quick.GetValue(b.Player);
                    quick.SetValue(b.Player,b.Round);
                    Need(!Fresh(b),"stale quick draw");
                    var decoded=RecCodec.Decode<Unit>(RecCodec.Encode(b.Player,RecCodec.Unit),RecCodec.Unit);
                    Need((int)quick.GetValue(decoded)! == b.Round,"quick draw round codec");
                    quick.SetValue(b.Player,before);
                    Need(Fresh(b),"restored quick draw");
                }
                b.HasCrowbar=!b.HasCrowbar;
                Need(!Fresh(b),"stale crowbar");
                b.HasCrowbar=!b.HasCrowbar;
                Need(Fresh(b),"crowbar restored");
                // The native recorder can replace arrays while encoding the player.
                int[]? Keys()=>typeof(Unit).GetField("Keys",inst|BindingFlags.Public)?.GetValue(b.Player) as int[];
                if(Keys() is {Length:>0}){
                    Keys()![0]++; Need(!Fresh(b),"stale keycard"); Keys()![0]--;
                    Need(Fresh(b),"keycard restored");
                }
                b.Player.SuppressLayers++;
                Need(!Fresh(b),"stale pressure");
                b.Player.SuppressLayers--;
                Need(Fresh(b),"restored state");
                b.Round++; Need(!Fresh(b),"different round"); b.Round--;
                var copy=b.Clone(b.Rng.State);
                var copyPlan=Call("Director","MakeSchedule",copy,copy.Round+1,false);
                var rngJob=Activator.CreateInstance(job.GetType(),inst,null,
                    new object[]{copyPlan,BattleAction.EndTurn()},null)!;
                Need((bool)Method(rngJob,"Unchanged",copy),"initial random state");
                copy.Rng.Next(32);
                Need(!(bool)Method(rngJob,"Unchanged",copy)&&Fresh(b),"independent random state");
                if(ledger){
                    var director=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
                    Set(director,"cardJob",job); Set(job,"LedgerPending",true);
                    b.HasCrowbar=!b.HasCrowbar;
                    Method(director,"BeginLedgerRequest",job);
                    Need(Get<object>(director,"cardJob")==null && Get<object>(job,"Request")==null &&
                         Get<string>(director,"status").Contains("重新结束回合"),"stale pending request sent");
                    b.HasCrowbar=!b.HasCrowbar;
                    Need(Fresh(b),"stale request changed battle");
                }
            }
            SpeechProbe.Lines.Clear();
            var rec=RoomRecorder.Start(b,rs,seed,null);
            var run=new Route{SiteId=rs.SiteId,Seed=seed,Difficulty=level};
            Call("AiParticipation","Register",b,run,new RouteNode{Id=1,Boss=true},false);
            var live=Call("AiParticipation","Get",b);
            Need((bool)Call("Director","MatchesLiveRoom",b,rs.SiteId,true,b),"live check");
            for(int j=0;j<10&&!b.IsOver&&!b.Cleared;j++){
                Call("BattleMemory","Begin",b);
                Method(live,"Begin",b.Round);object? movement=null;
                var plan=ledger?Call("Director","MakeLedgerSchedule",b,false):Call("Director","MakeSchedule",b,b.Round+1,false);
                var claims=(HashSet<int>)typeof(Battle).GetField("_claimed",inst)!.GetValue(b)!;
                var s=ledger?Call("LedgerSelection","Project",b,1):Call("TacticalBoard","Capture",b,b.Round+1,Call("CardSelection","NextOffers",b),Call("PlayerObservation","ForBoss",b,false,0),claims,null!);
                Call("BattleMemory","Attach",b,s);
                if(Get<object>(s,"Data")!=null && j!=3){
                    var data=JObject.FromObject(Get<object>(s,"Data"));
                    Need(((string)data["whale_cue"]!).Contains("店主"),"cue missing");
                    Need((int)data["battle_memory"]!["completed_rounds"]! == j,"memory missing");
                    if(j>=4 && j<=8)Need(data["battle_memory"]!["recent"]!.Any(x=>(int)x["round"]! == 4 && (bool)x["native_fallback"]!),"skip not recorded");
                    var ids=new JArray(data["next_cards"]!.GroupBy(x=>(int)x["unit_id"]!).Select(g=>g.First()["card_id"]!));
                    var moves=new JArray();
                    if(ledger)foreach(var a in data["current_actions"]!)moves.Add(a["options"]!.Last!["action_id"]!);
                    var reply=new JObject{["card_ids"]=ids,["action_ids"]=moves,["moves"]=data["suggested_moves"]};
                    reply["goal"]="目标验证"; reply["plan"]="计划验证"; reply["review"]="continue";
                    reply["taunt"]="店主，霓虹灯又闪啦。";reply["emotion"]="playful";
                    var model=Call("DeepSeekRequest","ParseOrders",reply,s,null!);
                    if(model!=null){
                        Set(plan,"Picks",Get<object>(model,"Cards"));
                        if(ledger){
                            Set(plan,"Current",Get<object>(model,"Actions"));
                            Set(plan,"BackupCards",Get<object>(model,"BackupCards"));
                            Call("BattleMemory","Stage",b,plan,null!,model);
                        }
                        else{var now=Call("Director","MakeSchedule",b,b.Round,false);movement=now;Set(now,"Claims",claims);Call("Director","StageRoundOrders",s,now,model);Call("BattleMemory","Stage",b,plan,now,model);}
                        Method(live,"Stage",plan,movement!,true);
                        Call("WhaleDialogue","StageOrders",b,plan,movement!,Call("WhaleLine","Prepare",b,Get<object>(model,"Line")));
                        slot.SetValue(null,plan);
                    }
                }
                try{Need(rec.Apply(b,BattleAction.EndTurn())&&!rec.Broken,"end turn");}
                finally{slot.SetValue(null,null);Call("MovementSelection","Forget",b);}
                applied+=Get<Dictionary<int,CardKind>>(plan,"Applied").Count;
            }
            accepted+=Get<int>(live,"Executed");
            var tape=rec.Finish(b,null);
            if(tape.Contains("whale_v1"))spoken++;
            Need(!tape.Contains("battle_memory")&&!tape.Contains("计划验证")&&!tape.Contains("目标验证"),"strategy leaked into tape");
            if(b.Cleared || b.IsOver)Need(Call("BattleMemory","Get",b)==null,"session survived end");
            if(tape.Contains(ledger?"ledger_director_v1":"rat_director_v1"))orders++;
            var said=SpeechProbe.Lines.ToArray();
            SpeechProbe.Lines.Clear();
            var r=RoomReplay.Run(tape,null);Need(r.Ok&&r.Matched==r.Steps,"replay "+r.FailWhat+r.Error);steps+=r.Matched;count++;
            Need(said.Length>0 && SpeechProbe.Lines.SequenceEqual(said),"live/replayed commentary mismatch "+string.Join("|",said)+" vs "+string.Join("|",SpeechProbe.Lines)+" "+ledger+" "+level+" "+seed+" steps="+r.Steps+" lines="+tape.Split("whale_v1").Length);
        }
        Console.WriteLine($"PASS stale reply guards Ledger={ledger}, session, inventory, pressure, round, RNG");
        Console.WriteLine($"Ledger={ledger} tapes={count} directed={orders} steps={steps} applied={applied} credited={accepted} dialogueTapes={spoken}");
        Need(count==60&&orders>0&&applied>0&&accepted>0&&spoken==orders,"insufficient coverage");
    }
}

public static class SpeechProbe
{
    public static float Seconds;
    public static bool BaseHold(bool __0,ref float __result) { __result=Seconds+(__0?1:0);return false; }
    public static readonly List<string> Lines=new();
    public static void Capture(string? __result) { if (__result!=null) Lines.Add(__result); }
}

internal static class Harness {
        internal const int StandardReserve = 120;
        internal const int PiercingReserve = 60;
        internal const int NonLethalReserve = 60;

        internal static Unit FixtureActor(Battle battle) => battle.Find(4);

        internal static Loadout PeacemakerLoadout(RulesConfig config)
        {
            var gun = GunMods.Spec("smg", new[] { "mag_10mm_smg" }, config)
                ?? throw new InvalidOperationException("Missing native Peacemaker");
            gun.Care = 1000;
            gun.Condition = MeleeCondition.New;
            gun.ConditionPct = 100;
            var loadout = new Loadout { Right = HeldItem.Of(gun) };
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.Standard)] = StandardReserve;
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.Piercing)] = PiercingReserve;
            loadout.Ammo[AmmoKeys.Key(gun.Caliber, AmmoKind.NonLethal)] = NonLethalReserve;
            return loadout;
        }

        internal static Battle Create(int layoutIndex, RunDifficulty difficulty)
        {
            var layouts = Sites.CartelSite.Group("cartel_boss").Layouts;
            if (layoutIndex < 0 || layoutIndex >= layouts.Length || layoutIndex > 1 ||
                (difficulty != RunDifficulty.Normal && difficulty != RunDifficulty.Expert && difficulty != RunDifficulty.Master))
                throw new ArgumentOutOfRangeException();
            var map = layouts[layoutIndex];
            var cfg = new RulesConfig();
            var loadout = PeacemakerLoadout(cfg);
            // The utility slot and the shutter unlock action read separate native flags.
            loadout.UtilityCrowbar = true;
            loadout.Crowbar = true;
            var battle = new Battle(new RoomSetup
            {
                Map = map.Map, Boss = true, SiteId = Sites.CartelId, Difficulty = difficulty,
                Switches = map.Switches, Reinforcements = map.Reinforcements,
                Loadout = loadout
            }, cfg, 1);
            if (!battle.LedgerRoom || battle.LedgerBoss == null)
                throw new InvalidOperationException("Missing Ledger boss");
            battle.RecordEvents = true;
            return battle;
        }


}
