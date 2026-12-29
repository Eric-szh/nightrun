#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;

namespace NightRun.Rules
{





    public static class DefDump
    {
        public const string Mark = "规则|";

        public static readonly string[] Keys = { "crowded", "armed", "lookout", "tough", "fierce", "noinsure", "light", "armor", "meds", "wound", "fast", "first", "firepower", "expert", "master" };

        public const string AllOn = "crowded,armed,lookout,tough,fierce,noinsure,light,armor,meds,wound,fast,first,firepower,expert,master";
        public const string AllMax = "crowded:3,armed,lookout,tough:5,fierce:5,noinsure,light,armor,meds:3,wound,fast,first,firepower:2";


        public static readonly string[] Strings =
        {
            "", AllOn, AllMax, "expert,master", "master,expert", "expert", "master", "expert,tough:3", "crowded:9,tough:0,meds:x,first:3", " Tough:2,crowded,bogus,,crowded,tough:1", "x,y",
            "master,first", "tough:2,first,master", "tough,fierce,light,noinsure,firepower", "armed,armor,wound,meds:2", "lookout,noinsure,light", "lookout", "noinsure", "light", "first,crowded"
        };

        private static string J(IEnumerable<string> list) { return string.Join(",", list.ToArray()); }
        private static string Sorted(IEnumerable<string> list) { return J(list.OrderBy(x => x, StringComparer.Ordinal)); }
        private static string B(bool on) { return on ? "是" : "否"; }

        public static List<string> Challenges(RulesConfig c)
        {
            var o = new List<string>();
            foreach (string k in Keys)
            {
                Challenge.Def d = Challenge.Of(k);
                o.Add("定义|" + k + "|点=" + Challenge.Points(k, c) + "|级=" + d.MaxLevel + "|难度=" + B(d.IsDifficulty) + "|限地点=" + B(d.Restricted) + "|地点=" + (d.Sites == null ? "全部" : J(d.Sites)));
                foreach (SiteDef s in Sites.All)
                    o.Add("定义|" + k + "|" + s.Id + "|能选=" + B(Challenge.At(k, s.Id)) + "|先勾放风=" + B(Challenge.NeedsLookout(k, s.Id)));
            }
            o.Add("先后|" + J(Challenge.All.Select(d => d.Key)));
            foreach (SiteDef s in Sites.All)
            {
                o.Add("拉满|" + s.Id + "|" + Challenge.MaxPoints(s.Id, c) + "|" + Challenge.Total(AllMax.Split(','), s.Id, c));
                foreach (RunDifficulty r in new[] { RunDifficulty.Normal, RunDifficulty.Expert, RunDifficulty.Master })
                {
                    string[] on = r == RunDifficulty.Normal ? new string[0] : new[] { r == RunDifficulty.Expert ? "expert" : "master" };
                    o.Add("包|" + s.Id + "|" + r + "|" + J(Challenge.Bundle(r, s.Id).Select(kv => kv.Key + ":" + kv.Value)) + "|锁=" + J(Keys.Select(k => Challenge.LockedLevel(on, k, s.Id).ToString()))
                        + "|合计=" + Challenge.Total(on, s.Id, c));
                }
            }
            foreach (string str in Strings)
            {
                List<string> p = Challenge.Parse(str);
                o.Add("串|" + str + "|读=" + J(p) + "|老=" + J(Challenge.ParseOld(str)) + "|难度=" + Challenge.DifficultyOf(p) + "|不投保=" + B(Challenge.InsuranceBlocked(p)) + "|锁手=" + B(Challenge.LightLocks(p)));
                foreach (SiteDef s in Sites.All)
                {
                    o.Add("串|" + str + "|" + s.Id + "|算数=" + J(Challenge.Effective(p, s.Id)) + "|点=" + Challenge.Total(p, s.Id, c) + "|没打通=" + J(Challenge.Effective(p, s.Id, false)));
                    foreach (bool insured in new[] { false, true })
                        foreach (bool cleared in new[] { false, true })
                        {
                            var pick = new ChallengePick(s.Id, p, 99, false, insured, cleared, c);
                            o.Add("勾选|" + str + "|" + s.Id + "|投保=" + B(insured) + "|专家打通=" + B(cleared) + "|点得动=" + J(Keys.Where(k => pick.Usable(Challenge.Of(k)))) + "|算数=" + J(pick.Effective())
                                + "|点专家=" + J(After(s.Id, p, insured, cleared, c, "expert")) + "|点大师=" + J(After(s.Id, p, insured, cleared, c, "master")));
                        }
                    o.Add("落下|" + str + "|" + s.Id + "|" + Applied(s, p, c));
                }
            }
            return o.ConvertAll(x => Mark + x);
        }

