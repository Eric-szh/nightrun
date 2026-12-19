using System.Security.Cryptography;
using DseCecil;

// The optional release comparison reads metadata only. Never load the old mod into the host.
static class LegacyAudit
{
    const string Prefix = "NightRunRatDirector.";
    const string Release = "5B6FAAB8C6A05D64F195A5DC25C7C7D51DA86B244B72CC1E4172758E5B53D8A3";
    static bool Patch(TypeDefinition t) => t.CustomAttributes.Any(a=>a.AttributeType.FullName=="HarmonyLib.HarmonyPatch");
    static string Name(TypeDefinition t) => t.FullName[Prefix.Length..].Replace('/','+');
    static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    static byte[] Plan(AssemblyDefinition a) =>
        a.MainModule.Resources.OfType<EmbeddedResource>().Single(r=>r.Name=="HiveLootPlan.json").GetResourceData();
    static Dictionary<string,TypeDefinition> Named(AssemblyDefinition a) =>
        a.MainModule.GetTypes().Where(t=>t.FullName.StartsWith(Prefix,StringComparison.Ordinal) && !t.FullName.Contains('<')).ToDictionary(Name);
    static void Require(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
    static void Match(IEnumerable<string> actual,IEnumerable<string> expected,string scope) {
        var diff = actual.ToHashSet(StringComparer.Ordinal);
        diff.SymmetricExceptWith(expected);
        Require(diff.Count==0, scope+" mismatch "+string.Join(", ",diff));
    }

    internal static object Compare(string folder,AssemblyDefinition host,IEnumerable<string> inventory)
    {
        var dll = Path.Combine(folder,"NightRunRatDirector.dll");
        Require(Hash(File.ReadAllBytes(dll))==Release,"Expected the 0.8.6.1 release DLL");
        using var original = AssemblyDefinition.ReadAssembly(dll);
        var before = Named(original);
        var after = Named(host);
        var patches = original.MainModule.GetTypes().Where(Patch).Select(Name).ToArray();
        Match(patches,inventory,"Release patch classes");
        var replaced = before.Keys.Except(after.Keys).Order().ToArray();
        Match(replaced,new[]{
            "Entry","ResponseHead+LastLabel","HiveCards","HiveRewardPreview","HiveMapDraw","HiveQuietNight",
            "HiveExitGoods","HiveMapLayout","HiveStationRating","HiveLookup","HiveLabel","HiveCardLookup",
            "CellHoverPatch","HoverInvalidation","HoverBatch","MachineSkipTurn","OutsideTiles","RangeDrawing+NativeBox",
            "RangeDrawing+NativeLine","RangeDrawing+NativeDisc","RoomParts+NativeRect","ToolRefresh","BarCleanup"
        },"Reviewed type replacements");
        var changed = new List<string>();
        int retained = 0;
        foreach (var (name,type) in before) {
            if (!after.TryGetValue(name,out var target)) continue;
            var signatures = target.Methods.Select(m=>m.FullName).ToHashSet();
            foreach (var m in type.Methods) {
                if (m.Name.Contains('<') || m.Name==".cctor") continue;
                if (Patch(type) && m.Name is "Prepare" or "TargetMethod" or "TargetMethods" or "Prefix" or "Postfix" or "Finalizer" or "Transpiler") continue;
                if (signatures.Contains(m.FullName)) retained++;
                else changed.Add(name+"."+m.Name);
            }
        }
        Match(changed,new[]{
            "AttackRefresh.CanPatch","Director.UseNativeHover","Director.DiscardPendingHover","Director.Initialize",
            "HiveWindow.Adapt","HiveDistrict.Build","HiveRow.Text","HiveRow.Points","HiveSite.Card",
            "RangeDrawing.PrepareBox","RangeDrawing.PrepareDisc","RoomParts.PrepareRect",
            "UnitBars.PrepareScale","UnitBars.PrepareTemp","UnitBars.Scale","UnitBars.Temp",
            "PlayerGauge.PrepareSet","PlayerGauge.Supported","PlayerGauge.PrepareDraw"
        },"Reviewed method changes");
        Require(changed.Count==19,"Additional changed overload");
        var plan = Plan(original);
        Require(plan.SequenceEqual(Plan(host)),"Hive loot plan changed");
        var textures = Directory.GetFiles(Path.Combine(folder,"Textures"),"*",SearchOption.AllDirectories);
        Require(textures.Length==120,"Incomplete release art");
        foreach (var path in textures) {
            var relative = Path.GetRelativePath(folder,path);
            var current = Path.Combine(Path.GetDirectoryName(host.MainModule.FileName)!,relative);
            Require(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(current)),"Texture changed "+relative);
        }
        return new {
            ReleaseHash=Release, PatchClasses=patches.Length, OriginalTypes=before.Count, HostDirectorTypes=after.Count,
            RetainedTypes=before.Count-replaced.Length, ReplacedTypes=replaced, RetainedSignatures=retained,
            ReplacedMethods=changed.Order().ToArray(), Textures=textures.Length, PlanBytes=plan.Length, PlanHash=Hash(plan)
        };
    }
}
