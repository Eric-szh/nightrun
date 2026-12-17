namespace NightRun.Rules
{









    public sealed partial class Battle
    {
        private Rng _crit;

        private static Rng CritRng(ulong seed) { return new Rng(seed ^ 0x2545F4914F6CDD1DUL); }


        public bool CritImmune(Unit u)
        {
            if (u == null || u.IsAlly) return false;
            if (u.Pest) return true;
            string[] kinds = Cfg.CritImmuneKinds;
            if (kinds == null || u.Kind == null) return false;
            foreach (string k in kinds)
                if (!string.IsNullOrEmpty(k) && (u.Kind == k || u.Kind.StartsWith(k + "_", System.StringComparison.Ordinal))) return true;
            return false;
        }


        public int ComposureBase(Unit u)
        {
            if (u == null) return 0;
            if (u.IsAlly) return Cfg.ComposurePlayer;
            EnemyFamily f = u.Def.Family;
            int vet = IsElite(u) ? Cfg.EliteComposure : IsVeteran(u) ? Cfg.VeteranComposure : 0;
            if (f == EnemyFamily.Scav) return Cfg.ComposureScavenger + vet;
            if (f == EnemyFamily.Thief) return Cfg.ComposureThief + vet;
            return Cfg.ComposureDefault + vet;
        }


        public int HeldStyle(Unit u)
        {
            if (u == null) return 0;
            int best = 0;
            if (u.Hands != null)
                foreach (HeldItem h in u.Hands)
                    if (h != null && h.Weapon != null && h.Weapon.Style > best) best = h.Weapon.Style;
            if (u.Gun != null && u.Gun.Weapon != null && u.Gun.Weapon.Style > best) best = u.Gun.Weapon.Style;
            if (!u.IsAlly && u.MeleeStyle > best) best = u.MeleeStyle;
            return best;
        }


        public int ComposurePainLoss(Unit u)
        {
            if (u == null || !u.FeelsPain) return 0;
            if (u.Pain >= Cfg.PainSevereFrom) return Cfg.ComposureSevereLoss;
            if (u.Pain >= Cfg.PainHurtFrom) return Cfg.ComposureHurtLoss;
            return 0;
        }


        public int ComposureUnawareLoss(Unit u) { return u != null && !u.IsAlly && u.Mood == Mood.Unaware ? Cfg.ComposureUnawareLoss : 0; }


        public int Composure(Unit u)
        {
            if (u == null) return 0;
            return System.Math.Max(0, ComposureBase(u) + HeldStyle(u) - ComposurePainLoss(u) - ComposureUnawareLoss(u));
        }


        public int CritChance(int style, Unit target, GunTier tier = GunTier.Mid)
        {
            if (target == null || CritImmune(target)) return 0;
            return Weapons.CritPermille(Cfg, style - Composure(target), tier);
        }


        public int CritChance(WeaponSpec w, Unit target) { return CritChance(w != null ? w.Style : 0, target, Weapons.StyleTier(Cfg, w)); }





        internal int RollCrit(int permille, Unit shooter, Unit target, int shotIndex, bool sure = false)
        {
            if (target == null) return 100;
            if (sure) { if (CritImmune(target)) return 100; }
            else if (permille <= 0 || _crit == null || !_crit.Permille(permille)) return 100;
            bool you = shooter == null || shooter.IsAlly;
            if (you) Stats.Crits++; else if (target.IsAlly) Stats.CritsTaken++;
            Emit(EventType.Critical, you ? 0 : shooter.Id, target.Id, shotIndex, shooter != null ? shooter.Pos : target.Pos, target.Pos);
            return System.Math.Max(0, Cfg.CritDamagePct);
        }
    }
}