        private static List<string> After(string site, List<string> p, bool insured, bool cleared, RulesConfig c, string key)
        {
            var pick = new ChallengePick(site, p, 99, false, insured, cleared, c);
            pick.Toggle(key);
            return pick.Entries();
        }


        private static string Applied(SiteDef s, List<string> p, RulesConfig c)
        {
            Route r = Sites.Build(s, s.Maps[0], new Rng(5), 0);
            Challenge.Apply(r, p, s, c);
            var lo = new Loadout();
            int cut = Challenge.ApplyLoadout(r, lo, c);
            return "勾=" + J(r.Challenge) + "|难度=" + r.Difficulty + "|提防=" + B(r.ChallengeWary) + "|生命=" + r.ChallengeHpPct + "|伤害=" + r.ChallengeDamagePct + "|命中=" + r.ChallengeHitBonus
                + "|回血=" + r.ChallengeHealPct + "|多走=" + r.ChallengeMoveBonus + "|先手=" + B(r.ChallengeEnemyFirst) + "|火力=" + r.ChallengeFirepower + "|身上回血=" + lo.HealPct + "|扣血=" + cut + "|血=" + lo.Hp
                + "|房间=" + string.Join(" ", r.Nodes.Select(n => n.Id + ":" + n.Extra + "/" + n.TonightExtra + "/" + n.TonightRats + "/" + n.TonightToGun + "/" + n.ChallengeArmored + "/" + (n.NoTrade ? 1 : 0)).ToArray());
        }




        public static readonly string[] AmmoIds =
        {
            "small_pistol_ammo", "small_pistol_ammo_p", "small_pistol_ammo_nl", "heavy_pistol_ammo", "heavy_pistol_ammo_p", "heavy_pistol_ammo_nl", "shotgun_ammo", "shotgun_ammo_p", "shotgun_ammo_nl",
            "nightrun.ammo_45", "nightrun.ammo_45_p", "nightrun.ammo_45_nl", "nightrun.ammo_762", "nightrun.ammo_762_p", "nightrun.ammo_762_nl", "nightrun.ammo_12g",
            "grenade_ammo", "grenade_ammo_p", "grenade_ammo_nl", "grenade_ammo_s", "nightrun.grenade_25"
        };


        public static readonly string[] PartIds =
        {
            "used_casing_22", "used_casing_10", "nightrun.used_casing_12", "nightrun.used_casing_45", "nightrun.used_casing_762",
            "casing_box_10", "casing_box_12", "nightrun.casing_box_45", "nightrun.casing_box_762",
            "nightrun.projectile_45", "nightrun.projectile_45_ap", "nightrun.projectile_45_nl", "nightrun.projectile_762", "nightrun.projectile_762_ap", "nightrun.projectile_762_nl",
            "nightrun.printer_chip_projectile_45", "nightrun.printer_chip_projectile_45_ap", "nightrun.printer_chip_projectile_45_nl", "nightrun.printer_chip_casing_45",
            "nightrun.printer_chip_projectile_762", "nightrun.printer_chip_projectile_762_ap", "nightrun.printer_chip_projectile_762_nl", "nightrun.printer_chip_casing_762",
            "nightrun.casing"
        };


