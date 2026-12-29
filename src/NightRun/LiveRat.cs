using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static GameItem LootRat(GameItem rat, int nth) { return LiveRat.Dress(rat, _route, nth > 0 ? _lootBox : 0, nth); }
#if !NR_RELEASE

        internal static GameItem DevRatAgain(int nth) { return GameBridge.DevLoot(LiveRat.Id, nth); }
#endif
    }





    internal static class LiveRat
    {
        internal const string Id = "rat";

        internal static GameItem Dress(GameItem rat, Route route, int box, int nth)
        {
            if (rat == null) return null;
            ulong seed = route != null ? route.Seed : 0;
            var rng = new Rng(seed ^ ((ulong)box << 32) ^ ((ulong)(ushort)nth << 48) ^ 0x7261745FUL);

            int age = 1 + rng.Next(3);
            string sex = rng.Next(2) == 0 ? HusbandryHelper.MALE : "FEMALE";
            rat.ModifyTag(HusbandryHelper.ANIMAL_SEXE_TAG, t => t.Enable().SetString(sex));
            rat.ModifyTag(HusbandryHelper.ANIMAL_AGE_TAG, t => t.Enable().SetInt(age));

            AnimalSpecies species = AnimalSpecies.Rat;
            foreach (string gene in species.geneticTraitIDs)
            {
                float basis = species.geneticBaseValues[gene];


                bool fixedAtBasis = gene == HusbandryHelper.ANIMAL_HUNGER_RATE_TAG;
                float a = fixedAtBasis ? basis : basis * (1f + rng.Next(501) / 1000f);
                float b = fixedAtBasis ? basis : basis * (1f + rng.Next(501) / 1000f);
                Set(rat, gene + "_ALLELE_A", a);
                Set(rat, gene + "_ALLELE_B", b);
                Set(rat, gene, (a + b) / 2f);
                if (gene == HusbandryHelper.ANIMAL_MAX_HEALTH_TAG) Set(rat, HusbandryHelper.ANIMAL_HEALTH_TAG, (a + b) / 2f);
                if (gene == HusbandryHelper.ANIMAL_FERTILITY_TAG) Set(rat, HusbandryHelper.ANIMAL_CURRENT_FERTILITY_TAG, (a + b) / 2f);
            }

            Set(rat, HusbandryHelper.ANIMAL_WEIGHT_TAG, HusbandryHelper.SimulateWeightAtAge(rat, species, age));
            HusbandryHelper.TryChangeSprite(rat);
            RatWild.Looted(rat, rng.Next);
            ProbeLog.Line("[活老鼠] 箱子 " + box + " 第 " + nth + " 件：" + age + " 天，" + sex);
            return rat;
        }

        private static void Set(GameItem rat, string tag, float value) { rat.ModifyTag(tag, t => t.SetFloat(value)); }
    }
}
