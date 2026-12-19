using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;
using UnityEngine;

namespace NightRunRatDirector
{
    internal sealed class WhaleLine
    {
        internal string Taunt, Emotion, Won, Lost, Critical, Heavy;
        internal bool Prepared;
        internal const string Instruction =
            "在战术JSON内同时给出 emotion (playful/confident/surprised/annoyed/nervous/excited/smug/embarrassed)、taunt、player_win、player_loss。优先填齐战术指令。"+
            "你是鲸歌，潜入深空当铺网络、指挥敌方的赛博朋克AI少女，也是这场战斗的旁白。玩家是深空当铺的店主，称呼只能用「店主」或「你」，可以省略。"+
            "声音轻俏、聪明、偶尔嘴硬。先咬住一件已发生的小事，再用半句冷峭的判断点出代价、侥幸或反讽。可以直接点评，不强求比喻。少用语气词，不卖萌刷屏。"+
            "taunt 是本轮短评，优先采信 whale_cue，结合当下棋盘或上一轮已结算的事实。移动不代表逃跑，出手不代表命中，计划不等于结果。没有事实就留空。"+
            "先看 battle_memory.whale.recent_lines，换掉刚用过的开头、比喻和句式，不要只替换近义词。同样动作再次出现时，从声音、节奏、选择的代价或你自己的反应中换一个角度。不要每句都喊店主。"+
            "player_win 仅用于店主胜利，服输又嘴硬；player_loss 仅用于店主落败，轻声惋惜。结语独立于本轮，不能预言胜负、剧透或虚构奖品。"+
            "每句简体中文8至26字，一句一评，不带标签、坐标、ID、内部计划或格式符，不复读 recent_lines。 ";
        static string Clean(JToken value)
        {
            if (!(value is JValue v) || !(v.Value is string raw) || raw.Length>96) return null;
            var s=raw.Trim().Trim('「','」','“','”');
            if (s.Length<5 || s.Length>26 || !Regex.IsMatch(s,@"[\u3400-\u9fff]") ||
                Regex.IsMatch(s,@"(?i)sk-|https?|www\.|[\\<>\[\]{}]|\p{C}|\d+\s*[,，:：]\s*\d+|(?:行动|落点|卡牌)ID|下回合|下一轮|收到指令|拾荒|冒险者|指挥官|勇者|旅者|玩家|宿主|老板|店长|掌柜|舰长|船长|主人|典当师|闯入者|救世主|勇士|猎人|雇佣兵|系统提示|卡牌|行动点|策略|[A-Za-z]{4,}|[：:]|我(?:是|这个)(?:深空当铺的?)?店主")) return null;
            if (Regex.IsMatch(s,@"[。！？!?][^。！？!?…]")) return null;
            return s;
        }
        internal static WhaleLine Parse(JObject j)
        {
            if(j==null) return null;
            string mood=(j["emotion"] as JValue)?.Value as string;
            if (!(mood is "playful" or "confident" or "surprised" or "annoyed" or "nervous" or
                "excited" or "smug" or "embarrassed")) mood=null;
            var line = new WhaleLine { Taunt=Clean(j["taunt"]), Emotion=mood,
                Won=Clean(j["player_win"]), Lost=Clean(j["player_loss"]),
                Critical=Clean(j["critical"]), Heavy=Clean(j["heavy"]) };
            return line.Taunt==null && line.Won==null && line.Lost==null ? null : line;
        }
        internal static string Cue(Battle b,string[] actions) => WhaleVoice.Cue(b,actions);
        internal static WhaleLine Prepare(Battle b,WhaleLine model)
        {
            if(!WhaleDialogue.Enabled) return null;
            var acts=BattleMemory.Get(b)?.Actions ?? Array.Empty<string>();
            var taunt=WhaleVoice.Choose(b,model?.Taunt,WhaleVoice.Topics(b,acts));
            return new WhaleLine {
                Prepared=true, Taunt=taunt, Emotion=taunt==model?.Taunt ? model?.Emotion : null,
                Critical=WhaleVoice.Choose(b,null,new[]{"critical"}),
                Heavy=WhaleVoice.Choose(b,null,new[]{"heavy"}),
                Won=WhaleVoice.Choose(b,model?.Won,new[]{HiveSite.Is(b) ? "wonHive" : b.LedgerRoom ? "wonLedger" : "wonRat"}),
                Lost=WhaleVoice.Choose(b,model?.Lost,new[]{"lost"})
            };
        }
        internal JObject Encode() => new JObject { ["taunt"]=Taunt,["emotion"]=Emotion,["player_win"]=Won,["player_loss"]=Lost,
            ["critical"]=Critical,["heavy"]=Heavy };
    }

