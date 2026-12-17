using System;

namespace NightRun.Rules
{





    public static class KeyCards
    {

        public const int Count = 5;

        public const int Slots = 12;

        public const int HackedBase = 7;
        public static bool IsHacked(int card) { return card >= HackedBase && card < HackedBase + Count; }

        public const string PassId = "nightrun.gate_pass";
        public const int PassCard = 6;
        public static readonly string[] Ids = { "cmd_keycard", "sec_keycard", "med_keycard", "eng_keycard", "ser_keycard", null, PassId, null, null, null, null, null };


        public const int PassDept = 10;

        public static bool IsGateDept(int dept) { return dept == AnyDept || dept == PassDept; }


        public const char DoorChar = 'd';


        public const int AnyDept = 9;


        public const int GateCard = 5;


        public static bool Accepts(int dept, int card)
        {
            if (dept == PassDept) return card == PassCard;
            if (IsHacked(card)) card -= HackedBase;
            else if (dept == AnyDept) return card >= 0 && card <= GateCard;
            if (dept == AnyDept) return true;
            return card >= 0 && card < Count && (card == 0 || card == dept);
        }


        public static int DeptOfTheme(string theme)
        {
            if (theme == UpperStorage.ThemeSec) return 1;
            if (theme == UpperStorage.ThemeMed) return 2;
            if (theme == UpperStorage.ThemeEng) return 3;
            if (theme == UpperStorage.ThemeSer) return 4;
            return 0;
        }


        public static int IndexOf(string itemId)
        {
            if (itemId == null) return -1;
            for (int i = 0; i < Slots; i++) if (Ids[i] == itemId) return i;
            return -1;
        }

        public static bool Any(int[] a) { if (a != null) foreach (int x in a) if (x != 0) return true; return false; }
        public static int[] Copy(int[] a) { var r = new int[Slots]; if (a != null) Array.Copy(a, r, Math.Min(a.Length, Slots)); return r; }
    }
}
