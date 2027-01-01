using System;
using System.Collections.Generic;

namespace NightRun.Rules
{


    public enum WeaponClass { Unarmed, Blunt, Blade, HeavyBlade, Shock, Gun }





    public enum FireMode { Burst, Single, Sweep, Grenade, Triple, Band, Pour, OneBarrel, AllBarrels, Stun, Harm }






    public enum MeleeTier { None, Shard, Kitchen, Tool, Fighting, Chopper, Blunt, Shock }






    public enum ZapKind { None, Baton, Tazer, StunGun }






    public sealed class WeaponSpec
    {
        public string Id;

        public int No;

        public PierceRule GunPierce;
        public WeaponClass Class;
        public int Damage;
        public bool TwoHanded;
        public bool Long;
        public int Size;
        public int Attachments;
        public int Bulk { get { return Size + Attachments; } }
        public int Suppressed;

        public bool NightOwl;




        public bool TacticalLight;




        public bool RedDot;

        public GunPart Parts;
        public GunPartFx PartFx { get { return GunParts.Fx(Parts); } }

        public GunSpecial Special;

        public bool FreeReloadReady;

        public bool LaserPointer;

        public bool GripGel;

        public bool LaserOnGun;




        public int Style;

        public bool Counter;



        public MeleeFx Fx;
        public bool Has(MeleeFx f) { return (Fx & f) == f && f != MeleeFx.None; }

        public int MeleeHitMod;

        public int Dodge;

        public int Pierce;
        public int Tear;

        public int LightPct;
        public int LightStamina;

        public int BleedPct;

        public bool ThroughCover;

        public int PainPct = 100;

        public MeleeMod Mods;

        public int SharpWearPct = 100;

        public bool FreeFirstLight;

        public int SpotPlus;

        public int DrawCost;

        public int DrawFirstHit;

        public int SneakPlusPct;

        public int Reach = 1;

        public int ModSlots;

        public MeleeCondition Condition = MeleeCondition.None;
        public int ConditionPct;


        public int Caliber;




        public bool CaliberUnadapted;





        public bool Cell;




        public ZapKind Zap;

        public int CellUse;

        public bool EatsCells { get { return Cell || Zap != ZapKind.None; } }

        public bool Smg { get { return Kind == GunKind.Smg; } }

        public bool Shotgun { get { return Kind == GunKind.Shotgun; } }

        public GunKind Kind;

        public bool Heavy;




        public bool Grenade { get { return IsGun && Calibers.IsGrenade(Caliber); } }
        public int HitPct;

        public int OverflowHitExtra;

        public int OverflowHitPct { get { return HitPct + OverflowHitExtra; } }
        public int ShotsPerAction;
        public int Magazine;

        public MagSource MagazineSource;





        public int RecoilWater;
        public int RecoilReleasePermille;




        public FireMode Mode;

        public string ModeId { get { return FireModes.IdOf(Mode); } set { Mode = FireModes.NumberOf(value); } }

        public bool Has(FireMode m)
        {

            if (Zap == ZapKind.Baton) return m == FireMode.Stun || m == FireMode.Harm;
            if (m == FireMode.Stun || m == FireMode.Harm) return false;
            if (m == FireMode.OneBarrel || m == FireMode.AllBarrels) return Barrels > 0;
            if (m == FireMode.Burst) return Barrels == 0;
            if (m == FireMode.Grenade) return CanUnder;
            if (m == FireMode.Pour) return IsGun && !Grenade && ShotsPerAction >= 2 && PartFx.Pour;
            FireModeDef d = FireModeDef.Of(m);
            return d != null && IsGun && !Grenade && ShotsPerAction >= d.MinShots && (d.Rounds <= 1 || d.Rounds <= Magazine) && Array.IndexOf(ModesOf(), m) >= 0;
        }

        public bool CanSingle { get { return Has(FireMode.Single); } }
        public bool CanSweep { get { return Has(FireMode.Sweep); } }




        public bool UnderGL;




        public int UnderLoaded;




        public AmmoKind UnderKind;

        public bool CanUnder { get { return IsGun && UnderGL && !Grenade; } }

        public System.Collections.Generic.List<FireMode> ModesList()
        {
            var list = new System.Collections.Generic.List<FireMode>();
            if (Zap == ZapKind.Baton) { list.Add(FireMode.Stun); list.Add(FireMode.Harm); return list; }
            foreach (FireMode m in ModesOf()) if (Has(m)) list.Add(m);
            if (Barrels > 0) { list.Add(FireMode.OneBarrel); list.Add(FireMode.AllBarrels); }
            else if (!list.Contains(FireMode.Burst)) list.Add(FireMode.Burst);
            if (Has(FireMode.Pour)) list.Add(FireMode.Pour);
            if (CanUnder) list.Add(FireMode.Grenade);
            return list;
        }

        public bool HasModes
        {
            get
            {
                int shots = Math.Max(1, ShotsPerAction);
                foreach (FireMode m in ModesList())
                {
                    int from = FireModeDef.Of(m).ButtonFrom;
                    if (from > 0 && shots >= from) return true;
                }
                return false;
            }
        }

        public FireMode ModeNow { get { return Has(Mode) ? Mode : !FireModes.IsOwn(Mode) && Has(FireMode.Single) ? FireMode.Single : PlainMode; } }

        internal FireMode PlainMode { get { return Zap == ZapKind.Baton ? FireMode.Stun : Barrels > 0 ? FireMode.OneBarrel : FireModes.Default.Mode; } }

        public bool UnderNow { get { return ModeNow == FireMode.Grenade; } }

        public bool FiresGrenade { get { return Grenade || UnderNow; } }
        public int JamPermille;




        public bool Runaway;




        public bool RevolverFeed;


        public int Reliability = 50;
        public int RecoilControl;
        public int Noise;
        public int RangeMin;
        public int RangeMax;
        public int FalloffPerCell;
        public int PointBlankPenalty;
        public bool FreeReload;
        public int ReloadCost;
        public int ReloadFreeFrom;
        public int ReloadSlowBelow;
        public int FreeAims;
        public int FreeAimNextFrom;
        public int FreeReloads;
        public bool CheapSkills;
        public int BoltCost;
        public bool BoltOpen;
        public int Pellets;
        public int Barrels;
        public int StatsCal;
        public int StatsCaliber { get { return StatsCal > 0 ? StatsCal : Calibers.StatsOf(Caliber); } }
        public bool PelletByCaliber;
        public int ShotCap;
        public int DodgeLess;
        public int ConeAccuracy;
        public int DodgeKeepPermille = 1000;
        public bool FreeAim { get { return FreeAims > 0; } }





        public int Care = 1000;

        public int Repairability;

        public bool Honed;


        public int ShotApSet, SingleApSet, BaseShotsSet;

        public int SuppressSet, OverflowUnaimedSet;

        public int OverflowPctSet, CarePctSet;




        public int DamagePctSet, ShellPctSet;

        public int CellPerShot;

        public string[] ModeIds;

        public int ShotApOf(RulesConfig c) { return ShotApSet > 0 ? ShotApSet : c.Class(Kind).ShotCost; }
        public int SingleApOf(RulesConfig c) { return SingleApSet > 0 ? SingleApSet : c.Class(Kind).SingleCost; }
        public bool SuppressesOf(RulesConfig c) { return SuppressSet > 0 ? SuppressSet == 1 : c.Class(Kind).Suppresses; }
        public bool OverflowUnaimedOf(RulesConfig c) { return OverflowUnaimedSet > 0 ? OverflowUnaimedSet == 1 : c.Class(Kind).OverflowUnaimed; }
        public int DamagePctOf(RulesConfig c) { return DamagePctSet > 0 ? DamagePctSet - 1 : GunRegistry.Basic(c).DamagePct(Id); }
        public int ShellPctOf(RulesConfig c) { return ShellPctSet > 0 ? ShellPctSet - 1 : GunRegistry.Basic(c).ShellPct(Id); }

        public FireMode[] ModesOf()
        {
            if (ModeIds == null) return GunClassDef.Of(Kind).Modes;
            var l = new System.Collections.Generic.List<FireMode>();
            foreach (string id in ModeIds) { FireModeDef d = FireModeDef.ById(id); if (d != null) l.Add(d.Mode); }
            return l.ToArray();
        }



        public GunClassDef RowOverride;
        public WeaponSpec Clone() { return (WeaponSpec)MemberwiseClone(); }





        public void CarryState(WeaponSpec old)
        {
            Care = old.Care;
            Mode = old.Mode;
            UnderLoaded = UnderGL ? old.UnderLoaded : 0;
            UnderKind = old.UnderKind;
            BoltOpen = old.BoltOpen;
            FreeReloadReady = old.FreeReloadReady;
        }

        public bool IsGun { get { return Class == WeaponClass.Gun; } }
        public bool IsMelee { get { return Class != WeaponClass.Gun; } }


        public bool Lethal
        {
            get { return Class == WeaponClass.Blade || Class == WeaponClass.HeavyBlade || Class == WeaponClass.Gun; }
        }
    }

    public static class Weapons
    {

        public static WeaponSpec Melee(string id, WeaponClass cls, RulesConfig c, int price = -1)
        {

            MeleeItemDef d = MeleeDefs.Of(id);
            WeaponSpec w = d != null && d.Class == cls ? MeleeDefs.Build(new MeleeInput { Id = id }, c) : MeleeDefs.ByClass(id, cls, d != null ? d.Price : price, c);
            if (d != null && d.Class != cls) w.Damage = d.Damage(c);
            return WithZap(w, c);
        }


        public static WeaponSpec Melee(MeleeInput m, RulesConfig c) { return WithZap(MeleeDefs.Build(m, c), c); }

        private static WeaponSpec WithZap(WeaponSpec w, RulesConfig c)
        {
            w.Zap = ZapOf(w.Id);
            if (w.Zap != ZapKind.None)
            {

                w.CellUse = Math.Max(1, w.Zap == ZapKind.Baton ? c.ShockCellPerHitBaton : c.ShockCellPerHit);
                w.ReloadCost = Math.Max(0, c.ShockCellSwapCost);
                if (w.Zap == ZapKind.StunGun) { w.RangeMin = 1; w.RangeMax = Math.Max(1, c.StunGunRange); w.HitPct = c.StunGunHit; w.OverflowHitExtra = 0; w.DodgeLess = c.StunGunHit - c.GunBaseHit + c.Class(w.Kind).DodgeLessAt(c, 0); }
            }
            return w;
        }


        public static bool Honable(WeaponClass cls) { return cls == WeaponClass.Blade || cls == WeaponClass.HeavyBlade; }


        public static int HonedDamage(int damage, RulesConfig c)
        {
            if (damage <= 0 || c.HoneDamagePct <= 0) return damage;
            return (damage * (100 + c.HoneDamagePct) + 99) / 100;
        }


        public static WeaponSpec Honed(WeaponSpec w, RulesConfig c)
        {
            if (w == null || !Honable(w.Class)) return w;
            w.Damage = HonedDamage(w.Damage, c);
            w.Honed = true;
            return w;
        }


        public static ZapKind ZapOf(string id)
        {
            switch (id)
            {
                case "stun_baton": return ZapKind.Baton;
                case "tazer": return ZapKind.Tazer;
                case "stun_gun": return ZapKind.StunGun;
                default: return ZapKind.None;
            }
        }


        public static int MeleePrice(string id) { MeleeItemDef d = MeleeDefs.Of(id); return d != null && d.Class != WeaponClass.Unarmed ? d.Price : -1; }




        public static int MeleeStyle(string id, WeaponClass cls, RulesConfig c, int price = -1)
        {
            MeleeItemDef d = MeleeDefs.Of(id);
            return MeleeStyleOf(id, cls, d != null ? d.Fx : MeleeFx.None, price, c);
        }


        public static int MeleeStyleOf(string id, WeaponClass cls, MeleeFx fx, int price, RulesConfig c)
        {
            if (cls == WeaponClass.Unarmed) return 0;
            int p = MeleePrice(id);
            if (p < 0) p = price;
            MeleeTier t = MeleeTierOf(id, cls);
            int baseStyle = t == MeleeTier.Blunt && (fx & MeleeFx.TwoHanded) != 0 ? c.MeleeStyleHeavyBlunt : MeleeTierStyle(t, c);
            if (p < 0) return baseStyle;
            return baseStyle + (p * Math.Max(0, c.MeleeStyleCraftPct) + 50) / 100;
        }




        public static MeleeTier MeleeTierOf(string id, WeaponClass cls)
        {
            switch (id)
            {
                case "glass_shard_shiv": case "box_cutter": return MeleeTier.Shard;
                case "kitchen_knife": case "kitchen_cleaver": return MeleeTier.Kitchen;
                case Abilities.WaylayKnifeId: return MeleeTier.Kitchen;
                case "skinning_knife": return MeleeTier.Tool;
                case "combat_knife": return MeleeTier.Fighting;
                case "hatchet": case "combat_machete": return MeleeTier.Chopper;
                case "stun_baton": case "tazer": case "stun_gun": return MeleeTier.Shock;
            }
            switch (cls)
            {
                case WeaponClass.Blade: return MeleeTier.Kitchen;
                case WeaponClass.HeavyBlade: return MeleeTier.Chopper;
                case WeaponClass.Blunt: return MeleeTier.Blunt;
                case WeaponClass.Shock: return MeleeTier.Shock;
                default: return MeleeTier.None;
            }
        }


        public static int MeleeTierStyle(MeleeTier t, RulesConfig c)
        {
            switch (t)
            {
                case MeleeTier.Shard: return c.MeleeStyleShard;
                case MeleeTier.Kitchen: return c.MeleeStyleKitchen;
                case MeleeTier.Tool: return c.MeleeStyleTool;
                case MeleeTier.Fighting: return c.MeleeStyleFighting;
                case MeleeTier.Chopper: return c.MeleeStyleChopper;
                case MeleeTier.Blunt: return c.MeleeStyleBlunt;
                case MeleeTier.Shock: return c.MeleeStyleShock;
                default: return 0;
            }
        }







        public static WeaponSpec Gun(string id, int caliber, int firepower, int accuracy, int recoilControl,
            int reliability, int ergonomics, RulesConfig c, int size = 0, int attachments = 0, int suppressed = 0)
        {
            return Gun(id, caliber, firepower, accuracy, recoilControl, reliability, ergonomics, c, size, attachments, suppressed, null, GunRegistry.For(c));
        }





        public static int ShotgunMagazine(RulesConfig c, int firepower)
        {
            int diff = firepower - c.ShotgunMagazineFirepower;
            int step = c.GunFirepowerPerMagazineStep;
            int extra = diff >= 0 ? diff / step : -((-diff + step - 1) / step);
            return Math.Max(c.ShotgunMagazineMin, c.ShotgunMagazine + extra);
        }


        public static bool IsKnownForeignSmg(string id)
        {
            GunRow r = GunRegistry.Basic(null).Fallback(id);
            return r != null && r.Text("gun_class") == "smg";
        }


        public const string MauserId = "nightrun.gun_mauser";


        public static bool RevolverFeedId(string id) { return id != null && RevolverFeedIds.Contains(id); }

        private static readonly System.Collections.Generic.HashSet<string> RevolverFeedIds = new System.Collections.Generic.HashSet<string>
        {
            "revolver",
            "gse_w031", "gse_w033", "gse_w094", "gse_w100", "gse_w107", "gse_w118", "gse_w120", "gse_w129",
            "gsx_snub_revolver", "gsx_gilded_pistol", "gsx_hand_cannon",
            "corp_presence_rosen_revolver",
            "gw_gun_colt_1851", "gw_gun_colt_saa", "vge_breakbranch", "bma_bulldog45", "tg_rhino200", "tg_rhino50", "tg_rsh12",
        };


        public static bool KnownClassMark(string mark, RulesConfig c)
        {
            return mark != null && ClassByMark(c, mark) != null;
        }

        private static GunClassDef ClassByMark(RulesConfig c, string mark)
        {
            foreach (GunClassDef d in c.GunClasses)
                if (d.Mark != null && d.Mark == mark) return d;
            return null;
        }


        private static string ClassMarkOf(string id, string registered, string mark, GunRow fallback, RulesConfig c)
        {
            if (registered != null) return registered;
            if (id == "smg" || id == "decker_smg" || id == "stinger_smg") return "smg";
            if (KnownClassMark(mark, c)) return mark;
            if (id == MauserId) return "sniper";
            return fallback != null ? fallback.Text("gun_class") : null;
        }


