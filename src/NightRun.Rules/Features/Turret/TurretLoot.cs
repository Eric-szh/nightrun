using System.Collections.Generic;
using NightRunBuiltIn;

namespace NightRun.Rules
{





    public static class TurretLoot
    {

        public const string Shelf = TurretParts.TurretId;


        public const string Gun = OwnTurret.GunId, Laser = OwnTurret.LaserId, Speaker = OwnTurret.SpeakerId, Marker = OwnTurret.MarkerId, Plate = OwnTurret.PlateId, Lining = OwnTurret.LiningId,
            Capacitor = OwnTurret.CapacitorId, Charger = OwnTurret.ChargerId, Saver = OwnTurret.SaverId, Booster = OwnTurret.BoosterId, Wheel = OwnTurret.WheelId;


        public const string Inside = Gun;


        public const int ShelfPct = 15;


        internal static IEnumerable<KeyValuePair<string, int>> Prices()
        {
            yield return new KeyValuePair<string, int>(Shelf, TurretParts.TurretPrice);
            foreach (KeyValuePair<string, Dictionary<string, object>> d in OwnTurret.PartRows()) yield return new KeyValuePair<string, int>(d.Key, (int)d.Value["price"]);
        }
    }
}
