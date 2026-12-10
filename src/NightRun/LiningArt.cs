using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightRun
{













    internal static class LiningArt
    {
        public const string SpriteKey = "nightrun_armor_lining";


        public const string RareOreId = "rare_ore", RareOreKey = "nightrun_rare_ore";

        private static bool _sizeLogged;


        private sealed class Chain
        {
            public Func<GameItem, List<ItemSpriteModifier>> Prev;
            public Sprite Sprite;

            public List<ItemSpriteModifier> Run(GameItem item)
            {
                var list = new List<ItemSpriteModifier>();
                if (Prev != null)
                {
                    List<ItemSpriteModifier> before = Prev(item);
                    if (before != null) list.AddRange(before);
                }
                list.Add(new ItemSpriteModifier(Sprite, Vector2.zero, 0, false, 0, false, default(Color)));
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

            if (item != null && item.identifier == Rules.Abilities.RatGuardId) { ProbeLog.Try("养鼠人护具：套修理回调", () => LiningRepair.Attach(item)); return null; }
            if (item != null && item.identifier == Rules.Repute.HeadscarfId) { ProbeLog.Try("头巾：套修理回调", () => LiningRepair.Attach(item)); return null; }
            if (item != null && item.identifier == Guarantee.Id) { ProbeLog.Try("担保函：挂双击回调", () => Guarantee.Attach(item)); return null; }

            if (item != null && item.identifier == RareOreId) { ProbeLog.Try("稀有金属矿石叠图", () => PutRareOre(item)); return null; }
            if (item == null || item.identifier != GearWindow.ArmorId) return null;

            ProbeLog.Try("衬里：套修理回调", () => LiningRepair.Attach(item));
            if (Has(item)) return "已套过";
            if (CustomUIManager.Instance == null) return "原版贴图管理器还没建好，没套";
            Sprite s = Art.Get(SpriteKey);
            if (s == null) return "没有图 " + SpriteKey + "，没套";
            if (!_sizeLogged)
            {
                _sizeLogged = true;
                ProbeLog.Line("[衬里] 图 " + SpriteKey + " 大小 " + s.rect.width + "×" + s.rect.height + "（原版衬里的图 48×48，按原尺寸画）");
            }
            return Put(item, s);
        }

        private static string Put(GameItem item, Sprite s)
        {
            var chain = new Chain { Prev = item.getItemSpriteModifierForItemFunc, Sprite = s };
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
                        if (r == "已套过") had++;
                        else if (r.StartsWith("套上了")) put++;
                        else { failed++; why = r; }
                    }
                }
            if (quiet && put == 0) return;
            ProbeLog.Line("[衬里] " + where + "：扫了 " + all + " 件，衬里 " + lining + " 件（新套上 " + put + "、已套过 " + had + "、没套成 " + failed + "）" + (why != "" ? "；没套成的原因：" + why : ""));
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
            ProbeLog.Try("衬里：定时扫店里", () =>
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e != null) Scan(e.GetAllItems(), "定时扫店里", true);
            });
            ModHelper.Delay(NightRunMod.Id, WatchEvery, Watch);
        }





        private static string Redraw(GameItem item)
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
