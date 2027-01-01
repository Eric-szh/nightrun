using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static class ItemDraft
    {

        public const int FakeId = -1;





        public static GameItem Create(string id)
        {
            bool was = KnifeSlots.Sampling;
            KnifeSlots.Sampling = true;
            PlayerStore store = PlayerStore.Instance;
            int next = store != null ? store.currentUniqueId : 0;
            try
            {
                GameItem d = DirectoryMaster.Create<GameItem>(id);
                if (d != null) d.uniqueId = FakeId;
                return d;
            }
            finally
            {
                KnifeSlots.Sampling = was;
                if (store != null) store.currentUniqueId = next;
            }
        }


        public static GameItem Known(string id)
        {
            if (string.IsNullOrEmpty(id) || !DirectoryMaster.Has<GameItem>(id)) return null;
            return Create(id);
        }


        public static GameItem CopyOf(GameItem real)
        {
            GameItem d = Create(real.identifier);
            if (d == null) return null;
            var state = new TagSystem();
            foreach (KeyValuePair<string, TagState> kv in real.state.dict) state.dict[kv.Key] = kv.Value.Clone();
            d.state = state;
            d.itemTypes = new List<string>(real.itemTypes);
            d.itemFeatures = new List<ItemFeature>(real.itemFeatures);
            d.uniqueId = real.uniqueId != 0 ? real.uniqueId : FakeId;
            d.SyncModifiedState();
            return d;
        }
    }


    internal sealed class GunSlot
    {

        public string Name;

        public string Type;
        public GameSlotInventory Inv;
        public bool Open;
        public GameItem Item { get { return Inv.childItem; } }


        public static readonly Func<GameItem, GameInventory, bool> Shut = (item, inv) => false;


        private static readonly string[,] Panels =
        {
            { "mech_gun_tag_stock", "stock", "stock" },
            { "mech_gun_tag_rail", "rail", "rail" },
            { "mech_gun_tag_barrel", "barrel", "barrel" },
            { "mech_gun_tag_magazine", "magazine", "magazine" },
            { "mech_gun_tag_underbarrel", "under_rail", "under_rail" },
            { "mech_gun_tag_special1", "special_1", "special" },
            { "mech_gun_tag_special2", "special_2", "special" },
            { "mech_gun_tag_special3", "special_3", "special" },
        };


        public static string TagOf(string type)
        {
            switch (type)
            {
                case "stock": return "MOD_STOCK_TAG";
                case "rail": return "MOD_RAIL_TAG";
                case "barrel": return "MOD_BARREL_TAG";
                case "magazine": return "MOD_MAGAZINE_TAG";
                case "under_rail": return "MOD_UNDER_RAIL_TAG";
                case "special": return "MOD_SPECIAL_TAG";
                default: return null;
            }
        }

        public static List<GunSlot> Of(GameItem gun)
        {
            var list = new List<GunSlot>();
            PixelWindow window = gun.contentWindow;
            if (window == null) return list;
            var found = new GameSlotInventory[Panels.GetLength(0)];
            var row = window.childElement as MachineryPanelRow;
            if (row != null)
                for (int i = 0; i < found.Length; i++)
                {
                    MachineryPanel panel = row.GetPanel(Panels[i, 0]);
                    var node = panel != null ? panel.content as GraphNodeStorage : null;
                    if (node == null) continue;
                    List<GameSlotInventory> inside = GraphUtils.FindAllChildrenType<GameSlotInventory>(node);
                    if (inside.Count > 0) found[i] = inside[0];
                }
            for (int i = 0; i < found.Length; i++)
                if (found[i] != null) list.Add(new GunSlot { Name = Panels[i, 1], Type = Panels[i, 2], Inv = found[i] });
            int other = 0;
            foreach (GameSlotInventory inv in GraphUtils.FindAllChildrenType<GameSlotInventory>(window))
                if (Array.IndexOf(found, inv) < 0) list.Add(new GunSlot { Name = "other_" + (++other), Type = "other", Inv = inv });
            foreach (GunSlot s in list)
                s.Open = s.Inv.mayInventoryAddItemFunc != null && s.Inv.mayInventoryAddItemFunc != Shut;
            return list;
        }
    }




    internal sealed class GunDraft : IDisposable
    {
        public GameItem Gun;

        public readonly List<Dictionary<string, object>> Refused = new List<Dictionary<string, object>>();

        private GameItem _source;
        private readonly List<GameItem> _own = new List<GameItem>();
        private readonly List<KeyValuePair<string, GameItem>> _placed = new List<KeyValuePair<string, GameItem>>();





        public static GunDraft Open(object gun, Dictionary<string, object> changes, string empty = null)
        {
            var d = new GunDraft();
            bool done = false;
            try
            {
                var real = gun as GameItem;
                if (real == null)
                {
                    real = ItemDraft.Known(gun as string);
                    if (real == null) return null;
                    d._own.Add(real);
                }
                if (!GameBridge.IsGunItem(real)) return null;
                d._source = real;
                d.Gun = d.Blank();
                d.Fill(changes, empty);
                done = true;
                return d;
            }
            finally { if (!done) d.Dispose(); }
        }


        private GameItem Blank()
        {
            GameItem g = ItemDraft.CopyOf(_source);
            GeneralHelper.SetItemOwned(g);
            foreach (GunSlot s in GunSlot.Of(g))
            {
                s.Inv.onSlotAddItemEndFunc = null;
                s.Inv.onSlotRemoveItemEndFunc = null;
                if (s.Item != null) s.Item.Destroy();
            }
            return g;
        }

        private void Fill(Dictionary<string, object> changes, string empty)
        {
            object bare;
            bool fromBare = changes != null && changes.TryGetValue("bare", out bare) && bare is bool && (bool)bare;

            if (!fromBare)
                foreach (GunSlot s in GunSlot.Of(_source))
                    if (s.Item != null && s.Name != empty && (changes == null || !changes.ContainsKey(s.Name)) && !Put(Gun, s.Name, s.Item))
                        Refused.Add(Answer(false, s.Name, "no_slot"));
            if (changes == null) return;
            var left = new List<string>(changes.Keys);
            left.Remove("bare");

            foreach (GunSlot s in GunSlot.Of(Gun))
                if (left.Remove(s.Name) && s.Name != empty && changes[s.Name] != null) Add(s.Name, changes[s.Name]);
            foreach (string name in left)
                if (name != empty && changes[name] != null) Refused.Add(Answer(false, name, "no_slot"));
        }


        private void Add(string slot, object mod)
        {
            Dictionary<string, object> no = TryPut(slot, mod);
            if (no != null) Refused.Add(no);
        }


        public Dictionary<string, object> TryPut(string slot, object mod)
        {
            GameItem source = Source(mod);
            if (source == null || !source.IsTag("WEAPON_MOD_TAG")) return Answer(false, slot, "not_attachment");
            GunSlot s = Find(Gun, slot);
            if (s == null || !s.Open) return Answer(false, slot, "no_slot");
            string tag = GunSlot.TagOf(s.Type);
            if (tag != null && !source.IsTag(tag)) return Answer(false, slot, "wrong_slot");
            if (Put(Gun, slot, source, true)) return null;

            var with = new List<string>();
            foreach (KeyValuePair<string, GameItem> out_ in _placed)
            {
                GameItem g = Blank();
                try
                {
                    foreach (KeyValuePair<string, GameItem> p in _placed)
                        if (p.Key != out_.Key) Put(g, p.Key, p.Value);
                    if (Put(g, slot, source, true)) with.Add(out_.Key);
                }
                finally { g.Destroy(); }
            }
            return Answer(false, slot, with.Count > 0 ? "conflict" : "not_for_gun", with.ToArray());
        }

        private bool Put(GameItem gun, string slot, GameItem source, bool ask = false)
        {
            GunSlot s = Find(gun, slot);
            if (s == null || s.Item != null) return false;
            GameItem mod = ItemDraft.CopyOf(source);
            GeneralHelper.SetItemOwned(mod);
            if (ask && !s.Inv.MayHaveValidInventorySlot(mod)) { mod.Destroy(); return false; }
            s.Inv.UncheckedAccept(mod);
            if (gun == Gun) _placed.Add(new KeyValuePair<string, GameItem>(slot, source));
            return true;
        }

        private GameItem Source(object mod)
        {
            var item = mod as GameItem;
            if (item != null) return item;
            item = ItemDraft.Known(mod as string);
            if (item != null) _own.Add(item);
            return item;
        }

        private static GunSlot Find(GameItem gun, string slot)
        {
            foreach (GunSlot s in GunSlot.Of(gun)) if (s.Name == slot) return s;
            return null;
        }

        public static Dictionary<string, object> Answer(bool fits, string slot, string why, string[] with = null)
        {
            return new Dictionary<string, object> { { "fits", fits }, { "slot", slot ?? "" }, { "why", why }, { "with", with ?? new string[0] } };
        }


        public static Dictionary<string, object>[] Describe(GameItem gun)
        {
            return GunSlot.Of(gun).ConvertAll(s => new Dictionary<string, object>
            {
                { "id", s.Name }, { "type", s.Type }, { "open", s.Open }, { "item", s.Item != null ? s.Item.identifier : "" },
            }).ToArray();
        }

        public void Dispose()
        {
            if (Gun != null) Gun.Destroy();
            foreach (GameItem i in _own) i.Destroy();
            Gun = null;
            _own.Clear();
        }
    }
}
