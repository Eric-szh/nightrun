using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static class LuckFile
    {
        private const string File = "luck.txt";

        private static string SlotKey()
        {
            int slot = -1;
            try { if (PlayerStore.Instance != null) slot = PlayerStore.Instance.saveSlotId; } catch (Exception) { }
            return "slot" + slot;
        }

        private static Dictionary<string, string> ReadAll()
        {
            var d = new Dictionary<string, string>();
            if (!ModHelper.ModDataFileExists(NightRunMod.Id, File)) return d;
            string text = ModHelper.ReadModDataFileText(NightRunMod.Id, File) ?? "";
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                d[line.Substring(0, eq)] = line.Substring(eq + 1);
            }
            return d;
        }


        public static LootLuck Load(bool dev)
        {
            if (dev) return new LootLuck();
            try
            {
                string v;
                LootLuck l = ReadAll().TryGetValue(SlotKey(), out v) ? LootLuck.Parse(v) : new LootLuck();
                ProbeLog.Line("[掉落] 读 " + File + "（" + SlotKey() + "）：连续 " + l.DryTrips + " 趟没见过抢手货，抢手货倍数 " + l.LuckPct + "%");
                return l;
            }
            catch (Exception e)
            {
                ProbeLog.Line("!! [掉落] 读 " + File + " 失败：" + e.GetType().Name + ": " + e.Message);
                return new LootLuck();
            }
        }

        public static void Save(LootLuck l, bool dev)
        {
            if (l == null) return;
            if (dev)
            {
                ProbeLog.Line("[掉落] 开发用的这一趟不写 " + File + "（算出来是 " + l.Encode() + "）");
                return;
            }
            try
            {
                Dictionary<string, string> d = ReadAll();
                d[SlotKey()] = l.Encode();
                var sb = new System.Text.StringBuilder();
                foreach (KeyValuePair<string, string> kv in d) sb.Append(kv.Key).Append('=').Append(kv.Value).Append('\n');
                string text = sb.ToString();
                ModHelper.WriteModDataFileText(NightRunMod.Id, File, text);
                ProbeLog.Line("[掉落] 写 " + File + "（" + SlotKey() + "）：" + l.Encode());
            }
            catch (Exception e) { ProbeLog.Line("!! [掉落] 写 " + File + " 失败：" + e.GetType().Name + ": " + e.Message); }
        }
    }
}
