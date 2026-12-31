using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public sealed class HoldPoints
    {
        public double[] Grip, Fore, Butt, Muzzle;
        public int? Length;

        internal static object Read(object v, Action<string> why)
        {
            var row = v as Dictionary<string, object>;
            if (row == null) { why("要一张表（Dictionary<string, object>）"); return null; }
            var h = new HoldPoints();
            foreach (KeyValuePair<string, object> kv in row)
            {
                string bad = kv.Key == "grip" ? Point(kv.Value, a => h.Grip = a) : kv.Key == "fore" ? Point(kv.Value, a => h.Fore = a)
                    : kv.Key == "butt" ? Point(kv.Value, a => h.Butt = a) : kv.Key == "muzzle" ? Point(kv.Value, a => h.Muzzle = a)
                    : kv.Key == "length" ? FieldRead.Int(kv.Value, 8, 48, n => h.Length = n) : "没有这一样";
                if (bad != null) why("hold 的 " + kv.Key + "：" + bad + "，照自动取的");
            }
            return h;
        }

        private static string Point(object v, Action<double[]> put) { return FigureRead.Nums(v, 2, 2, put); }
    }
}
