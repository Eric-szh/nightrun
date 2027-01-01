using System;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class ModItems
    {
        private const string GunPartId = "gun_part", ScrapMetalId = TurretRepair.ScrapId;

        public static void RegisterScrap()
        {
            try
            {
                AddScrap(DivvyPistol, OwnGuns.DivvyScrap);
                foreach (OwnGunDef g in OwnGuns.All) AddScrap(g.Id, g.Scrap);
            }
            catch (MissingFieldException) { ProbeLog.Line("[拆枪] 旧版游戏，拆枪给零件没开"); }
        }


        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddScrap(string id, GunScrap s)
        {
            if (s == null) { ProbeLog.Line("[拆枪] 错：" + id + " 没写拆出什么，拆了什么都不给"); return; }
            GunHelper.DisassemblyYields[id] = new[] { (GunPartId, s.Parts), (ScrapMetalId, s.Metal) };
            GunHelper.LosslessDisassemblyExtra[id] = (ScrapMetalId, s.LosslessMetal, 0);
            ProbeLog.Line("[拆枪] " + id + "：枪械零件 " + s.Parts + "、废金属 " + s.Metal + "，无损拆多给废金属 " + s.LosslessMetal);
        }
    }
}
