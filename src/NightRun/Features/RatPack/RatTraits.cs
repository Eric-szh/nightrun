using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NightRun.Rules;

namespace NightRun
{





    internal static class RatTraits
    {

        private const string TraitsTag = "nightrun.rat_traits", SireTag = "nightrun.rat_sire", AddedTag = "nightrun.rat_added";
        internal const string Lifespan = "ANIMAL_LONGEVITY_TAG", Growth = "ANIMAL_GROWTH_RATE_TAG";

        private const int Passed = 50, Mutated = 10;

        private const int TraitsPerLess = 2;

        private static Rng _rng = new Rng((ulong)DateTime.Now.Ticks);
        internal static int Roll(int n) { return _rng.Next(n); }

        private static TraitDef[] Book { get { return ModRegistry.Now.Traits; } }




        private static List<string> Stored(GameItem rat, string tag)
        {
            if (rat == null || !rat.IsTag(tag)) return new List<string>();
            return (rat.GetTagReadonly(tag).GetString() ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private static void Store(GameItem rat, string tag, IEnumerable<string> names)
        {
            string s = string.Join(",", names.ToArray());
            rat.ModifyTag(tag, t => t.Enable().SetString(s));
        }


        internal static List<TraitDef> Carried(GameItem rat) { return Known(Stored(rat, TraitsTag)); }

        private static List<TraitDef> Known(List<string> names) { return Book.Where(t => names.Contains(t.Id)).ToList(); }


        internal static List<TraitDef> Of(GameItem rat)
        {
            List<string> names = Stored(rat, TraitsTag);
            names.Add(RatFeeding.Grown(rat));
            return Known(names);
        }


        internal static void Set(GameItem rat, IEnumerable<string> names)
        {
            List<string> all = names.Distinct().ToList();
            List<TraitDef> fed = Known(all).Where(t => t.Fed).ToList();
            Store(rat, TraitsTag, all.Where(n => !fed.Exists(t => t.Id == n)));
            RatFeeding.SetGrown(rat, fed.Count > 0 ? fed[0].Id : "");
            Refresh(rat);
        }




        private sealed class Stat
        {
            internal string Tag;
            internal Func<TraitDef, int> From;
            internal bool Flat;

            internal Action<GameItem, float, float> Follow;
        }

        private static readonly Stat MaxHealth = new Stat
        {
            Tag = "ANIMAL_MAX_HEALTH_TAG", From = t => t.MaxHealthPct,

            Follow = (rat, was, now) =>
            {
                float health = rat.GetTagReadonly(HusbandryHelper.ANIMAL_HEALTH_TAG).GetFloat();
                if (health > 0f && was > 0f) rat.ModifyTag(HusbandryHelper.ANIMAL_HEALTH_TAG, t => t.SetFloat(Math.Max(1f, health * now / was)));
            },
        };


        private static readonly Stat[] Stats =
        {
            new Stat { Tag = Lifespan, From = t => t.LifePct },
            new Stat { Tag = Growth, From = t => t.GrowFixed },
            new Stat { Tag = "ANIMAL_HUNGER_RATE_TAG", From = t => t.HungerPct },
            new Stat
            {
                Tag = "ANIMAL_FERTILITY_TAG", From = t => t.FertilityPct,

                Follow = (rat, was, now) =>
                {
                    float current = rat.GetTagReadonly("ANIMAL_CURRENT_FERTILITY_TAG").GetFloat();
                    rat.ModifyTag("ANIMAL_CURRENT_FERTILITY_TAG", t => t.SetFloat(Math.Max(0f, current + now - was)));
                },
            },
            new Stat { Tag = "ANIMAL_LITTER_SIZE_TAG", From = t => t.Litter, Flat = true },
            new Stat { Tag = "ANIMAL_IMMUNITY_TAG", From = t => t.ImmunityPct },
            MaxHealth,
        };

        private static int[] Added(GameItem rat)
        {
            var added = new int[Stats.Length];
            if (!rat.IsTag(AddedTag)) return added;
            string[] s = (rat.GetTagReadonly(AddedTag).GetString() ?? "").Split(',');
            for (int i = 0; i < s.Length && i < added.Length; i++) int.TryParse(s[i], out added[i]);
            return added;
        }


        internal static double MaxHealthTimes(GameItem rat) { return (100 + Added(rat)[Array.IndexOf(Stats, MaxHealth)]) / 100.0; }


        internal static void Refresh(GameItem rat)
        {
            List<TraitDef> on = Of(rat);
            int[] was = Added(rat), now = new int[Stats.Length];
            bool changed = false;
            for (int i = 0; i < Stats.Length; i++)
            {
                Stat stat = Stats[i];
                now[i] = on.Sum(stat.From);

                if (!stat.Flat) now[i] = Math.Max(-90, now[i]);
                if (now[i] == was[i]) continue;
                changed = true;
                float before = stat.Follow == null ? 0f : GeneticHelper.GetCurrentStat(rat, stat.Tag);
                if (stat.Flat) GeneticHelper.ModBonusValue(rat, stat.Tag, now[i] - was[i]);
                else GeneticHelper.ModBonusPercent(rat, stat.Tag, (now[i] - was[i]) / 100f);
                if (stat.Follow != null) stat.Follow(rat, before, GeneticHelper.GetCurrentStat(rat, stat.Tag));
            }
            if (!changed) return;
            string text = string.Join(",", now.Select(n => n.ToString()).ToArray());
            rat.ModifyTag(AddedTag, t => t.Enable().SetString(text));
        }


        internal static void RefreshAll()
        {
            EmporiumEntry store = EmporiumEntry.Instance;
            if (store == null) return;
            foreach (GameInventory inv in new GameInventory[] { store.invElement, store.backInvinvElement, store.showcaseElement }) Walk(inv);
        }

        private static void Walk(GameInventory inv)
        {
            foreach (GameItem it in inv.childItems)
            {
                if (RatPackItem.IsRat(it)) Refresh(it);
                else if (RatPackItem.Is(it)) foreach (GameItem r in RatPackRats.Rats(it)) Refresh(r);
                else if (it.IsTag(AnimalCage.CAGE_TAG)) Walk(AnimalCage.GetCageInventory(it));
            }
        }


        internal static void Reweigh(GameItem rat)
        {
            List<TraitDef> on = Of(rat);
            if (!on.Exists(t => t.GrowFixed != 0 || t.GrowAsks)) return;
            AnimalSpecies species = HusbandryHelper.GetSpecies(rat);
            int age = rat.GetTagReadonly(HusbandryHelper.ANIMAL_AGE_TAG).GetInt();

            float grams = HusbandryHelper.SimulateWeightAtAge(rat, species, age), extra = 0f, was = HusbandryHelper.SimulateWeightAtAge(rat, species, 0);
            for (int day = 1; day <= age; day++)
            {
                float then = HusbandryHelper.SimulateWeightAtAge(rat, species, day);
                extra += (then - was) * on.Sum(t => t.GrowNow(day, (int)then)) / 100f;
                was = then;
            }
            float total = grams + extra;
            rat.ModifyTag(HusbandryHelper.ANIMAL_WEIGHT_TAG, t => t.SetFloat(total));
            HusbandryHelper.TryChangeSprite(rat);
        }




        internal static void Draw(List<TraitDef> have, bool filler, Func<int, int> roll)
        {
            var pool = Book.Where(t => !t.Fed && t.Filler == filler && !have.Contains(t) && !have.Exists(t.Clashes)).ToList();
            int total = pool.Sum(t => t.Chance);
            if (total <= 0) return;
            int at = roll(total);
            foreach (TraitDef t in pool)
            {
                at -= t.Chance;
                if (at < 0) { have.Add(t); return; }
            }
        }

        private static List<TraitDef> Inherit(List<TraitDef> mother, List<TraitDef> sire)
        {
            var have = new List<TraitDef>();
            foreach (TraitDef t in mother.Concat(sire))
                if (Roll(100) < Passed && !have.Contains(t)) have.Add(t);

            foreach (TraitDef t in Book)
                foreach (TraitDef other in have.Where(t.Clashes).ToList())
                {
                    if (!have.Contains(t)) break;
                    have.Remove(Roll(2) == 0 ? t : other);
                }
            if (Roll(100) < Mutated) Draw(have, false, Roll);
            if (Roll(100) < Mutated) Draw(have, true, Roll);
            return have;
        }




        [HarmonyPatch(typeof(HusbandryHelper), "OnPregnant")]
        private static class Pregnant
        {
            private static void Postfix(GameItem female, GameItem male)
            {
                if (!RatPackItem.IsRat(female)) return;
                ProbeLog.Try("老鼠特性：记下爹的", () => Store(female, SireTag, Stored(male, TraitsTag)));
            }

            private static Exception Cleanup(Exception ex) { return Patched("HusbandryHelper.OnPregnant", ex); }
        }

        [HarmonyPatch(typeof(GeneticHelper), "ClearPartnerGenes")]
        private static class Cleared
        {
            private static void Postfix(GameItem __0)
            {
                if (!RatPackItem.IsRat(__0) || !__0.IsTag(SireTag)) return;
                ProbeLog.Try("老鼠特性：清掉爹的", () => __0.DisableTag(SireTag));
            }

            private static Exception Cleanup(Exception ex) { return Patched("GeneticHelper.ClearPartnerGenes", ex); }
        }

        [HarmonyPatch(typeof(GeneticHelper), "ApplyInheritedGenetics")]
        private static class Born
        {
            private static void Postfix(GameItem __0, GameItem __1)
            {
                if (!RatPackItem.IsRat(__0)) return;

                ProbeLog.Try("老鼠特性：小鼠", () =>
                {
                    Set(__0, Inherit(Carried(__1), Known(Stored(__1, SireTag))).Select(t => t.Id));

                    HusbandryHelper.ModifyHealth(__0, 0f);
                });
            }

            private static Exception Cleanup(Exception ex) { return Patched("GeneticHelper.ApplyInheritedGenetics", ex); }
        }


        [HarmonyPatch(typeof(HusbandryHelper), "GiveBirth")]
        private static class Litter
        {
            private static void Prefix(GameItem mother, out float __state)
            {
                __state = 0f;
                if (!RatPackItem.IsRat(mother)) return;
                float change = 0f;
                ProbeLog.Try("老鼠特性：一窝几只", () =>
                {
                    int serious = Carried(mother).Concat(Known(Stored(mother, SireTag))).Count(t => !t.Filler);
                    change = -(serious / TraitsPerLess);
                    if (change != 0f) GeneticHelper.ModBonusValue(mother, "ANIMAL_LITTER_SIZE_TAG", change);
                });
                __state = change;
            }

            private static void Finalizer(GameItem mother, float __state)
            {
                if (__state != 0f) GeneticHelper.ModBonusValue(mother, "ANIMAL_LITTER_SIZE_TAG", -__state);
            }

            private static Exception Cleanup(Exception ex) { return Patched("HusbandryHelper.GiveBirth", ex); }
        }


        [HarmonyPatch(typeof(HusbandryHelper), "GetAnimalCurrentWeightChange")]
        private static class Grow
        {
            private static void Postfix(GameItem item, ref int __result)
            {
                if (__result <= 0 || !RatPackItem.IsRat(item)) return;
                int age = item.GetTagReadonly(HusbandryHelper.ANIMAL_AGE_TAG).GetInt(), grams = (int)item.GetTagReadonly(HusbandryHelper.ANIMAL_WEIGHT_TAG).GetFloat();
                int pct = Of(item).Sum(t => t.GrowNow(age, grams));
                if (pct != 0) __result = (int)Math.Round(__result * (100 + pct) / 100.0);
            }

            private static Exception Cleanup(Exception ex) { return Patched("HusbandryHelper.GetAnimalCurrentWeightChange", ex); }
        }


        [HarmonyPatch(typeof(HusbandryHelper), "OnAnimalItemDayEnd")]
        private static class Night
        {
            private static void Prefix(GameItem item)
            {
                if (RatPackItem.IsLiveRat(item)) ProbeLog.Try("老鼠特性：加值", () => Refresh(item));
            }

            private static void Postfix(GameItem item, GameInventory inventory)
            {
                if (inventory == null || !RatPackItem.IsLiveRat(item)) return;
                ProbeLog.Try("老鼠特性：过夜", () =>
                {
                    List<TraitDef> on = Of(item);
                    foreach (TraitDef t in on.Where(t => t.HasNight))
                        t.RunNight(new Dictionary<string, object>
                        {
                            { "item", item }, { "age", item.GetTagReadonly(HusbandryHelper.ANIMAL_AGE_TAG).GetInt() },
                            { "grams", (int)item.GetTagReadonly(HusbandryHelper.ANIMAL_WEIGHT_TAG).GetFloat() }, { "traits", on.Select(x => x.Id).ToArray() },
                        });
                });
            }

            private static Exception Cleanup(Exception ex) { return Patched("HusbandryHelper.OnAnimalItemDayEnd", ex); }
        }

        internal static Exception Patched(string where, Exception ex)
        {
            if (ex != null) ProbeLog.Line("!! 老鼠特性补丁装不上（" + where + "）: " + ex.Message);
            return null;
        }
    }
}
