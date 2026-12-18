using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class GameBridge
    {





        public const string GunClassTag = "nightrun.gun_class";

        public const string GunLongTag = "nightrun.gun_long";

        public const string GunOneHandTag = "nightrun.gun_one_hand";

        public const string GunRevolverTag = "nightrun.gun_revolver_feed";

        public const string GunBarrelsTag = "nightrun.gun_barrels";

        public const string CaliberDamageTag = "nightrun.caliber_damage";

        public const string CaliberNoiseTag = "nightrun.caliber_noise";

        public const string CaliberRangeTag = "nightrun.caliber_range";

        public const string CaliberFalloffTag = "nightrun.caliber_falloff";

        public const string CaliberRecoilTag = "nightrun.caliber_recoil";




        public const string CaliberAsTag = "nightrun.caliber_as";





        internal static bool IsGunItem(GameItem item)
        {
            if (item == null) return false;
            if (Pistols.Contains(item.identifier)) return true;
            return item.IsTag("WEAPON") && item.IsTag("FIREARM") && item.IsTag("GUN_CALIBER_TAG")
                && item.IsTag("GUN_CURRENT_FIREPOWER_TAG") && item.IsTag("GUN_CURRENT_ACCURACY_TAG") && item.IsTag("GUN_CURRENT_RECOIL_TAG")
                && item.IsTag("GUN_CURRENT_RELIABILITY_TAG") && item.IsTag("GUN_CURRENT_ERGONOMICS_TAG");
        }





        internal static int CaliberOf(GameItem gun)
        {
            int raw = Tag(gun, "GUN_CALIBER_TAG");
            if (gun == null) return raw;
            int cal = ModSettings.CaliberOverride.Apply(gun.identifier, raw);
            if (cal != raw && _calLogged.Add("ovr|" + gun.identifier + "|" + raw + "|" + cal))
                ProbeLog.Line("[装备] " + gun.identifier + "：口径 " + raw + " 照设置里的换口径算成 " + cal + "（数和子弹都照 " + cal + "）");
            return cal;
        }





        private const string EtchedRoundId = "lou_etched_round";







        internal static bool AmmoKeyOf(GameItem item, out int key)
        {
            key = -1;
            if (item == null) return false;
            string id = item.identifier;
            if (id == EtchedRoundId) return false;
            if (IsGrenade25(item)) return false;
            if (item.IsTag("AMMUNITION") && item.IsTag("GUN_CALIBER_TAG") && item.IsTag("AMMO_TYPE_TAG")
                && !item.IsTag("FIREARM") && !item.IsTag("CONTAINER_TAG") && !item.IsTag("AMMO_BOX_TAG"))
            {
                int cal = Tag(item, "GUN_CALIBER_TAG");
                AmmoKind kind;
                if (cal > 0 && cal < AmmoKeys.Stride && KindOf(StrTag(item, "AMMO_TYPE_TAG"), out kind))
                {
                    key = AmmoKeys.Key(cal, kind);
                    return true;
                }
                if (_oddAmmo.Add(id)) ProbeLog.Line("[装备] " + id + " 带弹药标签但读不出：口径 " + cal + " 弹种 " + StrTag(item, "AMMO_TYPE_TAG") + "，不算备弹");
            }
            return Ammo.TryGetValue(id, out key);
        }

        private static readonly HashSet<string> _oddAmmo = new HashSet<string>();





        internal static bool IsPiercingAmmo(GameItem item)
        {
            int key;
            return item != null && AmmoKeyOf(item, out key) && AmmoKeys.Kind(key) == AmmoKind.Piercing;
        }


        internal static Passive PassiveOfItem(GameItem item)
        {
            return item == null ? Passive.None : Abilities.PassiveOf(item.identifier, IsPiercingAmmo(item));
        }


        internal static bool IsUtilityItem(GameItem item)
        {
            return item != null && Abilities.IsUtility(item.identifier, IsPiercingAmmo(item));
        }


        private static bool KindOf(string type, out AmmoKind kind)
        {
            switch (type)
            {
                case "NORMAL_AMMO": kind = AmmoKind.Standard; return true;
                case "ARMOR_PIERCING_AMMO": kind = AmmoKind.Piercing; return true;
                case "NON_LETHAL_AMMO": kind = AmmoKind.NonLethal; return true;
                case "AIRBURST_AMMO": kind = AmmoKind.Airburst; return true;
                default: kind = AmmoKind.Standard; return false;
            }
        }

        internal static string StrTag(GameItem item, string tag)
        {
            TagState t = item != null && item.IsTag(tag) ? item.GetTagReadonly(tag) : null;
            return t != null ? t.GetString() : null;
        }


        private static readonly Dictionary<int, CaliberStats> _declared = new Dictionary<int, CaliberStats>();
        private static readonly HashSet<string> _calLogged = new HashSet<string>();





        internal static int DamageTag(GameItem item)
        {
            TagState t = item != null && item.IsTag(CaliberDamageTag) ? item.GetTagReadonly(CaliberDamageTag) : null;
            if (t == null) return 0;
            float f = t.GetFloat();
            if (f != 0f && !float.IsNaN(f) && !float.IsInfinity(f)) return (int)Math.Round(f * Calibers.TagDamageScale, MidpointRounding.AwayFromZero);
            return t.GetInt() * Calibers.TagDamageScale;
        }


        private static CaliberStats DeclaredOn(GameItem item, RulesConfig cfg)
        {
            if (item == null || !item.IsTag(CaliberDamageTag)) return null;
            CaliberStats ten;
            Calibers.Builtin(Calibers.Fallback, cfg, out ten);
            var s = new CaliberStats
            {
                Damage = DamageTag(item),
                Noise = item.IsTag(CaliberNoiseTag) ? Tag(item, CaliberNoiseTag) : ten.Noise,
                RangeMax = item.IsTag(CaliberRangeTag) ? Tag(item, CaliberRangeTag) : ten.RangeMax,
                FalloffPerCell = item.IsTag(CaliberFalloffTag) ? Tag(item, CaliberFalloffTag) : ten.FalloffPerCell,
                RecoilWater = item.IsTag(CaliberRecoilTag) ? Tag(item, CaliberRecoilTag) : 0,
            };
            string fixedNote = Calibers.Sanitize(s);
            if (fixedNote != null && _calLogged.Add("fix|" + item.identifier))
                ProbeLog.Line("[装备] " + item.identifier + " 挂的口径数有坏值，已纠正：" + fixedNote);
            return s;
        }


        private static readonly Dictionary<int, int> _declaredAs = new Dictionary<int, int>();


        private static int AsOn(GameItem item)
        {
            if (item == null || !item.IsTag(CaliberAsTag)) return 0;
            int v = Tag(item, CaliberAsTag);
            if (Calibers.IsAsTarget(v)) return v;
            if (_calLogged.Add("as|" + item.identifier))
                ProbeLog.Line("[装备] " + item.identifier + " 的 " + CaliberAsTag + " 是 " + v + "，不是能指的口径（" + string.Join("、", Array.ConvertAll(Calibers.AsTargets, x => x.ToString())) + "），不认");
            return 0;
        }


        private static void LearnCaliber(GameItem item, RulesConfig cfg)
        {
            int key;
            if (item == null || (!item.IsTag(CaliberDamageTag) && !item.IsTag(CaliberAsTag)) || !AmmoKeyOf(item, out key)) return;
            int cal = AmmoKeys.Caliber(key);
            if (Calibers.IsBuiltin(cal)) return;
            int asCal = AsOn(item);
            if (asCal > 0)
            {
                int hadAs;
                if (!_declaredAs.TryGetValue(cal, out hadAs))
                {
                    _declaredAs[cal] = asCal;
                    ProbeLog.Line("[装备] 口径 " + cal + " 由 " + item.identifier + " 挂 " + CaliberAsTag + "：照口径 " + asCal + " 给数");
                }
                else if (hadAs != asCal && _calLogged.Add("dupas|" + cal + "|" + item.identifier))
                    ProbeLog.Line("[装备] 口径 " + cal + " 另有 " + item.identifier + " 挂了 " + CaliberAsTag + " = " + asCal + "，照先见到的（" + hadAs + "）");
            }
            if (!item.IsTag(CaliberDamageTag)) return;
            CaliberStats s = DeclaredOn(item, cfg);
            CaliberStats had;
            if (!_declared.TryGetValue(cal, out had))
            {
                _declared[cal] = s;
                ProbeLog.Line("[装备] 口径 " + cal + " 由 " + item.identifier + " 声明：" + s);
            }
            else if (had.ToString() != s.ToString() && _calLogged.Add("dup|" + cal + "|" + item.identifier))
                ProbeLog.Line("[装备] 口径 " + cal + " 另有 " + item.identifier + " 声明了不一样的数（" + s + "），照先见到的（" + had + "）");
        }





        private static void LearnCalibers(List<GameItem> items, RulesConfig cfg)
        {
            if (items == null) return;
            foreach (GameItem it in items)
            {
                try { LearnCaliber(it, cfg); }
                catch (Exception e)
                {
                    string who = it.identifier ?? "（没有 id 的物品）";
                    if (_calLogged.Add("err|" + who))
                        ProbeLog.Line("!! [装备] 读 " + who + " 的口径数出错，跳过这一件：" + e.GetType().Name + ": " + e.Message);
                }
            }
        }






        private static CaliberStats DeclaredFor(GameItem gun, int cal, RulesConfig cfg, List<GameItem> carried, out int asCal)
        {
            asCal = AsOn(gun);
            if (asCal > 0) return null;
            CaliberStats s = DeclaredOn(gun, cfg);
            if (s != null) return s;
            LearnCalibers(carried, cfg);
            if (_declaredAs.TryGetValue(cal, out asCal)) return null;
            if (_declared.TryGetValue(cal, out s)) return s;


            if (!_scanning || !_storeSwept)
            {
                List<GameItem> all = null;
                try { all = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllItems() : null; }
                catch (Exception e)
                {
                    if (_calLogged.Add("err|all")) ProbeLog.Line("!! [装备] 读店里物品清单出错，店里的子弹口径没认：" + e.GetType().Name + ": " + e.Message);
                }
                if (_scanning) _storeSwept = true;
                LearnCalibers(all, cfg);
            }
            if (_declaredAs.TryGetValue(cal, out asCal)) return null;
            return _declared.TryGetValue(cal, out s) ? s : null;
        }


        internal static CaliberStats DevLearnCalibers(List<GameItem> items, int cal, RulesConfig cfg)
        {
            _declared.Remove(cal);
            LearnCalibers(items, cfg);
            CaliberStats s;
            _declared.TryGetValue(cal, out s);
            _declared.Remove(cal);
            return s;
        }


        internal static GunTraits TraitsOf(GameItem gun, RulesConfig cfg, List<GameItem> carried)
        {
            var t = new GunTraits();
            string cls = StrTag(gun, GunClassTag);
            if (cls != null)
            {
                t.ClassMark = cls.Trim().ToLowerInvariant();
                if (!Weapons.KnownClassMark(t.ClassMark, cfg) && _calLogged.Add("cls|" + gun.identifier + "|" + cls))
                    ProbeLog.Line("[装备] " + gun.identifier + " 的 " + GunClassTag + " 是 \"" + cls + "\"，不认识，按默认分类");
            }
            t.LongMark = gun.IsTag(GunLongTag);
            t.OneHandMark = gun.IsTag(GunOneHandTag);
            t.RevolverMark = gun.IsTag(GunRevolverTag);
            if (gun.IsTag(GunBarrelsTag))
            {
                t.BarrelMark = Tag(gun, GunBarrelsTag);
                bool shotgun = CaliberOf(gun) == 12 || t.ClassMark == "shotgun";
                if ((!Barrels.Valid(t.BarrelMark) || !shotgun) && _calLogged.Add("bar|" + gun.identifier + "|" + t.BarrelMark))
                    ProbeLog.Line("[装备] " + gun.identifier + " 的 " + GunBarrelsTag + " 是 " + t.BarrelMark + (shotgun ? "，只认 2 到 4" : "，这把不是霰弹枪") + "，不起作用");
            }
            t.PistolGrip = HasChild(gun, GunParts.PistolGripId);

            try { GridShape s = gun.shape; if (s != null) t.BareLength = Math.Max(s.width, s.height); } catch (Exception) { }
            int cal = CaliberOf(gun);
            if (!Calibers.IsBuiltin(cal)) { int asCal; t.Declared = DeclaredFor(gun, cal, cfg, carried, out asCal); t.CaliberAs = asCal; }
            t.Style = NightStats(gun, cfg)[GunMods.Style];
            t.Mag = MagOf(gun);
            t.Fitted = ChildIds(gun);
            t.FxTag = StrTag(gun, SignatureGuns.FxTag);
            return t;
        }






        internal static MagInfo MagOf(GameItem gun)
        {
            if (gun == null) return null;
            foreach (GameItem child in gun.FindAllChildItems())
            {
                if (child == null || !child.IsTag("WEAPON_MOD_TAG") || !child.IsTag("MOD_MAGAZINE_TAG")) continue;
                var m = new MagInfo { Id = child.identifier, Tag = Tag(child, Magazines.CapacityTag), FirepowerPct = Tag(child, "GUN_FIREPOWER_TAG") };
                if (Magazines.VanillaRounds(m.Id) > 0) return m;
                try { m.Text = child.shortDescription; } catch (Exception) { }
                if (string.IsNullOrEmpty(m.Text))
                {
                    try { m.Text = LocHelper.GetLocalizedOrDefault("Item", "item_" + m.Id + "_desc", "", new object[0]); } catch (Exception) { }
                }
                if (_calLogged.Add("mag|" + m.Id))
                    ProbeLog.Line("[装备] 别的 mod 的弹匣 " + m.Id + "：标记 " + m.Tag + "，火力加成 " + m.FirepowerPct + "%，说明\"" + m.Text + "\"，说明里读出 " + Magazines.ReadText(m.Text) + " 发（-1 是读不出）");
                return m;
            }
            return null;
        }


        public const string TacticalLightId = "gsx_tactical_light";


        public const string XrayScannerId = "xray_scanner";






        internal static WeaponSpec GunSpec(GameItem item, RulesConfig cfg, List<GameItem> carried = null, bool noMag = false)
        {
            if (!IsGunItem(item)) return null;
            bool gl = HasChild(item, Abilities.UnderGlId);
            int[] s = NightStats(item, cfg);
            GunTraits traits = TraitsOf(item, cfg, carried);
            if (noMag) traits.Mag = null;
            WeaponSpec w = Weapons.Gun(item.identifier, CaliberOf(item),
                s[GunMods.Fp], s[GunMods.Acc], s[GunMods.Rec], s[GunMods.Rel], s[GunMods.Ergo], cfg, Tag(item, "GUN_SIZE_TAG"), ExternalMods(item), Tag(item, "GUN_SUPPRESSED_TAG"),
                traits);
            w.TacticalLight = HasTacticalLight(item);
            w.Parts = GunParts.Of(id => HasChild(item, id));
            w.RedDot = HasWatchSight(item);
            w.GripGel = HasChild(item, Abilities.GripGelId);
            w.NightOwl = HasChild(item, Abilities.NightOwlId);
            w.LaserOnGun = HasChild(item, Abilities.LaserId);
            w.LaserPointer = HasChild(item, Abilities.LaserToyId);
            w.UnderGL = gl;
            FillCare(w, item);
            GearWindow.GuardGrip(item);
            _fitted.Add(w, FittedOf(item));
            return w;
        }


        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<WeaponSpec, string> _fitted
            = new System.Runtime.CompilerServices.ConditionalWeakTable<WeaponSpec, string>();

        private static List<string> ChildIds(GameItem gun)
        {
            var ids = new List<string>();
            foreach (GameItem child in gun.FindAllChildItems()) if (child != null) ids.Add(child.identifier);
            return ids;
        }

        private static string FittedOf(GameItem gun)
        {
            List<string> ids = ChildIds(gun);
            ids.Sort(StringComparer.Ordinal);
            return string.Join(",", ids.ToArray());
        }





        internal static void RefreshRefitted(Carried c, RulesConfig cfg, Rules.Battle battle)
        {
            if (c == null) return;
            foreach (HandOption o in c.Options)
            {
                string was;
                if (o == null || !o.IsGun || o.Item == null || !_fitted.TryGetValue(o.Held.Weapon, out was)) continue;
                if (was != FittedOf(o.Item)) RefreshGun(o, cfg, battle, "枪上装的东西变了");
            }
        }


        private static readonly string[] StatNames = { "FIREPOWER", "ACCURACY", "RECOIL", "RELIABILITY", "ERGONOMICS", "STYLE" };






        internal static int[] NightStats(GameItem gun, RulesConfig cfg)
        {
            SignatureGunDef signature = SignatureGuns.Of(gun.identifier, ChildIds(gun));
            if (signature != null) return SignatureStats(signature, gun, cfg);
            VanillaGun vanilla = GunMods.Gun(gun.identifier);
            var mods = new List<GameItem>();
            foreach (GameItem child in gun.FindAllChildItems())
                if (child != null && child.IsTag("WEAPON_MOD_TAG")) mods.Add(child);
            var v = new int[6];
            for (int k = 0; k < 6; k++)
            {
                string baseTag = "GUN_" + StatNames[k] + "_TAG", flatTag = "MOD_BASE_" + StatNames[k] + "_TAG";
                int sumPct = 0, sumFlat = 0, dropPct = 0, dropFlat = 0;
                foreach (GameItem m in mods)
                {
                    int p = Tag(m, baseTag), f = Tag(m, flatTag);
                    sumPct += p; sumFlat += f;
                    if (k == GunMods.Fp && m.identifier == Abilities.UnderGlId) { dropPct = p; dropFlat = f; }
                }
                v[k] = GunMods.NightStat(Tag(gun, "GUN_CURRENT_" + StatNames[k] + "_TAG"), Tag(gun, baseTag),
                    vanilla != null ? vanilla.Base[k] : 0, sumPct, sumFlat, dropPct, dropFlat, cfg);
            }
            return v;
        }


        private static int[] SignatureStats(SignatureGunDef row, GameItem gun, RulesConfig cfg)
        {
            var itemBase = new int[6];
            var current = new int[6];
            var fitted = new List<FittedPart>();
            for (int k = 0; k < 6; k++)
            {
                itemBase[k] = Tag(gun, "GUN_" + StatNames[k] + "_TAG");
                current[k] = Tag(gun, "GUN_CURRENT_" + StatNames[k] + "_TAG");
            }
            foreach (GameItem child in gun.FindAllChildItems())
            {
                if (child == null || !child.IsTag("WEAPON_MOD_TAG")) continue;
                var p = new FittedPart { Id = child.identifier };
                for (int k = 0; k < 6; k++)
                {
                    p.Pct[k] = Tag(child, "GUN_" + StatNames[k] + "_TAG");
                    p.Flat[k] = Tag(child, "MOD_BASE_" + StatNames[k] + "_TAG");
                }
                fitted.Add(p);
            }
            return SignatureGuns.Stats(row, FreshBase(gun.identifier), itemBase, current, fitted, cfg);
        }

        private static readonly Dictionary<string, int[]> _freshBase = new Dictionary<string, int[]>();


        private static int[] FreshBase(string id)
        {
            int[] v;
            if (_freshBase.TryGetValue(id, out v)) return v;
            v = null;
            _freshBase[id] = null;
            ProbeLog.Try("新造基础值 " + id, () =>
            {
                GameItem g = DirectoryMaster.Create<GameItem>(id);
                if (g == null) return;
                try
                {
                    var s = new int[6];
                    for (int k = 0; k < 6; k++) s[k] = Tag(g, "GUN_" + StatNames[k] + "_TAG");
                    v = s;
                }
                finally { g.Destroy(); }
            });
            _freshBase[id] = v;
            return v;
        }





        internal static bool IsGrenade25(GameItem item)
        {
            if (item == null) return false;
            if (item.identifier == Abilities.Grenade25Id) return true;
            return item.IsTag("AMMUNITION") && item.IsTag("GUN_CALIBER_TAG") && !item.IsTag("FIREARM") && !item.IsTag("CONTAINER_TAG") && !item.IsTag("AMMO_BOX_TAG")
                && Tag(item, "GUN_CALIBER_TAG") == Calibers.UnderGrenadeCaliber;
        }


        internal static AmmoKind Grenade25Kind(GameItem item)
        {
            AmmoKind k;
            if (item != null && item.identifier != Abilities.Grenade25Id && item.IsTag("AMMO_TYPE_TAG") && KindOf(StrTag(item, "AMMO_TYPE_TAG"), out k)) return k;
            return AmmoKind.Standard;
        }





        public static int[] CountGrenades25By()
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            var n = new int[AmmoKeys.Count];
            if (owned != null)
                foreach (GameItem it in owned)
                    if (IsGrenade25(it)) n[(int)Grenade25Kind(it)] += AmmoRounds(it);
            return n;
        }


        public static int CountGrenades25() { return UnderRounds.Total(CountGrenades25By()); }





        public static void ConsumeGrenade25(AmmoKind kind)
        {
            List<GameItem> owned = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            GameItem pick = null;
            int pickHave = int.MaxValue;
            if (owned != null)
                foreach (GameItem it in owned)
                {
                    if (!IsGrenade25(it) || Grenade25Kind(it) != kind) continue;
                    int have = AmmoRounds(it);
                    if (have <= 0) continue;
                    int l, m;
                    bool used = RoundsLeft(it, out l, out m);
                    int rank = used ? have : 1000 + have;
                    if (rank < pickHave) { pick = it; pickHave = rank; }
                }
            if (pick == null) { ProbeLog.Line("!! [下挂] 补下挂（" + kind + "），背包、口袋、地面上找不到这种 25 毫米榴弹，没有扣到物品"); return; }
            int rounds = AmmoRounds(pick), units = Math.Max(1, pick.unitCount), left, max;
            if (RoundsLeft(pick, out left, out max))
            {
                if (rounds <= 1) pick.Destroy();
                else WriteRounds(pick, max, rounds - 1);
            }
            else if (units > 1) pick.SetUnitCount(units - 1);
            else if (PerItemOf(pick) <= 1) pick.Destroy();
            else
            {
                UseCountHelper.InitUseCountItem(pick, PerItemOf(pick), false, true, false, 0, 0);
                UseCountHelper.SetCurrentUseCount(pick, PerItemOf(pick) - 1);
            }
            ProbeLog.Line("[下挂] 补下挂，当场从 " + pick.identifier + "（uniqueId " + pick.uniqueId + "，原有 " + rounds + " 发）扣 1 发");
        }








        internal static bool RefreshGun(HandOption o, RulesConfig cfg, Rules.Battle battle, string why)
        {
            if (o == null || !o.IsGun || o.Item == null) return false;
            WeaponSpec old = o.Held.Weapon;
            WeaponSpec w = GunSpec(o.Item, cfg);
            if (w == null) return false;
            w.CarryState(old);
            if (!Calibers.IsBuiltin(w.Caliber))
            {
                w.Damage = old.Damage; w.Noise = old.Noise; w.RangeMax = old.RangeMax; w.FalloffPerCell = old.FalloffPerCell; w.CaliberUnadapted = old.CaliberUnadapted; w.PelletByCaliber = old.PelletByCaliber;
            }
            bool changed = w.ShotsPerAction != old.ShotsPerAction || w.Magazine != old.Magazine || w.HitPct != old.HitPct || w.OverflowHitExtra != old.OverflowHitExtra || w.JamPermille != old.JamPermille
                || w.RecoilReleasePermille != old.RecoilReleasePermille || w.ReloadCost != old.ReloadCost || w.FreeAims != old.FreeAims || w.Noise != old.Noise
                || w.TacticalLight != old.TacticalLight || w.RedDot != old.RedDot || w.LaserPointer != old.LaserPointer || w.Parts != old.Parts || w.Long != old.Long || w.UnderGL != old.UnderGL;
            o.Held.Weapon = w;
            if (!w.EatsCells && o.Held.Loaded > w.Magazine) o.Held.Loaded = w.Magazine;
            o.Detail = GunDetail(w);
            if (battle != null && battle.Player != null && battle.Player.Hands != null)
            {
                foreach (HeldItem h in battle.Player.Hands)
                {
                    if (h == null || h.Weapon != old) continue;
                    h.Weapon = w;
                    if (!w.EatsCells && h.Loaded > w.Magazine) h.Loaded = w.Magazine;
                }
            }
            if (changed)
                ProbeLog.Line("[装备] " + why + "：" + o.Item.identifier + " 照现在的样子重读（uniqueId " + o.Item.uniqueId + "）：一次 " + old.ShotsPerAction + " → " + w.ShotsPerAction
                    + " 发，弹匣 " + old.Magazine + " → " + w.Magazine + "，命中 " + old.HitPct + " → " + w.HitPct + "，卡壳千分之 " + old.JamPermille + " → " + w.JamPermille);
            return changed;
        }


        internal static int RefreshGuns(Carried c, RulesConfig cfg, Rules.Battle battle, string why)
        {
            if (c == null) return 0;
            int n = 0;
            foreach (HandOption o in c.Options) if (RefreshGun(o, cfg, battle, why)) n++;
            return n;
        }










        public const string CareKeyPrefix = "nightrun.care.";

        public const string GunPartId = "gun_part";


        public static int ReadCare(GameItem gun)
        {
            if (gun == null || gun.uniqueId == 0) return 1000;
            return Math.Max(0, Math.Min(1000, ModHelper.GetModDataInt(NightRunMod.Id, CareKeyPrefix + gun.uniqueId, 1000)));
        }


        public static void WriteCare(GameItem gun, int care)
        {
            if (gun == null) return;
            ModHelper.SetModDataInt(NightRunMod.Id, CareKeyPrefix + gun.GetUniqueID(), Math.Max(0, Math.Min(1000, care)));
        }


        private static void FillCare(WeaponSpec w, GameItem gun)
        {
            if (w == null || gun == null) return;
            w.Care = ReadCare(gun);
            w.Repairability = Tag(gun, "GUN_REPAIRBILITY_TAG");
        }




        public static int WriteCareBack(IEnumerable<HandOption> guns, RulesConfig cfg)
        {
            int n = 0;
            foreach (HandOption o in guns)
            {
                if (o == null || o.Item == null || !o.IsGun) continue;
                int care = o.Held.Weapon.Care;
                if (care == o.CareAtStart) continue;
                WriteCare(o.Item, care);
                ProbeLog.Line("[保养] " + o.Name + "（uniqueId " + o.Item.uniqueId + "）保养度 " + Weapons.CarePercent(o.CareAtStart) + "% → "
                    + Weapons.CarePercent(care) + "%，记进 mod 数据（" + CareKeyPrefix + o.Item.uniqueId + " = " + care + "）");
                o.CareAtStart = care;
                n++;
            }
            return n;
        }





        public static GameItem FindGunPart(bool carriedOnly = false)
        {
            List<GameItem> carried = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            GameItem found = FirstGunPart(carried);
            if (found != null || carriedOnly) return found;
            return FirstGunPart(PlayerStore.Instance != null ? PlayerStore.Instance.FindAllItem(true) : null);
        }


        public static int CountGunParts()
        {
            var seen = new HashSet<GameItem>();
            int n = 0;
            List<GameItem> carried = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            List<GameItem> store = PlayerStore.Instance != null ? PlayerStore.Instance.FindAllItem(true) : null;
            foreach (List<GameItem> list in new[] { carried, store })
            {
                if (list == null) continue;
                foreach (GameItem item in list)
                    if (item != null && item.identifier == GunPartId && GeneralHelper.IsItemOwned(item) && !BehindLock(item) && seen.Add(item)) n += Math.Max(1, item.unitCount);
            }
            return n;
        }


        public static int CountCarriedGunParts()
        {
            int n = 0;
            List<GameItem> carried = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (carried != null)
                foreach (GameItem item in carried)
                    if (item != null && item.identifier == GunPartId && GeneralHelper.IsItemOwned(item) && !BehindLock(item)) n += Math.Max(1, item.unitCount);
            return n;
        }


        public static void DevDropCarriedParts()
        {
            List<GameItem> carried = EmporiumEntry.Instance != null ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : null;
            if (carried == null) return;
            foreach (GameItem item in new List<GameItem>(carried))
                if (item != null && item.identifier == GunPartId) item.Destroy();
        }

        private static GameItem FirstGunPart(List<GameItem> items)
        {
            if (items == null) return null;
            foreach (GameItem item in items)
                if (item != null && item.identifier == GunPartId && GeneralHelper.IsItemOwned(item) && !BehindLock(item)) return item;
            return null;
        }





        public static bool CleanGun(HandOption o, bool carriedOnly, out GameItem usedUp, out string why)
        {
            why = "";
            usedUp = null;
            if (o == null || o.Item == null || !o.IsGun) { why = "不是枪"; return false; }
            if (o.Held.Weapon.Care >= 1000) { why = "保养度已满"; return false; }
            GameItem part = FindGunPart(carriedOnly);
            if (part == null) { why = "没有枪械零件"; return false; }
            int before = o.Held.Weapon.Care;
            bool carried = EmporiumEntry.Instance != null && EmporiumEntry.Instance.GetAllAfterhourOwnedItems().Contains(part);
            int count = Math.Max(1, part.unitCount);
            if (count > 1) part.SetUnitCount(count - 1);
            else { usedUp = part; part.Destroy(); }
            o.Held.Weapon.Care = 1000;
            o.CareAtStart = 1000;
            WriteCare(o.Item, 1000);
            ProbeLog.Line("[保养] 清理 " + o.Name + "（uniqueId " + o.Item.uniqueId + "）：保养度 " + Weapons.CarePercent(before) + "% → 100%，用掉"
                + (carried ? "携带的" : "店里的") + "枪械零件 1 个（那一叠原有 " + count + " 个）");
            return true;
        }
    }
}