    internal sealed class WhaleDialogue
    {
        internal static bool Enabled=true, MemoryEnabled=true, PreviewEnabled=true;
        static readonly ConditionalWeakTable<Battle,WhaleDialogue> Chats=new ConditionalWeakTable<Battle,WhaleDialogue>();
        readonly Queue<string> recent=new Queue<string>();
        WhaleLine pending;
        int turn=-1, beforeHp;
        bool criticalSpoken;
        bool ended, live;
        internal static bool Repeated(Battle b,string text) =>
            Chats.TryGetValue(b,out var chat) && chat.recent.Any(prev=>WhaleVoice.Similar(prev,text));
        string won,lost,mood;
        internal static object Context(Battle b)
        {
            if (!Enabled || !MemoryEnabled || !Chats.TryGetValue(b,out var c)) return null;
            return new { recent_lines=c.recent.ToArray(), previous_emotion=c.mood };
        }
        internal static void Stage(Battle b,WhaleLine line)
        {
            if(line==null && !Chats.TryGetValue(b,out _)) return;
            var c=Chats.GetValue(b,_=>new WhaleDialogue());
            c.pending=line;
            if(line!=null) c.live=line.Prepared;
            c.turn=b.Round;
            c.beforeHp=b.Player.Hp;
        }
        // Recording writes only turns carrying actual commands. Don't stage a voice-only turn
        // when the last movement was rejected before execution.
        internal static void StageOrders(Battle b,CardSchedule draw,CardSchedule movement,WhaleLine line)
        {
            bool sent=draw.Picks?.Count>0 || draw.Current?.Count>0 ||
                movement?.Moves.Count>0 || movement?.Devours.Count>0;
            Stage(b,sent ? line : null);
        }
        internal static void Record(Battle b,JObject data)
        {
            if (Chats.TryGetValue(b,out var c) && c.turn==b.Round && c.pending!=null)
                data["whale_v1"]=c.pending.Encode();
        }
        internal static string Finish(Battle b,bool endTurn)
        {
            if (!Chats.TryGetValue(b,out var c) || c.ended) return null;
            string text=null;
            if(endTurn && c.pending!=null && (b.Round==c.turn+1 || b.IsOver || b.Cleared))
            {
                var l=c.pending;
                c.pending=null;
                c.won=l.Won ?? c.won;
                c.lost=l.Lost ?? c.lost;
                c.mood=l.Emotion ?? c.mood;
                text=l.Taunt;
                // The request precedes resolution. A newly critical hit supersedes a stale quip.
                if(!c.criticalSpoken && !b.IsOver && !b.BossCleared && b.Player.Hp>0 &&
                    c.beforeHp*4>b.Player.MaxHp && b.Player.Hp*4<=b.Player.MaxHp)
                {
                    text=l.Critical ?? "店主，心跳快断讯啦，逞强可真贵呀。";
                    c.criticalSpoken=true;
                }
                else if(!b.IsOver && !b.BossCleared && c.beforeHp>b.Player.Hp &&
                    (c.beforeHp-b.Player.Hp)*3>=b.Player.MaxHp)
                    text=l.Heavy ?? "嘶，店主，这一轮连本金都赔进去了。";
            }
            if(b.Outcome==Outcome.PlayerDown || b.Player.Down)
            { c.ended=true; text=c.lost; }
            else if(b.BossCleared || (HiveSite.Is(b) && b.Cleared))
            { c.ended=true; text=c.won; }
            else if(b.IsOver) { c.ended=true; text=null; }
            if(text==null || c.recent.Contains(text)) return null;
            if(c.live && Enabled) WhaleVoice.Remember(text);
            c.recent.Enqueue(text);
            if (c.recent.Count>5) c.recent.Dequeue();
            return text;
        }
    }

