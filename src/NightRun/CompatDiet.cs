using System;
using System.Reflection;
using HarmonyLib;

namespace NightRun
{













    internal static class CompatDiet
    {
        internal const string ModId = "dsh.diet";

        private static bool _warned;

        private static bool _taken;
        private static int _tookKcal, _tookMl;

        internal static bool Enabled
        {
            get
            {
                try { return ModLoader.IsModEnabled(ModId); }
                catch { return false; }
            }
        }


        internal static bool Taken { get { return _taken; } }

        private sealed class Api
        {
            internal MethodInfo Kcal, Ml, AddKcal, AddMl, Save, Loaded;
        }


        private static Api Find()
        {
            if (!Enabled) return null;
            Api a = new Api
            {
                Kcal = AccessTools.Method("DietNeeds.DietState:get_Kcal"),
                Ml = AccessTools.Method("DietNeeds.DietState:get_Ml"),
                AddKcal = AccessTools.Method("DietNeeds.DietState:AddKcal"),
                AddMl = AccessTools.Method("DietNeeds.DietState:AddMl"),
                Save = AccessTools.Method("DietNeeds.DietState:Save"),
                Loaded = AccessTools.Method("DietNeeds.DietState:get_Loaded"),
            };
            if (a.Kcal != null && a.Ml != null && a.AddKcal != null && a.AddMl != null && a.Save != null && a.Loaded != null) return a;
            if (!_warned)
            {
                _warned = true;
                ProbeLog.Line("!! 饮食需求启用着，但找不到它的接口（Kcal " + (a.Kcal != null) + "，Ml " + (a.Ml != null) + "，AddKcal " + (a.AddKcal != null)
                    + "，AddMl " + (a.AddMl != null) + "，Save " + (a.Save != null) + "，Loaded " + (a.Loaded != null) + "）：饱食水分各管各的，不从它那里取、不还");
            }
            return null;
        }

        private static float ReadFloat(MethodInfo m)
        {
            object v = m.Invoke(null, null);
            return v is float ? (float)v : 0f;
        }


        internal static bool Read(out int kcal, out int ml)
        {
            kcal = ml = -1;
            Api a = Find();
            if (a == null) return false;
            try
            {
                object loaded = a.Loaded.Invoke(null, null);
                if (!(loaded is bool) || !(bool)loaded) return false;
                kcal = (int)Math.Floor(ReadFloat(a.Kcal));
                ml = (int)Math.Floor(ReadFloat(a.Ml));
                return true;
            }
            catch (Exception e)
            {
                ProbeLog.Line("[饮食需求] 读它的饱食水分出错：" + e.Message);
                return false;
            }
        }





        internal static bool Take(int wantKcal, int wantMl, out int gotKcal, out int gotMl)
        {
            gotKcal = wantKcal;
            gotMl = wantMl;
            if (_taken) ProbeLog.Line("[饮食需求] 上一趟取的还没还（" + _tookKcal + " 千卡、" + _tookMl + " 毫升），不再还了");
            _taken = false;
            Api a = Find();
            if (a == null) return false;
            try
            {
                object loaded = a.Loaded.Invoke(null, null);
                if (!(loaded is bool) || !(bool)loaded)
                {
                    ProbeLog.Line("[饮食需求] 启用着但它没读档：这一趟不从它那里取，饱食水分照出门的数");
                    return false;
                }
                float kcal = ReadFloat(a.Kcal), ml = ReadFloat(a.Ml);
                gotKcal = Math.Max(0, Math.Min(wantKcal, (int)Math.Floor(kcal)));
                gotMl = Math.Max(0, Math.Min(wantMl, (int)Math.Floor(ml)));
                a.AddKcal.Invoke(null, new object[] { -gotKcal });
                a.AddMl.Invoke(null, new object[] { -gotMl });
                a.Save.Invoke(null, null);
                _taken = true;
                _tookKcal = gotKcal;
                _tookMl = gotMl;
                ProbeLog.Line("[饮食需求] 出发：从它那里取了 " + gotKcal + " 千卡（它原来 " + kcal.ToString("0") + "，剩 " + ReadFloat(a.Kcal).ToString("0") + "）、"
                    + gotMl + " 毫升（它原来 " + ml.ToString("0") + "，剩 " + ReadFloat(a.Ml).ToString("0") + "）");
                return true;
            }
            catch (Exception e)
            {
                ProbeLog.Line("[饮食需求] 出发时从它那里取出错，各管各的：" + e.GetType().Name + ": " + e.Message);
                gotKcal = wantKcal;
                gotMl = wantMl;
                _taken = false;
                return false;
            }
        }





        internal static void GiveBack(Rules.Needs left, string why)
        {
            if (!_taken) return;
            _taken = false;
            int k = left != null ? Math.Max(0, left.Fed) : 0, m = left != null ? Math.Max(0, left.Water) : 0;
            Api a = Find();
            if (a == null)
            {
                ProbeLog.Line("[饮食需求] " + why + "：要还 " + k + " 千卡、" + m + " 毫升，但它现在没启用或找不到接口，没还");
                return;
            }
            try
            {
                object loaded = a.Loaded.Invoke(null, null);
                if (!(loaded is bool) || !(bool)loaded)
                {
                    ProbeLog.Line("[饮食需求] " + why + "：要还 " + k + " 千卡、" + m + " 毫升，但它没读档，没还");
                    return;
                }
                float kcal = ReadFloat(a.Kcal), ml = ReadFloat(a.Ml);
                a.AddKcal.Invoke(null, new object[] { k });
                a.AddMl.Invoke(null, new object[] { m });
                a.Save.Invoke(null, null);
                ProbeLog.Line("[饮食需求] " + why + "：还给它 " + k + " 千卡（出发取了 " + _tookKcal + "；它原来 " + kcal.ToString("0") + "，现在 " + ReadFloat(a.Kcal).ToString("0") + "）、"
                    + m + " 毫升（出发取了 " + _tookMl + "；它原来 " + ml.ToString("0") + "，现在 " + ReadFloat(a.Ml).ToString("0") + "）");
            }
            catch (Exception e)
            {
                ProbeLog.Line("[饮食需求] " + why + "：还给它时出错：" + e.GetType().Name + ": " + e.Message);
            }
        }


        internal static void Forget()
        {
            if (_taken) ProbeLog.Line("[饮食需求] 丢下这一趟：出发取的 " + _tookKcal + " 千卡、" + _tookMl + " 毫升不还（它从存档读回出门前的数）");
            _taken = false;
        }
    }
}
