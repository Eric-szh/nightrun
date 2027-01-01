using System;
using System.Collections.Generic;

namespace NightRun.Rules
{





    public static class RecCodec
    {

        private static int[] PadItems(int[] a)
        {
            if (a == null || a.Length >= ItemKinds.Count) return a;
            var b = new int[ItemKinds.Count];
            Array.Copy(a, b, a.Length);
            return b;
        }


        public const int KindsAlwaysWritten = 40;


        private static int[] TrimItems(int[] a)
        {
            if (a == null) return null;
            int n = a.Length;
            while (n > KindsAlwaysWritten && a[n - 1] == 0) n--;
            if (n == a.Length) return a;
            var b = new int[n];
            Array.Copy(a, b, n);
            return b;
        }


        private static int[] ByKind(RecVisitor v, string key, int[] a)
        {
            if (v.Reading) return PadItems(v.IA(key, a));
            v.IA(key, TrimItems(a));
            return a;
        }




        public static void Hand(RecVisitor v, HandFx h)
        {
            h.Hit = v.I("Hit", h.Hit);
            h.MeleePct = v.I("MeleePct", h.MeleePct);
            h.Cut = v.I("Cut", h.Cut);
            h.BladeDmg = v.I("BladeDmg", h.BladeDmg);
            h.BladeBleed = v.I("BladeBleed", h.BladeBleed);
            h.PainPct = v.I("PainPct", h.PainPct);
            h.ThornDmg = v.I("ThornDmg", h.ThornDmg);
            h.ThornBleed = v.I("ThornBleed", h.ThornBleed);
            h.GunHit = v.I("GunHit", h.GunHit);
            h.FocusStep = v.I("FocusStep", h.FocusStep);
            h.FocusCrit = v.I("FocusCrit", h.FocusCrit);
            h.WatchFree = v.B("WatchFree", h.WatchFree);
            h.WatchEase = v.I("WatchEase", h.WatchEase);
            h.ShotDmg = v.I("ShotDmg", h.ShotDmg);
            h.ShotBleed = v.I("ShotBleed", h.ShotBleed);
            h.Known = v.B("Known", h.Known);
        }

        private static readonly RulesConfig LegacyCfg = new RulesConfig();

        public static void HandUsed(RecVisitor v, HandUse h)
        {
            h.BladeIn = v.I("BladeIn", h.BladeIn);
            h.Last = v.ILst("Last", h.Last) ?? new System.Collections.Generic.List<int>();
            h.Layers = v.I("Layers", h.Layers);
            h.FreeWatch = v.B("FreeWatch", h.FreeWatch);
        }


        private static void LegacyMelee(WeaponSpec w)
        {
            if (w.Class == WeaponClass.Blade) { w.Fx |= MeleeFx.Bleed; w.BleedPct = LegacyCfg.BladeBleedChance; }
            if (w.Class == WeaponClass.Blunt) { w.Fx |= MeleeFx.PainDouble; w.PainPct = 100 * LegacyCfg.BluntPainMultiplier; }
        }

        public static void Weapon(RecVisitor v, WeaponSpec w)
        {
            w.Id = v.S("Id", w.Id);
            w.No = v.I("No", w.No);
            w.GunPierce = v.O("GunPierce", w.GunPierce, PierceRule.Visit);
            w.Class = (WeaponClass)v.I("Class", (int)w.Class);
            w.Damage = v.I("Damage", w.Damage);
            w.TwoHanded = v.B("TwoHanded", w.TwoHanded);
            w.Long = v.B("Long", w.Long);
            w.Size = v.I("Size", w.Size);
            w.Attachments = v.I("Attachments", w.Attachments);
            w.Suppressed = v.I("Suppressed", w.Suppressed);
            w.NightOwl = v.B("NightOwl", w.NightOwl);
            w.TacticalLight = v.B("TacticalLight", w.TacticalLight);
            w.RedDot = v.B("RedDot", w.RedDot);
            w.Parts = (GunPart)v.I("Parts", (int)w.Parts);
            w.FreeReloadReady = v.B("FreeReloadReady", w.FreeReloadReady);
            w.LaserPointer = v.B("LaserPointer", w.LaserPointer);
            w.GripGel = v.B("GripGel", w.GripGel);
            w.LaserOnGun = v.B("LaserOnGun", w.LaserOnGun);
            w.Style = v.I("Style", w.Style);
            w.Counter = v.B("Counter", w.Counter);

            int fx = v.I("Fx", v.Reading ? -1 : (int)w.Fx);
            if (fx >= 0) w.Fx = (MeleeFx)fx;
            w.MeleeHitMod = v.I("MeleeHitMod", w.MeleeHitMod);
            w.Dodge = v.I("Dodge", w.Dodge);
            w.Pierce = v.I("Pierce", w.Pierce);
            w.Tear = v.I("Tear", w.Tear);
            w.LightPct = v.I("LightPct", w.LightPct);
            w.LightStamina = v.I("LightStamina", w.LightStamina);
            w.BleedPct = v.I("BleedPct", w.BleedPct);
            w.PainPct = v.I("PainPct", v.Reading ? -1 : w.PainPct);
            if (w.PainPct < 0) { int pm = v.I("PainMul", 0); w.PainPct = pm > 0 ? pm * 100 : 100; }
            w.Mods = (MeleeMod)v.I("Mods", (int)w.Mods);
            w.SharpWearPct = v.I("SharpWearPct", w.SharpWearPct);
            w.FreeFirstLight = v.B("FreeFirstLight", w.FreeFirstLight);
            w.SpotPlus = v.I("SpotPlus", w.SpotPlus);
            w.DrawCost = v.I("DrawCost", w.DrawCost);
            w.DrawFirstHit = v.I("DrawFirstHit", w.DrawFirstHit);
            w.SneakPlusPct = v.I("SneakPlusPct", w.SneakPlusPct);
            w.Reach = v.I("Reach", w.Reach);
            w.ModSlots = v.I("ModSlots", w.ModSlots);
            w.Condition = (MeleeCondition)v.I("Condition", (int)w.Condition);
            w.ConditionPct = v.I("ConditionPct", w.ConditionPct);
            if (fx < 0 && w.IsMelee) LegacyMelee(w);
            w.Caliber = v.I("Caliber", w.Caliber);
            w.CaliberUnadapted = v.B("CaliberUnadapted", w.CaliberUnadapted);
            w.Cell = v.B("Cell", w.Cell);
            w.Zap = (ZapKind)v.I("Zap", (int)w.Zap);
            w.CellUse = v.I("CellUse", w.CellUse);
            w.Kind = (GunKind)v.I("Kind", (int)w.Kind);
            w.Heavy = v.B("Heavy", w.Heavy);
            w.HitPct = v.I("HitPct", w.HitPct);
            w.OverflowHitExtra = v.I("OverflowHitExtra", w.OverflowHitExtra);
            w.ShotsPerAction = v.I("ShotsPerAction", w.ShotsPerAction);
            w.Magazine = v.I("Magazine", w.Magazine);
            w.MagazineSource = (MagSource)v.I("MagazineSource", (int)w.MagazineSource);
            w.RecoilWater = v.I("RecoilWater", w.RecoilWater);
            w.RecoilReleasePermille = v.I("RecoilReleasePermille", w.RecoilReleasePermille);

            string mode = v.S("ModeId", v.Reading || FireModes.IsOwn(w.Mode) ? null : w.ModeId);
            w.Mode = (FireMode)v.I("Mode", mode == null ? (int)w.Mode : 0);
            if (mode != null) w.ModeId = mode;
            w.Special = (GunSpecial)v.I("Special", (int)w.Special);
            w.UnderGL = v.B("UnderGL", w.UnderGL);
            w.UnderLoaded = v.I("UnderLoaded", w.UnderLoaded);
            w.UnderKind = (AmmoKind)v.I("UnderKind", (int)w.UnderKind);
            w.JamPermille = v.I("JamPermille", w.JamPermille);
            w.Runaway = v.B("Runaway", w.Runaway);
            w.RevolverFeed = v.B("RevolverFeed", w.RevolverFeed);
            w.RecoilControl = v.I("RecoilControl", w.RecoilControl);
            w.Reliability = v.I("Reliability", w.Reliability);
            w.Noise = v.I("Noise", w.Noise);
            w.RangeMin = v.I("RangeMin", w.RangeMin);
            w.RangeMax = v.I("RangeMax", w.RangeMax);
            w.FalloffPerCell = v.I("FalloffPerCell", w.FalloffPerCell);
            w.PointBlankPenalty = v.I("PointBlankPenalty", w.PointBlankPenalty);
            w.FreeReload = v.B("FreeReload", w.FreeReload);
            w.ReloadCost = v.I("ReloadCost", w.ReloadCost);
            w.ReloadFreeFrom = v.I("ReloadFreeFrom", w.ReloadFreeFrom);
            w.ReloadSlowBelow = v.I("ReloadSlowBelow", w.ReloadSlowBelow);
            w.FreeAims = v.I("FreeAims", w.FreeAims);
            w.FreeAimNextFrom = v.I("FreeAimNextFrom", w.FreeAimNextFrom);
            w.FreeReloads = v.I("FreeReloads", w.FreeReloads);
            w.CheapSkills = v.B("CheapSkills", w.CheapSkills);
            w.BoltCost = v.I("BoltCost", w.BoltCost);
            w.BoltOpen = v.B("BoltOpen", w.BoltOpen);
            w.Pellets = v.I("Pellets", w.Pellets);
            w.Barrels = v.I("Barrels", w.Barrels);
            w.PelletByCaliber = v.B("PelletByCaliber", w.PelletByCaliber);
            w.StatsCal = v.I("StatsCal", w.StatsCal);
            w.ShotCap = v.I("ShotCap", w.ShotCap);
            w.DodgeLess = v.I("DodgeLess", w.DodgeLess);
            w.DodgeKeepPermille = v.I("DodgeKeepPermille", w.DodgeKeepPermille);
            w.ConeAccuracy = v.I("ConeAccuracy", w.ConeAccuracy);
            w.Care = v.I("Care", w.Care);
            w.Repairability = v.I("Repairability", w.Repairability);
            w.Honed = v.B("Honed", w.Honed);

            w.ShotApSet = v.I("ShotApSet", w.ShotApSet);
            w.SingleApSet = v.I("SingleApSet", w.SingleApSet);
            w.BaseShotsSet = v.I("BaseShotsSet", w.BaseShotsSet);
            w.SuppressSet = v.I("SuppressSet", w.SuppressSet);
            w.OverflowUnaimedSet = v.I("OverflowUnaimedSet", w.OverflowUnaimedSet);
            w.OverflowPctSet = v.I("OverflowPctSet", w.OverflowPctSet);
            w.CarePctSet = v.I("CarePctSet", w.CarePctSet);
            w.DamagePctSet = v.I("DamagePctSet", w.DamagePctSet);
            w.ShellPctSet = v.I("ShellPctSet", w.ShellPctSet);
            w.CellPerShot = v.I("CellPerShot", w.CellPerShot);
            w.ModeIds = v.SA("ModeIds", w.ModeIds);
        }

