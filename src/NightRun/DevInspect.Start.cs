#if !NR_RELEASE

using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using NightRunShared;

namespace NightRun
{






    internal static partial class DevInspect
    {

        internal static void DevShotNow(string name)
        {
            _seq++;
            Cue("shot", _seq.ToString("000") + "_" + name);
        }

        private static void AddNewGameSteps(string suite)
        {
            _room = "newgame";
            KeepAfterLeave = true;
            _steps.Add(new Step
            {
                Slug = "newgame-home", Name = "出门到过夜行地点了，回店", Shot = false, Pause = 4f,
                Stage = () => { if (RunSession.Active) ModHelper.ReturnFromAfterhour(false); return true; }
            });
            if (suite == "newgame-vanilla")
            {
                MCheck("newgame-vanilla", "撤下两个开局后开的原版学徒局", NewGameVanillaCheck);
                return;
            }
            MCheck("newgame-check", "开局的东西、钱、房租、声望、许可证", NewGameCheck, 2f);
            if (suite != "newgame-reload") MCheck("newgame-save", "存盘", () =>
            {
                bool ok;
                string s = GameCmds.SaveGame(() => "", t => ProbeLog.Line("[巡检·开局] " + t), out ok);
                return (ok ? "对：" : "不对：") + s;
            }, 2f);
        }

        private static string NewGameVanillaCheck()
        {
            PlayerStore ps = PlayerStore.Instance;
            int ours = StartingScenario.GetAll().ToArray().Count(x => x.id != null && x.id.StartsWith("nightrun."));
            StartScenarios.Register();
            int back = StartingScenario.GetAll().ToArray().Count(x => x.id != null && x.id.StartsWith("nightrun."));
            bool ok = ps.startType == NewGameData.StartType.APPRENTICE && ours == 0 && back == 2;
            return (ok ? "对：" : "不对：") + "开局 " + ps.startType + "，撤下后名单里长夜的开局 " + ours + " 个，登记回来 " + back + " 个，现金 " + ps.playerCash + "，房租 " + ps.rentValue;
        }

        private static string NewGameCheck()
        {
            PlayerStore ps = PlayerStore.Instance;
            var items = EmporiumEntry.Instance.GetAllItems().ToArray().Where(x => x != null).ToList();
            bool officer = ps.startScenarioId == "nightrun.start_officer";
            var bad = new List<string>();
            var want = officer
                ? new Dictionary<string, int> { { "glock_receiver", 1 }, { "heavy_pistol_ammo_nl", 3 }, { "mag_10mm", 2 }, { "stun_baton", 1 }, { ArmorDefs.Vest, 1 }, { ArmorDefs.PlateLight, 1 },
                    { "flashlight", 1 }, { "hemostatic_bandage_item", 2 }, { "bottled_water", 3 }, { "permit_gun_1", 1 } }
                : new Dictionary<string, int> { { "handmade_pistol", 1 }, { "small_pistol_ammo", 3 }, { "mag_22", 2 }, { "combat_knife", 1 }, { "backpack_medium", 1 }, { "flashlight", 1 },
                    { "hemostatic_bandage_item", 3 }, { "smelling_salt", 1 }, { "bottled_water", 3 } };
            var got = new List<string>();
            foreach (var kv in want)
            {
                var found = items.Where(x => x.identifier == kv.Key).ToList();
                int n = found.Sum(x => Math.Max(1, x.unitCount));
                got.Add(kv.Key + " " + found.Count + " 件/" + n);

                int have = kv.Key.Contains("ammo") ? found.Count : n;
                if (have < kv.Value) bad.Add(kv.Key + " 要 " + kv.Value + " 有 " + have);
            }
            foreach (GameItem b in items.Where(x => x.identifier == "bottled_water"))
            {
                int ml = Provisions.Ml(b);
                got.Add("水 " + ml + " 毫升");
                if (ml != 750) bad.Add("水瓶 " + ml + " 毫升");
            }
            if (officer)
            {
                GameItem baton = items.FirstOrDefault(x => x.identifier == "stun_baton");
                GameItem cell = baton != null ? GameBridge.CellIn(baton) : null;
                CellCharge c = GameBridge.ChargeOf(cell, RunSession.DevCfg);
                got.Add("警棍电池 " + (cell != null ? cell.identifier + " 电量 " + c.Energy + "/" + c.MaxEnergy : "没插"));
                if (cell == null || c.Energy <= 0 || c.Energy != c.MaxEnergy) bad.Add("警棍电池没装满");
                foreach (string id in new[] { ArmorDefs.Vest, ArmorDefs.PlateLight })
                {
                    GameItem a = items.FirstOrDefault(x => x.identifier == id);
                    if (a == null) continue;
                    int now = a.ReadTagInt(ArmorHelper.CURRENT_ARMOR_VALUE), max = a.ReadTagInt(ArmorHelper.CURRENT_MAX_ARMOR_VALUE);
                    got.Add(id + " 甲值 " + now + "/" + max + " 价 " + a.unitValue);
                    if (now != max / 2) bad.Add(id + " 耐久不是一半");
                }
            }
            StoreReputation sec = StoreReputation.GetStoreReputation(StoreReputation.FACTION_SECURITY);
            StoreReputation bm = StoreReputation.GetStoreReputation(StoreReputation.FACTION_BLACK_MARKET);
            NetworkUpgrade permit = ps.networkUpgrade["GUN_PERMIT_I"];
            int wantSec = officer ? 25 : 0, wantBm = officer ? -25 : 0;
            if (sec == null || sec.GetReputation() != wantSec) bad.Add("治安部声望应是 " + wantSec);
            if (bm == null || bm.GetReputation() != wantBm) bad.Add("黑市声望应是 " + wantBm);
            if (ps.playerCash != (officer ? 600 : 400)) bad.Add("现金不对");
            if (ps.startingRent != (officer ? 240 : 200) || ps.rentValue != ps.startingRent) bad.Add("房租不对");
            if (officer && permit.state != 2) bad.Add("许可证没记上");
            bool station = Mentor.StationShownNow();
            if (!station) bad.Add("交通图上没有夜行");
            if (!ps.isAfterhoursIntroduced) bad.Add("店门还不让晚上出门（夜间活动没算介绍过）");
            string head = "开局 " + ps.startScenarioId + "，现金 " + ps.playerCash + "，房租 " + ps.rentValue + "/起始 " + ps.startingRent
                + "，治安部声望 " + (sec != null ? sec.GetReputation().ToString() : "无") + "，黑市声望 " + (bm != null ? bm.GetReputation().ToString() : "无")
                + "，许可证状态 " + permit.state + "，夜行站 " + (station ? "在" : "不在");
            ProbeLog.Line("[巡检·开局] " + head + "；" + string.Join("，", got));
            return (bad.Count == 0 ? "对：" : "不对（" + string.Join("；", bad) + "）：") + head + "；" + string.Join("，", got);
        }
    }
}
#endif
