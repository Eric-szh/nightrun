using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnSlotItems
    {
        public static void Register(string source, Func<string, object> lookup)
        {
            var reg = (Action<string, string, Row>)lookup("register_slot_item");
            Action<string, int, object, string> add = (id, code, gives, more) =>
            {
                var row = new Row();
                if (code != 0) row["code"] = code;
                if (gives != null) row["gives"] = gives;
                if (more != null) row[more] = true;
                reg(source, id, row);
            };
            add("flashlight", 0, "dazzle", null);

            add("combat_knife", 0, null, null);
            add("combat_machete", 0, null, null);
            add("crowbar", 0, "pry", null);
            add("zerochew", 1, "half_fed", "use_from_slot");
            add("energy_drink", 2, "stamina_up", "use_from_slot");
            add("pipe_weapon", 4, "slot_guard", null);
            add("bipod", 8, new[] { "long_range", "no_point_blank" }, null);
            add("laser2", 16, "aim_stack", null);
            add("match_barrel", 16384, "aim_part", null);

            add("small_pistol_ammo_p", 32, "pierce", "any_piercing");
            add("heavy_pistol_ammo_p", 32, "pierce", null);
            foreach (string id in new[] { "mag_22", "mag_22_ext", "mag_22_high" }) add(id, 64, "spare_mag", null);
            foreach (string id in new[] { "mag_10mm", "mag_10mm_ext", "mag_10mm_high" }) add(id, 128, "spare_mag", null);
            foreach (string id in new[] { "mag_10mm_smg", "mag_10mm_smg_box", "mag_10mm_smg_high" }) add(id, 256, "spare_mag", null);
            foreach (string id in new[] { "", "_high", "_ext", "_drum", "_belt" }) add("nightrun.mag_762" + id, 32768, "spare_mag", null);
            add("stock", 512, "steady_burst", null);
            add("grip", 1024, "aim_holds_hurt", null);

            add("nightrun.lining", 0, null, null);
            add("kotton_fabric", 2048, "quiet_steps", null);
            add("nightrun.cartel_pillbox", 4096, new[] { "free_drugs", "more_dependence" }, null);
            add("hand", 8192, null, "hand");

            add(OwnTurret.Item, 65536, null, null);
            reg(source, "magnifier", new Row { { "code", 131072 }, { "cover_search", 30 } });
        }
    }
}
