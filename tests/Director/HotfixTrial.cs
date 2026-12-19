using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using NightRun.Rules;

if (args.Length!=3) throw new ArgumentException("plugin, managed, scenario");
AssemblyLoadContext.Default.Resolving += (ctx,name) => {
    var path=Path.Combine(args[1],name.Name+".dll");
    return File.Exists(path) ? ctx.LoadFromAssemblyPath(path) : null;
};
var plugin=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var scenario=args[2];
var director=plugin.GetType("NightRunRatDirector.Director",true)!;
const BindingFlags stat=BindingFlags.Static | BindingFlags.NonPublic;
object Call(string method, params object[] args) => director.GetMethod(method,stat)!.Invoke(null,args)!;
void Need(bool ok,string why){ if(!ok)throw new Exception(scenario+" "+why); }
if(scenario=="Legacy"){
    var loader=Assembly.Load("Assembly-CSharp").GetType("ModLoader",true)!;
    var enabled=(System.Collections.Generic.HashSet<string>)loader.GetProperty("EnabledMods",stat|BindingFlags.Public)!.GetValue(null)!;
    enabled.Add("local.nightrun_rat_director");
    int guarded=0;
    foreach(var type in plugin.GetTypes()){
        if(type.Namespace!="NightRunRatDirector" || !type.IsDefined(typeof(HarmonyPatch),false)) continue;
        Need(!(bool)type.GetMethod("Prepare",stat)!.Invoke(null,null)!,type.Name+" duplicated");guarded++;
    }
    Need(guarded==15,"unexpected remaining patch count: "+guarded);
    var host=plugin.GetType("NightRunRatDirector.DirectorHost",true)!;
    Need(!(bool)host.GetProperty("Native",stat)!.GetValue(null)!,"legacy and native overlap");
    var board=plugin.GetType("NightRun.TargetBoard",true)!;
    var cardType=plugin.GetType("NightRun.LocationCard",true)!;
    var card=Activator.CreateInstance(cardType,true)!;
    var fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    var site=plugin.GetType("NightRunRatDirector.HiveSite",true)!;
    cardType.GetField("Id",fields)!.SetValue(card,site.GetField("Id",stat)!.GetValue(null));
    cardType.GetField("Tier",fields)!.SetValue(card,1);
    Need((int)board.GetMethod("DisplayTier",stat)!.Invoke(null,new[]{card})! == 1,"legacy display tier");
    Need(!(bool)board.GetMethod("Vertical",stat)!.Invoke(null,new[]{card})!,"legacy board layout");
    Need(typeof(Battle).GetMethod("Apply",BindingFlags.Instance|BindingFlags.Public)!=null,"missing battle.Apply");
    Console.WriteLine($"PASS Legacy: {guarded} guarded patch classes");
    return;
}
var harmony=new Harmony("local.nightrun_rat_director.test.compat");
// The CLR lab cannot patch Unity-native shop bindings (e.g. DragImageScalePatch).
    foreach(var patchType in plugin.GetTypes())
        if(patchType.Namespace=="NightRunRatDirector" && patchType.IsDefined(typeof(HarmonyLib.HarmonyPatch),false)) harmony.CreateClassProcessor(patchType).Patch();
bool common = scenario is not ("Combat" or "Challenge" or "Capture");
bool hive = scenario=="Control";
foreach (var version in new[]{"0.3.5.3","0.3.5.20","0.3.6","0.3.6.1","0.3.10","0.3.10.25"}) {
    string error=(string)Call("DependencyError",version,true);
    Need((error=="")==common,"dependency "+version+" "+error);
    Call("ConfigureHive",version);
    Need((bool)director.GetProperty("HiveAvailable",stat)!.GetValue(null)! == hive,"board "+version);
    Need((Sites.ById(Sites.HiveId)!=null)==hive,"district binding "+version);
    Need(Sites.All.Length==5 && Array.TrueForAll(Sites.All,s=>s.Id!=Sites.HiveId),"district in regular draw");
    Need((string)Call("DependencyError",version,false)!="","inactive prerequisite");
    Call("ConfigureHive","");
    Need(Sites.ById(Sites.HiveId)==null,"district survived shutdown");
    Need(!(bool)director.GetProperty("HiveAvailable",stat)!.GetValue(null)!,"reset");
}
Console.WriteLine($"PASS {scenario} Harmony, boss={common} hive={hive}, disabled, reset, 0.3.5.3 / 0.3.5.20 / 0.3.6 / 0.3.6.1 / 0.3.10 / 0.3.10.25");
