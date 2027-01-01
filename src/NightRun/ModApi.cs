using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class ModApi
    {

        public const string AddOnAuthors = "做附属模组先看《附属模组指南》：首页 https://nightrun-wiki.pages.dev/%E6%9E%AA%E6%A2%B0%E6%A8%A1%E7%BB%84%E5%85%BC%E5%AE%B9%E6%8C%87%E5%8D%97 ，全本 https://nightrun-wiki.pages.dev/%E9%99%84%E5%B1%9E%E6%A8%A1%E7%BB%84%E6%8C%87%E5%8D%97.md ，索引 https://nightrun-wiki.pages.dev/llms.txt 。用 ModHelper.Lookup 登记，指南里写到的名字以后不改；引用 NightRun.dll 或给长夜的方法打补丁，长夜一更新就可能失效；要的功能没有，到这一页申请 https://nightrun-wiki.pages.dev/%E9%99%84%E5%B1%9E%E6%A8%A1%E7%BB%84%E6%8C%87%E5%8D%97/%E7%89%88%E6%9C%AC%E5%92%8C%E7%94%B3%E8%AF%B7%E6%8E%A5%E5%8F%A3 。 / Writing an add-on? Read the Add-on Guide first: home https://nightrun-wiki.pages.dev/en/Gun_Mod_Compatibility_Guide , one file https://nightrun-wiki.pages.dev/en/Add-on_Guide.md , index https://nightrun-wiki.pages.dev/llms.txt . Register through ModHelper.Lookup; the names in the guide will not change. A reference to NightRun.dll or a patch on The Long Night's methods may break in the next update. Missing something? Ask here: https://nightrun-wiki.pages.dev/en/Add-on_Guide/Versions_and_Requests";

        public const string Id = "nightrun";

        public const int ApiVersion = 20;

        public static void Expose()
        {
            ModHelper.Expose(Id, "api_version", new Func<int>(() => ApiVersion));
            PocketEye.Host = RunSession.ReadPockets;
            Purse.Host = () => PlayerStore.Instance.GetCash();
            ModHelper.Expose(Id, "in_run", new Func<bool>(() => RunSession.Active));
            ModHelper.Expose(Id, "in_battle", new Func<bool>(() => RunSession.Active && RunSession.Current != null));
            ModHelper.Expose(Id, "is_gun", new Func<GameItem, bool>(IsGun));
            ModHelper.Expose(Id, "gun_stats", new Func<GameItem, Dictionary<string, object>>(GunStats));
            ModHelper.Expose(Id, "item_tooltip", new Func<GameItem, string>(Tooltip));
            ModHelper.Expose(Id, "gun_changed", new Action<GameItem>(GunChanged));
            ModHelper.Expose(Id, "weapon_kills", new Func<GameItem, int>(item => { try { return WeaponKills.Of(item); } catch (Exception e) { Once("weapon_kills", e); return 0; } }));

            ModHelper.Expose(Id, "register_keepsake", new Action<string, string, Func<GameItem, bool>>((source, name, keep) =>
                ModRegistry.Keepsake(source, name, keep == null ? (Func<object, bool>)null : item => keep((GameItem)item))));

            ModHelper.Expose(Id, "register_carried_grid", new Action<string, string, Func<GameInventory[]>>(ModRegistry.CarriedGrid));
            ModHelper.Expose(Id, "gear_item", new Func<string, GameItem>(GearWindow.InRole));

            ModHelper.Expose(Id, "traits_of", new Func<GameItem, string[]>(item => RatTraits.Of(item).ConvertAll(t => t.Id).ToArray()));
            ModHelper.Expose(Id, "set_traits", new Action<GameItem, string[]>(RatTraits.Set));
            ExposeGuns();
            ExposeSites();
            ProbeLog.Line("[接口] 给别的 mod 的公开接口已挂上（版本 " + ApiVersion + "）");
            if (GunApi.Closed.Length > 0) ProbeLog.Line("[接口] 还在试用、这一版没开放的：" + string.Join("、", GunApi.Closed));
            ProbeLog.Line(AddOnAuthors);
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


        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, object> _prizeTold = new System.Runtime.CompilerServices.ConditionalWeakTable<object, object>();


        public static void BossPrize(object chest, string location, int gate, string item)
        {
            object told;
            if (chest == null || _prizeTold.TryGetValue(chest, out told)) return;
            _prizeTold.Add(chest, chest);
            Send("boss_prize", new Dictionary<string, object> { { "location", location }, { "gate", gate }, { "item", item } });
        }

        private static readonly HashSet<string> _logged = new HashSet<string>();
        private static void Once(string what, Exception e)
        {
            if (!_logged.Add(what)) return;
            ProbeLog.Line("!! [接口] " + what + " 出错（只记这一次）：" + e);
        }
    }
}
