using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class GameBridge
    {

        private const int AmmoNameMax = 2;

        private static readonly List<ForeignGunCache.AmmoName> _modAmmo = new List<ForeignGunCache.AmmoName>();
        private static bool _modAmmoKnown;

        private static void SetModAmmo(List<ForeignGunCache.AmmoName> rows, bool complete)
        {
            _modAmmo.Clear();
            if (rows != null) _modAmmo.AddRange(rows);
            _modAmmoKnown = complete;
        }


        internal static string AmmoNamesOf(int caliber)
        {
            if (caliber <= 0) return null;
            if (Calibers.EatsCells(caliber)) return CellName(0);
            string stock = StockAmmoName(caliber);
            List<string> mods = ModAmmoNames(caliber);


            AmmoDef own = AmmoDefs.Stock(caliber, AmmoKind.Standard);
            if (own != null && own.Gated && mods.Count > 0)
            {
                if (stock != null && (RunSession.Config ?? DefaultCfg).OwnGuns && !mods.Contains(stock)) mods.Insert(0, stock);
            }
            else if (stock != null) return stock;
            if (mods.Count > 0)
            {
                string text = string.Join(Loc.T("nightrun.tip.ammo_join"), mods.GetRange(0, Math.Min(AmmoNameMax, mods.Count)).ToArray());
                return mods.Count > AmmoNameMax ? Loc.T("nightrun.tip.ammo_more", text) : text;
            }
            return _modAmmoKnown ? "" : null;
        }


        internal static List<string> DevAmmoIdsOf(int caliber)
        {
            var ids = new List<string>();
            AmmoDef d = AmmoDefs.Stock(caliber, AmmoKind.Standard);
            if (d != null) ids.Add(d.Id);
            foreach (ForeignGunCache.AmmoName a in _modAmmo) if (a.Caliber == caliber && a.Standard && !ids.Contains(a.Id)) ids.Add(a.Id);
            return ids;
        }


        private static string StockAmmoName(int caliber)
        {
            AmmoDef d = AmmoDefs.Stock(caliber, AmmoKind.Standard);
            if (d == null) return null;
            if (d.Make != null) return Loc.T(d.Make.Text + "_name");
            try
            {
                string name = GameText.OrDefault("Item", "item_" + d.Id + "_name", "");
                if (!string.IsNullOrEmpty(name)) return name;
            }
            catch (Exception) { }
            return null;
        }


        private static List<string> ModAmmoNames(int caliber)
        {
            var std = new List<string>();
            var other = new List<string>();
            foreach (ForeignGunCache.AmmoName a in _modAmmo)
            {
                if (a.Caliber != caliber) continue;
                List<string> into = a.Standard ? std : other;
                if (!into.Contains(a.Name)) into.Add(a.Name);
            }
            return std.Count > 0 ? std : other;
        }
    }
}
