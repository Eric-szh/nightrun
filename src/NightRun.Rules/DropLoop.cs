using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public static class DropLoop
    {




        public static List<T> All<T>(IReadOnlyList<T> items, Action<T> before, Action<T> destroy, Action<T> done, Action<T, Exception> failed) where T : class
        {
            var left = new List<T>();
            foreach (T item in items)
            {
                if (item == null) continue;
                try
                {
                    if (before != null) before(item);
                    destroy(item);
                    if (done != null) done(item);
                }
                catch (Exception e)
                {
                    left.Add(item);
                    if (failed != null) failed(item, e);
                }
            }
            return left;
        }
    }
}
