using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using DseCecil;
using DseCecil.Cil;

// Inspect the release DLL without installing a single patch. Resolve both multi-target
// enumerators against the actual game, including the key binding overloads.
if (args.Length is <3 or >4) throw new ArgumentException("NightRun.dll, game Managed directory, inventory, optional 0.8.6.1 mod folder");
AssemblyLoadContext.Default.Resolving += (ctx,name) => {
    var path = Path.Combine(args[1],name.Name + ".dll");
    return File.Exists(path) ? ctx.LoadFromAssemblyPath(path) : null;
};
var plugin = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var game = Assembly.Load("Assembly-CSharp");
using var assembly = AssemblyDefinition.ReadAssembly(args[0]);
const string director = "NightRunRatDirector.";
const string patch = "HarmonyLib.HarmonyPatch";
const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
var targets = new SortedDictionary<string,string>();
var owners = new HashSet<string>();

static string Simple(Type t) => t.IsByRef ? Simple(t.GetElementType()!) : t.IsGenericType
    ? t.Name.Split((char)96)[0] + "<" + string.Join(",",t.GetGenericArguments().Select(Simple)) + ">" : t.Name;
static string Signature(MethodBase m) => m.DeclaringType!.FullName + "." + m.Name
    + "(" + string.Join(",",m.GetParameters().Select(p=>Simple(p.ParameterType))) + ")";
static void Need(bool condition, string detail) {
    if (!condition) throw new InvalidDataException(detail);
}
IEnumerable<MethodBase> Resolve(Type t, CustomAttributeData a) {
    var args = a.ConstructorArguments;
    if (args.Count == 0) {
        Need(t.FullName is "NightRun.KeyShadowPatch" or "NightRunRatDirector.HiveChipEffects", "Unexpected target provider " + t);
        return (IEnumerable<MethodBase>)t.GetMethod("TargetMethods",all)!.Invoke(null,null)!;
    }
    Need(args.Count is 2 or 3 && args[0].Value is Type && args[1].Value is string, "Unexpected target " + t);
    var host = (Type)args[0].Value!;
    var method = (string)args[1].Value!;
    var selected = args.Count == 2 ? host.GetMethod(method,all)
        : host.GetMethod(method,all,null,((IEnumerable<CustomAttributeTypedArgument>)args[2].Value!)
            .Select(v=>(Type)v.Value!).ToArray(),null);
    return new[] {selected ?? throw new MissingMethodException(host.FullName,method)};
}
foreach (var type in assembly.MainModule.GetTypes()) {
    foreach (var method in type.Methods) {
        Need(!method.CustomAttributes.Any(a=>a.AttributeType.FullName == patch), "Method-level patch " + method);
        if (!method.HasBody) continue;
        foreach (var ins in method.Body.Instructions) {
            if (ins.Operand is MethodReference r && r.DeclaringType.Scope.Name == "0Harmony" &&
                (r.Name.StartsWith("Patch",StringComparison.Ordinal) || r.Name is "CreateClassProcessor" or "CreateProcessor"))
                throw new InvalidDataException("Direct patch registration " + method + " -> " + r);
        }
    }
    if (!type.CustomAttributes.Any(a=>a.AttributeType.FullName == patch)) continue;
    var t = plugin.GetType(type.FullName.Replace('/','+'),true)!;
    var attr = t.CustomAttributes.Single(a=>a.AttributeType.FullName == patch);
    foreach (var target in Resolve(t,attr)) {
        Need(target?.DeclaringType?.Assembly == game, "Non-game or missing target " + t);
        var signature = Signature(target!);
        Need(targets.TryAdd(signature,t.FullName!), "Duplicate game target " + signature);
        owners.Add(t.FullName!);
    }
}
Need(owners.Count == 44 && targets.Count == 48, $"Game inventory changed {owners.Count}/{targets.Count}");
var rows = File.ReadLines(args[2]).Skip(1).Select(line=>line.Split('\t')).ToArray();
Need(rows.Select(x=>x[1]).Distinct().Count() == 242, "Incomplete inventory");
var native = new HashSet<string>();
var migrated = new HashSet<string>();
int links = 0, retired = 0, shared = 0;
var methods = assembly.MainModule.GetTypes().SelectMany(t=>t.Methods).ToLookup(m=>m.DeclaringType.FullName+"."+m.Name);
static IEnumerable<MethodReference> Calls(MethodDefinition m) => m.Body.Instructions
    .Where(i=>i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt).Select(i=>(MethodReference)i.Operand);
// The first eight board and route hooks had already moved before the 242-class inventory.
var earlier = new Dictionary<string,string>();
const string board = "NightRun.TargetBoard", sites = "NightRun.Rules.Sites", session = "NightRun.RunSession";
const string hiveId = "local.rat_director.hive09";
MethodDefinition Entry(string key) => methods[key].Single();
bool Invokes(MethodDefinition m,string type,string name) => Calls(m).Any(c=>c.DeclaringType.FullName==type && c.Name==name);
bool Literal(MethodDefinition m,string value) => m.Body.Instructions.Any(i=>i.OpCode==OpCodes.Ldstr && (string)i.Operand==value);
void Check(string original,string key,Func<MethodDefinition,bool> test) {
    Need(test(Entry(key)), "Missing native integration " + original + " in " + key);
    Need(!rows.Any(row=>row[1]==original), "Repeated mapping " + original);
    earlier.Add(original,key);
}
var append = Entry(board+".WithDistrict");
Check("HiveCards",board+".get_Cards",m=>Invokes(m,board,"get_BaseCards") && Invokes(m,board,"WithDistrict") &&
    Invokes(append,director+"HiveBoard","get_Enabled") && Invokes(append,director+"HiveBoard","Append"));
