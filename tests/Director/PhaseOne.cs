using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;

static class PhaseOne {
    const BindingFlags S=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
    const BindingFlags I=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static Array? fixture;
    static readonly List<(string Label,Action OnClick,bool Enabled,bool Primary,float X,float Y,float W,float H)> Buttons=new();
    public static void Capture(float x,float y,float w,float height,string text,Action click,bool enabled,bool primary)=>Buttons.Add((text,click,enabled,primary,x,y,w,height));
    public static IEnumerable<CodeInstruction> NoDrawing(IEnumerable<CodeInstruction> code) {
        // Keep the native callback guard. Replace only the rendering that follows it.
        var start=code.ToList();
        int call=start.FindIndex(i=>i.operand is MethodInfo m&&m.DeclaringType?.Name=="HiveButtons");
        if(call<0)throw new Exception("Missing native button guard");
        for(int i=0;i<=call;i++)yield return start[i];
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Nop).MoveLabelsFrom(start[call+1]);
        foreach(short i in new short[]{1,2,3,4,5,6,8,9})yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg,i);
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,typeof(PhaseOne).GetMethod(nameof(Capture)));
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    public static IEnumerable<CodeInstruction> NoUnityText(IEnumerable<CodeInstruction> code) {
        foreach(var op in code){
            if(op.operand is MethodInfo m && m.Name=="T" && m.ReturnType==typeof(string) && m.GetParameters()[0].ParameterType==typeof(string)) {
                for(int i=1;i<m.GetParameters().Length;i++)yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Pop);
            } else yield return op;
        }
    }
    static int testDay,testSave;
    public static bool FixtureDay(ref int __result){__result=testDay;return false;}
    public static bool FixtureSave(ref int __result){__result=testSave;return false;}
    public static bool SitesForTonight(ref object __result){__result=fixture!;return false;}
    static void Must(bool value,string what){if(!value)throw new Exception("Phase1: "+what);}
    internal static void Run(Assembly plugin,Harmony h,object director,SiteDef site,object sample) {
        Type T(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
        Type N(string name)=>typeof(Battle).Assembly.GetType("NightRun."+name,true)!;
        object C(string type,string method,params object[] a)=>T(type).GetMethod(method,S)!.Invoke(null,a)!;
        var board=N("TargetBoard");
        var card=sample.GetType();
        var getCards=board.GetMethod("get_Cards",S)!;
        var controller=T("ChallengeBridge").GetField("Active",S)!;
        string version=HiveTestVersion.Current;
        var id=card.GetField("Id",I)!;
        var tier=card.GetField("Tier",I)!;
        int Tier(object c)=>(int)board.GetMethod("DisplayTier",S)!.Invoke(null,new[]{c})!;
        bool Vertical(object c)=>(bool)board.GetMethod("Vertical",S)!.Invoke(null,new[]{c})!;
        foreach(string name in new[]{"StationTag","MarkSite"})
            Must(PatchProcessor.GetOriginalInstructions(board.GetMethod(name,S)!).Any(i=>i.Calls(board.GetMethod("DisplayTier",S)!)),"rating "+name);
        var spy=typeof(PhaseOne).GetMethod(nameof(SitesForTonight))!;
        var slots=board.GetField("BoardSlots",S)!;
        Must((int)slots.GetRawConstantValue()! == 3,"native lottery slots");
        var lottery=board.GetMethod("get_BaseCards",S)!;
        // Exercise the real draw before replacing the base selection with edge cases.
        var oldIds = new[]{Sites.RatId,Sites.ScavId,Sites.DenId,Sites.CartelId,Sites.UpperId};
        var upper=board.GetMethod("ById",S)!.Invoke(null,new object[]{Sites.UpperId})!;
        var unlockGate=card.GetField("Gate",I)!;
        var oldGate=unlockGate.GetValue(upper);
        var today=board.GetMethod("Today",S)!;
        var save=board.GetMethod("SaveSeed",S)!;
        var todaySpy=typeof(PhaseOne).GetMethod(nameof(FixtureDay))!;
        var saveSpy=typeof(PhaseOne).GetMethod(nameof(FixtureSave))!;
        h.Patch(today,prefix:new HarmonyMethod(todaySpy));
        h.Patch(save,prefix:new HarmonyMethod(saveSpy));
        try {
            C("Director","ConfigureHive",version);controller.SetValue(null,director);
            var canGo=board.GetMethod("CanGo",S)!;
            foreach(bool unlocked in new[]{false,true}) {
                unlockGate.SetValue(upper,(Func<bool>)(()=>unlocked));
                foreach(int world in new[]{0,391,10777})
                for(testDay=1;testDay<=30;testDay++){
                    testSave=world;
                    var drawn=Tonight.DrawSites(oldIds.Take(unlocked?5:4).ToList(),testDay,3,world);
                    var cards=((Array)getCards.Invoke(null,null)!).Cast<object>().ToArray();
                    Must(cards.Length==6 && cards.Count(c=>(string)id.GetValue(c)! ==site.Id)==1,"unique district");
                    var open=cards.Where(c=>(bool)canGo.Invoke(null,new[]{c})!).Select(c=>(string)id.GetValue(c)!);
                    Must(open.SequenceEqual(drawn.Append(site.Id)),"original lottery order");
                }
            }
            Console.WriteLine("PASS native board: 180 day/save/unlock cases");
        } finally {
            unlockGate.SetValue(upper,oldGate);
            board.GetField("_tonightCards",S)!.SetValue(null,null);
            h.Unpatch(today,todaySpy);h.Unpatch(save,saveSpy);
            C("HiveBoard","Reset");
        }
        h.Patch(lottery,prefix:new HarmonyMethod(spy));
        var button=board.GetMethod("Button",S)!;var draw=board.GetMethod("DrawGo",S)!;
        var render=typeof(PhaseOne).GetMethod(nameof(NoDrawing))!;var localize=typeof(PhaseOne).GetMethod(nameof(NoUnityText))!;
        h.Patch(button,transpiler:new HarmonyMethod(render));
        var drawBase=board.GetMethod("DrawGoBase",S)!;
        h.Patch(drawBase,transpiler:new HarmonyMethod(localize));
        C("HiveOptions","Decode","0,1,10,1,0,20,2,0,30,3,0",true);
        var closed=board.GetField("_closed",S)!;
        var before=closed.GetValue(null);
        try {
            C("Director","ConfigureHive",version);controller.SetValue(null,director);
            var session=N("RunSession");
            bool pack=session.GetMethod("OpenPack",S)!=null;
            var departure=PatchProcessor.GetOriginalInstructions(session.GetMethod("StartRun",S)!);
            foreach(string method in new[]{"Allow","Restore"})
                Must(departure.Any(i=>i.Calls(T("HiveDeparture").GetMethod(method,S)!)),"departure "+method);
            if(pack){
                var depart=session.GetMethod("DepartFromPack",S)!;
                var calls=PatchProcessor.GetOriginalInstructions(depart);
                Must(calls.Any(i=>i.Calls(session.GetMethod("StartRun",S)!)),"pack calls guarded departure");
            }
            for(int count=1;count<=Sites.All.Length;count++){
                fixture=Array.CreateInstance(card,count);
                for(int i=0;i<count;i++){
                    var o=Activator.CreateInstance(card)!;
                    id.SetValue(o,"base"+i);tier.SetValue(o,1);card.GetField("Built",I)!.SetValue(o,true);fixture.SetValue(o,i);
                }
                closed.SetValue(null,new HashSet<string>{"base0"});
                var a=(Array)getCards.Invoke(null,null)!;
                Must(a.Length==count+1 && fixture.Length==count,"append without replacing native selection");
                Must(ReferenceEquals(a,getCards.Invoke(null,null)) && ReferenceEquals(a,C("HiveBoard","Append",a)),"no duplicate");
                var extra=a.GetValue(count)!;
                Must((string)id.GetValue(extra)! == site.Id && (int)card.GetField("Rooms",I)!.GetValue(extra)! == 7,"site");
                Must((int)tier.GetValue(extra)! ==1 && Tier(extra)==2,"two skulls only on the board");
                Must(Vertical(extra) && !Vertical(a.GetValue(0)!),"vertical route");
                Must(Tier(a.GetValue(0)!)==1,"native tier");
                bool Can(object v)=>(bool)board.GetMethod("CanGo",S)!.Invoke(null,new[]{v})!;
                Must(!Can(a.GetValue(0)!) && Can(extra),"preserve closed status");
                for(int i=0;i<count;i++)Must(ReferenceEquals(a.GetValue(i),fixture.GetValue(i)),"native identity");
                board.GetField("_selected",S)!.SetValue(null,count);
                Must(ReferenceEquals(extra,board.GetProperty("Selected",S)!.GetValue(null)),"native selected card");
                Must((bool)C("HiveBoard","Is",extra)&&!(bool)C("HiveBoard","Is",a.GetValue(0)!),"settings scope");
                C("HiveEntry","Before",extra);Must(ReferenceEquals(T("HiveEntry").GetField("Drawing",S)!.GetValue(null),extra),"select");
                C("HiveEntry","Restore");Must(T("HiveEntry").GetField("Drawing",S)!.GetValue(null)==null,"clear selection");
                void Draw(object entry) {
                    Buttons.Clear();
                    draw.Invoke(null,new object?[]{null,100f,entry,0,null});
                    Must(Buttons.Count==2&&Buttons[0].W==420&&Buttons[1].W==180,"native slot widths");
                }
                Draw(extra);
                Must(Buttons[0].Label==(pack?"nightrun.pack.next":"nightrun.board.go")&&Buttons[1].Label=="nightrun.board.challenge"&&Buttons.All(btn=>btn.Enabled),"native go / challenge");
                var slotsForHive=Buttons.Select(b=>(b.Label,b.Primary,b.X,b.Y,b.W,b.H)).ToArray();
                if(count==1)CheckWindow(plugin,h,extra,a.GetValue(0)!,director);
                Draw(a.GetValue(0)!);
                Must(!Buttons[0].Enabled && !Buttons[1].Enabled && Buttons[1].Label=="nightrun.board.challenge","closed native destination");
                if(count>1){
                    Draw(a.GetValue(1)!);
                    Must(Buttons.All(btn=>btn.Enabled)&&Buttons.Select(b=>(b.Label,b.Primary,b.X,b.Y,b.W,b.H)).SequenceEqual(slotsForHive),"native challenge parity");
                }
                var departing=T("HivePatrol").GetField("Departing",S)!;
                Must(departing.GetValue(null)==null,"no departure while selecting or packing");
                object[] ordinary={a.GetValue(0)!,false}, first={extra,false}, second={extra,false};
                Must((bool)C("HiveDeparture","Allow",ordinary)&&!(bool)ordinary[1],"native departure untouched");
                Must((bool)C("HiveDeparture","Allow",first)&&(bool)first[1],"departure entered");
                try{
                    Must(!(bool)C("HiveDeparture","Allow",second)&&!(bool)second[1],"no reentry");
                    C("HiveDeparture","Restore",second[1]);
                    string savedProfile=(string)C("HiveOptions","Encode");
                    C("HiveBoard","CloseBoard");
                    Must(ReferenceEquals(departing.GetValue(null),extra) && savedProfile==(string)C("HiveOptions","Encode"),"preserve settings through close");
                }finally{C("HiveDeparture","Restore",first[1]);}
                Must(departing.GetValue(null)==null,"departure cleared");
                foreach(var patch in new[]{"0.3.5.3","0.3.5.20","0.3.6","0.3.6.1","0.3.10","0.3.10.25"}){
                    C("Director","ConfigureHive",patch);
                    var hotfixCards=(Array)getCards.Invoke(null,null)!;
                    Must((string)C("Director","DependencyError",patch,true)=="","boss control independent of plate API");
                    if(version is "0.3.5" or "0.3.5.1"){
                        // A newer manifest with the old DLL lacks PlateDrops. Do not expose a broken trip.
                        Must(ReferenceEquals(fixture,hotfixCards),"no partial board without plate API "+patch);
                        Must(!ReferenceEquals(Sites.ById(site.Id),site),"no site without plate API "+patch);
                        Must(!(bool)C("HiveDeparture","Allow",extra,false),"no departure without plate API "+patch);
                        continue;
                    }
                    Must(hotfixCards.Length==count+1 && ReferenceEquals(extra,hotfixCards.GetValue(count)),"hotfix board "+patch);
                    Must(ReferenceEquals(Sites.ById(site.Id),site),"hotfix site "+patch);
                    Must(Tier(extra)==2,"hotfix skulls "+patch);
                }
                foreach(var build in new[]{"0.2.9","0.4.0","0.30.1","0.3.5.3-beta","0.3.5.20.1","0.3.6-rc1",""}){
                    C("Director","ConfigureHive",build);
                    Must(ReferenceEquals(fixture,getCards.Invoke(null,null)),"disabled board "+build);
                    Must(Tier(extra)==1 && !Vertical(extra),"disabled map "+build);
                    Must(!ReferenceEquals(Sites.ById(site.Id),site),"disabled site lookup "+build);
                    Must(!(bool)C("HiveDeparture","Allow",extra,false),"disabled departure "+build);
                }
                C("Director","ConfigureHive",version);
            }
            Console.WriteLine($"PASS board: 1..{Sites.All.Length} native cards, original 3 lottery slots, closed, extra, repeated rebuild, selection, departure, disabled, middle column, 2 skulls, travel tier 1");
        } finally {
            controller.SetValue(null,null);C("Director","ConfigureHive",version);closed.SetValue(null,before);
            board.GetField("_selected",S)!.SetValue(null,0);
            h.Unpatch(drawBase,localize);h.Unpatch(button,render);h.Unpatch(lottery,spy);fixture=null;C("HiveBoard","Reset");
        }
        string profiles="0,0,10,1,0,20,2,0,30,3,0";
        Must((bool)C("HiveOptions","Decode",profiles,true),"profile");
        string saved="1,0,0,0,25,1,1,0,0,0";
        C("HiveOptions","Clear");Must((bool)C("HiveOptions","Decode",saved,false)&&(string)C("HiveOptions","Encode")==saved,"profile roundtrip");
        Must(!(bool)C("HiveOptions","Decode","1,2,100,100,1",false),"invalid data");
        C("HiveOptions","Decode",profiles,true);
        int[] Plan(ulong seed,int k,int d,object p,int force=-1)=>(int[])C("Frames","Draw",seed,k,d,p,force);
        int Kind(int v)=>v<5?0:v<8?1:v<11?2:3;
        var models=new HashSet<int>();
        int trips=0,rooms=0;
        for(int d=0;d<3;d++){
            var p=C("HiveOptions","Default");
            void Set(string name,object v)=>p.GetType().GetField(name,I)!.SetValue(p,v);
            var targets=new HashSet<int>();
            for(ulong seed=1;seed<=128;seed++)foreach(bool early in new[]{false,true}){
                Set("Early",early);
                int previous=-1;
                var breakerSlot=new int[7];
                for(int pct=0;pct<=100;pct+=5){
                    Set("Percent",pct);
                    int[] free=new int[7],count=new int[7];
                    for(int k=0;k<7;k++){
                        var skins=Plan(seed,k,d,p);
                        Must(skins.All(v=>v>=0&&v<=13&&Kind(v)!=1),"appearance bounds");
                        int guards=skins.Count(v=>Kind(v)==3);
                        int slot=Array.FindIndex(skins,v=>Kind(v)==3);
                        if(pct==0)breakerSlot[k]=slot;
                        else Must(slot==breakerSlot[k],"calibrators must never move or replace the breaker");
                        Must(guards<=1&&(early&&k<6||guards==0),"breaker reserved once");
                        if(k==1)Must(Kind(skins[0])==0,"protected F07");
                        free[k]=skins.Length-(k==1?1:0)-guards;
                        count[k]=skins.Count(v=>Kind(v)==2);
                        Must(count[k]<=free[k],"calibrators fit");
                        if(pct==100)Must(count[k]==free[k],"all available posts, no room limit");
                        if(pct==0)Must(count[k]==0,"zero percent");
                        if(seed<=4)Must(Plan(seed,k,d,p).SequenceEqual(skins),"stable placements");
                        models.UnionWith(skins);rooms++;
                    }
                    int n=free.Sum(),q=(int)Math.Round(n*pct/100d,MidpointRounding.AwayFromZero);
                    Must(count.Sum()==q&&q>previous,"seven-station total, every 5% adds at least one");
                    previous=q;
                    if(!early){
                        Must(n==28+7*d,"eligible posts");
                        if(pct==25)Must(q==new[]{7,9,11}[d],"one quarter");
                        if(pct==75)Must(q==new[]{21,26,32}[d],"three quarters");
                        if(pct==50)Must(q==new[]{14,18,21}[d],"half up");
                    }
                    for(int k=0;k<7;k++){
                        int floor=q*free[k]/n;
                        Must(count[k]==floor||count[k]==(q*free[k]+n-1)/n,"proportional share");
                        if(count[k]>floor)for(int j=0;j<7;j++)if(count[j]==q*free[j]/n)
                            Must(q*free[k]%n>=q*free[j]%n,"largest remainder first");
                    }
                    targets.Add(n);trips++;
                }
            }
            Must(targets.Count>=3,"early deployment varies total eligible posts");
            for(int k=0;k<7;k++){
                Set("Percent",100);Set("Early",true);
                int early=0;
                for(ulong seed=0;seed<200;seed++){
                    int guards=Plan(seed,k,d,p).Count(v=>Kind(v)==3);
                    Must(guards<=1,"early cap");early+=guards;
                }
                Must((k==6)==(early==0),"early placement");
                for(int force=0;force<4;force++){
                    var arr=Plan(834,k,d,p,force);
                    Must(Kind(arr[k==1?1:0])==force,"forced slot");
                    models.UnionWith(arr);
                }
            }
        }
        Console.WriteLine($"PASS percent allocation trips={trips} rooms={rooms}, 21 raw percentages including all four selectable levels, three tiers, early off/on, rounding, largest remainders and fixed breaker slots");
        Must(models.Count==14,"14 variants "+string.Join(",",models));
        var keys=(string[])T("ClawLooks").GetField("Keys",S)!.GetValue(null)!;
        Must(keys.Distinct().Count()==70,"asset aliases");
        var pose=N("BattleView").GetMethod("PoseLook",S);
        if(N("RunSession").GetMethod("OpenPack",S)!=null){
            Must(pose!=null && PatchProcessor.GetOriginalInstructions(pose).Any(i=>i.Calls(T("MachinePose").GetMethod("Allow",S)!)),"pose hook");
            foreach(string key in keys.Take(42)){
                object[] input={key,true};
                Must(!(bool)C("MachinePose","Allow",input)&&!(bool)input[1],"draw resolved machine sprite "+key);
            }
            foreach(string key in new[]{"nr_thief","nr_thief_gun","nr_merc","nr_cartel","nr_player","nrd_other"})
                Must((bool)C("MachinePose","Allow",key,false),"preserve native pose "+key);
            Console.WriteLine("PASS machine poses: 42 sprite keys, 6 unrelated keys unchanged");
        }
        Console.WriteLine("PASS 0/100%, protected F07, deployment, 14 models, 70 texture keys");
        var cfg=new RulesConfig();
        for(int d=0;d<3;d++){
            int guard=0;
            for(int turn=1;turn<=5+d;turn++)for(int gate=0;gate<6;gate++)
                if((bool)C("Frames","Guard",d,turn,gate))guard++;
            Must(guard==d+1,"guard count");
            for(int model=0;model<4;model++){
                var t=Activator.CreateInstance(T("Practice"),I,null,new object[]{0,d,834UL,model},null)!;
                var b=(Battle)t.GetType().GetField("Room",I)!.GetValue(t)!;
                var u=b.UnitAt(new Pos(5,8))!;
                Must((int)C("Frames","Model",b,u)==model,"F09 practice");
                var art=Activator.CreateInstance(T("ClawLooks"),I,null,new object[]{b,834UL},null)!;
                string Body(string method,string key)=>(string)art.GetType().GetMethod(method,I)!.Invoke(art,new object[]{u,key})!;
                var root="nrd_"+new[]{"claw","tracker","calibrator","breaker"}[model];
                Must(Body("Resolve","nr_thief").StartsWith(root)&&Body("Resolve","nr_thief_down").StartsWith(root)&&Body("Resolve","nr_thief_up").StartsWith(root),"pose");
                b.Player.Pos=new Pos(4,8);
                u.StunTurns=2;
                t.GetType().GetField("Looks",I)!.SetValue(t,art);
                var current=T("Practice").GetField("Current",S)!;current.SetValue(null,t);
                try { Must((bool)C("StripTrial","Allowed",t,u)&&
                (int)C("Recovery","Size",model)==new[]{0,1,1,2}[model],"four machines use their own size"); }
                finally {current.SetValue(null,null);}
                if(model==2)Must(Body("Resolve","nr_thief_gun_up").StartsWith(root),"armed pose");
                u.Down=true;if(model==2)Must(Body("ResolveBody","nr_thief_body_gun").StartsWith(root),"armed body");
                Must(Body("ResolveBody","nr_thief_body").StartsWith(root),"down");
            }
        }
        int trackers=0;
        for(ulong seed=0;seed<32;seed++){
            var t=Activator.CreateInstance(T("Practice"),I,null,new object[]{0,0,seed,-1},null)!;
            var b=(Battle)t.GetType().GetField("Room",I)!.GetValue(t)!;
            var u=b.UnitAt(new Pos(5,8))!;
            int initial=(int)C("Frames","Model",b,u);
            foreach(int alert in new[]{0,5,6,10,20,0}){
                b.AlertSolid=alert; C("Frames","Observe",b);
                Must((int)C("Frames","Model",b,u)==initial,"alert re-roll");
            }
            var s=C("Salvage","For",b);
            int beforeUnits=b.Units.Count;
            int spawned=(int)s.GetType().GetMethod("Spawn",I)!.Invoke(s,new object[]{b,2,true})!;
            bool warned=C("Frames","Notice",b)!=null;
            Must(b.Units.Count==beforeUnits+2-(warned?1:0)&&b.Units.Skip(beforeUnits).All(a=>(int)C("Frames","Model",b,a)!=1),"notice before entry");
            C("Frames","Arrive",b);
            Must(b.Units.Count==beforeUnits+2-(warned?1:0),"no early entry");
            b.Round++;C("Frames","Arrive",b);C("Frames","Arrive",b);
            int tr=b.Units.Skip(beforeUnits).Count(a=>(int)C("Frames","Model",b,a)==1);
            Must(tr==(warned?1:0),"one reserved slot after one round");
            Must(tr<=1 && spawned==2&&b.Units.Count==beforeUnits+2,"tracker replaces an existing slot");
            trackers+=tr;
        }
        Must(trackers>0 && trackers<32,"tracker eligibility");
        Console.WriteLine("PASS pressure-independent initial posts, reinforcement slots, small panel isolation");
        Console.WriteLine("PASS three grades, four forced models, F09, body and facing");
        C("HiveOptions","Decode","0,1,10,1,0,20,2,0,30,3,0",true);
    }
    static readonly List<(string key,float x,float y,float w,float h)> Rows=new();
    static int writes;
    static object? opened;
    static readonly List<(string label,float x,float y,float w,float h,Action click)> Footer=new();
    public static bool CaptureOpen(object __0){opened=__0;return false;}
    public static bool CaptureSave(ref bool __result){writes++;__result=true;return false;}
    public static bool CaptureRow(Challenge.Def __0,float __2,float __3,float __4,float __5,ref bool __7){
        if(__7)Rows.Add((__0.Key,__2,__3,__4,__5));
        // Native code records text, enabled and checked states before it asks Unity to draw.
        __7=false;return true;
    }
    public static bool CaptureButton(float __0,float __1,float __2,float __3,string __4,Action __7){
        Footer.Add((__4,__0,__1,__2,__3,__7));return false;
    }
    public static bool NoDelay()=>false;
    public static bool Seen(ref bool __result){__result=false;return false;}
    public static IEnumerable<CodeInstruction> Headless(IEnumerable<CodeInstruction> code){
        // Run the original area calculations, page layout, both row loops and footer.
        // Omit layer creation, graphics calls, the divider, page widgets and tooltip.
        var a=code.ToList();
        int Find(int start,Predicate<CodeInstruction> pred){
            int i=a.FindIndex(start,pred);
            if(i<0)throw new Exception("ChallengeWindow.Draw changed at "+start);
            return i;
        }
        int Call(int start,string name)=>Find(start,x=>x.operand is MethodInfo m && m.Name==name);
        int init=Find(0,x=>x.operand is FieldInfo f&&f.Name=="_cfg");
        int end=Call(init,"get_WinH");
        int pad=Call(end,"Add")+1;
        int list=Find(pad,x=>x.operand is ConstructorInfo c&&c.DeclaringType==typeof(List<Challenge.Def>));
        int divider=Call(Call(list,"DrawRow")+1,"DrawRow")+1;
        int low=Call(divider,"Box")+2;
        int last=Call(low,"DrawRow");
        int stop=Find(last,x=>x.opcode==System.Reflection.Emit.OpCodes.Blt || x.opcode==System.Reflection.Emit.OpCodes.Blt_S)+1;
        int footer=Call(stop,"DrawReward")+1;
        int finish=Call(Call(footer,"Button")+1,"Button")+1;
        foreach(var range in new[]{(init,end),(pad,pad+4),(list,divider),(low,stop),(footer,finish)})
            for(int i=range.Item1;i<range.Item2;i++)yield return a[i];
        yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ret);
    }
    static void CheckWindow(Assembly plugin,Harmony h,object extra,object other,object director){
        Type T(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
        Type N(string name)=>typeof(Battle).Assembly.GetType("NightRun."+name,true)!;
        var w=N("ChallengeWindow");
        MethodInfo M(string name)=>w.GetMethod(name,S)!;
        FieldInfo F(string name)=>w.GetField(name,S)!;
        object? Call(string method,params object[] args)=>M(method).Invoke(null,args);
        var hooks=new List<(MethodInfo,MethodInfo)>();
        void Patch(MethodInfo orig,string name,bool convert=false){
            var hook=typeof(PhaseOne).GetMethod(name)!;
            var choice=new HarmonyMethod(hook){priority=Priority.Last};
            if(convert)h.Patch(orig,transpiler:choice);else h.Patch(orig,prefix:choice);
            hooks.Add((orig,hook));
        }
        var original=Challenge.All.Select(d=>d.Key).ToArray();
        var cfg=new RulesConfig();
        string Saved()=>(string)T("HiveOptions").GetMethod("Encode",S)!.Invoke(null,null)!;
        string start=Saved();
        var isAI=T("Director").GetField("liveHive",I)!;
        bool ai=(bool)isAI.GetValue(director)!;
        string[] expected={"expert","master","hive_ai","hive_value","hive_count"};
        var progress=T("HiveProgress");
        void Progress(int stage,int cap){
            progress.GetField("Stage",S)!.SetValue(null,stage);
            progress.GetField("Cap",S)!.SetValue(null,cap);
        }
        object Draft()=>T("HiveChallenge").GetProperty("Current",S)!.GetValue(null)!;
        void Page(bool settings)=>T("HiveChallenge").GetMethod("Page",I)!.Invoke(Draft(),new object[]{settings});
        int Total()=> (int)T("HiveWindow").GetMethod("Total",S)!.Invoke(null,new object[]{F("_pick").GetValue(null)!})!;
        var texts=(List<string>)F("DevTexts").GetValue(null)!;
        var previous=Loc.Lookup;
        try{
            Patch(M("DrawBase"),nameof(Headless),true);
            Patch(M("DrawRow"),nameof(CaptureRow));
            Patch(M("Button"),nameof(CaptureButton));
            Patch(M("Redraw"),nameof(NoDelay));
            Patch(M("NeedDifficultyIntro"),nameof(Seen));
            Patch(T("HiveOptions").GetMethod("Save",S)!,nameof(CaptureSave));
            Patch(N("RunSession").GetMethod("OpenChallenge",S)!,nameof(CaptureOpen));
            Buttons[1].OnClick();Must(ReferenceEquals(opened,extra),"native challenge callback");
            Loc.Lookup=(k,a)=>k;
            Progress(0,0);
            Must((string)Call("BoardValue",new List<string>(),0,0,"local.rat_director.hive09",cfg)! =="nightrun.board.tonight_none","native empty board value");
            Must((string)Call("BoardValue",new List<string>(),0,0,Sites.RatId,cfg)! =="nightrun.board.tonight_none","native status unchanged");
            F("_cfg").SetValue(null,cfg);
            void Open(object card,string id){
                F("_card").SetValue(null,card);
                F("_pick").SetValue(null,new ChallengePick(id,Array.Empty<string>(),0,true,false,false,cfg));
                F("_page").SetValue(null,0);
            }
            ChallengePick Pick()=>(ChallengePick)F("_pick").GetValue(null)!;
            void Render(){
                Rows.Clear();Footer.Clear();texts.Clear();Call("Draw");
                Must(Footer.Count==2&&Footer[0].label=="nightrun.challenge.ok"&&Footer[1].label=="nightrun.common.cancel","shared confirm/cancel");
                Must(Footer[0].w==Footer[1].w&&Footer[0].x+Footer[0].w<Footer[1].x&&Footer[0].y==Footer[1].y,"native footer alignment");
                foreach(var r in Rows){
                    Must(r.x>=8&&r.x+r.w<=1172&&r.y>=90&&r.y+r.h<Footer[0].y,"row bounds "+r);
                    foreach(var b in Rows.Where(t=>t.key!=r.key))
                        Must(r.x+r.w<=b.x||b.x+b.w<=r.x||r.y+r.h<=b.y||b.y+b.h<=r.y,"overlap "+r+" "+b);
                }
            }
            void Toggle(string key)=>Call("Toggle",key);
            void Step(string key,int by)=>Call("Step",key,by);
            void Has(string key,string text)=>Must(texts.Any(s=>s.StartsWith("条件 "+key+"｜")&&s.Contains(text)),"missing "+key+" "+text+" "+string.Join(" / ",texts));
            Open(extra,"local.rat_director.hive09");Render();
            Must(Pick().Locked&&Total()==0,"initial locked");Toggle("expert");Toggle("hive_hardened");
            Must(Pick().Difficulty==RunDifficulty.Normal&&Total()==0,"locked toggles");F("_page").SetValue(null,1);Render();Has("hive_percent","灰");Has("hive_alarm","灰");Step("hive_percent",1);Toggle("hive_alarm");Must(Total()==0,"locked edits rejected");Footer[1].click();
            Progress(1,3);Open(extra,"local.rat_director.hive09");Render();
            Must(!Pick().Locked&&!Pick().ExpertCleared&&Pick().Cap==33,"expert gate");
            Toggle("master");Must(Pick().Difficulty==RunDifficulty.Normal,"master locked");
            Toggle("expert");Must(Total()==5&&Pick().LevelNow("tough")==1&&Pick().LevelNow("fierce")==1,"native expert bundle");
            Step("tough",1);Must(Total()==6,"increment above bundle");Step("tough",-1);
            Toggle("hive_hardened");Toggle("hive_early");Toggle("hive_alarm");Must(Total()==10,"single counted score");
            Must((int)T("HiveWindow").GetMethod("Paid",S)!.Invoke(null,new object[]{Pick()})! ==10,"full paid score");
            Footer[1].click();Progress(2,9);Open(extra,"local.rat_director.hive09");Render();
            Must(!Pick().Locked&&Pick().ExpertCleared&&Pick().Difficulty==RunDifficulty.Normal,"hive available");
            Must(Rows.Select(r=>r.key).SequenceEqual(new[]{"expert","master"}.Concat(Challenge.All.Where(x=>!x.IsDifficulty).Take(8).Select(x=>x.Key))),"native first page");
            Has("crowded","灰");Toggle("crowded");Must(Total()==0,"fixed slots");
            F("_page").SetValue(null,1);Render();
            Must(texts.Contains("页｜2/2")&&Rows.Skip(5).Select(r=>r.key).SequenceEqual(new[]{"hive_early","hive_hardened","hive_percent","hive_alarm"}),"site options");
            Has("hive_percent","0%");Has("hive_alarm","没勾");Has("hive_early","没勾");
            Has("hive_percent","校准者替换百分比");
            Must(((string)Call("Desc","hive_percent",cfg)!).Contains("破障者优先"),"priority in native description");
            Must(!Rows.Any(r=>r.key=="hive_limit"||r.key=="hive_chance"),"retired rows absent");
            Has("hive_early","提前部署破障者");Has("hive_hardened","加装护甲板");
            Must(((string)Call("Desc","armor",cfg)!).Contains("加装护甲板"),"native armor disabled with explanation");
            Toggle("armor");Must(Total()==0,"native plate challenge suppressed");
            Has("hive_alarm","固定报警器");
            Toggle("hive_percent");Render();Has("hive_percent","25%");Must(Total()==1,"one-quarter increment");
            Toggle("hive_percent");Must(Total()==0,"return to free defaults");
            for(int tier=0;tier<=2;tier++){
                string difficulty=tier==1?"expert":"master";
                if(tier>0)Toggle(difficulty);
                F("_page").SetValue(null,1);
                for(int i=0;i<=5;i++){
                    if(i>0)Step("hive_percent",1);
                    Render();
                    Has("hive_percent",(Math.Min(4,i)*25)+"%");
                    string desc=(string)Call("Desc","hive_hardened",cfg)!;
                    Must(desc.Contains("破障者"+new[]{"标准","特种","重型"}[tier])&&desc.Contains("移动 -1 格")==(tier==2),"plate tier "+tier);
                    Must((string)T("HiveChallenge").GetMethod("Value",I)!.Invoke(Draft(),new object[]{"hive_percent"})! == (Math.Min(4,i)*25)+"%","exact percentage");
                    Must(Total()==new[]{0,5,9}[tier]+Math.Min(4,i),"four paid steps "+tier+"/"+i);
                }
                for(int i=0;i<5;i++)Step("hive_percent",-1);
                Render();Has("hive_percent","0%");
                if(tier>0)Toggle(difficulty);
            }
            Page(true);Render();
            Must(Rows.Select(r=>r.key).SequenceEqual(expected)&&Rows.Select(r=>r.x).Distinct().Count()==2,"settings two columns "+string.Join(",",Rows.Select(r=>r.key)));
            var layout=Rows.Take(2).ToArray();
            Has("hive_ai","据点 AI 指挥");Must(texts.Contains("页｜1/1"),"separate settings");
            Has("hive_value","100%");Has("hive_count","100%");
            Step("hive_value",1);Step("hive_count",-1);Render();
            Has("hive_value","105%");Has("hive_count","95%");Must(Total()==0,"manual rates never score");
            Toggle("hive_rewards_reset");Render();Has("hive_value","100%");Has("hive_count","100%");
            Toggle("hive_ai");Page(false);F("_page").SetValue(null,1);
            void AddExpert(){
                Toggle("expert");Step("hive_percent",1);Toggle("hive_alarm");Toggle("hive_early");
                F("_page").SetValue(null,1);Render();
                Has("hive_percent","25%");Has("hive_early","勾着");Has("hive_alarm","勾着");
                Must(Total()==9,"5 expert + 1 + 1 + 2");
            }
            AddExpert();
            Must(Saved()==start&&(bool)isAI.GetValue(director)! ==ai&&writes==0,"no live edits");
            Toggle("master");F("_page").SetValue(null,1);Render();Has("hive_percent","0%");Has("hive_alarm","没勾");
            for(int i=0;i<23;i++){Step("hive_percent",1);}
            Render();Has("hive_percent","100%");Must(Total()==9+4,"master ceiling");
            for(int i=0;i<23;i++){Step("hive_percent",-1);}
            Render();Has("hive_percent","0%");Must(Total()==9,"master floors");
            Toggle("master");F("_page").SetValue(null,1);Render();Must(Pick().Difficulty==RunDifficulty.Normal,"back to normal");Has("hive_percent","0%");
            Toggle("expert");F("_page").SetValue(null,1);Render();Has("hive_percent","25%");Has("hive_alarm","勾着");
            for(int i=0;i<21;i++){Step("hive_percent",1);}
            Toggle("hive_hardened");
            foreach(string k in new[]{"tough","fierce","meds"})for(int i=0;i<5;i++)Step(k,1);
            foreach(string k in new[]{"noinsure","light","wound","fast","first"})Toggle(k);
            Render();Has("hive_percent","100%");
            Must(Pick().Points()==24&&Total()==33&&Pick().Cap==33,"expert all available choices at maximum");
            Must((int)T("HiveWindow").GetMethod("Paid",S)!.Invoke(null,new object[]{Pick()})! ==33,"all 33 points paid");
            Must(((string)Call("CapHelp",33,Pick().SiteId,cfg)!).Contains("33"),"hive help shows actual maximum");
            Toggle("master");
            Toggle("hive_early");Toggle("hive_alarm");Toggle("hive_hardened");
            for(int i=0;i<4;i++)Step("hive_percent",1);
            foreach(string k in new[]{"tough","fierce","meds"})for(int i=0;i<5;i++)Step(k,1);
            Render();
            Must(Pick().Points()==26&&Total()==35&&Pick().Cap==33,"master all available choices "+Total());
            Must((int)T("HiveWindow").GetMethod("Paid",S)!.Invoke(null,new object[]{Pick()})! ==33,"master capped payout");
            Must((bool)T("HiveWindow").GetMethod("Over",S)!.Invoke(null,new object[]{Pick()})!,"master over");
            var warning=(string)T("HiveWindow").GetMethod("Text",S)!.Invoke(null,new object[]{"nightrun.challenge.over_warn",Array.Empty<object>()})!;
            Must(warning.Contains("33 点")&&warning.Contains("2 点")&&!warning.Contains("提升至"),"fixed cap warning");
            Console.WriteLine("PASS UI off -> 25/50/75/100% across three difficulties, master 35 paid 33, over 2");
            Footer[1].click();Must(Saved()==start&&writes==0&&(bool)isAI.GetValue(director)! ==ai,"cancel discards");
            Open(extra,"local.rat_director.hive09");Render();AddExpert();
            var keys=Pick().Entries();
            Must(keys.All(k=>!k.Contains("hive_"))&&Pick().Points()==Challenge.Total(new[]{Challenge.Expert},Pick().SiteId,cfg),"no custom score or key leakage");
            bool callback=false;
            F("_onConfirm").SetValue(null,(Action<List<string>>)(entries=>{
                Must(keys.SequenceEqual(entries),"native confirmation keys");
                N("TargetBoard").GetMethod("WriteChallenge",S)!.Invoke(null,new object[]{extra,entries});
                callback=true;
            }));
            Footer[0].click();
            Must(callback&&Saved()=="1,0,0,0,25,1,1,0,0,0"&&writes==1,"confirm once "+Saved());
            Open(extra,"local.rat_director.hive09");Render();F("_page").SetValue(null,1);Render();Has("hive_percent","25%");Must(Total()==9,"confirmed score");
            Toggle("hive_rewards_reset");Render();Has("hive_percent","0%");Has("hive_early","没勾");Has("hive_alarm","没勾");Must(Total()==5,"reset keeps native bundle");
            Footer[1].click();
            Open(other,Sites.RatId);Render();
            Must(layout.SequenceEqual(Rows.Take(2))&&Pick().Locked&&Rows.Count>8&&Rows.All(r=>!r.key.StartsWith("hive_")),"native rows/lock restored");
            Must(Challenge.All.Select(d=>d.Key).SequenceEqual(original)&&writes==1,"native data untouched");
            Call("Close",false);
            Console.WriteLine("PASS shared ChallengeWindow.Draw + DrawRow, two columns, native rows + 4 unique, expert 24+9=33, settings panel, lock/cap/score, +/- bounds, defaults, confirm/cancel, reopen, native isolation");
        }finally{
            Loc.Lookup=previous;
            foreach(var (orig,hook) in hooks.AsEnumerable().Reverse())h.Unpatch(orig,hook);
            T("HiveOptions").GetMethod("Decode",S)!.Invoke(null,new object[]{start,false});
        }
    }

}
