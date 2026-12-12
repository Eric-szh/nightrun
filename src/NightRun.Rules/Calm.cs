using System;

namespace NightRun.Rules
{




    public static class Calm
    {

        public static int Steps(int stored, int lastBuyDay, int today, RulesConfig c)
        {
            int passed = today > lastBuyDay ? today - lastBuyDay : 0;
            int now = stored - (c.CalmMarkupDecayDays > 0 ? passed / c.CalmMarkupDecayDays : 0);
            return now < 0 ? 0 : now;
        }


        public static int Price(int steps, bool locked, RulesConfig c)
        {
            double p = c.CalmBaseCost;
            for (int i = 0; i < steps && p < 1000000; i++) p = p * c.CalmStepPct / 100.0;
            if (locked) p = p * c.CalmLockedPct / 100.0;
            return (int)Math.Round(p / 5.0, MidpointRounding.AwayFromZero) * 5;
        }

        public static bool Locked(int storedDay, int today) { return storedDay > today; }





        public static void Apply(int stored, int storedDay, int today, RulesConfig c, out int newStored, out int newDay)
        {
            newStored = stored;
            newDay = storedDay;
            int now = Economy.CurrentAlert(stored, storedDay, today, c);
            if (now <= 0) return;
            if (Locked(storedDay, today)) { newStored = now - 1; newDay = today; }
            else newStored = Math.Min(stored, c.AlertMax) - 1;
        }
    }
}
