using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using NightRun.Rules;

namespace NightRunRatDirector {
    // The window owns its normal pick and navigation. Only the site-specific fields
    // live here, until the same Confirm / Close as every other site.
    internal sealed class HiveChallenge {
        internal const string Window="NightRun.ChallengeWindow";
        const string Percent="hive_percent",Early="hive_early",
            Alarm="hive_alarm",Plates="hive_hardened",Ai="hive_ai",ValueRate="hive_value",CountRate="hive_count",Reset="hive_rewards_reset";
        internal static HiveChallenge Current { get; private set; }
        internal readonly ChallengePick Pick;
        readonly HiveOptions[] profiles={HiveOptions.At(0),HiveOptions.At(1),HiveOptions.At(2)};
        bool ai=ChallengeBridge.Active.HiveEnabled;
        readonly object card;
        readonly HiveRates.Draft rewards=new HiveRates.Draft();
        internal bool Settings;
        internal readonly RulesConfig Config;
        internal HiveRates Rates=>rewards.Pick(D,Opt);
        internal HiveScore Score=>new HiveScore(Pick.Points(),Pick.Cap,Pick.Locked?new HiveRates(0,100,100):Rates);
        internal string Awards=>new[]{"豆包","Gemini","DeepSeek"}[D]+" 芯片 ×1"+(D==2?" · 在线生效另得 GPT ×1":"");
        internal void Page(bool settings){
            Settings=settings;
            ModReflect.SetStatic(Window,"_page",0);
            ModReflect.CallStatic(Window,"Redraw");
        }
        internal void Header(object win){
            void Button(float x,float w,string text,Action click)=>ModReflect.CallStatic(Window,"Button",x,12f,w,32f,text,false,true,click);
            Button(976f,186f,Settings?"返回挑战":"据点设置",()=>{
                if(Current==this&&ReferenceEquals(win,ModReflect.GetStatic<object>(Window,"_win")))Page(!Settings);
            });
            if(Settings)Button(584f,98f,"AI 设置",()=>{
                if(Current==this&&ReferenceEquals(win,ModReflect.GetStatic<object>(Window,"_win")))ChallengeBridge.Active?.OpenAiSettings();
            });
            if(Settings)Button(694f,270f,"重置独有挑战与共用倍率",()=>{
                if(Current==this&&ReferenceEquals(win,ModReflect.GetStatic<object>(Window,"_win")))HiveToggle.Handle("hive_rewards_reset",0);
            });
            string label=HiveBoard.Unsaved?"上次设置未保存":Settings?"倍率三档共用 · 据点独有挑战分档保存":"完成中枢目标并撤离 · "+Awards;
            var text=(TextMeshProUGUI)ModReflect.CallStatic("NightRun.Ui","Text",win,
                210f,12f,Settings?362f:740f,32f,15f,TextAlignmentOptions.Center,Color.white,label);
            text.enableWordWrapping=false;text.raycastTarget=false;
        }
        int D=>(int)Pick.Difficulty;
        HiveOptions Opt=>profiles[D];
        internal static string Name(RunDifficulty d)=>d==RunDifficulty.Master?"大师":d==RunDifficulty.Expert?"专家":"普通";

