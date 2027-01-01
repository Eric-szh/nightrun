using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal static partial class BattleView
    {
        private static bool Do(BattleAction a, string failHint)
        {
            Battle _b = PlayScreen.Truth;
            if (_b == null || _b.IsOver || _playing) return false;
            ProbeLog.Try("槽里的电池变了就重读", () => RunSession.ResyncHandCells());
            ProbeLog.Try("友方物品对账", () => AllyGear.Pull("动手前"));
            CloseMenu();
            ClearPending(!DropsTarget(a));


            bool own = Mine(a).ActorId == Battle.HeroId;
            WeaponSpec reloading = own && a.Type == ActionType.Reload ? _b.WeaponInHand(a.Hand) : null;
            HeldItem reloadHeld = reloading != null && a.Hand >= 0 && a.Hand < _b.MyHandCount ? _b.MyHand(a.Hand) : null;
            int loadedBefore = reloadHeld != null ? reloadHeld.Loaded : 0;
            AmmoKind kindBefore = reloadHeld != null ? reloadHeld.Rounds : AmmoKind.Standard;

            int cellAt = reloading != null && reloading.EatsCells ? EnergyCells.Choose(_b.MyCells, reloadHeld, a.PickCell, a.CellType) : -1;

            string noRoom = cellAt >= 0 ? GameBridge.CellNoRoom(_carried, a.Hand, cellAt) : null;
            if (noRoom != null) { _hint = noRoom; Refresh(false); return false; }
            List<string> logBefore = a.Type == ActionType.Move ? new List<string>(_log) : null;

            Dictionary<int, int> ammoBefore = reloading != null && reloading.IsGun ? _b.MyAmmoCopy() : null;
            NoteLockResume(_b, a);

            if (a.Type == ActionType.EndTurn || a.Type == ActionType.Leave || a.Type == ActionType.Shed) ProbeLog.Try("收起箱子窗口", () => { LootWindow.Close(); LockWindow.Close(); });

            if ((a.Type == ActionType.Leave || a.Type == ActionType.Shed) && BattleTalks.Waiting(_b)) { Refresh(false); return false; }
            RememberDrawnWalk(a);
            PlayScreen.Begin();
            bool ok = RecApply(a);
            if (!ok) ProbeLog.Try("记判定不成立", () => LogJudgeFail(a));
            ProbeLog.Try("友方物品写回", () => AllyGear.Push("动手后"));
            ProbeLog.Try("打出来的弹壳放进包", () => RunSession.CollectCasings(_b));
            if (ok && own && a.Type == ActionType.PowerShock) ProbeLog.Try("大功率电击扣电", () => GameBridge.SettleEnergy(_carried, a.Hand, _b.MyHand(a.Hand)));
            string cellNote = null;
            _undoLog = ok && _b.CanUndoMove ? logBefore : null;
            if (ok && reloading != null && reloading.EatsCells)
            {

                HeldItem h = _b.MyHand(a.Hand);
                GameBridge.SwapOldNote = null;
                ProbeLog.Try("换电池", () => GameBridge.SwapCellItem(_carried, a.Hand, loadedBefore, h, cellAt));

                cellNote = GameBridge.SwapOldNote;
            }
            else if (ok && reloading != null && reloading.IsGun)
            {

                HeldItem h = _b.MyHand(a.Hand);
                int key = AmmoKeys.Key(reloading.Caliber, h != null ? h.Rounds : AmmoKind.Standard), before, after;
                ammoBefore.TryGetValue(key, out before);
                after = _b.MyAmmoAt(key);
                int used = before - after - _b.Guns.Pockets.OwesRounds(key);
                ProbeLog.Try("扣掉作者的函数用掉的物品", BeforePlay);
                ProbeLog.Try("扣弹药", () => GameBridge.ConsumeAmmo(_carried, key, used));

                if (h != null && h.Rounds != kindBefore && loadedBefore > 0)
                    ProbeLog.Try("换下的子弹放回", () => cellNote = GameBridge.ReturnRounds(_carried, AmmoKeys.Key(reloading.Caliber, kindBefore), loadedBefore, RunSession.DropRounds));
            }
            _hint = ok ? "" : failHint;
            if (!ok) NoApIfRefused(a);
            try { StartPlayback(); } catch { PlayScreen.End(); throw; }
            if (cellNote != null) LogLine(cellNote);
            if (!_playing)
            {
                HoldForFoes();
                Refresh(ok);
                ReportEnd();
            }
            return ok;
        }


        private static void ReportEnd()
        {
            if (_b == null || PlayScreen.Fighting || _endedReported) return;
            _endedReported = true;
            Action ended = _onEnded;
            if (ended != null) ended();
        }
    }
}