        public static int OverflowPct(RulesConfig c, WeaponSpec w)
        {
            if (w != null && w.IsGun && w.OverflowPctSet > 0) return w.OverflowPctSet - 1;
            return c.Class(w != null && w.IsGun ? w.Kind : GunKind.Pistol).OverflowPct;
        }

        public static WeaponSpec Gun(string id, int caliber, int firepower, int accuracy, int recoilControl,
            int reliability, int ergonomics, RulesConfig c, int size, int attachments, int suppressed, GunTraits traits)
        {
            return Gun(id, caliber, firepower, accuracy, recoilControl, reliability, ergonomics, c, size, attachments, suppressed, traits, GunRegistry.For(c));
        }


        public static WeaponSpec Gun(string id, int caliber, int firepower, int accuracy, int recoilControl,
            int reliability, int ergonomics, RulesConfig c, int size, int attachments, int suppressed, GunTraits traits, GunTable table)
        {
            GunRow reg = table.Main(id), low = table.Fallback(id);
            var w = new WeaponSpec { Id = id, Class = WeaponClass.Gun, Caliber = caliber, Size = size, Attachments = attachments, Suppressed = suppressed };
            SignatureGunDef sig = SignatureGuns.Of(id, traits != null ? traits.Fitted : null);
            bool forced = sig != null && sig.ForcedMark != null;
            if (forced)
            {

                traits = traits != null ? traits.Copy() : new GunTraits();
                traits.ClassMark = sig.ForcedMark;
                traits.LongMark = false;
                traits.OneHandMark = false;
                traits.BareLength = 0;
            }
            w.Special = (sig != null ? sig.Special : GunSpecial.None) | SignatureGuns.SpecialOf(traits != null ? traits.FxTag : null);
            bool longMark = traits != null && traits.LongMark;

            if (traits != null && traits.BareLength >= c.TwoHandedGunLength) longMark = true;
            bool grip = traits != null && traits.PistolGrip;
            if (grip) longMark = false;




            CaliberStats s;
            int statsCal = Calibers.StatsOf(caliber);
            if (!Calibers.Builtin(caliber, c, out s))
            {
                if (traits != null && Calibers.IsAsTarget(traits.CaliberAs)) { statsCal = w.StatsCal = traits.CaliberAs; Calibers.Builtin(statsCal, c, out s); }
                else if (traits != null && traits.Declared != null) s = traits.Declared;
                else { Calibers.Builtin(Calibers.Fallback, c, out s); w.CaliberUnadapted = true; }
            }
            w.Damage = s.Damage; w.Noise = s.Noise; w.RangeMin = 1; w.RangeMax = s.RangeMax; w.FalloffPerCell = s.FalloffPerCell;

            int gunPct = table.DamagePct(id);
            if (gunPct != 100 && w.Damage > 0 && !w.Grenade) w.Damage = (int)(((long)w.Damage * gunPct + 99) / 100);
            w.Cell = GunRow.Flag(reg, low, "cells") ?? Calibers.EatsCells(caliber);


            string registered = !forced && reg != null && statsCal != 12 && !w.Grenade ? reg.Text("gun_class") : null;
            string authorMark = registered ?? (traits != null && traits.ClassMark != null ? traits.ClassMark.Trim().ToLowerInvariant() : null);
            bool authorClass = KnownClassMark(authorMark, c);

            GunRow spare = forced || authorClass || w.Grenade || statsCal == 12 ? null : low;
            bool shotgun = id == "shotgun" || statsCal == 12 || (!w.Grenade && (authorMark == c.Class(GunKind.Shotgun).Mark || (spare != null && spare.Text("gun_class") == c.Class(GunKind.Shotgun).Mark)));

            if (authorMark != null && authorMark == c.Class(GunKind.Pistol).Mark && !(traits != null && traits.LongMark)) longMark = false;
            string mark = shotgun || w.Grenade ? null : ClassMarkOf(id, registered, authorMark, low, c);

            if (mark != null && low != null && mark == low.Text("gun_class") && !authorClass) longMark = false;
            GunClassDef def = shotgun ? c.Class(GunKind.Shotgun) : ClassByMark(c, mark) ?? c.Class(longMark ? GunKind.Rifle : GunKind.Pistol);
            w.Kind = def.Kind;
            GunRow.Fill(w, reg, low);
            if (w.Shotgun || w.Grenade)
            {
                GunTable basic = GunRegistry.Basic(c);
                if (gunPct != basic.DamagePct(id)) w.DamagePctSet = gunPct + 1;
                if (table.ShellPct(id) != basic.ShellPct(id)) w.ShellPctSet = table.ShellPct(id) + 1;
            }
            if (registered == null && !forced && reg != null && reg.Text("gun_class") != null) GunRegistry.Warn(id, "gun_class", "12 号口径一律霰弹枪、榴弹发射器不分类别，不收");


            bool? regHand = forced || reg == null ? null : reg.Flag("one_hand");
            if (regHand == null && !(traits != null && traits.OneHandMark) && spare != null) regHand = spare.Flag("one_hand");
            bool oneHandMark = grip || (regHand ?? (traits != null && traits.OneHandMark));
            bool oneHand = oneHandMark && def.TwoHanded && !longMark;
            w.TwoHanded = longMark || (def.TwoHanded && !oneHand) || (regHand == false && !grip);

            w.Long = id == "shotgun" || id == "smg" || longMark || (def.Big && !oneHand) || (!grip && size + attachments > c.LongGunSize);

            w.RangeMax = Math.Max(1, w.RangeMax + (w.Grenade ? 0 : def.RangeDelta) - (oneHand ? c.OneHandRangeLess : 0));
            if (sig != null && caliber == 10)
            {
                if (sig.Damage10 > 0) w.Damage = sig.Damage10;
                w.RangeMax += sig.Range10;
            }
            if (caliber == 10) w.RangeMax += SignatureGuns.PartRange(traits != null ? traits.Fitted : null);


            if (suppressed > 0) w.Noise = Math.Max(0, w.Noise - 1);
            w.HitPct = GunGrowth.Hit(c, def, accuracy);
            w.OverflowHitExtra = GunGrowth.OverflowHitExtra(c, def, accuracy);
            w.DodgeLess = def.DodgeLessAt(c, accuracy);
            w.ConeAccuracy = accuracy;
            w.DodgeKeepPermille = def.DodgeKeepAt(c, accuracy);
            w.ShotsPerAction = ShotsFor(c, w, firepower);
            w.Pellets = PelletsFor(c, w, firepower);
            if (shotgun) w.Barrels = Barrels.Of(id, traits != null ? traits.BarrelMark : 0);

            int barrelMark = traits != null ? traits.BarrelMark : 0;
            if (barrelMark != 0 && (!shotgun || !Barrels.Valid(barrelMark)))
                GunRegistry.Say("[装备] " + id + " 的 nightrun.gun_barrels 是 " + barrelMark + (shotgun ? "，只认 2 到 4" : "，这把不是霰弹枪") + "，不起作用");
            w.PelletByCaliber = shotgun && statsCal != 12 && id != "shotgun";
            MagSource src;

            w.Magazine = Magazines.Resolve(traits != null ? traits.Mag : null, id, statsCal == 762 ? 762 : caliber, w.Smg, oneHand && w.Smg, w.Kind == GunKind.Mg, w.Shotgun, firepower, c, out src);
            w.MagazineSource = src;
            if (src == MagSource.Bare && def.BareMagazine > 0) w.Magazine = def.BareMagazine;

            if (sig != null) w.Magazine = src == MagSource.Bare ? sig.Magazine : Math.Max(sig.Magazine, w.Magazine);

            int builtIn = sig != null ? 0 : GunRow.Number(reg, low, "magazine") ?? 0;
            if (builtIn > 0) w.Magazine = src == MagSource.Bare ? builtIn : Math.Max(builtIn, w.Magazine);
            if (w.Barrels > 0) { w.Magazine = w.Barrels; w.MagazineSource = MagSource.Bare; }
            GunRow.CheckModes(w);
            w.Style = traits != null ? Math.Max(0, traits.Style) : 0;
            w.RecoilWater = s.RecoilWater > 0 ? s.RecoilWater : RecoilWaterFor(c, statsCal);
            if (oneHand) w.RecoilWater = w.RecoilWater * c.OneHandRecoilPct / 100;
            w.RecoilReleasePermille = RecoilReleaseFor(c, GunGrowth.Scale(c, recoilControl, def.RecoilTier));
            w.Mode = FireModes.StartOf(Math.Max(0, Math.Min(2, c.GunStartMode))).Mode;
            w.JamPermille = Math.Max(0, (c.GunJamReliabilityZero - GunGrowth.Scale(c, reliability, def.RelTier)) * c.GunJamPermillePerPoint);
            w.RecoilControl = recoilControl;
            w.Reliability = reliability;

            if (id == Abilities.DivvyPistolId) { w.JamPermille = Math.Max(0, c.DivvyJamPermille); w.Runaway = true; }

            w.RevolverFeed = !w.Runaway && ((traits != null && traits.RevolverMark) || RevolverFeedId(id) || w.Barrels > 0);
            w.FreeReload = GunGrowth.Scale(c, ergonomics, def.ErgoTier) >= c.GunFreeReloadErgonomics;
            int extra = LongMagazineSteps(c, w.Magazine);

            w.ReloadFreeFrom = GunGrowth.Written(c, c.GunFreeReloadErgonomics + extra * c.GunReloadErgonomicsPerExtra, def.ErgoTier);
            w.ReloadSlowBelow = extra > 0 ? GunGrowth.Written(c, c.GunSlowReloadErgonomics + extra * c.GunReloadErgonomicsPerExtra, def.ErgoTier) : 0;
            int reloadBase = c.GunReloadBaseCost + (ergonomics >= w.ReloadFreeFrom ? -1 : ergonomics < w.ReloadSlowBelow ? 1 : 0);
            w.ReloadCost = Math.Max(0, reloadBase) * c.CostOther;
            if (def.ReloadFixed > 0) { w.ReloadCost = def.ReloadFixed * c.CostOther; w.ReloadFreeFrom = 0; w.ReloadSlowBelow = 0; }
            w.FreeAims = FreeAimsFor(c, GunGrowth.Scale(c, ergonomics, def.ErgoTier));
            w.FreeAimNextFrom = w.FreeAims < Math.Max(1, c.AimStackMax) ? FreeAimAt(c, def, w.FreeAims + 1) : 0;
            w.FreeReloads = GunGrowth.FreeReloads(c, def, ergonomics);

            w.CheapSkills = def.ErgoCheapensSkills && !w.Grenade && GunGrowth.Scale(c, ergonomics, def.ErgoTier) >= c.PistolSkillErgo;
            BoltAction.Fit(c, def, w, firepower);

            int? reload = GunRow.Number(reg, low, "reload_ap"), bolt = GunRow.Number(reg, low, "bolt_ap");
            if (reload != null) { w.ReloadCost = reload.Value * c.CostOther; w.ReloadFreeFrom = 0; w.ReloadSlowBelow = 0; }
            if (bolt != null && !(def.SemiAutoFirepower > 0 && w.Magazine == 1)) w.BoltCost = bolt.Value * c.CostOther;
            return w;
        }


        public static int ShotsFor(RulesConfig c, WeaponSpec w, int firepower)
        {
            if (w != null && w.Grenade) return 1;
            GunClassDef d = c.Class(w != null ? w.Kind : GunKind.Pistol);
            int n = BaseShots(c, w) + (d.Firepower == FirepowerTo.Shots ? GunGrowth.FireSteps(c, d, firepower) : 0);
            return w != null && w.ShotCap > 0 ? Math.Min(w.ShotCap, n) : n;
        }


        public static int PelletsFor(RulesConfig c, WeaponSpec w, int firepower)
        {
            GunClassDef d = c.Class(w != null ? w.Kind : GunKind.Pistol);
            return d.Firepower == FirepowerTo.Pellets ? d.BasePellets + GunGrowth.FireSteps(c, d, firepower) : 0;
        }


        public static int PelletDamageOf(RulesConfig c, WeaponSpec w)
        {
            if (w != null && w.PelletByCaliber) return w.Damage;
            int pct = w != null ? w.DamagePctOf(c) : 100;
            return pct == 100 ? c.ShotgunPelletDamage : (int)(((long)c.ShotgunPelletDamage * pct + 99) / 100);
        }


        public static int BaseShots(RulesConfig c, WeaponSpec w)
        {
            if (w == null) return c.Class(GunKind.Pistol).BaseShots;
            return w.BaseShotsSet > 0 ? w.BaseShotsSet : c.Class(w.Kind).BaseShots;
        }


        public static int RecoilWaterFor(RulesConfig c, int caliber)
        {
            switch (Calibers.StatsOf(caliber))
            {
                case 22: case 220: return c.RecoilWater22;
                case 45: return c.RecoilWater45;
                case 12: return c.RecoilWater12;
                case 762: return c.RecoilWater762;
                case 50: return c.RecoilWaterHeavy;
                default:
                    if (caliber == 556) return c.RecoilWater556;
                    if (caliber == 545) return c.RecoilWater545;
                    if (caliber == 739) return c.RecoilWater739;
                    if (caliber == 939) return c.RecoilWater939;
                    if (caliber == Calibers.PdwCaliber) return c.RecoilWaterPdw;
                    if (caliber == Calibers.MagnumCaliber) return c.RecoilWaterMagnum;
                    if (Calibers.IsEnergy(caliber)) return c.RecoilWaterEnergy;
                    return c.RecoilWater10;
            }
        }





        public static int RecoilReleaseFor(RulesConfig c, int recoilControl)
        {
            int r = c.RecoilReleaseBasePermille + recoilControl * c.RecoilReleasePermillePerPoint;
            return Math.Max(c.RecoilReleaseMinPermille, Math.Min(c.RecoilReleaseMaxPermille, r));
        }





        public static int RecoilAt(int water, int releasePermille, int shotIndex)
        {
            return (int)Math.Round(RecoilExact(water, releasePermille, shotIndex), MidpointRounding.AwayFromZero);
        }


        public static double RecoilExact(int water, int releasePermille, int shotIndex)
        {
            double keep = 1.0 - Math.Max(0, Math.Min(1000, releasePermille)) / 1000.0;
            double b = 0;
            for (int i = 0; i < shotIndex; i++) b = (b + Math.Max(0, water)) * keep;
            return b;
        }


        public static int RecoilCap(int water, int releasePermille)
        {
            if (releasePermille <= 0) return int.MaxValue;
            double r = Math.Min(1000, releasePermille) / 1000.0;
            return (int)Math.Round(Math.Max(0, water) * (1 - r) / r, MidpointRounding.AwayFromZero);
        }


        public static int CritPermille(RulesConfig c, int margin, GunTier tier = GunTier.Mid)
        {
            if (margin <= 0) return 0;
            return Math.Min(CritCap(c, tier), (int)((long)margin * c.CritPermillePer10Style * GunGrowth.Pct(c, tier) / 1000));
        }


        public static int CritCap(RulesConfig c, GunTier tier) { return Math.Max(0, c.CritMaxPermille) * c.CritCapTierPct[(int)tier] / 100; }


        public static GunTier StyleTier(RulesConfig c, WeaponSpec w) { return w != null && w.IsGun ? c.Class(w.Kind).StyleTier : GunTier.Mid; }


        public static int FreeAimAt(RulesConfig c, GunClassDef d, int n)
        {
            return GunGrowth.Written(c, GunGrowth.FreeAimScaled(c, n), d.ErgoTier);
        }


        public static int LongMagazineSteps(RulesConfig c, int magazine)
        {
            int over = magazine - c.GunLongMagazineOver;
            if (over <= 0) return 0;
            return over / Math.Max(1, c.GunLongMagazineStep);
        }


        public static int FreeAimsFor(RulesConfig c, int ergonomics)
        {
            if (ergonomics < c.GunFreeAimErgonomics) return 0;
            return Math.Min(Math.Max(1, c.AimStackMax), 1 + (ergonomics - c.GunFreeAimErgonomics) / Math.Max(1, c.GunFreeAimStep));
        }




        public static CareTier TierOf(int care, RulesConfig c)
        {
            return care >= c.CareCleanFrom ? CareTier.Clean : care >= c.CareHeavyBelow ? CareTier.Fouled : CareTier.Heavy;
        }





