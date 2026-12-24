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
            return Loc.TN("nightrun.battle.tip_pool", p.Left, PoolName(ModCards.ById(p.Card)), PoolHurts(p.Damage, p.Pain), p.Left);
        }


        private static Dictionary<Pos, Color> PoolTints()
        {
            var d = new Dictionary<Pos, Color>();
            foreach (PoolsState.Pool p in PoolsState.All(_b))
            {
                ModCard m = ModCards.ById(p.Card);
                int rgb = m != null && m.Leave != null ? m.Leave.Color : 0x7FBF3F;
                d[p.Pos] = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, p.Left > 1 ? 0.50f : 0.36f);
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
