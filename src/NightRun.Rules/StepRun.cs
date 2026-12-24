using System;
using System.Collections.Generic;

namespace NightRun.Rules
{

    public struct Step<T>
    {
        public T Do;
        public string Guard;
        public Step(T d, string guard) { Do = d; Guard = guard; }
    }






    public static class StepRun
    {

        public static bool Go<T>(IReadOnlyList<Step<T>> steps, Func<T, bool> doIt, Action<string, Action> tryIt, Action<T> done)
        {
            if (steps == null) throw new ArgumentNullException("steps");
            if (doIt == null) throw new ArgumentNullException("doIt");
            for (int i = 0; i < steps.Count; i++)
            {
                Step<T> s = steps[i];
                bool go = true;
                if (s.Guard != null)
                {
                    if (tryIt == null) throw new ArgumentNullException("tryIt");

                    tryIt(s.Guard, () => go = doIt(s.Do));
                }
                else go = doIt(s.Do);
                if (done != null) done(s.Do);
                if (!go) return false;
            }
            return true;
        }
    }
}
