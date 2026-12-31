using System;

namespace NightRun.Rules
{
    using static NightRun.Rules.FieldRead;





    public abstract class NamedDef
    {
        public readonly string Source, Key;

        internal readonly string What;

        public string NameKey { get; internal set; }
        public string DescKey { get; internal set; }

        public SiteNum[] DescNums { get; internal set; }

        internal string State;

        protected NamedDef(string source, string name, string what)
        {
            Source = source; Key = FullName(source, name); What = source + " 的" + what + " " + name;
            DescNums = new SiteNum[0];
        }

        internal static string FullName(string source, string name) { return source == GunRegistry.BuiltInSource ? name : source + ":" + name; }

        public object[] NumsNow(RulesConfig c) { return Array.ConvertAll(DescNums, x => (object)x.Of(c)); }


        internal void Lend(StateBag bag, StateOn on, int? level = null) { ModState.Lend(bag, What, Source, State, on, level); }



        internal static AuthorField<T> NameRow<T>(string zh, string en) where T : NamedDef
        {
            return FieldRows<T>.Must("name", zh + "，字表键", en + ", a localization key", (d, v) => Text(v, s => d.NameKey = s));
        }

        internal static AuthorField<T> DescRow<T>(string zh, string en) where T : NamedDef
        {
            return FieldRows<T>.Must("desc", zh + "，字表键", en + ", a localization key", (d, v) => Text(v, s => d.DescKey = s));
        }

        internal static AuthorField<T> NumsRow<T>() where T : NamedDef
        {
            return FieldRows<T>.Opt("desc_nums", "说明里 {0}、{1} 依次填的数，一个或一串", "Numbers for {0}, {1}... in the description, one or a list", (d, v) => Nums(v, x => d.DescNums = x));
        }

        internal static AuthorField<T> StateRow<T>(string zh, string en) where T : NamedDef
        {
            return FieldRows<T>.Opt("state", zh, en, (d, v) => Text(v, s => d.State = s));
        }


        internal static AuthorField<T> NumRow<T>(string name, string zh, string en, int min, int max, Action<T, SiteNum> put) where T : NamedDef
        {
            return FieldRows<T>.Opt(name, zh + "，" + min + " 到 " + max, en + ", " + min + " to " + max, (d, v) => Num(v, null, min, max, (x, now) => put(d, x)));
        }
    }


    public abstract class PlacedDef : NamedDef
    {

        private bool _listed;

        private string[] _only;

        protected PlacedDef(string source, string name, string what) : base(source, name, what) { }


        protected abstract bool NamedBy(SiteDef s);


        public bool Restricted { get { return _listed || _only != null; } }

        internal bool Listed { get { return _listed; } }

        public bool At(string siteId)
        {
            if (!Restricted || _only != null && Array.IndexOf(_only, siteId) >= 0) return true;
            SiteDef site = Sites.ById(siteId);
            return site != null && NamedBy(site);
        }


        internal static AuthorField<T> SitesRow<T>(string siteRow) where T : PlacedDef
        {
            return FieldRows<T>.Key("sites", "在哪几个地点有：地点 ID，一个或一串；写 \"listed\" 是只在 register_site 的 " + siteRow + " 里写了它的地点有；不写是每个地点都有",
                "Where it can happen: a site ID or a list of them; \"listed\" means only at sites whose register_site names it under " + siteRow + "; everywhere if left out", (d, v) =>
                {
                    PlacedDef p = d;
                    p._listed = v as string == "listed";
                    p._only = p._listed ? null : Names(v);
                    return p.Restricted ? null : "要地点 ID、一串这样的，或 \"listed\"";
                });
        }
    }
}