        public static CellCharge Cell(RecVisitor v, CellCharge c)
        {
            c.Shots = v.I("Shots", c.Shots);
            c.Cap = v.I("Cap", c.Cap);
            c.Type = v.I("Type", c.Type);
            c.Energy = v.I("Energy", c.Energy);
            c.MaxEnergy = v.I("MaxEnergy", c.MaxEnergy);
            c.PerShot = v.I("PerShot", c.PerShot);
            return c;
        }


        private static void HeldFields(RecVisitor v, HeldItem h)
        {
            h.IsLight = v.B("IsLight", h.IsLight);
            h.IsShield = v.B("IsShield", h.IsShield);
            h.Loaded = v.I("Loaded", h.Loaded);
            h.Jammed = v.B("Jammed", h.Jammed);
            h.FullMag = v.B("FullMag", h.FullMag);
            h.Rounds = (AmmoKind)v.I("Rounds", (int)h.Rounds);
            h.Cap = v.I("Cap", h.Cap);
            h.CellType = v.I("CellType", h.CellType);
            h.CellAt = v.V("CellAt", h.CellAt, Cell);
            h.CellAtLoaded = v.I("CellAtLoaded", h.CellAtLoaded);
            h.RecoilMilli = v.I("RecoilMilli", h.RecoilMilli);
            h.RecoilRound = v.I("RecoilRound", h.RecoilRound);
            h.KickCells = v.I("KickCells", h.KickCells);
            h.KickClock = v.I("KickClock", h.KickClock);
            h.BarrelRound = v.I("BarrelRound", h.BarrelRound);
        }

        public static void Held(RecVisitor v, HeldItem h)
        {
            h.Weapon = v.O("Weapon", h.Weapon, Weapon);
            HeldFields(v, h);
        }





        public static HeldItem[] Hands(RecVisitor v, string k, HeldItem[] cur)
        {
            if (!v.Reading)
            {
                if (cur == null) { v.BeginArr(k, 0, true); return null; }
                v.BeginArr(k, cur.Length, false);
                for (int i = 0; i < cur.Length; i++)
                {
                    HeldItem h = cur[i];
                    if (h == null) { v.NullElem(true); continue; }
                    v.BeginObj(null, false);
                    int alias = -1, wAlias = -1;
                    for (int j = 0; j < i; j++)
                    {
                        if (cur[j] == null) continue;
                        if (ReferenceEquals(cur[j], h)) { alias = j; break; }
                        if (h.Weapon != null && ReferenceEquals(cur[j].Weapon, h.Weapon) && wAlias < 0) wAlias = j;
                    }
                    if (alias >= 0) v.L("alias", alias + 1);
                    else
                    {
                        if (wAlias >= 0) v.L("wAlias", wAlias + 1); else v.O("Weapon", h.Weapon, Weapon);
                        HeldFields(v, h);
                    }
                    v.EndObj();
                }
                v.EndArr();
                return cur;
            }
            int n = v.BeginArr(k, 0, false);
            if (n < 0) return null;
            var a = new HeldItem[n];
            for (int i = 0; i < n; i++)
            {
                if (v.NullElem(false)) continue;
                v.BeginObj(null, false);
                int alias = v.I("alias", 0) - 1, wAlias = v.I("wAlias", 0) - 1;
                if (alias >= 0 && alias < i) a[i] = a[alias];
                else
                {
                    var h = new HeldItem();
                    h.Weapon = wAlias >= 0 && wAlias < i && a[wAlias] != null ? a[wAlias].Weapon : v.O<WeaponSpec>("Weapon", null, Weapon);
                    HeldFields(v, h);
                    a[i] = h;
                }
                v.EndObj();
            }
            v.EndArr();
            return a;
        }

        public static void Dressing(RecVisitor v, Dressing d)
        {
            d.Wrapped = v.B("Wrapped", d.Wrapped);
            d.Temp = v.I("Temp", d.Temp);
            d.FromRoute = v.B("FromRoute", d.FromRoute);
            d.RegenLeft = v.I("RegenLeft", d.RegenLeft);
        }

        public static void Incision(RecVisitor v, Incision d)
        {
            d.Pain = v.I("Pain", d.Pain);
            d.Fresh = v.I("Fresh", d.Fresh);
        }

        public static void Needs(RecVisitor v, Needs n)
        {
            n.Fed = v.I("Fed", n.Fed);
            n.Water = v.I("Water", n.Water);
            n.Sick = v.B("Sick", n.Sick);
            n.Poisoned = v.B("Poisoned", n.Poisoned);
            n.AppetiteRooms = v.I("AppetiteRooms", n.AppetiteRooms);
            n.Chewing = v.B("Chewing", n.Chewing);
            n.SparingRooms = v.I("SparingRooms", n.SparingRooms);
            n.LuckRooms = v.I("LuckRooms", n.LuckRooms);
            n.NextHeal = v.I("NextHeal", n.NextHeal);
        }

        public static void Intake(RecVisitor v, Intake t)
        {
            t.RoomBooze = v.I("RoomBooze", t.RoomBooze);
            t.NextBooze = v.I("NextBooze", t.NextBooze);
            t.RoomSmoke = v.I("RoomSmoke", t.RoomSmoke);
            t.NextSmoke = v.I("NextSmoke", t.NextSmoke);
            t.LockRounds = v.I("LockRounds", t.LockRounds);
            t.LockRoom = v.B("LockRoom", t.LockRoom);
            t.NextLockRoom = v.B("NextLockRoom", t.NextLockRoom);
            t.Daze = v.I("Daze", t.Daze);
            t.NextDaze = v.I("NextDaze", t.NextDaze);
            t.Poisoned = v.B("Poisoned", t.Poisoned);

            t.MildPoison = v.I("MildPoison", t.MildPoison);
            t.BlueBlood = v.B("BlueBlood", t.BlueBlood);
            t.ImmuneRooms = v.I("ImmuneRooms", t.ImmuneRooms);
            t.SerumRooms = v.I("SerumRooms", t.SerumRooms);
            t.SteroidRooms = v.I("SteroidRooms", t.SteroidRooms);
            t.DreamLayers = v.I("DreamLayers", t.DreamLayers);
            t.DreamUntil = v.I("DreamUntil", t.DreamUntil);
            t.FantaLayers = v.I("FantaLayers", t.FantaLayers);
            t.FantaUntil = v.I("FantaUntil", t.FantaUntil);
            t.CaffeineLayers = v.I("CaffeineLayers", t.CaffeineLayers);
            t.CaffeineUntil = v.I("CaffeineUntil", t.CaffeineUntil);
            t.OxymoLayers = v.I("OxymoLayers", t.OxymoLayers);
            t.NextDreamLayers = v.I("NextDreamLayers", t.NextDreamLayers);
            t.NextDreamUntil = v.I("NextDreamUntil", t.NextDreamUntil);
            t.NextFantaLayers = v.I("NextFantaLayers", t.NextFantaLayers);
            t.NextFantaUntil = v.I("NextFantaUntil", t.NextFantaUntil);
            t.NextOxymoLayers = v.I("NextOxymoLayers", t.NextOxymoLayers);
            t.FantaHoldUntil = v.I("FantaHoldUntil", t.FantaHoldUntil);
            t.NextFantaHold = v.I("NextFantaHold", t.NextFantaHold);
        }

