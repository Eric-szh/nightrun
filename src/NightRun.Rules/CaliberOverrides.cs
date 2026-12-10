using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public sealed class CaliberOverrides
    {
        public readonly Dictionary<string, int> ById = new Dictionary<string, int>(StringComparer.Ordinal);
        public readonly Dictionary<int, int> ByCaliber = new Dictionary<int, int>();

        public readonly List<string> Bad = new List<string>();

        public static readonly CaliberOverrides Empty = new CaliberOverrides();

        public bool IsEmpty { get { return ById.Count == 0 && ByCaliber.Count == 0; } }

        public static CaliberOverrides Parse(string text)
        {
            var o = new CaliberOverrides();
            if (string.IsNullOrEmpty(text)) return o;
            string[] parts = text.Split(new[] { ',', '，', ';', '；', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in parts)
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                int eq = p.IndexOf('=');
                if (eq < 0) eq = p.IndexOf('＝');
                if (eq <= 0 || eq == p.Length - 1) { o.Bad.Add(p); continue; }
                string left = p.Substring(0, eq).Trim(), right = p.Substring(eq + 1).Trim();
                int to;
                if (left.Length == 0 || !int.TryParse(right, out to) || to <= 0 || to >= AmmoKeys.Stride) { o.Bad.Add(p); continue; }
                int fromCal;
                if (int.TryParse(left, out fromCal))
                {
                    if (fromCal <= 0) { o.Bad.Add(p); continue; }
                    o.ByCaliber[fromCal] = to;
                }
                else o.ById[left] = to;
            }
            return o;
        }


        public int Apply(string gunId, int caliber)
        {
            int to;
            if (gunId != null && ById.TryGetValue(gunId, out to)) return to;
            if (ByCaliber.TryGetValue(caliber, out to)) return to;
            return caliber;
        }
    }
}
