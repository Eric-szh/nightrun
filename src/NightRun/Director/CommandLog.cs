using System;
using System.Text;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;
using NightRun.Rules;

namespace NightRunRatDirector
{
    internal static class CommandLog
    {
        static bool warned;
        // Never serialize model text, request bodies, headers or arbitrary IDs.
        internal static string Counts(JObject reply, ModelCardOrders orders)
        {
            string N(string field) => reply[field] == null ? "0" :
                reply[field] is JArray list ? list.Count.ToString() : "格式错误";
            return $"返回 牌={N("card_ids")} 备牌={N("backup_card_ids")} 行动={N("action_ids")} 备行动={N("backup_action_ids")} 移动={N("moves")} 吞食={N("devours")} | " +
                $"调度 牌={orders?.Cards.Count??0} 行动={orders?.Actions.Count??0} 移动={orders?.Landings.Count??0} 吞食={orders?.Devours.Count??0}";
        }

        internal static void Append(string line,Func<string,string> read,Action<string,string> write)
        {
            const string current="Commands.log";
            var text=read(current)??string.Empty;
            if(Encoding.UTF8.GetByteCount(text)>=1024*1024)
            {
                write("Commands.previous.log",text);
                text=string.Empty;
            }
            write(current,text+line+Environment.NewLine);
        }

        static string ReadLog(string file)=>ModHelper.ReadModDataFileText(AiParticipation.ModId,file);
        static void WriteLog(string file,string text)=>ModHelper.WriteModDataFileText(AiParticipation.ModId,file,text);
        internal static void Record(Battle battle,int round,CardSchedule draw,CardSchedule moves,
            ModelCardOrders orders,string summary,bool advanced)
        {
            try
            {
                string outcome = !advanced ? "回合未推进" : orders==null ? "原版接管" :
                    AiParticipation.Applied(battle,draw,moves) ? "有指令生效" : "未检测到指令生效";
                string site=HiveSite.Is(battle) ? HiveSite.Name+"·"+HiveCommand.SiteName(battle) : battle.LedgerRoom ? "账房" : "鼠患";
                Append($"{DateTimeOffset.Now:O} v{typeof(CommandLog).Assembly.GetName().Version} {site} 战斗={RuntimeHelpers.GetHashCode(battle):X8} 回合={round} | {summary} | {outcome}",ReadLog,WriteLog);
            }
            catch(Exception e)
            {
                if(!warned) Director.Warn("指挥诊断日志不可用 "+e.GetType().Name);
                warned=true;
            }
        }
    }
}