        public static void Dose(RecVisitor v, Dose d)
        {
            d.Item = (ItemKind)v.I("Item", (int)d.Item);
            d.Ml = v.I("Ml", d.Ml);
            d.Emptied = v.B("Emptied", d.Emptied);
            d.Alcohol = v.I("Alcohol", d.Alcohol);
            d.Nicotine = v.I("Nicotine", d.Nicotine);
            d.Booze = v.I("Booze", d.Booze);
            d.Smoke = v.I("Smoke", d.Smoke);
            d.DreamDust = v.I("DreamDust", d.DreamDust);
            d.Fanta = v.I("Fanta", d.Fanta);
            d.Oxymo = v.I("Oxymo", d.Oxymo);
            d.Nomore = v.I("Nomore", d.Nomore);
            d.Bonus = v.I("Bonus", d.Bonus);
            d.Void = v.B("Void", d.Void);
            d.Caffeine = v.I("Caffeine", d.Caffeine);
            d.CaffeineClean = v.B("CaffeineClean", d.CaffeineClean);
            d.Kcal = v.I("Kcal", d.Kcal);
            d.Lethal = v.I("Lethal", d.Lethal);
            d.Euphoria = v.I("Euphoria", d.Euphoria);
            d.WaterMl = v.I("WaterMl", d.WaterMl);
            d.Grade = (WaterGrade)v.I("Grade", (int)d.Grade);
            d.Harm = HarmOf(v, d.Harm);
            d.Fx = FxOf(v, d.Fx);
            d.SynapseUl = v.I("SynapseUl", d.SynapseUl);
            d.Charcoal = v.B("Charcoal", d.Charcoal);
            d.ImmuneSerum = v.B("ImmuneSerum", d.ImmuneSerum);
            d.Steroid = v.B("Steroid", d.Steroid);
        }


        private static FoodFx FxOf(RecVisitor v, FoodFx x)
        {
            x.Sweet = v.B("FxSweet", x.Sweet);
            x.Juice = v.I("FxJuice", x.Juice);
            x.Heal = v.I("FxHeal", x.Heal);
            x.Warm = v.B("FxWarm", x.Warm);
            x.Salty = v.B("FxSalty", x.Salty);
            x.Greasy = v.B("FxGreasy", x.Greasy);
            x.Luxury = v.B("FxLuxury", x.Luxury);
            x.Delicious = v.B("FxDelicious", x.Delicious);
            x.Unappetizing = v.B("FxUnappetizing", x.Unappetizing);
            x.Chilled = v.B("FxChilled", x.Chilled);
            x.Frozen = v.B("FxFrozen", x.Frozen);
            return x;
        }


        private static Harm HarmOf(RecVisitor v, Harm h)
        {
            h.Set = v.B("HarmSet", h.Set);
            h.Laxative = v.B("HarmLax", h.Laxative);
            h.MicrobeUl = v.I("HarmMicrobe", h.MicrobeUl);
            h.ToxicUl = v.I("HarmToxic", h.ToxicUl);
            h.AlcoholUl = v.I("HarmAlcohol", h.AlcoholUl);
            h.TotalUl = v.I("HarmTotal", h.TotalUl);
            return h;
        }



        public static Intent Intent(RecVisitor v, Intent t)
        {
            t.Kind = (IntentKind)v.I("Kind", (int)t.Kind);
            t.Dest = v.P("Dest", t.Dest);
            t.Dir = (Dir)v.I("Dir", (int)t.Dir);
            t.TargetId = v.I("TargetId", t.TargetId);
            t.PlanAt = v.P("PlanAt", t.PlanAt);
            t.HasPlanAt = v.B("HasPlanAt", t.HasPlanAt);
            t.Card = (CardKind)v.I("Card", (int)t.Card);
            t.From = v.P("From", t.From);
            t.MinHit = v.B("MinHit", t.MinHit);
            return t;
        }


        public static IEnemyBrain Brain(RecVisitor v, string k, IEnemyBrain cur)
        {
            if (!v.Reading)
            {
                string s = cur == null ? null : cur == MeleeBrain.Instance ? "melee" : cur == GunBrain.Instance ? "gun" : cur == ResidentBrain.Instance ? "resident"
                    : cur == DummyBrain.Instance ? "dummy" : cur == CarrierBrain.Instance ? "carrier" : cur == CaptainBrain.Instance ? "captain" : "?" + cur.GetType().Name;
                v.S(k, s);
                return cur;
            }
            switch (v.S(k, null))
            {
                case null: return null;
                case "melee": return MeleeBrain.Instance;
                case "gun": return GunBrain.Instance;
                case "resident": return ResidentBrain.Instance;
                case "dummy": return DummyBrain.Instance;
                case "carrier": return CarrierBrain.Instance;
                case "captain": return CaptainBrain.Instance;
                default: return cur;
            }
        }

        public static void Wounds(RecVisitor v, Wounds w)
        {
            w.Head = v.I("Head", w.Head);
            w.Arm = v.I("Arm", w.Arm);
            w.Leg = v.I("Leg", w.Leg);
        }


        internal enum Cut { Whole, First, Middle, Last }





        internal static void Old<T>(RecVisitor v, StateBag bag, Action<T, RecVisitor> body, Cut cut = Cut.Whole) where T : BattleState
        {
            T s = bag.Get<T>();
            if (!v.Reading) { if (s != null) body(s, v); return; }
            if (s == null || cut == Cut.Whole || cut == Cut.First) { s = StateDefs.New<T>(); bag.Put(s); }
            body(s, v);
            if ((cut == Cut.Whole || cut == Cut.Last) && s.Blank) bag.Drop<T>();
        }

