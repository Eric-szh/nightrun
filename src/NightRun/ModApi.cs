using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class ModApi
    {
        public const string Id = "nightrun";

        public const int ApiVersion = 3;

        public static void Expose()
        {
            ModHelper.Expose(Id, "api_version", new Func<int>(() => ApiVersion));
            ModHelper.Expose(Id, "in_run", new Func<bool>(() => RunSession.Active));
            ModHelper.Expose(Id, "in_battle", new Func<bool>(() => RunSession.Active && RunSession.Current != null));
            ModHelper.Expose(Id, "is_gun", new Func<GameItem, bool>(IsGun));
            ModHelper.Expose(Id, "gun_stats", new Func<GameItem, Dictionary<string, object>>(GunStats));
            ModHelper.Expose(Id, "item_tooltip", new Func<GameItem, string>(Tooltip));
            ModHelper.Expose(Id, "gun_changed", new Action<GameItem>(GunChanged));
            ModHelper.Expose(Id, "weapon_kills", new Func<GameItem, int>(item => { try { return WeaponKills.Of(item); } catch (Exception e) { Once("weapon_kills", e); return 0; } }));
            ExposeGuns();
            ExposeSites();
            ProbeLog.Line("[接口] 给别的 mod 的公开接口已挂上（版本 " + ApiVersion + "）");
        }

        private static bool IsGun(GameItem item)
        {
            try { return item != null && GameBridge.IsGunItem(item); }
            catch (Exception e) { Once("is_gun", e); return false; }
        }





        private static Dictionary<string, object> GunStats(GameItem item)
        {
            try
            {
                if (item == null) return null;
                WeaponSpec w = GameBridge.GunSpec(item, RunSession.Config);
                if (w == null) return null;
                int[] s = GameBridge.NightStats(item, RunSession.Config);
                return new Dictionary<string, object>
                {
                    { "kind", w.Kind.ToString() },
                    { "caliber", w.Caliber },
                    { "two_handed", w.TwoHanded },
                    { "long", w.Long },
                    { "bulk", w.Bulk },
                    { "shots", w.ShotsPerAction },
                    { "pellets", w.Pellets },
                    { "damage", w.Shotgun ? Weapons.PelletDamageOf(RunSession.Config, w) : w.Grenade ? DamageCalc.Of(w.Damage).Pct(w.DamagePctOf(RunSession.Config)).Ceil() : w.Damage },
                    { "hit", Battle.ShownHit(RunSession.Config, w) },
                    { "magazine", w.Magazine },
                    { "noise", w.Noise },
                    { "range", w.RangeMax },
                    { "falloff", w.FalloffPerCell },
                    { "jam_permille", w.JamPermille },
                    { "reload_cost", w.ReloadCost },
                    { "free_aims", w.FreeAims },
                    { "suppressed", w.Suppressed },
                    { "care", w.Care },
                    { "caliber_unadapted", w.CaliberUnadapted },

                    { "shot_ap", w.ShotApOf(RunSession.Config) },
                    { "single_ap", w.SingleApOf(RunSession.Config) },
                    { "modes", w.ModesList().ConvertAll(m => FireModes.IdOf(m)).ToArray() },
                    { "suppresses", w.SuppressesOf(RunSession.Config) },
                    { "overflow_pct", Weapons.OverflowPct(RunSession.Config, w) },
                    { "overflow_unaimed", w.OverflowUnaimedOf(RunSession.Config) },
                    { "bolt_ap", w.BoltCost },
                    { "cells", w.Cell },
                    { "cell_per_shot", w.CellPerShot },
                    { "care_loss", Weapons.CareLossPerShot(w, RunSession.Config) },
                    { "kills", WeaponKills.Of(item) },

                    { "firepower", s[GunMods.Fp] },
                    { "accuracy", s[GunMods.Acc] },
                    { "recoil", s[GunMods.Rec] },
                    { "reliability", s[GunMods.Rel] },
                    { "ergonomics", s[GunMods.Ergo] },
                    { "style", s[GunMods.Style] },
                };
            }
            catch (Exception e) { Once("gun_stats", e); return null; }
        }


        private static string Tooltip(GameItem item)
        {
            try
            {
                if (item == null) return "";

                string raw = System.Text.RegularExpressions.Regex.Replace(GameBridge.DevTooltipText(item, false), "<[^>]*>", "");
                var lines = new List<string>();
                foreach (string l in raw.Split('\n')) { string t = l.Trim(); if (t.Length > 0) lines.Add(t); }
                return string.Join("\n", lines.ToArray());
            }
            catch (Exception e) { Once("item_tooltip", e); return ""; }
        }





        private static void GunChanged(GameItem item)
        {
            try
            {
                if (item == null) return;
                if (RunSession.Active) RunSession.RefreshGun(item);
                GunPanel.DevScanNow();
            }
            catch (Exception e) { Once("gun_changed", e); }
        }


        public static void Send(string channel, Dictionary<string, object> payload)
        {
            try { ModHelper.SendMessage(Id, channel, payload); }
            catch (Exception e) { Once("send " + channel, e); }
        }

        private static readonly HashSet<string> _logged = new HashSet<string>();
        private static void Once(string what, Exception e)
        {
            if (!_logged.Add(what)) return;
            ProbeLog.Line("!! [接口] " + what + " 出错（只记这一次）：" + e);
        }
    }
}
