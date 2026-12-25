using System;
using System.Collections.Generic;
using System.Text;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class KnifeSlots
    {
        private const string ForeignFile = "foreign_knives.txt";


        internal static bool Sampling;

        private static Dictionary<string, int> _foreign;

        private static Dictionary<string, int> Foreign()
        {
            if (_foreign != null) return _foreign;
            _foreign = new Dictionary<string, int>();
            try
            {
                string text = ModHelper.ReadModDataFileText(NightRunMod.Id, ForeignFile);
                if (!string.IsNullOrEmpty(text))
                    foreach (string line in text.Replace("\r", "").Split('\n'))
                    {
                        string[] f = line.Split('\t');
                        int n;
                        if (f.Length == 2 && f[0].Length > 0 && int.TryParse(f[1], out n) && n > 0 && n <= 8) _foreign[f[0]] = n;
                    }
            }
            catch (Exception e) { ProbeLog.Line("!! [刀改装槽] 读别的 mod 的刀的名单出错：" + e.GetType().Name + ": " + e.Message); }
            return _foreign;
        }


        internal static bool ForeignSaved()
        {
            try { return !string.IsNullOrEmpty(ModHelper.ReadModDataFileText(NightRunMod.Id, ForeignFile)); }
            catch (Exception) { return false; }
        }


        internal static int ForeignSlotsOf(GameItem sample, RulesConfig c)
        {
            if (MeleeDefs.Of(sample.identifier) != null || sample.contentWindow != null || !GameBridge.IsMeleeItem(sample)) return 0;
            MeleeInput m = GameBridge.MeleeInputOf(sample);
            m.Price = 1000000;
            m.Condition = MeleeCondition.Excellent;
            return Weapons.Melee(m, c).ModSlots;
        }

        private static void InstallForeign(string when)
        {
            foreach (KeyValuePair<string, int> t in Foreign())
                if (!Installed(t.Key) && DirectoryMaster.GetFactory<GameItem>(t.Key) != null) Install(t.Key, t.Value, when);
        }





        internal static void RestoreForeign()
        {
            if (!HasDir) return;
            foreach (string id in Foreign().Keys)
            {
                Entry e;
                if (_entries.TryGetValue(id, out e)) Restore(e);
            }
        }


        internal static void SetForeign(Dictionary<string, int> knives, List<string> notKnives)
        {
            Dictionary<string, int> d = Foreign();
            foreach (string id in notKnives) d.Remove(id);
            foreach (KeyValuePair<string, int> t in knives) d[t.Key] = t.Value;
            var sb = new StringBuilder("v1\n");
            foreach (KeyValuePair<string, int> t in d) sb.Append(t.Key).Append('\t').Append(t.Value).Append('\n');
            ModHelper.WriteModDataFileText(NightRunMod.Id, ForeignFile, sb.ToString());
            ProbeLog.Line("[刀改装槽] 别的 mod 的刀认出 " + knives.Count + " 把");
            if (knives.Count == 0 || !HasDir) return;
            PatchLoaded("认出别的 mod 的刀");
        }


        internal static void DevClearForeign()
        {
            foreach (string id in new List<string>(Foreign().Keys))
            {
                Entry e;
                if (!_entries.TryGetValue(id, out e)) continue;
                if (HasDir && e.Wrapped != null && DirectoryMaster.GetFactory<GameItem>(id) == e.Wrapped)
                {
                    for (int i = 0; i < 8 && DirectoryMaster.Remove<GameItem>(id); i++) { }
                    _dir.Add(id, e.Orig);
                }
                _entries.Remove(id);
            }
            _foreign = new Dictionary<string, int>();
            ModHelper.WriteModDataFileText(NightRunMod.Id, ForeignFile, "");
        }


        internal static List<string> DevForeignIds() { return new List<string>(Foreign().Keys); }
    }
}
