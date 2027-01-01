using System;
using System.Collections.Generic;

namespace NightRun.Rules
{






    public enum CarryKind { None = 0, Bandage = 1, Oxymo = 2, Nudka = 3, Energy = 4, Flash = 5 }


    public static class MercZones
    {
        public const int None = 0, Lobby = 1, Med = 2, Sec = 3, Eng = 4, Ser = 5, ChaserFast = 6, ChaserSlow = 7, Gate = 8;


        public static CarryKind[] Carries(int zone)
        {
            foreach (UpperZone z in UpperZones.All) if (z.Merc == zone) return z.Carries;
            switch (zone)
            {
                case ChaserFast: return new[] { CarryKind.Energy };
                case ChaserSlow: return new[] { CarryKind.Oxymo };
                case Gate: return new[] { CarryKind.Flash, CarryKind.Bandage };
            }
            return new CarryKind[0];
        }


        public static int OfTheme(string theme) { RoomTheme t = RoomThemes.Find(theme); return t != null ? t.MercZone : None; }


        public static string ItemId(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Bandage: return "hemostatic_bandage_item";
                case CarryKind.Oxymo: return "pink_injector";
                case CarryKind.Nudka: return "nudka";
                case CarryKind.Energy: return Abilities.EnergyDrinkId;
                case CarryKind.Flash: return "flashbang_grenade";
            }
            return null;
        }


        public static string IdOf(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Bandage: return "bandage";
                case CarryKind.Oxymo: return "oxymo";
                case CarryKind.Nudka: return "nudka";
                case CarryKind.Energy: return "energy";
                case CarryKind.Flash: return "flash";
            }
            return "none";
        }
    }






    public sealed class UpperZone
    {
        public string Id;

        public int Merc;
        public CarryKind[] Carries;

        public bool Outer = true;

        public int Frame;

        public int Card;

        public float[] Base;

        public float[] Lit;
        public string[] Props;

        public string[] Furniture;

        public string[] Wall;

        public string Look { get { return "upper_" + Id; } }
        public string OuterLook { get { return Look + "_out"; } }
    }

    public static class UpperZones
    {

        public static readonly UpperZone[] All =
        {
            new UpperZone { Id = "lobby", Merc = MercZones.Lobby, Carries = new[] { CarryKind.Nudka }, Outer = false,
                Frame = 0x9680C8, Card = 0x2A2438, Base = new[] { 0.95f, 0.92f, 1.00f }, Lit = new[] { 1.10f, 1.06f, 1.12f },
                Props = new[] { "pbust", "plant" }, Furniture = new[] { "psofa", "pdesk" }, Wall = new[] { "painting", "clock" } },
            new UpperZone { Id = "med", Merc = MercZones.Med, Carries = new[] { CarryKind.Bandage, CarryKind.Oxymo },
                Frame = 0x58ACC8, Card = 0x1B282E, Base = new[] { 0.84f, 0.90f, 0.92f }, Lit = new[] { 0.97f, 1.05f, 1.08f },
                Props = new[] { "iv", "cart", "oxy", "plant" }, Wall = new[] { "aid", "xray" } },
            new UpperZone { Id = "sec", Merc = MercZones.Sec, Carries = new[] { CarryKind.Flash, CarryKind.Bandage },
                Frame = 0xC4B042, Card = 0x2C2917, Base = new[] { 0.94f, 0.87f, 0.74f }, Lit = new[] { 1.10f, 1.03f, 0.84f },
                Props = new[] { "prope", "prack" }, Furniture = new[] { "pmon" }, Wall = new[] { "monitor", "board" } },
            new UpperZone { Id = "eng", Merc = MercZones.Eng, Carries = new[] { CarryKind.Energy, CarryKind.Nudka },
                Frame = 0xE28430, Card = 0x342315, Base = new[] { 0.97f, 0.85f, 0.72f }, Lit = new[] { 1.13f, 0.99f, 0.80f },
                Props = new[] { "pspool", "ptool", "pgen" }, Wall = new[] { "fuse", "tools" } },
            new UpperZone { Id = "ser", Merc = MercZones.Ser, Carries = new[] { CarryKind.Nudka, CarryKind.Energy },
                Frame = 0xCE5876, Card = 0x301F21, Base = new[] { 0.92f, 0.87f, 0.81f }, Lit = new[] { 1.07f, 1.03f, 0.93f },
                Props = new[] { "pdrink", "plamp" }, Furniture = new[] { "pchair" }, Wall = new[] { "shelf", "neon" } },
        };


        public static UpperZone OfLook(string look)
        {
            foreach (UpperZone z in All) if (look == z.Look || z.Outer && look == z.OuterLook) return z;
            return null;
        }


        public static UpperZone Drawn(string look) { return OfLook(look) ?? All[0]; }


        public static string[] Looks()
        {
            var r = new List<string>();
            foreach (UpperZone z in All)
            {
                if (z.Outer) r.Add(z.OuterLook);
                r.Add(z.Look);
            }
            return r.ToArray();
        }
    }
}
