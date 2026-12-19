using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class HiveOrders
    {
        internal const string Instruction=BattleMemory.Instruction +
            "You coordinate the opposing thieves in the current Hive room in a turn-based grid game. "+
            "Terrain # wall, + half cover, . floor. [x,y] from upper left. Respect locked intents. "+
            "For each current_movement pick one landing from legal_landings for its card_id, never reuse a destination. "+
            "Use up to two backup_landings. For NEXT round select one offered card_id per unit from next_cards. "+
            "If player is absent, their location is unknown. Ignore boss statistics, this is a regular room. Refill cards are tentative. Never invent an action, position, or hidden information. "+
            "Return JSON only, e.g. {\"moves\":[{\"card_id\":\"2:Pursue\",\"landing\":[2,4],\"backup_landings\":[]}],"+
            "\"card_ids\":[\"2:Rush\"],\"intent\":\"本轮分散，下轮合围\"}. Include goal, plan and review.";
        internal static bool Eligible(Battle b,Unit u,int stun) =>
            HiveSite.Actor(b,u) && !MachineSelfDestruct.Armed(b,u) && !CoreDefense.Paused(b) && !u.Down && !u.Escaped && !u.Surrendered && u.Hp>0 &&
            u.Id!=b.AlarmRunnerId && u.Cards!=null && u.Cards.WindUp==0 && u.StunTurns<=stun && u.Mood==Mood.Hostile &&
            (Machines.Of(b,u)==null || (Calibration.Visible(b,u) && Machines.Of(b,u).Heat<2));

        private static int[] XY(Pos p)=>new[]{p.X,p.Y};
        internal static TacticalBoard Capture(Battle b,HashSet<int> claims)
        {
            if(!HiveSite.Is(b)) throw new ArgumentException("Wrong site");
            var g=b.Grid;
            var snap=new TacticalBoard{ Hive=true,Width=g.W,Height=g.H };
            var active=b.Units.Where(u=>HiveSite.Actor(b,u)&&!MachineSelfDestruct.Armed(b,u)&&!u.Down&&!u.Escaped&&!u.Surrendered).ToArray();
            foreach(var u in active)
            {
                var state=Machines.Of(b,u);
                if(!Eligible(b,u,1)||state?.Arrival==true||state?.Action==MachineAction.Advance||state?.Action==MachineAction.Chase) continue;
                var pool=CardSelection.Available(b,u);
                if(pool.Count==0 && !u.Cards.Pile.Any(i=>b.CanDraw(u,(CardKind)i)))
                    pool=CardSelection.Available(b,u,b.DeckList(u).Select(k=>(int)k).ToList());
                snap.Offers.AddRange(pool);
                var cells=MovementSelection.LegalLandings(b,u,claims);
                if(cells.Length==0) continue;
                var move=new CardOffer{Actor=u,Kind=u.Intent.Card};
                snap.MoveOffers.Add(move.Id,move);
                snap.Landings.Add(move.Id,cells);
            }
            snap.Data=new {
                site=HiveSite.Name+" · "+HiveCommand.SiteName(b),round=b.Round,difficulty=b.Difficulty.ToString(),
                terrain=Enumerable.Range(0,g.H).Select(y=>new string(Enumerable.Range(0,g.W)
                    .Select(x=>TacticalBoard.TerrainSymbol(g.Get(new Pos(x,y)))).ToArray())).ToArray(),
                player=active.Any(u=>b.SeesAlly(u,b.Player,true)) ? XY(b.Player.Pos) : null,
                units=active.Select(u=>new {unit_id=u.Id,model=Frames.NameOf(b,u),at=XY(u.Pos),hp=u.Hp,max_hp=u.MaxHp,
                    intent=u.Intent.Kind.ToString(),card=u.Intent.Card.ToString(),stun=u.StunTurns,
                    move_budget=Machines.Of(b,u) is Machine machine&&!machine.Cal&&machine.Committed
                        ?(int?)CloseCombat.Budget(b,u,machine):null,
                    heat=Machines.Of(b,u)?.Heat,ammo=u.Gun?.Loaded,spare=u.SpareMags,jammed=u.Gun?.Jammed,
                    partner=Machines.Of(b,u)?.Partner,flash_used=Machines.Of(b,u)?.FlashUsed,
                    locked=u.Intent.HasPlanAt?XY(u.Intent.PlanAt):null}).ToArray(),
                current_movement=snap.MoveOffers.Values.Select(o=>new{unit_id=o.Actor.Id,card_id=o.Id,
                    legal_landings=snap.Landings[o.Id].Select(XY).ToArray()}).ToArray(),
                next_cards=snap.Offers.Select(o=>new{unit_id=o.Actor.Id,card_id=o.Id,skill=MachineTip.Name(o.Kind),refill=o.Refill}).ToArray()
            };
            return snap;
        }
    }

    public sealed partial class Director
    {

        private bool liveHive;
        internal bool HiveEnabled=>liveHive;
        internal string HiveButton => liveHive ? "据点AI · 开" : "据点AI · 关";
        internal void ToggleHive()
        {
            if(!HiveAvailable)return;
            Guard(() => {
                if(!ready) Bind();
                if(!ready) { OpenPanel(); return; }
                // Honor an already requested end turn exactly once if the
                // player turns the director off without leaving the room.
                if(liveHive&&HiveCommand.InDistrict(cardJob?.Schedule?.Battle))SkipFixtureTurnRequest();
                liveHive=!liveHive;

                if(liveHive && !connected) {
                    status="据点 AI 已开启，请连接 DeepSeek。未连接时由原版接管。";
                    OpenPanel();
                }
            });
        }
        private bool IsLiveHive(Battle b)
        {
            if(!HiveAvailable || HiveStrip.Playback!=0 || !liveHive || !connected || !HiveCommand.Allows(b) || !RunActive()) return false;
            return ModReflect.GetStatic<Route>(session,"_route")?.SiteId==HiveSite.Id &&
                   ReferenceEquals(ModReflect.GetStatic<Battle>(session,"Current"),b);
        }
        private bool StartHiveJob(Battle b,BattleAction action)
        {
            if(action.Type!=ActionType.EndTurn || !IsLiveHive(b)) return false;
            var snapshot=HiveOrders.Capture(b,Claims(b));
            if(snapshot.Offers.Count==0 && snapshot.MoveOffers.Count==0) return false;
            BattleMemory.Begin(b);
            BattleMemory.Attach(b,snapshot);
            cardJob=new CardJob(MakeSchedule(b,b.Round+1,false),action) {
                Snapshot=snapshot, Request=new DeepSeekRequest(null,snapshot)
            };
            status="鲸歌正在指挥改造体";
            return true;
        }
    }
}