    [HarmonyPatch(typeof(Battle),nameof(Battle.Apply))]
    internal static class AiTurnEnd
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        internal static void Postfix(Battle __instance,BattleAction __0,bool __result)
        {
            if(!__result) return;
            bool end=__0.Type==ActionType.EndTurn;
            try {
                var local=HiveCommand.AfterAction(__instance,end);
                if(local!=null) ChallengeBridge.Active?.Speak(__instance,local);
            } catch(Exception e) { Director.Warn("改造体据点短评失败 "+e.GetType().Name); }
            if(!__instance.Boss && !HiveSite.Is(__instance)) return;
            try { if (end) AiParticipation.Get(__instance)?.Complete(__instance); }
            catch(Exception e) { Director.Warn("记录参战失败 "+e.GetType().Name); }
            try
            {
                var line=WhaleDialogue.Finish(__instance,end);
                if(line!=null && WhaleDialogue.Enabled) ChallengeBridge.Active?.Speak(__instance,line);
            }
            catch(Exception e) { Director.Warn("显示短评失败 "+e.GetType().Name); }
        }
    }

    // Info computes Hold synchronously for both a new toast and a repeated one.
    [HarmonyPatch("NightRun.Toast","Hold",MethodType.Normal)]
    internal static class WhaleToast
    {
        static bool Prepare() => !DirectorHost.UseLegacy;

        [ThreadStatic] static bool speaking;

        internal static void Show(string text,Action<string> notify)
        {
            bool previous=speaking;
            try { speaking=true; notify(text); }
            finally { speaking=previous; }
        }

        internal static void Postfix(bool __0,ref float __result)
        {
            if(speaking && !__0) __result+=2f;
        }
    }

    public sealed partial class Director
    {
        internal void Speak(Battle b,string line)
        {
            if(!initialized) return;
            // Local subtitles work even before the connection panel is opened.
            var action=ResponseLog.Active;
            bool moving=action!=null && action.Moving && ReferenceEquals(b,action.Room)
                && ReferenceEquals(openBattle,b) && HiveCommand.InDistrict(b) && HiveStrip.Playback==0;
            if(!moving){
                var target=view ?? typeof(Battle).Assembly.GetType(Practice.View);
                if(target==null || !ReferenceEquals(ModReflect.GetStatic<Battle>(target,"_b"),b)) return;
            }
            string text="鲸歌　「"+line+"」";
            WhaleToast.Show(text,Notify);
            var previous=SceneRefresh.Speech;
            try{
                SceneRefresh.Speech=moving?b:null;
                ResponseLog.StatusLine(text);
            }finally{
                SceneRefresh.Speech=previous;

            }
        }
        internal static void DrawRewardPreview(ChallengePick pick)
        {
            if(pick==null || !WhaleDialogue.PreviewEnabled || !SupportedSite(pick.SiteId)) return;
            var cfg=ModReflect.Get<RulesConfig>(pick,"_c");
            var pool=new ChallengeReward(pick.SiteId,pick.Difficulty,pick.RewardPoints(),Challenge.MaxPoints(pick.SiteId,cfg));
            ModReflect.CallStatic("NightRun.ChallengeWindow","Button",446f,12f,400f,32f,pool.Preview,false,true,
                (Action)(()=>Notify(pool.Preview+" · 胜利撤离"+(pool.Full ?
                    " · 追加高级池，1%无限制神经核心" : " · 大师满点追加高级池"))));
        }
    }
}

