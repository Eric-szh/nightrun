using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class ModApi
    {
        private static void ExposePreview()
        {
            ModHelper.Expose(Id, "rules_revision", new Func<string, string>(RevisionOf));
            ModHelper.Expose(Id, "preview_gun_stats", new Func<object, Dictionary<string, object>, Dictionary<string, object>>(PreviewGun));
            ModHelper.Expose(Id, "can_fit_attachment", new Func<object, Dictionary<string, object>, string, object, Dictionary<string, object>>(CanFit));
            ModHelper.Expose(Id, "attachment_definition", new Func<string, Dictionary<string, object>>(Attachment));
        }




        private static readonly Dictionary<string, KeyValuePair<string, string>> _revisions = new Dictionary<string, KeyValuePair<string, string>>();

        private static string RevisionOf(string kind)
        {
            try
            {
                if (kind == null) return null;
                RulesConfig cfg = RunSession.Config;
                string stamp = GunRegistry.For(cfg).Key + "|" + cfg.OwnGuns + "|" + ModSettings.CaliberOverrideText;
                KeyValuePair<string, string> had;
                if (_revisions.TryGetValue(kind, out had) && had.Key == stamp) return had.Value;
                string now = RulesRevision.Of(kind, cfg, ModSettings.CaliberOverrideText);
                if (now != null) _revisions[kind] = new KeyValuePair<string, string>(stamp, now);
                return now;
            }
            catch (Exception e) { Once("rules_revision", e); return null; }
        }


        public static void RulesSettingsChanged()
        {
            var changed = new List<string>();
            foreach (string kind in new List<string>(_revisions.Keys))
            {
                string was = _revisions[kind].Value;
                if (RevisionOf(kind) != was) changed.Add(kind);
            }
            if (changed.Count > 0) Send("rules_changed", new Dictionary<string, object> { { "kinds", changed.ToArray() } });
        }




        private static Dictionary<string, object> PreviewGun(object gun, Dictionary<string, object> changes)
        {
            try
            {
                using (GunDraft d = GunDraft.Open(gun, changes))
                {
                    if (d == null) return null;
                    if (d.Refused.Count > 0) return new Dictionary<string, object> { { "refused", d.Refused.ToArray() } };

                    if (changes != null && changes.Count > 0) GunHelper.UpdateCurrentGunStats(d.Gun);
                    Dictionary<string, object> r = ReadGun(d.Gun);
                    if (r == null) return null;
                    r["slots"] = GunDraft.Describe(d.Gun);
                    var vanilla = new Dictionary<string, object>();
                    foreach (string stat in GameBridge.StatNames) vanilla[stat.ToLowerInvariant()] = GameBridge.Tag(d.Gun, "GUN_CURRENT_" + stat + "_TAG");
                    r["vanilla"] = vanilla;
                    r["tooltip"] = Tooltip(d.Gun);
                    return r;
                }
            }
            catch (Exception e) { Once("preview_gun_stats", e); return null; }
        }


        private static Dictionary<string, object> CanFit(object gun, Dictionary<string, object> changes, string slot, object attachment)
        {
            try
            {
                var real = attachment as GameItem;
                GameItem own = real == null ? ItemDraft.Known(attachment as string) : null;
                try { return CanFit(gun, changes, slot, real ?? own); }
                finally { if (own != null) own.Destroy(); }
            }
            catch (Exception e) { Once("can_fit_attachment", e); return null; }
        }

        private static Dictionary<string, object> CanFit(object gun, Dictionary<string, object> changes, string slot, GameItem mod)
        {
            using (GunDraft d = GunDraft.Open(gun, changes, slot))
            {
                if (d == null) return null;
                if (d.Refused.Count > 0) return d.Refused[0];
                if (slot != null) return d.TryPut(slot, mod) ?? GunDraft.Answer(true, slot, "");
                if (mod == null || !mod.IsTag("WEAPON_MOD_TAG")) return GunDraft.Answer(false, "", "not_attachment");

                var taken = new List<string>();
                Dictionary<string, object> first = null;
                foreach (GunSlot s in GunSlot.Of(d.Gun))
                {
                    string tag = GunSlot.TagOf(s.Type);
                    if (!s.Open || tag != null && !mod.IsTag(tag)) continue;
                    if (s.Item != null) { taken.Add(s.Name); continue; }
                    Dictionary<string, object> no = d.TryPut(s.Name, mod);
                    if (no == null) return GunDraft.Answer(true, s.Name, "");
                    if (first == null) first = no;
                }
                foreach (string name in taken)
                {
                    Dictionary<string, object> answer = CanFit(gun, changes, name, mod);
                    if ((bool)answer["fits"]) return answer;
                    if (first == null) first = answer;
                }
                return first ?? GunDraft.Answer(false, "", "no_slot");
            }
        }

        private static Dictionary<string, object> Attachment(string id)
        {
            try
            {
                GameItem item = ItemDraft.Known(id);
                if (item == null) return null;
                try
                {
                    if (!item.IsTag("WEAPON_MOD_TAG")) return null;
                    string type = "";
                    foreach (string t in new[] { "stock", "rail", "barrel", "magazine", "under_rail", "special" })
                        if (item.IsTag(GunSlot.TagOf(t))) { type = t; break; }
                    var pct = new Dictionary<string, object>();
                    var flat = new Dictionary<string, object>();
                    foreach (string stat in GameBridge.StatNames)
                    {
                        pct[stat.ToLowerInvariant()] = GameBridge.Tag(item, "GUN_" + stat + "_TAG");
                        flat[stat.ToLowerInvariant()] = GameBridge.Tag(item, "MOD_BASE_" + stat + "_TAG");
                    }
                    int rounds = 0;
                    if (type == "magazine")
                    {
                        MagSource src;
                        rounds = Magazines.Declared(GameBridge.MagInfoOf(item), out src);
                    }
                    MeleeModDef melee = MeleeMods.ByItem(id);
                    return new Dictionary<string, object>
                    {
                        { "type", type },
                        { "suppressor", !item.IsTag("MOD_SUPPRESSOR_TAG") ? 0 : item.IsGameItemType("MAKESHIFT") ? 1 : 2 },
                        { "magazine", rounds },
                        { "group", GunModHelper.GetExclusiveGroup(item) ?? "" },
                        { "pct", pct },
                        { "flat", flat },
                        { "atlas", item.spriteAtlasPath },
                        { "sprite", item.spritePath },
                        { "melee_slots", melee != null ? melee.Slots : 0 },
                    };
                }
                finally { item.Destroy(); }
            }
            catch (Exception e) { Once("attachment_definition", e); return null; }
        }
    }
}
