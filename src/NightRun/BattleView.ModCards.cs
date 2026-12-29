using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;

namespace NightRun
{

    internal static partial class BattleView
    {

        private static string ModCardIcon(CardDef c) { return ModCards.Of(c.Kind).Aim == CardAim.Ring ? "nr_icon_stab" : "nr_icon_junk"; }

        private static void ModCardEffects(CardDef c, List<string> f)
        {
            ModCard m = ModCards.Of(c.Kind);
            if (m == null) return;
            f.Add(Loc.T(m.DescKey));
            if (m.Pain > 0) f.Add(Loc.T("nightrun.card.fx_ache", m.Pain));
            if (m.Leave != null) f.Add(Loc.TN("nightrun.card.fx_leave", m.Leave.Rounds, PoolName(m), PoolHurts(m.Leave.Damage, m.Leave.Pain), m.Leave.Rounds));
        }

        private static string PoolName(ModCard m) { return m != null && m.Leave != null ? Loc.T(m.Leave.NameKey) : ""; }

        private static string PoolHurts(int damage, int pain)
        {
            var l = new List<string>();
            if (damage > 0) l.Add(Loc.T("nightrun.card.pool_hp", damage));
            if (pain > 0) l.Add(Loc.T("nightrun.card.pool_pain", pain));
            return Join(l);
        }


        private static string PoolInfo(Pos c)
        {
            PoolsState.Pool? on = PoolsState.On(_b, c);
            if (on == null) return null;
            PoolsState.Pool p = on.Value;
            if (p.Damage <= 0 && p.Pain <= 0) return "<b>" + GroundName(p) + "</b>" + (p.Left > 0 ? "\n" + Loc.TN("nightrun.battle.tip_thing_left", p.Left, p.Left) : "");

            return p.Left > 0 ? Loc.TN("nightrun.battle.tip_pool", p.Left, GroundName(p), PoolHurts(p.Damage, p.Pain), p.Left) : Loc.T("nightrun.battle.tip_pool_stays", GroundName(p), PoolHurts(p.Damage, p.Pain));
        }


        private static string GroundName(PoolsState.Pool p) { return p.KindId == null ? PoolName(ModCards.ById(p.Card)) : GroundKindName(p.KindId); }


        private static int GroundColor(PoolsState.Pool p)
        {
            if (p.KindId != null) return p.Kind.Color >= 0 ? p.Kind.Color : 0x7FBF3F;
            ModCard m = ModCards.ById(p.Card);
            return m != null && m.Leave != null ? m.Leave.Color : 0x7FBF3F;
        }


        private static Dictionary<Pos, Color> PoolTints()
        {
            var d = new Dictionary<Pos, Color>();
            foreach (PoolsState.Pool p in PoolsState.All(_b))
            {
                if (p.Kind.Form != GroundForm.Patch) continue;
                if (p.KindId != null && p.Kind.Color < 0 && p.Kind.Picture != null) continue;
                int rgb = GroundColor(p);
                d[p.Pos] = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, p.Left == 1 ? 0.36f : 0.50f);
            }
            return d;
        }


        private static Color PoolOver(Color under, Color pool)
        {
            float a = pool.a + under.a * (1f - pool.a);
            Color c = (pool * pool.a + under * under.a * (1f - pool.a)) / a;
            c.a = a;
            return c;
        }
    }
}
