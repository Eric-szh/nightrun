#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NightRun.Rules;

namespace NightRun
{






    internal static partial class DevInspect
    {
        private static int _defRows;
        private static string _defLang;

        private static void DefLine(string s)
        {
            ProbeLog.Line("[定义快照] " + s.Replace("\r", " ").Replace("\n", " / "));
            _defRows++;
        }

        private static void DefBegin(string group) { _defRows = 0; DefLine("组|" + group); }

        private static void DefEnd()
        {
            int n = _defRows;
            DefLine("完|" + n);
        }


        private static void DefLang(string slug, string code)
        {
            Pk(slug, "切成 " + code, () => { ModHelper.StartCoroutine(NightRunMod.Id, GameText.SetLocale(code ?? _defLang)); return true; },
                new Till { What = "切成 " + (code ?? "原来的语言"), Ok = () => GameText.Code() == (code ?? _defLang) });
        }

        private static void AddDefTableSteps()
        {
            _room = "deftable";
            MCheck("def-challenge", "挑战：规则层答得出的、窗口里的字（现在的语言）", () =>
            {
                _defLang = GameText.Code();
                DefBegin("challenge");
                foreach (string r in DefDump.Challenges(new RulesConfig())) DefLine(r);
                return DefWindows(_defLang);
            });
            DefLang("def-en", "en");
            MCheck("def-challenge-en", "挑战：窗口里的字（英文）", () => { string r = DefWindows("en"); DefEnd(); return r; });
            MCheck("def-ammo-en", "弹药：真造一件（英文）", () => { DefBegin("ammo"); return DefItems("en"); });
            DefLang("def-back", null);
            MCheck("def-ammo", "弹药：真造一件、反查、货单、替代", () =>
            {
                string r = DefItems(_defLang);
                foreach (string row in DefDump.Ammo(new RulesConfig())) DefLine(row);
                foreach (string row in GameBridge.DefLookups()) DefLine("游戏|" + row);
                DefLine("游戏|登记先后|" + string.Join(",", ModItems.Registered.ToArray()));
                foreach (int permit in new[] { 1, 2, 3 })
                    foreach (bool own in new[] { true, false })
                    {
                        bool? was = ModSettings.DevSetOwnGuns(own);
                        try { DefLine("游戏|枪匠|枪证=" + permit + "|自制=" + own + "|零件=" + ReloadStockPatch.DevStock(permit) + "|芯片=" + ReloadChipStockPatch.DevStock(permit)); }
                        finally { if (was.HasValue) ModSettings.DevSetOwnGuns(was.Value); }
                    }
                DefEnd();
                return r;
            });
        }


        private static string DefWindows(string lang)
        {
            var bad = new List<string>();
            foreach (SiteDef s in Sites.All)
                foreach (bool insured in new[] { false, true })
                    foreach (string on in new[] { "", DefDump.AllMax, "master" })
                    {
                        if (!ChallengeWindow.Open(TargetBoard.ById(s.Id), Challenge.Parse(on), insured, new RulesConfig(), k => { }, () => { })) { bad.Add(s.Id + " 窗口打不开"); continue; }
                        foreach (string t in ChallengeWindow.DevTexts)
                        {
                            DefLine("游戏|窗口|" + lang + "|" + s.Id + "|投保=" + insured + "|勾=" + on + "|" + t);
                            if (t.IndexOf('{') >= 0) bad.Add("还剩占位：" + t);
                        }
                        ChallengeWindow.Close(false);
                    }
            return bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray());
        }