        public static readonly string[] NoPriceBefore =
        {
            "nightrun.ammo_45_p", "nightrun.ammo_45_nl", "nightrun.ammo_762_p", "nightrun.ammo_762_nl", "nightrun.ammo_12g",
            "nightrun.used_casing_12", "nightrun.used_casing_45", "nightrun.used_casing_762", "nightrun.casing_box_45",
            "nightrun.projectile_45", "nightrun.projectile_45_ap", "nightrun.projectile_45_nl", "nightrun.projectile_762_ap", "nightrun.projectile_762_nl",
            "nightrun.printer_chip_projectile_45", "nightrun.printer_chip_projectile_45_ap", "nightrun.printer_chip_projectile_45_nl", "nightrun.printer_chip_casing_45",
            "nightrun.printer_chip_projectile_762", "nightrun.printer_chip_projectile_762_ap", "nightrun.printer_chip_projectile_762_nl", "nightrun.printer_chip_casing_762"
        };


        public static readonly int[] CaliberList = { 22, 10, 12, 45, 762, 25, 9, 556, 4321 };

        public static List<string> Ammo(RulesConfig c)
        {
            var o = new List<string>();
            Dictionary<string, string> kinds = RoomThemes.Get(UpperStorage.ThemeSec).ItemKind;
            SiteDef[] ammoSites = Sites.All.Where(s => SiteLoot.ClassItems(s.Id, SiteLoot.ClassAmmo) != null).ToArray();
            foreach (string id in AmmoIds.Concat(PartIds))
            {
                string kind;
                o.Add("物品|" + id + "|价=" + (Array.IndexOf(NoPriceBefore, id) >= 0 ? "原来没有" : SiteLoot.Price(id).ToString()) + "|自制=" + B(OwnGuns.Gated(id)) + "|弹药类=" + J(ammoSites.Where(s => SiteLoot.ClassItems(s.Id, SiteLoot.ClassAmmo).Contains(id)).Select(s => s.Id))
                    + "|上层区箱子=" + (kinds.TryGetValue(id, out kind) ? kind : "无"));
            }

            foreach (SiteDef s in ammoSites) o.Add("弹药类有谁|" + s.Id + "|" + Sorted(SiteLoot.ClassItems(s.Id, SiteLoot.ClassAmmo)));
            o.Add("上层区弹药箱有谁|" + Sorted(kinds.Where(kv => kv.Value == UpperStorage.KSecAmmo).Select(kv => kv.Key)));
            foreach (int cal in CaliberList) o.Add("口径|" + cal + "|旧弹壳=" + Abilities.UsedCasingFor(cal) + "|一件几发=" + Calibers.RoundsPerItem(cal, c));
            o.Add("盒装弹|" + J(SiteLoot.CartonAmmoPool));
            o.Add("榴弹组|" + J(SiteLoot.Groups[SiteLoot.Grenade25Loot]));
            foreach (string seller in new[] { SellerStock.Merc, SellerStock.Gunsmith, SellerStock.SecSurplus })
                foreach (bool permit in new[] { false, true })
                    foreach (bool own in new[] { false, true })
                    {
                        RulesConfig k = c.Clone();
                        k.OwnGuns = own;
                        o.Add("卖家|" + seller + "|许可=" + B(permit) + "|自制=" + B(own) + "|掷=" + J(SellerStock.Rolls(seller, permit, k).Select(r => r.Item + "*" + r.Rolls + "@" + r.Chance))
                            + "|保底=" + J(SellerStock.Guaranteed(seller, new[] { "revolver", "shotgun", OwnGuns.Rifle }, k).Select(g => g.Item + "*" + g.Count)));
                    }
            return o.ConvertAll(x => Mark + x);
        }
    }
}
#endif
