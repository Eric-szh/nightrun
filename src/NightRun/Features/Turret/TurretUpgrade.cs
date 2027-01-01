using System;
using System.Collections.Generic;
using NightRun.Rules;
using NightRunBuiltIn;

namespace NightRun
{




    internal static class TurretUpgrade
    {



        private static bool UpgradeSmall(GameItem part, GameItem dragged)
        {
            TurretPart p = TurretItem.Read(part);
            if (RunSession.Active || p == null || p.Level >= p.Def.MaxLevel) return false;
            DragRules.UseOne(dragged);
            int level = p.Level + 1;
            TurretItem.SetTag(part, TurretItem.LevelTag, level);

            int now = p.Now, max = p.Max;
            p.Level = level;
            if (p.Dur > 0) TurretItem.SetTag(part, TurretItem.DurTag, now + p.Max - max);
            MachineSound.Ratchet();
            Toast.Show(Loc.T("nightrun.arm.upgraded", DragRules.Name(part) + " " + level + "/" + p.Def.MaxLevel), false);
            ProbeLog.Line("[炮塔升级] " + p.Def.Id + " 升到 " + level + "/" + p.Def.MaxLevel);
            ProbeLog.Flush();
            return true;
        }


        internal static void Tip(TipSink b, GameItem item)
        {
            TurretPart p = TurretItem.Read(item);
            if (p == null || RunSession.Active || RunSession.Fighting) return;
            string hint = null;
            if (p.Def.Nodes != null)
            {
                for (int i = 0; i < p.Def.Nodes.Length; i++) if (p.NodeLevel(i) < p.Def.Nodes[i].Max) hint = Loc.T("nightrun.turret.up_graph");
            }
            else if (p.Level < p.Def.MaxLevel)
            {
                if (p.Def.LevelLine != null) GameBridge.TipLine(b, ModText.Of(p.Def.Source, p.Def.LevelLine), true);
                hint = Loc.T("nightrun.turret.up_small");
            }
            if (hint != null) b.AddLine(hint, color: RenderHandler.ColorPalette.LightBlue, keep: true, home: true);
        }




        internal sealed class SmallRule : DragRule
        {
            public override string Tag { get { return "升炮塔小件"; } }
            public override bool IsDragged(GameItem d) { return GameBridge.MaterialId(d) == Electronics.Common; }
            public override bool IsTarget(GameItem t) { TurretPartDef d = TurretItem.PartOf(t); return d != null && d.MaxLevel > 0; }
            public override bool Can(GameItem d, GameItem t) { return !RunSession.Active && TurretItem.Read(t).Level < TurretItem.PartOf(t).MaxLevel; }
            public override bool Do(GameItem d, GameItem t) { return UpgradeSmall(t, d); }
            public override string Why(GameItem d, GameItem t) { return RunSession.Active ? "夜行途中" : "已经升满"; }
            public override string Refusal(GameItem d, GameItem t)
            {
                return RunSession.Active ? Loc.T("nightrun.turret.upgrade_shop") : Loc.T("nightrun.turret.level_full", DragRules.Name(t));
            }
        }
    }
}
