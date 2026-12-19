using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{







    internal static class LiningArt
    {
        public const string SpriteKey = "nightrun_armor_lining";


        public const string RareOreId = "rare_ore", RareOreKey = "nightrun_rare_ore";


        public const string NerveGasId = "canister_mbs", NerveGasKey = "nightrun_nerve_gas";

        private static bool _sizeLogged;
        private static Sprite _gasSeen;
        private static bool _gasBlack;


        private sealed class Chain
        {
            public Func<GameItem, List<ItemSpriteModifier>> Prev;
            public Sprite Sprite;

            public bool Replace;

            public List<ItemSpriteModifier> Run(GameItem item)
            {
                var list = new List<ItemSpriteModifier>();
                if (Prev != null)
                {
                    List<ItemSpriteModifier> before = Prev(item);
                    if (before != null) list.AddRange(before);
                }
                if (!Replace)
                {
                    list.Add(new ItemSpriteModifier(Sprite, Vector2.zero, 0, false, 0, false, default(Color)));
                    return list;
                }

                var el = item as GameItemElement;
                if (el != null && el.background != null && IsBlackIcon(item)) el.ApplyAnimationFrame(Sprite);
                return list;
            }
        }


        public static bool Has(GameItem item)
        {
            Func<GameItem, List<ItemSpriteModifier>> f = item != null ? item.getItemSpriteModifierForItemFunc : null;
            return f != null && f.Target is Chain;
        }




        public static string Apply(GameItem item)
        {

            ProbeLog.Try("占格", () => ModShapes.Fix(item));
            ProbeLog.Try("点中范围", () => ModShapes.WidenHit(item));
            ProbeLog.Try("护甲卖价", () => GameBridge.RefreshArmorValue(item));

            if (item != null && item.identifier == Rules.Abilities.RatGuardId) { ProbeLog.Try("养鼠人护具：套修理回调", () => LiningRepair.Attach(item)); return null; }
            if (item != null && item.identifier == Rules.Abilities.FirstAidVestId) { ProbeLog.Try("急救背心：套修理回调", () => LiningRepair.Attach(item)); return null; }
            if (item != null && item.identifier == Rules.Repute.HeadscarfId) { ProbeLog.Try("头巾：套修理回调", () => LiningRepair.Attach(item)); return null; }
            if (item != null && item.identifier == MenluItem.Id) { ProbeLog.Try("门路：挂双击回调", () => MenluItem.Attach(item)); return null; }
            if (item != null && item.identifier == Guarantee.Id) { ProbeLog.Try("担保函：挂双击回调", () => Guarantee.Attach(item)); return null; }

            if (item != null && item.identifier == ModItems.AmmoCarton) { ProbeLog.Try("盒装子弹：名字和图", () => GameBridge.DescribeCarton(item)); return null; }

            if (item != null && item.identifier == RareOreId) { ProbeLog.Try("稀有金属矿石叠图", () => PutRareOre(item)); return null; }

            if (item != null && item.identifier == NerveGasId) { ProbeLog.Try("神经毒气叠图", () => PutNerveGas(item)); return null; }
            bool lining = item != null && Rules.ArmorDefs.IsLining(item.identifier);

            if (lining) ProbeLog.Try("衬里：套修理回调", () => LiningRepair.Attach(item));

            if (!lining)
            {
                if (item != null && Rules.ArmorDefs.OwnDef(item.identifier) != null) ProbeLog.Try("护甲受损图", () => OwnArmorArt.Refresh(item));
                return null;
            }
            return OwnArmorArt.Refresh(item) ? "换上了图 " + item.spritePath : "已换过";
        }

        private static string Put(GameItem item, Sprite s, bool replace = false)
        {
            var chain = new Chain { Prev = item.getItemSpriteModifierForItemFunc, Sprite = s, Replace = replace };
            item.getItemSpriteModifierForItemFunc = chain.Run;
            string redraw = Redraw(item);
            return "套上了" + (chain.Prev != null ? "（接在原来的回调后面）" : "") + "，" + redraw;
        }

        private static void PutRareOre(GameItem item)
        {
            if (Has(item) || CustomUIManager.Instance == null) return;
            Sprite s = Art.Get(RareOreKey);
            if (s == null) return;
            ProbeLog.Line("[矿石] 稀有金属矿石叠图：" + Put(item, s));
        }


        private static void PutNerveGas(GameItem item)
        {
            if (Has(item) || CustomUIManager.Instance == null || !IsBlackIcon(item)) return;
            Func<GameItem, List<ItemSpriteModifier>> prev = item.getItemSpriteModifierForItemFunc;
            List<ItemSpriteModifier> theirs = prev != null ? prev(item) : null;
            if (theirs != null && theirs.Count > 0) return;
            Sprite s = Art.Get(NerveGasKey);
            if (s == null) return;
            ProbeLog.Line("[毒气] 神经毒气换图：" + Put(item, s, true));
        }


        internal static bool IsBlackIcon(GameItem item)
        {
            Sprite s = Looks.ItemIcon(item);
            if (s == null) return false;
            if (s == _gasSeen) return _gasBlack;
            Pix p = HeldDownscale.SpritePixels(s);
            if (p == null) return false;
            bool black = true;
            foreach (Color32 c in p.P) if (c.a != 255 || c.r != 0 || c.g != 0 || c.b != 0) { black = false; break; }
            _gasSeen = s;
            _gasBlack = black;
            return black;
        }


        public static void ApplyLogged(GameItem item, string where)
        {
            string r = null;
            ProbeLog.Try("衬里叠图", () => r = Apply(item));
            if (r != null) ProbeLog.Line("[衬里] " + where + "：" + r);
        }


        public static void Scan(IEnumerable<GameItem> items, string where, bool quiet = false)
        {
            int all = 0, lining = 0, put = 0, had = 0, failed = 0;
            string why = "";
            var seen = new HashSet<GameItem>();
            if (items != null)
                foreach (GameItem top in items)
                {
                    if (top == null) continue;
                    var batch = GameBridge.SelfAndKids(top, "衬里叠图");
                    foreach (GameItem it in batch)
                    {
                        if (it == null || !seen.Add(it)) continue;
                        all++;
                        string r = null;
                        ProbeLog.Try("衬里叠图", () => r = Apply(it));
                        if (r == null) continue;
                        lining++;
                        if (r == "已换过") had++;
                        else if (r.StartsWith("换上了")) put++;
                        else { failed++; why = r; }
                    }
                }
            if (quiet && put == 0) return;
            ProbeLog.Line("[衬里] " + where + "：扫了 " + all + " 件，衬里 " + lining + " 件（新换图 " + put + "、已换过 " + had + "、没换成 " + failed + "）" + (why != "" ? "；没换成的原因：" + why : ""));
        }


        public static void ScanCarried(string where)
        {
            var items = new List<GameItem>();
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
            {
                List<GameItem> carried = e.GetAllAfterhourOwnedItems();
                if (carried != null) items.AddRange(carried);
            }
            for (int i = 0; i < 3; i++)
            {
                GameItem g = GearWindow.ItemIn(i);
                if (g != null) items.Add(g);
            }
            Scan(items, where);
        }


        public static void ScanStore(string where)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) { ProbeLog.Line("[衬里] " + where + "：没有店铺（EmporiumEntry.Instance 为空），没扫"); return; }
            Scan(e.GetAllItems(), where);
            StartWatch();
        }




        private const float WatchEvery = 5f;
        private static bool _watching;

        private static void StartWatch()
        {
            if (_watching) return;
            _watching = true;
            ModHelper.Delay(NightRunMod.Id, WatchEvery, Watch);
        }

        private static void Watch()
        {
            long hitchT0 = Hitch.Now(), perfT0 = PerfMeter.Now();
            ProbeLog.Try("衬里：定时扫店里", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e != null) Scan(e.GetAllItems(), "定时扫店里", true);
            });
            Hitch.Add(Hitch.LiningScan, hitchT0);
            PerfMeter.Add("定时扫衬里", perfT0);
            ModHelper.Delay(NightRunMod.Id, WatchEvery, Watch);
        }





        internal static string Redraw(GameItem item)
        {
            GameItemElement el = item as GameItemElement;
            if (el == null) return "不是格子里的物品（不是 GameItemElement），等原版画";
            if (el.rotator == null || el.background == null) return "还没画出来，等原版画";
            try
            {
                el.HandleInnateModSprite();
                return "当场重画了";
            }
            catch (Exception ex)
            {
                return "当场重画失败（" + ex.GetType().Name + "：" + ex.Message + "），等原版下次 Validate";
            }
        }
    }
}
