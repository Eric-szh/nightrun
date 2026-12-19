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
    Need((string)Call("DependencyError",version,false)!="","inactive prerequisite");
    Call("ConfigureHive","");
    Need(!(bool)director.GetProperty("HiveAvailable",stat)!.GetValue(null)!,"reset");
}
Console.WriteLine($"PASS {scenario} Harmony, boss={common} hive={hive}, disabled, reset, 0.3.5.3 / 0.3.5.20 / 0.3.6 / 0.3.6.1 / 0.3.10 / 0.3.10.25");
