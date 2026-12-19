using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using HarmonyLib;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

public static class MachineryStyle {
    public static readonly Color PROGRESS_FILL=Color.green, PROGRESS_FILL_WARNING=Color.yellow, PROGRESS_FILL_DANGER=Color.red;
}

public sealed partial class LabRunner {
    static IEnumerable<CodeInstruction> UseSprite(IEnumerable<CodeInstruction> _,MethodBase original){
        yield return new CodeInstruction(original.Name=="WitnessText"?OpCodes.Ldnull:OpCodes.Ldc_I4_0);
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static IEnumerable<CodeInstruction> AttackStub(IEnumerable<CodeInstruction> _,MethodBase original){
        // No campaign, audio device, projectile assets or sidebar in the lab.
        // Run DrawSide's actual player gauge setter against live playback values.
        if(original.Name=="DrawSide"){
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Call,view.GetMethod("MeBarSet",S));
        }
        yield return new CodeInstruction(OpCodes.Ret);
    }
    static System.Collections.IEnumerator AttackCases(Harmony h,Transform parent){
        var quiet=new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(AttackStub),S));
        foreach(var name in new[]{"Note","SwingSound","HitSound","Fire","LandFloat","DrawSide"})
            h.Patch(view.GetMethod(name,S),transpiler:quiet);
        TField Field<TField>(string name)=>(TField)view.GetField(name,S).GetValue(null);
        var stub=new HarmonyMethod(typeof(LabRunner).GetMethod(nameof(UseSprite),S));
        // The standalone player has no game character wardrobe. Exercise native sprite fallback.
        foreach(var name in new[]{"PoseLook","PlayerLook","get_InUpper","WitnessText"})h.Patch(view.GetMethod(name,S),transpiler:stub);
        var art=typeof(Battle).Assembly.GetType("NightRun.Art");
        var cache=(Dictionary<string,Sprite>)art.GetField("Cache",S).GetValue(null);
        foreach(var key in new[]{"nr_player","nr_thief","nr_thief_down","nr_thief_up"})cache[key]=cache["nr_body"];
        bool staged=true;
        if(staged){
            foreach(string name in new[]{"PreparedDrawing"})h.CreateClassProcessor(T(name)).Patch();
        }
        h.CreateClassProcessor(T("OutsideTiles")).Patch();
        var maps=MapCases(h,cache,staged);while(maps.MoveNext())yield return null;
        var map=Enumerable.Repeat(new string('.',21),15).ToArray();
        map[5]="...t...t...t...t.....";
        map[7]=".........tP..t.......";
        map[9]="...t...t...t...t.....";
        var b=new Battle(new RoomSetup{Map=map},new RulesConfig(),834);
        var rooms=T("HiveCommand").GetField("Rooms",S).GetValue(null);
        rooms.GetType().GetMethod("Add").Invoke(rooms,new object[]{b,FormatterServices.GetUninitializedObject(T("HiveCommand"))});
        bool optimized=true;
        bool delayed=true;
        if(optimized){
            foreach(var name in new[]{"AttackRefresh","AttackPlayback"})h.CreateClassProcessor(T(name)).Patch();
            if(delayed)Need(ModReflect.MarkBindings==0,"view bound before registration");
        }
        var p=b.Player;
        if(staged){
            var prep=Stage(b);while(prep.MoveNext())yield return null;
            foreach(string task in new[]{"PrepareSet","PrepareDraw"})T("PlayerGauge").GetMethod(task,S).Invoke(null,null);
        }
        foreach(var type in new[]{"ViewSections","BattleClock","PaintTiming","BeatTiming","DirectorLimit","ZoomTiming","TrialDesktop","TrialScreen"})Need(mod.GetType("NightRunRatDirector."+type)==null,"testing type in production "+type);
        Unit enemy=b.Units[1];
        Set("_b",b);Set("_eventsShown",b.Events.Count);Call("StartPlayback");Set("_playing",true);Set("_holder",parent.gameObject);
        if(delayed)Need(ModReflect.MarkBindings==1,"first playback did not bind HeadMarks");
        Call("BuildMap",Layer(parent,"attackMap"));
        Set("_fxLayer",null);
        var pos=Field<Dictionary<int,Pos>>("_visPos");
        var hp=Field<Dictionary<int,int>>("_visHp");
        var ar=Field<Dictionary<int,int>>("_visAr");
        foreach(var u in b.Units){
            if(!u.IsAlly)u.Mood=Mood.Hostile;
            u.Kit=new ArmorKit{Pieces=new[]{new ArmorPiece{Max=100,Dur=80,Prot=10,Eff=200}}};
            pos[u.Id]=u.Pos;hp[u.Id]=u.Hp;ar[u.Id]=80;
        }
        var queue=Field<List<BattleEvent>>("_queue");
        var flush=(Action)view.GetMethod("FlushRebuild",S).CreateDelegate(typeof(Action));
        var objects=Field<Dictionary<int,RectTransform>>("_uObj");
        int Count()=>Field<int>("DevUnitBoxesReused");
        void Paint(){
            Set("_rebuildDue",true);Set("_queueAt",queue.Count);flush();
            Need(!Field<bool>("_rebuildDue"),"pending draw");
        }
        queue.Add(new BattleEvent{Type=EventType.RoundStart});
        for(int i=0;i<12;i++){
            enemy=b.Units[1+i%10];
            queue.Add(new BattleEvent{Type=i%2==0?EventType.EnemyHit:EventType.EnemyShotHit,UnitId=enemy.Id,TargetId=p.Id,From=enemy.Pos,To=p.Pos});
            queue.Add(new BattleEvent{Type=EventType.ArmorHit,UnitId=p.Id,TargetId=79-i,Amount=1});
            queue.Add(new BattleEvent{Type=EventType.Damaged,UnitId=p.Id,Amount=1});
        }
        Set("_queueAt",1);Set("_rebuildDue",true);
        var firstWatch=System.Diagnostics.Stopwatch.StartNew();flush();firstWatch.Stop();
        Debug.Log($"VIEW first objects 21x15 11 units={firstWatch.Elapsed.TotalMilliseconds:F3}ms");
        
        Need(objects.Count==11,"unit count "+objects.Count);
        var reuse=true;
        var facingBox=objects[b.Units.First(u=>!u.IsAlly&&!u.Pest&&!u.Down).Id];
        RectTransform[] Lines(RectTransform box)=>Enumerable.Range(0,box.childCount)
            .Select(i=>(RectTransform)box.GetChild(i)).Where(t=>t.name=="line"&&t.gameObject.activeSelf).ToArray();
        var firstLines=Lines(facingBox);
        Need(firstLines.Length==2,"expected direction arrow");
        RectTransform Shadow(RectTransform box)=>(RectTransform)Enumerable.Range(0,box.childCount)
            .Select(i=>box.GetChild(i)).First(t=>t.gameObject.activeSelf);
        var oldShadow=Shadow(facingBox);
        Need(!oldShadow.GetComponent<Image>().raycastTarget && oldShadow.GetComponent<Image>().sprite==null,"expected passive shadow");
        var play=(Func<BattleEvent,int,float>)view.GetMethod("PlayBeat",S).CreateDelegate(typeof(Func<BattleEvent,int,float>));
        Action<Battle> tick=staged?(Action<Battle>)T("RoomParts").GetMethod("Tick",S).CreateDelegate(typeof(Action<Battle>)):null;
        // The resolved cell and staged cell differ until PlayBeat. This
        // isolates the first player's movement visuals, excluding RecApply.
        var origin=p.Pos;var next=new Pos(origin.X,origin.Y-1);
        var marker=Fill("_meHp");
        // The native Motion component offsets the entire overlay back to
        // the old cell at t=0. Compare layout in the animated parent's space.
        var playerLayer=Field<Dictionary<int,RectTransform>>("_uOver")[p.Id];
        float LocalY(Image img)=>playerLayer.InverseTransformPoint(img.rectTransform.TransformPoint(Vector3.zero)).y;
        float startAt=LocalY(marker);
        for(int i=0;i<2;i++){
            for(int f=0;f<20;f++){tick?.Invoke(b);yield return null;}
            var action=new BattleEvent{Type=EventType.Moved,UnitId=p.Id,Amount=1,From=p.Pos,To=i==0?next:origin};
            p.Pos=action.To;
            queue.Insert(1,action);Set("_queueAt",2);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            Need(play(action,1)>0,"player movement missing");
            long played=clock.ElapsedTicks;
            Call("StatusAfterBeat",action);
            long noted=clock.ElapsedTicks;
            flush();clock.Stop();
            double Ms(long ticks)=>1000.0*ticks/System.Diagnostics.Stopwatch.Frequency;
            if(i==0)Debug.Log($"VIEW first player movement={clock.Elapsed.TotalMilliseconds:F3}ms play={Ms(played):F3}ms status={Ms(noted-played):F3}ms flush={Ms(clock.ElapsedTicks-noted):F3}ms");
            Need(pos[p.Id]==p.Pos && objects[p.Id].parent==Field<List<RectTransform>>("_objD")[b.Grid.Index(p.Pos)],"player position stale");
            var current=Fill("_meHp");
            Need(ReferenceEquals(current,marker)==staged,"player relocation reuse");
            Need(Mathf.Abs(LocalY(current)-startAt-(i==0?Field<float>("_cell"):0f))<.01f,"player bar position "+LocalY(current)+" vs "+startAt);
            queue.RemoveAt(1);Set("_queueAt",1);
        }
        var rebuilds=new List<double>();
        for(int sample=0;sample<15;sample++){
            tick?.Invoke(b);
            yield return null;
            Set("_rebuildDue",true);
            long begin=System.Diagnostics.Stopwatch.GetTimestamp();
            flush();
            rebuilds.Add((System.Diagnostics.Stopwatch.GetTimestamp()-begin)*1000.0/System.Diagnostics.Stopwatch.Frequency);
            var lines=Lines(facingBox);
            Need(lines.Length==2 && ReferenceEquals(firstLines[0],lines[0])==reuse,"unchanged arrow reuse");
            Need(ReferenceEquals(oldShadow,Shadow(facingBox))==reuse,"unchanged shadow reuse");
        }
        rebuilds.Sort();
        Debug.Log($"VIEW redraw 11 units median={rebuilds[7]:F3}ms peak={rebuilds[14]:F3}ms stationary passes=15");
        if(reuse){
            var layer=Layer(parent,"lineTest");
            void Arrow(float x,Dir dir)=>Call("FacingMark",layer,x,43f,dir);
            void Park(){
                foreach(var l in Lines(layer))T("UnitBars").GetMethod("ClearChild",S).Invoke(null,new object[]{l.gameObject});
                Need(Lines(layer).Length==0,"down arrow left on screen");
            }
            Arrow(1,Dir.Right);var priorLine=Lines(layer)[0];Park();
            Arrow(1,Dir.Right);Need(ReferenceEquals(priorLine,Lines(layer)[0]),"arrow not restored");Park();
            Arrow(1,Dir.Up);Need(!ReferenceEquals(priorLine,Lines(layer)[0]),"arrow turn");Park();
            priorLine=layer.GetChild(layer.childCount-1) as RectTransform;
            Arrow(15,Dir.Up);Need(!ReferenceEquals(priorLine,Lines(layer)[1]),"arrow movement");
            priorLine=Lines(layer)[0];Park();float scale=Field<float>("_cell");Set("_cell",scale+10);
            Arrow(15,Dir.Up);Need(!ReferenceEquals(priorLine,Lines(layer)[0]),"arrow zoom");
            Set("_cell",scale);Park();
            Debug.Log("VIEW direction PASS stationary, move, turn, zoom, hidden");
        }
        int before=Count();
        var samples=new List<double>();
        Image Fill(string group){
            var bar=Field<object>(group);
            return (Image)bar.GetType().GetField("Fill",I).GetValue(bar);
        }
        var originalHp=Fill("_meHp");var originalArmor=Fill("_meAr");
        float hpUnit=originalHp.rectTransform.sizeDelta.x/hp[p.Id];
        float arUnit=originalArmor.rectTransform.sizeDelta.x/ar[p.Id];
        int startHp=hp[p.Id],startAr=ar[p.Id];
        // Yield between beats so Unity can finish deferred Destroy calls.
        // Only the native flush and its Harmony hooks are timed.
        for(int index=1;index<queue.Count;index++){
            yield return null;
            int i=(index-1)/3;
            enemy=b.Units[1+i%10];
            var ev=queue[index];Set("_queueAt",index+1);
            float duration=play(ev,index);
            Need(duration>0,"missing attack beat "+ev.Type);
            Call("StatusAfterBeat",ev);
            Need(Field<bool>("_rebuildDue"),"attack did not request draw");
            if(ev.Type==EventType.EnemyHit)
                Need(Field<int>("_beatLungeId")==enemy.Id&&objects[enemy.Id].GetComponent("Motion")!=null,"lunge missing");
            if(ev.Type==EventType.Damaged)
                Need(Field<int>("_beatShakeId")==p.Id&&objects[p.Id].GetComponent("Flash")!=null,"hit animation missing");
            var t=System.Diagnostics.Stopwatch.StartNew();
            flush();t.Stop();
            samples.Add(t.Elapsed.TotalMilliseconds);
            Need(hp[p.Id]==startHp-i-(ev.Type==EventType.Damaged?1:0),"staged HP");
            Need(ar[p.Id]==startAr-i-((index-1)%3==0?0:1),"staged armor");
            Need(Math.Abs(Fill("_meHp").rectTransform.sizeDelta.x-hpUnit*hp[p.Id])<.01f,"HP fill");
            Need(Math.Abs(Fill("_meAr").rectTransform.sizeDelta.x-arUnit*ar[p.Id])<.01f,"armor fill");
            Need(!Field<bool>("_rebuildDue")&&!Field<bool>("_statusDue"),"pending attack paint");
        }
        samples.Sort();
        Debug.Log($"VIEW attack 21x15 seed=834 enemies=10 beats={samples.Count} unit-box refreshes={Count()-before} flush median={(samples[17]+samples[18])/2:F3}ms p95={samples[34]:F3}ms");
        Need(Count()-before==(optimized?0:792),"unexpected redraw count over 36 steady attack beats");
        if(optimized)Need(ReferenceEquals(originalHp,Fill("_meHp")) && ReferenceEquals(originalArmor,Fill("_meAr")),"lost player bars");
        // A resolved move has a new logical position while playback still
        // holds the old one. Exercise actual movement followed by a lunge.
        yield return null;
        var mover=b.Units.First(u=>u.Pos==new Pos(13,7));
        var from=mover.Pos;
        var to=new Pos(11,7);
        mover.Pos=to;
        var move=new BattleEvent{Type=EventType.Moved,UnitId=mover.Id,Amount=2,From=from,To=to};
        var strike=new BattleEvent{Type=EventType.EnemyHit,UnitId=mover.Id,TargetId=p.Id,From=to,To=p.Pos};
        var wound=new BattleEvent{Type=EventType.Damaged,UnitId=p.Id,Amount=1};
        var body=objects[mover.Id];
        var ground=Shadow(body);
        var oldGround=ground.anchoredPosition;
        var over=Field<Dictionary<int,RectTransform>>("_uOver")[mover.Id];
        var objectCells=Field<List<RectTransform>>("_objD");
        var topCells=Field<List<RectTransform>>("_topD");
        Need(body.parent==objectCells[b.Grid.Index(from)],"initial cell");
        Image movedHp=null,movedArmor=null;
        int prior=Count(),at=queue.Count;
        queue.AddRange(new[]{move,strike,wound});
        for(;at<queue.Count;at++){
            yield return null;
            Set("_queueAt",at+1);
            var ev=queue[at];
            var watch=System.Diagnostics.Stopwatch.StartNew();
            Need(play(ev,at)>0,"no move/attack duration");
            Call("StatusAfterBeat",ev);flush();
            watch.Stop();
            Need(pos[mover.Id]==to && objects[mover.Id]==body && body.parent==objectCells[b.Grid.Index(to)]
                 && over.parent==topCells[b.Grid.Index(to)],"movement left a stale unit or bar");
            if(ev.Type==EventType.Moved){
                Debug.Log($"VIEW movement beat+flush={watch.Elapsed.TotalMilliseconds:F3}ms");
                if(staged)Need(ReferenceEquals(originalHp,Fill("_meHp")),"unnecessary player bar rebuild");
                if(reuse)Need(ReferenceEquals(ground,Shadow(body)) &&
                    Math.Abs(ground.anchoredPosition.x-oldGround.x-(to.X-from.X)*Field<float>("_cell"))<.01f,
                    "shadow position stale after move");
                Need(Count()-prior==22,"movement refresh missing");
                movedHp=Fill("_meHp");movedArmor=Fill("_meAr");
            }
            if(ev.Type==EventType.EnemyHit)Need(Field<int>("_beatLungeId")==mover.Id,"missing post-move attack");
        }
        Need(Count()-prior==(optimized?22:66)&&hp[p.Id]==startHp-13,"move-attack-damage");
        Debug.Log($"VIEW move+attack PASS unit-box refreshes={Count()-prior} position, bars, lunge and damage");
        Need(ModHelper.Report==null,"unexpected trace");
        if(optimized){
            var hit=new BattleEvent{Type=EventType.EnemyHit,UnitId=enemy.Id,TargetId=p.Id};
            var miss=new BattleEvent{Type=EventType.EnemyShotMiss,UnitId=enemy.Id,TargetId=p.Id};
            void Check(bool full,string label,params BattleEvent[] events){
                int count=Count();
                queue.AddRange(events);Paint();
                Need((Count()>count)==full,label+" count "+(Count()-count));
            }
            Need(ReferenceEquals(movedHp,Fill("_meHp")) && ReferenceEquals(movedArmor,Fill("_meAr")),"lost bars after move");
            Check(false,"coalesced attack",hit,miss,new BattleEvent{Type=EventType.LinerSoak,UnitId=p.Id});
            Check(true,"no event/timer");
            if(staged){
                int ap=p.AP;
                var apFill=Field<Image>("_meApFill");
                var hpFill=Fill("_meHp");
                p.AP=1;Check(true,"player AP");
                Need(Field<Image>("_meApFill")==apFill && Fill("_meHp")==hpFill &&
                    Mathf.Abs(apFill.rectTransform.sizeDelta.x*Field<int>("_meApN")-(float)Field<object>("_meHp").GetType().GetField("Full",I).GetValue(Field<object>("_meHp")))<.01f,"AP stale");
                p.AP=b.Cfg.ActionPoints+2;Check(true,"player AP maximum");
                Need(Field<Image>("_meApFill")!=apFill&&Field<int>("_meApN")==p.AP,"AP capacity");
                p.AP=ap;Check(true,"restore slots");
                hpFill=Fill("_meHp");p.MaxHp+=10;Check(true,"HP capacity");
                Need(Fill("_meHp")!=hpFill,"HP pips stale");
                p.MaxHp-=10;Check(true,"restore HP");
                Debug.Log("VIEW player gauge PASS retained AP, capacity, staged HP and armour");
                var boxes=new Dictionary<int,RectTransform>();
                var line=Layer(parent,"intent-test");
                sampleA=cache["nr_body"];sampleB=cache["nr_icon_skull"];
                var oldMood=enemy.Mood;
                enemy.Mood=Mood.Unaware;
                Image[] Row(string icon,string trait,Color color,float x){
                    var layer=(RectTransform)Call("UnitBox",boxes,921,line);
                    var acts=Call("HeadActs",enemy,icon,null,"",color,trait);
                    Call("DrawActs",layer,enemy,new HeadRow.Box(x,20,130,20),acts);
                    return layer.GetComponentsInChildren<Image>(true).Where(i=>i.gameObject.activeSelf).ToArray();
                }
                var initial=Row("labA","labB",Color.green,0);
                Need(initial.Length==3 && initial[1].sprite==sampleB && initial[2].sprite==sampleA,"action icons");
                var replacement=Row("labA",null,Color.blue,60);
                Need(replacement.Length==2 && replacement[1]==initial[1] && replacement[1].sprite==sampleA &&
                    replacement[1].color==Color.blue && !initial[2].gameObject.activeSelf,"stale action slot");
                Need(Row(null,null,Color.white,0).Length==0,"leftover action plate");
                Need(Row("labB",null,Color.green,0)[1].sprite==sampleB,"action reactivation");
                enemy.Mood=oldMood;
                Debug.Log("VIEW action strip PASS icon swap, tint, shorten, hide, restore");
            }
            Check(true,"damage to enemy",new BattleEvent{Type=EventType.Damaged,UnitId=enemy.Id});
            Check(true,"different target",new BattleEvent{Type=EventType.EnemyHit,UnitId=enemy.Id,TargetId=b.Units[1].Id});
            Check(true,"unknown shooter",new BattleEvent{Type=EventType.EnemyHit,UnitId=901,TargetId=p.Id});
            Check(true,"capacity change",new BattleEvent{Type=EventType.TempSoak,UnitId=p.Id});
            Check(true,"mixed movement",hit,new BattleEvent{Type=EventType.Moved},miss);
            Check(true,"topple",new BattleEvent{Type=EventType.UnitDown});
            Check(true,"new enemy",new BattleEvent{Type=EventType.Reinforced});
            Check(true,"shutter",new BattleEvent{Type=EventType.ShutterLowered});
            Set("_cell",66f);Check(true,"zoom",hit);
            Set("_ox",33f);Check(true,"layout",hit);
            var standing=Field<HashSet<int>>("_visStanding");
            standing.Add(enemy.Id);Check(true,"standing hold",hit);
            standing.Remove(enemy.Id);Check(true,"timer completed on attack",hit);

            // Hold an empty pre-attack status row until the last pending hit.
            var rows=Field<Dictionary<int,HeadRow.Stack>>("_headStack");
            var frozen=Field<System.Collections.IDictionary>("_statusBefore");
            frozen[p.Id]=Activator.CreateInstance(frozen.GetType().GetGenericArguments()[1]);
            p.Bleeding=true;
            queue.Add(new BattleEvent{Type=EventType.Moved});
            var dmg=new BattleEvent{Type=EventType.Damaged,UnitId=p.Id,Amount=1};
            queue.Add(dmg);Set("_queueAt",queue.Count-1);Set("_rebuildDue",true);flush();
            Need(rows[p.Id].Status.H==0,"premature status change");
            int n=Count();Set("_queueAt",queue.Count);Call("StatusAfterBeat",dmg);flush();
            Need(Count()>n&&rows[p.Id].Status.H>0&&Field<RectTransform>("_statusLayer").childCount>0,"status row not restored");
            frozen.Clear();
            Check(false,"stable after status",hit);
            // StartPlayback reuses the list. The first repaint must be full,
            // even if fast-forward moved the cursor beyond the old cursor.
            int cursor=queue.Count;
            Call("StartPlayback");
            for(int j=0;j<cursor;j++)queue.Add(hit);
            Check(true,"next playback",hit);Check(false,"second beat",hit);
            rooms.GetType().GetMethod("Remove").Invoke(rooms,new object[]{b});
            Call("StartPlayback");Check(true,"other room",hit);Check(true,"other room repeat",hit);
            b.Boss=true;b.LedgerRoom=true;Call("StartPlayback");
            Check(true,"ledger first",hit);Check(false,"ledger repeat",miss);
            b.LedgerRoom=false;
            b.Units.Add(Enemies.MeatRat(88,new Pos(1,1),b.Cfg));
            Call("StartPlayback");Check(true,"rat first",hit);Check(false,"rat repeat",miss);
            Set("_playing",false);Check(true,"end",hit);
            if(delayed){
                Need(ModReflect.MarkBindings==1,"repeated reflection on playback");
                Need(mod.GetType("NightRunRatDirector.ViewMetrics")==null,"profiling still active");
                Debug.Log("VIEW runtime binding PASS");
            }
            Debug.Log("VIEW attack guards PASS mixed beats, timers, capacity, damage, status row, new playback, ordinary room, ledger, rat, end");
        }
        Set("_playing",false);Set("_b",null);Set("_holder",null);
    }
}