        public static int CareJamPermille(WeaponSpec w, RulesConfig c)
        {
            if (w == null || !w.IsGun) return 0;
            int care = Math.Max(0, Math.Min(1000, w.Care));
            CareTier tier = TierOf(care, c);
            int pct = tier == CareTier.Clean ? 0 : tier == CareTier.Fouled ? c.CareFouledPct : c.CareHeavyPct;
            return (1000 - care) * c.CareJamPermilleAtZero * pct / 100000;
        }


        public static int JamChance(WeaponSpec w, RulesConfig c)
        {
            if (w == null) return 0;
            return Math.Min(1000, Math.Max(0, w.JamPermille) + CareJamPermille(w, c));
        }







        public static int CareLossPerShot(WeaponSpec w, RulesConfig c)
        {
            if (w == null || !w.IsGun) return 0;
            int rep = w.Repairability > 0 ? w.Repairability : c.CareRepairabilityUnknown;
            rep = Math.Max(0, Math.Min(200, rep));
            int factor = Math.Max(c.CareReliabilityMin100, Math.Min(c.CareReliabilityMax100, c.CareReliabilityBase - c.CareReliabilityPerPoint * w.Reliability));
            int loss = (c.CareLossPerShot * (200 - rep) * factor + 5000) / 10000;
            return w.CarePctSet > 0 ? (int)(((long)loss * (w.CarePctSet - 1) + 50) / 100) : loss;
        }





        public static int JamEject(WeaponSpec w, RulesConfig c)
        {
            if (w == null || !w.IsGun || w.Runaway || w.RevolverFeed || w.Reliability >= c.JamEjectBelowReliability) return 0;
            int step = Math.Max(1, c.JamEjectPerPoints);
            return Math.Max(0, Math.Min(c.JamEjectMax, (c.JamEjectBelowReliability - w.Reliability + step - 1) / step));
        }






        public static string CarePercent(int care) { return (Math.Max(0, Math.Min(1000, care)) / 10).ToString(); }
    }


    public sealed class CaliberStats
    {
        public int Damage, Noise, RangeMax, FalloffPerCell;

        public int RecoilWater;
        public override string ToString() { return "伤害 " + Damage + " 枪声 " + Noise + " 最远 " + RangeMax + " 每格掉命中 " + FalloffPerCell + (RecoilWater > 0 ? " 每发加水 " + RecoilWater : ""); }
    }





    public sealed class GunTraits
    {

        public string ClassMark;

        public bool OneHandMark;

        public bool RevolverMark;

        public int BarrelMark;

        public bool PistolGrip;

        public bool LongMark;




        public int BareLength;

        public CaliberStats Declared;




        public int CaliberAs;

        public MagInfo Mag;

        public int Style;

        public IList<string> Fitted;

        public string FxTag;
        public GunTraits Copy() { return (GunTraits)MemberwiseClone(); }
    }


    public enum MagSource { Bare, Vanilla, Tag, Text, Nearest, Formula }




    public sealed class MagInfo
    {
        public string Id;

        public int Tag;

        public string Text;

        public int FirepowerPct;
    }







    public static class Magazines
    {

        public const string CapacityTag = "nightrun.mag_capacity";

        public const int MinRounds = 1, MaxRounds = 999;





        public struct Vanilla
        {
            public string Id; public int Caliber; public bool Smg; public int Rounds; public int FirepowerPct;
            public Vanilla(string id, int cal, bool smg, int rounds, int fp) { Id = id; Caliber = cal; Smg = smg; Rounds = rounds; FirepowerPct = fp; }
        }

        public static readonly Vanilla[] Table =
        {
            new Vanilla("mag_22", 22, false, 12, 15),
            new Vanilla("mag_22_high", 22, false, 24, 30),
            new Vanilla("mag_22_ext", 22, false, 48, 60),
            new Vanilla("mag_10mm", 10, false, 9, 10),
            new Vanilla("mag_10mm_high", 10, false, 14, 20),
            new Vanilla("mag_10mm_ext", 10, false, 19, 40),
            new Vanilla("mag_10mm_smg", 10, true, 20, 12),
            new Vanilla("mag_10mm_smg_high", 10, true, 35, 25),
            new Vanilla("mag_10mm_smg_box", 10, true, 150, 75),
            Own(OwnMags.Std), Own(OwnMags.High), Own(OwnMags.Ext), Own(OwnMags.Drum), Own(OwnMags.Belt),
        };

        private static Vanilla Own(string id)
        {
            OwnMagDef d = OwnMags.Find(id);
            return new Vanilla(d.Id, 762, d.Mg, d.Rounds, d.Pct[0]);
        }


        public static int VanillaRounds(string id)
        {
            if (id == null) return -1;
            foreach (Vanilla v in Table) if (v.Id == id) return v.Rounds;
            return -1;
        }



        private static readonly System.Text.RegularExpressions.Regex[] TextPatterns =
        {
            new System.Text.RegularExpressions.Regex(@"(?<![\d.])(\d+)\s*(?:发|颗)"),
            new System.Text.RegularExpressions.Regex(@"容量\s*(?:为|是|[:：])?\s*(\d+)(?!\d|\.\d|\s*(?:mm|毫米|号))"),
            new System.Text.RegularExpressions.Regex(@"(?<![\d.])(\d+)\s*-?\s*(?:rounds?|rnds?|shots?|cartridges?|bullets?)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            new System.Text.RegularExpressions.Regex(@"\bcapacity\s*(?:of|:)?\s*(\d+)(?!\d|\.\d|\s*(?:mm|毫米|号|ga\b|gauge))", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            new System.Text.RegularExpressions.Regex(@"\bholds\s+(\d+)(?!\d|\.\d|\s*(?:mm|毫米|号|ga\b|gauge))", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
        };





        public static int ReadText(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            int found = -1;
            foreach (var re in TextPatterns)
            {
                foreach (System.Text.RegularExpressions.Match m in re.Matches(text))
                {
                    int n;
                    if (!int.TryParse(m.Groups[1].Value, out n)) continue;
                    if (n < MinRounds || n > MaxRounds) return -1;
                    if (found >= 0 && found != n) return -1;
                    found = n;
                }
            }
            return found;
        }





        public static int Nearest(int caliber, bool smg, int fpPct)
        {
            int best = -1, bestGap = int.MaxValue;
            foreach (Vanilla v in Table)
            {
                if (v.Caliber != caliber || ((caliber == 10 || caliber == 762) && v.Smg != smg)) continue;
                int gap = Math.Abs(v.FirepowerPct - fpPct);
                if (gap < bestGap || (gap == bestGap && v.Rounds < best)) { best = v.Rounds; bestGap = gap; }
            }
            return best;
        }


        public static int Formula(RulesConfig c, bool shotgun, int firepower)
        {
            if (shotgun) return Weapons.ShotgunMagazine(c, firepower);
            return c.GunMagazineBase + Math.Max(0, firepower) / Math.Max(1, c.GunFirepowerPerMagazineStep);
        }




        public static int Bare(RulesConfig c, string id, int caliber, bool smg, bool shotgun, int firepower)
        {
            if (shotgun) return c.BareMagazineShotgun;
            if (smg) return c.BareMagazineSmg;
            if (id == "revolver" || caliber == 45) return c.BareMagazine45;
            if (caliber == 22) return c.BareMagazine22;
            if (caliber == 10) return c.BareMagazine10;
            return Formula(c, false, firepower);
        }


        public static int Declared(MagInfo mag, out MagSource src)
        {
            int n = VanillaRounds(mag.Id);
            if (n > 0) { src = MagSource.Vanilla; return n; }
            if (mag.Tag >= MinRounds && mag.Tag <= MaxRounds) { src = MagSource.Tag; return mag.Tag; }
            n = ReadText(mag.Text);
            src = n > 0 ? MagSource.Text : MagSource.Formula;
            return n > 0 ? n : 0;
        }




        public static int Resolve(MagInfo mag, string gunId, int caliber, bool smg, bool shotgun, int firepower, RulesConfig c, out MagSource src)
        {
            return Resolve(mag, gunId, caliber, smg, false, shotgun, firepower, c, out src);
        }


        public static int Resolve(MagInfo mag, string gunId, int caliber, bool smg, bool oneHandSmg, bool shotgun, int firepower, RulesConfig c, out MagSource src)
        {
            return Resolve(mag, gunId, caliber, smg, oneHandSmg, false, shotgun, firepower, c, out src);
        }


        public static int Resolve(MagInfo mag, string gunId, int caliber, bool smg, bool oneHandSmg, bool mg, bool shotgun, int firepower, RulesConfig c, out MagSource src)
        {
            if (mag == null) { src = MagSource.Bare; return Bare(c, gunId, caliber, smg, shotgun, firepower); }
            int n = Declared(mag, out src);
            if (n > 0) return n;
            n = shotgun ? -1 : Nearest(caliber, caliber == 762 ? mg : smg && !oneHandSmg, mag.FirepowerPct);
            if (n > 0) { src = MagSource.Nearest; return n; }
            src = MagSource.Formula;
            return Formula(c, shotgun, firepower);
        }
    }





    public static class Calibers
    {

        public const int Fallback = 10;





        public const int TagDamageScale = 10;


        public static bool IsBuiltin(int caliber)
        {
            return caliber == 22 || caliber == 10 || caliber == 45 || caliber == 12 || caliber == 762 || caliber == 50 || caliber == 40
                || IsMid(caliber) || IsEnergy(caliber) || caliber == PdwCaliber || caliber == MagnumCaliber || Aliases.ContainsKey(caliber);
        }


        public const int PdwCaliber = 5728;

        public const int MagnumCaliber = 12733;





        public static readonly Dictionary<int, int> Aliases = new Dictionary<int, int>
        {
            { 9, 10 }, { 220, 22 },


            { 101, 10 }, { 102, 10 }, { 919, 10 }, { 918, 10 }, { 921, 10 }, { 76225, 10 }, { 8, 10 },

            { 57, PdwCaliber }, { 4630, PdwCaliber },

            { 1143, 45 }, { 114323, 45 }, { 933, MagnumCaliber },

            { 55645, 556 }, { 103, 556 }, { 54539, 545 }, { 76239, 739 }, { 12755, 939 },

            { 308, 762 }, { 76251, 762 }, { 76254, 762 },

            { 4, 12 },

            { 4046, 40 },
        };


        public static bool IsGrenade(int caliber) { return StatsOf(caliber) == 40; }


        public const int UnderGrenadeCaliber = 25;






        public static int RoundsPerItem(int caliber, RulesConfig c)
        {
            int s = StatsOf(caliber), n;
            if (s == 22) n = c.AmmoRounds22;
            else if (s == 10 || s == PdwCaliber) n = c.AmmoRounds10;
            else if (s == 45 || s == MagnumCaliber) n = c.AmmoRounds45;
            else if (s == 762 || IsMid(s)) n = c.AmmoRoundsRifle;
            else if (s == 50) n = c.AmmoRoundsHeavy;
            else if (s == 12) n = c.AmmoRounds12;
            else if (s == 40 || s == UnderGrenadeCaliber) n = c.AmmoRoundsGrenade;
            else n = c.AmmoRoundsFallback;
            return n > 0 ? n : 1;
        }


        public static int StatsOf(int caliber)
        {
            int to;
            return Aliases.TryGetValue(caliber, out to) ? to : caliber;
        }


        public static bool IsMid(int caliber) { return caliber == 556 || caliber == 545 || caliber == 739 || caliber == 939; }


        public static bool IsEnergy(int caliber) { return caliber == 7301 || caliber == 990001; }





        private static readonly HashSet<int> CellCalibers = new HashSet<int> { 7301 };

        public static bool EatsCells(int caliber) { return CellCalibers.Contains(caliber); }





        public static readonly int[] AsTargets = { 22, 10, 45, 12, 762, 556, 50 };

        public static bool IsAsTarget(int caliber) { return Array.IndexOf(AsTargets, caliber) >= 0; }

        public static bool Builtin(int caliber, RulesConfig c, out CaliberStats s)
        {
            switch (caliber)
            {
                case 22: s = new CaliberStats { Damage = c.Damage22, Noise = 1, RangeMax = c.RangeMax22, FalloffPerCell = c.FalloffPerCell22 }; return true;
                case 10: s = new CaliberStats { Damage = c.Damage10, Noise = 2, RangeMax = c.RangeMax10, FalloffPerCell = c.FalloffPerCell10 }; return true;
                case 45: s = new CaliberStats { Damage = c.Damage45, Noise = 2, RangeMax = c.RangeMax45, FalloffPerCell = c.FalloffPerCell45 }; return true;

                case 12: s = new CaliberStats { Damage = c.Damage12Near, Noise = c.ShotgunNoise, RangeMax = c.ShotgunRangeMax, FalloffPerCell = c.ShotgunFalloffPerCell }; return true;

                case 762: s = new CaliberStats { Damage = c.Damage762, Noise = c.Noise762, RangeMax = c.RangeMax762, FalloffPerCell = c.FalloffPerCell762 }; return true;
                case 50: s = new CaliberStats { Damage = c.DamageHeavy, Noise = c.NoiseHeavy, RangeMax = c.RangeMaxHeavy, FalloffPerCell = c.FalloffPerCellHeavy }; return true;

                case 40: s = new CaliberStats { Damage = c.GrenadeDamageCenter, Noise = c.GrenadeNoise, RangeMax = c.GrenadeRangeMax, FalloffPerCell = 0 }; return true;
                default:

                    if (caliber == 556) { s = new CaliberStats { Damage = c.Damage556, Noise = c.Noise556, RangeMax = c.RangeMax556, FalloffPerCell = c.FalloffPerCell556 }; return true; }
                    if (caliber == 545) { s = new CaliberStats { Damage = c.Damage545, Noise = c.Noise545, RangeMax = c.RangeMax545, FalloffPerCell = c.FalloffPerCell545 }; return true; }
                    if (caliber == 739) { s = new CaliberStats { Damage = c.Damage739, Noise = c.Noise739, RangeMax = c.RangeMax739, FalloffPerCell = c.FalloffPerCell739 }; return true; }
                    if (caliber == 939) { s = new CaliberStats { Damage = c.Damage939, Noise = c.Noise939, RangeMax = c.RangeMax939, FalloffPerCell = c.FalloffPerCell939 }; return true; }
                    if (IsEnergy(caliber)) { s = new CaliberStats { Damage = c.DamageEnergy, Noise = c.NoiseEnergy, RangeMax = c.RangeMaxEnergy, FalloffPerCell = c.FalloffPerCellEnergy }; return true; }
                    if (caliber == PdwCaliber) { s = new CaliberStats { Damage = c.DamagePdw, Noise = c.NoisePdw, RangeMax = c.RangeMaxPdw, FalloffPerCell = c.FalloffPerCellPdw }; return true; }
                    if (caliber == MagnumCaliber) { s = new CaliberStats { Damage = c.DamageMagnum, Noise = c.NoiseMagnum, RangeMax = c.RangeMaxMagnum, FalloffPerCell = c.FalloffPerCellMagnum }; return true; }
                    int to;
                    if (Aliases.TryGetValue(caliber, out to)) return Builtin(to, c, out s);
                    s = null; return false;
            }
        }





        public static string Sanitize(CaliberStats s)
        {
            if (s == null) return null;
            var fixes = new List<string>();
            if (s.Damage < 0) { fixes.Add("伤害 " + s.Damage + "→0"); s.Damage = 0; }
            if (s.Noise < 0) { fixes.Add("枪声 " + s.Noise + "→0"); s.Noise = 0; }
            if (s.RangeMax < 1) { fixes.Add("最远射程 " + s.RangeMax + "→1"); s.RangeMax = 1; }
            if (s.FalloffPerCell < 0) { fixes.Add("每格掉命中 " + s.FalloffPerCell + "→0"); s.FalloffPerCell = 0; }
            if (s.RecoilWater < 0) { fixes.Add("每发加水 " + s.RecoilWater + "→照 10 毫米"); s.RecoilWater = 0; }
            return fixes.Count > 0 ? string.Join("，", fixes.ToArray()) : null;
        }
    }


    public enum ServiceKind { None, ClearJam, Reload }


    public struct ServiceAsk { public ServiceKind Kind; public int Ap, Lack; public bool Short; }


    public enum GunState { Ready, Jammed, Empty, NeedsBolt }


    public sealed class HeldItem
    {
        public WeaponSpec Weapon;
        public bool IsLight;
        public int Loaded;
        public bool Jammed;

        public bool FullMag;

        internal int RecoilMilli;
        internal int RecoilRound;