        HiveChallenge(object c,ChallengePick initial,RulesConfig cfg){
            card=c;
            Config=cfg;
            Pick=new ChallengePick(HiveSite.Id,HivePatrol.Keys(),HiveProgress.Limit(cfg),
                HiveProgress.Stage==0,initial.Insured,HiveProgress.Stage>=2,cfg);
        }
        internal static void Begin(object c,ref ChallengePick pick,RulesConfig cfg){
            if(!HiveBoard.Enabled || !HiveBoard.Is(c) || pick?.SiteId!=HiveSite.Id)return;
            if(Current!=null && ReferenceEquals(Current.Pick,pick))return;
            HiveOptions.Load();
            Current=new HiveChallenge(c,pick,cfg);
            pick=Current.Pick;
        }
        internal static void Discard()=>Current=null;
        internal static void Confirm(){
            var draft=Current;
            if(draft==null || !HiveBoard.Is(draft.card) || !HiveBoard.Enabled)return;
            HiveOptions.Commit(draft.profiles,draft.Pick.Difficulty);
            HiveProgress.Selected=Challenge.Encode(draft.Pick.Entries());
            draft.rewards.Commit();
            HiveBoard.Unsaved=!HiveOptions.Save();
            var director=ChallengeBridge.Active;
            if(draft.ai!=director.HiveEnabled)director.ToggleHive();
        }
        static Challenge.Def Row(string key,int max=1)=>new Challenge.Def{Key=key,MaxLevel=max};
        internal Challenge.Def[] Rows(Challenge.Def[] native){
            if(Settings)return new[]{Row(Ai),Row(ValueRate,55),Row(CountRate,55)};
            return native.Concat(new[]{Row(Early),Row(Plates),Row(Percent,HiveOptions.MaxLevels),Row(Alarm)}).ToArray();
        }
        internal bool Enabled(string key){
            if(key==Early||key==Plates||key==Percent||key==Alarm)return !Pick.Locked;
            return !HiveProgress.Fixed(key);
        }
        internal int Level(string key){
            switch(key){
                case Percent:return Opt.PercentLevels;
                case Early:return Opt.Early?1:0;
                case Alarm:return Opt.Alarm?1:0;
                case Plates:return (Rates.Mask&HiveRates.Armor)!=0?1:0;
                case Ai:return ai?1:0;
                case ValueRate:return (Rates.V-25)/5;
                case CountRate:return (Rates.C-25)/5;
                default:return -1;
            }
        }
        internal bool Edit(string key,int by){
            if(!Enabled(key))return true;
            int d=D,lv=Level(key);
            var p=profiles[d];
            var start=HiveOptions.Default();
            int Next(int max)=>by==0?(lv==0?1:0):Math.Max(0,Math.Min(max,lv+by));
            switch(key){
                case Percent:p.Percent=HiveOptions.PercentStep*Next(HiveOptions.MaxLevels);break;
                case Early:p.Early=!p.Early;break;
                case Alarm:p.Alarm=!p.Alarm;break;
                case Plates:rewards.Plates(d);break;
                case Ai:ai=!ai;break;
                case ValueRate:case CountRate:rewards.Adjust(key==ValueRate,by);break;
                case Reset:p=start;rewards.Reset(d);break;
                default:return false;
            }
            profiles[d]=p;
            return true;
        }
        internal string Title(string key){
            switch(key){
                case Percent:return "校准者替换百分比";
                case Early:return "提前部署破障者";
                case Alarm:return "固定报警器";
                case Plates:return "加装护甲板";
                case Ai:return "据点 AI 指挥";
                case ValueRate:return "掉落倍率";
                case CountRate:return "每箱件数倍率";
                default:return null;
            }
        }
        internal string Description(string key){
            switch(key){
                case Percent:return "破障者优先，七站剩余岗位按 25% / 50% / 75% / 100% 替换，每档加 1 点";
                case Early:return "前六站每房至多一台，月台和转盘概率为 50%，其余为 20%";
                case Alarm:return "前六站各启用一台固定报警器，中枢不变";
                case Plates:return MachinePlates.Description(Pick.Difficulty);
                case Ai:return "仅影响据点，确认开启并连接后会产生 API 用量";
                case ValueRate:return "共用 25%～300%，每步 5%，点击恢复 100%";
                case CountRate:return "卡片张数、指挥模块和独立奖励不增加";
                case Challenge.Crowded:return "本地点采用固定岗位，不追加随机驻守人员";
                case Challenge.Armor:return "请使用据点独有挑战「加装护甲板」，同一机体只装一块";
                default:return null;
            }
        }
        internal string Value(string key){
            switch(key){
                case Percent:return Opt.Percent+"%";
                case ValueRate:return Rates.V+"%";
                case CountRate:return Rates.C+"%";
                case Ai:return ai?"开":"关";
                default:return null;
            }
        }
        internal string RowPoints(string key){
            int n;
            switch(key){
                case Percent:n=Math.Max(1,Level(key));break;
                case Early:n=HiveOptions.EarlyPoints;break;
                case Alarm:n=HiveOptions.AlarmPoints;break;
                case Plates:n=HiveRates.ArmorPoints;break;
                case ValueRate:case CountRate:return "";
                case Ai:return Value(key);
                default:return null;
            }
            return Loc.TN("nightrun.challenge.points",n,n);
        }
    }

