using System;
using System.Collections.Generic;

namespace NightRun.Rules
{
    using Row = Dictionary<string, object>;
    using static NightRun.Rules.FieldRows<NightRun.Rules.SiteDraft>;


    internal sealed class CampOrder
    {
        internal static readonly string[] Classes = { "daily", "food", "medicine", "material" };
        internal string Id, Source, Class, Item;
        internal int Markup = 25;
    }


    internal static class CampOrders
    {
        private static volatile CampOrder[] _live = new CampOrder[0];

        internal static void Replace(IEnumerable<CampOrder> live)
        {
            var l = new List<CampOrder>(live);
            var ordered = l.FindAll(o => o.Source == GunRegistry.BuiltInSource);
            ordered.AddRange(l.FindAll(o => o.Source != GunRegistry.BuiltInSource));
            _live = ordered.ToArray();
        }


        internal static Row[] List()
        {
            return Array.ConvertAll(_live, o => new Row { { "id", o.Id }, { "source", o.Source }, { "class", o.Class }, { "item", o.Item }, { "markup", o.Markup } });
        }
    }

    public static partial class SiteFields
    {
        internal static readonly SiteSection CampOrderRow = Sec("camp_order", "营地订货单上的一样", "One thing on the camp's order list",
            Must("source", "", "你的模组 id，照 manifest.xml 里的原样写", "Your mod id, exactly as in manifest.xml", (d, v, at) => { }),
            Must("class", "", "归哪一类：daily 日用品、food 吃喝、medicine 药品、material 材料", "Which class: daily (household), food, medicine or material", (d, v, at) => Word(d, v, at, x => d.Order.Class = x, CampOrder.Classes)),
            Must("item", "", "物品 id", "Item id", (d, v, at) => Text(d, v, at, x => d.Order.Item = x)),
            Opt("markup", "", "在原价上加百分之几，0 到 500，不写是 25", "Markup over the base price in percent, 0 to 500, default 25", (d, v, at) => Int(d, v, at, 0, 500, x => d.Order.Markup = x)));


        internal static Dictionary<string, string> CampOrderHelp() { return CampOrderRow.Help(); }

        internal static CampOrder ReadCampOrder(string id, Row row, List<string> bad, List<string> notes)
        {
            var d = new SiteDraft { Order = new CampOrder { Id = id, Source = (string)row["source"] } };
            CampOrderRow.Read(d, row, "");
            if (d.Bad.Count == 0 && SiteApi.ItemExists != null && !SiteApi.ItemExists(d.Order.Item)) d.Fail("item：没有这件物品 " + d.Order.Item);
            bad.AddRange(d.Bad);
            notes.AddRange(d.Notes);
            return bad.Count == 0 ? d.Order : null;
        }
    }
}
