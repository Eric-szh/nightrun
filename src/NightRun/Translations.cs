using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class Translations
    {
        public static string Lookup(string key, object[] args)
        {
            if (!GameText.Check(key)) return key;

            int colon = key.IndexOf(':');
            if (colon > 0) return GameText.OfMod(key.Substring(0, colon), key.Substring(colon + 1), args);
            string code = null;
            try { code = GameText.Code(); } catch (Exception) { }
            if (!Foreign(code)) return Own(key, args);
            return Loc.FromTranslation(key, args, k => Find(code, k), Own);
        }


        private static bool Foreign(string code)
        {
            return !string.IsNullOrEmpty(code) && code != "en" && !code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        private static string Own(string key, object[] args)
        {
            return GameText.Own(key, args);
        }

        private static IEnumerable<KeyValuePair<string, Dictionary<string, string>>> Tables(string code)
        {
            List<LoadedMod> mods = ModLoader.Mods;
            if (mods == null) yield break;
            foreach (LoadedMod m in mods)
            {
                if (m == null || !m.IsEnabled || m.Manifest == null || m.Manifest.ID == NightRunMod.Id || m.Localization == null) continue;
                Dictionary<string, string> table;
                if (m.Localization.TryGetValue(code, out table) && table != null)
                    yield return new KeyValuePair<string, Dictionary<string, string>>(m.Manifest.ID, table);
            }
        }

        private static string Find(string code, string key)
        {
            foreach (var t in Tables(code))
            {
                string v;
                if (t.Value.TryGetValue(key, out v) && !string.IsNullOrEmpty(v)) return v;
            }
            return null;
        }


        public static void LogSources()
        {
            string code = GameText.Code();
            if (!Foreign(code)) return;
            int mods = 0;
            foreach (var t in Tables(code))
            {
                int n = 0;
                foreach (string k in t.Value.Keys) if (k.StartsWith("nightrun.", StringComparison.Ordinal)) n++;
                if (n == 0) continue;
                mods++;
                ProbeLog.Line("[翻译] 语言 " + code + "：mod " + t.Key + " 给了 " + n + " 句长夜的字");
            }
            if (mods == 0) ProbeLog.Line("[翻译] 语言 " + code + "：没有翻译 mod，显示英文");
        }
    }
}