        public void ClearRecoil() { RecoilMilli = 0; RecoilRound = 0; KickCells = 0; KickClock = 0; BarrelRound = 0; }

        internal int KickCells;
        internal int KickClock;

        internal int BarrelRound;

        public static ServiceKind ServiceOf(HeldItem g)
        {
            if (g == null || g.Weapon == null) return ServiceKind.None;
            if (g.Weapon.IsGun) return g.Jammed ? ServiceKind.ClearJam : ServiceKind.Reload;
            return g.Weapon.Zap != ZapKind.None ? ServiceKind.Reload : ServiceKind.None;
        }

        public bool NeedsBolt { get { return Weapon != null && Weapon.BoltCost > 0 && Weapon.BoltOpen && Loaded > 0 && !Weapon.UnderNow; } }

        public string FireBlock(Battle b) { return BlockFor(FireModes.MaxRounds > 1 && Weapon != null && Weapon.IsGun ? b.ModeOf(Weapon).RoundsOn(Weapon) : 1); }

        internal string BlockFor(int rounds) { return Jammed ? "jammed" : Loaded < Math.Max(1, rounds) ? "empty" : NeedsBolt ? "bolt" : null; }

        public AmmoKind Rounds;




        public int Cap;

        public int CellType = -1;





        public CellCharge CellAt;
        public int CellAtLoaded;


        public int Capacity { get { return Weapon != null && Weapon.EatsCells ? Cap : Weapon != null ? Weapon.Magazine : 0; } }




        public bool Full { get { return Weapon != null && Weapon.EatsCells ? Cap > 0 && Loaded >= Cap : Weapon != null && Loaded >= Weapon.Magazine; } }


        public bool Lights { get { return IsLight || (Weapon != null && Weapon.TacticalLight); } }

        public static HeldItem Of(WeaponSpec w)
        {
            return new HeldItem { Weapon = w, Loaded = w.IsGun && !w.Cell ? w.Magazine : 0 };
        }

        public static HeldItem Flashlight() { return new HeldItem { IsLight = true }; }

        public bool IsShield;
        public static HeldItem Shield() { return new HeldItem { IsShield = true }; }

        public HeldItem Clone() { return (HeldItem)MemberwiseClone(); }


        internal HeldItem Owned() { HeldItem c = Clone(); if (c.Weapon != null) c.Weapon = c.Weapon.Clone(); return c; }
    }






    public static class TwoHands
    {
        public static bool Of(HeldItem h) { return h != null && h.Weapon != null && h.Weapon.TwoHanded; }


        public static int Holder(HeldItem[] hands)
        {
            if (hands == null) return -1;
            for (int i = 0; i < hands.Length; i++) if (Of(hands[i])) return i;
            return -1;
        }


        public static bool Blocked(HeldItem[] hands, int hand)
        {
            int h = Holder(hands);
            return h >= 0 && h != hand;
        }





        public static bool Clash(HeldItem other, HeldItem incoming)
        {
            if (other == null || incoming == null) return false;
            if (ReferenceEquals(other, incoming) || (other.Weapon != null && ReferenceEquals(other.Weapon, incoming.Weapon))) return false;
            return Of(other) || Of(incoming);
        }
    }









    public enum AmmoKind { Standard = 0, Piercing = 1, NonLethal = 2, Airburst = 3 }





    public static class UnderRounds
    {
        public static readonly AmmoKind[] Order = { AmmoKind.Standard, AmmoKind.Piercing, AmmoKind.NonLethal, AmmoKind.Airburst };


        public static int[] Norm(int[] a)
        {
            if (a != null && a.Length == AmmoKeys.Count) return a;
            var n = new int[AmmoKeys.Count];
            if (a != null) for (int i = 0; i < a.Length && i < n.Length; i++) n[i] = a[i];
            return n;
        }

        public static int[] Copy(int[] a) { return (int[])Norm(a).Clone(); }


        public static int[] Standard(int n) { var a = new int[AmmoKeys.Count]; a[0] = Math.Max(0, n); return a; }

        public static int Total(int[] a)
        {
            int n = 0;
            if (a != null) foreach (int x in a) n += Math.Max(0, x);
            return n;
        }

        public static int Of(int[] a, AmmoKind k) { return a != null && (int)k < a.Length ? Math.Max(0, a[(int)k]) : 0; }


        public static bool Pick(int[] a, AmmoKind last, out AmmoKind kind)
        {
            kind = last;
            if (Of(a, last) > 0) return true;
            foreach (AmmoKind k in Order) if (Of(a, k) > 0) { kind = k; return true; }
            return false;
        }
    }






    public static class AmmoKeys
    {
        public const int Count = 4;
        public const int Stride = 1000000;
        public static int Key(int caliber, AmmoKind kind) { return caliber + (int)kind * Stride; }
        public static int Caliber(int key) { return key % Stride; }
        public static AmmoKind Kind(int key) { return (AmmoKind)(key / Stride); }


        public static string Name(AmmoKind k)
        {
            switch (k)
            {
                case AmmoKind.Piercing: return Loc.T("nightrun.term.ammo_piercing");
                case AmmoKind.NonLethal: return Loc.T("nightrun.term.ammo_nonlethal");
                case AmmoKind.Airburst: return Loc.T("nightrun.term.ammo_airburst");
                default: return Loc.T("nightrun.term.ammo_standard");
            }
        }


        public static int Total(Dictionary<int, int> ammo, int caliber)
        {
            int n = 0, have;
            for (int k = 0; k < Count; k++) if (ammo != null && ammo.TryGetValue(Key(caliber, (AmmoKind)k), out have)) n += have;
            return n;
        }





        public static AmmoKind Initial(Dictionary<int, int> ammo, int caliber)
        {
            int have;
            for (int k = 0; k < Count; k++)
                if (ammo != null && ammo.TryGetValue(Key(caliber, (AmmoKind)k), out have) && have > 0) return (AmmoKind)k;
            return AmmoKind.Standard;
        }
    }











    public struct CellCharge
    {
        public int Shots, Cap, Type;




        public int Energy, MaxEnergy, PerShot;
        public CellCharge(int shots, int cap, int type) { Shots = shots; Cap = cap; Type = type; Energy = 0; MaxEnergy = 0; PerShot = 0; }
        public CellCharge(int shots, int cap, int type, int energy, int maxEnergy, int perShot) { Shots = shots; Cap = cap; Type = type; Energy = energy; MaxEnergy = maxEnergy; PerShot = perShot; }
        public override string ToString() { return Type + ":" + Shots + "/" + Cap; }
    }






    public static class EnergyCells
    {



        public static readonly string[] Ids = { "energy_credit", "energy_credit_ext", "energy_credit_breeder", "energy_credit_dis" };

        public const int Count = 4;





        public static int TypeOf(string id)
        {
            int own = Array.IndexOf(Ids, id);
            if (own >= 0) return own;
            uint h = 2166136261;
            foreach (char c in id) h = unchecked((h ^ c) * 16777619);
            return Count + (int)(h & 0x3FFFFFFF);
        }




        public static List<int> Kinds(List<CellCharge> cells, int also = -1)
        {
            var list = new List<int>();
            for (int t = 0; t < Count; t++) if (t == also || CountOf(cells, t) > 0) list.Add(t);
            if (cells != null) foreach (CellCharge c in cells) if (c.Type >= Count && !list.Contains(c.Type)) list.Add(c.Type);
            if (also >= Count && !list.Contains(also)) list.Add(also);
            return list;
        }


        public static int CountOf(List<CellCharge> cells, int type)
        {
            int n = 0;
            if (cells != null) foreach (CellCharge c in cells) if (c.Type == type) n++;
            return n;
        }






        public static int Choose(List<CellCharge> cells, HeldItem held, bool pick, int type)
        {
            if (cells == null || cells.Count == 0) return -1;

            bool own = held != null && OwnUse(held.Weapon);
            int want = pick ? type : -1;
            if (!pick)
            {
                if (held != null && held.Cap > 0 && held.CellType >= 0 && CountUsable(cells, held.CellType, held) > 0) want = held.CellType;
                else foreach (int t in Kinds(cells)) if (want < 0 && CountUsable(cells, t, held) > 0) want = t;
            }
            int best = -1;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].Type == want && (!own || UsesFor(cells[i], held) > 0) && (best < 0 || UsesFor(cells[i], held) > UsesFor(cells[best], held))) best = i;
            return best;
        }


        public static int CountUsable(List<CellCharge> cells, int type, HeldItem held)
        {
            if (held == null || !OwnUse(held.Weapon)) return CountOf(cells, type);
            int n = 0;
            if (cells != null) foreach (CellCharge c in cells) if (c.Type == type && UsesFor(c, held) > 0) n++;
            return n;
        }


        public static bool OwnUse(WeaponSpec w) { return w != null && (w.Zap != ZapKind.None || w.CellPerShot > 0); }


        public static int UseOf(WeaponSpec w) { return w.Zap != ZapKind.None ? w.CellUse : w.CellPerShot; }





        public static int UsesFor(CellCharge c, HeldItem held)
        {
            WeaponSpec w = held != null ? held.Weapon : null;
            if (!OwnUse(w)) return c.Shots;
            return c.MaxEnergy > 0 ? Shots(c.Energy, UseOf(w)) : 0;
        }


        public static int CapFor(CellCharge c, HeldItem held)
        {
            WeaponSpec w = held != null ? held.Weapon : null;
            if (!OwnUse(w)) return c.Cap;
            return c.MaxEnergy > 0 ? Shots(c.MaxEnergy, UseOf(w)) : 0;
        }


        public static int EnergyLeft(HeldItem held)
        {
            if (held == null || held.Weapon == null || held.CellAt.MaxEnergy <= 0) return -1;
            int per = OwnUse(held.Weapon) ? UseOf(held.Weapon) : held.CellAt.PerShot;
            if (per <= 0) return -1;
            return Math.Max(0, held.CellAt.Energy - Math.Max(0, held.CellAtLoaded - held.Loaded) * per);
        }





        public static CellCharge Back(HeldItem held)
        {
            int left = EnergyLeft(held);
            if (left < 0) return new CellCharge(held.Loaded, held.Cap, held.CellType);
            CellCharge at = held.CellAt;
            return new CellCharge(Shots(left, at.PerShot), at.Cap, held.CellType, left, at.MaxEnergy, at.PerShot);
        }


        public static int PerShot(string id, RulesConfig c) { return id == "energy_credit_ext" ? c.CellPerShotExt : c.CellPerShot; }


        public static int Shots(int energy, int perShot) { return perShot <= 0 || energy <= 0 ? 0 : energy / perShot; }


