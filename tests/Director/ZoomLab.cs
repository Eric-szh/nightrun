using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using NightRun.Rules;
using SW=System.Diagnostics.Stopwatch;

// Extra test for the isolated template only. Use real ZoomToward/ZoomTick/FinishZoom.
// Retain native map, static invalidation and unit redraw. No live shop or sidebar.
public sealed partial class LabRunner {
    static Canvas zoomBoard;
    static RectTransform zoomRoot;
    static Action<RectTransform> map;
    static Action<NightRun.Rules.Grid> cellBoxes;
    static Action rebuild;
    static int lastRedrawn;
    static Battle zoomBattle;
    static int mapBuildCount,refreshCount;
    static double mapMs,boxesMs;
    static U ZGet<U>(string name)=>(U)view.GetField(name,S).GetValue(null);
    static void VerifyGrid(){
        var viewport=ZGet<RectTransform>("_view");
        var clicks=ZGet<RectTransform>("_clickLayer");
        var tints=ZGet<Image[,]>("_tints");
        var layer=ZGet<RectTransform>("_floorLayer");
        var art=(RectTransform)layer.Find("Director.heart");
        Need(art!=null && art.GetComponent<Image>().sprite!=null,"district floor missing");
        var floor=layer.GetComponentsInChildren<Image>().Where(i=>i.sprite!=null && !i.transform.IsChildOf(art)).ToArray();
        var center=(Func<Pos,Vector2>)view.GetMethod("DevCellView",S).CreateDelegate(typeof(Func<Pos,Vector2>));
        var at=(Func<Vector2,Pos>)view.GetMethod("DevCellAt",S).CreateDelegate(typeof(Func<Vector2,Pos>));
        var scale=ZGet<float>("_cell");
        Vector2 Point(RectTransform r,Vector2 uv){
            var v=viewport.InverseTransformPoint(r.TransformPoint(uv));
            return new Vector2(v.x,-v.y);
        }
        Need(floor.Length==391,"floor count");
        for(int index=0;index<391;index++){
            int x=index%23,y=index/23;
            var p=new Pos(x,y);
            var r=(RectTransform)clicks.GetChild(index);
            var expected=center(p);
            var actual=Point(r,r.rect.center);
            var tint=tints[x,y].rectTransform;
            var tile=floor[index].rectTransform;
            Need((actual-expected).magnitude<.02f && at(actual)==p &&
                 (Point(tint,tint.rect.center)-expected).magnitude<.02f &&
                 (Point(tile,tile.rect.center)-expected).magnitude<.02f,"misaligned tile "+index);
            Need(Math.Abs(Vector2.Distance(Point(r,r.rect.min),Point(r,r.rect.max))-scale*Mathf.Sqrt(2))<.02f &&
                 r.GetComponent<Image>().raycastTarget && !tints[x,y].raycastTarget,"click size "+index);
        }
        Need(ZGet<RectTransform>("_panFree").gameObject.activeSelf,"overlay hidden");
        var hint=ZGet<RectTransform>("_pan").Find("Director.ChipHint") as RectTransform;
        var socket=(RectTransform)art.Find("Socket");
        var target=center(new Pos(11,8));
        Need((Point(socket,socket.rect.center)-target).magnitude<.02f,"socket drift");
        Need(hint!=null && (Point(hint,hint.rect.center)-target+new Vector2(0,2.24f*scale)).magnitude<.02f,"terminal hint drift");
    }
    static void BuildOnlyMap(){
        if(zoomRoot!=null)UnityEngine.Object.Destroy(zoomRoot.gameObject);
        zoomRoot=Layer(zoomBoard.transform,"zoom");
        Set("_holder",zoomRoot.gameObject);
        mapBuildCount++;
        long t=SW.GetTimestamp();
        map(zoomRoot);
        mapMs=(SW.GetTimestamp()-t)*1000.0/SW.Frequency;
    }
    static void RefreshOnlyCells(bool full){
        Need(full,"partial rebuild at zoom end");
        refreshCount++;
        long t=SW.GetTimestamp();
        cellBoxes(zoomBattle.Grid);
        boxesMs=(SW.GetTimestamp()-t)*1000.0/SW.Frequency;
        rebuild();
        lastRedrawn=ZGet<int>("DevStaticCellsRedrawn");
    }
    static IEnumerable<CodeInstruction> ShoplessBuild(IEnumerable<CodeInstruction> source){
        yield return CodeInstruction.Call(typeof(LabRunner),nameof(BuildOnlyMap));
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static IEnumerable<CodeInstruction> IsolateMap(IEnumerable<CodeInstruction> instructions){
        foreach(var op in instructions){
            if(op.Calls(view.GetMethod("Refresh",S)))op.operand=typeof(LabRunner).GetMethod("RefreshOnlyCells",S);
            yield return op;
        }
    }
    static void ViewWarning(string text)=>Debug.LogWarning("VIEW warning "+text);
    static System.Collections.IEnumerator ZoomCases(Harmony h){
        Prep("Cancel");
        ulong seed=13115625074306103249UL;
        bool master=Environment.GetCommandLineArgs().Contains("-masterRoom");
        var rs=new RoomSetup{SiteId="local.rat_director.hive09",Difficulty=master?(RunDifficulty)2:RunDifficulty.Normal,Objective=RoomObjective.Fetch};
        T("HivePatrol").GetMethod("Prepare",S).Invoke(null,new object[]{6,rs});
        h.Patch(T("Director").GetMethod("Warn",S),prefix:new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(ViewWarning),S)));
        CustomUIManager.Instance=new GameObject("staged art").AddComponent<CustomUIManager>();
        var b=zoomBattle=new Battle(rs,new RulesConfig(),seed);
        string positions=string.Join(" ",b.Units.Where(u=>!u.IsAlly).OrderBy(u=>u.Id).Select(u=>u.Pos.X+","+u.Pos.Y));
        Debug.Log("VIEW zoom heart seed="+seed+" player="+b.Player.Pos.X+","+b.Player.Pos.Y+" enemies="+positions);
        Need(b.Grid.W==23&&b.Grid.H==17&&b.Player.Pos==new Pos(2,14)&&positions=="8,2 14,2 19,3 3,4 6,4 16,4"+(master?" 4,7 18,7":""),"original starting cells");
        var rooms=T("HiveCommand").GetField("Rooms",S).GetValue(null);
        Need((bool)T("HiveCommand").GetMethod("InDistrict",S).Invoke(null,new object[]{b}),"district registration during battle creation");
        bool reuse=true;
        h.Patch(view.GetMethod("BuildBase",S),transpiler:new HarmonyMethod(typeof(LabRunner).GetMethod("ShoplessBuild",S)));
        h.Patch(view.GetMethod("FinishZoom",S),transpiler:new HarmonyMethod(typeof(LabRunner).GetMethod("IsolateMap",S)));
        map=(Action<RectTransform>)view.GetMethod("BuildMap",S).CreateDelegate(typeof(Action<RectTransform>));
        cellBoxes=(Action<NightRun.Rules.Grid>)view.GetMethod("EnsureCellBoxes",S).CreateDelegate(typeof(Action<NightRun.Rules.Grid>));
        rebuild=(Action)view.GetMethod("RebuildObjects",S).CreateDelegate(typeof(Action));
        var start=(Func<Vector2,float,bool>)view.GetMethod("ZoomToward",S).CreateDelegate(typeof(Func<Vector2,float,bool>));
        var tick=(Action<float>)view.GetMethod("ZoomTick",S).CreateDelegate(typeof(Action<float>));
        var refill=(Action<Battle>)T("RoomParts").GetMethod("Tick",S).CreateDelegate(typeof(Action<Battle>));
        zoomBoard=new GameObject("zoom lab",typeof(Canvas)).GetComponent<Canvas>();
        zoomBoard.renderMode=RenderMode.ScreenSpaceOverlay;
        var prepare=Stage(b);while(prepare.MoveNext())yield return null;
        Set("_b",b);Set("_playing",false);Set("_panReset",true);Set("_zoomCell",0f);Set("AreaH",932f);
        long entry=SW.GetTimestamp();
        Call("Build");RefreshOnlyCells(true);
        double entryMs=(SW.GetTimestamp()-entry)*1000.0/SW.Frequency;
        Debug.Log($"VIEW zoom enter cell={ZGet<float>("_cell")} pan={ZGet<float>("_pxMax")},{ZGet<float>("_pyMax")} map={mapMs:F3}ms boxes={boxesMs:F3}ms board={entryMs:F3}ms");
        Need(ZGet<float>("_cell")==53f,"initial fit");
        Need(T("DistrictArt").GetMethod("For",S).Invoke(null,new object[]{b})!=null,"district atlas and floor attached");
        var referencePan=ZGet<RectTransform>("_pan");
        var retained=ZGet<List<RectTransform>>("_objS").ToArray();
        var prop=retained.First(r=>r.childCount>0).GetChild(0) as RectTransform;
        var delta=prop.anchoredPosition-new Vector2(ZGet<float>("_ox"),-ZGet<float>("_oy"));
        var propScale=prop.localScale;
        var originalTints=ZGet<Image[,]>("_tints");
        for(int f=0;f<40;f++){refill(b);yield return null;}
        int[] target={81,90,53,90,78,68,53};
        // One compatible wheel sequence. The probe records the resulting
        // sizes, not the actual input stream or the pointer location.
        int[] wheel={3,1,-4,4,-1,-1,-2};
        int[] x={423,640,0,640,352,112,0},y={607,778,0,778,550,360,0};
        var anchor=new Vector2(760,466);
        // End at the same rounded size: no Build call should occur.
        Need(start(anchor,1.002f),"control start");
        tick(1f/60);
        Need(!ZGet<bool>("_zoomAnim")&&mapBuildCount==1&&refreshCount==1,"unnecessary build");
        Debug.Log("VIEW zoom control same rounded size builds=0");
        for(int i=0;i<target.Length;i++){
            int before=mapBuildCount;
            var focal=(Vector2)Call("ZoomGridAt",anchor);
            mapMs=boxesMs=0;
            float old=ZGet<float>("_cell");
            if(i==5)b.Player.Pos=new Pos(5,11);
            int direction=Math.Sign(wheel[i]);
            for(int turn=0;turn<Math.Abs(wheel[i]);turn++){
                Need(start(anchor,Mathf.Pow(1.15f,direction)),"wheel tick rejected");
                if(turn!=Math.Abs(wheel[i])-1){
                    tick(1f/60);yield return null;
                    Need(mapBuildCount==before,"intermediate zoom rebuilt the map");
                }
            }
            double peak=0,finish=0,wall=0;
            int steps=0;
            while(ZGet<bool>("_zoomAnim")){
                Need(++steps<90,"zoom did not finish");
                refill(b);
                long t=SW.GetTimestamp();
                tick(1f/60);
                double elapsed=(SW.GetTimestamp()-t)*1000.0/SW.Frequency;
                if(ZGet<bool>("_zoomAnim"))peak=Math.Max(peak,elapsed);else finish=elapsed;
                yield return null;
                wall=(SW.GetTimestamp()-t)*1000.0/SW.Frequency;
            }
            Need(mapBuildCount==before+(reuse?0:1)&&refreshCount==i+2,"unexpected zoom rebuilds "+mapBuildCount+" refresh="+refreshCount);
            var layer=ZGet<RectTransform>("_clickLayer");
            int objects=zoomRoot.GetComponentsInChildren<RectTransform>(true).Length;
            int count=new[]{"_objS","_objD","_topS","_topD"}.Sum(n=>ZGet<List<RectTransform>>(n).Count);
            Debug.Log($"VIEW zoom step={i+1} {old}->{ZGet<float>("_cell")} pan={ZGet<float>("_pxMax")},{ZGet<float>("_pyMax")} ticks={steps} tickPeak={peak:F3}ms finish={finish:F3}ms map={mapMs:F3}ms boxes={boxesMs:F3}ms rects={objects} cellParts={count} hits={layer.childCount} wheel={wheel[i]} dt={Time.unscaledDeltaTime*1000:F3}ms");
            Need(ZGet<float>("_cell")==target[i]&&ZGet<float>("_pxMax")==x[i]&&ZGet<float>("_pyMax")==y[i],"layout mismatch");
            Need(layer.childCount==391&&count==1564,"targets and containers");
            if(reuse){
                Need(referencePan==ZGet<RectTransform>("_pan") && retained.SequenceEqual(ZGet<List<RectTransform>>("_objS")) &&
                     ReferenceEquals(originalTints,ZGet<Image[,]>("_tints")),"lost retained layers");
            }
            VerifyGrid();
            Debug.Log($"VIEW static step={i+1} redrawn={lastRedrawn} wall={wall:F3}ms");
            {
                var expected=new Vector2(ZGet<float>("_ox"),-ZGet<float>("_oy"))+delta*(target[i]/53f);
                Need(lastRedrawn==0 && prop!=null && (prop.anchoredPosition-expected).magnitude<.02f &&
                     Mathf.Abs(prop.localScale.x-propScale.x*target[i]/53f)<.0001f,"static geometry "+i);
            }
            float expectedX=Mathf.Round(Mathf.Clamp(ZGet<float>("_ox")+focal.x*target[i]-anchor.x,0,x[i]));
            float expectedY=Mathf.Round(Mathf.Clamp(ZGet<float>("_oy")+focal.y*target[i]-40-anchor.y,0,y[i]));
            Need(Math.Abs(ZGet<float>("_px")-expectedX)<=1 && Math.Abs(ZGet<float>("_py")-expectedY)<=1,"anchor drift");
            for(int f=0;f<12;f++){refill(b);yield return null;}
        }
        Debug.Log($"VIEW zoom PASS 7 transitions, {mapBuildCount-1} map builds and {refreshCount-1} full refresh requests, no stall timeout");
        Need(ModHelper.Report==null && mapBuildCount==1 && refreshCount==8,"unexpected trace or zoom rebuild");
        if(reuse){
            int builds=mapBuildCount;
            for(int j=0;j<20;j++){
                var a=new Vector2(j%3==0?75:1450,j%4==0?850:95);
                Need(start(a,j%2==0?2f:.5f),"cycle begin");
                int steps=0;
                while(ZGet<bool>("_zoomAnim")){
                    Need(++steps<100,"stuck zoom");
                    tick(1f/60);
                }
                VerifyGrid();
                Need(mapBuildCount==builds,"cycle rebuilt");
            }
            Need(ZGet<float>("_cell")==53f && ZGet<RectTransform>("_clickLayer").localScale==Vector3.one,
                 "scale drift");
            {
                var crate=b.Containers.First();
                crate.Searched=!crate.Searched;
                Need(start(anchor,1.15f),"state zoom");
                for(int j=0;j<60&&ZGet<bool>("_zoomAnim");j++)tick(1f/60);
                Need(lastRedrawn==1 && ZGet<bool[]>("_redraw")[b.Grid.Index(crate.Pos)],"missed crate change");
                Set("_globalSig",~ZGet<int>("_globalSig"));
                Need(start(anchor,.5f),"dirty zoom");
                for(int j=0;j<60&&ZGet<bool>("_zoomAnim");j++)tick(1f/60);
                Need(lastRedrawn==391,"stale static map");
                Debug.Log("VIEW invalidation PASS changed crate=1 stale map=391");
            }
            Call("Build");RefreshOnlyCells(true);
            Need(mapBuildCount==++builds && ZGet<RectTransform>("_pan")!=referencePan,"normal relayout was suppressed");
            // Opening loot can pan the map several hundred units. Rebuilding
            // during the pan must not clamp remote actors onto the player's row.
            float priorPan=ZGet<float>("_py");
            HeadRow.Stack AtPan(float y) {
                Set("_py",y);
                return (HeadRow.Stack)Call("StackOf",b.Player,100f,220f,true,true,true);
            }
            var closed=AtPan(0);
            var raised=AtPan(685);
            Need(closed.Bar.Y==raised.Bar.Y && closed.Acts.Y==raised.Acts.Y &&
                closed.Status.Y==raised.Status.Y && raised.Bar.Y<220f,"district head row drift");
            rooms.GetType().GetMethod("Remove").Invoke(rooms,new object[]{b});
            Need(AtPan(685).Top>=725f,"non-district head clamp");
            Set("_py",priorPan);
            Debug.Log("VIEW head rows PASS bag pan 0/685, native clamp preserved");
            Need(start(anchor,1.15f),"other room");
            for(int j=0;j<60&&ZGet<bool>("_zoomAnim");j++)tick(1f/60);
            Need(mapBuildCount==builds+1&&!ZGet<bool>("_zoomAnim"),"ordinary room must use native path");
            Debug.Log("VIEW zoom guards PASS 20 extra min/max cycles, all clicks, tints, floor, district atlas, socket and hint, overlay, off-center, relayout, ordinary room");
        }
        Prep("Cancel");UnityEngine.Object.Destroy(zoomBoard.gameObject);Set("_b",null);Set("_holder",null);
    }
}
