using System;
using System.Runtime.CompilerServices;
using NightRun.Rules;

namespace NightRun
{







    internal static partial class ModItems
    {
        public const int GunOrderTier = 3, GunOrderServiceWeight = 15;

        public static void RegisterGunOrders() { RegisterGunOrders(ModSettings.OwnGuns); }


        public static void RegisterGunOrders(bool ownGuns)
        {
            try { AddGunOrders(ownGuns); }
            catch (MissingMethodException) { ProbeLog.Line("[枪械订单] 旧版游戏没有 AddGunOrderGun，子午线不进订单"); }
        }


        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddGunOrders(bool ownGuns)
        {
            int w = ownGuns ? GunOrderServiceWeight : 0;
            foreach (OwnGunDef g in OwnGuns.All)
                ModHelper.AddGunOrderGun(NightRunMod.Id, g.Id, GunOrderTier, w);
            ProbeLog.Line("[枪械订单] 子午线 " + OwnGuns.All.Length + " 把登记进 " + GunOrderTier + " 档，改枪客人权重 " + w);
        }
    }
}
