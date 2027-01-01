namespace NightRun.Rules
{








    public static class Rubble
    {
        public const string Flashlight = "flashlight";


        public static readonly string[] Tools = { "welder", "crowbar", "wire_cutter" };


        public static string Reward(string tool)
        {
            switch (tool)
            {
                case "crowbar": return "common_electronic";
                case "wire_cutter": return "wire";
                case "welder": return SiteLoot.ScrapId;
                default: return null;
            }
        }

        public static string ToolName(string tool)
        {
            switch (tool)
            {
                case "crowbar": return Loc.T("nightrun.term.tool_crowbar");
                case "wire_cutter": return Loc.T("nightrun.term.tool_wire_cutter");
                case "welder": return Loc.T("nightrun.term.tool_welder");
                default: return tool;
            }
        }

        public static int BreakChance(string tool, RulesConfig c)
        {
            switch (tool)
            {
                case "crowbar": return c.RubbleBreakCrowbar;
                case "wire_cutter": return c.RubbleBreakWireCutter;
                case "welder": return c.RubbleBreakWelder;
                default: return 100;
            }
        }

        public static int MinorChance(bool flashlight, RulesConfig c) { return flashlight ? c.RubbleMinorChance / 2 : c.RubbleMinorChance; }
        public static int MajorChance(bool flashlight, RulesConfig c) { return flashlight ? c.RubbleMajorChance / 2 : c.RubbleMajorChance; }


        public static int Crawl(Rng rng, bool flashlight, RulesConfig c)
        {
            if (rng.Percent(MajorChance(flashlight, c))) return 2;
            if (rng.Percent(MinorChance(flashlight, c))) return 1;
            return 0;
        }


        public static void ApplyInjury(Loadout s, int injury, RulesConfig c)
        {
            if (injury <= 0) return;
            int hp = s.Hp < 0 ? c.PlayerMaxHp : s.Hp;
            int dmg = injury == 2 ? c.RubbleMajorDamage : c.RubbleMinorDamage;
            s.Hp = System.Math.Max(System.Math.Min(hp, c.NeedsHpFloor), hp - dmg);
            if (injury == 2) { s.HeavyInjury = true; s.States.Put(new BleedState(true, c.BleedTurns)); }
            else s.LightInjury = true;
        }
    }
}