        public static void Unit(RecVisitor v, Unit u)
        {
            u.Id = v.I("Id", u.Id);
            u.Kind = v.S("Kind", u.Kind);
            u.IsAlly = v.B("IsPlayer", u.IsAlly);
            u.Pos = v.P("Pos", u.Pos);
            u.Facing = (Dir)v.I("Facing", (int)u.Facing);
            u.Hp = v.I("Hp", u.Hp);
            u.MaxHp = v.I("MaxHp", u.MaxHp);
            u.Armor = v.I("Armor", u.Armor);
            ArmorPiece[] kit = ArmorPieces(v, "Kit", v.Reading ? null : (u.Kit != null ? u.Kit.Pieces : null));
            if (v.Reading) u.Kit = ArmorKit.Of(kit);
            u.LaserPen = v.B("LaserPen", u.LaserPen);
            u.Fabrics = v.I("Fabrics", u.Fabrics);
            if (v.Reading || u.FabricPcts != null) u.FabricPcts = v.IA("FabricPcts", u.FabricPcts);
            if (v.Reading || KeyCards.Any(u.Keys)) { int[] ks = v.IA("Keys", u.Keys); if (ks != null) u.Keys = KeyCards.Copy(ks); }
            u.Grenades25 = v.I("Grenades25", u.Grenades25);
            u.UnderLoaded = v.I("UnderLoaded", u.UnderLoaded);
            { int[] by = v.IA("Grenades25By", u.Grenades25By); if (by != null) u.Grenades25By = by; }
            u.Pain = v.I("Pain", u.Pain);
            u.FeelsPain = v.B("FeelsPain", u.FeelsPain);
            Old<BleedState>(v, u.States, (s, x) => s.Visit(x));
            u.Dressing = v.O("Dressing", u.Dressing, Dressing);
            u.Incision = v.O("Incision", u.Incision, Incision);
            u.DashesAfterBite = v.B("DashesAfterBite", u.DashesAfterBite);
            u.JustBit = v.B("JustBit", u.JustBit);
            u.Grown = v.I("Grown", u.Grown);
            u.Eaten = v.B("Eaten", u.Eaten);
            u.StunTurns = v.I("StunTurns", u.StunTurns);
            u.StunnedRound = v.I("StunnedRound", u.StunnedRound);
            u.StunFreeRound = v.I("StunFreeRound", u.StunFreeRound);
            u.DodgesTaken = v.I("DodgesTaken", u.DodgesTaken);
            u.ShockStunned = v.B("ShockStunned", u.ShockStunned);
            u.ZapDazed = v.B("ZapDazed", u.ZapDazed);
            u.Down = v.B("Down", u.Down);

            u.AP = v.I("AP", u.AP);
            u.Aimed = v.B("Aimed", u.Aimed);
            u.AimedHand = v.I("AimedHand", u.AimedHand);
            u.ArmorWeight = (ArmorWeight)v.I("ArmorWeight", (int)u.ArmorWeight);
            u.Hands = Hands(v, "Hands", u.Hands);
            u.Items = ByKind(v, "Items", u.Items);
            u.UsesLeft = ByKind(v, "UsesLeft", u.UsesLeft);
            u.Ammo = v.IMap("Ammo", u.Ammo);
            u.Cells = v.LV("Cells", u.Cells, Cell);
            Old<SaltsState>(v, u.States, (s, x) => s.Visit(x));
            u.LightInjury = v.B("LightInjury", u.LightInjury);
            u.HeavyInjury = v.B("HeavyInjury", u.HeavyInjury);
            u.Luck = v.I("Luck", u.Luck);
            u.LuckSaves = v.I("LuckSaves", u.LuckSaves);
            u.CaffeineRound = v.I("CaffeineRound", u.CaffeineRound);
            u.CaffeineGiven = v.I("CaffeineGiven", u.CaffeineGiven);
            u.CaffeinePoints = v.I("CaffeinePoints", u.CaffeinePoints);
            u.CaffeineSwings = v.I("CaffeineSwings", u.CaffeineSwings);
            u.Needs = v.O("Needs", u.Needs, Needs);
            u.Intake = v.O("Intake", u.Intake, Intake);
            u.Watching = v.B("Watching", u.Watching);
            u.WatchHand = v.I("WatchHand", u.WatchHand);
            u.WatchTarget = v.I("WatchTarget", u.WatchTarget);
            u.Retaliating = v.B("Retaliating", u.Retaliating);
            u.CounterHand = v.I("CounterHand", u.CounterHand);
            u.AttackRound = v.I("AttackRound", u.AttackRound);
            u.Toolbox = v.B("Toolbox", u.Toolbox);
            u.ToolboxRound = v.I("ToolboxRound", u.ToolboxRound);
            u.QuickDrawRound = v.I("QuickDrawRound", u.QuickDrawRound);
            u.Traps = v.I("Traps", u.Traps);
            u.UtilityLight = v.B("UtilityLight", u.UtilityLight);
            u.UtilityBlade = v.O("UtilityBlade", u.UtilityBlade, Weapon);
            u.UtilityCrowbar = v.B("UtilityCrowbar", u.UtilityCrowbar);
            u.Stamina = v.I("Stamina", u.Stamina);
            u.Passives = new SlotSet((Passive)v.I("Passives", (int)u.Passives.Own), v.SA("SlotItems", u.Passives.Theirs));
            u.UtilityHand = v.O("UtilityHand", u.UtilityHand, Hand);
            if (v.Reading || u.HandUse != null) u.HandUse = v.O("HandUse", u.HandUse, HandUsed);
            u.Guarding = v.B("Guarding", u.Guarding);
            u.GuardHand = v.I("GuardHand", u.GuardHand);
            u.AimStacks = v.I("AimStacks", u.AimStacks);
            u.AimOnId = v.I("AimOnId", u.AimOnId);
            u.FreeSteps = v.I("FreeSteps", u.FreeSteps);
            u.KickClock = v.I("KickClock", u.KickClock);
            u.KickDebt = v.B("KickDebt", u.KickDebt);
            u.ShotRound = v.I("ShotRound", u.ShotRound);
            u.PourRound = v.I("PourRound", u.PourRound);
            u.CalibratedId = v.I("CalibratedId", u.CalibratedId);
            u.CalibratedGun = v.S("CalibratedGun", u.CalibratedGun);
            u.Silenced = v.B("Silenced", u.Silenced);
            u.AimPart = (BodyPart)v.I("AimPart", (int)u.AimPart);
            u.Wounds = v.O("Wounds", u.Wounds, Wounds);
            u.FreeAimsUsed = v.I("FreeAimsUsed", u.FreeAimsUsed);
            u.FreeReloadsUsed = v.I("FreeReloadsUsed", u.FreeReloadsUsed);
            u.ChargeUsed = v.B("ChargeUsed", u.ChargeUsed);
            Old<SuppressedState>(v, u.States, (s, x) => s.VisitLayers(x), Cut.First);
            u.WalkedRound = v.I("WalkedRound", u.WalkedRound);
            u.StepsRound = v.I("StepsRound", u.StepsRound);
            u.StepsRoundNo = v.I("StepsRoundNo", u.StepsRoundNo);
            u.RelocatePain = v.I("RelocatePain", u.RelocatePain);
            Old<SuppressedState>(v, u.States, (s, x) => s.VisitExtra(x), Cut.Middle);
            u.SprintMoves = v.I("SprintMoves", u.SprintMoves);
            u.PriedRound = v.I("PriedRound", u.PriedRound);
            Old<DazzledState>(v, u.States, (s, x) => s.Visit(x));

            u.Brain = Brain(v, "Brain", u.Brain);
            u.Intent = v.V("Intent", u.Intent, Intent);
            u.MoveCells = v.I("MoveCells", u.MoveCells);
            u.AttackDamage = v.I("AttackDamage", u.AttackDamage);
            u.AttackHit = v.I("AttackHit", u.AttackHit);
            u.AttackBleedChance = v.I("AttackBleedChance", u.AttackBleedChance);
            u.AttackClass = (WeaponClass)v.I("AttackClass", (int)u.AttackClass);
            u.MeleeStyle = v.I("MeleeStyle", u.MeleeStyle);
            u.MeleeId = v.S("MeleeId", u.MeleeId);
            u.ChargeCells = v.I("ChargeCells", u.ChargeCells);
            u.ChargeMinDist = v.I("ChargeMinDist", u.ChargeMinDist);
            u.Sweeps = v.B("Sweeps", u.Sweeps);
            v.B("Pest", u.Pest);
            u.SawYou = v.B("SawYou", u.SawYou);
            u.Identity = (Identity)v.I("Identity", (int)u.Identity);
            u.FactionId = v.S("FactionId", u.FactionId);
            u.Attitude = (Attitude)v.I("Attitude", (int)u.Attitude);
            u.Mood = (Mood)v.I("Mood", (int)u.Mood);
            u.ChallengeLeft = v.I("ChallengeLeft", u.ChallengeLeft);
            u.ChallengeDepth = v.I("ChallengeDepth", u.ChallengeDepth);
            u.VisionCells = v.I("VisionCells", u.VisionCells);
            u.HasNextFacing = v.B("HasNextFacing", u.HasNextFacing);
            u.NextFacing = (Dir)v.I("NextFacing", (int)u.NextFacing);
            u.Patrol = v.PA("Patrol", u.Patrol);
            u.PatrolIndex = v.I("PatrolIndex", u.PatrolIndex);
            u.PatrolOneWay = v.B("PatrolOneWay", u.PatrolOneWay);
            u.Trait = (Trait)v.I("Trait", (int)u.Trait);
            u.ErraticKind = (ErraticKind)v.I("ErraticKind", (int)u.ErraticKind);
            u.ErraticCells = v.PA("ErraticCells", u.ErraticCells);
            u.ErraticFacing0 = (Dir)v.I("ErraticFacing0", (int)u.ErraticFacing0);
            u.TraitPath = v.PL("TraitPath", u.TraitPath);
            u.TraitFacing = (Dir)v.I("TraitFacing", (int)u.TraitFacing);
            u.TraitTurns = v.B("TraitTurns", u.TraitTurns);
            u.TraitRound = v.I("TraitRound", u.TraitRound);

            u.Post = v.P("Post", u.Post);
            u.WatchId = v.I("WatchId", u.WatchId);
            u.WatchPost = v.P("WatchPost", u.WatchPost);
            u.WatchAway = (Dir)v.I("WatchAway", (int)u.WatchAway);
            u.WatchPhase = v.I("WatchPhase", u.WatchPhase);
            u.CheckLoop = v.PA("CheckLoop", u.CheckLoop);
            u.CheckIdx = v.I("CheckIdx", u.CheckIdx);
            u.CheckIds = v.IA("CheckIds", u.CheckIds);
            u.CheckPosts = v.PA("CheckPosts", u.CheckPosts);
            u.LureRound = v.I("LureRound", u.LureRound);
            u.LureAt = v.P("LureAt", u.LureAt);
            u.Body = (BodyState)v.I("Body", (int)u.Body);
            u.BleedOutLeft = v.I("BleedOutLeft", u.BleedOutLeft);
            u.HurtByPlayer = v.B("HurtByPlayer", u.HurtByPlayer);
            u.Grudge = v.B("Grudge", u.Grudge);
            u.CalmHit = v.I("CalmHit", u.CalmHit);
            u.CalmAct = v.I("CalmAct", u.CalmAct);
            u.LastHitByPlayer = v.B("LastHitByPlayer", u.LastHitByPlayer);
            u.DownedByOther = v.B("DownedByOther", u.DownedByOther);
            u.Rescued = v.B("Rescued", u.Rescued);
            u.RescuedGood = v.B("RescuedGood", u.RescuedGood);
            u.Surrendered = v.B("Surrendered", u.Surrendered);
            u.Gun = v.O("Gun", u.Gun, Held);
            u.SpareMags = v.I("SpareMags", u.SpareMags);
            u.LeavesGun = v.B("LeavesGun", u.LeavesGun);
            u.Gun2 = v.O("Gun2", u.Gun2, Held);
            u.LeavesGun2 = v.B("LeavesGun2", u.LeavesGun2);
            u.GunMods = v.SA("GunMods", u.GunMods);
            u.Shields = v.B("Shields", u.Shields);
            u.Tier = v.I("Tier", u.Tier);
            u.LootPct = v.I("LootPct", u.LootPct);
            int affix = v.I("Affix", EliteAffixes.NumberOf(u.Affix));
            string theirs = v.S("AffixName", affix == 0 ? u.Affix : null);
            u.Affix = affix != 0 ? EliteAffixes.Own((EliteAffix)affix) : theirs;
            Old<EliteHandsState>(v, u.States, (s, x) => s.Visit(x));
            u.StumbleRound = v.I("StumbleRound", u.StumbleRound);
            u.LedgerBoss = v.B("LedgerBoss", u.LedgerBoss);
            u.PillboxRound = v.I("PillboxRound", u.PillboxRound);
            u.PillboxUses = v.I("PillboxUses", u.PillboxUses);
            u.FirstAidRound = v.I("FirstAidRound", u.FirstAidRound);
            u.FirstAidUses = v.I("FirstAidUses", u.FirstAidUses);
            u.Waylays = v.B("Waylays", u.Waylays);
            u.WaylayRound = v.I("WaylayRound", u.WaylayRound);
            u.WaylayCut = v.I("WaylayCut", u.WaylayCut);
            u.CarriedCrate = v.S("CarriedCrate", u.CarriedCrate);
            u.Hurt = v.B("Hurt", u.Hurt);
            u.Warned = v.B("Warned", u.Warned);
            u.ShoutOwed = v.B("ShoutOwed", u.ShoutOwed);
            u.Grenade = v.I("Grenade", u.Grenade);
            u.CarriesGoods = v.B("CarriesGoods", u.CarriesGoods);
            u.LateReturner = v.B("LateReturner", u.LateReturner);
            u.Barters = v.B("Barters", u.Barters);
            u.Rushed = v.B("Rushed", u.Rushed);

            u.Cards = v.O("Cards", u.Cards, HisCards);
            u.Stolen = v.I("Stolen", u.Stolen);
            u.Escaped = v.B("Escaped", u.Escaped);
            u.Panicked = v.B("Panicked", u.Panicked);
            u.DropAt = v.P("DropAt", u.DropAt);
            u.HobbledRound = v.I("HobbledRound", u.HobbledRound);
            Old<SuppressedState>(v, u.States, (s, x) => s.VisitApRound(x), Cut.Last);

            u.TrippedRound = v.I("TrippedRound", u.TrippedRound);
            Old<AshedState>(v, u.States, (s, x) => s.Visit(x));
            u.Grabbed = v.O("Grabbed", u.Grabbed, Held);
            u.HeldBy1 = v.I("HeldBy1", u.HeldBy1);
            u.HeldCost = v.I("HeldCost", u.HeldCost);
            u.ChaseSquad = v.I("ChaseSquad1", u.ChaseSquad + 1) - 1;
            u.ChaseSlot = v.I("ChaseSlot", u.ChaseSlot);
            v.States("states", u.States);
        }


