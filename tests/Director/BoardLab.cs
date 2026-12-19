// Drive the real map, line, ring, tags, skulls and click regions in Unity.
// No save: supply tonight's cards and fixed detail content instead of shop data.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

public class PixelWindow {}
public class PixelElement {}
public class GameInventory {}
public class GameGridInventory {}
public class GameItemElement {}
public class TreeNodeRender {}
public interface IMod {}
public class DelegateAfterhourLocation {}
public static class ModLoader { public static bool IsModEnabled(string id) => false; }
public class LoadedMod {}
public class ModItemDirectory {}
public class ModManifest {}
public class GameSlotInventory {}
public static class ModHelper {
    public static string Report;
    public static void WriteModDataFileText(string id,string file,string text){
        if(!file.StartsWith("Frames-"))throw new Exception("unexpected trace path");
        Report=text;
    }
    public static int GetModDataInt(string mod,string key,int fallback)=>throw new InvalidOperationException("unexpected save read");
    public static Coroutine Delay(string mod,float t,Action callback)=>throw new InvalidOperationException("unexpected timer");
}

public sealed partial class LabRunner {
    static Array tonight;
    static Vector2[] route;
    static readonly List<Vector2> stations=new List<Vector2>();
    static readonly List<Rect> hits=new List<Rect>();
    static Rect details;
    public static IEnumerable<CodeInstruction> BoardFixture(IEnumerable<CodeInstruction> _,MethodBase original){
        switch(original.Name){
            case "get_Cards":
                yield return new CodeInstruction(OpCodes.Ldsfld,typeof(LabRunner).GetField("tonight",S));
                yield return new CodeInstruction(OpCodes.Castclass,((MethodInfo)original).ReturnType);break;
            case "FloatH":yield return new CodeInstruction(OpCodes.Ldc_R4,304f);break;
            case "WrapH":yield return new CodeInstruction(OpCodes.Ldc_R4,24f);break;
            case "InfoRows":yield return new CodeInstruction(OpCodes.Ldc_R4,0f);break;
        }
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static void LineProbe(Vector2[] __1,bool __4){if(__4)route=__1;}
    static void HitProbe(float __2,float __3,float __4,float __5)=>hits.Add(new Rect(__2,__3,__4,__5));
    static void RingProbe(float __1,float __2)=>stations.Add(new Vector2(__1,__2));
    static void FloatProbe(float __1,float __2,float __3,float __4)=>details=new Rect(__1,__2,__3,__4);
    static void BoardCases(Harmony h,Transform parent){
        Type N(string key)=>typeof(Battle).Assembly.GetType("NightRun."+key,true);
        var board=N("TargetBoard");var type=N("LocationCard");
        var selected=board.GetField("_selected",S);
        var cards=board.GetField("AllCards",S).GetValue(null) as object[];
        var original=cards.Take(5).ToArray();
        var hero=Activator.CreateInstance(type);
        void Put(string field,object value)=>type.GetField(field,I).SetValue(hero,value);
        Put("Id","local.rat_director.hive09");Put("Tier",1);Put("Sweep",true);Put("Built",true);Put("Rooms",7);
        T("HiveBoard").GetField("card",S).SetValue(null,hero);
        var args=Environment.GetCommandLineArgs();
        string version=args[Array.IndexOf(args,"-boardVersion")+1];
        T("Director").GetMethod("ConfigureHive",S).Invoke(null,new object[]{version});
        Debug.Log("VIEW NightRun "+version);
        var dir=System.IO.Path.GetDirectoryName(args[Array.IndexOf(args,"-rescueTexture")+1]);
        var tex=new Texture2D(2,2);
        Need(tex.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir,"nr_icon_skull.png"))),"skull texture");
        var skull=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.zero);
        var cache=(Dictionary<string,Sprite>)N("Art").GetField("Cache",S).GetValue(null);
        cache["nr_icon_skull"]=skull;
        Color Shade(string name)=>(Color)N("PixelUi").GetField(name,S).GetValue(null);
        var on=Shade("SkullOn");var off=Shade("SkullOff");
        var stub=new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(BoardFixture),S));
        foreach(string name in new[]{"get_Cards","FloatH","CardPicture","InfoRows","Show"})
            h.Patch(board.GetMethod(name,S),transpiler:stub);
        // No TMP font asset in the standalone player. Use one line of story text.
        h.Patch(N("Ui").GetMethod("WrapH",S),transpiler:stub);
        void Probe(Type target,string name,string observer)=>h.Patch(target.GetMethod(name,S),
            prefix:new HarmonyMethod(typeof(LabRunner).GetMethod(observer,S)));
        Probe(board,"Polyline",nameof(LineProbe));Probe(board,"MarkSite",nameof(HitProbe));
        Probe(board,"DrawFloat",nameof(FloatProbe));Probe(N("Ui"),"Station",nameof(RingProbe));
        var desc=(List<string>)board.GetField("_devTexts",S).GetValue(null);
        var gate=type.GetField("Gate",I);
        var upper=original[4];
        var closed=(HashSet<string>)board.GetField("_closed",S).GetValue(null);
        closed.Add((string)type.GetField("Id",I).GetValue(original[0]));
        var draw=board.GetMethod("DrawMap",S);
        void Draw(bool locked,bool hasUpper,float extra,bool selectHive,bool patched,bool hasHive){
            gate.SetValue(upper,(Func<bool>)(()=>!locked));
            int lower=4,count=lower+(hasUpper?1:0)+(hasHive?1:0);
            int last=count-1;
            tonight=Array.CreateInstance(type,count);
            for(int i=0;i<count;i++)tonight.SetValue(i==last&&hasHive?hero:original[i],i);
            board.GetField("_extraH",S).SetValue(null,extra);
            selected.SetValue(null,selectHive?last:1);
            var root=Layer(parent,"board");stations.Clear();hits.Clear();desc.Clear();route=null;
            draw.Invoke(null,new object[]{root,10f,tonight.GetValue((int)selected.GetValue(null)),0,new RulesConfig(),null,null,null});
            Need(stations.Count==count&&hits.Count==count&&route!=null,"station count");
            var icons=root.GetComponentsInChildren<Image>(true).Where(img=>img.sprite==skull).ToArray();
            Need(icons.Length==count*3,"skull count "+icons.Length);
            int[] native={0,0,1,1,2};
            for(int i=0;i<count;i++){
                int rating=hasHive&&i==last?(patched?2:1):native[i];
                for(int k=0;k<3;k++)Need(icons[3*i+k].color==(k<rating?on:off),"skull colour "+i+" "+k);
                Need(hits[i].Contains(stations[i]),"station outside hit "+i);
            }
            var ring=stations[last];float top=86,height=546+extra;
            if(!patched){
                Need(ring.y>top+height*.62f,"baseline bottom");
                Debug.Log("VIEW before: lower "+ring+", 1 red");
            }else if(hasHive){
                var hit=hits[last];
                Need(hit.yMin>=top+height*.32f+34 && hit.yMax<top+height*.62f,"middle and heading clearance "+hit);
                Need(ring.x==116f&&(!hasUpper||stations[4].x==ring.x),"vertical alignment");
                Need(!hit.Overlaps(details)&&details.xMin>=hit.xMax+8,"floating details "+details);
                Need(desc.Any(s=>s.Contains("清剿")&&s.EndsWith("骷髅 2")&&s.Contains("改造体据点")),"station description");
                Need(!((string)board.GetField("_devFloat",S).GetValue(null)).Contains("!!"),"deck diagnostic");
                int mid=Array.IndexOf(route,ring);
                Need(mid==(hasUpper?1:0)&&(!hasUpper||route[0]==stations[4])&&route[mid+1]==new Vector2(ring.x,stations[0].y)&&
                     route[mid+2]==stations[0],"broken vertical route");
                for(int i=0;i<lower;i++){
                    Need(stations[i].y>=top+.62f*height,"lower position");
                    if(i>0)Need(stations[i].x-stations[i-1].x>=168,"lower spacing");
                }
                for(int i=0;i<count;i++)for(int j=0;j<i;j++)Need(!hits[i].Overlaps(hits[j]),"overlap");
                if(!selectHive){
                    var cc=root.GetComponentsInChildren(N("CardClick"),true).Cast<Component>().Single(c=>{
                        var rt=(RectTransform)c.transform;
                        return rt.sizeDelta==hit.size&&rt.anchoredPosition==new Vector2(hit.x,-hit.y);
                    });
                    Need(cc.GetComponent<Image>().raycastTarget,"no click target");
                    ((Action)cc.GetType().GetField("OnClick",I).GetValue(cc))();
                    Need((int)selected.GetValue(null)==last,"wrong click index");
                }
                Need((int)type.GetField("Tier",I).GetValue(hero)==1 && (bool)board.GetMethod("CanGo",S).Invoke(null,new[]{hero}),"travel or eligibility changed");
                if(selectHive&&hasUpper&&!locked)Debug.Log("VIEW middle extra="+extra+" ring="+ring+" hit="+hit+" float="+details+" 2 red 1 grey, travel tier 1");
            }else Need(stations[4].y<top+.32f*height && stations[3].y>top+.62f*height,"native-only board");
            UnityEngine.Object.Destroy(root.gameObject);
        }
        var native=T("DirectorHost").GetProperty("Native",S);
        Need((bool)native.GetValue(null),"native director disabled");
        native.SetValue(null,false);
        try { Draw(false,true,0,false,false,true); }
        finally { native.SetValue(null,true); }
        foreach(float extra in new[]{0f,100f,260f})foreach(bool selectedHive in new[]{false,true}){
            Draw(false,true,extra,selectedHive,true,true);
            Draw(true,true,extra,selectedHive,true,true);
            Draw(true,false,extra,selectedHive,true,true);
        }
        Draw(false,true,0,false,true,false);
        Debug.Log("VIEW board PASS 18 middle cases, upper unlocked/locked/absent, 9 click callbacks, native-only and baseline");
    }
}
