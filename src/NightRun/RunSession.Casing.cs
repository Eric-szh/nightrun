using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static void UseCasing()
        {
            if (_battle != null && !_battle.IsOver)
            {
                ProbeLog.Try("双击时重数弹壳", SyncCasings);
                bool began = BattleView.BeginThrow(ItemKind.Casing, () =>
                {
                    GameBridge.ConsumeCasings(Cfg.CasingPerThrow);
                    SyncCasings();
                });
                ProbeLog.Line("[弹壳] 双击：" + (began ? "选落点" : "没进入投掷"));
            }
            else if (_route != null)
            {
                _note = Loc.T("nightrun.run.room_only", ItemKinds.Name(ItemKind.Casing));
                ShowRoute();
            }
        }


        internal static void SyncCasings()
        {
            int n = GameBridge.CountCasings(), k = (int)ItemKind.Casing;
            if (_state != null) _state.Items[k] = n;
            if (_battle == null || _battle.IsOver || _battle.Player.Items[k] == n) return;
            RecMark("弹壳");
            _battle.Player.Items[k] = n;
            RecFlush();
        }


        internal static void CollectCasings(Battle b)
        {
            if (b == null || !Active) return;
            if (b.EjectedCasings <= 0) return;
            int outside = GameBridge.GainCasings(b.TakeEjectedByCaliber());
            int have = GameBridge.CountCasings(), k = (int)ItemKind.Casing;
            RecMark("弹壳");
            b.Player.Items[k] = have;
            RecFlush();
            if (_state != null) _state.Items[k] = have;
            if (outside > 0) BattleView.CasingsOutside(outside);
        }
    }
}
