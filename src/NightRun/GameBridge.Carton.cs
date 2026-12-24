using System;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {
        private static Random _cartonDice = new Random();
#if !NR_RELEASE

        internal static void DevCartonSeed(int? seed) { _cartonDice = seed == null ? new Random() : new Random(seed.Value); }
#endif






        public static GameItem MakeAmmoCarton()
        {
            GameItem box = ModHelper.SpawnItem(ModItems.AmmoCarton);
            if (box == null) return null;
            GameInventory inv = CartonInventory(box);
            if (inv == null) { ProbeLog.Line("!! [盒装子弹] 盒子里没找到放子弹的格子，出的是空盒"); return box; }
            string id = LootPlan.CartonAmmo(_cartonDice.Next, RunSession.Cfg);
            int put = 0;
            for (int i = 0; i < ModItems.CartonCount; i++)
            {
                GameItem a = SpawnById(id);
                if (a == null) break;
                int left = GraphUtils.TryAcceptAll(inv, a, -1);
                if (a.parentInventory != inv) { ProbeLog.Line("!! [盒装子弹] 第 " + (i + 1) + " 件 " + id + " 没放进盒子（剩 " + left + "），销毁"); a.Destroy(); }
                else put++;
            }
            DescribeCarton(box);
            ProbeLog.Line("[盒装子弹] 出货：" + id + " × " + put);
            return box;
        }





        public static void DescribeCarton(GameItem box)
        {
            if (box == null || box.identifier != ModItems.AmmoCarton) return;
            GameInventory inv = CartonInventory(box);
            int total = 0, caliber = 0;
            bool mixed = false;
            if (inv != null)
                foreach (GameItem k in inv.childItems)
                {
                    int key;
                    if (k == null) continue;
                    if (!AmmoKeyOf(k, out key)) { mixed = true; continue; }
                    int cal = AmmoKeys.Caliber(key);
                    if (caliber != 0 && cal != caliber) mixed = true;
                    caliber = cal;
                    total += AmmoRounds(k);
                }
            if (total == 0) box.shortDescription = Loc.T("nightrun.item.carton_desc_empty");
            else if (mixed) box.shortDescription = Loc.T("nightrun.item.carton_desc_mixed", total);
            else if (caliber == 12) box.shortDescription = Loc.T("nightrun.item.carton_desc_12", total);
            else box.shortDescription = Loc.T("nightrun.item.carton_desc", CaliberName(caliber), total);

            int shown = total > 0 && !mixed && CartonSpriteFor(caliber) != null ? caliber : 0;
            string name = shown == 0 ? Loc.T("nightrun.item.carton_name") : Loc.T("nightrun.item.carton_name_cal", CaliberName(shown));
            if (box.name != name) box.name = name;
            string sprite = shown == 0 ? CartonBaseSprite : CartonSpriteFor(shown);
            if (box.spritePath != sprite || !box.useSpriteFromMod)
            {
                box.SetSpriteAndShapeFromMod(NightRunMod.Id, sprite);
                ProbeLog.Try("占格", () => ModShapes.Fix(box));
                LiningArt.Redraw(box);
            }
        }

        private const string CartonBaseSprite = "nightrun_ammo_carton";


        internal static string CartonSpriteFor(int caliber)
        {
            return AmmoDefs.Stock(caliber, AmmoKind.Standard) != null ? CartonBaseSprite + "_" + caliber : null;
        }


        internal static GameInventory CartonInventory(GameItem box)
        {
            if (box == null || box.contentWindow == null) return null;
            return box.contentWindow.child as GameInventory;
        }
    }
}
