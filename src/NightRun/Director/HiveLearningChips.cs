using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using NightRun.Rules;
using Palette = RenderHandler.ColorPalette;

namespace NightRunRatDirector {
    internal static class HiveLearningChips {
        internal const string Uses="NRD_LEARN3_USES", Last="NRD_LEARN3_WORK", Serial="NRD_LEARN3_SERIAL";
        internal sealed class Model {
            internal string Id,Name;
            internal string[] Stories;
            internal int Price,Speed,Quality,Limit,QMax,Efficiency,Max;
            internal int PerformanceAt(int n)=>Math.Min(n*Speed,Limit);
            internal int QualityAt(int n)=>Math.Min(n*Quality,QMax);
        }
        // The sprite and the story advance together, including on a restored item.
        internal static int StageIndex(int uses,int max)=>uses>=max ? 2 : uses>=(max+1)/2 ? 1 : 0;
        internal static readonly Dictionary<string,Model> All=Build();
        static Dictionary<string,Model> Build(){
            var data=HiveLoot.Data;
            var dict=new Dictionary<string,Model>();
            int i=0;
            foreach(var id in data["learningChips"]["ids"].Values<string>()){
                var def=data["catalog"][id];var a=def["learning"];
                var stories=def["stageStories"].Values<string>().ToArray();
                if(stories.Length!=3||stories.Any(string.IsNullOrWhiteSpace))
                    throw new InvalidOperationException("芯片三阶段介绍不完整 "+id);
                string color=new[]{"#55C574","#54ACF1","#C187FF","#FF983A"}[i++];
                dict.Add(id,new Model{
                    Id=id,Name="<color="+color+">"+(string)def["name"]+"</color>",Price=(int)def["baseValue"],
                    Stories=stories,
                    Speed=(int)a["performancePerUse"],Quality=(int)a["qualityPerUse"],Limit=(int)a["performanceCap"],QMax=(int)a["qualityCap"],
                    Efficiency=(int)a["fixedEfficiency"],Max=(int)a["usesToMax"]});
            }
            return dict;
        }
        internal static bool Is(GameItem item)=>item?.identifier!=null&&item.identifier.StartsWith(HiveSite.Id+".chip.",StringComparison.Ordinal)&&All.ContainsKey(item.identifier);
        internal static void Register(ModItemDirectory dir){
            foreach(var model in All.Values)dir.Add(model.Id,()=>Make(model));
        }
        static GameItem Make(Model model){
            var it=ItemDirectory.CreateEmptyItem(model.Id);
            it.SetSpriteAndShape("Items/items_module","module_black_5");
            it.name=model.Name;
            it.SetValue(model.Price);
            ModuleHelper.InitModuleItem(it,"MODULE_TYPE_UNIVERSAL",0,model.Efficiency,0,true,"",1);
            it.ModifyTag(Serial,t=>t.SetString(Guid.NewGuid().ToString("N")),false);
            it.ModifyTag(Uses,t=>t.SetInt(0),false);
            return it;
        }
        internal static int Progress(GameItem item)=>Math.Min(All[item.identifier].Max,Math.Max(0,item.GetTagReadonly(Uses)?.GetInt()??0));
        internal static bool Learn(GameItem it,string work){
            if(!Is(it)||string.IsNullOrEmpty(work)||it.GetTagReadonly(Last)?.GetString()==work)return false;
            var model=All[it.identifier];int n=Progress(it);
            if(n>=model.Max)return false;
            n++;
            it.ModifyTag("BONUS_PERCENTAGE_PERFORMANCE_INT",t=>t.SetInt(model.PerformanceAt(n)),false);
            it.ModifyTag("BONUS_PERCENTAGE_QUALITY_INT",t=>t.SetInt(model.QualityAt(n)),false);
            it.ModifyTag("BONUS_PERCENTAGE_EFFICIENCY_INT",t=>t.SetInt(model.Efficiency),false);
            it.ModifyTag(Uses,t=>t.SetInt(n),false);
            it.ModifyTag(Last,t=>t.SetString(work),false);
            HiveChipArt.AfterLearn(it,n,model.Max);
            return true;
        }
    }
    // This callback fires after production. Apply the learned base values before
    // the game recomputes module modifiers, so only the next work cycle benefits.
    [HarmonyPatch(typeof(MachineHelper),"OnMachineActioned")]
    internal static class HiveChipLearning {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static void Prefix(GameItem __0,GameInventory __1){
            if(__0==null||__1?.childItems==null)return;
            string work=null;
            foreach(var chip in __1.childItems){
                if(!HiveLearningChips.Is(chip))continue;
                if(work==null)work=Guid.NewGuid().ToString("N");
                HiveLearningChips.Learn(chip,work);
            }
        }
    }
    // The game already prints the current performance, efficiency and quality.
    // Use native text slices so markup doesn't inflate the measured tooltip width.
    [HarmonyPatch(typeof(ModuleHelper),nameof(ModuleHelper.CreateModuleTooltip))]
    internal static class HiveChipTip {
        static bool Prepare() => !DirectorHost.UseLegacy;

        const Palette StoryGray=(Palette)0xA6A4AE;
        static string Plus(int value)=>"+"+value+"%";
        static void Row(RichTextBuilder tip,string label,string performance,string quality){
            tip.Add(label+"　性能 ",Palette.LightBlue)
               .Add(performance,Palette.LightCyan)
               .Add("　品质 ",Palette.LightBlue)
               .AddLine(quality,color:Palette.LightCyan);
        }
        static void Postfix(RichTextBuilder __0,GameItem __1){
            if(!HiveLearningChips.Is(__1))return;
            // DecodeNodesInternal restores a snapshot of the old tooltip separately
            // from NRD_LEARN3_USES. GetTooltipBasic appends it after this callback.
            // Retire only our old generated block, leaving other descriptions intact.
            string old=__1.shortDescription;
            if(old!=null && old.StartsWith("自学习 ",StringComparison.Ordinal) &&
                old.Contains("　效率 ") && old.Contains("性能 +") && old.Contains("品质 +"))
                __1.shortDescription=string.Empty;
            var model=HiveLearningChips.All[__1.identifier];
            int n=HiveLearningChips.Progress(__1);
            bool done=n>=model.Max;
            __0.Add("自学习算法",Palette.LightBlue,bold:true)
               .AddLine("（"+n+"/"+model.Max+(done?"，已完成":"")+"）",color:Palette.LightBlue);
            if(!done){
                Row(__0,"每次作业",model.PerformanceAt(n)>=model.Limit?"已满":Plus(model.Speed),
                    model.QualityAt(n)>=model.QMax?"已满":Plus(model.Quality));
                Row(__0,"加成上限",Plus(model.Limit),Plus(model.QMax));
            }
            __0.AddLine(model.Stories[HiveLearningChips.StageIndex(n,model.Max)],color:StoryGray,italic:true);
        }
    }
    [HarmonyPatch]
    internal static class HiveChipEffects {
        static bool Prepare() => !DirectorHost.UseLegacy;

        static IEnumerable<System.Reflection.MethodBase> TargetMethods(){
            foreach(string name in new[]{"InitRandomEffect","InitLearningAlgo","OnUsedLearningAlgo","UndoLearningAlgo"})
                yield return AccessTools.Method(typeof(ModuleEffectHelper),name);
        }
        static bool Prefix(GameItem __0)=>!HiveLearningChips.Is(__0);
    }
}
