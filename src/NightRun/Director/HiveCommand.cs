using System.Linq;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Room state belongs to one Battle only. It never travels with the route, saves or previews.
    internal sealed class HiveCommand
    {
        private static readonly ConditionalWeakTable<Battle,HiveCommand> Rooms =
            new ConditionalWeakTable<Battle,HiveCommand>();
        private readonly string key, name;
        private int spotted, lastLineRound, phrase;
        private bool quiet, exposed, started, warned;
        private readonly bool fromStealth;
        private bool legacy;
        internal static string ArtKey(Battle b,int index) =>
            HiveDistrict.Stops[index].Group.Key+(Rooms.TryGetValue(b,out var room)&&room.legacy?"_legacy":"");
        private HiveCommand(Battle b,HiveDistrict.Stop stop)
        {
            key=stop.Group.Key;
            name=stop.Group.Name;
            fromStealth=stop.Group.Kind==RoomKind.Sneak || stop.Group.Kind==RoomKind.Fetch;
            spotted=b.Stats.Spotted;
            quiet=!b.Units.Any(Fighting);
        }

        internal static void Register(Battle b,RoomSetup setup)
        {
            if(setup?.SiteId!=HiveSite.Id || setup.Map==null) return;
            var stop=HiveDistrict.Stops.FirstOrDefault(s=>HivePatrol.Matches(s,setup.Map));
            if(stop==null&&setup.Corridor&&HiveRoad.Match(setup.Map) is HiveRoad.Team team){
                Rooms.GetValue(b,_=>new HiveCommand(b,team.Stop));
                return;
            }
            if(stop!=null) { HivePatrol.Attach(b,stop); Rooms.GetValue(b,_=>new HiveCommand(b,stop){legacy=!HivePatrol.Same(setup.Map,stop.Group.Layouts[0].Map)}); }
        }
        internal static string SiteName(Battle b) => Rooms.TryGetValue(b,out var state)
            ? state.name : "废弃接收站";
        internal static bool InDistrict(Battle b) => b!=null && Rooms.TryGetValue(b,out _);
        internal static bool HasActors(Battle b) => InDistrict(b) &&
            b.Units.Any(u=>!u.IsAlly && u.Def==EnemyDefs.Thief);
        private static bool Fighting(Unit u) => !u.IsAlly && !u.Down && !u.Escaped &&
            !u.Surrendered && u.Hp>0 && u.Mood==Mood.Hostile && !u.Pest;

        // An already hostile encounter, suspicion and a historic sighting cannot open the gate.
        // Update after every successful action, including a turn resolved by native AI.
        private void Observe(Battle b)
        {
            bool fighting=b.Units.Any(Fighting);
            if(!fighting || b.IsOver || b.Cleared) exposed=false;
            else if(fromStealth && quiet && b.Stats.Spotted>spotted &&
                    b.Units.Any(u=>Fighting(u) && u.SawYou)) exposed=true;
            quiet=!fighting;
            spotted=b.Stats.Spotted;
        }
        internal static bool Allows(Battle b)
        {
            if(b==null || !Rooms.TryGetValue(b,out var state)) return false;
            state.Observe(b);
            if(b.IsOver || b.Cleared || b.Player.Down || state.quiet) return false;
            return (state.key=="heart" && b.Boss || state.exposed) &&
                b.Units.Any(u=>Fighting(u) && u.Def==EnemyDefs.Thief && !MachineSelfDestruct.Armed(b,u));
        }

        private string Arrival()
        {
            switch(key) {
                case "duct": return "店主，管子上那串水珠都比你的脚步响。保持住。";
                case "relay": return "嘘，店主。这里太安静，鲸歌把提示音也关啦。";
                case "shelves": return "店主，货签还在。咱们只挑值钱的那两箱。";
                case "cryo": return "冷库还通着电。店主，别把自己也冻成库存。";
                default: return "三只箱子，一张当票。店主，今天这笔账可有点长。";
            }
        }
        private static readonly string[] QuietLines={
            "店主，别急。等一拍又不收利息。",
            "你忙你的，鲸歌替你数着时间呢。",
            "店主，这趟要是顺利，回去给我换个静音风扇呗。"
        };
        internal static string AfterAction(Battle b,bool endTurn)
        {
            if(!Rooms.TryGetValue(b,out var state)) return null;
            state.Observe(b);
            if(!WhaleDialogue.Enabled || !state.fromStealth || !state.quiet ||
                b.IsOver || b.Player.Down || b.Boss || b.ObjectiveDone) return null;
            if(state.started && (!endTurn || b.Round-state.lastLineRound<4)) return null;
            string line;
            if(!state.warned && b.Units.Any(u=>!u.IsAlly && !u.Down && u.Mood==Mood.Challenging)) {
                state.warned=true;
                line="店主，有人在盘问。鲸歌先闭麦啦。";
            } else if(!state.started) line=state.Arrival();
            else if(state.phrase<QuietLines.Length) line=QuietLines[state.phrase++];
            else return null;
            state.started=true;
            state.lastLineRound=b.Round;
            return line;
        }
    }
}