    // Do not write the site's private choices to NightRun's challenge save.
    [HarmonyPatch("NightRun.TargetBoard","WriteChallenge")]
    internal static class HiveWrite {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(object __0)=>!HiveBoard.Is(__0);
    }

    [HarmonyPatch(HiveChallenge.Window,"Draw")]
    internal static class HiveWindow {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(object ____card,ref ChallengePick ____pick,RulesConfig ____cfg,bool ____intro){
            if(!____intro)HiveChallenge.Begin(____card,ref ____pick,____cfg);
        }
        static void Postfix(object ____win,bool ____intro,string ____diffIntro){
            if(____win!=null&&!____intro&&____diffIntro==null)HiveChallenge.Current?.Header(____win);
        }
        internal static Challenge.Def[] Rows(Challenge.Def[] normal)=>HiveChallenge.Current?.Rows(normal)??normal;
        // Scope scoring to the active render, leaving ChallengePick and other maps intact.
        static bool Active(ChallengePick pick)=>ReferenceEquals(HiveChallenge.Current?.Pick,pick);
        static int Total(ChallengePick pick)=>Active(pick)?HiveChallenge.Current.Score.Total:pick.Points();
        static bool Over(ChallengePick pick)=>Active(pick)?!pick.Locked&&Total(pick)>pick.Cap:pick.Over();
        static int Paid(ChallengePick pick)=>Active(pick)?HiveChallenge.Current.Score.Paid:pick.RewardPoints();
        static string Text(string key,object[] args){
            var d=HiveChallenge.Current;
            if(d!=null&&key=="nightrun.challenge.over_warn")
                return "补给按专家满分 "+d.Pick.Cap+" 点计算，超出的 "+(d.Score.Total-d.Pick.Cap)+" 点只提高难度";
            if(d!=null&&key=="nightrun.challenge.reward_value"){
                var s=d.Score;
                if(d.Rates.C!=100)return s.Preview(d.Rates.C,d.Config);
            }
            if(d!=null&&(key=="nightrun.challenge.reward_note"||key=="nightrun.challenge.reward_note_odd"))
                return "追加物资仅从本箱物资池抽取 · 卡片、模块和芯片不加抽";
            return Loc.T(key,args);
        }
        internal static IEnumerable<CodeInstruction> Adapt(IEnumerable<CodeInstruction> instructions){
            var all=AccessTools.Field(typeof(Challenge),nameof(Challenge.All));
            var total=AccessTools.Method(typeof(ChallengePick),"Points");
            var over=AccessTools.Method(typeof(ChallengePick),"Over");
            var paid=AccessTools.Method(typeof(ChallengePick),"RewardPoints");
            var loc=AccessTools.Method(typeof(Loc),nameof(Loc.T));
            foreach(var op in instructions){
                string helper=op.Calls(total)?nameof(Total):op.Calls(over)?nameof(Over):
                    op.Calls(paid)?nameof(Paid):op.Calls(loc)?nameof(Text):null;
                if(helper!=null)yield return CodeInstruction.Call(typeof(HiveWindow),helper).MoveLabelsFrom(op);
                else {
                    yield return op;
                    if(op.LoadsField(all))yield return CodeInstruction.Call(typeof(HiveWindow),nameof(Rows));
                }
            }
        }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>Adapt(instructions);
    }
    [HarmonyPatch(HiveChallenge.Window,"CapHelp")]
    internal static class HiveCapHelp {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __1,RulesConfig __2,ref string __result){
            if(__1!=HiveSite.Id)return true;
            __result="据点补给上限为专家档全部可用挑战的满分（"+HiveProgress.Maximum(__2??HiveProgress.Config)+
                " 点）。超出部分只提高难度，通关后上限不再增加。";
            return false;
        }
    }
    [HarmonyPatch(HiveChallenge.Window,"DrawReward")]
    internal static class HiveRewardPreview {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)=>HiveWindow.Adapt(instructions);
    }
    [HarmonyPatch(HiveChallenge.Window,"DrawRow")]
    internal static class HiveRow {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Usable(ChallengePick pick,Challenge.Def row){
            var d=HiveChallenge.Current;
            if(d==null||!ReferenceEquals(d.Pick,pick))return pick.Usable(row);
            return d.Enabled(row.Key)&&(d.Level(row.Key)>=0||pick.Usable(row));
        }
        static int Level(ChallengePick pick,string key){
            int lv=HiveChallenge.Current?.Level(key)??-1;
            return lv<0?pick.LevelNow(key):lv;
        }
        static bool Down(ChallengePick pick,string key){
            int lv=HiveChallenge.Current?.Level(key)??-1;
            return lv<0?pick.CanStepDown(key):lv>0;
        }
        static string Text(string token,object[] args,Challenge.Def row){
            var draft=HiveChallenge.Current;
            if(draft!=null && draft.Level(row.Key)>=0){
                if(token=="nightrun.challenge.level")return draft.Value(row.Key);
                if(token=="nightrun.challenge."+row.Key+"_name")return draft.Title(row.Key);
            }
            return Loc.T(token,args);
        }
        static string Points(string token,long n,object[] args,Challenge.Def row){
            return HiveChallenge.Current?.RowPoints(row.Key)??Loc.TN(token,n,args);
        }
        // Adapt this one renderer's inputs. Never replace Challenge.All, global
        // localization or the progression rules, even temporarily.
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions){
            var t=AccessTools.Method(typeof(Loc),nameof(Loc.T));
            var tn=AccessTools.Method(typeof(Loc),nameof(Loc.TN));
            var get=AccessTools.Method(typeof(ChallengePick),nameof(ChallengePick.LevelNow));
            var down=AccessTools.Method(typeof(ChallengePick),nameof(ChallengePick.CanStepDown));
            var usable=AccessTools.Method(typeof(ChallengePick),nameof(ChallengePick.Usable));
            foreach(var op in instructions){
                if(op.Calls(t)||op.Calls(tn)){
                    yield return CodeInstruction.LoadArgument(0).MoveLabelsFrom(op);
                    if(op.Calls(t))yield return CodeInstruction.Call(typeof(HiveRow),nameof(Text));
                    else yield return CodeInstruction.Call(typeof(HiveRow),nameof(Points));
                }else if(op.Calls(get))yield return CodeInstruction.Call(typeof(HiveRow),nameof(Level)).MoveLabelsFrom(op);
                else if(op.Calls(usable))yield return CodeInstruction.Call(typeof(HiveRow),nameof(Usable)).MoveLabelsFrom(op);
                else if(op.Calls(down))yield return CodeInstruction.Call(typeof(HiveRow),nameof(Down)).MoveLabelsFrom(op);
                else yield return op;
            }
        }
    }

    [HarmonyPatch(HiveChallenge.Window,"Desc")]
    internal static class HiveDescription {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __0,ref string __result){
            var desc=HiveChallenge.Current?.Description(__0);
            if(desc==null)return true;
            __result=desc;return false;
        }
    }
    [HarmonyPatch(HiveChallenge.Window,"Toggle")]
    internal static class HiveToggle {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __0)=>!Handle(__0,0);
        internal static bool Handle(string key,int by){
            // Normal difficulty controls, including the first-use intro, stay native.
            if(HiveChallenge.Current?.Edit(key,by)!=true)return false;
            ModReflect.CallStatic(HiveChallenge.Window,"Redraw");
            return true;
        }
    }
    [HarmonyPatch(HiveChallenge.Window,"Step")]
    internal static class HiveStep {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static bool Prefix(string __0,int __1)=>!HiveToggle.Handle(__0,__1);
    }
    [HarmonyPatch(HiveChallenge.Window,"BoardValue")]
    internal static class HiveBoardValue {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(ref int __1,string __3){
            if(__3!=HiveSite.Id)return;
            HiveOptions.Load();
            if(HiveProgress.Stage>0)__1+=HiveRates.At((int)HivePatrol.level).Points;
        }
        static void Postfix(int __1,int __2,string __3,RulesConfig __4,ref string __result){
            if(__3!=HiveSite.Id||HiveProgress.Stage==0)return;
            var rates=HiveRates.At((int)HivePatrol.level);
            var score=new HiveScore(__1-rates.Points,__2,rates);
            if(__1>0&&rates.C!=100&&HivePatrol.level==RunDifficulty.Normal&&__1<=__2)
                __result=__1+" 点 · "+score.Preview(rates.C,__4);
            if(HiveBoard.Unsaved)__result+=" · 未保存";
        }
    }
}
