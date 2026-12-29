using System.Collections.Generic;
using System.Globalization;

namespace NightRun.Rules
{

    public sealed class ScheduleNight
    {
        public int Day;
        public List<string> Pool = new List<string>();
        public List<string> Open = new List<string>();
        public bool Edited;
    }





    public static class Schedule
    {
        public const int Nights = 5;


        public static List<ScheduleNight> Roll(IList<ScheduleNight> table, int today, IList<string> openIds, int count, int save = 0)
        {
            var result = new List<ScheduleNight>();
            for (int day = today; day < today + Nights; day++)
            {
                ScheduleNight old = null;
                if (table != null)
                    foreach (ScheduleNight n in table) if (n.Day == day) { old = n; break; }

                if (old != null && (old.Edited ? old.Open.Exists(openIds.Contains) : SameSet(old.Pool, openIds))) { result.Add(old); continue; }
                result.Add(new ScheduleNight { Day = day, Pool = new List<string>(openIds), Open = Tonight.DrawSites(openIds, day, count, save) });
            }
            return result;
        }

        private static bool SameSet(IList<string> a, IList<string> b)
        {
            if (a.Count != b.Count) return false;
            foreach (string s in b) if (!a.Contains(s)) return false;
            return true;
        }


        public static string Format(IList<ScheduleNight> table)
        {
            var parts = new List<string>();
            foreach (ScheduleNight n in table)
                parts.Add(n.Day.ToString(CultureInfo.InvariantCulture) + "|" + string.Join(",", n.Pool.ToArray()) + "|"
                    + string.Join(",", n.Open.ToArray()) + "|" + (n.Edited ? "1" : "0"));
            return string.Join(";", parts.ToArray());
        }


        public static List<ScheduleNight> Parse(string text)
        {
            var table = new List<ScheduleNight>();
            if (string.IsNullOrEmpty(text)) return table;
            foreach (string part in text.Split(';'))
            {
                string[] f = part.Split('|');
                int day;
                if (f.Length != 4 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out day)) continue;
                table.Add(new ScheduleNight { Day = day, Pool = Ids(f[1]), Open = Ids(f[2]), Edited = f[3] == "1" });
            }
            return table;
        }

        private static List<string> Ids(string s)
        {
            var list = new List<string>();
            foreach (string id in s.Split(',')) if (id.Length > 0) list.Add(Sites.NowId(id));
            return list;
        }
    }
}
