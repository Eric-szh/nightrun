using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NightRun.Rules;

namespace NightRunRatDirector
{
    // Only used before recording. Replays read the chosen text, never the session history.
    internal static class WhaleVoice
    {
        static readonly Dictionary<string,string[]> Pools = new Dictionary<string,string[]> {
            ["critical"] = new[] {
                "店主，心跳快断讯啦，逞强可真贵呀。","红线刚亮，我竟然先屏住了呼吸。",
                "只剩这么点血，别怪我把笑声关了。","店主，命悬一线，手可别抖。"},
            ["heavy"] = new[] {
                "嘶，店主，这一轮连本金都赔进去了。","这一下，血条空出好大一截。",
                "痛不痛我不知道，数字倒是吓了我一跳。","刚才那笔代价，连我都嫌贵。"},
            ["low"] = new[] {
                "店主，生命线细得像根断电的灯丝。","血条这么薄，还敢跟我对视？",
                "心跳漏了一拍，我差点跟着数错。","都快见底了，你倒还挺沉得住气。",
                "警报响成这样，谁还听得清算盘？","只剩这一线，连我都不敢眨眼。"},
            ["pry"] = new[] {
                "撬得动门，撬得动命运吗，店主？","门锁吱了一声，整间屋子都在听。",
                "这动静，可比敲门诚实多了。","店主，你跟锁芯倒是聊得来。",
                "你忙着撬门，我忙着记下这声响。","好大的手笔，连门缝都要估价。"},
            ["reload"] = new[] {
                "咔哒，店主又给希望续了费。","换弹这一拍，静得让人心慌。",
                "弹匣归位，你的耐心也装满了吗？","这声脆响，听着比承诺可靠。",
                "店主手挺稳，倒显得我心急了。","新弹入膛，旧麻烦还在呢。"},
            ["guard"] = new[] {
                "嗯，肯守的店主，才懂活着的本钱。","守得这么严，连句挖苦都塞不进。",
                "肯等的人，往往最难对付。","架势摆好了，谁先沉不住气呢？",
                "这一守，我的胜算得重新算啦。","店主，原来你也舍得慢半拍。"},
            ["move"] = new[] {
                "店主挪了步，风险也跟着搬家啦。","你这一走，我的旧标记就过期了。",
                "落脚倒轻，回声可没那么乖。","坐标换了，胆量我还没看透。",
                "脚步这么干脆，我差点以为你有把握。","好啦，那格地板暂时自由了。"},
            ["ranged"] = new[] {
                "枪声一响，我的频道倒清净了。","店主这一声，把沉默卖了个好价。",
                "响得真脆，结果可得另算。","回音这么长，连我都嫌它话多。"},
            ["melee"] = new[] {
                "贴这么近，你看清我的坏笑了吗？","这一挥，连客气话都省了。",
                "店主亲自动手，倒让我有点意外。","近到这个份上，犹豫可就贵了。"},
            ["throw"] = new[] {
                "脱手那一刻，再想反悔可就晚啦。","店主抛得干脆，我都替你捏把汗。",
                "划出这么一道弧线，倒挺漂亮。","这一掷，连我的视线都跟过去了。"},
            ["ledger"] = new[] {
                "店主，账房的利息是按心跳算的哦。","账房里最贵的，是算错的那一笔。",
                "店主，这里的账可不认人情。","听，连算盘都在等你先开口。",
                "账本摊着呢，谁敢先签名？","这间屋里，沉默也算一笔开销。"},
            ["hive"] = new[] {
                "店主，回收名单上有你的名字。","这班工人，连打烊铃都听不见。",
                "接收站还亮着灯，欠的电费算谁的？","两只箱子，三位收货员，真周到。",
                "它们没痛觉，店主可还有。","嘘，隔墙那头还响着考勤铃。",
                "这里连废品都在给人估价呢。"},
            ["wonHive"] = new[] {"接收站停机了，店主，记得验货。","好啦，今天这批货归你。"},
            ["rats"] = new[] {
                "嘘，店主，鼠群也在盘点存货呢。","储藏区里，你可不是唯一的估价师。",
                "店主，这里的牙印比价签还多。","别嫌吵，鼠群可听得懂心跳。",
                "货架底下，耐心长出了胡须。","我把频道调低了，还是一片吱吱声。"},
            ["wonLedger"] = new[] {
                "哼，店主赢了，这笔坏账归我。","好吧，账房这一页，算你漂亮。",
                "你赢了，别把我算进战利品里。","店主会算，我这回认栽。"},
            ["wonRat"] = new[] {
                "店主赢啦，别翻我的报错日志嘛。","好嘛，鼠群没拦住你，我也没。",
                "这一局归你，我可没说要鼓掌。","赢得漂亮，刚才那句不许录音。"},
            ["lost"] = new[] {
                "店主，信号断了，赎单还在闪呢。","我赢了，怎么频道里这么安静。",
                "这次没能回来啊，店主。","收摊啦，我替你把灯留一会儿。"}
        };
        static readonly Dictionary<string,string> Cues = new Dictionary<string,string> {
            ["low"]="店主生命仅剩四分之一以内", ["pry"]="店主撬过门，只确认动作",
            ["reload"]="店主刚换弹", ["guard"]="店主选择了防守", ["move"]="店主刚移动过",
            ["melee"]="店主近身出手，未确认结果", ["ranged"]="店主开过火，未确认结果",
            ["throw"]="店主有投掷动作，未确认结果", ["ledger"]="店主身处卡特尔账房", ["hive"]="店主身处"+HiveSite.Name, ["rats"]="店主身处鼠患储藏区"
        };
        internal static IEnumerable<string> Topics(Battle b,string[] actions)
        {
            if (b.Player.Hp*4<=b.Player.MaxHp) yield return "low";
            foreach(var a in new[]{"pry","reload","guard","melee","ranged","throw","move"})
                if(actions.Contains(a)) yield return a;
            yield return HiveSite.Is(b) ? "hive" : b.LedgerRoom ? "ledger" : "rats";
        }
        internal static string Cue(Battle b,string[] actions) => Cues[Topics(b,actions).First()];

