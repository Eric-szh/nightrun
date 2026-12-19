using System;

namespace NightRun.Rules
{




    public sealed class FireModeDef
    {
        public FireMode Mode;
        public string LabelKey, NameKey, TipKey;

        public string ClassNoteKey;

        public int MinShots;

        public int FixedShots;

        public bool CostsAsSingle;

        public bool Suppresses = true;

        public bool Ground;

        public bool ClassRecoil;

        private static readonly FireModeDef[] All =
        {
            new FireModeDef { Mode = FireMode.Burst, LabelKey = "nightrun.battle.mode_label_burst", NameKey = "nightrun.battle.mode_burst", TipKey = "nightrun.battle.mode_tip_burst" },
            new FireModeDef { Mode = FireMode.Single, LabelKey = "nightrun.battle.mode_label_single", NameKey = "nightrun.battle.mode_single", TipKey = "nightrun.battle.mode_tip_single", MinShots = 2, FixedShots = 1, CostsAsSingle = true, Suppresses = false },
            new FireModeDef { Mode = FireMode.Sweep, LabelKey = "nightrun.battle.mode_label_sweep", NameKey = "nightrun.battle.mode_sweep", TipKey = "nightrun.battle.mode_tip_sweep", ClassNoteKey = "nightrun.tip.class_mode_sweep", MinShots = 2 },
            new FireModeDef { Mode = FireMode.Grenade, LabelKey = "nightrun.battle.mode_label_grenade", NameKey = "nightrun.battle.mode_grenade", TipKey = "nightrun.battle.mode_tip_grenade", FixedShots = 1, Suppresses = false },
            new FireModeDef { Mode = FireMode.Triple, LabelKey = "nightrun.battle.mode_label_triple", NameKey = "nightrun.battle.mode_triple", TipKey = "nightrun.battle.mode_tip_triple", ClassNoteKey = "nightrun.tip.class_mode_triple", MinShots = 3, FixedShots = 3, ClassRecoil = true },
            new FireModeDef { Mode = FireMode.Band, LabelKey = "nightrun.battle.mode_label_band", NameKey = "nightrun.battle.mode_band", TipKey = "nightrun.battle.mode_tip_band", ClassNoteKey = "nightrun.tip.class_mode_band", Ground = true },
            new FireModeDef { Mode = FireMode.OneBarrel, LabelKey = "nightrun.battle.mode_label_barrel", NameKey = "nightrun.battle.mode_barrel", TipKey = "nightrun.battle.mode_tip_barrel", FixedShots = 1, Suppresses = false },
            new FireModeDef { Mode = FireMode.AllBarrels, LabelKey = "nightrun.battle.mode_label_barrels", NameKey = "nightrun.battle.mode_barrels", TipKey = "nightrun.battle.mode_tip_barrels", Suppresses = false },

            new FireModeDef { Mode = FireMode.Pour, LabelKey = "nightrun.battle.mode_label_pour", NameKey = "nightrun.battle.mode_pour", TipKey = "nightrun.battle.mode_tip_pour" },

            new FireModeDef { Mode = FireMode.Stun, LabelKey = "nightrun.battle.mode_label_stun", NameKey = "nightrun.battle.mode_stun", TipKey = "nightrun.battle.mode_tip_stun" },
            new FireModeDef { Mode = FireMode.Harm, LabelKey = "nightrun.battle.mode_label_harm", NameKey = "nightrun.battle.mode_harm", TipKey = "nightrun.battle.mode_tip_harm" },
        };


        public static FireModeDef Of(FireMode m)
        {
            foreach (FireModeDef d in All)
                if (d.Mode == m) return d;
            return null;
        }
    }
}
