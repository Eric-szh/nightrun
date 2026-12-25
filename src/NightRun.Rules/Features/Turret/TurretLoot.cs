using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class TurretLoot
    {

        public const string Shelf = TurretParts.TurretId;

        public static readonly string Gun = Id(TurretPartKind.Gun), Laser = Id(TurretPartKind.Laser), Speaker = Id(TurretPartKind.Speaker), Marker = Id(TurretPartKind.Marker),
            Plate = Id(TurretPartKind.Plate), Lining = Id(TurretPartKind.Lining),
            Capacitor = Id(TurretPartKind.Capacitor), Charger = Id(TurretPartKind.Charger), Saver = Id(TurretPartKind.Saver), Booster = Id(TurretPartKind.Booster);


        public static string Inside { get { return Gun; } }


        public const int ShelfPct = 15;

        private static string Id(TurretPartKind kind) { return TurretParts.Of(kind).Id; }


        internal static IEnumerable<KeyValuePair<string, int>> Prices()
        {
            yield return new KeyValuePair<string, int>(Shelf, TurretParts.TurretPrice);
            foreach (TurretPartDef d in TurretParts.All) yield return new KeyValuePair<string, int>(d.Id, d.Price);
        }
    }
}