        private static void HisCards(RecVisitor v, CardState s) { Cards(v, s, v.Powder ?? (v.Powder = new PowderedState.Keys())); }


        public static void Cards(RecVisitor v, CardState s) { Cards(v, s, new PowderedState.Keys()); }


        internal static void Cards(RecVisitor v, CardState s, PowderedState.Keys powder)
        {
            s.Deck = (DeckKind)v.I("Deck", (int)s.Deck);
            s.Butt = v.B("Butt", s.Butt);
            s.Pile = v.ILst("Pile", s.Pile) ?? new List<int>();
            s.Flees = v.I("Flees", s.Flees);
            s.FleeHalf = v.B("FleeHalf", s.FleeHalf);
            s.FleeAlone = v.B("FleeAlone", s.FleeAlone);
            s.Drawn = v.I("Drawn", s.Drawn);
            s.DrawnRound = v.I("DrawnRound", s.DrawnRound);
            s.WindUp = v.I("WindUp", s.WindUp);
            s.WindUpRound = v.I("WindUpRound", s.WindUpRound);
            s.WindUpCells = v.PL("WindUpCells", s.WindUpCells);
            s.WindUpAt = v.P("WindUpAt", s.WindUpAt);
            s.NumbUntil = v.I("NumbUntil", s.NumbUntil);
            s.Shielded = v.B("Shielded", s.Shielded);
            s.RallyRound = v.I("RallyRound", s.RallyRound);

            s.SuppressRound = v.I("SuppressRound", s.SuppressRound);
            s.FlashRound = v.I("FlashRound", s.FlashRound);
            powder.VisitHero(v);
            s.PinAt = v.P("PinAt", s.PinAt);
            s.GrenadeAt = v.P("GrenadeAt", s.GrenadeAt);
            s.GrenadeRound = v.I("GrenadeRound", s.GrenadeRound);
            s.SmokeUsed = v.B("SmokeUsed", s.SmokeUsed);
            s.Line2 = v.PL("Line2", s.Line2);
            s.CarryUsed = v.B("CarryUsed", s.CarryUsed);
            s.EnergyUntil = v.I("EnergyUntil", s.EnergyUntil);
            s.Nudka = v.B("Nudka", s.Nudka);
            s.SuppressOn = v.I("SuppressOn", s.SuppressOn);
            s.FlashWho = v.ILst("FlashWho", s.FlashWho);
            powder.VisitMates(v);
        }



        public static void Container(RecVisitor v, Container c)
        {
            c.Id = v.I("Id", c.Id);
            c.Pos = v.P("Pos", c.Pos);
            c.Searched = v.B("Searched", c.Searched);
            c.Marked = v.B("Marked", c.Marked);
            c.Emptied = v.B("Emptied", c.Emptied);
            c.Remains = v.B("Remains", c.Remains);
            c.CardLocked = v.B("CardLocked", c.CardLocked);
            c.Locked = v.B("Locked", c.Locked);
            c.Absent = v.B("Absent", c.Absent);
            c.Cover = v.B("Cover", c.Cover);
            c.At = v.I("At", c.At);
        }

        public static void Door(RecVisitor v, Door d)
        {
            d.Id = v.I("Id", d.Id);
            d.Pos = v.P("Pos", d.Pos);
            d.Open = v.B("Open", d.Open);
            d.Locked = v.B("Locked", d.Locked);
            d.Shutter = v.B("Shutter", d.Shutter);
            d.Switch = v.I("Switch1", d.Switch + 1) - 1;
            d.Beat = v.B("Beat", d.Beat);
            d.Phase = v.I("Phase", d.Phase);
            d.Pried = v.B("Pried", d.Pried);
            d.Welded = v.B("Welded", d.Welded);
            d.Damage = v.I("Damage", d.Damage);
            d.CardDept = v.I("CardDept", d.CardDept);
        }

        public static void Hole(RecVisitor v, Hole h)
        {
            h.Pos = v.P("Pos", h.Pos);
            h.Pending = v.B("Pending", h.Pending);
        }

        public static void Smoke(RecVisitor v, SmokeCloud s)
        {
            s.Center = v.P("Center", s.Center);
            s.RoundsLeft = v.I("RoundsLeft", s.RoundsLeft);

            if (v.Reading || s.Radius != 1) s.Radius = 1 + v.I("RadiusOff", s.Radius - 1);
        }

        public static void Trap(RecVisitor v, Trap t)
        {
            t.Pos = v.P("Pos", t.Pos);
            t.Sprung = v.B("Sprung", t.Sprung);
        }

        public static void Alarm(RecVisitor v, RoomAlarm a)
        {
            a.Cell = v.P("Cell", a.Cell);
            a.State = (AlarmState)v.I("State", (int)a.State);
        }

        public static void Stats(RecVisitor v, BattleStats s)
        {
            s.Rounds = v.I("Rounds", s.Rounds);
            s.MeleeSwings = v.I("MeleeSwings", s.MeleeSwings);
            s.MeleeHits = v.I("MeleeHits", s.MeleeHits);
            s.ZapsUsed = v.I("ZapsUsed", s.ZapsUsed);
            s.ShootActions = v.I("ShootActions", s.ShootActions);
            s.BulletsFired = v.I("BulletsFired", s.BulletsFired);
            s.BulletsHit = v.I("BulletsHit", s.BulletsHit);
            s.Jams = v.I("Jams", s.Jams);
            s.Crits = v.I("Crits", s.Crits);
            s.CritsTaken = v.I("CritsTaken", s.CritsTaken);
            s.StrayHits = v.I("StrayHits", s.StrayHits);
            s.AmmoUsed = v.I("AmmoUsed", s.AmmoUsed);
            s.BandagesUsed = v.I("BandagesUsed", s.BandagesUsed);
            s.SaltsUsed = v.I("SaltsUsed", s.SaltsUsed);
            s.LuckSaves = v.I("LuckSaves", s.LuckSaves);
            s.Kills = v.I("Kills", s.Kills);
            s.EnemyAttacks = v.I("EnemyAttacks", s.EnemyAttacks);
            s.EnemyHits = v.I("EnemyHits", s.EnemyHits);
            s.DamageTaken = v.I("DamageTaken", s.DamageTaken);
            s.BledHp = v.I("BledHp", s.BledHp);
            s.PeakPain = v.I("PeakPain", s.PeakPain);
            s.TurnsLostToPain = v.I("TurnsLostToPain", s.TurnsLostToPain);
            s.ContainersSearched = v.I("ContainersSearched", s.ContainersSearched);
            s.Noticed = v.I("Noticed", s.Noticed);
            s.TheftSeen = v.I("TheftSeen", s.TheftSeen);
            s.Spotted = v.I("Spotted", s.Spotted);
            s.Bartered = v.I("Bartered", s.Bartered);
            s.DamageDealt = v.I("DamageDealt", s.DamageDealt);
            s.TopHit = v.I("TopHit", s.TopHit);
        }





