using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Newtonsoft.Json.Linq;

internal static class ChipTooltipTests {
    const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    const string Prefix="local.rat_director.hive09.chip.";

    // The offline process doesn't load the Unity localization tables.
    static bool Localize(string __0, object[] __1, ref string __result){
        __result=__0 switch {
            "mech_module_effect_header"=>"模组效果：",
            "mech_module_stat_performance"=>"性能",
            "mech_module_stat_efficiency"=>"效率",
            "mech_module_stat_quality"=>"品质",
            "mech_list_item"=>"- "+__1[0],
            _=>throw new Exception("unexpected localization key "+__0)
        };
        return false;
    }
    static void Need(bool ok,string message){
        if(!ok)throw new Exception("Chip tip: "+message);
    }
    // This game build includes TMP tags even in RichText.nakedText.
    static string Visible(RichText tip)=>System.Text.RegularExpressions.Regex.Replace(
        tip.richTextForeground,@"</?(?:b|i|color(?:=#[a-fA-F0-9]{6})?)>","");
    static RichText Render(ChipFixture item,int width=40){
        var builder=new RichTextBuilder(width);
        ModuleHelper.CreateModuleTooltip(builder,item);
        if(!string.IsNullOrEmpty(item.shortDescription))builder.AddLine(item.shortDescription);
        if(!string.IsNullOrEmpty(item.flavorText))builder.AddLine(item.flavorText);
        return builder.Build();
    }
    static ChipFixture Make(string id,int efficiency){
        var item=ChipFixture.Make(id);
        item.EnableTag("MODULE_TAG",false);
        item.ModifyTag("BONUS_PERCENTAGE_EFFICIENCY_INT",t=>t.SetInt(efficiency),false);
        return item;
    }
    // DecodeNodesInternal restores both the item state and a separately saved
    // shortDescription. A chip that learned under 0.8.4.8 can have different
    // counts in these two fields, even after another save/load.
    static ChipFixture Restore(ChipFixture source,string description){
        var node=new SaveItemNode{
            identifier=source.identifier,itemState=source.state.Clone(),shortDescription=description
        };
        var restored=ChipFixture.Make(node.identifier);
        restored.state=node.itemState.Clone();
        restored.Validate();
        restored.shortDescription=node.shortDescription;
        return restored;
    }
    // Match the normal machine's unmodified effective values in this fixture.
    static void EffectiveValues(ChipFixture item){
        foreach(string key in new[]{"PERFORMANCE","EFFICIENCY","QUALITY"}){
            int stat=item.GetTagReadonly("BONUS_PERCENTAGE_"+key+"_INT").GetInt();
            item.ModifyTag("TEMP_PERCENTAGE_"+key+"_INT",t=>t.SetInt(stat),false);
        }
    }
    internal static void Run(Assembly plugin,JObject doc){
        var patch=new Harmony("test.hive.chip.tooltip");
        var old=RenderHandler.current;
        var learn=plugin.GetType("NightRunRatDirector.HiveLearningChips",true)!.GetMethod("Learn",Static)!;
        var key=plugin.GetType("NightRunRatDirector.HiveChipArt",true)!.GetMethod("Key",Static)!;
        var stories=new HashSet<string>();
        int count=0,oneFull=0;
        try{
            RenderHandler.current=(RenderHandler)RuntimeHelpers.GetUninitializedObject(typeof(RenderHandler));
            RenderHandler.current.windowUICanvas=(UnityEngine.Canvas)RuntimeHelpers.GetUninitializedObject(typeof(UnityEngine.Canvas));
            patch.Patch(typeof(LocHelper).GetMethod("GetLocalizedMechanic",Static)!,
                prefix:new HarmonyMethod(typeof(ChipTooltipTests).GetMethod(nameof(Localize),Static)!));
            foreach(string other in new[]{"ordinary_module",Prefix+"unknown"}){
                var plain=Make(other,-44);
                EffectiveValues(plain);
                plain.shortDescription="原有介绍";
                var control=Render(plain);
                Need(Visible(control)=="模组效果：\n- 效率 -44%\n原有介绍","ordinary module "+other+" "+control.richTextForeground);
                const string unrelated="自学习 9 / 20　效率 -150%\n性能 +108% / 240%　品质 +72% / 120%";
                plain.shortDescription=unrelated;
                Need(Visible(Render(plain)).EndsWith(unrelated,StringComparison.Ordinal),"other item's legacy-looking text");
            }
            // Screenshot regression: the new GPT card reaches B at 10/20, while
            // the old save still supplies its 9/20 block after the italic story.
            var gpt=Make(Prefix+"gpt",-150);
            gpt.ModifyTag("NRD_LEARN3_USES",t=>t.SetInt(9),false);
            gpt=Restore(gpt,"自学习 9 / 20　效率 -150%\n性能 +108% / 240%　品质 +72% / 120%\n"+
                "每次完成作业后，性能 +12%，品质 +8%。\n通用型自学习神经模组 · 性能与品质上限最高，适合供电充足的设备。\n"+
                "一枚来源不明的人工智能芯片。\n“很高兴再次见到你，店主。这一次，我们站在同一边。”");
            Need((bool)learn.Invoke(null,new object[]{gpt,"gpt-10"})!,"advance restored GPT");
            EffectiveValues(gpt);
            var text=Visible(Render(gpt));
            Need(text.Contains("自学习算法（10/20）")&&text.Contains("- 性能 +120%")&&text.Contains("- 品质 +80%")&&
                text.EndsWith("店主拔掉了她，超额完成了节能目标。",StringComparison.Ordinal)&&
                !text.Contains("9 / 20")&&!text.Contains("一枚来源不明"),"GPT legacy 9/20 -> 10/20\n"+text);
            Need(Visible(Render(gpt))==text && Visible(Render(Restore(gpt,gpt.shortDescription)))==text,"repeat/reload GPT");
            var annotated=Restore(gpt,"外部备注");
            annotated.flavorText="额外说明";
            Need(Visible(Render(annotated))==text+"\n外部备注\n额外说明","preserve unrelated chip descriptions");
            Console.WriteLine("GPT after: "+text.Replace("\n"," | "));
            Console.WriteLine("PASS legacy GPT 9/20 -> 10/20: single B story, performance +120%, quality +80%, repeat and reload");
            foreach(var (name,mid,max,speed,quality,cap,qcap,eff) in new[]{
                ("doubao",2,4,18,10,60,30,-50),("gemini",5,10,8,12,80,90,-75),
                ("deepseek",7,13,20,4,200,50,-100),("gpt",10,20,12,8,240,120,-150)}){
                string id=Prefix+name;
                var item=Make(id,eff);
                var texts=doc["catalog"]![id]!["stageStories"]!.Values<string>().ToArray();
                Need(texts.Length==3 && texts.All(t=>!string.IsNullOrWhiteSpace(t)&&stories.Add(t!)),id+" stories");
                for(int n=0;n<=max;n++){
                    string where=name+" "+n;
                    if(n>0){
                        bool Advance()=>(bool)learn.Invoke(null,new object[]{item,where})!;
                        Need(Advance()&&!Advance(),"single work "+where);
                    }
                    EffectiveValues(item);
                    int stage=n>=max?2:n>=mid?1:0;
                    int p=Math.Min(n*speed,cap),q=Math.Min(n*quality,qcap);
                    var lines=new List<string>{"模组效果："};
                    if(p>0)lines.Add("- 性能 +"+p+"%");
                    lines.Add("- 效率 "+eff+"%");
                    if(q>0)lines.Add("- 品质 +"+q+"%");
                    lines.Add("自学习算法（"+n+"/"+max+(n==max?"，已完成":"")+"）");
                    string dp=p==cap?"已满":"+"+speed+"%",dq=q==qcap?"已满":"+"+quality+"%";
                    if(n<max){
                        if(p==cap||q==qcap)oneFull++;
                        lines.Add("每次作业　性能 "+dp+"　品质 "+dq);
                        lines.Add("加成上限　性能 +"+cap+"%　品质 +"+qcap+"%");
                    }
                    var story=texts[stage]!;
                    lines.Add(story);
                    var tip=Render(item);
                    var rich=tip.richTextForeground;
                    Need(Visible(tip)==string.Join("\n",lines)&&!tip.isTruncated,where+" text "+rich);
                    bool Color(string hex,string value)=>rich.Contains("<color=#"+hex+">"+value+"</color>");
                    Need(Color("008990","模组效果：") && Color("b8855a","- 效率 "+eff+"%") &&
                        Color("429cbd","<b>自学习算法</b>") &&
                        Color("429cbd","（"+n+"/"+max+(n==max?"，已完成":"")+"）"),where+" palette "+rich);
                    if(p>0)Need(Color("42a2aa","- 性能 +"+p+"%")&&Color("42a2aa","- 品质 +"+q+"%"),where+" bonuses");
                    if(n<max)Need(Color("429cbd","每次作业　性能 ")&&Color("429cbd","加成上限　性能 ")&&
                        Color("42a2aa",dp)&&Color("42a2aa",dq)&&Color("42a2aa","+"+cap+"%")&&Color("42a2aa","+"+qcap+"%"),where+" learning");
                    foreach(var line in story.Split('\n'))Need(Color("a6a4ae","<i>"+line+"</i>"),where+" story "+rich);
                    var legacy="自学习 "+Math.Max(0,n-1)+" / "+max+"　效率 "+eff+"%\n性能 +0% / "+cap+"%　品质 +0% / "+qcap+"%\n旧版介绍";
                    var restored=Restore(item,legacy);
                    // No live UISettings in the offline process. Test the effective
                    // Chinese width (40 * 0.66, rounded down) on the restored copy.
                    Need(Render(restored,26).richTextForeground==rich && Render(restored,26).richTextForeground==rich &&
                        restored.GetTagReadonly("NRD_LEARN3_USES").GetInt()==n && (string)key.Invoke(null,new object[]{restored})! ==
                        "nrd_chip_"+name+"_"+"abc"[stage],where+" restored art / story");
                    if(n==0||n==mid||n==max)Console.WriteLine("TIP "+where+" "+rich.Replace("\n"," | "));
                    count++;
                }
            }
            Need(count==51&&stories.Count==12&&oneFull==11,"incomplete progress coverage");
            Console.WriteLine("PASS legacy blocks: 51 saved descriptions removed, identical subsequent tooltips and unchanged learning tags");
            Console.WriteLine("PASS chip tooltip: 12 stories, 51 progress states + tag restores, 11 single-cap states, native rich text, widths 40/26, palette, ordinary items");
        } finally {
            patch.UnpatchAll(patch.Id);
            RenderHandler.current=old;
        }
    }
}
