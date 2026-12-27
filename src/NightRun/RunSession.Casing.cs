using NightRun.Rules;

namespace NightRun
{

    internal static partial class RunSession
    {

        internal static void UseCasing()
        {
            if (RoomSettling) { BattleView.RefuseSettling(ItemKind.Casing, ItemKinds.Name(ItemKind.Casing)); return; }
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
            if (_carried == null) return;
            int n = GameBridge.CountCasings();
            bool room = Fighting && _battle.Hero.Items[(int)ItemKind.Casing] != n;
            if (room) RecMark("弹壳");
            _carried.Book.SetCasings(n, room ? _battle : null);
            if (room) RecFlush();
        }


        internal static void CollectCasings(Battle b)
        {
            if (b == null || !Active) return;
            if (b.EjectedCasings <= 0) return;
            int outside = GameBridge.GainCasings(b.TakeEjectedByCaliber());
            RecMark("弹壳");
            _carried.Book.SetCasings(GameBridge.CountCasings(), b);
            RecFlush();
            if (outside > 0) BattleView.CasingsOutside(outside);
        }
    }
}