        public static ArmorPiece[] ArmorPieces(RecVisitor v, string prefix, ArmorPiece[] cur)
        {
            int n = cur == null ? 0 : cur.Length;
            string[] ids = null; int[] dur = null, max = null, prot = null, eff = null, acc = null, dodge = null, flags = null, tempHp = null, temp = null, mid = null;
            if (!v.Reading && cur != null)
            {
                ids = new string[n]; dur = new int[n]; max = new int[n]; prot = new int[n]; eff = new int[n]; acc = new int[n]; dodge = new int[n]; flags = new int[n]; tempHp = new int[n]; temp = new int[n];
                for (int i = 0; i < n; i++)
                {
                    ArmorPiece p = cur[i];
                    ids[i] = p.Id; dur[i] = p.Dur; max[i] = p.Max; prot[i] = p.Prot; eff[i] = p.Eff; acc[i] = p.Acc; dodge[i] = p.Dodge;
                    flags[i] = (p.Plate ? 1 : 0) | (p.Fixable ? 2 : 0) | (p.Reinforced ? 4 : 0);
                    tempHp[i] = p.TempHp; temp[i] = p.Temp;
                    if (p.MidTemp > 0) { if (mid == null) mid = new int[n]; mid[i] = p.MidTemp; }
                }
            }
            ids = v.SA(prefix + "Ids", ids);
            dur = v.IA(prefix + "Durs", dur);
            max = v.IA(prefix + "Maxes", max);
            prot = v.IA(prefix + "Prots", prot);
            eff = v.IA(prefix + "Effs", eff);
            acc = v.IA(prefix + "Accs", acc);
            dodge = v.IA(prefix + "Dodges", dodge);
            flags = v.IA(prefix + "Flags", flags);
            tempHp = v.IA(prefix + "TempHps", tempHp);
            temp = v.IA(prefix + "Temps", temp);
            if (v.Reading || mid != null) mid = v.IA(prefix + "MidTemps", mid);
            if (!v.Reading) return cur;
            if (dur == null) return null;
            n = dur.Length;
            var a = new ArmorPiece[n];
            for (int i = 0; i < n; i++)
            {
                int f = At(flags, i);
                a[i] = new ArmorPiece
                {
                    Id = ids != null && i < ids.Length ? ids[i] : null, Dur = dur[i], Max = At(max, i), Prot = At(prot, i), Eff = At(eff, i),
                    Acc = At(acc, i), Dodge = At(dodge, i), Plate = (f & 1) != 0, Fixable = (f & 2) != 0, Reinforced = (f & 4) != 0,
                    TempHp = At(tempHp, i), Temp = At(temp, i), MidTemp = At(mid, i),
                };
            }
            return a;
        }

        private static int At(int[] a, int i) { return a != null && i < a.Length ? a[i] : 0; }



        public static void Loadout(RecVisitor v, Loadout lo)
        {
            HeldItem[] lr = Hands(v, "Hands", v.Reading ? null : new[] { lo.Left, lo.Right });
            if (v.Reading) { lo.Left = lr != null && lr.Length > 0 ? lr[0] : null; lo.Right = lr != null && lr.Length > 1 ? lr[1] : null; }
            lo.Worn = ArmorPieces(v, "Worn", lo.Worn);
            lo.LaserPen = v.B("LaserPen", lo.LaserPen);
            lo.Fabrics = v.I("Fabrics", lo.Fabrics);
            if (v.Reading || lo.FabricPcts != null) lo.FabricPcts = v.IA("FabricPcts", lo.FabricPcts);
            if (v.Reading || KeyCards.Any(lo.Keys)) { int[] ks = v.IA("Keys", lo.Keys); if (ks != null) lo.Keys = KeyCards.Copy(ks); }
            lo.Grenades25 = v.I("Grenades25", lo.Grenades25);
            { int[] by = v.IA("Grenades25By", lo.Grenades25By); if (by != null) lo.Grenades25By = by; }
            lo.FlatArmor = v.I("FlatArmor", lo.FlatArmor);
            lo.ArmorWeight = (ArmorWeight)v.I("ArmorWeight", (int)lo.ArmorWeight);
            lo.Crowbar = v.B("Crowbar", lo.Crowbar);
            lo.Wire = v.B("Wire", lo.Wire);
            lo.WireCutter = v.B("WireCutter", lo.WireCutter);
            lo.Toolbox = v.B("Toolbox", lo.Toolbox);
            lo.RatTraps = v.I("RatTraps", lo.RatTraps);
            lo.UtilityLight = v.B("UtilityLight", lo.UtilityLight);
            lo.UtilityBlade = v.O("UtilityBlade", lo.UtilityBlade, Weapon);
            lo.UtilityCrowbar = v.B("UtilityCrowbar", lo.UtilityCrowbar);
            lo.Stamina = v.I("Stamina", lo.Stamina);
            lo.Passives = new SlotSet((Passive)v.I("Passives", (int)lo.Passives.Own), v.SA("SlotItems", lo.Passives.Theirs));
            lo.UtilityHand = v.O("UtilityHand", lo.UtilityHand, Hand);
            lo.Hp = v.I("Hp", lo.Hp);
            lo.HealPct = v.I("HealPct", lo.HealPct);
            lo.Pain = v.I("Pain", lo.Pain);
            Old<BleedState>(v, lo.States, (s, x) => s.Visit(x));
            lo.Dressing = v.O("Dressing", lo.Dressing, Dressing);
            lo.Incision = v.O("Incision", lo.Incision, Incision);
            Old<SaltsState>(v, lo.States, (s, x) => s.Visit(x));
            lo.Luck = v.I("Luck", lo.Luck);
            lo.LuckSaves = v.I("LuckSaves", lo.LuckSaves);
            lo.LightInjury = v.B("LightInjury", lo.LightInjury);
            lo.HeavyInjury = v.B("HeavyInjury", lo.HeavyInjury);
            lo.SantaHat = v.B("SantaHat", lo.SantaHat);
            lo.Items = ByKind(v, "Items", lo.Items);
            lo.UsesLeft = ByKind(v, "UsesLeft", lo.UsesLeft);
            lo.Ammo = v.IMap("Ammo", lo.Ammo);
            lo.Cells = v.LV("Cells", lo.Cells, Cell);
            lo.Needs = v.O("Needs", lo.Needs, Needs);
            lo.Intake = v.O("Intake", lo.Intake, Intake);
            lo.Streaks = v.O("Streaks", lo.Streaks, Streaks);
            v.States("states", lo.States);
        }


        public static void Streaks(RecVisitor v, Streaks st)
        {
            st.Hit = v.I("Hit", st.Hit);
            var keys = new List<string>(st.Jam.Keys);
            keys.Sort(StringComparer.Ordinal);
            int[] vals = new int[keys.Count];
            for (int i = 0; i < keys.Count; i++) vals[i] = st.Jam[keys[i]];
            string[] ks = v.SA("JamK", keys.Count > 0 ? keys.ToArray() : null);
            int[] vs = v.IA("JamV", keys.Count > 0 ? vals : null);
            if (!v.Reading) return;
            st.Jam = new Dictionary<string, int>();
            if (ks != null && vs != null)
                for (int i = 0; i < ks.Length && i < vs.Length; i++) st.Jam[ks[i]] = vs[i];
        }


        private static void MemoryLeft(RecVisitor v, RoomMemory m)
        {
            List<int> ids = null;
            string[] texts = null;
            if (!v.Reading && m.Left.Count > 0)
            {
                ids = new List<int>(m.Left.Keys);
                ids.Sort();
                texts = ids.ConvertAll(id => m.Left[id].ToText()).ToArray();
            }
            ids = v.ILst("LeftIds", ids);
            texts = v.SA("Left", texts);
            if (!v.Reading) return;
            m.Left = new Dictionary<int, GearLeft>();
            if (ids != null && texts != null) for (int i = 0; i < ids.Count && i < texts.Length; i++) m.Left[ids[i]] = GearLeft.Parse(texts[i]);
        }

