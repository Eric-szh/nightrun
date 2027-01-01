namespace NightRun
{
    internal static partial class GameBridge
    {





        internal static GameItem Honest(GameItem item)
        {
            if (item == null || !ModSettings.NoFakes) return item;
            ProbeLog.Try("真假一眼可辨", () =>
            {
                Unfake(item);
                foreach (GameItem child in item.FindAllChildItems()) Unfake(child);
            });
            return item;
        }

        private static void Unfake(GameItem item)
        {
            if (item.itemFeatures == null) return;
            foreach (ItemFeature f in item.itemFeatures)
            {
                if (!f.useCondition || f.IsExposed() || f.fakeCondition == null || f.realCondition == null) continue;
                if (f.fakeCondition.identifier == f.realCondition.identifier) continue;
                string claimed = f.fakeCondition.identifier;
                f.realCondition.ExecuteOnActivateAction(item);
                f.SetConditions(f.realCondition, f.realCondition);
                f.isFeatureMatch = true;
                ProbeLog.Line("[真假可辨] " + item.identifier + "：标着 " + claimed + "，改成实际的 " + f.realCondition.identifier + "　" + item.name + "　单价 " + item.unitValue);
            }
        }
    }
}