Check("HiveLookup",sites+".ById",m=>Literal(m,hiveId) && m.Body.Instructions.Any(i=>i.OpCode==OpCodes.Ldsfld &&
    i.Operand is FieldReference f && f.DeclaringType.FullName==sites && f.Name=="ActiveHive"));
Check("HiveLabel",sites+".NameOf",m=>Literal(m,hiveId) && Literal(m,"改造体据点"));
Check("HiveCardLookup",board+".ById",m=>Literal(m,hiveId) && Invokes(m,director+"Director","get_HiveAvailable") &&
    Invokes(m,director+"HiveSite","Card"));
var setup = Entry(director+"HiveSetup.Configure");
Check("HiveSetup",session+".RoomSetupFor",m=>Invokes(m,director+"HiveSetup","Configure") &&
    new[]{"HiveNews","HiveModifiers","HiveDistrict","Frames"}.All(t=>Invokes(setup,director+t,"Prepare")) &&
    Invokes(setup,director+"Station","Setup"));
Check("HiveMapDraw",sites+".GenerateNet",m=>Literal(m,hiveId) && Invokes(m,director+"HiveDistrict","Pick"));
Check("HiveQuietNight","NightRun.Rules.Tonight.Apply",m=>Literal(m,hiveId));
Check("HiveExitGoods",session+".GiveExitGoods",m=>Literal(m,hiveId) && Invokes(m,director+"NewsRow","EnsureLoot"));
Need(earlier.Count==8, "Initial inventory mismatch");
foreach (var row in rows) {
    var (group,name,target) = (row[0],row[1],row[3]);
    var service = director + name.Replace('+','/');
    if (group == "Obsolete") {
        Need(assembly.MainModule.GetType(service)==null, "Retired type " + name);
        retired++;
        continue;
    }
    if (group == "Game") {
        var owner = name switch {
            "TrialFlashSplit" => "NightRun.SplitItemPatch",
            "TrialMachineYield" => "NightRun.ReturnStoreAddPatch",
            _ => service
        };
        Need(targets.TryGetValue(target,out var actual) && actual == owner, "Game bridge missing " + target);
        if (owner != service) {
            var entry = methods[owner + "." + row[4]].Single();
            Need(Calls(entry).Any(m=>m.DeclaringType.FullName == service && m.Name is "After" or "Allow"), "Missing shared handler " + name);
            shared++;
        }
        continue;
    }
    Need(group is "Rules" or "Session" or "View", "Unknown group " + group);
    var key = target[..target.IndexOf('(')];
    var method = methods[key].Single(m=>Signature(plugin.ManifestModule.ResolveMethod(m.MetadataToken.ToInt32())!) == target);
    var calls = Calls(method).ToList();
    // Inspect the original body only when the entry actually invokes it.
    foreach (var body in methods[key+"Base"].Where(b=>calls.Any(m=>m.FullName==b.FullName)).ToArray())
        calls.AddRange(Calls(body));
    bool Has(string type,params string[] names) => calls.Any(c=>c.DeclaringType.FullName==type && names.Contains(c.Name));
    bool Handler(params string[] names) => Has(service,names);
    foreach (var stage in row[4].Split(',')) {
        bool found = stage switch {
            "Prefix" => Handler("Before","Allow"),
            "Postfix" => Handler("After"),
            "Finalizer" => Handler("Restore") && method.Body.ExceptionHandlers.Any(h=>h.HandlerType==ExceptionHandlerType.Finally),
            "Transpiler" => name switch {
                "MachineSkipTurn" => Has("NightRun.Rules.Battle","Incapacitated"),
                "HiveMapLayout" => Has("NightRun.TargetBoard","Vertical"),
                "HiveStationRating" => Has("NightRun.TargetBoard","DisplayTier"),
                "HiveRewardPreview" => Has(director+"HiveWindow","Paid"),
                "HiveRow" => Handler("Usable") && Handler("Level") && Handler("Points"),
                "HiveWindow" => Handler("Total") && Handler("Over") && Handler("Rows"),
                "ToolRefresh" => Has("NightRun.BattleView","RefreshTools"),
                "BarCleanup" => Has(director+"UnitBars","ClearChild"),
                "OutsideTiles" => Has(director+"OuterFloor","Emit"),
                "PreparedDrawing" => Handler("Grid","ActionPart") || Has(director+"RoomParts","Panel","Cell"),
                "RangeDrawing" => Handler("Box","Line","RouteDisc"),
                "ReachPreview" => Handler("Two"),
                "UnitBars" => Handler("Shadow") && Handler("Draw") && Has(director+"PlayerGauge","Draw"),
                _ => false
            },
            _ => false
        };
        Need(found, $"Missing direct call {name} {stage} in {target}");
    }
    migrated.Add(name);
    native.Add(target);
    links++;
}
Need(migrated.Count==223 && native.Count==214 && links==245 && retired==2 && shared==2, "Inventory mismatch");
Console.WriteLine(JsonSerializer.Serialize(new {
    ReleasedClasses=242+earlier.Count, EarlierMappings=earlier,
    Legacy=args.Length==4 ? LegacyAudit.Compare(args[3],assembly,rows.Select(r=>r[1]).Concat(earlier.Keys)) : null,
    OriginalClasses=242, DirectClasses=migrated.Count, DirectMethods=native.Count, DirectMappings=links,
    Retired=retired, Shared=shared, RemainingDirectorClasses=owners.Count(o=>o.StartsWith(director)),
    GameClasses=owners.Count, GameMethods=targets.Count, GameTargets=targets
}));
