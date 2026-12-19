using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using NightRun.Rules;

static class HiveTestVersion {
    internal static string Current { get; private set; } = "";
    internal static void Configure(Assembly plugin) {
        var assembly=typeof(Battle).Assembly;
        var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location)));
        if(plugin!=assembly || hash!=Environment.GetEnvironmentVariable("NIGHTRUN_TEST_HASH"))
            throw new InvalidOperationException("Wrong integrated build "+hash);
        Current=Environment.GetEnvironmentVariable("NIGHTRUN_TEST_VERSION") ?? throw new Exception("Missing manifest version");
        var director=plugin.GetType("NightRunRatDirector.Director",true)!;
        director.GetMethod("ConfigureHive",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,new object[]{Current});
        if(!(bool)director.GetProperty("HiveAvailable",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!)
            throw new Exception("Verified build did not enable Hive");
        Console.WriteLine("PASS Hive gate NightRun "+Current);
    }
}