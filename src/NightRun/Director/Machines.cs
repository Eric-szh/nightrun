using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NightRun.Rules;
using HarmonyLib;

namespace NightRunRatDirector {
    internal enum MachineAction { None, Search, Cool, Emergency, Clear, Reload, Card, Advance, Chase }
    // Separate per-battle state. The native record owns the unit, equipment, pile and intent.
    internal sealed class Machine {
        internal bool Shorted,Stripped,Rolled,Kept,Offered,Returned;
        // UI-only progress is stored with the room, never folded into a combat replay hash.
        internal bool Restun;
        // Positive = pending, -1 = spent. Room memory stores pending deadlines relative to round one.
        internal int BlastRound;
        // Frozen at arming, including after detonation for playback of the native blast FX.
        internal int BreakerRadius;
        internal Pos BlastOrigin;
        internal bool Armed=>BlastRound>0;
        internal bool Detonated=>BlastRound<0;
        internal int RetryRound=-1;
        internal string Panel;
        internal int Id,Kind,Heat,Partner=-1,Planned=-1,Acted=-1;
        internal bool FlashUsed,Alerted,HasClue,Committed,Charging;
        internal Pos Clue,Origin;
        internal Cue Lead;
        internal int Sweep;
        internal bool Retarget,Reacquiring;
        internal Intent Locked;
        internal MachineAction Action;
        internal int Limit,Breaches,RepairHp;
        internal bool Repaired,Reinforcement,Arrival;
        internal bool Cal=>Kind==Frames.Calibrator;
        public Machine(){}
        internal Machine Copy()=>(Machine)MemberwiseClone();
        internal static void Visit(RecVisitor v,Machine m){
            // Omit absent fields to preserve the hashes of pre-0.8.4.10 tapes.
            if(v.Reading||m.BlastRound!=0)m.BlastRound=v.I("blastRound",m.BlastRound);
            if(m.BlastRound!=0)m.BlastOrigin=v.P("blastOrigin",m.BlastOrigin);
            // Keep the exact wire format (and hash) for 0.8.4.10 and 0.8.4.11.
            if(v.Reading)m.BreakerRadius=v.B("wideBlast",false)?7:v.I("breakerRadius",0);
            else if(m.BreakerRadius==7)v.B("wideBlast",true);
            else if(m.BreakerRadius!=0)v.I("breakerRadius",m.BreakerRadius);
            m.Limit=v.I("steps",m.Limit);m.Breaches=v.I("breaches",m.Breaches);
            m.RepairHp=v.I("repairHp",m.RepairHp);m.Repaired=v.B("repaired",m.Repaired);
            m.Reinforcement=v.B("reinforcement",m.Reinforcement);m.Arrival=v.B("arrival",m.Arrival);
            m.Shorted=v.B("short",m.Shorted);m.Stripped=v.B("removed",m.Stripped);
            m.Rolled=v.B("rolled",m.Rolled);m.Kept=v.B("kept",m.Kept);
            m.Offered=v.B("offered",m.Offered);m.Returned=v.B("returned",m.Returned);
            m.Id=v.I("id",m.Id);m.Kind=v.I("kind",m.Kind);m.Heat=v.I("heat",m.Heat);
            m.Partner=v.I("partner",m.Partner);m.Planned=v.I("plan",m.Planned);m.Acted=v.I("acted",m.Acted);
            m.FlashUsed=v.B("flash",m.FlashUsed);m.Alerted=v.B("alert",m.Alerted);
            m.HasClue=v.B("hasClue",m.HasClue);m.Clue=v.P("clue",m.Clue);
            m.Committed=v.B("commit",m.Committed);m.Charging=v.B("charging",m.Charging);
            m.Origin=v.P("origin",m.Origin);m.Action=(MachineAction)v.I("action",(int)m.Action);
            m.Locked=RecCodec.Intent(v,m.Locked);
            m.Lead=(Cue)v.I("cue",(int)m.Lead);m.Sweep=v.I("sweep",m.Sweep);
            m.Retarget=v.B("retarget",m.Retarget);m.Reacquiring=v.B("reacquire",m.Reacquiring);
        }
    }

