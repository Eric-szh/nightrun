using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NightRun.Rules;
using Newtonsoft.Json.Linq;

internal sealed class ChipFixture:GameItem {
    ChipFixture():base("",null){}
    public override void Destroy(){}
    public override void Validate(){modifiedState=state.Clone();}
    public static bool Sync(GameItem __instance){
        if(!(__instance is ChipFixture))return true;
        __instance.Validate();return false;
    }
    public static ChipFixture Make(string id){
        var item=(ChipFixture)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ChipFixture));
        item.identifier=id;item.state=new TagSystem();item.Validate();return item;
    }
}
internal static class HiveLootTests {
    static readonly Dictionary<string,string> Saved=new();
    static int Writes;
    static readonly Dictionary<string,string> Legacy=new();
    static bool LoadData(string __0,string __1,string __2,ref string __result){
        var source=__0=="local.nightrun_rat_director"?Legacy:Saved;
        __result=source.TryGetValue(__1,out var value)?value:__2;return false;
    }
    static bool SaveData(string __0,string __1,string __2){
        Need(__0=="nightrun","never write to legacy ID");
        Saved[__1]=__2;Writes++;return false;
    }
    static bool Quiet()=>false;
    static void Need(bool ok,string msg){if(!ok)throw new Exception("R16 "+msg);}
    static readonly BindingFlags S=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    static readonly BindingFlags I=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    // Use the live GameItemElement resolver patched by HiveTrial.PatchAll, replacing
    // only native texture lookups and rendering with identity-based sentinels.
    static readonly UnityEngine.Sprite ChipSprite=(UnityEngine.Sprite)
        System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UnityEngine.Sprite));
    static GameItemElement? view;
    static object? hitImage;
    static int refreshes;
    static string? loaded;
    static bool fail,refreshFailed;
    static readonly Dictionary<string,UnityEngine.Texture2D> OriginalArt=new();
    static bool badTexture;
    static readonly HashSet<string> highResKeys=new();
    static bool CaptureDisplay(UnityEngine.Texture2D __0,UnityEngine.Rect __1,float __2,ref UnityEngine.Sprite __result){
        if(badTexture)throw new InvalidOperationException("bad texture");
        string k=OriginalArt.Single(t=>ReferenceEquals(__0,t.Value)).Key;
        if(__1.x<0||__1.y<0||__1.x+__1.width>627||__1.y+__1.height>627||
            __1.width!=__1.height||__1.width<500||Math.Abs(__1.width*100f/__2-32f)>0.001f)
            throw new Exception("invalid native size "+k);
        highResKeys.Add(k);
        loaded=k;__result=ChipSprite;return false;
    }
    static bool NativeSprite(ref UnityEngine.Sprite __result){__result=Probe.CardSprite;return false;}
    // Uninitialized MonoBehaviours have no Unity native object in the offline runner.
    static bool RenderExists(UnityEngine.Object __0,UnityEngine.Object __1,ref bool __result){
        if(!ReferenceEquals(__1,null) || view is null ||
            !(ReferenceEquals(__0,view.background)||ReferenceEquals(__0,view.fakeBackground)||
              ReferenceEquals(__0,hitImage)))return true;
        __result=!ReferenceEquals(__0,null);return false;
    }
    static bool ChipLoad(string __0,int __1,int __2,ref UnityEngine.Sprite __result){
        loaded=__0;
        if(fail || __1!=32 || __2!=32)throw new InvalidOperationException("unavailable chip art");
        __result=ChipSprite;return false;
    }
    static bool SyncView(GameItem __instance){
        if(!ReferenceEquals(__instance,view))return true;
        __instance.modifiedState=__instance.state.Clone();return false;
    }
    static bool Refresh(GameItemElement __instance){
        if(!ReferenceEquals(__instance,view))return true;
        refreshes++;
        if(refreshFailed)throw new InvalidOperationException("view unavailable");
        return false;
    }
    static void TestChipArt(Assembly plugin,JObject doc){
        Type T(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
        var patch=new HarmonyLib.Harmony("test.hive.chip.art");
        void Stub(MethodInfo m,string method)=>patch.Patch(m,prefix:new HarmonyLib.HarmonyMethod(typeof(HiveLootTests).GetMethod(method,S)!));
        var art=T("HiveChipArt");
        var cache=(IDictionary)art.GetField("Sprites",S)!.GetValue(null)!;
        var warned=(HashSet<string>)art.GetField("Warned",S)!.GetValue(null)!;
        var resolver=typeof(GameItemElement).GetMethod("ResolveItemSprite",I)!;
        var learn=T("HiveLearningChips").GetMethod("Learn",S)!;
        string? Key(GameItem it)=>(string?)art.GetMethod("Key",S)!.Invoke(null,new object[]{it});
        const string uses="NRD_LEARN3_USES";
        const string root="local.rat_director.hive09.chip.";
        var mod=ModLoader.Mods.Single(m=>m.Manifest.ID=="nightrun");
        var originalTextures=mod.Textures;
        try{
            mod.Textures=OriginalArt;
            Stub(art.GetMethod("CreateDisplay",S)!,nameof(CaptureDisplay));
            Stub(typeof(GameItemElement).GetMethod("ResolveSpriteByName",I)!,nameof(NativeSprite));
            Stub(typeof(GameItemElement).GetMethod("ValidatePartialSprite",I)!,nameof(Refresh));
            Stub(typeof(UnityEngine.Object).GetMethod("op_Inequality",S)!,nameof(RenderExists));
            Stub(typeof(GameItem).GetMethod("ValidateShapeState",I)!,nameof(SyncView));
            Stub(T("DistrictArt").GetMethod("Load",S)!,nameof(ChipLoad));
            view=(GameItemElement)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(GameItemElement));
            foreach(var prop in new[]{"background","fakeBackground"})
                typeof(GameItemElement).GetProperty(prop,I)!.SetValue(view,
                    System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(TreeNodeRender)));
            var imageProperty=typeof(TreeNodeRender).GetProperty("image",I)!;
            var image=hitImage=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(imageProperty.PropertyType);
            imageProperty.SetValue(view.background,image);
            var threshold=image.GetType().GetProperty("alphaHitTestMinimumThreshold",I)!;
            view.SetSprite("Items/items_module","module_black_5");
            void Restore(string id,TagSystem saved){
                view!.identifier=id;view.state=saved.Clone();view.modifiedState=saved.Clone();
            }
            void Check(string? expected,bool missing=false){
                cache.Clear();loaded=null;fail=missing;
                // Reset to the stock GameItemElement constructor value for each resolve.
                threshold.SetValue(image,1e-5f);
                var result=resolver.Invoke(view,null);
                Need((float)threshold.GetValue(image)! == (expected==null ? 1e-5f : 0f),
                    "chip hit box or ordinary item isolation: "+view!.identifier+" "+expected);
                Need(loaded==expected && ReferenceEquals(result,missing||expected==null?Probe.CardSprite:ChipSprite),
                    "resolve "+expected+" actual="+loaded);
                Need(view!.spritePath=="module_black_5" && view.spriteAtlasPath=="Items/items_module" && !view.useSpriteFromMod,"native save fields");
            }
            Restore("ordinary_module",new TagSystem());Check(null);
            Restore(root+"unknown",new TagSystem());Check(null);
            foreach(var (name,b,c) in new[]{("doubao",2,4),("gemini",5,10),("deepseek",7,13),("gpt",10,20)}){
                var id=root+name;var def=doc["catalog"]![id]!["learning"]!;
                int Cap(string stat)=> (int)Math.Ceiling((double)def[stat+"Cap"]!/(int)def[stat+"PerUse"]!);
                Need(c==Math.Max(Cap("performance"),Cap("quality")) && (int)def["usesToMax"]! == c,"dual cap "+name);
                var other=ChipFixture.Make(id);
                var stem="nrd_chip_"+name+"_";
                Restore(id,new TagSystem());refreshes=0;
                Check(stem+"a",true);Check(stem+"a",true);Check(stem+"a");
                Need(warned.Contains(stem+"a"),"warn once "+name);
                foreach(char stage in "abc")OriginalArt.Add(stem+stage+"_hd",
                    (UnityEngine.Texture2D)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UnityEngine.Texture2D)));
                badTexture=true;Check(stem+"a");badTexture=false;
                for(int j=0;j<=c+1;j++){
                    string expected=stem+(j>=c?"c":j>=b?"b":"a");
                    if(j>0){
                        bool Learn()=> (bool)learn.Invoke(null,new object[]{view!,"art"+j})!;
                        refreshFailed=j==b && name=="gemini";
                        Need(Learn()==(j<=c) && !Learn(),"single event "+name);
                        refreshFailed=false;
                    }
                    Need(refreshes==(j>=c?2:j>=b?1:0),"refresh count "+name+" "+j+" got "+refreshes);
                    Need(Key(view)==expected && Key(other)==stem+"a","instance isolation "+name);
                    Check(expected+"_hd");
                    var saved=view.state.Clone();
                    Restore(id,saved);Check(expected+"_hd");
                }
                foreach(int n in new[]{-1,999}){
                    var old=ChipFixture.Make(id);
                    old.ModifyTag(uses,t=>t.SetInt(n),false);
                    Restore(id,old.state);Check(stem+(n<0?"a_hd":"c_hd"));
                }
            }
            Need(warned.Count==9 && warned.Contains("refresh"),"bounded fallback warnings");
            Need(highResKeys.Count==12,"HD lookup coverage");
            Console.WriteLine("PASS chip hit box: all stages, restored tags, fallback, ordinary and unknown item isolation");
            Console.WriteLine("PASS original HD: 12 texture identities, square source windows, 32 logical pixels, fallback and retry");
            Console.WriteLine("PASS chip art: 12 stage keys, 4 dual caps, 8 refreshes, duplicate work, same-model isolation, restored tags, native paths, ordinary items, missing art retry and refresh exception");
        }finally{patch.UnpatchAll(patch.Id);mod.Textures=originalTextures;OriginalArt.Clear();highResKeys.Clear();
            cache.Clear();warned.Clear();view=null;hitImage=null;fail=false;refreshFailed=false;badTexture=false;}
    }
    internal static void Run(Assembly plugin,SiteDef site,RulesConfig cfg){
        Type T(string name)=>plugin.GetType("NightRunRatDirector."+name,true)!;
        object Field(object o,string name)=>o.GetType().GetField(name,I)!.GetValue(o)!;
        object Call(string type,string method,params object[] args)=>T(type).GetMethod(method,S)!.Invoke(null,args)!;
        using var input=new StreamReader(plugin.GetManifestResourceStream("HiveLootPlan.json")!);
        var doc=JObject.Parse(input.ReadToEnd());
        var rates=T("HiveRates");
        var ctor=T("HiveLoot+Trip").GetConstructors(I).Single();
        var rateCtor=rates.GetConstructors(I).Single();
        var generate=T("HiveLoot+Trip").GetMethod("Generate",I)!;
        var history=T("HiveLoot").GetField("Trips",S)!.GetValue(null)!;
        object Lookup(Route r){
            object[] args={r,null!}; Need((bool)history.GetType().GetMethod("TryGetValue")!.Invoke(history,args)!,"no trip");return args[1];
        }
        var ledger="HiveChipSettlement";
        Call("HiveRates","Clear");
        Need((bool)Call("HiveGrants","Start"),"site preflight");
        foreach(string denied in new[]{"surgery_tool","rare_electronic","system_uncapped_neural_core","skincare_cream","loot_crate_service","portable_water_purifier"}){
            Need((bool)Call("HiveGrants","Blocked",0,denied,false),"grant "+denied);
            Need((bool)Call("HiveGrants","Blocked",0,denied,true),"cache "+denied);
        }
        Need(!(bool)Call("HiveGrants","Blocked",0,"common_electronic",true),"cache fallback");
        Need(!(bool)Call("HiveGrants","Blocked",1,"surgery_tool",false),"expert equipment");
        int samples=int.Parse(Environment.GetEnvironmentVariable("HIVE_SAMPLES")??"250");
        int options=0;
        Route Blank(int d){
            var r=Sites.Generate(site.Id,new Rng(345),0,cfg);
            RoomBudget.Assign(r,(RunDifficulty)d,cfg);
            Challenge.Apply(r,d==0?new List<string>():new List<string>{d==2?"master":"expert"},site,cfg);
            Need((int)r.Difficulty==d,"level");return r;
        }
        void Plan(Route r,ulong seed){BoxLoot.Plan(r,site.Id,0,new LootTrip(),cfg,new Rng(seed),null);}
        string OldStock(string prefix,string snapshot){
            var fields=snapshot.Split(':',5);
            var data=fields[2]+":"+fields[3].Substring(2)+":"+fields[4];
            return prefix+Call("HiveScoutWrite","Check",data)+":"+data;
        }
        var root=doc["difficultyPlans"]!;
        foreach(int d in Enumerable.Range(0,3)){
            var p=root[new[]{"Normal","Expert","Master"}[d]]!;
            var blocked=new HashSet<string>(p["deniedPoolKeys"]!.Values<string>()!);
            blocked.UnionWith(doc["gates"]!["allLevelsExcluded"]!.Values<string>()!);
            var r=Blank(d);
            Plan(r,1234);
            var trip=Lookup(r);
            var text=Scouting.Encode(r);
            Need(text.StartsWith("NRD30:"),"scout metadata");
            Plan(r,789);Need(Scouting.Encode(r)==text,"plan once");
            var legacyText=text.Split(':',5)[4];
            var legacy=Blank(d);
            Need(Scouting.Decode(legacy,"NRD15:"+Call("HiveScoutWrite","Check",legacyText)+":"+legacyText),"read old snapshot");
            string old=Scouting.Encode(legacy);
            Need(old=="NRD15:"+Call("HiveScoutWrite","Check",legacyText)+":"+legacyText,"old exact");
            Plan(legacy,999);
            Need(Challenge.ApplyBoxes(legacy,12,0,new LootTrip(),new Rng(1),cfg)==0&&Scouting.Encode(legacy)==old,"never repay old");
            var prior=Blank(d);
            Need(Scouting.Decode(prior,OldStock("NRD26:",text)),"read NRD26 stock");
            var priorSnap=Scouting.Encode(prior);Plan(prior,121);
            Need(Scouting.Encode(prior)==priorSnap&&Challenge.ApplyBoxes(prior,18,0,new LootTrip(),new Rng(2),cfg)==0,"no legacy double payout");
            var copy=Blank(d);
            Need(Scouting.Decode(copy,text)&&Scouting.Encode(copy)==text,"same snapshot");
            Need(!Scouting.Decode(Blank(d),text+"x")&&!Scouting.Decode(Blank((d+1)%3),text),"corrupt or wrong level");
            var native=Sites.Generate(Sites.RatId,new Rng(12),0,cfg);
            Need(!Scouting.Encode(native).StartsWith("NRD"),"site isolation");
            int extra=Challenge.ApplyBoxes(r,15,0,new LootTrip(),new Rng(1),cfg);
            Need(extra==0&&Scouting.Encode(r)==text,"extra roll");
            void TestRoomEffects(){
                Battle Make(int room,int mask,bool replay=false){
                    var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=room==6?RoomObjective.Fetch:RoomObjective.Sneak};
                    Call("HivePatrol","Prepare",room,rs);Call("Frames","Trial",rs,room,834UL,2);
                    rates.GetField("Mask",I)!.SetValue(Field(trip,"Rates"),mask);
                    rates.GetField("LegacyHp",I)!.SetValue(Field(trip,"Rates"),true);
                    Call("Station","Setup",r,r.Nodes[room],rs);
                    if(replay)rs=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                    return new Battle(rs,cfg,834);
                }
                HiveBoxTests.Run(plugin,Blank,Plan,Make,d,Lookup);
                var plain=Make(0,0);var challenge=Make(0,7);var again=Make(0,7,true);
                var u=plain.Units.First(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief);
                Need(challenge.Find(u.Id).MaxHp==(115*u.MaxHp+99)/100,"hardened "+u.Id+" "+u.MaxHp+" -> "+challenge.Find(u.Id).MaxHp+" has="+Call("HiveModifiers","Has",challenge,2)+" units="+string.Join("/",challenge.Units.Select(u=>u.Id+"-"+u.MaxHp)));
                Need(again.Find(u.Id).Kit==null&&challenge.Find(u.Id).Kit==null&&again.Find(u.Id).MaxHp==challenge.Find(u.Id).MaxHp&&again.AlertLevel==challenge.AlertLevel,"modifier replay");
                Need(challenge.AlertLevel>=(cfg.AlertBarMax+3)/4,"initial alert");
                Need((bool)Call("HiveModifiers","Has",challenge.Clone(834UL),1),"modifier clone");
                var box=challenge.Containers.Single(c=>c.Pos==new Pos(1,8));
                var actor=challenge.Player;actor.Pos=new Pos(1,7);actor.AP=cfg.CostOther;
                var search=typeof(Battle).GetMethod("DoSearch",I)!;
                bool Do(bool dry)=>(bool)search.Invoke(challenge,new object[]{actor,box.Id,dry,null!})!;
                Need(!Do(true),"insufficient AP");actor.AP=cfg.CostOther+1;
                Need(Do(true)&&actor.AP==cfg.CostOther+1&&Do(false)&&actor.AP==0,"first AP");
                actor.AP=cfg.CostOther;Need(Do(false)&&actor.AP==0,"repeat AP");
                int AddedHp(int mask){
                    var b=Make(0,mask);
                    var enemy=Enemies.Thief(999,new Pos(3,3),cfg);
                    b.Units.Add(enemy);
                    Call("Frames","Reinforce",b,enemy,1);
                    Need(enemy.Hp==enemy.MaxHp,"reinforcement initial health");
                    return enemy.MaxHp;
                }
                Need(AddedHp(2)==(AddedHp(0)*115+99)/100,"reinforcement hardening");
                int Dispatch(int mask){
                    var b=Make(0,mask);
                    b.AlertSolid=(cfg.AlertBarMax*2+4)/5;b.AlertSoft=0;
                    var state=Call("Salvage","For",b);
                    T("Salvage").GetMethod("Round",I)!.Invoke(state,new object[]{b});
                    int due=(int)Field(state,"Due");
                    return due==0?0:due-b.Round;
                }
                Need(Dispatch(0)==0,"ordinary dispatch threshold");
                var delay=Dispatch(8);
                Need(d==0?delay==0:delay==1||delay==2,"quick dispatch delay");
                int wave=new[]{1,4,2}[d];
                int[][] Waves(Battle b)=>(int[][])Field(Call("CoreDefense","For",b),"Waves");
                var ordinary=Waves(Make(6,0));var surge=Waves(Make(6,16));
                Need(ordinary.Length==surge.Length&&surge[wave].Length==ordinary[wave].Length+1&&surge[wave].Last()==0,"core wave");
                rates.GetField("Mask",I)!.SetValue(Field(trip,"Rates"),0);
                rates.GetField("LegacyHp",I)!.SetValue(Field(trip,"Rates"),false);
                Need(Scouting.Encode(r)==text,"initialization must not overwrite preplanned vault");
                Console.WriteLine("PASS R16 legacy battle hooks level="+d+" hardening, reinforcements, dispatch, alert, first/repeat search, clone, replay, core, gate");
            }
            TestRoomEffects();
            // Cover each entrance with an exhausted/empty chest, then snapshot and reopen.
            foreach(var entry in Enumerable.Range(0,3)){
                var open=T("HiveSupplies").GetMethod("Open",S)!;
                var specs=((Array)Field(Field(trip,"Rules"),"Boxes")).Cast<object>().ToArray();
                var slot=new[]{1,0,2}[entry];
                object Chest(int n,int k)=>specs.Single(b=>(int)Field(b,"Node")==n&&(int)Field(b,"Slot")==k);
                var target=Chest(entry,slot);var other=Chest(3,1);var gate=Chest(0,0);
                void Search(object tr,object box,List<BoxItem> stock)=>open.Invoke(null,new object[]{tr,entry,box,stock});
                var upgrades=new[]{"parts_organizer","wire_spooler","scrap_compactor"};
                int upgradeCount=0,extractCount=0,weldCount=0;
                const int trials=10000;
                for(int j=0;j<trials;j++){
                    var obj=ctor.Invoke(new object[]{d,Rate(0,100,100),unchecked(1178453837383UL*(ulong)(j+1))});
                    var list=new List<BoxItem>();Search(obj,target,list);
                    bool Has(string id)=>list.Any(x=>x.Id==id);
                    Need((Has("screwdriver")||Has("parts_organizer"))&&(Has("wire_cutter")||Has("wire_spooler")),"repair coverage");
                    bool welding=Has("welder")||Has("scrap_compactor");
                    int up=list.Count(x=>upgrades.Contains(x.Id));Need(up<=1,"one upgrade");
                    upgradeCount+=up;if(Has("module_extractor"))extractCount++;if(welding)weldCount++;
                    int first=list.Count;Search(obj,target,list);Need(list.Count==first,"repair cannot refill");
                    var supply=new List<BoxItem>();Search(obj,gate,supply);Need(supply.Count==0,"gate cannot consume guarantee");
                    Search(obj,other,supply);Need(welding?supply.Count==0:supply.Single().Id=="welder","next non-gate");
                    supply.Clear();Search(obj,other,supply);Need(supply.Count==0,"second refill");
                }
                Need(Math.Abs(upgradeCount-new[]{1000,2500,4500}[d])<210&&Math.Abs(extractCount-new[]{4500,6000,7500}[d])<210&&
                    Math.Abs(weldCount-new[]{8000,9000,10000}[d])<210&&(d!=2||weldCount==trials),"starter frequencies");
                var save=Blank(d);save.SetEntry(entry);Plan(save,13);
                var current=Lookup(save);
                var v=save.Nodes[entry].Boxes[slot];v.Clear();v.Add(new BoxItem{Id="screwdriver"});
                Search(current,target,v);
                Need(v.Count(x=>x.Id=="screwdriver"||x.Id=="parts_organizer")==1,"no duplicate");
                string snapshot=Scouting.Encode(save);
                var load=Blank(d);load.SetEntry(entry);Need(Scouting.Decode(load,snapshot),"repair reload");
                var once=load.Nodes[entry].Boxes[slot];once.Clear();Search(Lookup(load),target,once);
                Need(once.Count==0&&(int)Field(Lookup(load),"KitState")== (int)Field(current,"KitState"),"no reload refill");
                Console.WriteLine($"PASS R16 kit d={d} entry={entry} N={trials} welder={weldCount} upgrades={upgradeCount} extractor={extractCount} fullBySecond={trials}");
            }
            var gates=p["gateBoxes"]!.ToArray();
            var all=(Array)T("Station").GetField("All",S)!.GetValue(null)!;
            foreach(var g in gates){
                int n=(int)g["node"]!,slot=(int)g["index"]!;
                var node=r.Nodes[n];
                Need((bool)Call("Station","HasSupply",node,slot,all.GetValue(n)!),"gate ready");
                var contents=node.Boxes[slot];
                Need(contents.Count(x=>x.Id.EndsWith("_keycard"))==d+2,"cards");
                contents.Clear();
                Need(!(bool)Call("Station","HasSupply",node,slot,all.GetValue(n)!),"empty gate");
                Plan(r,246);Need(contents.Count==0,"refarm");
            }
            object Rate(int bits,int v,int c,int steps=0){
                var profile=Call("HiveOptions","Default");
                void Set(string key,object val)=>profile.GetType().GetField(key,I)!.SetValue(profile,val);
                Set("Early",(bits&1)!=0);Set("Alarm",(bits&4)!=0);
                Set("Percent",25*steps);
                var rate=rateCtor.Invoke(new object[]{bits&2,v,c});
                return rates.GetMethod("WithProfile",I)!.Invoke(rate,new[]{profile})!;
            }
            int MaxSteps()=>4;
            int nativePoints=Challenge.Total(r.Challenge,site.Id,cfg);
            Need(nativePoints==new[]{0,5,9}[d],"difficulty");
            var st=T("HiveScore");
            for(int m=0;m<8;m++)for(int steps=0;steps<=MaxSteps();steps++){
                options++;
                int score=steps+((m&1)>0?2:0)+((m&2)>0?2:0)+((m&4)>0?1:0);
                foreach(int v in new[]{25,100,300})foreach(int c in new[]{25,100,300}){
                    var o=Rate(m,v,c,steps);
                    Need((int)Field(o,"V")==v&&(int)Field(o,"C")==c&&(int)rates.GetProperty("Points",I)!.GetValue(o)! ==score,"only added levels score");
                    foreach(int cap in new[]{0,3,6,9,25,33}){
                        var sc=Activator.CreateInstance(st,I,null,new object[]{nativePoints,cap,o},null)!;
                        int basis=Math.Min(cap,nativePoints+score);
                        Need((int)Field(sc,"Total")==nativePoints+score,"one bundle");
                        Need((int)Field(sc,"Paid")==basis,"capped score");
                        int got=(int)st.GetMethod("Hundredths",I)!.Invoke(sc,new object[]{c,cfg})!;
                        Need(got==Challenge.ExtraPct(basis,site.Id,cfg)*c/100,"native count exactly once");
                    }
                    var x=ctor.Invoke(new object[]{d,o,(ulong)(m+v+c+steps)});
                    generate.Invoke(x,new object[]{0,new LootTrip(),cfg});
                    Need((int)Field(x,"Jackpots")<=d+1,"cap");
                }
            }
            var flags=(int[])rates.GetField("flags",S)!.GetValue(null)!;
            Route TestPlan(int mask,int cap,ulong seed){
                flags[d]=mask;var rt=Blank(d);rt.ChallengeCap=cap;Plan(rt,seed);return rt;
            }
            var baseline=TestPlan(0,0,131);
            void Profile(int steps,bool early,bool alarm){
                string config=d.ToString();
                for(int k=0;k<3;k++)config+=","+(k==d?25*steps:0)+","+(k==d&&early?1:0)+","+(k==d&&alarm?1:0);
                Need((bool)Call("HiveOptions","Decode",config,false),"configure profile");
            }
            Profile(1,false,false);
            var scored=TestPlan(0,3,131);
            int Items(Route rt,bool extra)=>rt.Nodes.Where(n=>n.Kind!=RoomKind.Rest).SelectMany(n=>n.Boxes).SelectMany(b=>b).Count(e=>(e.ChallengeKind==2)==extra);
            Need(Items(scored,false)==Items(baseline,false)&&Items(scored,true)>0,"ordinary items preserved and actual extras");
            string snap=Scouting.Encode(scored);
            Need(Challenge.ApplyBoxes(scored,15,0,new LootTrip(),new Rng(1),cfg)==0&&Scouting.Encode(scored)==snap,"no duplicate original payout");
            foreach(var format in new[]{"NRD27:","NRD28:"}){
                var previousStock=Blank(d);previousStock.ChallengeCap=33;
                Need(Scouting.Decode(previousStock,OldStock(format,snap)),"read tagged scout "+format);
                string kept=Scouting.Encode(previousStock);Plan(previousStock,191);
                Need(Items(previousStock,true)==Items(scored,true)&&Scouting.Encode(previousStock)==kept,"previous bonus tags preserved, no second supplement");
            }
            var replay=Blank(d);replay.ChallengeCap=3;
            Need(Scouting.Decode(replay,snap)&&Scouting.Encode(replay)==snap&&Items(replay,true)==Items(scored,true),"new extras restored");
            var wrongCap=Blank(d);wrongCap.ChallengeCap=6;
            Need(!Scouting.Decode(wrongCap,snap),"different cap invalidates scout");
            Profile(0,false,true);
            var sameTotal=Blank(d);sameTotal.ChallengeCap=3;
            Need(!Scouting.Decode(sameTotal,snap),"same points, different profile invalidates scout");
            Profile(0,false,false);
            var plainPlan=TestPlan(0,33,741);var removed=TestPlan(29,33,741);
            Need(Scouting.Encode(removed)==Scouting.Encode(plainPlan),"retired flags have no effect");
            Need(Challenge.MaxPoints(site.Id,cfg)==33,"expert cap");
            Profile(MaxSteps(),true,true);
            for(int practiceLevel=0;practiceLevel<3;practiceLevel++){
                var practice=Activator.CreateInstance(T("Practice"),I,null,new object[]{0,practiceLevel,834UL,-1},null)!;
                Need((((Battle)Field(practice,"Room")).Alarm!=null)==(practiceLevel==d),"trial reads chosen difficulty alarm");
            }
            var allSelected=TestPlan(2,33,834);
            Need((int)Field(Field(Lookup(allSelected),"Score"),"Total")==nativePoints+MaxSteps()+5,"route includes new points once");
            var frozen=Scouting.Encode(allSelected);
            Profile(0,false,false);flags[d]=0;
            Need(Scouting.Encode(allSelected)==frozen,"post-departure edits do not change the saved profile");
            Alarms.Assign(allSelected,cfg,new Rng(834));
            Need(allSelected.Nodes.Count(n=>n.Alarm!=null)==6&&allSelected.Nodes[6].Alarm==null,"alarm frozen on all six stations only");
            Need(allSelected.Nodes.Count(n=>n.Kind!=RoomKind.Rest)==7 && allSelected.Nodes.Single(n=>n.Kind==RoomKind.Rest).Boxes==null,"seven combat stocks, no rest boxes");
            foreach(var node in allSelected.Nodes.Where(n=>n.Kind!=RoomKind.Rest)){
                var rs=new RoomSetup{SiteId=site.Id,Difficulty=(RunDifficulty)d,Objective=RoomObjective.Sneak};
                Call("HivePatrol","Prepare",node.Id,rs);
                Call("Frames","Prepare",allSelected,node,rs);
                Call("Station","Setup",allSelected,node,rs);
                var loaded=RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs));
                Need((rs.Alarm!=null)==(node.Id!=6)&&(loaded.Alarm!=null)==(node.Id!=6),"alarm on replay");
                var battle=new Battle(loaded,cfg,834);
                var actual=battle.Units.Where(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief).Select(u=>(int)Call("Frames","SkinOf",battle,u.Id)).OrderBy(i=>i);
                var expected=(int[])Call("Frames","Draw",allSelected.Seed,node.Id,d,Call("HiveOptions","Full"),-1);
                Need(actual.SequenceEqual(expected.OrderBy(i=>i)),"all selected model replay d="+d+" node="+node.Id);
                foreach(var actor in battle.Units.Where(u=>!u.IsAlly&&u.Def==EnemyDefs.Thief))
                    PlateTests.CheckKit(actor,d,(int)Call("Frames","Model",battle,actor));
                Need((bool)Call("HiveModifiers","Has",battle,2)&&!(bool)Call("HiveModifiers","Has",battle,29),"armor only, no retired effects");
            }
            PlateTests.Run(plugin,site,cfg,d);
            Console.WriteLine("PASS 0.8.3.31 trial alarm matrix d="+d+" vs all 3 trial difficulty levels");
            Console.WriteLine("PASS 0.8.3.31 profile frozen d="+d+" alarm + model + armor through seven replay setups");
            Alarms.Assign(plainPlan,cfg,new Rng(834));
            Need(plainPlan.Nodes.All(n=>n.Alarm==null),"alarm off");
            var locked=TestPlan(31,0,834);
            Need(Items(locked,true)==0&&(int)Field(Field(Lookup(locked),"Rates"),"Mask")==0,"lock suppresses custom bonus");
            flags[d]=0;
            RoomSetup Room(Route route){
                var rs=new RoomSetup{SiteId=site.Id,Objective=RoomObjective.Sneak};
                Challenge.Setup(route,route.Nodes[0],rs);
                Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,2);
                Call("Station","Setup",route,route.Nodes[0],rs);return rs;
            }
            var setup=Room(scored);var boost=new Battle(setup,cfg,834);
            var decoded=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(setup)),cfg,834);
            var noBuff=Room(scored);noBuff.EnemyHpPct=100;
            var comparison=new Battle(noBuff,cfg,834);
            Need((bool)Call("HiveModifiers","Native",boost)&&(bool)Call("HiveModifiers","Native",decoded),"native flag through replay");
            foreach(var u in boost.Units.Where(x=>!x.IsAlly&&x.Def==EnemyDefs.Thief)){
                Need(u.MaxHp==(comparison.Find(u.Id).MaxHp*setup.EnemyHpPct+50)/100&&decoded.Find(u.Id).MaxHp==u.MaxHp,"one native HP boost");
            }
            Need(setup.EnemyHpPct==100+d*cfg.ChallengeHpPct&&setup.EnemyHitBonus==d*cfg.ChallengeHitPct&&setup.EnemyDamagePct==100+d*cfg.ChallengeDamagePct,"difficulty costs");
            var supplement=ctor.DeclaringType!.GetMethod("Supplement",I)!;
            object Batch(int m,int v,int c,ulong seed,int capacity=-1){
                object o=Rate(m,v,c,MaxSteps());
                var x=ctor.Invoke(new object[]{d,o,seed});
                var sc=Activator.CreateInstance(T("HiveScore"),I,null,new object[]{new[]{21,24,26}[d],33,o},null)!;
                x.GetType().GetField("Score",I)!.SetValue(x,sc);
                var loot=new LootTrip();
                generate.Invoke(x,new object[]{0,loot,cfg});
                var args=new object?[]{0,loot,cfg,capacity<0?null:(Func<string,int>)(_=>1),capacity};
                supplement.Invoke(x,args);
                int once=(int)Field(x,"Added");supplement.Invoke(x,args);
                Need((int)Field(x,"Added")==once,"supplement repeated");
                return x;
            }
            var full=Batch(7,100,100,987,1);
            Need((int)Field(full,"Added")==0&&(int)Field(full,"Missed")>0,"capacity protects base");
            int repeat=int.Parse(Environment.GetEnvironmentVariable("HIVE_GRID")??"5");
            foreach(int v in new[]{25,100,300})foreach(int c in new[]{25,100,300}){
                int added=0,missed=0;
                int np=Math.Min(33,new[]{21,24,26}[d]+MaxSteps()+5);
                int Percent(int n)=>Challenge.ExtraPct(n,site.Id,cfg)*c/100;
                double expected=(22*Percent(np))/100d;
                for(int j=0;j<repeat;j++){
                    var x=Batch(7,v,c,((ulong)j+1)*0x1234567UL);
                    var stock=(Dictionary<int,List<List<BoxItem>>>)Field(x,"Stock");
                    added+=(int)Field(x,"Added");missed+=(int)Field(x,"Missed");
                    Need((int)Field(x,"Jackpots")<=d+1&&(d!=2||stock[6][1][0].Tier==3),"extra cap");
                    foreach(var g in gates){
                        var box=stock[(int)g["node"]!][(int)g["index"]!];
                        Need(box.Count(item=>item.Id.EndsWith("_keycard"))==d+2,"fixed gate cards");
                    }
                    var more=stock.Values.SelectMany(z=>z).SelectMany(z=>z).Where(z=>z.ChallengeKind==2);
                    Need(more.All(e=>!blocked.Contains(e.Id)&&!e.Id.Contains(".chip.")&&e.Id!="turbo_booster_hypertech"&&e.Id!="hypertech_electronic"&&e.Id!="energy_credit_hyp"&&e.Id!="crypto_module_cmd"&&!e.Id.EndsWith("_keycard")),"extra source");
                }
                if(repeat>=1000)Need(Math.Abs((added+missed)/(double)repeat-expected)<.4,"extra average");
                Console.WriteLine($"GRID d={d} V={v} C={c} n={repeat} expected={expected:F2} actual={added/(double)repeat:F3} missed={missed}");
            }
            foreach(bool formal in new[]{false,true})foreach(bool defended in new[]{false,true})
            foreach(bool done in new[]{false,true})foreach(bool down in new[]{false,true})foreach(bool abandoned in new[]{false,true})foreach(bool dev in new[]{false,true}){
                trip.GetType().GetField("Formal",I)!.SetValue(trip,formal);

                Need((bool)Call(ledger,"Eligible",trip,defended,done,down,abandoned,dev)==(formal&&defended&&done&&!down&&!abandoned&&!dev),"L15 gate");
            }
            var normal=(string[])Call(ledger,"Rewards",trip);
            Need(normal.Length==1&&normal[0]==(string)doc["learningChips"]!["ids"]![d]!,"normal payout");
            trip.GetType().GetField("LiveAdopted",I)!.SetValue(trip,true);
            var live=(string[])Call(ledger,"Rewards",trip);
            Need(live.Length==(d==2?2:1)&&(d!=2||live[1].EndsWith(".gpt")),"ai payout");
            int rare=0,common=0,armor=0,ultra=0,elec=0,special=0,both=0,server=0;double gross=0,regionalValue=0;
            var regionIds=doc["regional"]!.ToDictionary(row=>(string)row["id"]!,row=>(string)row["uid"]!);
            var regionCount=regionIds.Keys.ToDictionary(id=>id,id=>0);
            var positions=p["boxes"]!.Concat(p["gateBoxes"]!).ToDictionary(row=>((int)row["node"]!,(int)row["index"]!),row=>(string)row["uid"]!);
            var forbidden16=new[]{"xray_scanner","plant_dna_manipulator","evaporator","turbo_booster_hypertech","module_programmer_hypertech"};
            var baseRates=Rate(0,100,100);
            ulong sampleSeed=ulong.Parse(Environment.GetEnvironmentVariable("HIVE_SEED")??"834");
            var random=new Rng(sampleSeed);
            var comp=doc["reference"]!["boxComparison"]!;
            var keymap=new Dictionary<string,string>();
            var hist=new Dictionary<(int,int),Dictionary<string,(int n,int last)>>();
            var keyed=new Dictionary<string,Dictionary<string,(int n,int last)>>();
            foreach(var spec in p["boxes"]!.Concat(p["gateBoxes"]!)){
                var sub=new Dictionary<string,(int n,int last)>();
                hist[((int)spec["node"]!,(int)spec["index"]!)]=sub;
                keyed[(string)spec["uid"]!]=sub;
            }
            var prices=new Dictionary<string,int>();
            foreach(var pair in ((JObject)doc["catalog"]!).Properties()){
                prices[pair.Name]=(int)pair.Value["baseValue"]!;
                if(pair.Value["resolveTo"]!=null)foreach(var id in pair.Value["resolveTo"]!.Values<string>()){prices[id!]=prices[pair.Name];keymap[id!]=pair.Name;}
            }
            for(int i=0;i<samples;i++){
                var x=ctor.Invoke(new object[]{d,baseRates,random.NextU64()});
                generate.Invoke(x,new object[]{0,new LootTrip(),cfg});
                var stock=(Dictionary<int,List<List<BoxItem>>>)Field(x,"Stock");
                foreach(var pair in stock)for(int slot=0;slot<pair.Value.Count;slot++){
                    var counts=hist[(pair.Key,slot)];
                    string uid=positions[(pair.Key,slot)];int local=0;
                    foreach(var entry in pair.Value[slot]){
                        Need(!forbidden16.Contains(entry.Id),"forbidden "+entry.Id);
                        if(entry.Id=="energy_credit_hyp"||entry.Id=="hypertech_electronic"&&uid=="heart-L15"){
                            Need(d==2&&uid=="heart-L15"&&entry.Units==1&&entry.Tier==3&&!entry.Filler&&entry.ChallengeKind==0,"special origin");
                        }else if(regionIds.TryGetValue(entry.Id,out var location)){
                            Need(location==uid&&++local==1,"region "+entry.Id);
                            regionCount[entry.Id]++;regionalValue+=prices[entry.Id];
                        }
                        string label=keymap.TryGetValue(entry.Id,out var group)?group:entry.Id;
                        if(counts.TryGetValue(label,out var prev)&&prev.last==i)continue;
                        counts[label]=(prev.n+1,i);
                    }
                }
                int jackpots=(int)Field(x,"Jackpots");
                Need(jackpots<=d+1&&(d!=2||jackpots>0),"jackpots");
                var items=stock.Values.SelectMany(z=>z).SelectMany(z=>z).ToList();
                Need(items.All(z=>!blocked.Contains(z.Id)&&!z.Id.Contains(".chip.")),"leak");
                var core=stock[6][1];
                if(d==2)Need(core[0].Tier==3,"guaranteed core");
                if(core.Any(x=>x.Id=="hypertech_electronic")&&core.Any(x=>x.Id=="energy_credit_hyp"))both++;
                if(stock[5][2].Any(x=>x.Id=="hypertech_electronic"))server++;
                if(core.Any(z=>z.Id=="rare_electronic"))rare++;
                if(core.Any(z=>z.Id=="common_electronic"))common++;
                if(stock[6][2].Any(z=>z.Id.StartsWith("nightrun.plate_")&&z.Id!="nightrun.plate_carrier"))armor++;
                if(items.Any(z=>z.Id=="nightrun.plate_special"))special++;
                foreach(var item in items){
                    if(item.Id=="hypertech_electronic"&&core.Contains(item)){ultra++;continue;}
                    if(item.Id=="energy_credit_hyp"){elec++;continue;}
                    gross+=prices[item.Id];
                }
            }
            int tested=0,above=0;
            foreach(var chest in keyed){
                if(chest.Key=="heart-O15")continue;
                var byId=comp["boxes"]![chest.Key]!["byLevel"]![p["level"]!.ToString()]!;
                foreach(var pair in comp["rules"]!.SelectMany(rule=>rule["pairs"]!)){
                    var a=pair[0]!.ToString();var b=pair[1]!.ToString();
                    if(byId[a]?[0]?.Type!=JTokenType.Integer||byId[b]?[0]?.Type!=JTokenType.Integer)continue;
                    tested++;chest.Value.TryGetValue(a,out var basic);chest.Value.TryGetValue(b,out var advanced);
                    if(advanced.n>=basic.n){
                        above++;
                        if(d!=2&&samples>=100000)Console.WriteLine($"Check {chest.Key}: {a}={basic.n} vs {b}={advanced.n}");
                    }
                }
            }
            Console.WriteLine($"R16 seed={sampleSeed} comparisons={tested}, advanced >= basic {above}");
            Need(tested==new[]{192,328,363}[d],"pair audit");
            if(samples>=100000&&d!=2)Need(above==0,"supply frequency order");
            if(samples>=10000&&d==2)foreach(var example in comp["ordering"]!["masterExamples"]!){
                string loc=example["uid"]!.ToString(),id=example["advanced"]!.ToString();
                double chance=100.0*keyed[loc][id].n/samples;
                Need(chance>=(double)example["minPct"]!&&chance<=(double)example["maxPct"]!,"Master profile "+loc);
            }
            foreach(var row in doc["regional"]!){
                int seen=regionCount[(string)row["id"]!];
                double target=(int)row["bp"]![d]!/10000.0;
                Need(target==0?seen==0:Math.Abs(seen-samples*target)<7*Math.Sqrt(samples*target*(1-target))+3,"region frequency "+row["id"]);
            }
            double baseValue=(gross-regionalValue)/samples;
            gross=gross/samples+2500.0*(ultra+elec)/samples;
            Console.WriteLine($"PASS R16 d={d} regional={regionalValue/samples:F2} coreBoth={both} S13={server} base={baseValue:F2}");
            Console.WriteLine($"R16 d={d} N={samples} at100% total={gross:F2} L15 common/rare={common}/{rare}, O15 plate={armor} full special={special} extras={ultra}/{elec}");
            if(samples>=10000){
                Need(Math.Abs(baseValue/new[]{3833,6746,10199}[d]-1)<.03,"gross");
                Need(Math.Abs(armor/(double)samples-new[]{.742,.898,.950}[d])<.015,"armor");
                Need(d==0?special==0:d==1?special>=.15*samples&&special<=.20*samples:special>.20*samples,"special");
                Need(d<2?ultra+elec==0:rare>common&&Math.Abs(ultra/(double)samples-.01)<.004&&Math.Abs(elec/(double)samples-.01)<.004,"master");
            }
        }
        Need(options==120,"per difficulty choices");
        var store=new HarmonyLib.Harmony("test.hive.progress");
        var session=typeof(Battle).Assembly.GetType("NightRun.RunSession")!;
        int Cap()=>(int)session.GetMethod("ChallengeCapAt",S)!.Invoke(null,new object[]{site.Id})!;
        bool Cleared(int d)=>(bool)session.GetMethod("BossClearedAt",S,null,new[]{typeof(string),typeof(RunDifficulty)},null)!
            .Invoke(null,new object[]{site.Id,(RunDifficulty)d})!;
        void Reload(){Call("HiveOptions","Clear");Call("HiveOptions","Load");}
        try {
            void Hook(Type t,string method,string prefix)=>store.Patch(t.GetMethod(method,S)!,
                prefix:new HarmonyLib.HarmonyMethod(typeof(HiveLootTests).GetMethod(prefix,S)!));
            Hook(typeof(ModHelper),"GetModData",nameof(LoadData));
            Hook(typeof(ModHelper),"SetModData",nameof(SaveData));
            Hook(T("Director"),"Notify",nameof(Quiet));
            Saved.Clear();Writes=0;Reload();
            Need(!Cleared(0)&&Cap()==0,"fresh save");
            const string record="hive.challenge.progress.v1";
            Legacy[record]="2,9";
            Legacy["whale_rat_claim"]="paid";
            Reload();Reload();
            Need(Cleared(1)&&!Cleared(2)&&Writes==0,"legacy read-only reload");
            Need((string)Call("AiParticipation","Read","whale_rat_claim","")=="paid","legacy reward ticket");
            Saved[record]="1,33";Saved["whale_rat_claim"]="";
            Reload();
            Need(!Cleared(1)&&Cleared(0)&&Legacy[record]=="2,9"&&Writes==0,"native priority");
            Need((string)Call("AiParticipation","Read","whale_rat_claim","")=="","empty native ticket is authoritative");
            const string profile="hive.profiles.08329", prior="hive.profiles.08328";
            Legacy[prior]="1,0,0,0,25,1,1,0,0,0";
            Saved[profile]="";Reload();
            Need((string)Call("HiveOptions","Encode")=="0,0,0,0,0,0,0,0,0,0"&&Writes==0,"empty native profile must suppress old choices");
            Saved.Remove(profile);Reload();
            Need((string)Call("HiveOptions","Encode")==Legacy[prior]&&Writes==0,"absent profile must migrate old choices");
            Legacy.Clear();Saved.Clear();Reload();
            Need(!Cleared(0)&&Cap()==0,"another slot");
            Console.WriteLine("PASS migration: legacy progress, repeat load, claim ticket, empty native override, slot isolation");
            Saved["hive.challenge.progress.v1"]="2,9";
            Saved["hive.loot.challenges.v1"]="120,150,31,29,31";
            Saved["hive.profiles.083"]="1,0,0,0,0,25,3,1,30,3,0";Reload();
            Need(Cap()==33&&Cleared(1)&&!Cleared(2),"0.8.3.26 cap 9 migrates without master clear");
            var migrated=Call("HiveRates","At",1);
            Need((int)Field(migrated,"V")==120&&(int)Field(migrated,"C")==150&&(int)Field(migrated,"Mask")==0&&
                (int)rates.GetProperty("Points",I)!.GetValue(migrated)! ==3,"migrate only active choices");
            Need((string)Call("HiveOptions","Encode")=="1,0,0,0,25,1,0,0,0,0","migrate floors and alarms");
            Need((bool)Call("HiveOptions","Save"),"save new profile");Reload();
            Need((string)Call("HiveOptions","Encode")=="1,0,0,0,25,1,0,0,0,0","new roundtrip");
            Saved.Clear();
            Saved["hive.challenge.progress.v1"]="2,48";
            Saved["hive.profiles.08327"]="1,15,1,0,1,25,5,1,1,100,6,0,0";
            Reload();
            Need(Cap()==33&&(string)Call("HiveOptions","Encode")=="1,0,0,1,25,1,1,100,0,0","27 cap 48 -> 33, keep old master maximum, keep alarm");
            Need((int)rates.GetProperty("Points",I)!.GetValue(Call("HiveRates","At",1))! ==4,"no old limit points");
            Saved["hive.profiles.08327"]="1,15,4,0,1,25,2,1,1,100,3,0,0";Reload();
            Need((string)Call("HiveOptions","Encode")=="1,0,0,1,25,1,1,100,0,0","all former limits ignored");
            Need((bool)Call("HiveOptions","Save")&&Saved["hive.profiles.08329"]=="1,0,0,1,25,1,1,100,0,0","no limit persisted");
            Saved.Remove("hive.profiles.08329");
            Saved["hive.challenge.progress.v1"]="2,45";
            Saved["hive.profiles.08328"]="1,10,0,1,20,1,0,30,1,1";Reload();
            Need((string)Call("HiveOptions","Encode")=="1,0,0,1,0,1,0,0,1,1","old free defaults stay unselected");
            Saved["hive.profiles.08328"]="1,100,1,0,75,0,1,55,1,1";
            Reload();
            Need(Cap()==33&&(string)Call("HiveOptions","Encode")=="1,100,1,0,75,0,1,50,1,1","28 cap 45 -> 33, keep full and three quarters, round 55 down to half");
            Need((bool)Call("HiveOptions","Save")&&Saved["hive.profiles.08329"]=="1,100,1,0,75,0,1,50,1,1","persist clamped profile");
            for(int steps=0;steps<=4;steps++){
                var live="1,"+(25*steps)+",1,1,"+(25*steps)+",0,0,"+(25*steps)+",1,0";
                Saved["hive.profiles.08329"]=live;Reload();
                Need((string)Call("HiveOptions","Encode")==live,"legal steps preserved "+steps);
                for(int grade=0;grade<3;grade++){
                    var choice=Call("HiveRates","At",grade);
                    Need((int)rates.GetProperty("Points",I)!.GetValue(choice)! ==steps+new[]{3,0,2}[grade],"tier score "+grade+" step "+steps);
                }
            }
            Need(!(bool)Call("HiveOptions","Decode","1,10,0,0,25,1,0,0,0,0",false),"non-quarter rejected in new schema");
            Saved.Clear();Writes=0;Reload();
            object Trip(int d,int cap,int mask){
                var flags=(int[])rates.GetField("flags",S)!.GetValue(null)!;
                flags[d]=mask;
                var rt=Blank(d);rt.ChallengeCap=cap;Plan(rt,834);return Lookup(rt);
            }
            void Finish(object t,bool formal,bool defended){
                t.GetType().GetField("Formal",I)!.SetValue(t,formal);
                t.GetType().GetField("Defended",I)!.SetValue(t,defended);
                Call("HiveProgress","Cleared",t,cfg);
            }
            var normal=Trip(0,0,23);Finish(normal,false,true);Finish(normal,true,false);
            Need(Cap()==0&&Writes==0,"no trial or failed objective progress");
            Finish(normal,true,true);Finish(normal,true,true);Reload();
            Need(Cap()==33&&Cleared(0)&&!Cleared(1)&&Writes==1,"first clear persists once");
            var expert=Trip(1,3,3);Finish(expert,true,true);Reload();Finish(expert,true,true);
            Need(Cap()==33&&Cleared(1)&&!Cleared(2)&&Writes==2,"expert leap once");
            var low=Trip(0,8,1);Finish(low,true,true);Reload();
            Need(Cap()==33&&Cleared(1),"never downgrade");
            Need(!Saved.ContainsKey("hive.loot.settlement.v1")&&T(ledger).GetMethod("Commit",S)==null&&
                plugin.GetType("NightRunRatDirector.HivePayout")==null&&plugin.GetType("NightRunRatDirector.HiveDelivery")==null,"no end-of-run grant");
            Saved["hive.loot.settlement.v1"]=new JArray(new JObject{
                ["Trip"]="2.legacy",["Id"]=doc["learningChips"]!["ids"]![2]!.ToString(),["Serial"]="pre-L15",["Delivered"]=true
            }).ToString();
            Saved.Remove("hive.challenge.progress.v1");Reload();
            Need(Cap()==33&&Cleared(2),"old receipt migrates");
            int beforeReset=Writes;
            Saved[record]="";Reload();Reload();
            Need(!Cleared(0)&&Cap()==0&&Writes==beforeReset,"empty native progress must suppress old receipt");
            Console.WriteLine("PASS migration reset: blank profiles and progress override prior versions and receipts, missing keys still migrate");
            Saved.Clear();Reload();Need(!Cleared(0)&&Cap()==0,"switch save");
            Console.WriteLine("PASS 0.8.3.31 isolated save, native cap and clears, 0/33, 9->33, 48->33, 45->33, four paid levels, repeated exit, old receipt migration, no new receipts or return hook");
        } finally {store.UnpatchAll(store.Id);Call("HiveOptions","Clear");}

        new HarmonyLib.Harmony("test.hive.chip.tags").Patch(typeof(GameItem).GetMethod("ValidateShapeState")!,
            prefix:new HarmonyLib.HarmonyMethod(typeof(ChipFixture).GetMethod("Sync")!));
        var models=(IDictionary)T("HiveLearningChips").GetField("All",S)!.GetValue(null)!;
        Need(models.Count==4,"registered chips");
        TestChipArt(plugin,doc);
        ChipTooltipTests.Run(plugin,doc);
        foreach(DictionaryEntry e in models){
            string id=(string)e.Key;
            var def=doc["catalog"]![id]!["learning"]!;
            var item=ChipFixture.Make(id);
            bool Learn(string work)=>(bool)Call("HiveLearningChips","Learn",item,work);
            for(int j=1;j<=100;j++){
                bool progress=Learn("work"+j);
                Need(progress==(j<=(int)def["usesToMax"]!)&&!Learn("work"+j),"idempotent "+id);
                int max=(int)def["usesToMax"]!;
                string stage=j>=max?"c":j*2>=max?"b":"a";
                Need((string)Call("HiveChipArt","Key",item)=="nrd_chip_"+id.Split('.').Last()+"_"+stage,"stage "+id+" "+j);
                int Stat(string key)=>item.GetTagReadonly("BONUS_PERCENTAGE_"+key+"_INT").GetInt();
                Need(Stat("PERFORMANCE")==Math.Min((int)def["performanceCap"]!,j*(int)def["performancePerUse"]!)&&
                    Stat("QUALITY")==Math.Min((int)def["qualityCap"]!,j*(int)def["qualityPerUse"]!)&&Stat("EFFICIENCY")== (int)def["fixedEfficiency"]!,"learned bonuses");
            }
        }
        Console.WriteLine("PASS R16 planner/scouting, 120 profiles x 9 rates, 192 L15 criteria, 4 chips x 100 events + duplicates");
    }
}
