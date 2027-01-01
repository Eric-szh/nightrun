using System;
using System.Diagnostics;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class ModApi
    {




        private static void ExposeGuns()
        {
            GunApi.Config = () => RunSession.Config;
            GunRegistry.Log = ProbeLog.Line;
            GunRegistry.Caller = OtherCallerModId;
            GunRegistry.Busy = () => RunSession.Active && RunSession.Current != null;
            GunRegistry.Stopped = id =>
            {
                if (ModLoader.Mods != null) foreach (LoadedMod m in ModLoader.Mods) if (m != null && m.Manifest != null && m.Manifest.ID == id) return !m.IsEnabled;
                return false;
            };
            ModRegistry.Where = () => RunSession.Where;
            foreach (string name in GunApi.Names) ModHelper.Expose(Id, name, (Delegate)GunApi.Lookup(name));
        }


        private static string OtherCallerModId()
        {
            var trace = new StackTrace(false);
            for (int i = 0; i < trace.FrameCount; i++)
            {
                Type t = trace.GetFrame(i).GetMethod()?.DeclaringType;
                string mod = t == null ? null : ModLoader.ModIdOfAssembly(t.Assembly);
                if (mod != null && mod != Id) return mod;
            }
            return null;
        }
    }
}