    internal sealed class MachinePost {
        internal Machine State;
        internal int Hp,Stun,Spare,Suppress,Extra,Ap,Flash,Skin,Protection,Facing;
        internal Pos Cell;
        internal bool Hurt,Warned,Shock,Seen;
        internal HeldItem Gun;
        internal Wounds Injuries;
        internal string[] Mods;
        internal int[] PlateWear;
        internal CardState Cards;
        public MachinePost(){}
        internal static void Visit(RecVisitor v,MachinePost p){
            p.State=v.O("machine",p.State,Machine.Visit);
            if(v.Reading||p.PlateWear!=null)p.PlateWear=v.IA("plateWear",p.PlateWear);
            p.Cell=v.P("location",p.Cell);p.Facing=v.I("look",(int)p.Facing);p.Skin=v.I("skin",p.Skin);p.Protection=v.I("protect",p.Protection);
            if(p.State!=null){
                p.State.Restun=v.B("tamper",p.State.Restun);
                p.State.RetryRound=v.B("locked",p.State.RetryRound==1)?1:-1;
                p.State.Panel=v.S("panel",p.State.Panel);
            }
            p.Gun=v.O("held",p.Gun,RecCodec.Held);p.Mods=v.SA("mods",p.Mods);
            p.Cards=v.O("deck",p.Cards,RecCodec.Cards);
            p.Injuries=v.O("injuries",p.Injuries,RecCodec.Wounds);
            p.Hp=v.I("hp",p.Hp);p.Stun=v.I("stun",p.Stun);p.Spare=v.I("spare",p.Spare);
            p.Suppress=v.I("layers",p.Suppress);p.Extra=v.I("extra",p.Extra);
            p.Ap=v.I("nextAp",p.Ap);p.Flash=v.I("nextFlash",p.Flash);
            p.Hurt=v.B("hurt",p.Hurt);p.Warned=v.B("warned",p.Warned);p.Seen=v.B("seen",p.Seen);p.Shock=v.B("shock",p.Shock);
        }
        internal static MachinePost Capture(Battle b,Unit u,Machine m){
            var p=new MachinePost{State=m.Copy(),PlateWear=MachinePlates.Capture(u),Hp=u.Hp,Stun=u.StunTurns,Shock=u.ShockStunned,
                Spare=u.SpareMags,Suppress=u.SuppressLayers,Extra=u.PinnedExtraCells,
                Hurt=u.Hurt,Warned=u.Warned,Seen=u.SawYou,Mods=u.GunMods?.ToArray(),Cards=u.Cards?.Clone()};
            p.State.Alerted|=u.Mood==Mood.Hostile;
            p.Injuries=u.Wounds?.Clone();
            p.State.Planned=m.Committed?1:-1;
            p.State.Acted=m.Arrival&&m.Acted==b.Round?1:-1;
            p.Cell=u.Pos;p.Facing=(int)u.Facing;p.Skin=Frames.SkinOf(b,u.Id);
            p.Protection=u.StunFreeRound>0&&u.StunFreeRound==b.Round?1:0;
            p.State.RetryRound=m.RetryRound==b.Round?1:-1;
            if(m.Armed)p.State.BlastRound=1+Math.Max(0,m.BlastRound-b.Round);
            if(u.Down)p.State.Offered=true;
            if(u.Gun!=null)p.Gun=RecCodec.Decode<HeldItem>(RecCodec.EncodeHeld(u.Gun),RecCodec.Held);
            if(p.Cards!=null){
                p.Ap=Math.Max(0,p.Cards.SuppressRound-b.Round);
                p.Flash=Math.Max(0,p.Cards.FlashRound-b.Round);
            }
            return p;
        }
        internal void Restore(Unit u){
            MachinePlates.Restore(u,PlateWear);
            if(Injuries!=null)u.Wounds=Injuries.Clone();
            u.StunFreeRound=Protection;u.Hp=Math.Min(u.MaxHp,Hp);u.StunTurns=Stun;u.ShockStunned=Shock;
            u.Hurt=Hurt;u.Warned=Warned;u.SawYou=Seen;u.SuppressLayers=Suppress;u.PinnedExtraCells=Extra;
            if(State.Alerted)u.Mood=Mood.Hostile;
            if(!State.Cal){
                if(Cards!=null&&Cards.Deck==CloseCombat.Deck(State.Kind)){
                    u.Cards=Cards.Clone();u.Cards.WindUpRound=0;u.Cards.DrawnRound=State.Committed?1:0;
                    u.Cards.SuppressRound=Ap;u.Cards.FlashRound=Flash;
                }
                return;
            }
            u.Gun=Gun==null?null:RecCodec.Decode<HeldItem>(RecCodec.EncodeHeld(Gun),RecCodec.Held);
            u.SpareMags=Spare;u.GunMods=Mods?.ToArray();
            u.Cards=Cards?.Clone()??new CardState{Deck=Calibration.Deck};
            u.Cards.WindUpRound=0;u.Cards.SuppressRound=Ap;u.Cards.FlashRound=Flash;
            u.Cards.DrawnRound=State.Committed?1:0;
        }
    }