        public static void Memory(RecVisitor v, RoomMemory m)
        {
            m.GoneUnits = v.ISet("GoneUnits", m.GoneUnits);
            m.SearchedContainers = v.ISet("SearchedContainers", m.SearchedContainers);
            m.EmptiedContainers = v.ISet("EmptiedContainers", m.EmptiedContainers);
            m.Reinforcements = v.I("Reinforcements", m.Reinforcements);
            m.GunSeed = v.U("GunSeed", m.GunSeed);
            m.RushedUnits = v.ISet("RushedUnits", m.RushedUnits);
            m.NeutralsTurned = v.B("NeutralsTurned", m.NeutralsTurned);
            m.SantaHatUsed = v.B("SantaHatUsed", m.SantaHatUsed);
            m.AlertSolid = v.I("AlertSolid", m.AlertSolid);
            m.AlertSoft = v.I("AlertSoft", m.AlertSoft);
            m.AlertDowned = v.B("AlertDowned", m.AlertDowned);
            m.AlertGrace = v.I("AlertGrace1", m.AlertGrace + 1) - 1;
            m.AlertSpill = v.I("AlertSpill", m.AlertSpill);
            m.AlertIdle = v.I("AlertIdle", m.AlertIdle);
            m.MissingFound = v.ISet("MissingFound", m.MissingFound);
            m.Grown = v.IMap("Grown", m.Grown);
            m.Stolen = v.IMap("Stolen", m.Stolen);
            MemoryLeft(v, m);
            if (v.Reading || (m.OpenShutters != null && m.OpenShutters.Count > 0)) m.OpenShutters = v.ISet("OpenShutters", m.OpenShutters) ?? new HashSet<int>();

            if (v.Reading || m.ShutterPhases != null) m.ShutterPhases = v.IA("ShutterPhases", m.ShutterPhases);
            if (v.Reading || (m.PriedShutters != null && m.PriedShutters.Count > 0)) m.PriedShutters = v.ISet("PriedShutters", m.PriedShutters) ?? new HashSet<int>();
            if (v.Reading || (m.WeldedShutters != null && m.WeldedShutters.Count > 0)) m.WeldedShutters = v.ISet("WeldedShutters", m.WeldedShutters) ?? new HashSet<int>();
            if (v.Reading || (m.ShutterDamage != null && m.ShutterDamage.Count > 0)) m.ShutterDamage = v.IMap("ShutterDamage", m.ShutterDamage) ?? new Dictionary<int, int>();
            if (v.Reading || (m.TippedShelves != null && m.TippedShelves.Count > 0)) m.TippedShelves = v.ISet("TippedShelves", m.TippedShelves) ?? new HashSet<int>();
            if (v.Reading || (m.BrokenCover != null && m.BrokenCover.Count > 0)) m.BrokenCover = v.ISet("BrokenCover", m.BrokenCover) ?? new HashSet<int>();
            m.LedgerSpawned = v.I("LedgerSpawned", m.LedgerSpawned);
            if (v.Reading || (m.LedgerPos != null && m.LedgerPos.Count > 0)) m.LedgerPos = v.IMap("LedgerPos", m.LedgerPos) ?? new Dictionary<int, int>();
            m.LeverFlip = v.I("LeverFlip", m.LeverFlip);
            if (v.Reading || (m.OpenCardDoors != null && m.OpenCardDoors.Count > 0)) m.OpenCardDoors = v.ISet("OpenCardDoors", m.OpenCardDoors) ?? new HashSet<int>();
            m.GateCardFloor = v.B("GateCardFloor", m.GateCardFloor);
            m.GateCardUsed = v.B("GateCardUsed", m.GateCardUsed);
            m.GateCardX = v.I("GateCardX", m.GateCardX);
            m.GateCardY = v.I("GateCardY", m.GateCardY);
            m.CaptainLast = v.I("CaptainLast", m.CaptainLast);
            m.GruntWant = v.I("GruntWant1", m.GruntWant + 1) - 1;
            m.GruntAnchor = v.I("GruntAnchor", m.GruntAnchor);
            if (v.Reading || m.Allies != null) m.Allies = v.AO<AllyStart>("Allies", m.Allies, AllyStart.Visit);
            if (v.Reading || m.Ground != null) m.Ground = v.AO<GroundStart>("Ground", m.Ground, GroundStart.Visit);
            m.GroundNo = v.I("GroundNo", m.GroundNo);
            if (v.Reading || m.LockedBoxes != null) m.LockedBoxes = v.O("LockedBoxes", m.LockedBoxes, (x, s) => s.Visit(x));

            List<int> ids = null;
            List<CardState> states = null;
            if (!v.Reading && m.Cards != null)
            {
                ids = new List<int>(m.Cards.Keys);
                ids.Sort();
                states = new List<CardState>();
                foreach (int id in ids) states.Add(m.Cards[id]);
            }
            ids = v.ILst("CardIds", ids);
            states = v.LO("CardStates", states, Cards);
            if (v.Reading)
            {
                m.Cards = new Dictionary<int, CardState>();
                if (ids != null && states != null) for (int i = 0; i < ids.Count && i < states.Count; i++) if (states[i] != null) m.Cards[ids[i]] = states[i];
            }

            List<int> gIds = null;
            List<HeldItem> gItems = null;
            if (!v.Reading && m.Grabbed != null && m.Grabbed.Count > 0)
            {
                gIds = new List<int>(m.Grabbed.Keys);
                gIds.Sort();
                gItems = new List<HeldItem>();
                foreach (int id in gIds) gItems.Add(m.Grabbed[id]);
            }
            if (v.Reading || gIds != null)
            {
                gIds = v.ILst("GrabbedIds", gIds);
                gItems = v.LO("GrabbedItems", gItems, Held);
            }
            if (v.Reading)
            {
                m.Grabbed = new Dictionary<int, HeldItem>();
                if (gIds != null && gItems != null) for (int i = 0; i < gIds.Count && i < gItems.Count; i++) if (gItems[i] != null) m.Grabbed[gIds[i]] = gItems[i];
            }
        }

        public static void Person(RecVisitor v, PlacedPerson p)
        {
            p.Origin = v.P("Origin", p.Origin);
            p.Pos = v.P("Pos", p.Pos);
            p.Facing = (Dir)v.I("Facing", (int)p.Facing);
            p.Trait = (Trait)v.I("Trait", (int)p.Trait);
            p.Patrol = v.IA("Patrol", p.Patrol);
            p.Erratic = (ErraticKind)v.I("Erratic", (int)p.Erratic);
            p.Spot = v.I("Spot", p.Spot);

            p.Watch = v.P("Watch", p.Watch);
            p.Away = (Dir)v.I("Away", (int)p.Away);
            p.Phase = v.I("Phase", p.Phase);
            p.Loop = v.IA("Loop", p.Loop);
            p.Checks = v.PA("Checks", p.Checks);
        }

        public static void Placement(RecVisitor v, RoomPlacement p)
        {
            p.People = v.AO("People", p.People, Person);
            p.Batch = v.I("Batch", p.Batch);
        }

