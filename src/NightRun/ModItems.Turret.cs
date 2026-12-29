using NightRun.Rules;

namespace NightRun
{

    internal static partial class ModItems
    {
        private static void RegisterTurret(ModItemDirectory dir)
        {
            TurretItem.Hook();
            Add(dir, TurretParts.TurretId, TurretItem.Make);
            foreach (TurretPartDef d in TurretItem.OwnParts) { TurretPartDef part = d; Add(dir, part.Id, () => TurretItem.MakePart(part)); }
        }
    }
}
