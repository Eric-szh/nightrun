using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NightRun.Rules;

static class PhaseFive {
    const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Get(object x,string name)=>x.GetType().GetField(name,I)!.GetValue(x)!;
    static void Set(object x,string name,object v)=>x.GetType().GetField(name,I)!.SetValue(x,v);
    public static void Return(Assembly mod,RulesConfig cfg,RouteNode node,Func<RoomSetup> setup,int station,RunDifficulty level){
        Type T(string n)=>mod.GetType("NightRunRatDirector."+n,true)!;
        object Call(string t,string method,params object[] args)=>T(t).GetMethod(method,S)!.Invoke(null,args)!;
        object Local(Battle b)=>Call(station==6?"CoreDefense":"Salvage","For",b);
        object State(Battle b,Unit u)=>Call("Machines","Of",b,u);
        void Interrupt(Battle battle,Unit target){
            var director=System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(T("Director"));
            var schedule=Call("Director","MakeSchedule",battle,battle.Round+1,false);
            var state=battle.StateFingerprint();var rng=battle.RngSig();
            var job=Activator.CreateInstance(T("Director").GetNestedType("CardJob",I)!,I,null,
                new object[]{schedule,BattleAction.EndTurn()},null)!;
            bool Fresh(Battle x)=>(bool)job.GetType().GetMethod("Unchanged",I)!.Invoke(job,new object[]{x})!;
            Check(Fresh(battle)&&!Fresh(battle.Clone(91)),"request tied to battle");
            target.SuppressLayers++;
            Check(!Fresh(battle),"reject late reply when pressure changes at same position");
            target.SuppressLayers--;
            var slot=T("DrawFromPatch").GetField("Schedule",S)!;
            Set(director,"openBattle",battle);Set(director,"cardJob",job);slot.SetValue(null,schedule);
            Call("BattleMemory","Begin",battle);
            Call("MovementSelection","Remember",Call("Director","MakeSchedule",battle,battle.Round,false));
            T("Director").GetMethod("TrackBattle",I)!.Invoke(director,new object?[]{null});
            Check(slot.GetValue(null)==null&&Get(director,"cardJob")==null&&Call("BattleMemory","Get",battle)==null&&
                Call("MovementSelection","InRound",battle)==null,"close cancels any waiting command and move");
            Check(state==battle.StateFingerprint()&&rng==battle.RngSig(),"interruption changed combat");
        }
        string tag=$"Phase5 {level} #{station} ";
        void Check(bool ok,string label){if(!ok)throw new Exception(tag+label);}
        var memory=node.Memory;
        // Use the native route's setup, not the practice desktop. A revisit rolls a fresh room seed.
        Battle Leave(Battle b,ulong seed){
            b.Player.Pos=b.Entry;
            Check(!node.Done&&b.CanApply(BattleAction.Leave(),out _)&&b.Apply(BattleAction.Leave())&&
                b.Outcome==Outcome.Left&&!b.ObjectiveDone,"entry exit without rewards");
            node.Memory=b.Remember(node.Memory);
            var encoded=RecCodec.Encode(node.Memory,RecCodec.Memory);
            node.Memory=RecCodec.Decode<RoomMemory>(encoded,RecCodec.Memory);
            var rs=setup();
            Check(!rs.WasDone&&rs.Memory!=null,"unfinished route");
            var back=new Battle(rs,cfg,seed){RecordEvents=true};
            Check(back.Round==1&&back.Player.Pos==back.Entry,"native new room");
            var sim=new Battle(RecCodec.DecodeSetup(RecCodec.EncodeSetup(rs)),cfg,seed){RecordEvents=true};
            Check(sim.StateFingerprint()==back.StateFingerprint()&&sim.RngSig()==back.RngSig(),"codec");
            var rec=RoomRecorder.Start(sim,rs,seed,null);
            Check(rec.Apply(sim,BattleAction.EndTurn())&&!rec.Broken,"record");
            var slot=T("DrawFromPatch").GetField("Schedule",S)!;
            var held=Call("Director","MakeSchedule",back,back.Round+1,false);
            slot.SetValue(null,held);
            var replay=RoomReplay.Run(rec.Finish(sim,null),null);
            Check(ReferenceEquals(slot.GetValue(null),held)&&
                (int)T("HiveStrip").GetField("Playback",S)!.GetValue(null)! ==0,"restore live director after playback");
            slot.SetValue(null,null);
            Check(replay.Ok&&replay.Steps==replay.Matched,"replay "+replay.FailWhat+" "+replay.Error);
            return back;
        }
        try{
            var first=new Battle(setup(),cfg,41){RecordEvents=true};
            var local=Local(first);
            if(station==6){
                Check(first.CanApply(BattleAction.Leave(),out _),"unactivated return");
                first.Player.Pos=new Pos(11,8);first.Player.AP=12;
                var activate=BattleAction.Search(814);
                Check(first.Apply(activate)&&!first.CanApply(BattleAction.Leave(),out _),"activation");
                var a=Leave(first,52);
                Check((int)Get(Local(a),"Prep")==2&&!a.CanApply(activate,out _),"paid once");
                Check(a.Apply(BattleAction.EndTurn()),"prep");
                var b=Leave(a,53);
                Check((int)Get(Local(b),"Prep")==1,"old preparation flag");
                Check(b.Apply(BattleAction.EndTurn()),"first wave");
                var c=Leave(b,54);
                Check((int)Get(Local(c),"Prep")==0&&c.Units.Count==b.Units.Count,"wave count");
                Set(Local(c),"Pending",0x12);
                var d=Leave(c,55);
                Check((int)Get(Local(d),"Pending")==0x12,"queue persisted");
                Set(Local(d),"Pending",0x10);
                var e=Leave(d,56);
                Check((int)Get(Local(e),"Pending")==0x10,"drained queue must not return");
            }else{
                var cell=(Pos)Get(local,"Job");
                Set(local,"Found",true);Set(local,"Sent",false);Set(local,"Due",first.Round+2);Set(local,"Missing",1);
                var u=first.Units.First(x=>!x.IsAlly);
                int hp=--u.Hp;u.SuppressLayers=2;u.PinnedExtraCells=1;
                u.Wounds=new Wounds{Leg=1};
                u.StunTurns=2;u.ShockStunned=true;
                Set(State(first,u),"Panel","in-progress-"+station);
                var next=Leave(first,42);
                Check(cell==(Pos)Get(Local(next),"Job")&&(bool)Get(Local(next),"Found"),"patient rerolled");
                Check(!(bool)Get(Local(next),"Sent")&&(int)Get(Local(next),"Due")==3&&(int)Get(Local(next),"Missing")==1,"pending patrol");
                var v=next.Find(u.Id);
                Check(v.Hp==hp&&v.Pos==u.Pos&&v.StunTurns==2&&v.SuppressLayers==2&&v.PinnedExtraCells==1&&
                      (string)Get(State(next,v),"Panel")=="in-progress-"+station,"persist unit and strip progress");
                Check(v.Wounds?.Leg==1&&!ReferenceEquals(v.Wounds,u.Wounds),"lost limb penalty");
                Set(Local(next),"Missing",0);Set(Local(next),"Sent",true);Set(Local(next),"Due",0);
                var again=Leave(next,43);
                Check(cell==(Pos)Get(Local(again),"Job")&&(bool)Get(Local(again),"Sent")&&(int)Get(Local(again),"Missing")==0,"repeat");
            }
            if(station==0){
                RoomSetup Forced(int model){
                    node.Memory=null;
                    var rs=new RoomSetup{SiteId=setup().SiteId,Difficulty=level,Objective=RoomObjective.Sneak};
                    Call("HivePatrol","Prepare",0,rs);Call("Frames","Trial",rs,0,834UL,model);
                    return rs;
                }
                var b=new Battle(Forced(3),cfg,834){RecordEvents=true};
                var u=b.UnitAt(new Pos(5,8))!;
                var machine=State(b,u);
                var planned=new Intent{Kind=IntentKind.Pursue,Card=CardKind.RatCharge,From=u.Pos,Dest=new Pos(9,8),
                    PlanAt=new Pos(10,8),HasPlanAt=true,TargetId=b.Player.Id,Dir=Dir.Right};
                u.Mood=Mood.Hostile;u.Cards.Pile.Clear();u.Cards.Drawn=(int)planned.Card;
                Call("Calibration","Commit",b,u,machine,planned,Enum.Parse(T("MachineAction"),"Card"));
                Set(machine,"Limit",5);Set(machine,"Heat",1);u.SuppressLayers=1;
                Interrupt(b,u);
                var restored=Leave(b,121);
                var guard=restored.Find(u.Id);
                Check(guard.Intent.Card==planned.Card&&guard.Intent.PlanAt==planned.PlanAt&&guard.Cards.Pile.Count==0&&
                    (int)Call("CloseCombat","Budget",restored,guard,State(restored,guard))==4&&
                    (int)Get(State(restored,guard),"Heat")==1,"pressure and committed charge");
                foreach(int chance in new[]{0,100}){
                    var cal=new Battle(Forced(2),new RulesConfig{GunDropChance=chance},834){RecordEvents=true};
                    var c=cal.UnitAt(new Pos(5,8))!;c.Hp=1;c.SpareMags=1;
                    typeof(Battle).GetMethod("Hurt",I)!.Invoke(cal,new object[]{c,10,WeaponClass.Shock,false,0,false,-1,false,false,default(ArmorStrike)});
                    var prior=State(cal,c);
                    Check((bool)Get(prior,"Shorted")&&(bool)Get(prior,"Rolled"),"short and capture");
                    Set(prior,"Panel","cache-partial");
                    var capture=T("MachineCapture").GetField("Active",S)!;
                    capture.SetValue(null,cal);
                    try{Check(cal.GunDrops().Count==1&&cal.GunDrops().Count==0,"capture offered once");}
                    finally{capture.SetValue(null,null);}
                    var re=Leave(cal,122);
                    var shell=re.Find(c.Id);var after=State(re,shell);
                    Check(shell.Down&&(bool)Get(after,"Shorted")&&(bool)Get(after,"Offered")&&
                       (bool)Get(after,"Kept")==(chance==100)&&(string)Get(after,"Panel")=="cache-partial"&&
                       re.GunDrops().Count==0&&re.Stats.Kills==0,"shorted body and single drop");
                }
                Console.WriteLine("PASS Phase5 pressure, interruption, shorted body, both capture decisions "+level);
            }
            Console.WriteLine("PASS "+tag+"route exit, memory, fresh seed, return, replay");
        }finally{node.Memory=memory;}
    }
}
