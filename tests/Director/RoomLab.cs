using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;

public class EmporiumEntry : MonoBehaviour {}
public class WindowsHandler : MonoBehaviour {}

public sealed partial class LabRunner {
    static void CardCases(Harmony h){
        var people=new List<Rect>();
        var prior=new List<Rect>();
        var results=new List<Rect>();
        for(int i=0;i<10;i++)people.Add(new Rect(300+62*(i%5),135+85*(i/5),55,102));
        for(int pass=0;pass<2;pass++){
            T("DirectorHost").GetProperty("Native",S).SetValue(null,pass==1);
            if(pass==1){
                Need((bool)T("TipMeasure").GetMethod("Supported",S).Invoke(null,null),"tip signatures");
                T("TipMeasure").GetMethod("Bind",S).Invoke(null,null);
            }
            var timer=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<64;i++){
                if(i%8==0)prior.Clear();
                Set("_px",i%3*83f);Set("_py",i%4*29f);Set("_cell",i%2==0?53f:90f);
                float x=300+i*43%421,y=120+i*31%256;
                var rect=(Rect)Call("PlaceCard",new Rect(0,0,270+i%5*11,100+i%3*14),x,x+(i%2==0?26.5f:45f),y,y+103f,prior,people);
                if(pass==0)results.Add(rect);else Need(rect.Equals(results[i]),"card "+i);
                prior.Add(rect);
            }
            Debug.Log($"VIEW card mode={pass} mean={timer.Elapsed.TotalMilliseconds/64:F3}ms");
        }
        Set("_px",0f);Set("_py",0f);Set("_cell",53f);
        Debug.Log("VIEW card PASS 64 placements and tip bindings");
    }
    // The lab has no game font pack. Inspect the keys at the last step before
    // text measurement, after the real BattleView preview has built its lines.
    static string[] moveKeys;
    static bool CaptureMove(List<KeyValuePair<string,Color>> lines){
        moveKeys=lines.Select(l=>l.Key).ToArray();
        return false;
    }
    static void PreviewCases(Harmony h){
        var info=view.GetMethod("InfoBox",S);
        var capture=typeof(LabRunner).GetMethod(nameof(CaptureMove),S);
        h.Patch(info,prefix:new HarmonyMethod(capture));
        int checks=0;
        void Check(Battle live,Pos cell,bool danger,bool spotted){
            Set("_b",live);
            var rng=live.RngSig();var state=live.StateFingerprint();
            for(int i=0;i<2;i++){
                moveKeys=null;
                Call("DrawMovePreview",cell);
                Need(moveKeys!=null && moveKeys.Contains("nightrun.battle.mp_threat")==danger &&
                     moveKeys.Contains("nightrun.battle.mp_safe")!=danger &&
                     moveKeys.Contains("nightrun.battle.mp_spotted")==spotted,"wrong move text "+cell+" "+string.Join(",",moveKeys??new string[0]));
                Need(live.RngSig()==rng && live.StateFingerprint()==state,"view changed live state");
                checks++;
            }
        }
        try{
            foreach(string room in new[]{"warehouse","dock","pursuit"}){
                string path=System.IO.Path.Combine(Application.dataPath,"..",room+"-preview.json");
                var data=RecJson.Obj(RecJson.Parse(System.IO.File.ReadAllText(path)));
                var result=RoomReplay.Run(data,null,(step,live)=>{
                    if(room=="pursuit"){
                        if(step==2)Check(live,new Pos(9,8),false,true);
                        if(step==4){
                            Need(live.Player.Hp==100,"pursuit initial reveal");
                            // This turn has no other source of attacks. Compare each
                            // legal hover twice with the attack count after ending it.
                            var preview=typeof(Battle).GetMethod("PreviewMove",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                            int legal=0;
                            var rng=live.RngSig();var state=live.StateFingerprint();
                            for(int j=0;j<live.Grid.Count;j++){
                                var dest=live.Grid.At(j);
                                var sim=(Battle)preview.Invoke(live,new object[]{BattleAction.Move(dest)});
                                if(sim==null||sim.Player.Pos!=dest)continue;
                                int before=sim.Stats.EnemyAttacks;
                                Need(sim.Apply(BattleAction.EndTurn()),"pursuit end "+dest);
                                bool attacked=sim.Stats.EnemyAttacks>before;
                                if(dest==new Pos(8,8))Need(attacked,"claw pursuit");
                                if(dest==new Pos(6,7))Need(!attacked&&sim.Find(3).Intent.Kind==IntentKind.Unleash,"haymaker pending");
                                Check(live,dest,attacked,false);
                                legal++;
                            }
                            Need(legal==25&&rng==live.RngSig()&&state==live.StateFingerprint(),"pursuit sweep");
                        }
                        if(step==5)Need(live.CardHitsYou(live.Find(4)) && !live.CardHitsYou(live.Find(5)),"pursuit attacker");
                        if(step==6){
                            Need(live.Player.Hp==80,"pursuit damage");
                            Check(live,new Pos(7,10),false,false);
                        }
                        if(step==9)Need(live.Player.Hp==80,"pursuit dodge");
                    }else if(room=="warehouse"){
                        if(step==12)Check(live,new Pos(14,1),true,true);
                        if(step==14)Need(live.Player.Hp==80,"warehouse damage");
                    }else{
                        if(step==2)Check(live,new Pos(9,8),false,true);
                        if(step==4)Need(live.Player.Hp==100,"dock initial reveal");
                        if(step==5)Check(live,new Pos(9,8),true,false);
                        if(step==7)Check(live,new Pos(7,10),false,false);
                        if(step==9)Need(live.Player.Hp==60,"dock dodge");
                    }
                });
                Need(result.Ok && result.Matched==(room=="warehouse"?14:room=="dock"?12:11),room+" replay "+result.Error+" "+result.FailWhat+" "+result.Actual);
            }
            Need(checks==62,"preview count");
            Debug.Log("VIEW preview PASS 62 move tooltips, warehouse 14/14, dock 12/12 and pursuit 11/11, unchanged RNG and state");
        } finally { h.Unpatch(info,capture);Set("_b",null);moveKeys=null; }
    }
    static void CardAvoidanceCases(){
        var cards=ZGet<List<Rect>>("_allCardRects");
        Rect Tip(){
            var args=new object[]{new Pos(7,10),330f,126f,null,0f,0f};
            Call("PlaceBoxScored",args);
            return new Rect((float)args[4],(float)args[5],330f,126f);
        }
        for(int pass=0;pass<2;pass++){
            T("DirectorHost").GetProperty("Native",S).SetValue(null,pass==1);
            for(int i=0;i<6;i++){
                float px=i%3*137f,py=i%3*49f;
                Set("_px",px);Set("_py",py);Set("_cell",i%2==0?53f:90f);
                var original=Tip();
                Set("_allCards",new GameObject("intent",typeof(RectTransform)).GetComponent<RectTransform>());
                cards.Add(new Rect(px+310,py+120,300,120));
                cards.Add(new Rect(px+615,py+110,300,108));
                // Reproduce the upper rows hidden by the third card on the dock.
                cards.Add(new Rect(original.x+36,original.y-56,300,108));
                var tip=Tip();
                Need(!cards.Any(r=>r.Overlaps(tip)),"intent obscures tip "+pass+"/"+i+" "+tip);
                Call("DropAllCards");
                Need(cards.Count==0 && Tip()==original,"stale intent boxes");
            }
        }
        Set("_px",0f);Set("_py",0f);Set("_cell",53f);
        Debug.Log("VIEW card avoidance PASS 12 placements and dismissals");
    }
    static void PlaceCases(Harmony h,Battle b){
        var tags=ZGet<List<Rect>>("_tagRects");
        var lines=ZGet<List<KeyValuePair<Vector2,Vector2>>>("_lineSegs");
        var keep=new Dictionary<Pos,float>();
        for(int i=0;i<b.Grid.Count;i+=3)keep[b.Grid.At(i)]=1+i%5;
        for(int i=0;i<8;i++){
            tags.Add(new Rect(110*i+30,62*i+22,121,34));
            lines.Add(new KeyValuePair<Vector2,Vector2>(new Vector2(70*i,130*i),new Vector2(820,350-i*2)));
        }
        var expected=new List<Vector3>();
        var times=new double[2];
        for(int pass=0;pass<2;pass++){
            T("DirectorHost").GetProperty("Native",S).SetValue(null,pass==1);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<36;i++){
                Set("_px",i%3*137f);Set("_py",i%4*49f);Set("_cell",i%2==0?53f:90f);
                Set("_badgeRect",new Rect(75+i*20,114,157,57));
                var args=new object[]{b.Grid.At(i*11%391),185f+(i%5)*48f,47f+i*4,i%7==0?null:keep,0f,0f};
                var result=(float)Call("PlaceBoxScored",args);
                var triple=new Vector3((float)args[4],(float)args[5],result);
                if(pass==0)expected.Add(triple);
                else Need((triple-expected[i]).sqrMagnitude<.0001f,"placement "+i+" "+triple+" vs "+expected[i]);
            }
            times[pass]=watch.Elapsed.TotalMilliseconds/36;
        }
        Set("_px",0f);Set("_py",0f);Set("_cell",53f);Set("_badgeRect",null);tags.Clear();lines.Clear();
        Debug.Log($"VIEW placement PASS positions+scores=36 before={times[0]:F3}ms after={times[1]:F3}ms");
        var reach=(Func<Battle,List<Pos>>)T("ReachPreview").GetMethod("Two",S).CreateDelegate(typeof(Func<Battle,List<Pos>>));
        int ap=b.Player.AP;
        for(int i=0;i<9;i++){
            b.Player.AP=i;
            Need(new HashSet<Pos>(b.ReachableTwoMoves()).SetEquals(reach(b)),"reach "+i);
        }
        b.Player.AP=ap;
        Debug.Log("VIEW reach PASS 9 AP cases");
    }
    static object Prep(string name,params object[] args)=>T("RoomParts").GetMethod(name,S).Invoke(null,args);
    static int Available(string key)=>((System.Collections.ICollection)T("RoomParts").GetField(key,S).GetValue(null)).Count;
    static int Cells()=>Available("statics")+Available("dynamicParts");
    static System.Collections.IEnumerator Stage(Battle b){
        Prep("Route",true);
        var tick=(Action<Battle>)T("RoomParts").GetMethod("Tick",S).CreateDelegate(typeof(Action<Battle>));
        for(int i=0;i<150;i++){tick(null);yield return null;}
        Prep("Enter",b);
    }
    static System.Collections.IEnumerator MapCases(Harmony h,Dictionary<string,Sprite> cache,bool staged){
        var quiet=new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(AttackStub),S));
        h.Patch(typeof(Battle).Assembly.GetType("NightRun.ProbeLog").GetMethod("Line",S),transpiler:quiet);
        PreviewCases(h);
        var tileSheet=new Texture2D(128,128);
        var second=new Texture2D(128,128);
        for(int a=0;a<4;a++)for(int x=0;x<2;x++)for(int y=0;y<2;y++)
            cache["nr_floor"+a+x+y]=Sprite.Create(a<2?tileSheet:second,new Rect(64*x,64*y,64,64),Vector2.zero,100,0,SpriteMeshType.FullRect);
        var map=Enumerable.Repeat(new string('.',23),17).ToArray();
        map[8]="...........P...........";
        var b=new Battle(new RoomSetup{Map=map},new RulesConfig(),834);
        var rooms=T("HiveCommand").GetField("Rooms",S).GetValue(null);
        rooms.GetType().GetMethod("Add").Invoke(rooms,new object[]{b,FormatterServices.GetUninitializedObject(T("HiveCommand"))});
        var canvas=new GameObject("RoomTest",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var build=(Action<RectTransform>)view.GetMethod("BuildMap",S).CreateDelegate(typeof(Action<RectTransform>));
        var cells=(Action<NightRun.Rules.Grid>)view.GetMethod("EnsureCellBoxes",S).CreateDelegate(typeof(Action<NightRun.Rules.Grid>));
        U Field<U>(string name)=>(U)view.GetField(name,S).GetValue(null);
        if(staged){
            var setup=Stage(b);while(setup.MoveNext())yield return null;
        }
        Set("_b",b);
        {
            Set("_playing",false);Set("_ox",25f);Set("_oy",45f);Set("AreaH",600f);
            PlaceCases(h,b);
            CardAvoidanceCases();
            CardCases(h);
        }
        var root=Layer(canvas.transform,"staged");
        int cellCount=staged?Cells():0,panelCount=staged?Available("images"):0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        build(root);timer.Stop();
        var cost=timer.Elapsed.TotalMilliseconds;
        timer.Restart();cells(b.Grid);timer.Stop();
        var floor=Field<RectTransform>("_floorLayer");
        Debug.Log($"VIEW room 23x17 BuildMap={cost:F3}ms EnsureCellBoxes={timer.Elapsed.TotalMilliseconds:F3}ms floor={floor.childCount}");
        foreach(string key in new[]{"_objS","_objD","_topS","_topD"}){
            var bag=Field<List<RectTransform>>(key);
            Need(bag.Count==391,"cells "+key);
            var parent=Field<RectTransform>(key.StartsWith("_obj")?"_objectLayer":"_topLayer");
            for(int i=0;i<bag.Count;i++){
                var r=bag[i];
                Need(r.parent==parent&&r.GetSiblingIndex()==i*2+(key.EndsWith("S")?0:1)&&r.gameObject.activeInHierarchy&&
                    r.name==(key.EndsWith("S")?"cs":"cd")&&r.anchorMax==Vector2.up&&r.pivot==Vector2.up&&r.sizeDelta==parent.sizeDelta,"cell order/layout");
            }
        }
        var click=Field<RectTransform>("_clickLayer");
        Need(click.childCount==391&&click.GetComponentsInChildren<Image>().All(i=>i.raycastTarget&&i.GetComponent("BattleCell")!=null),"click target");
        Need(Field<Image[,]>("_tints").Cast<Image>().All(i=>i!=null&&!i.raycastTarget&&i.gameObject.activeInHierarchy),"tints");
        if(staged){
            Need(cellCount-Cells()==1564,"incomplete cells");
            Need(panelCount-Available("images")>782,"unused panels");
            var mesh=floor.GetComponentsInChildren<Graphic>().Single(m=>m.GetType()==T("RangeMesh"));
            Need(mesh.rectTransform.rect.height>=b.Grid.H*Field<float>("_cell"),"grid bounds shorter than pan");
            var tiles=floor.GetComponentsInChildren<Image>();
            Need(tiles.Length==391&&!mesh.raycastTarget,"batched floor");
            // Build a second, ordinary map with no access to staged parts.
            rooms.GetType().GetMethod("Remove").Invoke(rooms,new object[]{b});
            var plain=Layer(canvas.transform,"ordinary");
            build(plain);cells(b.Grid);
            {
                var mask=root.Find("view/pan/outside");
                var originalMask=plain.Find("view/pan/outside");
                var parts=mask.GetComponentsInChildren<Graphic>().Where(g=>g.GetType()==T("OuterFloor")).ToArray();
                var images=originalMask.GetComponentsInChildren<Image>().Where(i=>i.sprite!=null).ToArray();
                Need(parts.Length==2 && mask.childCount==3 && images.Length>100,"outer floor batching "+mask.childCount);
                int count=0;
                foreach(var part in parts){
                    Need(!part.raycastTarget,"outer mesh intercepted click");
                    var matching=images.Where(i=>i.sprite.texture==part.mainTexture).ToArray();
                    using(var vh=new VertexHelper()){
                        part.GetType().GetMethod("OnPopulateMesh",I,null,new[]{typeof(VertexHelper)},null).Invoke(part,new object[]{vh});
                        Need(vh.currentVertCount==4*matching.Length,"outer quad count");
                        for(int k=0;k<matching.Length;k++){
                            var old=matching[k];var corners=new Vector3[4];old.rectTransform.GetWorldCorners(corners);
                            var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(old.sprite);
                            for(int j=0;j<4;j++){
                                UIVertex v=default;vh.PopulateUIVertex(ref v,k*4+j);
                                int at=(v.uv0.x==uv.x)?(v.uv0.y==uv.y?0:1):(v.uv0.y==uv.y?3:2);
                                Need((part.transform.TransformPoint(v.position)-corners[at]).magnitude<.01f &&
                                    v.color.Equals((Color32)old.color),"outside position/UV/tint");
                            }
                            count++;
                        }
                    }
                }
                Need(count==images.Length,"missing floor tiles");
                Debug.Log("VIEW outer PASS "+count+" tiles, two textures, geometry, flip, UV and tint");
            }
            var original=Field<RectTransform>("_floorLayer").GetComponentsInChildren<Image>();
            var lines=original.Where(i=>i.sprite==null).ToArray();
            var originals=original.Where(i=>i.sprite!=null).ToArray();
            Need(originals.Length==tiles.Length&&lines.Length>782,"ordinary map");
            for(int k=0;k<tiles.Length;k++){
                var r=tiles[k].rectTransform;var o=originals[k].rectTransform;
                Need(tiles[k].color==originals[k].color&&tiles[k].sprite==originals[k].sprite&&
                    r.anchoredPosition==o.anchoredPosition&&r.localScale==o.localScale&&r.sizeDelta==o.sizeDelta&&r.pivot==o.pivot,"tile mismatch");
            }
            using(var vh=new VertexHelper()){
                mesh.GetType().GetMethod("OnPopulateMesh",I,null,new[]{typeof(VertexHelper)},null).Invoke(mesh,new object[]{vh});
                Need(vh.currentVertCount==lines.Length*4,"floor vertex count");
                for(int k=0;k<lines.Length;k++){
                    var corners=new Vector3[4];lines[k].rectTransform.GetWorldCorners(corners);
                    for(int j=0;j<4;j++){
                        UIVertex v=new UIVertex();vh.PopulateUIVertex(ref v,k*4+j);
                        Need((mesh.transform.TransformPoint(v.position)-corners[j]).magnitude<.01f && v.color.Equals((Color32)lines[k].color),"grid geometry");
                    }
                }
            }
            Prep("Cancel");
            yield return null;
            Need(tiles.All(t=>t!=null && t.gameObject.activeInHierarchy),"adopted object destroyed");
            Debug.Log($"VIEW map PASS 1564 ordered cells, 391 hit targets, tiles and {lines.Length} grid strips, ordinary fallback, cleanup");
            var early=new Battle(new RoomSetup{Map=map},new RulesConfig(),835);
            rooms.GetType().GetMethod("Add").Invoke(rooms,new object[]{early,FormatterServices.GetUninitializedObject(T("HiveCommand"))});
            Prep("Route",true);
            Prep("Tick",new object[]{null});
            int prepared=Cells();Prep("Enter",early);
            Set("_b",early);
            build(Layer(canvas.transform,"fast entry"));cells(early.Grid);
            int used=prepared-Cells();
            Need(used>0 && used<=64 && Field<List<RectTransform>>("_objD").Count==391 &&
                Field<RectTransform>("_topLayer").childCount==782 &&
                Field<RectTransform>("_clickLayer").childCount==391,"partial build");
            Prep("Cancel");
            Debug.Log($"VIEW rapid entry PASS {used} prepared containers and native remainder");
        }
        UnityEngine.Object.Destroy(canvas.gameObject);
        Set("_b",null);Set("_cell",53f);Set("_ox",12f);Set("_oy",45f);
        Set("_fxLayer",null);
        yield return null;
    }
}
