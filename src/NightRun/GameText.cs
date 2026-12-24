using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace NightRun
{






    internal static class GameText
    {
        internal static bool Ready { get; private set; }


        internal static bool MarkReady()
        {
            if (Ready) return false;
            Ready = true;
            return true;
        }

        private static readonly HashSet<string> _early = new HashSet<string>();


        internal static bool Check(string what)
        {
            if (Ready) return true;
#if !NR_RELEASE
            if (_early.Add(what)) ProbeLog.Line("!! [语言] 取字取早了（字表还没读好）：" + what + "\n" + Environment.StackTrace);
#endif
            return false;
        }


        public static string Code()
        {
            if (!Check("问当前语言")) return null;
            try { return global::LocHelper.GetCurrentLocaleCode(); }
            catch (Exception) { return null; }
        }


        public static string Own(string key, object[] args)
        {
            return Check(key) ? ModHelper.GetLocalized(NightRunMod.Id, key, args) : key;
        }


        public static string OfMod(string modId, string key, params object[] args)
        {
            if (!Check(key) || string.IsNullOrEmpty(modId)) return key;
            try { return ModHelper.GetLocalized(modId, key, args); }
            catch (Exception) { return key; }
        }



        public static string Mechanic(string key, params object[] args) { return Check(key) ? global::LocHelper.GetLocalizedMechanic(key, args) : key; }
        public static string UI(string key, params object[] args) { return Check(key) ? global::LocHelper.GetLocalizedUI(key, args) : key; }
        public static string Item(string key, params object[] args) { return Check(key) ? global::LocHelper.GetLocalizedItem(key, args) : key; }
        public static string Dialogue(string key, params object[] args) { return Check(key) ? global::LocHelper.GetLocalizedDialogue(key, args) : key; }
        public static string ClientName(string key) { return Check(key) ? global::LocHelper.GetLocalizedClientName(key) : key; }


        public static string OrDefault(string table, string key, string fallback)
        {
            return Check(key) ? global::LocHelper.GetLocalizedOrDefault(table, key, fallback, new object[0]) : fallback;
        }



        public static IEnumerator SetLocale(string code)
        {
            return Check("切语言 " + code) ? global::LocHelper.SetLocale(code) : new object[0].GetEnumerator();
        }


        public static MethodInfo StartupLocaleResolver()
        {
            return HarmonyLib.AccessTools.Method(typeof(global::LocHelper), "ResolveStartupLocale");
        }
    }
}