        static readonly Regex Filler=new Regex(@"店主|哎呀|[^\u3400-\u9fff]|[哦啊哟呢呀啦嘛喽哼嘻哈哎嗯]");
        // A shared action alone (e.g. 换弹) is not a repeated joke.
        static readonly string[] Motifs={"利息|计息|收息|利率","续费|续了费|续期","霓虹","赎价|赎单|赎金","断讯|断线|掉线","本金|本钱","缓存","搬家|搬了家"};
        internal static bool Similar(string left,string right)
        {
            string a=Filler.Replace(left,""), b=Filler.Replace(right,"");
            if(a==b) return true;
            if(a.Length>b.Length) (a,b)=(b,a);
            if(a.Length>=4 && b.Contains(a)) return true;
            foreach(var motif in Motifs)
                if(Regex.IsMatch(a,motif) && Regex.IsMatch(b,motif)) return true;
            if(a.Length<3) return false;
            int matches=0;
            for(int i=0;i<a.Length-1;i++)
                if(b.Contains(a.Substring(i,2))) matches++;
            return matches>=3 && matches*2>=a.Length-1;
        }

        // Keep a short local list across fights, never sent to the model or written to a save.
        static readonly Queue<string> session=new Queue<string>();
        internal static void Remember(string text)
        {
            session.Enqueue(text);
            if(session.Count>8) session.Dequeue();
        }
        internal static string Choose(Battle battle,string proposed,IEnumerable<string> topics)
        {
            bool Fresh(string s) => s!=null && !WhaleDialogue.Repeated(battle,s);
            bool NewHere(string s) => !session.Any(old=>Similar(old,s));
            if(Fresh(proposed) && NewHere(proposed)) return proposed;
            string spare=null;
            int oldest=int.MaxValue;
            foreach(string key in topics)
            foreach(string candidate in Pools[key])
            {
                if(!Fresh(candidate)) continue;
                int last=-1, i=0;
                foreach(var prev in session) {
                    if(Similar(prev,candidate)) last=i;
                    i++;
                }
                if(last<0) return candidate;
                if(last<oldest) { spare=candidate; oldest=last; }
            }
            // Prefer a line from an earlier fight over repeating one in this battle.
            return spare;
        }
    }
}
