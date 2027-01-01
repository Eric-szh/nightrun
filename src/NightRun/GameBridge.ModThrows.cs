using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class GameBridge
    {
        private const string ThrowTag = "nightrun.throw";
        private static readonly HashSet<string> _throwRefused = new HashSet<string>();


        internal static bool ModThrow(GameItem item, out ItemKind kind)
        {
            kind = ItemKind.BasicBandage;
            if (item == null || !item.IsTag(ThrowTag)) return false;
            string id = item.identifier;
            ThrowableDef def = Throwables.ByItemId(id);
            if (def == null)
            {
                if (_throwRefused.Contains(id) || IsGunItem(item) || IsMeleeItem(item)) return false;
                var spec = new ModThrowSpec
                {
                    Effect = StrTag(item, ThrowTag),
                    Damage = IntTag(item, "nightrun.throw_damage"),
                    Range = IntTag(item, "nightrun.throw_range"),
                    Radius = IntTag(item, "nightrun.throw_radius"),
                    Rounds = IntTag(item, "nightrun.throw_rounds"),
                    Ap = IntTag(item, "nightrun.throw_ap"),
                    Stamina = IntTag(item, "nightrun.throw_stamina"),
                };
                var notes = new List<string>();
                def = Throwables.Register(id, item.name, spec, notes);
                foreach (string n in notes) ProbeLog.Line("[投掷物] " + id + "：" + n);
                if (def == null) { _throwRefused.Add(id); return false; }
                ProbeLog.Line("[投掷物] 认到别的 mod 的 " + id + "（" + item.name + "）：" + spec.Effect + "，扔 " + (def.Range > 0 ? def.Range.ToString() : "默认")
                    + " 格，半径 " + def.Radius + "，回合 " + def.Rounds + "，行动点 " + def.Ap + "，体力 " + def.Stamina + "，伤害 " + def.Damage);
            }
            if (ItemKinds.ModThrowSlot(def.Kind) < 0) return false;
            kind = def.Kind;
            return true;
        }


        private static void ModThrowTip(TipSink b, ThrowableDef d, RulesConfig cfg)
        {
            string area = Loc.T(d.Radius == 0 ? "nightrun.tip.area_cell" : d.Radius == 1 ? "nightrun.tip.area_3" : "nightrun.tip.area_5");
            b.AddLine(d.Blasts ? Loc.T("nightrun.tip.blast_head", area)
                    : d.Stuns ? Loc.T("nightrun.tip.mod_flash_head", area)
                    : d.Smokes ? Loc.T("nightrun.tip.mod_smoke_head", area)
                    : Loc.T("nightrun.tip.junk_head"));
            TipLine(b, Loc.T("nightrun.tip.throw_cost", d.ApOf(cfg), d.RangeOf(cfg)));
            if (d.Stamina > 0) TipLine(b, Loc.T("nightrun.tip.throw_stamina", d.Stamina));
            if (d.Blasts)
            {
                TipLine(b, Loc.T("nightrun.tip.blast_damage", d.Damage));
                if (d.Radius > 0) TipNote(b, Loc.T("nightrun.tip.blast_falloff"));
                TipNote(b, Loc.T("nightrun.tip.blast_noise"));
            }
            else if (d.Stuns)
            {
                int turns = d.StunTurnsOf(cfg);
                TipLine(b, turns == 1 ? Loc.T("nightrun.tip.flash_stun_one") : Loc.T("nightrun.tip.flash_stun", turns));
                TipNote(b, Loc.T("nightrun.tip.flash_noise", cfg.NoiseRadius(cfg.FlashNoise)));
            }
            else if (d.Smokes)
            {
                int rounds = d.SmokeRoundsOf(cfg);
                TipLine(b, Loc.TN("nightrun.tip.smoke_rounds", rounds, rounds));
                TipNote(b, Loc.T("nightrun.tip.smoke_note"));
                TipNote(b, Loc.T("nightrun.tip.smoke_seen", AlertTip(AlertSource.Smoke, cfg.SmokeSeenLo), AlertTip(AlertSource.Smoke, cfg.SmokeSeenHi)));
            }
            else
            {
                TipLine(b, Loc.T("nightrun.tip.junk_who", cfg.JunkHearRadius));
                TipNote(b, Loc.T("nightrun.tip.junk_alert", AlertTip(AlertSource.Junk, cfg.JunkAlertLo), AlertTip(AlertSource.Junk, cfg.JunkAlertHi)));
            }
        }

        private static int? IntTag(GameItem item, string tag)
        {
            return item.IsTag(tag) ? Tag(item, tag) : (int?)null;
        }
    }
}
