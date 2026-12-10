using System;
using System.Reflection;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{




















    internal static class CompatTransitQuota
    {
        internal const string ModId = "transit_quota";

        private static bool _hooked, _warned;

        private static int _refundDay = -1, _refundTrips, _usedAtSkip = -1;
        private static bool _pending;

        internal static bool Enabled
        {
            get
            {
                try { return ModLoader.IsModEnabled(ModId); }
                catch { return false; }
            }
        }


        internal static void Ensure()
        {
            if (_hooked || !Enabled) return;
            FieldInfo refusal = AccessTools.Field("TransitQuota.TransitHooks:TravelRefusal");
            FieldInfo cart = AccessTools.Field("TransitQuota.TransitHooks:CartHome");
            MethodInfo addTrips = AccessTools.Method("TransitQuota.Quota:AddExtraTrips");
            if (refusal == null || cart == null || addTrips == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    ProbeLog.Line("!! 交通配额启用着，但找不到它的接口（TravelRefusal " + (refusal != null) + "，CartHome " + (cart != null)
                        + "，AddExtraTrips " + (addTrips != null) + "）：夜行结束后不限制换站，今晚不外出不退配额");
                }
                return;
            }
            Func<string, string> prevRefusal = refusal.GetValue(null) as Func<string, string>;
            refusal.SetValue(null, (Func<string, string>)(id => Refuse(prevRefusal, id)));
            Func<string, bool> prevCart = cart.GetValue(null) as Func<string, bool>;
            cart.SetValue(null, (Func<string, bool>)(id => CartHome(prevCart, id)));
            addTrips.Invoke(null, new object[] { NightRunMod.Id, (Func<int>)ExtraTrips });
            _hooked = true;
            ProbeLog.Line("[交通配额] 登记好了：夜行站不能换站和再逛逛（原来" + (prevRefusal != null ? "有" : "没有") + "别人的拒绝），"
                + "离开夜行站问地面的东西（原来" + (prevCart != null ? "有" : "没有") + "别人的），今晚不外出退配额");
        }


        private static string Refuse(Func<string, string> prev, string destId)
        {
            if (prev != null)
            {
                string r = null;
                try { r = prev(destId); } catch (Exception e) { ProbeLog.Line("[交通配额] 别人的 TravelRefusal 出错：" + e.Message); }
                if (!string.IsNullOrEmpty(r)) return r;
            }
            try
            {
                MapUIManager map = MapUIManager.Instance;
                AfterhourLocation here = map != null ? map.Current : null;
                if (here == null || here.Id != NightRunMod.LocationId) return null;
                ProbeLog.Line("[交通配额] 在夜行站，拒绝前往 " + destId);
                return Loc.T("nightrun.board.after_run_home");
            }
            catch (Exception e)
            {
                ProbeLog.Line("[交通配额] 判断能不能换站出错，放行：" + e.Message);
                return null;
            }
        }


        private static bool CartHome(Func<string, bool> prev, string placeId)
        {
            bool p = false;
            if (prev != null)
            {
                try { p = prev(placeId); } catch (Exception e) { ProbeLog.Line("[交通配额] 别人的 CartHome 出错：" + e.Message); }
            }
            return p || placeId == NightRunMod.LocationId;
        }


        private static int ExtraTrips()
        {
            StoreStation st = StoreStation.Instance;
            return st != null && st.dayCounter == _refundDay ? _refundTrips : 0;
        }

        private static int ReadUsed()
        {
            MethodInfo m = AccessTools.Method("TransitQuota.Quota:get_Used");
            object v = m != null ? m.Invoke(null, null) : null;
            return v is int ? (int)v : -1;
        }







        internal static bool RefundSkip()
        {
            Ensure();
            if (!_hooked) return false;
            StoreStation st = StoreStation.Instance;
            int day = st != null ? st.dayCounter : -1;
            if (_refundDay != day) { _refundDay = day; _refundTrips = 0; _pending = false; }
            if (!_pending) _refundTrips += 2;
            _pending = true;
            _usedAtSkip = ReadUsed();
            ProbeLog.Line("[交通配额] 今晚不外出：第 " + day + " 天退配额，今晚共退 " + _refundTrips + " 次，点的时候已用 " + _usedAtSkip + " 次");
            return true;
        }


        internal static void CancelSkip()
        {
            if (!_pending) return;
            _pending = false;
            _refundTrips = Math.Max(0, _refundTrips - 2);
            _usedAtSkip = -1;
            ProbeLog.Line("[交通配额] 今晚不外出没走成：收回退的配额，今晚退 " + _refundTrips + " 次");
        }








        internal static void OnHome()
        {
            _pending = false;
            if (!_hooked || _usedAtSkip < 0) return;
            int used = ReadUsed();
            bool freeHome = used >= 0 && used == _usedAtSkip;
            if (freeHome) _refundTrips = Math.Max(0, _refundTrips - 2);
            _usedAtSkip = -1;
            ProbeLog.Line("[交通配额] 回店：回家那一程" + (freeHome ? "免费" : "收了配额") + "，今晚退 " + _refundTrips + " 次；" + Describe()
                + "（回店后它把可外出次数写成剩余加单程卡）");
        }


        internal static string Describe()
        {
            if (!Enabled) return "交通配额没启用";
            int used = ReadUsed();
            object t = null, l = null;
            try
            {
                MethodInfo total = AccessTools.Method("TransitQuota.Quota:get_Total");
                MethodInfo left = AccessTools.Method("TransitQuota.Quota:get_Left");
                t = total != null ? total.Invoke(null, null) : null;
                l = left != null ? left.Invoke(null, null) : null;
            }
            catch (Exception e) { return "交通配额读不出：" + e.Message; }
            return "交通配额 已用 " + used + "、总数 " + (t is int ? (int)t : -1) + "、剩余 " + (l is int ? (int)l : -1);
        }
    }
}
