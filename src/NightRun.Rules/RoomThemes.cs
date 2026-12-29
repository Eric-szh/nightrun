using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class BoxKindDef
    {
        public string Id;
        public string NameKey;

        public string Picture = "";

        public bool Standing;
    }


    public class GoodsRow
    {
        public SiteNums TierBasis, PerBox;
        public SiteNum Junk, CoreHot, BossHot, NormalTierPct, BossBoxLess;
        public SiteLootTable Table;

        internal RulesConfig.SiteLootRow Row(RulesConfig c)
        {
            return new RulesConfig.SiteLootRow
            {
                TierBasis = TierBasis.Of(c), Junk = Junk.Of(c), CoreHot = CoreHot.Of(c), BossHot = BossHot.Of(c),
                NormalTierPct = NormalTierPct.Of(c), PerBox = PerBox.Of(c), BossBoxLess = BossBoxLess.Of(c)
            };
        }


        internal void Like(GoodsRow o)
        {
            TierBasis = o.TierBasis; PerBox = o.PerBox; Junk = o.Junk; CoreHot = o.CoreHot; BossHot = o.BossHot; NormalTierPct = o.NormalTierPct; BossBoxLess = o.BossBoxLess;
        }


        internal void Problems(List<string> bad, string at)
        {
            Action<string, bool> need = (what, ok) => { if (!ok) bad.Add(at + what); };
            need("TierBasis", TierBasis.IsSet);
            need("PerBox", PerBox.IsSet);
            need("Junk", Junk.IsSet);
            need("CoreHot", CoreHot.IsSet);
            need("BossHot", BossHot.IsSet);
            need("NormalTierPct", NormalTierPct.IsSet);
            need("BossBoxLess", BossBoxLess.IsSet);
        }
    }


    public sealed class ThemeLoot : GoodsRow
    {

        public SiteNum RoomHot;
    }





    public sealed class RoomTheme
    {
        public string Id;
        public string NameKey;

        public string Look = "";

        public ThemeLoot Loot;
        public SiteLootTable Table { get { return Loot.Table; } }

        public Dictionary<string, string> ItemKind = new Dictionary<string, string>();

        public string[] Rules = new string[0];




        public string VaultKind;
        public ThemeLoot Vault;
        public SiteLootTable VaultTable { get { return Vault != null ? Vault.Table : null; } }

        public int MercZone;

        public int CardDept;
    }


    internal sealed class ThemeBook
    {
        public readonly Dictionary<string, RoomTheme> Themes = new Dictionary<string, RoomTheme>();
        public readonly Dictionary<string, BoxKindDef> Kinds = new Dictionary<string, BoxKindDef>();

        public readonly Dictionary<string, ThemeLoot> Goods = new Dictionary<string, ThemeLoot>();

        public readonly Dictionary<string, SiteDef> Home = new Dictionary<string, SiteDef>();

        public ThemeBook(params SiteDef[] sites)
        {
            foreach (SiteDef s in sites)
            {
                foreach (BoxKindDef k in s.BoxKinds) Kinds[k.Id] = k;
                foreach (RoomTheme t in s.Themes)
                {
                    Themes[t.Id] = t;
                    Goods[t.Table.Id] = t.Loot;
                    Home[t.Table.Id] = s;
                    if (t.Vault != null) { Goods[t.VaultTable.Id] = t.Vault; Home[t.VaultTable.Id] = s; }
                }
            }
        }
    }


    public static class RoomThemes
    {
        private static T Look<T>(string id, Func<ThemeBook, Dictionary<string, T>> of) where T : class
        {
            T v;
            if (id == null) return null;
            ThemeBook trying = Sites.TryingThemes;
            return trying != null && of(trying).TryGetValue(id, out v) || of(Sites.Themes).TryGetValue(id, out v) ? v : null;
        }

        public static RoomTheme Get(string id)
        {
            RoomTheme t = Find(id);
            if (t == null) throw new ArgumentException("没登记的房间主题：" + (id ?? "（空）"));
            return t;
        }


        public static RoomTheme Find(string id) { return Look(id, b => b.Themes); }

        public static BoxKindDef Kind(string id)
        {
            BoxKindDef k = Look(id, b => b.Kinds);
            if (k == null) throw new ArgumentException("没登记的箱子种类：" + (id ?? "（空）"));
            return k;
        }


        public static bool Standing(string kind) { BoxKindDef k = Look(kind, b => b.Kinds); return k != null && k.Standing; }


        internal static ThemeLoot Goods(string tableId) { return Look(tableId, b => b.Goods); }


        internal static SiteDef HomeOf(string tableId) { return Look(tableId, b => b.Home); }


        public static string KindOf(RoomTheme t, string itemId)
        {
            string k;
            return t != null && t.ItemKind.TryGetValue(itemId, out k) ? k : null;
        }
    }
}
