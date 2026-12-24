using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class BoxKindDef
    {
        public string Id;
        public string NameKey;

        public bool Standing;
    }






    public sealed class RoomTheme
    {
        public string Id;
        public string NameKey;

        public string Look;

        public SiteLootTable Table;

        public RulesConfig.SiteLootRow Row;

        public Dictionary<string, string> ItemKind = new Dictionary<string, string>();

        public string[] Rules = new string[0];




        public string VaultKind;
        public SiteLootTable VaultTable;
        public RulesConfig.SiteLootRow VaultRow;

        public int MercZone;

        public int CardDept;

        public bool Outside;
    }


    public static class RoomThemes
    {
        private static readonly Dictionary<string, RoomTheme> _themes = new Dictionary<string, RoomTheme>();
        private static readonly Dictionary<string, BoxKindDef> _kinds = new Dictionary<string, BoxKindDef>();

        public static void RegisterKind(BoxKindDef k)
        {
            if (k == null || string.IsNullOrEmpty(k.Id)) throw new ArgumentException("箱子种类要有 id");
            lock (_kinds) _kinds[k.Id] = k;
        }

        public static void Register(RoomTheme t)
        {
            if (t == null || string.IsNullOrEmpty(t.Id)) throw new ArgumentException("主题要有 id");
            if (t.Table == null || t.Row == null) throw new ArgumentException("主题 " + t.Id + " 要有自己的货表和一行数");
            foreach (KeyValuePair<string, string> e in t.ItemKind)
                if (!_kinds.ContainsKey(e.Value)) throw new ArgumentException("主题 " + t.Id + " 里 " + e.Key + " 写的箱子种类 " + e.Value + " 没登记");
            lock (_themes) _themes[t.Id] = t;
            lock (SiteLoot.ThemedTables) SiteLoot.ThemedTables[t.Table.Id] = t.Table;
            lock (_rows) _rows[t.Table.Id] = t.Row;
            if (t.VaultKind != null)
            {
                if (!_kinds.ContainsKey(t.VaultKind)) throw new ArgumentException("主题 " + t.Id + " 的隔间箱子种类 " + t.VaultKind + " 没登记");
                if (t.VaultTable == null || t.VaultRow == null) throw new ArgumentException("主题 " + t.Id + " 写了隔间却没给隔间的货表和一行数");
                lock (SiteLoot.ThemedTables) SiteLoot.ThemedTables[t.VaultTable.Id] = t.VaultTable;
                lock (_rows) _rows[t.VaultTable.Id] = t.VaultRow;
            }
        }


        private static readonly Dictionary<string, RulesConfig.SiteLootRow> _rows = new Dictionary<string, RulesConfig.SiteLootRow>();


        public static RulesConfig.SiteLootRow RowOfTable(string tableId)
        {
            RulesConfig.SiteLootRow r;
            return tableId != null && _rows.TryGetValue(tableId, out r) ? r : null;
        }

        public static RoomTheme Get(string id)
        {
            RoomTheme t;
            if (id == null || !_themes.TryGetValue(id, out t)) throw new ArgumentException("没登记的房间主题：" + (id ?? "（空）"));
            return t;
        }


        public static RoomTheme Find(string id)
        {
            RoomTheme t;
            return id != null && SiteLoot.ThemedTables != null && _themes.TryGetValue(id, out t) ? t : null;
        }


        public static bool Standing(string kind)
        {
            BoxKindDef k;
            return kind != null && SiteLoot.ThemedTables != null && _kinds.TryGetValue(kind, out k) && k.Standing;
        }

        public static bool Has(string id) { return id != null && _themes.ContainsKey(id); }

        public static BoxKindDef Kind(string id)
        {
            BoxKindDef k;
            if (id == null || !_kinds.TryGetValue(id, out k)) throw new ArgumentException("没登记的箱子种类：" + (id ?? "（空）"));
            return k;
        }


        public static string KindOf(RoomTheme t, string itemId)
        {
            string k;
            return t != null && t.ItemKind.TryGetValue(itemId, out k) ? k : null;
        }
    }
}
