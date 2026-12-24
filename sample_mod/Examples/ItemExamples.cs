using System.Collections.Generic;

namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》“近战、护甲板和投掷物”一页的例子。没有登记，只供抄。
    /// The examples from the guide's Melee, Plates and Throwables page. Not registered; here to copy from.
    /// </summary>
    internal static class ItemExamples
    {
        // [items_add]
        private static void AddItems(ModItemDirectory dir)
        {
            dir.Add("yourmod.knife", Knife);
            dir.Add("yourmod.plate", Plate);
            dir.Add("yourmod.grenade", Grenade);
        }
        // [/items_add]

        // ---------------------------------------------------------------- 近战武器 | Melee weapons

        // [knife_item]
        private static GameItem Knife()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.knife");
            item.SetSpriteAndShapeFromMod("yourmod", "knife");    // Textures/Items/knife.png，80×16 像素，占 5×1 格 | Textures/Items/knife.png, 80×16 pixels, takes 5×1 tiles
            item.name = ModHelper.GetLocalized("yourmod", "knife_name");
            item.SetGameItemType("WEAPON");
            item.SetGameItemType("MELEE_WEAPON");                 // 长夜靠这一行认出它 | This is what The Long Night looks for
            item.EnableTag("BLADE_ITEM_TAG");                     // 利器；不写就是钝器 | A blade; without this line it is blunt
            item.SetValue(115);                                   // 店里的价 | The price in the store
            item.unitBaseValue = 115;                             // 长夜照这个数定伤害 | The Long Night sets the damage from this
            return item;
        }
        // [/knife_item]

        private static void KnifeCondition(GameItem item)
        {
            // [knife_condition]
            var excellent = ItemFeatureList.EquipmentCondition.Excellent;    // 极佳 | Excellent
            item.AddItemFeature(ItemFeatureList.EquipementConditionFeature(excellent));
            // [/knife_condition]
        }

        private static void KnifeDamage(GameItem item)
        {
            // [knife_damage]
            item.ModifyTag("nightrun.melee_class", t => t.Enable().SetString("blade"));
            item.ModifyTag("nightrun.melee_damage", t => t.Enable().SetInt(42));
            // [/knife_damage]
        }

        private static void KnifeTraits(GameItem item)
        {
            // [knife_traits]
            item.EnableTag("nightrun.melee_nimble");     // 轻巧 | Light
            item.EnableTag("nightrun.melee_silence");    // 砍中的人喊不出声 | Whoever it hits cannot call out
            // [/knife_traits]
        }

        private static void Spear(GameItem item)
        {
            // [melee_spear]
            item.EnableTag("BLADE_ITEM_TAG");
            item.EnableTag("nightrun.melee_long");       // 长柄 | Long
            // [/melee_spear]
        }

        // ---------------------------------------------------------------- 护甲板 | Armor plates

        // [plate_item]
        private static GameItem Plate()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.plate");
            item.SetSpriteAndShapeFromMod("yourmod", "plate");    // 48×48 像素，占 3×3 格 | 48×48 pixels, takes 3×3 tiles
            item.name = ModHelper.GetLocalized("yourmod", "plate_name");
            // 耐久 100，效率 20，减损 0，防护 1，韧性 0，命中 -5，闪避 -5 | Durability 100, efficiency 20, mitigation 0, protection 1, resilience 0, accuracy -5, dodge -5
            ArmorHelper.InitArmorItem(item, 100, 20, 0, 1, 0, -5, -5);
            ArmorHelper.InitArmorPlate(item);                     // 长夜靠这一行认出它 | This is what The Long Night looks for
            item.SetValue(150);
            return item;
        }
        // [/plate_item]

        // ---------------------------------------------------------------- 投掷物 | Throwables

        // [grenade_item]
        private static GameItem Grenade()
        {
            GameItem item = ItemDirectory.CreateEmptyItem("yourmod.grenade");
            item.SetSpriteAndShapeFromMod("yourmod", "grenade");
            item.name = ModHelper.GetLocalized("yourmod", "grenade_name");
            item.SetValue(80);
            item.ModifyTag("nightrun.throw", t => t.Enable().SetString("blast"));      // 爆炸 | It explodes
            item.ModifyTag("nightrun.throw_damage", t => t.Enable().SetInt(75));       // 落点伤害 75 | 75 damage where it lands
            return item;
        }
        // [/grenade_item]

        private static void HeavyBomb(GameItem item)
        {
            // [throw_bomb]
            item.ModifyTag("nightrun.throw", t => t.Enable().SetString("blast"));
            item.ModifyTag("nightrun.throw_damage", t => t.Enable().SetInt(90));
            item.ModifyTag("nightrun.throw_radius", t => t.Enable().SetInt(2));        // 5×5 格 | 5×5 tiles
            item.ModifyTag("nightrun.throw_range", t => t.Enable().SetInt(4));         // 最远扔 4 格 | Up to 4 tiles away
            item.ModifyTag("nightrun.throw_ap", t => t.Enable().SetInt(2));
            item.ModifyTag("nightrun.throw_stamina", t => t.Enable().SetInt(1));
            // [/throw_bomb]
        }

        private static void QuickFlash(GameItem item)
        {
            // [throw_flash]
            item.ModifyTag("nightrun.throw", t => t.Enable().SetString("flash"));
            item.ModifyTag("nightrun.throw_rounds", t => t.Enable().SetInt(1));        // 晕 1 回合 | Stuns for 1 turn
            // [/throw_flash]
        }

        private static void LongSmoke(GameItem item)
        {
            // [throw_smoke]
            item.ModifyTag("nightrun.throw", t => t.Enable().SetString("smoke"));
            item.ModifyTag("nightrun.throw_rounds", t => t.Enable().SetInt(5));        // 烟留 5 回合 | The smoke stays for 5 turns
            // [/throw_smoke]
        }

        private static void Rattle(GameItem item)
        {
            // [throw_noise]
            item.ModifyTag("nightrun.throw", t => t.Enable().SetString("noise"));
            item.ModifyTag("nightrun.throw_range", t => t.Enable().SetInt(8));
            // [/throw_noise]
        }
    }
}
