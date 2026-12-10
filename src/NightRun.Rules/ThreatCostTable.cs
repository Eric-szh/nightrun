

namespace NightRun.Rules
{

    public static class ThreatCostTable
    {

        public static ushort[] Of(string key)
        {
            switch (key)
            {
                case "rat": return new ushort[] { 11, 13, 9, 13, 9, 12, 24, 13, 14, 11 };
                case "rat_meat": return new ushort[] { 309, 300, 276, 305, 295, 304, 286, 323, 307, 296 };
                case "scavenger": return new ushort[] { 38, 38, 37, 36, 36, 41, 49, 30, 30, 32 };
                case "raider_pipe": return new ushort[] { 71, 73, 71, 72, 71, 72, 78, 72, 101, 67 };
                case "raider_crowbar": return new ushort[] { 73, 75, 74, 74, 74, 75, 81, 74, 103, 69 };
                case "raider_hatchet": return new ushort[] { 102, 111, 104, 108, 105, 107, 122, 104, 147, 98 };
                case "camp_boss": return new ushort[] { 822, 823, 812, 818, 800, 778, 872, 843, 822, 811 };
                case "thief_pipe": return new ushort[] { 84, 86, 75, 35, 34, 60, 60, 41, 41, 24 };
                case "thief_knife": return new ushort[] { 118, 120, 114, 38, 35, 66, 66, 49, 49, 31 };
                case "thug_pipe": return new ushort[] { 198, 200, 222, 205, 208, 227, 246, 204, 378, 182 };
                case "thug_knife": return new ushort[] { 296, 289, 312, 263, 271, 265, 368, 265, 493, 249 };
                case "cartel_melee": return new ushort[] { 61, 54, 55, 51, 107, 74, 110, 36, 36, 36 };
                case "ledger_boss": return new ushort[] { 509, 636, 524, 578, 561, 613, 603, 1373, 965, 993 };
                case "thief_gun:printed_gun": return new ushort[] { 107, 105, 105, 104, 161, 161, 142, 123, 146, 147 };
                case "cartel_gun:printed_gun": return new ushort[] { 150, 151, 150, 148, 203, 203, 173, 211, 216, 236 };
                case "thief_gun:handmade_pistol": return new ushort[] { 129, 126, 129, 128, 194, 199, 159, 159, 185, 178 };
                case "cartel_gun:handmade_pistol": return new ushort[] { 202, 201, 204, 206, 274, 286, 225, 282, 279, 317 };
                case "thief_gun:heavy_handmade_pistol": return new ushort[] { 175, 177, 182, 179, 175, 177, 287, 269, 234, 204 };
                case "cartel_gun:heavy_handmade_pistol": return new ushort[] { 283, 288, 287, 292, 304, 303, 418, 452, 402, 390 };
                case "thief_gun:glock_receiver": return new ushort[] { 202, 205, 212, 216, 208, 213, 351, 323, 275, 231 };
                case "cartel_gun:glock_receiver": return new ushort[] { 355, 355, 361, 367, 374, 367, 519, 555, 476, 466 };
                case "thief_gun:smg": return new ushort[] { 210, 218, 188, 189, 181, 178, 600, 471, 364, 282 };
                case "cartel_gun:smg": return new ushort[] { 678, 661, 632, 629, 592, 589, 970, 922, 823, 919 };
                case "thief_gun:shotgun": return new ushort[] { 501, 514, 500, 391, 392, 350, 409, 290, 765, 165 };
                case "cartel_gun:shotgun": return new ushort[] { 510, 500, 533, 439, 531, 524, 450, 445, 888, 386 };
                case "thief_gun:revolver": return new ushort[] { 242, 246, 248, 252, 246, 259, 439, 388, 339, 312 };
                case "cartel_gun:revolver": return new ushort[] { 456, 457, 458, 457, 479, 474, 665, 684, 625, 587 };
                default: return null;
            }
        }


        public static ushort[] Crowd() { return new ushort[] { 100, 110, 120, 130, 180, 205 }; }
        public static ushort[] RatCrowd() { return new ushort[] { 100, 320, 350, 410, 510, 580, 645, 680, 705, 750, 785, 940 }; }
    }
}
