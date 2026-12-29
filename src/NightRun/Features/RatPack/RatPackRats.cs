using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{









    internal static class RatPackRats
    {
        public const int MinRats = 3;
        public const float MinGrams = 200f;
        private const float BigGrams = 600f;
        private const string WrittenTag = "nightrun.ratpack_written";


        internal static bool Read(GameItem pack, out int[] hp, out int[] max, out int[] weight, out int[] slot)
        {
            var hps = new List<int>();
            var maxes = new List<int>();
            var weights = new List<int>();
            var slots = new List<int>();
            List<GameItem> rats = Rats(pack);
            for (int i = 0; i < rats.Count; i++)
            {
                GameItem r = rats[i];
                if (!Fits(r)) continue;
                float grams = Number(r, HusbandryHelper.ANIMAL_WEIGHT_TAG);

                double more = RatTraits.MaxHealthTimes(r), w = grams / 400.0, health = Share(Number(r, HusbandryHelper.ANIMAL_HEALTH_TAG) / more, 100.0) * more;
                int full = Math.Max(1, Round(20.0 * w * health * (grams >= BigGrams ? 2.0 : 1.0))), now = full;
                int[] note = NoteOf(r);
                if (note != null) { now = note[0]; full = note[1]; }
                hps.Add(now);
                maxes.Add(full);
                weights.Add(Round(w * 100.0));
                slots.Add(r.uniqueId != 0 ? r.uniqueId : -1 - i);
            }
            hp = hps.ToArray();
            max = maxes.ToArray();
            weight = weights.ToArray();
            slot = slots.ToArray();
            return hp.Length >= MinRats;
        }


        internal static List<GameItem> Ready(GameItem pack) { return Rats(pack).FindAll(Fits); }

        private static bool Fits(GameItem rat) { return !HusbandryHelper.IsAnimalDead(rat) && Number(rat, HusbandryHelper.ANIMAL_WEIGHT_TAG) >= MinGrams; }


        internal static void WriteBack(GameItem pack, int[] hp, int[] max, int[] slot)
        {
            List<GameItem> rats = Rats(pack);
            bool was0 = GameBridge.SwappingCell;
            GameBridge.SwappingCell = true;
            try { WriteEach(rats, hp, max, slot); }
            finally { GameBridge.SwappingCell = was0; }
        }

        private static void WriteEach(List<GameItem> rats, int[] hp, int[] max, int[] slot)
        {
            for (int i = 0; i < slot.Length; i++)
            {
                int no = slot[i];
                GameItem r = no > 0 ? rats.Find(x => x.uniqueId == no) : -1 - no < rats.Count ? rats[-1 - no] : null;
                if (r == null)
                {
                    ProbeLog.Line("!! [鼠群] 写回找不到编号 " + no + " 那只（里面 " + rats.Count + " 只），跳过");
                    continue;
                }
                if (HusbandryHelper.IsAnimalDead(r)) continue;
                if (hp[i] <= 0)
                {
                    HusbandryHelper.OnAnimalDead(r, false);
                    continue;
                }
                if (hp[i] >= max[i] && NoteOf(r) == null) continue;
                int[] note = NoteOf(r);
                int was = note != null ? note[2] : Round(Number(r, HusbandryHelper.ANIMAL_HEALTH_TAG)), left = Math.Max(1, Round((double)was * hp[i] / max[i]));
                string stamp = hp[i] + "/" + max[i] + "/" + was + "/" + left;
                r.ModifyTag(HusbandryHelper.ANIMAL_HEALTH_TAG, t => t.SetFloat(left));
                r.ModifyTag(WrittenTag, t => t.Enable().SetString(stamp));
            }
        }


        internal static List<GameItem> Rats(GameItem pack)
        {
            var rats = new List<GameItem>();
            foreach (GameItem it in GameBridge.Kids(pack, "鼠群"))
                if (RatPackItem.IsRat(it)) rats.Add(it);
            rats.Sort((a, b) =>
            {
                int row = a.modifiedShape.minY.CompareTo(b.modifiedShape.minY);
                return row != 0 ? row : a.modifiedShape.minX.CompareTo(b.modifiedShape.minX);
            });
            return rats;
        }


        private static int[] NoteOf(GameItem rat)
        {
            if (!rat.IsTag(WrittenTag)) return null;
            string[] s = (rat.GetTagReadonly(WrittenTag).GetString() ?? "").Split('/');
            var n = new int[4];
            if (s.Length != 4) return null;
            for (int i = 0; i < 4; i++) if (!int.TryParse(s[i], out n[i])) return null;
            return Math.Abs(Number(rat, HusbandryHelper.ANIMAL_HEALTH_TAG) - n[3]) < 0.01f ? n : null;
        }

        private static float Number(GameItem rat, string tag) { return rat.GetTagReadonly(tag).GetFloat(); }


        private static double Share(double value, double one) { return value <= one ? value / one : 1.0 + Math.Log(value / one, 2.0); }

        private static int Round(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }
    }
}
