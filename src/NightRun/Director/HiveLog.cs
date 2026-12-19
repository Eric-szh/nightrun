using System;
using HarmonyLib;
using NightRun.Rules;

namespace NightRunRatDirector {
    // Use the native text buffer only. NightRun owns timestamps, trimming and flushing.
    // Never edit Unit.Kind, the layout catalog, combat history, or the recording codec.
    [HarmonyPatch("NightRun.ProbeLog","Line",MethodType.Normal)]
    internal static class HiveLog {
        const string Session="NightRun.RunSession";
        const string Enemy="[敌情] thief#", Position="[战斗] 位置：", Room="[房间] #";
        static Func<Battle> current;
        static Action<string> line;
        internal static void PrepareLine()=>line??=ModReflect.StaticMethod<Action<string>>(NightRunTypes.Probe,"Line");

        static bool Prepare(){
        if (DirectorHost.UseLegacy) return false;
            var type=typeof(Battle).Assembly.GetType("NightRun.ProbeLog");
            return type!=null&&AccessTools.Method(type,"Line",new[]{typeof(string)})!=null;
        }

        internal static Battle Current(){
            if(!Director.HiveAvailable || HiveStrip.Playback!=0 || Practice.Current!=null)return null;
            var b=(current??=ModReflect.StaticMethod<Func<Battle>>(typeof(Battle).Assembly.GetType(Session),"get_Current"))();
            return HiveCommand.InDistrict(b)?b:null;
        }
        static string Model(Battle b,Unit u){
            if(u==null||u.IsAlly||u.Kind!="thief")return null;
            if(Salvage.For(b)?.Chassis==u.Id)return "改造体·残损巡守";
            var m=Machines.Of(b,u);
            return m==null?null:Frames.Label(m.Kind);
        }

        // LogEnemies has a separate branch for downed units. At this point it has
        // already suppressed unchanged rows, and both branches have the same prefix.
        [HarmonyPriority(Priority.First)]
        static void Prefix(ref string __0){
            if(!Director.HiveAvailable||string.IsNullOrEmpty(__0)||__0[0]!='[')return;
            bool room=__0.StartsWith(Room,StringComparison.Ordinal);
            bool enemy=__0.StartsWith(Enemy,StringComparison.Ordinal);
            if(!room&&!enemy&&(!__0.StartsWith(Position,StringComparison.Ordinal)||
                __0.IndexOf("，小偷",StringComparison.Ordinal)<0))return;
            try{
                var batch=enemy?EnemyLogBatch.Active:default;
                var b=batch.Battle??Current();
                if(b==null)return;
                if(room){
                    // The room header is written before BattleView.Open.
                    var node=ModReflect.GetStatic<RouteNode>(NightRunTypes.Session,"_node");
                    var stop=HiveDistrict.Find(node);
                    if(stop!=null&&stop.Group.Name==HiveCommand.SiteName(b)&&
                       __0.StartsWith(Room+node.Id+" "+stop.Label+" 种子 ",StringComparison.Ordinal))
                        __0=__0.Replace(" 布局 ? 难度 "," 布局 "+stop.Group.Slug+" 难度 ");
                    return;
                }
                if(batch.Battle==null&&!ReferenceEquals(b,ModReflect.GetStatic<Battle>(typeof(Battle).Assembly.GetType(Practice.View),"_b")))return;
                if(enemy){
                    int end=__0.IndexOf(" (",Enemy.Length,StringComparison.Ordinal);
                    if(end<=Enemy.Length||!int.TryParse(__0.AsSpan(Enemy.Length,end-Enemy.Length),out int id))return;
                    var name=Model(b,b.Find(id));
                    if(name!=null){
                        __0="[敌情] "+name+__0.Substring(Enemy.Length-1);
                    }
                }else{
                    // The first positional snapshot precedes the installation of the portrait aliases.
                    var text=__0;
                    foreach(var u in b.Units){
                        var name=Model(b,u);
                        if(name!=null)text=text.Replace("，小偷"+u.Id+" (","，"+name+u.Id+" (");
                    }
                    __0=text;
                }
            }catch(Exception){ /* A changed native format must leave the original line intact. */ }
        }

        // Events already routed through BattleView.LogLine are not submitted here.
        // A clone can have the same site, IDs and round as the actual session.
        internal static void Write(Battle b,string text){
            try{
                if(b==null||!ReferenceEquals(b,Current()))return;
                // A live Do scope already carries the view's injected battle.
                // All other callers still verify the currently displayed room.
                if(!ReferenceEquals(ResponseLog.Active?.Room,b) &&
                   !ReferenceEquals(b,ModReflect.GetStatic<Battle>(typeof(Battle).Assembly.GetType(Practice.View),"_b")))return;
                PrepareLine();
                line(text.Replace('\r',' ').Replace('\n',' ').Replace('\t',' '));
            }catch(Exception){ /* Logging cannot change the result of a committed action. */ }
        }

        internal static void Salvaged(Battle b,GameItem item){
            try{
                if(item!=null&&item.unitCount>0)
                    Write(b,"[缴获] 拿走 "+item.identifier+"（"+(item.name??item.identifier)+"）×"+item.unitCount);
            }catch(Exception){ /* The source slot can have closed during settlement. */ }
        }
    }
}
