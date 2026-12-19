// Isolated NightRunTestLab 2021.3.45 player only. No save or game startup.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Only the lab scene's minimal game bindings. Load the actual tested plugin,
// NightRun rules and UI methods against the same Unity version.
public class EscapeUIManager {}
public class CustomUIBuilder {}
public class CustomUIWindow {}
public class GameItem {}
public class GridShape {}
public class ModLog {
    public void Log(object message)=>Debug.Log(message);
    public void Warning(object message)=>Debug.LogWarning(message);
}
public class CustomUIManager : MonoBehaviour {
    public RectTransform GetLayerRoot(string layer)=>null;
    public static CustomUIManager Instance {get;set;}
    readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
    public Sprite GetSprite(string key,bool optional){
        if(!key.StartsWith("nightrun:",StringComparison.Ordinal))return null;
        if(sprites.TryGetValue(key,out var sprite))return sprite;
        var args=Environment.GetCommandLineArgs();
        var path=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(args[Array.IndexOf(args,"-rescueTexture")+1]),key.Substring("nightrun:".Length)+".png");
        if(optional&&!System.IO.File.Exists(path))return null;
        var texture=new Texture2D(2,2);
        if(!texture.LoadImage(System.IO.File.ReadAllBytes(path)))throw new InvalidOperationException(key);
        return sprites[key]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.zero);
    }
}
public class ModReflect {
    public static int MarkBindings;
    // Only the reflection overloads used by recorded NightRun rules in this player.
    const BindingFlags InstanceFlags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    public static object Get(object target,string name)=>target.GetType().GetField(name,InstanceFlags).GetValue(target);
    public static T Get<T>(object target,string name)=>(T)Get(target,name);
    public static void Set(object target,string name,object value)=>target.GetType().GetField(name,InstanceFlags).SetValue(target,value);
    public static object Call(object target,string name,params object[] args)=>
        target.GetType().InvokeMember(name,InstanceFlags|BindingFlags.InvokeMethod,null,target,args);
    public static object Call(object target,string name,Type[] signature,object[] args)=>
        target.GetType().GetMethod(name,InstanceFlags,null,signature,null).Invoke(target,args);
    public static Type FindType(string name)=>typeof(Battle).Assembly.GetType(name);
    public static object CallStatic(string owner,string name,params object[] args)=>
        FindType(owner).InvokeMember(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.InvokeMethod,null,null,args);
    public static T GetStatic<T>(Type type,string member){
        if(type==null)throw new ArgumentNullException(nameof(type));
        return (T)type.GetField(member,BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).GetValue(null);
    }
    public static T StaticMethod<T>(Type owner,string name) where T:Delegate {
        if(name=="HeadMarks")MarkBindings++;
        var signature=typeof(T).GetMethod("Invoke").GetParameters().Select(p=>p.ParameterType).ToArray();
        return (T)owner.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,signature,null).CreateDelegate(typeof(T));
    }
}
public sealed partial class LabRunner : MonoBehaviour {
    public bool repeatOneCase,largeGrid,simulateHover;
    public int refresh;
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static Type view=typeof(Battle).Assembly.GetType("NightRun.BattleView",true);
    static Assembly mod;
    static Type T(string name)=>mod.GetType("NightRunRatDirector."+name,true);
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    static void Set(string name,object value)=>view.GetField(name,S).SetValue(null,value);
    static object Call(string name,params object[] args)=>view.GetMethod(name,S).Invoke(null,args);
    static RectTransform Layer(Transform parent,string name){
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
        r.sizeDelta=new Vector2(1920,1080);return r;
    }
    System.Collections.IEnumerator Start(){
        var steps=Run();
        while(true){
            try {
                if(!steps.MoveNext())break;
            } catch(Exception ex){
                Debug.LogError("VIEW FAIL "+ex);Application.Quit(1);yield break;
            }
            yield return null;
        }
        Debug.Log("VIEW PASS");Application.Quit(0);
    }
    // Batch players have no IMGUI repaint callback. Exercise the production notice
    // selector with deterministic timestamps and the actual NightRun animation flags.
    void Rescue(Harmony h){
        object Blank(string name)=>FormatterServices.GetUninitializedObject(T(name));
        void Put(object target,string name,object value)=>target.GetType().GetField(name,I).SetValue(target,value);
        var b=(Battle)FormatterServices.GetUninitializedObject(typeof(Battle));
        var director=Blank("Director");Put(director,"fieldBattle",b);
        var site=Blank("Salvage");
        var map=Blank("Station");Put(map,"Dept","治安");
        Put(site,"Map",map);Put(site,"Found",true);Put(site,"GateId",0);
        T("Salvage").GetMethod("SetRescueNotice",I).Invoke(site,new object[]{null});
        var live=T("Salvage").GetField("Live",S).GetValue(null);
        live.GetType().GetMethod("Add").Invoke(live,new object[]{b,site});
        var banner=T("Director").GetMethod("RescueBanner",I);
        string Notice(float t)=>(string)banner.Invoke(director,new object[]{b,t,false});
        Set("_introOn",true);Need(Notice(1)==null,"intro");
        Set("_introOn",false);Set("_playing",true);Need(Notice(5)==null,"playback");
        Set("_playing",false);
        Need(Notice(8).Contains("治安钥匙卡")&&Notice(13.99f)!=null&&Notice(14)==null,"discovery duration");
        Need(!(bool)T("Director").GetField("ready",I).GetValue(director),"AI activation");
        Debug.Log("VIEW offline rescue: intro, playback, 6s simulated expiry, AI unbound");
        var args=Environment.GetCommandLineArgs();
        var texture=new Texture2D(2,2);
        Need(texture.LoadImage(System.IO.File.ReadAllBytes(args[Array.IndexOf(args,"-rescueTexture")+1])),"body texture");
        var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.zero);
        var art=typeof(Battle).Assembly.GetType("NightRun.Art");
        var cache=(Dictionary<string,Sprite>)art.GetField("Cache",S).GetValue(null);
        cache["nr_body"]=sprite;
        var gold=(Color)view.GetField("ColCrateMark",S).GetValue(null);
        var job=new Pos(6,4);
        var patient=Enemies.Scavenger(8901,job,new RulesConfig(),false);
        patient.Down=true;patient.Body=BodyState.Bleeding;patient.Hp=0;
        Put(site,"Job",job);Put(site,"Patient",patient);
        var parent=new GameObject("patient",typeof(Canvas)).transform;
        Set("_b",b);Set("_ox",12f);Set("_oy",45f);
        void Check(Unit u,bool marked,float cell){
            var layer=Layer(parent,"object");
            Set("_objectLayer",layer);Set("_cell",cell);
            string key=(string)Call("BodyKey",u);
            Need(key=="nr_body","native patient art");
            Need(layer.childCount==(marked?1:0),"gold outline expected="+marked+" actual="+layer.childCount);
            if(!marked)return;
            float scale=(float)Call("NativeScale",key);
            Need((bool)Call("Sprite",layer,key,12+job.X*cell,45+job.Y*cell,false,scale,null),"native body");
            var edge=layer.GetChild(0).GetComponent<Image>();
            var body=layer.GetChild(1).GetComponent<Image>();
            Need(edge.sprite!=null&&edge.sprite!=body.sprite&&edge.color==gold&&!edge.raycastTarget,"native passive gold");
            var a=edge.rectTransform;var c=body.rectTransform;
            var margin=(a.sizeDelta-c.sizeDelta)*.5f;
            Need(margin.x>0&&margin.y>0&&(a.anchoredPosition-c.anchoredPosition+new Vector2(margin.x,-margin.y)).magnitude<.02f,
                "misaligned native gold "+margin+" "+a.anchoredPosition+" "+c.anchoredPosition);
            Debug.Log("VIEW gold body="+c.sizeDelta+" outline="+a.sizeDelta+" cell="+cell+" passive, centered");
        }
        var warm=true;
        var outlines=(Dictionary<string,Sprite>)view.GetField("_outline",S).GetValue(null);
        Sprite ready=null;
        if(warm){
            T("PatientOutline").GetMethod("WarmBody",S).Invoke(null,null);
            Need(outlines.TryGetValue("nr_body",out ready)&&ready!=null,"body outline prewarm");
            Need(parent.childCount==0,"preparation created visible patient");
        }
        Put(site,"Found",false);Check(patient,false,53);
        Put(site,"Found",true);Check(patient,true,53);Check(patient,true,87);
        var playback=T("HiveStrip").GetField("Playback",S);
        playback.SetValue(null,1);Check(patient,false,53);playback.SetValue(null,0);
        Put(site,"Found",false);Check(patient,false,53);Put(site,"Found",true);
        Check(Enemies.Scavenger(8901,job,new RulesConfig(),false),false,53);
        Put(site,"Helped",true);Check(patient,false,53);
        if(warm){
            Need(ReferenceEquals(ready,outlines["nr_body"]),"recreated prepared outline");
            Debug.Log("VIEW warm outline PASS native cache reused, no premature or stale gold");
        }
        Set("_objectLayer",null);Set("_b",null);
        UnityEngine.Object.Destroy(parent.gameObject);
    }
    void RescueLayout(){
        var fit=T("Director").GetMethod("FitRescue",S);
        var font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},30);
        var style=new GUIStyle {font=font};
        foreach(var (w,h) in new[]{(2560,1600),(1920,1080),(1366,768),(1280,720),(1024,660),(800,600),(3440,1440),(3840,2160)}){
            var old=Mathf.RoundToInt(18*Mathf.Min(1.35f,w/1024f,h/660f));
            foreach(var text in new[]{"发现受伤的拾荒者！靠近并为其包扎，可获得本房间的治安钥匙卡。",
                "救援成功！拾荒者留下了一张工程钥匙卡，请从地面拾取。",
                "救援成功！地面已满，医疗钥匙卡已暂存，腾出地面空间后再行动即可掉落。"}){
                var content=new GUIContent(text);
                var area=(Rect)fit.Invoke(null,new object[]{style,content,w,h});
                var size=style.CalcSize(content);
                if(text.StartsWith("发现"))Debug.Log($"VIEW rescue {w}x{h} font {old}->{style.fontSize} text={size} frame={area}");
                Need(style.fontSize>old&&style.fontStyle==FontStyle.Bold&&style.alignment==TextAnchor.MiddleCenter,"rescue readability");
                Need(size.x>0&&size.y>0&&area.width>=size.x+12&&area.height>=size.y+4,"clipped rescue");
                Need(area.x>=0&&area.xMax<=w&&Math.Abs(area.center.x-w*.5f)<1&&area.y>0&&area.yMax<h*.13f,"rescue bounds");
                if(w==2560)Need(style.fontSize>=38&&area.yMax<=80,"screenshot top margin");
            }
        }
        Debug.Log("VIEW 24 rescue banner layouts passed");
    }
    // DirectorHost shuts down immediately, Unity calls OnDestroy later in the frame.
    static void CheckDelayedDestroy(){
        var owner=T("Director");
        var old=FormatterServices.GetUninitializedObject(owner);
        var pending=T("HiveBoard").GetField("Unsaved",S);
        var previous=pending.GetValue(null);
        try {
            owner.GetField("initialized",I).SetValue(old,true);
            pending.SetValue(null,true);
            owner.GetMethod("Shutdown",I).Invoke(old,null);
            Need(!(bool)pending.GetValue(null),"first shutdown must reset old board");
            pending.SetValue(null,true);
            owner.GetMethod("OnDestroy",I).Invoke(old,null);
            Need((bool)pending.GetValue(null),"delayed destroy erased replacement board");
        } finally { pending.SetValue(null,previous); }
        Debug.Log("VIEW shutdown PASS delayed OnDestroy preserves replacement board");
    }
    static System.Collections.IEnumerator PanelClicks(){
        var active=T("ChallengeBridge").GetField("Active",S);
        var previous=active.GetValue(null);
        var director=FormatterServices.GetUninitializedObject(T("Director"));
        bool Blocked()=>(bool)Call("BlockClick","challenge");
        try {
            active.SetValue(null,director);
            Need(!Blocked(),"closed panel blocked challenge");
            T("Director").GetMethod("OpenPanel",I).Invoke(director,null);
            Need(Blocked(),"panel click reached challenge");
            yield return null;
            Need(Blocked(),"panel stopped capturing");
            T("Director").GetMethod("DismissPanel",I).Invoke(director,null);
            Need(Blocked(),"panel release reached challenge");
            yield return null;
            Need(!Blocked(),"challenge still blocked after close");
        } finally { active.SetValue(null,previous); }
        Debug.Log("VIEW panel clicks PASS open, held, dismiss frame, next frame");
    }
    System.Collections.IEnumerator Run(){
        mod=Assembly.LoadFrom(Application.dataPath+"/Managed/NightRun.dll");
        Debug.Log("VIEW Unity "+Application.unityVersion+" plugin "+mod.GetName().Version);
        var h=new Harmony("test.lab.view");
        CheckDelayedDestroy();
        var clicks=PanelClicks();while(clicks.MoveNext())yield return null;
        RescueLayout();
        Rescue(h);
        var b=(Battle)FormatterServices.GetUninitializedObject(typeof(Battle));
        var rooms=T("HiveCommand").GetField("Rooms",S).GetValue(null);
        rooms.GetType().GetMethod("Add").Invoke(rooms,new object[]{b,FormatterServices.GetUninitializedObject(T("HiveCommand"))});
        var canvas=new GameObject("Test",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        Set("_cell",53f);Set("_ox",12f);Set("_oy",45f);
        var plain=Layer(canvas.transform,"native");var batch=Layer(canvas.transform,"director");
        bool discs=true;
        int groups=discs?11:5;
        var versionField=T("Director").GetField("Layout353",S);
        if(discs)versionField.SetValue(null,true);
        var cells=new HashSet<Pos>();
        for(int x=1;x<15;x++)for(int y=2;y<12;y++)if(x+y<18)cells.Add(new Pos(x,y));
        void Draw(RectTransform target,Battle scene){
            Set("_b",scene);Set("_rangeLayer",target);
            Call("NextVisionDots",cells);Call("Outline",cells,Color.green,2f);
            Call("OutlineDashed",cells,Color.red,3f);
            Call("Arrow",new Vector2(45,66),new Vector2(85,35),2.5f,Color.yellow);
            Call("Dashed",new Vector2(78,99),new Vector2(111,450),3f,Color.cyan);
            if(discs){
                var draw=T("RangeDrawing").GetMethod("RouteDisc",S);
                foreach(float radius in new[]{6f,8f,10f,12f,14f,16f})
                    draw.Invoke(null,new object[]{target,112f+radius,160f,radius,new Color(.1f,.8f,.6f,.92f),2f,scene});
            }
        }
        Draw(plain,null);Draw(batch,b);
        int n=0;
        foreach(var graphic in batch.GetComponentsInChildren<Graphic>()){
            Need(graphic.GetType()==T("RangeMesh")&&!graphic.raycastTarget,"expected passive mesh");
            using(var vh=new VertexHelper()){
                graphic.GetType().GetMethod("OnPopulateMesh",I,null,new[]{typeof(VertexHelper)},null).Invoke(graphic,new object[]{vh});
                Need(vh.currentIndexCount*2==vh.currentVertCount*3,"index count");
                for(int i=0;i<vh.currentVertCount;i+=4){
                    var src=plain.GetChild(n++).GetComponent<Image>();
                    var corners=new Vector3[4];src.rectTransform.GetWorldCorners(corners);
                    for(int j=0;j<4;j++){
                        UIVertex v=new UIVertex();vh.PopulateUIVertex(ref v,i+j);
                        Need((graphic.transform.TransformPoint(v.position)-corners[j]).magnitude<.01f,"moved vertex "+n+"/"+j);
                        Need(v.color.Equals((Color32)src.color),"wrong tint");
                    }
                }
            }
        }
        Need(n==plain.childCount && batch.childCount==groups && n>400,"batch count");
        if(discs)Debug.Log("VIEW route PASS 6 discs, matching pixel rows, positions and colors");
        Debug.Log("VIEW range children "+n+" -> "+batch.childCount+" matching vertices="+(4*n));
        // Time only helper execution in a warmed up player, excluding cleanup,
        // font rendering, canvas rebuild and presentation. This is not frame time.
        var baseline=new double[9];var merged=new double[9];
        double Sample(Battle scene,int expected){
            var target=Layer(canvas.transform,"timed");
            var t=System.Diagnostics.Stopwatch.StartNew();
            Draw(target,scene);
            t.Stop();
            Need(target.childCount==expected,"unstable object count");
            target.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(target.gameObject);
            return t.Elapsed.TotalMilliseconds;
        }
        for(int i=0;i<baseline.Length;i++){
            if(i%2==0)baseline[i]=Sample(null,n);
            merged[i]=Sample(b,groups);
            if(i%2==1)baseline[i]=Sample(null,n);
        }
        Array.Sort(baseline);Array.Sort(merged);
        Debug.Log($"VIEW helper build median of 9 (ms) fallback={baseline[4]:F3} district={merged[4]:F3}");
        Set("_b",b);
        // This empty player has no game font pack or shield sprites.
        // Keep the gauge subtree inactive to test its rects and values only.
        canvas.gameObject.SetActive(false);
        typeof(TMP_Settings).GetField("s_Instance",S).SetValue(null,ScriptableObject.CreateInstance<TMP_Settings>());
        h.Patch(view.GetMethod("HdIcon",S),prefix:new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(NoIcon),S)));
        Bars(b,canvas.transform);
        BoardCases(h,canvas.transform);
        var attacks=AttackCases(h,canvas.transform); while(attacks.MoveNext())yield return null;
        var zoom=ZoomCases(h);while(zoom.MoveNext())yield return null;
    }
    static Sprite sampleA,sampleB;
    static bool NoIcon(string __0,ref Sprite __result){
        __result=__0=="labA"?sampleA:__0=="labB"?sampleB:null;
        return false;
    }
    static void Bars(Battle b,Transform parent){
        Need(PatchProcessor.GetOriginalInstructions(view.GetMethod("UnitBox",S)).Any(op=>op.Calls(T("UnitBars").GetMethod("ClearChild",S))),"native cleanup");
        var boxes=new Dictionary<int,RectTransform>();
        var layer=Layer(parent,"unit");
        var u=new Unit{Id=1,MaxHp=120,Hp=100};
        RectTransform Box()=> (RectTransform)Call("UnitBox",boxes,1,layer);
        var draw=T("UnitBars").GetMethod("Draw",S);
        var holder=Box();
        object Paint(float x)=>draw.Invoke(null,new object[]{holder,u,new HeadRow.Box(x,10,120,20),b,53f,false});
        var first=Paint(15);var root=holder.GetChild(0);
        var fill=(Image)first.GetType().GetField("Fill",I).GetValue(first);
        float width=fill.rectTransform.sizeDelta.x;
        var transient=Layer(holder,"normal");
        u.Hp=50;holder=Box();var second=Paint(45);
        Need(!transient.gameObject.activeSelf,"unmanaged sibling not cleared");
        Need(ReferenceEquals(first,second)&&root.gameObject.activeSelf&&root.GetComponent<RectTransform>().anchoredPosition.x==30,"reuse/position");
        Need(Math.Abs(fill.rectTransform.sizeDelta.x-width/2)<.01f,"HP update");
        u.MaxHp=130;holder=Box();var third=Paint(45);
        Need(!ReferenceEquals(second,third)&&!root.gameObject.activeSelf,"capacity invalidation");
        Debug.Log("VIEW gauges reuse position HP capacity");
        typeof(Battle).GetField("Cfg",I).SetValue(b,new RulesConfig());
        u.Kit=new ArmorKit{Pieces=new[]{new ArmorPiece{Max=100,Dur=80,Prot=10,Eff=200}}};
        object Armor(float y,float height)=>draw.Invoke(null,new object[]{holder,u,new HeadRow.Box(45,y,120,height),b,53f,true});
        var a=Armor(20,16);
        var stripe=(Image)a.GetType().GetField("Fill",I).GetValue(a);
        float before=stripe.rectTransform.sizeDelta.x;
        u.Kit.Pieces[0].Dur=40;
        holder=Box();
        var a2=Armor(10,16);
        Need(ReferenceEquals(a,a2)&&before>0&&Math.Abs(stripe.rectTransform.sizeDelta.x-before/2)<.01f,"armor update");
        Need(ReferenceEquals(third,Paint(45)),"keep independent HP");
        Need(Armor(10,0)==null&&!ReferenceEquals(a,Armor(10,16)),"reset hidden armor");
        Debug.Log("VIEW armor reuse durability hide restore");
    }
}