        private static string DefItems(string lang)
        {
            var bad = new List<string>();
            foreach (string id in DefDump.AmmoIds.Concat(DefDump.PartIds))
            {
                GameItem it = ModHelper.SpawnItem(id);
                if (it == null) { bad.Add(id + " 造不出"); continue; }
                if (string.IsNullOrEmpty(it.name)) bad.Add(id + " 没名字");
                GridShape g = it.modifiedShape ?? it.shape;

                string tags = id == Abilities.CasingId ? "（枚数随机，不记）" : string.Join(";", it.state.dict.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => kv.Key + "=" + DefTag(kv.Value)).ToArray());
                DefLine("游戏|造|" + lang + "|" + id + "|名=" + it.name + "|短=" + it.shortDescription + "|长=" + it.flavorText + "|价=" + it.unitValue + "|基础价=" + (id == Abilities.CasingId ? "随机" : it.GetBaseValue().ToString(CultureInfo.InvariantCulture))
                    + "|图=" + it.spriteAtlasPath + ":" + it.spritePath + ":" + it.useSpriteFromMod + "|占格=" + (g == null ? "?" : g.width + "x" + g.height) + "|叠=" + it.unitCount + "|标签=" + tags);
                int key;
                bool ammo = GameBridge.AmmoKeyOf(it, out key);
                DefLine("游戏|认|" + lang + "|" + id + "|备弹=" + (ammo ? AmmoKeys.Caliber(key) + "/" + AmmoKeys.Kind(key) : "不是") + "|一件几发=" + GameBridge.PerItemOf(it) + "|穿甲=" + GameBridge.IsPiercingAmmo(it)
                    + "|榴弹=" + GameBridge.IsGrenade25(it) + "|名字表=" + (ModItems.NameOf(id) ?? "没有"));
                it.Destroy();
            }
            return bad.Count == 0 ? "对" : "不对：" + string.Join("；", bad.ToArray());
        }

        private static string DefTag(TagState t)
        {
            var inv = CultureInfo.InvariantCulture;
            var p = new List<string> { t.IsEnabled() ? "开" : "关" };
            if (t.GetInt() != 0) p.Add("i" + t.GetInt());
            if (t.GetLong() != 0) p.Add("l" + t.GetLong());
            if (t.GetFloat() != 0f) p.Add("f" + t.GetFloat().ToString("R", inv));
            if (t.GetDouble() != 0d) p.Add("d" + t.GetDouble().ToString("R", inv));
            if (t.GetBool()) p.Add("b");
            if (!string.IsNullOrEmpty(t.GetString())) p.Add("s" + t.GetString());
            return string.Join(",", p.ToArray());
        }
    }

    internal static partial class GameBridge
    {

        internal static readonly HashSet<string> DevMissing = new HashSet<string>();


        internal static void DevForgetNames()
        {
            _itemInfo.Clear();
            _fallbackLogged.Clear();
            RunSession.DevForgetItemNames();
        }


        internal static List<string> DefLookups()
        {
            var o = new List<string>();
            foreach (int cal in DefDump.CaliberList)
            {
                o.Add("口径|" + cal + "|普通弹=" + (AmmoIdOf(cal) ?? "没有") + "|名=" + (StockAmmoName(cal) ?? "没有") + "|写给人看=" + (string.IsNullOrEmpty(AmmoNamesOf(cal)) ? "没有" : AmmoNamesOf(cal)) + "|盒图=" + (CartonSpriteFor(cal) ?? "没有")
                    + "|写得出名字=" + StockCaliber(cal) + "|口径名=" + CaliberName(cal) + "|认得=" + string.Join(",", DevAmmoIdsOf(cal).ToArray()));
                for (int k = 0; k < AmmoKeys.Count; k++) o.Add("反查|" + cal + "|" + (AmmoKind)k + "|" + (IdOfKey(AmmoKeys.Key(cal, (AmmoKind)k)) ?? "没有"));
            }
            foreach (string id in DefDump.AmmoIds.Concat(DefDump.PartIds))
            {
                string has = Fallback101(id);
                DevMissing.Add(id);
                try { o.Add("替代|" + id + "|有=" + has + "|没有=" + Fallback101(id)); }
                finally { DevMissing.Clear(); }
            }
            DevForgetNames();
            return o;
        }
    }
}
#endif