        public static int Drain(int shots, int perShot) { return Math.Max(0, shots) * Math.Max(0, perShot); }
    }

    public static class Reloading
    {

        public static AmmoKind Pick(HeldItem held, Dictionary<int, int> ammo)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) return AmmoKind.Standard;
            if (held.Weapon.Cell) return AmmoKind.Standard;
            int cal = held.Weapon.Caliber, have;
            if (ammo != null && ammo.TryGetValue(AmmoKeys.Key(cal, held.Rounds), out have) && have > 0) return held.Rounds;
            for (int k = 0; k < AmmoKeys.Count; k++)
                if (ammo != null && ammo.TryGetValue(AmmoKeys.Key(cal, (AmmoKind)k), out have) && have > 0) return (AmmoKind)k;
            return held.Rounds;
        }






        public static bool Reload(HeldItem held, Dictionary<int, int> ammo, bool pick, AmmoKind rounds, bool dry, out string why)
        {
            return Reload(held, ammo, null, pick, rounds, dry, out why);
        }

        public static bool Reload(HeldItem held, Dictionary<int, int> ammo, List<CellCharge> cells, bool pick, AmmoKind rounds, bool dry, out string why)
        {
            if (held == null || held.Weapon == null || !(held.Weapon.IsGun || held.Weapon.EatsCells)) { why = "weapon"; return false; }
            if (held.Weapon.EatsCells)
            {
                if (pick) { why = "noammo"; return false; }
                return SwapCell(held, cells, false, -1, dry, out why);
            }
            AmmoKind kind = pick ? rounds : Pick(held, ammo);
            int key = AmmoKeys.Key(held.Weapon.Caliber, kind), have = 0;
            if (ammo != null) ammo.TryGetValue(key, out have);
            if (have <= 0) { why = "noammo"; return false; }
            if (held.Loaded >= held.Weapon.Magazine && (!pick || held.Rounds == kind)) { why = "full"; return false; }
            why = null;
            if (dry) return true;
            LoadFromStock(held, kind, ammo);
            return true;
        }





        public static void LoadFromStock(HeldItem held, AmmoKind kind, Dictionary<int, int> ammo)
        {
            if (held == null || held.Weapon == null || ammo == null) return;
            int key = AmmoKeys.Key(held.Weapon.Caliber, kind), have;
            if (!ammo.TryGetValue(key, out have) || have <= 0) return;
            int back = held.Rounds != kind ? Math.Max(0, held.Loaded) : 0, oldKey = AmmoKeys.Key(held.Weapon.Caliber, held.Rounds), n;
            ammo[key] = have - Load(held, kind, have);
            if (back <= 0) return;
            ammo.TryGetValue(oldKey, out n);
            ammo[oldKey] = n + back;
        }








        public static int Load(HeldItem held, AmmoKind kind, int have, bool full = false)
        {
            if (held == null || held.Weapon == null || have <= 0) return 0;
            int mag = held.Weapon.Magazine;
            int keep = held.Rounds == kind ? Math.Max(0, Math.Min(held.Loaded, mag)) : 0;
            int put = Math.Max(0, Math.Min(mag - keep, have));
            if (!full && held.Weapon.Barrels > 0) put = Math.Min(put, RulesConfig.BarrelsPerReload);
            held.Loaded = keep + put;
            held.FullMag = false;
            held.Weapon.FreeReloadReady = false;
            BoltAction.Chamber(held);
            held.Rounds = kind;
            return put;
        }








        public static bool SwapCell(HeldItem held, List<CellCharge> cells, bool pick, int type, bool dry, out string why)
        {
            if (held == null || held.Weapon == null || !held.Weapon.EatsCells) { why = "weapon"; return false; }
            int at = EnergyCells.Choose(cells, held, pick, type);
            if (at < 0) { why = "noammo"; return false; }
            if (held.Full && (!pick || held.CellType == type)) { why = "full"; return false; }
            why = null;
            if (dry) return true;
            held.Weapon.FreeReloadReady = false;
            CellCharge next = cells[at];
            cells.RemoveAt(at);

            if (held.Loaded > 0) cells.Add(EnergyCells.Back(held));
            held.Loaded = EnergyCells.UsesFor(next, held);
            held.Cap = EnergyCells.CapFor(next, held);
            BoltAction.Chamber(held);
            held.CellType = next.Type;
            held.CellAt = next;
            held.CellAtLoaded = held.Loaded;
            held.Rounds = AmmoKind.Standard;
            return true;
        }


        public static bool ClearJam(HeldItem held, bool dry, out string why)
        {
            if (held == null || held.Weapon == null || !held.Weapon.IsGun) { why = "weapon"; return false; }
            if (!held.Jammed) { why = "notjammed"; return false; }
            why = null;
            if (dry) return true;
            held.Jammed = false;
            return true;
        }
    }







    public enum ItemKind
    {
        BasicBandage = 0, HemoBandage = 1, OintmentBandage = 2, SmellingSalts = 3, Food = 4, Water = 5,
        BloodBag = 6, Caffeine = 7, RubbingAlcohol = 8, Salve = 9, SurgeryKit = 10, Flashbang = 11, Smoke = 12,

        Phagimycin = 13,

        RedBeer = 14, Nudka = 15, Cigarettes = 16, DreamDust = 17, Oxymo = 18, FantaPill = 19, Nomore = 20, Liquid = 21,

        ZeroChew = 22,


        SkinGraft = 23, MedicalRoe = 24, CommonMedical = 25, RestrictedMedical = 26,


        Junk = 27,

        Naloxone = 28, BlueBlood = 29, Immunivax = 30,


        Casing = 31,

        Mod1 = 32, Mod2 = 33, Mod3 = 34, Mod4 = 35, Mod5 = 36, Mod6 = 37, Mod7 = 38, Mod8 = 39,

        Popper = 40,

        EmptyGift = 41,

        CandyCane = 42
    }





    public sealed class ItemDef
    {
        public readonly ItemKind Kind;

        public readonly string NameKey;

        public string Literal;




        public bool Medical;

        public bool NotMeds;

        public bool StopsBleed;

        public bool Bandage;

        public bool BetweenRoomsOnly;

        public Func<RulesConfig, int> Heal;

        public Func<RulesConfig, int> TempHp;

        public Func<RulesConfig, int> Regen, RegenTurns;

        public Func<RulesConfig, int> Uses;

        public int Price;


        public ItemDef(ItemKind kind, string name) { Kind = kind; NameKey = name == null ? null : "nightrun.term.item_" + name; }
    }

    public static class ItemKinds
    {
        public const int Count = 43;

        public const int ModThrowSlots = 8;

        public static ItemKind ModThrow(int slot) { return (ItemKind)((int)ItemKind.Mod1 + slot); }

        public static int ModThrowSlot(ItemKind k) { int s = (int)k - (int)ItemKind.Mod1; return s >= 0 && s < ModThrowSlots ? s : -1; }
        public static void SetModThrowName(ItemKind k, string name) { Defs[(int)k].Literal = name; }


        private static readonly ItemDef[] Defs =
        {
            new ItemDef(ItemKind.BasicBandage, "basic_bandage") { Medical = true, StopsBleed = true, Bandage = true, Heal = c => c.BasicBandageHeal },
            new ItemDef(ItemKind.HemoBandage, "hemo_bandage") { Medical = true, StopsBleed = true, Bandage = true, TempHp = c => c.HemoBandageTemp },

            new ItemDef(ItemKind.OintmentBandage, "ointment_bandage") { Medical = true, StopsBleed = true, Bandage = true, Regen = c => c.OintmentBandageRegen, RegenTurns = c => c.OintmentBandageTurns },
            new ItemDef(ItemKind.SmellingSalts, "smelling_salts"),
            new ItemDef(ItemKind.Food, "food"),
            new ItemDef(ItemKind.Water, "water"),

            new ItemDef(ItemKind.BloodBag, "blood_bag") { BetweenRoomsOnly = true, Heal = c => c.BloodBagHeal },
            new ItemDef(ItemKind.Caffeine, "caffeine"),

            new ItemDef(ItemKind.RubbingAlcohol, "rubbing_alcohol") { Uses = c => c.AlcoholUses },

            new ItemDef(ItemKind.Salve, "salve") { BetweenRoomsOnly = true, Heal = c => c.SalveHeal, Uses = c => c.SalveUses },
            new ItemDef(ItemKind.SurgeryKit, "surgery_kit") { BetweenRoomsOnly = true },
            new ItemDef(ItemKind.Flashbang, "flashbang") { NotMeds = true },
            new ItemDef(ItemKind.Smoke, "smoke") { NotMeds = true },
            new ItemDef(ItemKind.Phagimycin, "phagimycin") { BetweenRoomsOnly = true },
            new ItemDef(ItemKind.RedBeer, "red_beer"),
            new ItemDef(ItemKind.Nudka, "nudka"),
            new ItemDef(ItemKind.Cigarettes, "cigarettes"),
            new ItemDef(ItemKind.DreamDust, "dream_dust"),
            new ItemDef(ItemKind.Oxymo, "oxymo"),
            new ItemDef(ItemKind.FantaPill, "fanta_pill"),
            new ItemDef(ItemKind.Nomore, "nomore"),
            new ItemDef(ItemKind.Liquid, "liquid"),
            new ItemDef(ItemKind.ZeroChew, "zerochew") { NotMeds = true },
            new ItemDef(ItemKind.SkinGraft, "skin_graft") { Medical = true, StopsBleed = true, Heal = c => c.SkinGraftHeal },
            new ItemDef(ItemKind.MedicalRoe, "medical_roe") { Medical = true, StopsBleed = true, Heal = c => c.MedicalRoeHeal },
            new ItemDef(ItemKind.CommonMedical, "common_medical") { Medical = true, StopsBleed = true, Heal = c => c.CommonMedicalHeal },
            new ItemDef(ItemKind.RestrictedMedical, "restricted_medical") { Medical = true, StopsBleed = true, Heal = c => c.RestrictedMedicalHeal },
            new ItemDef(ItemKind.Junk, "junk"),
            new ItemDef(ItemKind.Naloxone, "naloxone"),
            new ItemDef(ItemKind.BlueBlood, "blue_blood") { BetweenRoomsOnly = true },
            new ItemDef(ItemKind.Immunivax, "immunivax") { BetweenRoomsOnly = true },
            new ItemDef(ItemKind.Casing, "casing"),
            new ItemDef(ItemKind.Mod1, null), new ItemDef(ItemKind.Mod2, null), new ItemDef(ItemKind.Mod3, null), new ItemDef(ItemKind.Mod4, null),
            new ItemDef(ItemKind.Mod5, null), new ItemDef(ItemKind.Mod6, null), new ItemDef(ItemKind.Mod7, null), new ItemDef(ItemKind.Mod8, null),
            new ItemDef(ItemKind.Popper, "party_cannon") { NotMeds = true, Price = 40 },
            new ItemDef(ItemKind.EmptyGift, "empty_gift") { NotMeds = true, Price = 10 },
            new ItemDef(ItemKind.CandyCane, "candy_cane") { NotMeds = true, Price = 40 },
        };


        static ItemKinds()
        {
            if (Defs.Length != Count) throw new InvalidOperationException("ItemKinds.Defs 有 " + Defs.Length + " 行，ItemKinds.Count 是 " + Count);
            for (int i = 0; i < Defs.Length; i++)
                if ((int)Defs[i].Kind != i) throw new InvalidOperationException("ItemKinds.Defs 第 " + i + " 行是 " + Defs[i].Kind + "，应该是 " + (ItemKind)i);
        }

        private static readonly ItemDef None = new ItemDef((ItemKind)(-1), null);


        public static ItemDef Def(ItemKind k) { int i = (int)k; return i >= 0 && i < Defs.Length ? Defs[i] : None; }

        public static bool Medical(ItemKind k) { return Def(k).Medical; }
        public static bool StopsBleed(ItemKind k) { return Def(k).StopsBleed; }
        public static bool Bandage(ItemKind k) { return Def(k).Bandage; }
        public static int Heal(ItemKind k, RulesConfig c) { var h = Def(k).Heal; return h == null ? 0 : h(c); }
        public static int TempHp(ItemKind k, RulesConfig c) { var h = Def(k).TempHp; return h == null ? 0 : h(c); }
        public static int Regen(ItemKind k, RulesConfig c) { var h = Def(k).Regen; return h == null ? 0 : h(c); }
        public static int RegenTurns(ItemKind k, RulesConfig c) { var h = Def(k).RegenTurns; return h == null ? 0 : h(c); }

        public static int Uses(ItemKind k, RulesConfig c) { var u = Def(k).Uses; return u == null ? 1 : Math.Max(1, u(c)); }





        public static void Spend(int[] items, ref int[] usesLeft, ItemKind k, RulesConfig c)
        {
            int i = (int)k, uses = Uses(k, c);
            if (uses <= 1) { items[i]--; return; }
            var next = new int[Count];
            if (usesLeft != null) Array.Copy(usesLeft, next, Math.Min(usesLeft.Length, Count));
            int left = next[i] > 0 ? Math.Min(next[i], uses) : uses;
            next[i] = left - 1;
            if (next[i] == 0) items[i]--;
            usesLeft = next;
        }


        public static bool Thrown(ItemKind k) { return Throwables.Of(k) != null; }

        public static bool Rescues(ItemKind k) { return Def(k).Medical; }
        public static bool BetweenRoomsOnly(ItemKind k) { return Def(k).BetweenRoomsOnly; }


        public static string Name(ItemKind k) { var d = Def(k); return d.Literal ?? (d.NameKey == null ? k.ToString() : Loc.T(d.NameKey)); }
    }





    public sealed class SmokeCloud
    {
        public Pos Center;
        public int RoundsLeft;

        public int Radius = 1;
        public SmokeCloud Clone() { return (SmokeCloud)MemberwiseClone(); }
    }


    public enum ArmorWeight { None, Light, Heavy, Medium }




    public enum Identity { Target, Faction, Bystander }







    public enum Attitude { Hostile, Territorial, Parley, Neutral }


    public enum Mood { Hostile, Unaware, Challenging, Waiting, Pacified }





    public enum BodyState { Up, Bleeding, Unconscious, Dead, Fled }





    public enum IncidentKind { KnockedOut, RescuedPlain, RescuedGood, Killed, FledHurt }


    public struct Incident
    {
        public Identity Identity;
        public string FactionId;
        public IncidentKind Kind;
        public string UnitKind;
        public string GunId;

        public int Room;

        public bool Unseen;

        public bool Masked;

        public bool Calm;

        public bool DeathIgnored;

        public int BountyPct;
    }







    public struct GunDrop
    {
        public int UnitId;
        public bool GunLeft;
        public string GunId;
        public int Caliber;
        public int Loaded;
        public bool Jammed;
        public int SpareMags;

        public string[] Mods;

        public int Care;
    }


    public static class NoiseKind
    {
        public const int Gunshot = 0;
        public const int Crowbar = 1;
        public const int Shout = 2;

        public const int Flash = 3;

        public const int Bang = 4;

        public const int Warn = 5;

        public const int Thud = 6;

        public const int Shutter = 7;
    }


    public static class Factions
    {
        public const string Lower = "lower";
        public const string Upper = "upper";
        public const string Security = "security";
        public const string BlackMarket = "black_market";
        public const string Revolution = "revolution";
    }









    public enum IntentKind { None, Stunned, Pursue, Charge, Sweep, Wait, Challenge, Fire, Reposition, Reload, ClearJam, AlarmRun, AlarmPull, Throw, Dash, Investigate,

        Devour,


        LockOn,

        Zone,

        WindUp,

        Unleash,

        Snatch,

        Flee,

        Truce,

        Shutter,

        Haul,

        Lever,

        Call,

        OpenDoor,

        Push,

        Relocate,

        TipShelf,

        Struggle }






    public struct Intent
    {
        public IntentKind Kind;
        public Pos Dest;
        public Dir Dir;
        public int TargetId;



        public Pos PlanAt;
        public bool HasPlanAt;

        public CardKind Card;

        public Pos From;

        public bool MinHit;

        public bool Attacks { get { return Kind == IntentKind.Pursue || Kind == IntentKind.Charge || Kind == IntentKind.Sweep || Kind == IntentKind.LockOn || Kind == IntentKind.Unleash || (Kind == IntentKind.Zone && (Card == CardKind.ScavJunk || Card == CardKind.Pounce)); } }


        public bool Ranged { get { return Kind == IntentKind.Fire || Kind == IntentKind.Reposition || (Kind == IntentKind.Zone && (Card == CardKind.Volley || Card == CardKind.ShotgunBlast || Card == CardKind.GrenadeShot)); } }
    }




    public sealed class Dressing
    {

        public bool Wrapped;

        public int Temp;

        public bool FromRoute;

        public int RegenLeft;

        public Dressing Clone() { return (Dressing)MemberwiseClone(); }


        public static bool Short(Dressing d, int full) { return d == null || !d.Wrapped || d.Temp < full; }


        public static Dressing Apply(Dressing d, int temp, int turns, bool fromRoute)
        {
            if (temp <= 0 && turns <= 0) return d;
            Dressing n = d == null ? new Dressing() : d.Clone();
            if (temp > 0) { n.Wrapped = true; n.Temp = temp; n.FromRoute = fromRoute; }
            if (turns > 0) n.RegenLeft = turns;
            return n;
        }


        public static Dressing Leaving(Dressing d, bool roomWasDone)
        {
            if (d == null) return null;
            bool keep = d.Wrapped && d.FromRoute && roomWasDone;
            if (!keep && d.RegenLeft <= 0) return null;
            Dressing n = d.Clone();
            if (!keep) { n.Wrapped = false; n.Temp = 0; n.FromRoute = false; }
            return n;
        }
    }




    public sealed class Incision
    {

        public int Pain;

        public int Fresh;

        public Incision Clone() { return (Incision)MemberwiseClone(); }


        public static Incision Open(Incision cut, int pain, int max)
        {
            var n = cut == null ? new Incision() : cut.Clone();
            int add = Math.Max(0, Math.Min(pain, max - n.Pain));
            n.Pain += add;
            n.Fresh += add;
            return n;
        }


        public static Incision Ease(Incision cut, int spare)
        {
            if (cut == null || spare <= 0) return cut;
            if (spare >= cut.Pain) return null;
            var n = cut.Clone();
            n.Pain -= spare;
            n.Fresh = Math.Min(n.Fresh, n.Pain);
            return n;
        }
    }

    public sealed class Unit
    {




        public static Unit Friend(int id, string kind, Pos pos, int hp)
        {
            return new Unit { Id = id, Kind = kind, IsAlly = true, Pos = pos, Facing = Dir.Right, Hp = hp, MaxHp = hp, Hands = new HeldItem[0], Items = new int[ItemKinds.Count], Ammo = new Dictionary<int, int>() };
        }

        public int Id;
        public string Kind;



        public bool IsAlly;
        public Pos Pos;
        public Dir Facing;
        public int Hp;
        public int MaxHp;




        public int Armor;




        public ArmorKit Kit;

        public bool LaserPen;

        public int Fabrics;

        public int[] FabricPcts;

        public int[] Keys = new int[KeyCards.Slots];


        public int[] Grenades25By = new int[AmmoKeys.Count];




        public int Grenades25
        {
            get { return UnderRounds.Total(Grenades25By); }
            set { if (value != UnderRounds.Total(Grenades25By)) Grenades25By = UnderRounds.Standard(value); }
        }




        public int UnderLoaded;
        public int Pain;
        public bool FeelsPain;

        public Dressing Dressing;

        public Incision Incision;

        public bool DashesAfterBite;

        public bool JustBit;

        public int Grown;

        public bool Eaten;
        public int StunTurns;

        public int StunnedRound;





        public int StunFreeRound;

        public int DodgesTaken;

        public bool ShockStunned;

        public bool ZapDazed;
        public bool Down;


        public int AP;
        public bool Aimed;
        public int AimedHand = -1;
        public ArmorWeight ArmorWeight;
        public HeldItem[] Hands;
        public int[] Items;

        public int[] UsesLeft;
        public Dictionary<int, int> Ammo;

        public List<CellCharge> Cells;
        public bool LightInjury;
        public bool HeavyInjury;

        public int Luck;

        public int LuckSaves;




        public int CaffeineRound, CaffeineGiven, CaffeinePoints, CaffeineSwings;

        public Needs Needs;

        public Intake Intake;


        public bool Watching;
        public int WatchHand = -1;

        public int WatchTarget;

        public bool Retaliating;
        public int CounterHand = -1;

        public int AttackRound;

        public bool Toolbox;
        public int ToolboxRound;

        public int QuickDrawRound;

        public int Traps;

        public bool UtilityLight;

        public WeaponSpec UtilityBlade;

        public bool UtilityCrowbar;

        public int Stamina;

        public SlotSet Passives;

        public HandFx UtilityHand;

        public HandUse HandUse;

        public int HandCut { get { return UtilityHand != null ? UtilityHand.Cut : 0; } }

        public bool Guarding;
        public int GuardHand = -1;

        public int AimStacks;

        public int AimOnId;

        public int FreeSteps;

        internal int KickClock;

        public bool KickDebt;

        internal int ShotRound;

        public BodyPart AimPart;

        public Wounds Wounds;

        public int FreeAimsUsed;

        public int FreeReloadsUsed;

        public bool ChargeUsed;

        public int WalkedRound;

        public int StepsRound, StepsRoundNo;

        public int RelocatePain;

        public int SprintMoves;

        public int PriedRound;

        public StateBag States = new StateBag();

        public T State<T>() where T : UnitState { return States.Get<T>(); }


        public IEnemyBrain Brain;
        public Intent Intent;
        public int MoveCells;
        public int AttackDamage;
        public int AttackHit;
        public int AttackBleedChance;
        public WeaponClass AttackClass;

        public int MeleeStyle;

        public string MeleeId;

        public CardState Cards;

        public int Stolen = -1;

        public bool Escaped;

        public int HobbledRound;

        public int TrippedRound;

        public HeldItem Grabbed;

        public int HeldBy1;

        public int HeldCost;
        public int ChargeCells;
        public int ChargeMinDist;
        public bool Sweeps;



        public EnemyDef Def { get { return EnemyDefs.Of(Kind); } }

        public bool Pest { get { return EnemyDefs.Of(Kind).Pest; } }

        public bool SawYou;
        public Identity Identity;
        public string FactionId;
        public Attitude Attitude;
        public Mood Mood;
        public int ChallengeLeft;
        public int ChallengeDepth;
        public int VisionCells;
        public bool HasNextFacing;
        public Dir NextFacing;
        public Pos[] Patrol;
        public int PatrolIndex;

        public bool PatrolOneWay;


        public Trait Trait;

        public ErraticKind ErraticKind;

        public Pos[] ErraticCells;

        public Dir ErraticFacing0;

        public List<Pos> TraitPath;
        public Dir TraitFacing;
        public bool TraitTurns;
        public int TraitRound;


        public Pos Post;

        public int WatchId;
        public Pos WatchPost;
        public Dir WatchAway;
        public int WatchPhase;

        public Pos[] CheckLoop;
        public int CheckIdx;
        public int[] CheckIds;
        public Pos[] CheckPosts;

        public int LureRound;
        public Pos LureAt;
        public BodyState Body;
        public int BleedOutLeft;
        public bool HurtByPlayer;
        public int CalmHit;
        public int CalmAct;
        public bool Grudge;
        public bool LastHitByPlayer;
        public bool DownedByOther;
        public bool Rescued;
        public bool RescuedGood;
        public bool Surrendered;

        public bool Panicked;

        public Pos DropAt;


        public HeldItem Gun;
        public int SpareMags;
        public bool LeavesGun;

        public HeldItem Gun2;

        public bool LeavesGun2;

        public string[] GunMods;

        public bool Shields;

        public int Tier;

        public int LootPct = 100;

        public string Affix;

        public int StumbleRound;

        public bool LedgerBoss;

        public int PillboxRound, PillboxUses;

        public int FirstAidRound, FirstAidUses;

        public bool Waylays;




        public int WaylayRound;

        public int WaylayCut;

        public string CarriedCrate;
        public bool Hurt;
        public bool Warned;

        public bool Silenced;

        public int CalibratedId;
        public string CalibratedGun;

        public int PourRound;
        public bool ShoutOwed;




        public int Grenade = -1;

        public bool CarriesGoods;

        public bool LateReturner;

        public bool Barters;

        public bool Rushed;


        public int ChaseSquad = -1, ChaseSlot;


        public bool IsThreat { get { return !IsAlly && !Down && (Mood == Mood.Hostile || Mood == Mood.Challenging); } }





        public bool Captive { get { return Surrendered && Body == BodyState.Fled; } }


        public bool ThrewDown { get { return Panicked || Surrendered; } }

        public Unit Clone()
        {
            var u = (Unit)MemberwiseClone();
            u.States = States.Copy();
            if (Dressing != null) u.Dressing = Dressing.Clone();
            if (Incision != null) u.Incision = Incision.Clone();
            if (Hands != null)
            {
                u.Hands = new HeldItem[Hands.Length];
                for (int i = 0; i < Hands.Length; i++) u.Hands[i] = Hands[i] == null ? null : Hands[i].Clone();
            }
            if (Items != null) u.Items = (int[])Items.Clone();
            if (Ammo != null) u.Ammo = new Dictionary<int, int>(Ammo);
            if (Cells != null) u.Cells = new List<CellCharge>(Cells);
            if (Gun != null) u.Gun = Gun.Clone();
            if (Gun2 != null) u.Gun2 = Gun2.Clone();
            if (Needs != null) u.Needs = Needs.Clone();
            if (Wounds != null) u.Wounds = Wounds.Clone();
            if (Intake != null) u.Intake = Intake.Clone();
            if (Kit != null) u.Kit = Kit.Clone();
            if (Cards != null) u.Cards = Cards.Clone();
            if (Grabbed != null) u.Grabbed = Grabbed.Clone();
            if (Keys != null) u.Keys = (int[])Keys.Clone();
            if (HandUse != null) u.HandUse = HandUse.Clone();
            return u;
        }


        internal void OwnWeapons()
        {
            if (Hands != null) foreach (HeldItem h in Hands) Own(h);
            Own(Gun); Own(Gun2); Own(Grabbed);
        }

        private static void Own(HeldItem h) { if (h != null && h.Weapon != null) h.Weapon = h.Weapon.Clone(); }
    }


    public interface IEnemyBrain
    {

        void Plan(Battle b, Unit self, HashSet<int> claimed);


        void Act(Battle b, Unit self);
    }

    public sealed class Container
    {
        public int Id;
        public Pos Pos;
        public bool Searched;
        public bool Marked;

        public bool Remains;




        public bool Emptied;

        public bool CardLocked;

        public bool Locked;

        public bool Absent;

        public bool Cover;
        public int At;

        public Container Clone() { return (Container)MemberwiseClone(); }
    }



    public enum ActionType { Move, Charge, Shoot, Melee, Aim, Reload, ClearJam, UseItem, Search, OpenDoor, Give, Rescue, Leave, EndTurn, Equip, Unlock, Throw, CutAlarm, Eat, Drink, Ingest, Watch, Retaliate, SetTrap, TakeTrap, Dazzle,

        Volley, TwinStrike, Cqb, Pry, Breathe,

        Guard,

        Sprint,

        ShootAt,

        FireMode,

        Zap,


        CellIn,

        FixArmor,

        Laser,

        PressSwitch,

        Bolt,

        Band,

        SetPart,

        LightMelee,

        HandShot,

        KnockMelee,

        Snipe,

        Pour,

        Shed,

        SwipeCard,

        TipShelf,

        TakeGateCard,

        PowerShock,

        FoesDecide,

        BashShutter,

        ShootShutter,

        Registered,

        Popper,

        CandyCane,

        OpenGift,

        TakeApart, PryBox
    }


    public struct BattleAction
    {

        public Pos[] Way;
        public ActionType Type;




        public int ActorId;
        public Pos Cell;
        public Pos Cell2;
        public int TargetId;
        public int Hand;

        public int Picked;
        public ItemKind Item;
        public HeldItem Held;

        public string Act;

        public long Pack;

        public int TargetId2;

        public int Boost;
        public bool PickRounds;
        public bool Under;
        public bool PickCell;
        public int CellType;
        public AmmoKind Rounds;

        public int Amount;
        public int Grade;
        public bool Whole;

        public bool Anyway;

        public Harm Harm;

        public FoodFx Fx;

        public Dose Dose;


        public static BattleAction Registered(string act, int actor, Pos cell = default(Pos), int targetId = 0) { return new BattleAction { Type = ActionType.Registered, Act = act, ActorId = actor, Cell = cell, TargetId = targetId }; }

        public static BattleAction Unlock(int doorId, bool crowbar) { return new BattleAction { Type = ActionType.Unlock, TargetId = doorId, Hand = crowbar ? 1 : 0 }; }


        public static BattleAction TakeGateCard() { return new BattleAction { Type = ActionType.TakeGateCard }; }

        public static BattleAction BashShutter(int hand, int doorId) { return new BattleAction { Type = ActionType.BashShutter, Hand = hand, TargetId = doorId }; }
        public static BattleAction ShootShutter(int hand, int doorId) { return new BattleAction { Type = ActionType.ShootShutter, Hand = hand, TargetId = doorId }; }

        public static BattleAction BashCover(int hand, Pos cell) { return new BattleAction { Type = ActionType.BashShutter, Hand = hand, TargetId = -1, Cell = cell }; }
        public static BattleAction ShootCover(int hand, Pos cell) { return new BattleAction { Type = ActionType.ShootShutter, Hand = hand, TargetId = -1, Cell = cell }; }
        public static BattleAction Swipe(int doorId, int card) { return new BattleAction { Type = ActionType.SwipeCard, TargetId = doorId, Hand = card }; }

        public static BattleAction TipShelfAt(Pos shelf) { return new BattleAction { Type = ActionType.TipShelf, Cell = shelf }; }

        public static BattleAction Popper(Pos toward) { return new BattleAction { Type = ActionType.Popper, Cell = toward }; }

        public static BattleAction CandyCane(int targetId) { return new BattleAction { Type = ActionType.CandyCane, TargetId = targetId }; }

        public static BattleAction OpenGift(int near) { return new BattleAction { Type = ActionType.OpenGift, Amount = near }; }
        public static BattleAction TakeApart(int containerId, int part) { return new BattleAction { Type = ActionType.TakeApart, TargetId = containerId, Amount = part }; }
        public static BattleAction PryBox(int containerId) { return new BattleAction { Type = ActionType.PryBox, TargetId = containerId }; }

        public static BattleAction Move(Pos dest, Pos[] way = null) { return new BattleAction { Type = ActionType.Move, Cell = dest, Way = way }; }
        public static BattleAction Charge(int hand, int targetId, Pos dest) { return new BattleAction { Type = ActionType.Charge, Hand = hand, TargetId = targetId, Cell = dest }; }

        public static BattleAction Ram(int hand, Pos stand, Pos at) { return new BattleAction { Type = ActionType.Charge, Hand = hand, TargetId = -1, Cell = stand, Cell2 = at }; }
        public static BattleAction Shoot(int hand, int targetId) { return new BattleAction { Type = ActionType.Shoot, Hand = hand, TargetId = targetId }; }

        public static BattleAction ShootAt(int hand, Pos cell) { return new BattleAction { Type = ActionType.ShootAt, Hand = hand, Cell = cell }; }
        public static BattleAction Band(int hand, Pos a, Pos b) { return new BattleAction { Type = ActionType.Band, Hand = hand, Cell = a, Cell2 = b }; }
        public static BattleAction Melee(int hand, int targetId) { return new BattleAction { Type = ActionType.Melee, Hand = hand, TargetId = targetId }; }
        public static BattleAction KnockMelee(int hand, int targetId) { return new BattleAction { Type = ActionType.KnockMelee, Hand = hand, TargetId = targetId }; }
        public static BattleAction PowerShock(int hand, int targetId) { return new BattleAction { Type = ActionType.PowerShock, Hand = hand, TargetId = targetId }; }
        public static BattleAction LightMelee(int hand, int targetId) { return new BattleAction { Type = ActionType.LightMelee, Hand = hand, TargetId = targetId }; }

        public static BattleAction Zap(int hand, int targetId) { return new BattleAction { Type = ActionType.Zap, Hand = hand, TargetId = targetId }; }

        public static BattleAction Equip(int hand, HeldItem held) { return new BattleAction { Type = ActionType.Equip, Hand = hand, Held = held }; }

        public static BattleAction Aim(int hand = -1) { return new BattleAction { Type = ActionType.Aim, Hand = hand }; }
        public static BattleAction Reload(int hand) { return new BattleAction { Type = ActionType.Reload, Hand = hand }; }

        public static BattleAction CellIn(int hand) { return new BattleAction { Type = ActionType.CellIn, Hand = hand }; }

        public static BattleAction Reload(int hand, AmmoKind rounds) { return new BattleAction { Type = ActionType.Reload, Hand = hand, PickRounds = true, Rounds = rounds }; }

        public static BattleAction UnderReload(int hand) { return new BattleAction { Type = ActionType.Reload, Hand = hand, Under = true }; }
        public static BattleAction UnderReload(int hand, AmmoKind rounds) { return new BattleAction { Type = ActionType.Reload, Hand = hand, Under = true, PickRounds = true, Rounds = rounds }; }

        public static BattleAction ReloadCell(int hand, int type) { return new BattleAction { Type = ActionType.Reload, Hand = hand, PickCell = true, CellType = type }; }
        public static BattleAction ClearJam(int hand) { return new BattleAction { Type = ActionType.ClearJam, Hand = hand }; }
        public static BattleAction Bolt(int hand) { return new BattleAction { Type = ActionType.Bolt, Hand = hand }; }

        public static BattleAction FixArmor() { return new BattleAction { Type = ActionType.FixArmor }; }
        public static BattleAction Pour(int targetId) { return new BattleAction { Type = ActionType.Pour, TargetId = targetId }; }
        public static BattleAction Use(ItemKind item) { return new BattleAction { Type = ActionType.UseItem, Item = item }; }

        public static BattleAction Throw(ItemKind item, Pos cell) { return new BattleAction { Type = ActionType.Throw, Item = item, Cell = cell }; }

        public static BattleAction Give(int targetId, ItemKind item) { return new BattleAction { Type = ActionType.Give, TargetId = targetId, Item = item }; }

        public static BattleAction GiveChem(int targetId, ItemKind item, int purity) { return new BattleAction { Type = ActionType.Give, TargetId = targetId, Item = item, Amount = purity }; }

        public static BattleAction PressSwitch(int switchId) { return new BattleAction { Type = ActionType.PressSwitch, TargetId = switchId }; }

        public static BattleAction Rescue(int targetId, ItemKind item) { return new BattleAction { Type = ActionType.Rescue, TargetId = targetId, Item = item }; }
        public static BattleAction OpenDoor(int doorId) { return new BattleAction { Type = ActionType.OpenDoor, TargetId = doorId }; }
        public static BattleAction Search(int containerId) { return new BattleAction { Type = ActionType.Search, TargetId = containerId }; }
        public static BattleAction Leave() { return new BattleAction { Type = ActionType.Leave }; }
        public static BattleAction Shed() { return new BattleAction { Type = ActionType.Shed }; }

        public string Orders;
        internal static BattleAction FoesDecide(string orders) { return new BattleAction { Type = ActionType.FoesDecide, Orders = orders }; }
        public static BattleAction EndTurn() { return new BattleAction { Type = ActionType.EndTurn }; }

        public static BattleAction CutAlarm() { return new BattleAction { Type = ActionType.CutAlarm }; }

        public static BattleAction Eat(int kcal, FoodFx fx = default(FoodFx)) { return new BattleAction { Type = ActionType.Eat, Item = ItemKind.Food, Amount = kcal, Fx = fx }; }

        public static BattleAction Drink(int ml, WaterGrade grade, bool whole, Harm harm = default(Harm), FoodFx fx = default(FoodFx)) { return new BattleAction { Type = ActionType.Drink, Item = ItemKind.Water, Amount = ml, Grade = (int)grade, Whole = whole, Harm = harm, Fx = fx }; }

        public static BattleAction Ingest(Dose dose) { return new BattleAction { Type = ActionType.Ingest, Item = dose != null ? dose.Item : ItemKind.Liquid, Dose = dose }; }

        public static BattleAction Watch(int hand = -1) { return new BattleAction { Type = ActionType.Watch, Hand = hand }; }

        public static BattleAction Snipe(int hand, int targetId) { return new BattleAction { Type = ActionType.Snipe, Hand = hand, TargetId = targetId }; }
        public static BattleAction Laser(Pos cell, int hand = -1) { return new BattleAction { Type = ActionType.Laser, Cell = cell, Hand = hand }; }

        public static BattleAction Retaliate(int hand = -1) { return new BattleAction { Type = ActionType.Retaliate, Hand = hand }; }

        public static BattleAction SetTrap(Pos cell) { return new BattleAction { Type = ActionType.SetTrap, Cell = cell }; }

        public static BattleAction TakeTrap(Pos cell) { return new BattleAction { Type = ActionType.TakeTrap, Cell = cell }; }

        public static BattleAction Dazzle(int targetId) { return new BattleAction { Type = ActionType.Dazzle, TargetId = targetId }; }

        public static BattleAction Volley(int hand, int targetId, int targetId2) { return new BattleAction { Type = ActionType.Volley, Hand = hand, TargetId = targetId, TargetId2 = targetId2 }; }

        public static BattleAction TwinStrike(int hand, int targetId, int targetId2) { return new BattleAction { Type = ActionType.TwinStrike, Hand = hand, TargetId = targetId, TargetId2 = targetId2 }; }

        public static BattleAction Cqb(int targetId, Pos cell) { return new BattleAction { Type = ActionType.Cqb, TargetId = targetId, Cell = cell }; }

        public static BattleAction Pry(int targetId) { return new BattleAction { Type = ActionType.Pry, TargetId = targetId }; }

        public static BattleAction Breathe() { return new BattleAction { Type = ActionType.Breathe }; }

        public static BattleAction Guard() { return new BattleAction { Type = ActionType.Guard }; }

        public static BattleAction Sprint() { return new BattleAction { Type = ActionType.Sprint }; }
        public static BattleAction HandShot(int targetId) { return new BattleAction { Type = ActionType.HandShot, TargetId = targetId }; }

        public static BattleAction SwitchMode(int hand) { return new BattleAction { Type = ActionType.FireMode, Hand = hand, Amount = -1 }; }
        public static BattleAction SetPart(BodyPart part) { return new BattleAction { Type = ActionType.SetPart, Amount = (int)part }; }
        public static BattleAction SetMode(int hand, FireMode mode) { return new BattleAction { Type = ActionType.FireMode, Hand = hand, Amount = (int)mode }; }
    }


    public enum EventType
    {
        RoundStart, Intent, Moved, MeleeHit, MeleeMiss, ShotHit, ShotMiss, Jammed, JamCleared, Reloaded, Aimed, AimLost,
        Damaged, BleedStart, BleedTick, BleedStopped, Healed, Stunned, PainSkip, LightInjury, HeavyInjury,
        Revived, UnitDown, PlayerDown, Searched, EnemyHit, EnemyMiss, Cleared, ObjectiveDone, Left, Timeout,

        HoleWarn, Emerged, HoleBlocked, DoorOpened,
        Challenged, TurnedHostile, CalmedDown, Pacified, Gave, DownBleeding, KnockedOut, BledOut, Rescued, Fled, SneakAttack, CaughtStealing, Unlocked, UnlockFailed,


        EnemyShotHit, EnemyShotMiss, EnemyShotVoid, EnemyJammed, EnemyJamCleared, EnemyReloaded,

        Shouted,



        Noise, HeardNoise,


        Witnessed,


        ItemUsed, Thrown, Flashed, SmokeGone,



        AlarmRun, AlarmRung, AlarmCut, AlarmCutSeen, Reinforced, SiteAlerted,




        StrayHit,



        Ate, Drank, FellSick, Poisoned,




        Dosed, Tipsy, PainLocked, Dazed, Caffeinated, Nourished, Overdosed,


        Warned,


        Surrendered,

        ArmorWorn,

        ArmorHit,










        Watching, Retaliating, StanceLost, Reacted, Countered, EnemyThrown, EnemyThrowVoid, TrapSet, TrapTaken, TrapSprung, ToolboxEquip, Dazzled, DazzleWorn,








        DualShot, DualStrike, CqbStep, Pried, Crashed, Breathed, Energized,






        Guarding, Guarded, Suppressed, Pierced,

        Sprinted,



        ShotgunBlast,

        LuckSaved,



        Returned, Bartered,


        Critical,

        EnemyFirst,



        ZapHit, ZapMiss, StunShrugged,


        Poured, CutAche,

        Gnawed,







        AlertRose, AlertFell, AlertSpotted, InvestigateStart, InvestigateEnd,


        BossCleared,

        Devoured,


        Shielded,


        BossPrize,


        ArmorFixed,


        Runaway,


        Stole,

        Escaped,

        Pushed,

        Hobbled,

        WindUpBroken,

        Junk,

        Rallied,

        FleeShuffled,


        RatsRouted,


        MissingFound,




        Lured,

        SmokeSeen,



        CarrierLeft,


        Waylaid,


        Waylay,

        AlertGraceOver,




        ShutterRaised, ShutterLowered,

        GiftLimit,


        ShuttersCycled,

        LeverPulled,

        ShuttersFlipped,

        LedgerSpawnWarn,

        LedgerSpawned,

        LedgerOpened,

        PillboxKick,


        CartelWatching,





        HardCard,



        HardCardFx,

        MaskBroken,



        GrenadeBlast,



        ShotgunPellet,


        UnderLoaded,



        Hasted, Numbed, Holding, HeldOn, OverSafe,

        Bolted,

        BandShot, BandDone,

        FreeStep, Wounded,


        Misfire, EnemyMisfire,

        Knocked,


        GrenadeDodged,

        HandShot,

        HandThorn,

        TempSoak,

        KickedBack,

        DoorOrdered,

        Dressed,

        LinerSoak,

        CardSwiped,

        ColdChill,

        ShelfTipped,

        Gripped, GripBroken, GuardShot,

        GateCardTaken,

        CaptainWatch, CaptainRespond,

        AimKept,

        Flavored,

        ArcShocked,

        FeatureFx,

        FiredAgain,

        PoolBurn,

        Ached,

        ShutterHit,

        AllyPlaced, AllyTaken,

        AllyBeam,

        Shifted,

        AllySaid,

        AlliesActed,


        Pinned, Unpinned, Struggled,

        AllyCell,

        PopperFired,

        CaneHooked,

        Shattered,

        AllyBlast,


        AllyDrop,

        HandBladeBack,


        GroundLaid, GroundLifted, GroundHit, GroundGone,

        GroundWorn,

        AttackBroken,

        PocketUsed,


        LockPartOff, LockLayerOpen, LockPryFailed,

        ArmorMended,

        Feared, FearWorn,

        Linked
    }


    public static class AlertSource
    {
        public const int Near = 0;
        public const int Crowbar = 1;
        public const int Miss = 2;
        public const int Clock = 3;
        public const int Missing = 4;
        public const int Junk = 5;
        public const int Smoke = 6;
        public const int Switch = 7;
        public const int Laser = 8;
        public const int Idle = 10;
        public const int Casing = 9;
        public const int Author = 13;
        public const int Gift = 14;
        public const int Bash = 12;
        public const int Sniper = 15;
        public const int Mate = 11;
    }





    public struct BattleEvent
    {
        public EventType Type;
        public int UnitId;
        public int TargetId;
        public int Amount;
        public Pos From;
        public Pos To;




        public int Roll;
        public int Chance;






        public int Outcome;
        public int EndX, EndY;

        public int EndHigh;



        public int StartX, StartY;
        public bool HasStart;

        public int Barrel;

        public bool Light;

        public int Hand { get { return _hand - 1; } internal set { _hand = value + 1; } }
        private int _hand;

        public int Radius { get; internal set; }

        public string Item { get; internal set; }

        public ShotReport Report;

        public HurtNote Note { get; internal set; }

        public override string ToString()
        {
            return Type + " u" + UnitId + " t" + TargetId + " n" + Amount + " " + From + "->" + To;
        }
    }





    public struct ShotPreview
    {

        public int Written { get { return Sneak ? SneakDamage : Damage; } }
        public Pos From;
        public Pos Stand;
        public bool Peek;
        public int JamPermille;
        public int Care;
        public int CritPermille;
        public int CritStyle;
        public int CritComposure;
        public bool CritImmune;
        public int Again;
        public int LastRoundShot;
        public bool HasGun;
        public bool Visible;
        public Pos BlockedAt;
        public int Distance;
        public int Chance;




        public int BlockPct;
        public int BlockerId;
        public int Base;
        public int RangePenalty;
        public int CapPenalty;
        public bool RangeCapped;
        public int DodgePenalty;
        public int DodgeAccuracy;
        public int DodgeAim;
        public int HitTotal;

        public int FirstPct, DodgePct, DodgeSum, OpenRaw;
        public bool Sure;
        public int CoverPenalty;
        public bool CornerCover;
        public int VolleyPenalty;
        public int WatchPenalty;
        public int Limit;
        public int AimBonus;
        public BodyPart Part;

        public int PartChance, PartDamage;
        public int Spill;
        public int AimStacks;




        public int[] ShotChances;

        internal ShotLine[] Lines;

        public List<StatRow> Rows;

        public int LaterDamage;

        public List<HitGives> Gives;

        public bool Depends, Chancy, Unsure;
        public int AimOverflow;
        public int OverPenCut;
        public int AimOverflowBonus;
        public int Damage;
        public int PoolDamage;
        public int HpDamage;

        public int OwnPart { get; internal set; }
        public bool Sneak;
        public int SneakDamage;


        public int ShieldId;

        public int Guns;
        public int PierceId;
        public int PiercePct;
        public bool BipodBlocked;
        public AmmoKind Rounds;
        public int Shots;

        public FireMode Mode;

        public int[] Recoil;

        public int RecoilNow;

        public int[] SweepIds;
        public bool Loaded;
        public bool NeedsBolt;
        public bool Jammed;

        public GunState Gun { get { return Jammed ? GunState.Jammed : !Loaded ? GunState.Empty : NeedsBolt ? GunState.NeedsBolt : GunState.Ready; } }

        public bool Shotgun;

        public bool Grenade;




        public AmmoKind GrenadeKind;
        public int LandPct;
        public List<Pos> LandCells;
        public List<int> LandPermille;

        public Pos Aim;
        public List<Pos> FanCells;
        public List<FanHit> Fan;

        public Dictionary<int, double> FanLost;

        public List<StrayOdds> Strays;
    }





    public struct MeleeOdds
    {

        public int Written { get { return Sneak ? SneakDamage : Damage; } }
        public int Base;
        public int AimDamage;

        public List<StatRow> Rows;
        public int DodgePenalty;
        public int Open;
        public HitOdds Odds;
        public int Chance;

        public int Limit { get { return Odds.A - (Open - Math.Min(0, DodgePenalty)); } }
        public int CritPermille;
        public int CritStyle;
        public int CritComposure;
        public bool CritImmune;
        public int Damage;
        public bool Sneak;
        public int SneakDamage;
        public bool Breaks;
    }





    public struct FanHit
    {
        public int UnitId;
        public Pos Pos;
        public int Chance;
        public int Damage;
        public int CritPermille;

        public int AvgDamage, MinDamage, MaxDamage, AnyHitPct;

        public double PelletOdds;
        public int Pellets;




        public bool PassedThrough;
        public int PassFrom;
        public double[] Dist;




        public int Dodge, DodgeDamage;
        public bool Shielded;

        public int ShieldId;
    }


    public struct StrayOdds
    {
        public int UnitId;
        public int Pct;
    }


    public sealed class BattleStats
    {
        public int Rounds;
        public int MeleeSwings, MeleeHits;

        public int ZapsUsed;
        public int ShootActions, BulletsFired, BulletsHit, Jams;
        public int Crits;
        public int CritsTaken;
        public int StrayHits;
        public int AmmoUsed, BandagesUsed, SaltsUsed;
        public int LuckSaves;
        public int Kills;
        public int EnemyAttacks, EnemyHits;
        public int DamageTaken, BledHp, PeakPain, TurnsLostToPain;
        public int ContainersSearched;
        public int Noticed;
        public int TheftSeen;





        public int Spotted;
        public int Bartered;

        public int DamageDealt, TopHit;


        public void Add(BattleStats o)
        {
            Rounds += o.Rounds;
            MeleeSwings += o.MeleeSwings; MeleeHits += o.MeleeHits; ZapsUsed += o.ZapsUsed;
            ShootActions += o.ShootActions; BulletsFired += o.BulletsFired; BulletsHit += o.BulletsHit; Jams += o.Jams;
            Crits += o.Crits; CritsTaken += o.CritsTaken; StrayHits += o.StrayHits;
            AmmoUsed += o.AmmoUsed; BandagesUsed += o.BandagesUsed; SaltsUsed += o.SaltsUsed; LuckSaves += o.LuckSaves;
            Kills += o.Kills; EnemyAttacks += o.EnemyAttacks; EnemyHits += o.EnemyHits;
            DamageTaken += o.DamageTaken; BledHp += o.BledHp; PeakPain = Math.Max(PeakPain, o.PeakPain); TurnsLostToPain += o.TurnsLostToPain;
            ContainersSearched += o.ContainersSearched; Noticed += o.Noticed; TheftSeen += o.TheftSeen; Spotted += o.Spotted; Bartered += o.Bartered;
            DamageDealt += o.DamageDealt; TopHit = Math.Max(TopHit, o.TopHit);
        }

        public BattleStats Clone() { return (BattleStats)MemberwiseClone(); }
    }



    public sealed class Loadout
    {
        public HeldItem Left;
        public HeldItem Right;




        public ArmorPiece[] Worn;




        public int Fabrics;

        public int[] FabricPcts;

        public int[] Keys = new int[KeyCards.Slots];




        public int[] Grenades25By = new int[AmmoKeys.Count];

        public int Grenades25
        {
            get { return UnderRounds.Total(Grenades25By); }
            set { if (value != UnderRounds.Total(Grenades25By)) Grenades25By = UnderRounds.Standard(value); }
        }

        public int FlatArmor;
        public ArmorWeight ArmorWeight = ArmorWeight.None;

        public bool LaserPen;
        public bool Crowbar;
        public bool Wire;
        public bool WireCutter;

        public bool Toolbox;

        public int RatTraps;

        public bool UtilityLight;

        public WeaponSpec UtilityBlade;

        public bool UtilityCrowbar;

        public int Stamina = -1;

        public SlotSet Passives;

        public HandFx UtilityHand;


        public int StaminaCap(RulesConfig c, Battle b = null) { return Guards.Least(c.StaminaMax + StatLines.Add(Stat.MaxStamina, new StatAsk(b, c, this)), 0, "体力上限"); }




        public void SetPassives(SlotSet p, RulesConfig c)
        {
            UtilityDefs.Changed(Passives, p, Needs, States);
            Passives = p;
            if (Stamina >= 0) Stamina = System.Math.Min(Stamina, StaminaCap(c));
        }
        public int Hp = -1;

        public int HealPct = 100;


        public static int HealOf(ItemKind k, RulesConfig c, int healPct) { return Cut(ItemKinds.Heal(k, c), healPct); }

        public static int TempHpOf(ItemKind k, RulesConfig c, int healPct) { return Cut(ItemKinds.TempHp(k, c), healPct); }
        public static int RegenOf(ItemKind k, RulesConfig c, int healPct) { return Cut(ItemKinds.Regen(k, c), healPct); }

        public static int SurgeryHealOf(RulesConfig c, int healPct) { return Cut(c.SurgeryHeal, healPct); }

        public static int BlueBloodOf(RulesConfig c, int healPct) { return Cut(c.BlueBloodHealPerRoom, healPct); }
        private static int Cut(int v, int pct) { return (v * Math.Max(0, pct) + 50) / 100; }

        public Dressing Dressing;

        public Incision Incision;
        public int Pain;

        public int Luck;

        public int LuckSaves;
        public bool LightInjury;
        public bool HeavyInjury;

        public bool SantaHat;
        public int[] Items = new int[ItemKinds.Count];

        public int[] UsesLeft;
        public Dictionary<int, int> Ammo = new Dictionary<int, int>();

        public List<CellCharge> Cells;

        public Needs Needs;

        public Intake Intake = new Intake();

        public Streaks Streaks;

        public StateBag States = new StateBag();




        public bool UseBetweenRooms(ItemKind item, RulesConfig c) { return UseBetweenRooms(item, c, false); }










        public bool UseBetweenRooms(ItemKind item, RulesConfig c, bool dry) { return UseBetweenRooms(item, c, dry, 0); }


        public bool UseBetweenRooms(ItemKind item, RulesConfig c, bool dry, int actual)
        {
            if (Items[(int)item] <= 0) return false;
            int maxHp = MaxHp(c), hp = Hp < 0 ? maxHp : Hp;
            bool hurt = hp < maxHp;
            bool useful;
            switch (item)
            {
                case ItemKind.HemoBandage: useful = BleedState.Now(States) || Dressing.Short(Dressing, TempHpOf(item, c, HealPct)); break;
                case ItemKind.BasicBandage:
                case ItemKind.OintmentBandage:
                case ItemKind.SkinGraft:
                case ItemKind.MedicalRoe:
                case ItemKind.CommonMedical:
                case ItemKind.RestrictedMedical: useful = BleedState.Now(States) || hurt; break;
                case ItemKind.BloodBag:
                case ItemKind.Salve: useful = hurt; break;
                case ItemKind.SurgeryKit: useful = Items[(int)ItemKind.BasicBandage] > 0 && (hurt || HeavyInjury); break;
                case ItemKind.Phagimycin: useful = Needs != null && Needs.Cure(true); break;
                case ItemKind.ZeroChew: { string why; useful = Needs != null && Needs.CanSuppress(c, out why); } break;
                case ItemKind.Naloxone: useful = Intake != null && Intake.NaloxoneUseful; break;
                case ItemKind.BlueBlood: useful = Intake == null || !Intake.BlueBlood; break;
                case ItemKind.Immunivax: useful = Intake == null || Intake.ImmuneRooms >= 0; break;
                default: useful = false; break;
            }
            if (!useful || dry) return useful;
            if (item == ItemKind.Naloxone || item == ItemKind.BlueBlood || item == ItemKind.Immunivax)
            {
                if (Intake == null) Intake = new Intake();
                if (item == ItemKind.Naloxone) Intake.Naloxone(c);
                else if (item == ItemKind.BlueBlood) Intake.BlueBlood = true;
                else
                {
                    Intake.Immunize(actual);
                    if (Intake.Immune && Needs != null) Needs.Cure(false);
                }
                Items[(int)item]--;
                return true;
            }
            if (item == ItemKind.ZeroChew) { Needs.SuppressAppetite(c); Items[(int)item]--; return true; }
            if (item == ItemKind.Phagimycin) { Needs.Cure(false); Items[(int)item]--; return true; }
            if (item == ItemKind.SurgeryKit)
            {

                Items[(int)ItemKind.BasicBandage]--;
                if (HeavyInjury) { HeavyInjury = false; LightInjury = true; }
                Hp = System.Math.Min(maxHp, hp + SurgeryHealOf(c, HealPct));
                Incision = Incision.Open(Incision, c.SurgeryCutPain, c.PainMax);
                return true;
            }
            ItemKinds.Spend(Items, ref UsesLeft, item, c);
            if (ItemKinds.StopsBleed(item)) States.Drop<BleedState>();
            Hp = System.Math.Min(maxHp, hp + HealOf(item, c, HealPct));

            Dressing = Dressing.Apply(Dressing, TempHpOf(item, c, HealPct), ItemKinds.RegenTurns(item, c), true);
            return true;
        }


        public HeldItem Hand(int hand) { return hand == 0 ? Left : hand == 1 ? Right : null; }





        public bool Reload(int hand, bool pick, AmmoKind rounds, bool dry, out string why)
        {
            if (Ammo == null) Ammo = new Dictionary<int, int>();
            return Reloading.Reload(Hand(hand), Ammo, Cells, pick, rounds, dry, out why);
        }


        public bool ReloadCell(int hand, bool pick, int type, bool dry, out string why)
        {
            if (Cells == null) Cells = new List<CellCharge>();
            return Reloading.SwapCell(Hand(hand), Cells, pick, type, dry, out why);
        }


        public bool ClearJam(int hand, bool dry, out string why) { return Reloading.ClearJam(Hand(hand), dry, out why); }


        public void Rest(RulesConfig c)
        {
            int hp = Hp < 0 ? c.PlayerMaxHp : Hp;
            Hp = System.Math.Min(MaxHp(c), hp + c.RestHeal);

            if (Needs != null) { Needs.Fed = c.FedMax; Needs.Water = c.WaterMax; }
        }







        public int StaminaEnterRoom(RulesConfig c) { int fed, ml; return StaminaEnterRoom(c, out fed, out ml); }





        public int StaminaEnterRoom(RulesConfig c, out int fedSpent, out int mlSpent)
        {
            fedSpent = 0; mlSpent = 0;
            int now = Stamina < 0 ? c.StaminaMax : Stamina;
            var ask = new StatAsk(null, c, this);
            ask.Way = Ways.RegainRoom;
            int full = StaminaRules.Full(c.StaminaPerRoom, ask);
            int gain = c.RoomRegainCostsNeeds ? StaminaRules.Gain(full, c.BreatheGainWeak, Needs, c) : StaminaRules.Regain(full, Needs, c);
            Stamina = System.Math.Max(now, System.Math.Min(StaminaCap(c), now + gain));
            int got = Stamina - now;
            if (c.RoomRegainCostsNeeds && got > 0) StaminaRules.PayNeeds(Needs, c.RoomRegainFed, c.RoomRegainWater, out fedSpent, out mlSpent);
            return got;
        }


        public int StaminaBoost(int n, RulesConfig c)
        {
            int now = Stamina < 0 ? c.StaminaMax : Stamina;
            Stamina = System.Math.Max(now, System.Math.Min(StaminaCap(c), now + System.Math.Max(0, n)));
            return Stamina - now;
        }






        public int NeedsEnterRoom(RulesConfig c)
        {



            bool immune = Intake != null && Intake.Immune;
            int mild = immune ? 0 : Substances.MildPoisonHp(Intake, c);
            if (Needs == null) return LoseHp((Intake != null && Intake.Poisoned && !immune ? c.PoisonHpPerRoom : 0) + mild, c);
            int hp = Needs.EnterRoom(c);
            if (immune && Needs.Poisoned) hp -= c.PoisonHpPerRoom;
            return LoseHp(hp + mild, c);
        }


        public int BlueBloodEnterRoom(RulesConfig c)
        {
            if (Intake == null || !Intake.BlueBlood) return 0;
            int hp = Hp < 0 ? c.PlayerMaxHp : Hp;
            int after = System.Math.Max(hp, System.Math.Min(MaxHp(c), hp + BlueBloodOf(c, HealPct)));
            Hp = after;
            return after - hp;
        }


        public int MaxHp(RulesConfig c, Battle b = null) { return Guards.Least(c.PlayerMaxHp + StatLines.Add(Stat.MaxHp, new StatAsk(b, c, this)), 1, "生命上限"); }


        public int FoodEnterRoom(RulesConfig c)
        {
            int heal = 0;
            if (Needs != null) { heal = Needs.NextHeal; Needs.NextHeal = 0; }
            if (Intake != null && Intake.SteroidRooms > 0) heal += c.SteroidHeal;
            if (heal <= 0) return 0;
            int hp = Hp < 0 ? MaxHp(c) : Hp;
            int after = System.Math.Max(hp, System.Math.Min(MaxHp(c), hp + heal));
            Hp = after;
            return after - hp;
        }


        public void PassRoomIntake(RulesConfig c)
        {
            if (Intake == null) return;
            bool boosted = Intake.SteroidRooms > 0;
            Intake.ImmunePass();
            if (boosted && Hp > MaxHp(c)) Hp = MaxHp(c);
        }







        public IntakeResult Ingest(Dose d, RulesConfig c, Rng rng, out string why)
        {
            why = null;
            var r = new IntakeResult();
            if (d == null || Items[(int)d.Item] <= 0) { why = "noitem"; return r; }
            if (d.Item == ItemKind.Liquid && d.Ml <= 0) { why = "full"; return r; }
            if (Intake == null) Intake = new Intake();
            int pain = Pain;
            if (d.Steroid && Hp < 0) Hp = MaxHp(c);
            r = Substances.Take(d, ref pain, Needs, Intake, false, c, rng);

            Incision = Incision.Ease(Incision, Substances.ReliefOnCut(d, c) - Pain);
            Pain = pain;
            if (d.Item != ItemKind.Liquid || d.Emptied) Items[(int)d.Item]--;
            if (r.Water.HpLost > 0) r.Water.HpLost = LoseHp(r.Water.HpLost, c);

            if (r.OverdoseHp > 0) r.OverdoseHp = LoseHp(r.OverdoseHp, c);
            if (r.Lethal)
            {
                r.Down = Collapse(c);
                r.Revived = !r.Down;
            }
            return r;
        }


        public bool Collapse(RulesConfig c)
        {
            if (SaltsState.Stand(this, c)) return false;
            Hp = 0;
            return true;
        }

        private int LoseHp(int n, RulesConfig c)
        {
            if (n <= 0) return 0;
            int hp = Hp < 0 ? c.PlayerMaxHp : Hp;
            int after = System.Math.Max(System.Math.Min(hp, c.NeedsHpFloor), hp - n);
            Hp = after;
            return hp - after;
        }


        public int Eat(int kcal, RulesConfig c, bool dry, out string why, FoodFx fx = default(FoodFx), bool anyway = false)
        {
            if (Needs == null) { why = "off"; return -1; }
            if (Items[(int)ItemKind.Food] <= 0) { why = "noitem"; return -1; }
            if (!Needs.CanEat(kcal, c, out why, anyway)) return -1;
            if (dry) return 0;
            Items[(int)ItemKind.Food]--;
            int got = Needs.Eat(kcal, c);
            LastFx = Fed(fx, c);
            return got;
        }


        public FxResult LastFx;


        private FxResult Fed(FoodFx fx, RulesConfig c)
        {
            if (!fx.Any) return new FxResult();
            int pain = Pain;
            FxResult r = FoodTraits.Apply(fx, Needs, ref pain, c);
            Pain = pain;
            if (fx.Frozen) StaminaBoost(c.FrozenStamina, c);
            return r;
        }





        public DrinkResult Drink(int available, WaterGrade g, bool whole, RulesConfig c, Rng rng, out string why, Harm harm = default(Harm), FoodFx fx = default(FoodFx), bool anyway = false)
        {
            var r = new DrinkResult();
            if (Needs == null) { why = "off"; return r; }
            if (Items[(int)ItemKind.Water] <= 0) { why = "noitem"; return r; }
            if (!Needs.CanDrink(available, g, whole, c, out why, anyway)) return r;
            bool serum = Intake != null && Intake.SerumRooms > 0;
            r = Needs.Drink(available, g, whole, c, rng, harm, serum || (Intake != null && Intake.Immune), fx.Chilled, serum, anyway);
            if (r.Ml <= 0) { why = "full"; return r; }
            LastFx = Fed(fx, c);
            if (whole || r.Ml >= available) Items[(int)ItemKind.Water]--;
            r.HpLost = LoseHp(r.HpLost, c);
            return r;
        }
    }



    public enum RoomObjective { Clear, Fetch, Sneak, Trade }








    public sealed class RoomSetup
    {

        public RoomSetup Clone() { return (RoomSetup)MemberwiseClone(); }

        public TripNumbers Trip;

        public StateBag States = new StateBag();

        public int GruntAnchor = -1;

        public int GruntLimit;
        public string[] Map;

        public int CardDept;

        public string[] Rules;

        public bool MercPostSwipe;

        public bool MercReturnRoom;

        public int MercZone;

        public int[] GateCarrier;

        public ChaserMan[] ChaserPlaced, ChaserArriving;

        public int[] GateCaptain;

        public bool HasRemains;
        public Pos RemainsAt;

        public int[] NoBoxes;

        public int[] CoverLoot;
        public Loadout Loadout;
        public RoomObjective Objective = RoomObjective.Clear;

        public int Reinforcements;

        public int[][] Patrols;




        public RoomPlacement Placement;

        public bool Private;




        public bool WasDone;

        public bool RatsGone;

        public bool Core;

        public bool Boss;

        public AllyStart[] Allies;




        public RoomMemory Memory;





        public bool Dummies;




        public bool Corridor;

        public bool Ambush;

        public RoomAlarm Alarm;




        public int AlarmExtra;

        public bool SiteAlerted;



        public int TonightExtra;

        public int TonightExtraGoods;

        public string MoreFoes = "";

        public string Locals = "";

        public int TonightFewer;

        public int TonightToGun;

        public int TonightToPipe;

        public int Returners;

        public bool Dark;

        public string SendHome;

        public bool Wary;

        public bool OnGuard;

        public bool Barter;



        public bool Lookout;

        public int EnemyHpPct = 100;

        public int EnemyDamagePct = 100;

        public int EnemyHitBonus;

        public int EnemyMoveBonus;

        public bool EnemyFirst;

        public bool PerkNoPain;
        public bool PerkNightBlind;
        public bool PerkGunShy;
        public bool PerkShed;
        public bool GrudgeHere;
        public bool GrudgeAllies;

        public int EnemyArmored;

        public int EnemyArmoredFrom;

        public RunDifficulty Difficulty;

        public string SiteId;

        public int Firepower;



        public int[][] Switches;

        public GroundSpot[] Ground;

        public int[] GuardAt;

        public int[] MachinePhases;

        public int CartelGiftsLeft = -1;




        public bool CartelReport;

        public bool TonightHigh;




        public ulong GunSeed;




        public string[] BudgetGuns;

        public int[] ShutterPhases;

        public int[] LedgerSpawns;
    }


    public enum AlarmState { Armed, Cut, Rung }





    public sealed class RoomAlarm
    {
        public Pos Cell;
        public AlarmState State;
        public RoomAlarm Clone() { return (RoomAlarm)MemberwiseClone(); }
    }





    public sealed class GearLeft
    {
        public int SpareMags, Grenade;
        public bool CarryUsed;

        public int Under;

        public int[] Guns = { -1, 0, 0, -1, 0, 0 };

        public int[] Plates = new int[0];

        public GearLeft Copy() { return new GearLeft { SpareMags = SpareMags, Grenade = Grenade, CarryUsed = CarryUsed, Under = Under, Guns = (int[])Guns.Clone(), Plates = (int[])Plates.Clone() }; }


        public string ToText()
        {
            var a = new List<int> { SpareMags, Grenade, CarryUsed ? 1 : 0, Under };
            a.AddRange(Guns);
            a.AddRange(Plates);
            return string.Join(".", a);
        }


        public static GearLeft Parse(string text)
        {
            int[] a = Array.ConvertAll(text.Split('.'), int.Parse);
            if (a.Length < 10) throw new FormatException("身上剩的东西写坏了：" + text);
            var left = new GearLeft { SpareMags = a[0], Grenade = a[1], CarryUsed = a[2] == 1, Under = a[3], Plates = new int[a.Length - 10] };
            Array.Copy(a, 4, left.Guns, 0, 6);
            Array.Copy(a, 10, left.Plates, 0, left.Plates.Length);
            return left;
        }
    }


    public sealed class GroundStart
    {
        public Pos Pos;
        public string Kind, Source, Look;
        public int No, Left, Damage, Ache, Radius = -1, Spare, HpMax, Hurt;

        internal static void Visit(RecVisitor v, GroundStart s)
        {
            s.Pos = v.P("Pos", s.Pos);
            s.Kind = v.S("Kind", s.Kind);
            s.Source = v.S("Source", s.Source);
            s.Look = v.S("Look", s.Look);
            s.No = v.I("No", s.No);
            s.Left = v.I("Left", s.Left);
            s.Damage = v.I("Damage", s.Damage);
            s.Ache = v.I("Pain", s.Ache);
            s.Radius = v.I("Radius1", s.Radius + 1) - 1;
            s.Spare = v.I("Spare", s.Spare);
            if (v.Reading || s.HpMax > 0) { s.HpMax = v.I("HpMax", s.HpMax); s.Hurt = v.I("Hurt", s.Hurt); }
        }
    }


    public sealed partial class RoomMemory
    {

        public GroundStart[] Ground;
        public int GroundNo;

        internal LockedBoxState LockedBoxes;

        public HashSet<int> GoneUnits = new HashSet<int>();
        public HashSet<int> SearchedContainers = new HashSet<int>();

        public HashSet<int> EmptiedContainers = new HashSet<int>();
        public int Reinforcements;

        public bool NeutralsTurned;

        public ulong GunSeed;

        public Dictionary<int, GearLeft> Left = new Dictionary<int, GearLeft>();

        public HashSet<int> RushedUnits = new HashSet<int>();


        public bool SantaHatUsed;
        public int AlertSolid, AlertSoft;
        public bool AlertDowned;

        public int AlertGrace = -1;

        public int AlertIdle;

        public int AlertSpill;

        public HashSet<int> MissingFound = new HashSet<int>();

        public Dictionary<int, int> Grown = new Dictionary<int, int>();

        public Dictionary<int, CardState> Cards = new Dictionary<int, CardState>();

        public Dictionary<int, int> Stolen = new Dictionary<int, int>();

        public Dictionary<int, HeldItem> Grabbed = new Dictionary<int, HeldItem>();

        public HashSet<int> OpenShutters = new HashSet<int>();

        public HashSet<int> TippedShelves = new HashSet<int>();

        public HashSet<int> BrokenCover = new HashSet<int>();

        public int[] ShutterPhases;

        public HashSet<int> PriedShutters = new HashSet<int>();

        public HashSet<int> WeldedShutters = new HashSet<int>();

        public Dictionary<int, int> ShutterDamage = new Dictionary<int, int>();

        public int LedgerSpawned;

        public Dictionary<int, int> LedgerPos = new Dictionary<int, int>();

        public int LeverFlip;

        public HashSet<int> OpenCardDoors = new HashSet<int>();

        public bool GateCardFloor, GateCardUsed;
        public int GateCardX, GateCardY;

        public int GruntWant = -1, GruntAnchor;
    }













    public sealed class Door
    {
        public int Id;
        public Pos Pos;
        public bool Open;

        public bool Locked;

        public int CardDept;

        public bool Shutter;

        public int Switch = -1;

        public bool Beat;

        public int Phase;

        public bool Pried;

        public bool Welded;

        public int Damage;
        public Door Clone() { return (Door)MemberwiseClone(); }
    }

    public sealed class Hole
    {
        public Pos Pos;
        public bool Pending;

        public Hole Clone() { return (Hole)MemberwiseClone(); }
    }
}
