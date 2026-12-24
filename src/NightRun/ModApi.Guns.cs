using System;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class ModApi
    {




        private static void ExposeGuns()
        {
            GunApi.Config = () => RunSession.Config;
            GunRegistry.Log = ProbeLog.Line;
            GunRegistry.Busy = () => RunSession.Active && RunSession.Current != null;
            GunRegistry.Stopped = id =>
            {
                if (ModLoader.Mods != null) foreach (LoadedMod m in ModLoader.Mods) if (m != null && m.Manifest != null && m.Manifest.ID == id) return !m.IsEnabled;
                return false;
            };
            ModRegistry.Where = () => RunSession.Where;
            foreach (string name in GunApi.Names) ModHelper.Expose(Id, name, (Delegate)GunApi.Lookup(name));
        }
    }
}