    internal sealed class Machines {
        static readonly ConditionalWeakTable<Battle,Machines> Rooms=new ConditionalWeakTable<Battle,Machines>();
        static readonly ConditionalWeakTable<RoomMemory,List<MachinePost>> Memory=new ConditionalWeakTable<RoomMemory,List<MachinePost>>();
        readonly Dictionary<int,Machine> states=new Dictionary<int,Machine>();
        // Only the live view asks for this. Never clone or serialize a rendered preview.
        BlastPreview preview;
        internal static BlastPreview Preview(Battle b){
            if(b==null||!Rooms.TryGetValue(b,out var room)||b.IsOver)return null;
            return room.preview=BlastPreview.Sync(b,room.states,room.preview);
        }
        internal static bool Active(Battle b)=>b!=null&&Rooms.TryGetValue(b,out _);
        internal static Machine Of(Battle b,Unit u)=>u!=null&&!u.IsAlly&&b!=null&&Rooms.TryGetValue(b,out var room)&&room.states.TryGetValue(u.Id,out var m)?m:null;
        internal static void Normalize(Unit u){
            u.FeelsPain=false;u.Pain=0;u.Attitude=Attitude.Hostile;u.CarriesGoods=false;
            if(u.Mood==Mood.Challenging || u.Mood==Mood.Waiting)u.Mood=Mood.Hostile;
        }
        internal static void Join(Battle b,Unit u,int kind){
            if(!Rooms.TryGetValue(b,out var r))return;
            if(u.Kit!=null&&HiveModifiers.Has(b,HiveRates.Armor)&&
               r.states.TryGetValue(u.Id,out var existing)&&existing.Kind==kind)return;
            Normalize(u);
            r.states[u.Id]=new Machine{Id=u.Id,Kind=kind,Alerted=u.Mood==Mood.Hostile};
            if(kind==Frames.Calibrator){u.MaxHp=u.Hp=40+8*(int)b.Difficulty;u.MoveCells=2;}
            else CloseCombat.Init(b,u,kind);
            HiveModifiers.Boost(b,u,kind);
        }
        internal static void Attach(Battle b,RoomSetup rs,Dictionary<int,int> posts,Dictionary<int,int> skins,ulong seed,int room){
            if(Active(b))return;
            var r=new Machines();Rooms.Add(b,r);
            List<MachinePost> saved=null;
            if(rs.Memory!=null)Memory.TryGetValue(rs.Memory,out saved);
            foreach(var u in b.Units){
                if(!posts.TryGetValue(u.Id,out int post))continue;
                int kind=Frames.Kind(skins[u.Id]);
                Join(b,u,kind);
                if(rs.Memory==null&&HiveNews.For(b).Code==2){
                    u.Mood=Mood.Hostile;
                    // Investigate the entrance, never track the player through walls.
                    Tracking.Learn(r.states[u.Id],b.Entry,Cue.Dispatch);
                }
                var old=saved?.Find(p=>p?.State!=null&&p.State.Id==u.Id&&p.State.Kind==kind);
                if(kind==Frames.Calibrator){
                    u.AttackDamage=new[]{12,14,15}[(int)b.Difficulty];u.AttackHit=65+5*(int)b.Difficulty;
                    u.Cards=new CardState{Deck=Calibration.Deck,Pile=Calibration.Pile(b.Difficulty)};
                    if(rs.Memory==null)Equip(b,u,seed,room,post);
                }
                if(old!=null&&old.Hp>0){old.Restore(u);r.states[u.Id]=old.State.Copy();}
            }
            if(saved!=null)foreach(var post in saved){
                var state=post.State;
                if(state?.Reinforcement!=true||post.Hp<=0||state.Id<0||post.Skin<0||post.Skin>13||
                    Frames.Kind(post.Skin)!=state.Kind||b.Find(state.Id)!=null||!b.Grid.Walkable(post.Cell)||
                    b.IsOccupied(post.Cell)||rs.Memory.GoneUnits.Contains(state.Id))continue;
                var unit=Enemies.Thief(state.Id,post.Cell,b.Cfg);
                unit.Post=room==6?NorthPlan.Center:post.Cell;unit.Facing=(Dir)post.Facing;
                unit.Mood=state.Alerted?Mood.Hostile:Mood.Unaware;
                b.Units.Add(unit);skins[unit.Id]=post.Skin;Join(b,unit,state.Kind);
                post.Restore(unit);r.states[unit.Id]=state.Copy();
            }
            // Native GoneUnits removes the original actor. Restore only a non-acting body
            // at its last cell. Do not account for it as a new defeat or new equipment.
            if(saved==null)return;
            foreach(var p in saved){
                var state=p?.State;
                if(state==null||(!state.Shorted&&!state.Armed)||state.Stripped||p.Hp!=0||state.Id<0||state.Id==Vault.PatientId||
                   !rs.Memory.GoneUnits.Contains(state.Id)||b.Find(state.Id)!=null||
                   p.Skin<0||p.Skin>13||Frames.Kind(p.Skin)!=state.Kind||
                   p.Cell.X<0||p.Cell.Y<0||p.Cell.X>=b.Grid.W||p.Cell.Y>=b.Grid.H)continue;
                var shell=Enemies.Thief(state.Id,p.Cell,b.Cfg);
                p.Restore(shell);Normalize(shell);
                shell.Hp=0;shell.Body=state.Shorted?BodyState.Unconscious:BodyState.Dead;shell.Down=true;
                shell.LeavesGun=state.Kept;shell.HurtByPlayer=false;
                shell.CarriesGoods=false;
                var m=state.Copy();m.Returned=m.Offered=true;
                b.Units.Add(shell);skins[shell.Id]=p.Skin;r.states[shell.Id]=m;
            }
            int next=ModReflect.Get<int>(b,"_nextId");
            foreach(var u in b.Units)if(u.Id>=next&&u.Id!=Vault.PatientId)next=u.Id+1;
            foreach(int id in rs.Memory.GoneUnits)if(id>=next&&id!=Vault.PatientId)next=id+1;
            ModReflect.Set(b,"_nextId",next);
        }
        // Separate stream for the site's equipment pool. Never consume the route or combat RNG.
        static void Equip(Battle b,Unit u,ulong seed,int room,int post){
            var rng=new Rng(unchecked(seed^0x832BC39F5AD201UL^((ulong)(room+1)<<32)^((ulong)(post+1)*0x9e3779b97f4a7c15UL)));
            int d=(int)b.Difficulty;
            string[] pool={"handmade_pistol","heavy_handmade_pistol","glock_receiver"};
            string id=pool[d==0?0:d-1+rng.Next(2)];
            string[] mods=d>0&&rng.Next(2)==1?new[]{d==2?"rds":"rds_makeshift"}:Array.Empty<string>();
            if(!GunMods.Legal(id,mods))mods=Array.Empty<string>();
            var spec=GunMods.Spec(id,mods,b.Cfg);
            var generated=Enemies.GunThief(u.Id,u.Pos,b.Cfg,spec,rng);
            u.Gun=generated.Gun;u.SpareMags=generated.SpareMags;u.GunMods=mods;
        }
        internal static void Clone(Battle from,Battle to){
            if(!Rooms.TryGetValue(from,out var old))return;
            var next=new Machines();
            foreach(var pair in old.states)next.states.Add(pair.Key,pair.Value.Copy());
            Rooms.Add(to,next);
            foreach(var u in to.Units)if(next.states.ContainsKey(u.Id))Normalize(u);
        }
        internal static void Save(Battle b,RoomMemory memory){
            if(memory==null||!Rooms.TryGetValue(b,out var r))return;
            var list=new List<MachinePost>();
            foreach(var u in b.Units)if(!u.Escaped&&r.states.TryGetValue(u.Id,out var m)&&(m.Armed||(!u.Down&&u.Hp>0)||Recovery.Short(b,u)))
                list.Add(MachinePost.Capture(b,u,m));
            Memory.Remove(memory);Memory.Add(memory,list);
        }
        internal static void Codec(RecVisitor v,RoomMemory memory){
            if(v.Reading){
                var list=v.LO<MachinePost>("NRD0832",null,MachinePost.Visit);
                Memory.Remove(memory);if(list!=null)Memory.Add(memory,list);
            }else if(Memory.TryGetValue(memory,out var saved))v.LO("NRD0832",saved,MachinePost.Visit);
        }
        internal static void Record(Battle b,RecVisitor v){
            if(!Rooms.TryGetValue(b,out var r))return;
            if(!v.Reading){v.LO("NRD0832",r.states.Values.OrderBy(m=>m.Id).ToList(),Machine.Visit);return;}
            var list=v.LO<Machine>("NRD0832",null,Machine.Visit);
            if(list==null)return;
            r.states.Clear();foreach(var m in list)r.states[m.Id]=m;
        }
    }
    [HarmonyPatch(typeof(Battle),"TurnFromDoor")]
    internal static class MachineInit {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(Battle __instance){
            var rs=HiveSpawn.Building;
            if(rs==null)return;
            HiveCommand.Register(__instance,rs);
            HiveModifiers.Attach(__instance,rs);
            Frames.Attach(__instance,rs);
        }
    }
    [HarmonyPatch(typeof(Battle),"VisitCore")]
    internal static class MachineRecord {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(Battle __instance,RecVisitor __0)=>Machines.Record(__instance,__0);}
    [HarmonyPatch(typeof(Battle),nameof(Battle.Remember))]
    internal static class MachineSave {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(Battle __instance,RoomMemory __result)=>Machines.Save(__instance,__result);}
    [HarmonyPatch(typeof(RecCodec),nameof(RecCodec.Memory))]
    internal static class MachineRestore {
        static bool Prepare() => !DirectorHost.UseLegacy;
static void Postfix(RecVisitor __0,RoomMemory __1)=>Machines.Codec(__0,__1);}
}
