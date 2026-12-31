using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public static class Ponders
    {

        public static List<PonderDef> All { get { return ModRegistry.Listed(RegKinds.Ponders); } }





        public static List<PonderDef> For(params string[] tags)
        {
            List<PonderDef> all = All;
            var l = new List<PonderDef>();
            foreach (string tag in tags)
            {
                List<PonderDef> hit = all.FindAll(d => !l.Contains(d) && Array.Exists(d.On, on => Names(d, on, tag)));
                hit.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : all.IndexOf(a).CompareTo(all.IndexOf(b)));
                l.AddRange(hit);
            }
            return l;
        }


        private static bool Names(PonderDef d, string on, string tag)
        {
            int at = on.IndexOf(':') + 1;
            return on == tag || at > 0 && tag == on.Substring(0, at) + d.Source + ":" + on.Substring(at);
        }
    }
}