        public static void Setup(RecVisitor v, RoomSetup s)
        {
            s.Map = v.SA("Map", s.Map);
            s.Loadout = v.O("Loadout", s.Loadout, Loadout);
            s.Objective = (RoomObjective)v.I("Objective", (int)s.Objective);
            s.Reinforcements = v.I("Reinforcements", s.Reinforcements);
            s.Patrols = v.IAA("Patrols", s.Patrols);
            s.Placement = v.O("Placement", s.Placement, Placement);
            s.Private = v.B("Private", s.Private);
            s.WasDone = v.B("WasDone", s.WasDone);
            s.RatsGone = v.B("RatsGone", s.RatsGone);
            s.HasRemains = v.B("HasRemains", s.HasRemains);
            s.RemainsAt = v.P("RemainsAt", s.RemainsAt);
            s.NoBoxes = v.IA("NoBoxes", s.NoBoxes);
            s.CoverLoot = v.IA("CoverLoot", s.CoverLoot);
            s.Core = v.B("Core", s.Core);
            s.Boss = v.B("Boss", s.Boss);
            s.Memory = v.O("Memory", s.Memory, Memory);
            s.Dummies = v.B("Dummies", s.Dummies);
            s.Corridor = v.B("Corridor", s.Corridor);
            s.Ambush = v.B("Ambush", s.Ambush);
            s.Alarm = v.O("Alarm", s.Alarm, Alarm);
            s.AlarmExtra = v.I("AlarmExtra", s.AlarmExtra);
            s.GruntAnchor = v.I("GruntAnchor", s.GruntAnchor);
            s.GruntLimit = v.I("GruntLimit", s.GruntLimit);
            s.SiteAlerted = v.B("SiteAlerted", s.SiteAlerted);
            s.TonightExtra = v.I("TonightExtra", s.TonightExtra);
            s.TonightExtraGoods = v.I("TonightExtraGoods", s.TonightExtraGoods);
            if (v.Reading || s.MoreFoes.Length > 0) s.MoreFoes = v.S("MoreFoes", s.MoreFoes) ?? "";
            if (v.Reading || s.Locals.Length > 0) s.Locals = v.S("Locals", s.Locals) ?? "";
            s.TonightFewer = v.I("TonightFewer", s.TonightFewer);
            s.TonightToGun = v.I("TonightToGun", s.TonightToGun);
            s.TonightToPipe = v.I("TonightToPipe", s.TonightToPipe);
            s.Returners = v.I("Returners", s.Returners);
            s.Dark = v.B("Dark", s.Dark);
            s.Wary = v.B("Wary", s.Wary);
            s.OnGuard = v.B("OnGuard", s.OnGuard);
            s.Barter = v.B("Barter", s.Barter);
            s.Lookout = v.B("Lookout", s.Lookout);
            s.EnemyHpPct = v.I("EnemyHpPct", s.EnemyHpPct);
            s.EnemyDamagePct = v.I("EnemyDamagePct", s.EnemyDamagePct);
            s.EnemyHitBonus = v.I("EnemyHitBonus", s.EnemyHitBonus);
            s.EnemyMoveBonus = v.I("EnemyMoveBonus", s.EnemyMoveBonus);
            s.EnemyFirst = v.B("EnemyFirst", s.EnemyFirst);
            s.PerkNoPain = v.B("PerkNoPain", s.PerkNoPain);
            s.PerkNightBlind = v.B("PerkNightBlind", s.PerkNightBlind);
            s.PerkGunShy = v.B("PerkGunShy", s.PerkGunShy);
            s.PerkShed = v.B("PerkShed", s.PerkShed);
            s.GrudgeHere = v.B("GrudgeHere", s.GrudgeHere);
            s.GrudgeAllies = v.B("GrudgeAllies", s.GrudgeAllies);
            s.EnemyArmored = v.I("EnemyArmored", s.EnemyArmored);
            s.EnemyArmoredFrom = v.I("EnemyArmoredFrom", s.EnemyArmoredFrom);
            s.Difficulty = (RunDifficulty)v.I("Difficulty", (int)s.Difficulty);
            s.Firepower = v.I("Firepower", s.Firepower);
            s.SiteId = v.S("SiteId", s.SiteId);

            s.Switches = v.IAA("Switches", s.Switches);
            if (v.Reading || s.Ground != null) s.Ground = v.AO("Ground", s.Ground, (r, g) => { g.Kind = r.S("Kind", g.Kind); g.Pos = r.P("Pos", g.Pos); });
            if (v.Reading || s.GuardAt != null) s.GuardAt = v.IA("GuardAt", s.GuardAt);
            s.MachinePhases = v.IA("MachinePhases", s.MachinePhases);
            s.CartelGiftsLeft = v.I("CartelGiftsLeft1", s.CartelGiftsLeft + 1) - 1;
            s.TonightHigh = v.B("TonightHigh", s.TonightHigh);
            s.CartelReport = v.B("CartelReport", s.CartelReport);
            s.GunSeed = v.U("GunSeed", s.GunSeed);
            s.CardDept = v.I("CardDept", s.CardDept);
            if (v.Reading || s.Rules != null) s.Rules = v.SA("Rules", s.Rules);
            s.MercPostSwipe = v.B("MercPostSwipe", s.MercPostSwipe);
            s.MercReturnRoom = v.B("MercReturnRoom", s.MercReturnRoom);
            s.MercZone = v.I("MercZone", s.MercZone);
            if (v.Reading || s.GateCarrier != null) s.GateCarrier = v.IA("GateCarrier", s.GateCarrier);

            if (v.Reading || s.ChaserPlaced != null) { string[] cp = v.SA("ChaserPlaced", Chasers.Encode(s.ChaserPlaced)); if (v.Reading) s.ChaserPlaced = Chasers.Decode(cp); }
            if (v.Reading || s.ChaserArriving != null) { string[] ca = v.SA("ChaserArriving", Chasers.Encode(s.ChaserArriving)); if (v.Reading) s.ChaserArriving = Chasers.Decode(ca); }
            if (v.Reading || s.GateCaptain != null) s.GateCaptain = v.IA("GateCaptain", s.GateCaptain);
            if (v.Reading || s.ShutterPhases != null) s.ShutterPhases = v.IA("ShutterPhases", s.ShutterPhases);
            if (v.Reading || s.LedgerSpawns != null) s.LedgerSpawns = v.IA("LedgerSpawns", s.LedgerSpawns);
            if (v.Reading || s.BudgetGuns != null) s.BudgetGuns = v.SA("BudgetGuns", s.BudgetGuns);
            v.States("states", s.States);
            if (v.Reading || s.Allies != null) s.Allies = v.AO<AllyStart>("Allies", s.Allies, AllyStart.Visit);
        }







        public static BattleAction Action(RecVisitor v, BattleAction a, Battle b)
        {
            a.Type = (ActionType)v.I("Type", (int)a.Type);
            a.Cell = v.P("Cell", a.Cell);
            a.Cell2 = v.P("Cell2", a.Cell2);
            if (v.Reading || a.Way != null) a.Way = v.PA("Way", a.Way);
            a.TargetId = v.I("TargetId", a.TargetId);
            a.Hand = v.I("Hand", a.Hand);
            a.Picked = v.I("Picked", a.Picked);
            a.Item = (ItemKind)v.I("Item", (int)a.Item);
            a.TargetId2 = v.I("TargetId2", a.TargetId2);
            a.Boost = v.I("Boost", a.Boost);
            a.PickRounds = v.B("PickRounds", a.PickRounds);
            a.Under = v.B("Under", a.Under);
            a.PickCell = v.B("PickCell", a.PickCell);
            a.CellType = v.I("CellType", a.CellType);
            a.Rounds = (AmmoKind)v.I("Rounds", (int)a.Rounds);
            string mode = v.S("ModeId", v.Reading || a.Type != ActionType.FireMode || a.Amount < 0 || FireModes.IsOwn((FireMode)a.Amount) ? null : FireModes.IdOf((FireMode)a.Amount));
            a.Amount = v.I("Amount", mode == null ? a.Amount : 0);
            if (mode != null) a.Amount = (int)FireModes.NumberOf(mode);
            a.Grade = v.I("Grade", a.Grade);
            a.Whole = v.B("Whole", a.Whole);
            a.Anyway = v.B("Anyway", a.Anyway);
            a.Harm = HarmOf(v, a.Harm);
            a.Fx = FxOf(v, a.Fx);
            a.Dose = v.O("Dose", a.Dose, Dose);
            if (v.Reading || !string.IsNullOrEmpty(a.Orders)) a.Orders = v.S("Orders", a.Orders);
            if (v.Reading || !string.IsNullOrEmpty(a.Act)) a.Act = v.S("Act", a.Act);
            a.Pack = v.L("Pack", a.Pack);
            a.ActorId = v.I("ActorId", a.ActorId);
            Unit actor = b != null ? b.ActorOf(a) : null;
            HeldItem[] hands = actor != null ? actor.Hands : null;
            if (!v.Reading)
            {
                if (a.Held == null) return a;
                int href = -1, wref = -1;
                if (hands != null)
                    for (int k = 0; k < hands.Length; k++)
                    {
                        if (hands[k] == null) continue;
                        if (ReferenceEquals(hands[k], a.Held)) { href = k; break; }
                        if (a.Held.Weapon != null && ReferenceEquals(hands[k].Weapon, a.Held.Weapon) && wref < 0) wref = k;
                    }
                if (href >= 0) { v.L("heldRef", href + 1); return a; }
                if (wref >= 0) v.L("weaponRef", wref + 1);
                v.BeginObj("Held", false);
                if (wref < 0) v.O("Weapon", a.Held.Weapon, Weapon);
                HeldFields(v, a.Held);
                v.EndObj();
                return a;
            }
            int hr = v.I("heldRef", 0) - 1, wr = v.I("weaponRef", 0) - 1;
            if (hr >= 0) { a.Held = hands != null && hr < hands.Length ? hands[hr] : null; return a; }
            if (!v.BeginObj("Held", false)) { a.Held = null; return a; }
            var h = new HeldItem();
            h.Weapon = wr >= 0 && hands != null && wr < hands.Length && hands[wr] != null ? hands[wr].Weapon : v.O<WeaponSpec>("Weapon", null, Weapon);
            HeldFields(v, h);
            v.EndObj();
            a.Held = h;
            return a;
        }



        public static string Encode<T>(T x, Action<RecVisitor, T> body) where T : class
        {
            var w = new RecWriter();
            w.Open();
            body(w, x);
            w.Close();
            return w.ToString();
        }

        public static T Decode<T>(string json, Action<RecVisitor, T> body) where T : class, new()
        {
            var x = new T();
            body(RecReader.Of(json), x);
            return x;
        }

        public static string EncodeSetup(RoomSetup s) { return Encode(s, Setup); }
        public static RoomSetup DecodeSetup(string json) { return Decode<RoomSetup>(json, Setup); }
        public static string EncodeMemory(RoomMemory m) { return Encode(m, Memory); }
        public static RoomMemory DecodeMemory(string json) { return Decode<RoomMemory>(json, Memory); }

        public static string EncodeUnit(Unit u) { return Encode(u, Unit); }
        public static string EncodeLoadout(Loadout lo) { return Encode(lo, Loadout); }

        public static string EncodeAction(BattleAction a, Battle b)
        {
            var w = new RecWriter();
            w.Open();
            Action(w, a, b);
            w.Close();
            return w.ToString();
        }

        public static BattleAction DecodeAction(Dictionary<string, object> o, Battle b) { return Action(new RecReader(o), default(BattleAction), b); }
    }
}
