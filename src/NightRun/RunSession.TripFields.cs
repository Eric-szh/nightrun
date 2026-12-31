using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{

    internal enum ClearAt
    {

        Arrive,

        ArriveLate,

        DepartEarly,

        Depart,

        Boxes,

        Ambush,

        Home,

        DropAlways,

        DropStale,
    }

    internal static partial class RunSession
    {






        internal static class TripFields
        {
#if !NR_RELEASE

            internal static string[][] Kept()
            {
                return new[]
                {
                    Row("到达时置真，结算、回店、丢下的步骤置假", nameof(Active)),
                    Row("可调数值，一趟里不变", nameof(Cfg)),
                    Row("读身上装备时（LoadCarried）自己先清", nameof(_caseEquipped), nameof(_caseNote), nameof(_caseWorn), nameof(_utilPrev)),
                    Row("到达时换新的；丢下时也不清：到达必定重掷，清成空开发面板会出错", nameof(_rng)),
                    Row("丢掉换来放不下的那一步清；到达时关缴获也清", nameof(_barterHeld)),
                    Row("进房挂回调、走到不打仗的一站时清零", nameof(_airDropped)),
                    Row("出发时重新算", nameof(_preview), nameof(_previewKey), nameof(_note), nameof(_luckEnded)),
                    Row("点“今晚不外出”时写，和 _refundTonight 一起看", nameof(_refundByQuota)),
                    Row("离店时记下的一份，回店后还要用；读了档就不是那一天了，丢下时清", nameof(_leftDay), nameof(_leftOutingDay), nameof(_leftVisits), nameof(_leftWent)),
                    Row("记的是哪条路线、哪个房间、哪局，换了自然对不上", nameof(_junkLaid), nameof(_prizeGiven), nameof(_toolsBattle)),
                    Row("进房后头一回看工具时写", nameof(_toolCasings), nameof(_toolCrowbar), nameof(_toolWire), nameof(_toolCutter), nameof(_toolLaser), nameof(_toolFabrics), nameof(_toolGrenades25), nameof(_toolKeys)),
                    Row("一次操作里先写后读，做完就没用", nameof(_bypassAmbush), nameof(_dangerOk), nameof(_openRemains), nameof(_resyncing), nameof(_trashInner), nameof(_aside), nameof(_useWhy), nameof(_lastLooseLine)),
                    Row("只加不减的编号，用来认过期的回调；丢下时也不清，归零会让旧回调对上", nameof(_corridorSeq), nameof(_looseToken), nameof(_careWatch), nameof(_counterMade)),
                    Row("画面用", nameof(_fadeStart), nameof(_packCard), nameof(_packMissPage), nameof(_packWin)),
                    Row("物品编号对名字，换存档也不变，丢下时也不清", nameof(_itemNames)),
                    Row("库存来的登记，收尾时清；丢下时由 ShelfRegistered 那一步清", nameof(_shelfRegistered)),
                    Row("结算结果，每次结算换新的", nameof(_end)),
                    Row("开发记录，只在开发版", nameof(_devMissing), nameof(_devRoomSeed), nameof(_drAmmo0), nameof(_drItems0), nameof(_etLast), nameof(_etLines), nameof(_etOn), nameof(_etPart), nameof(_etSum),
                        nameof(_rec), nameof(_recBattle), nameof(_rtLines), nameof(_rtOn), nameof(_rtSeq0)),
                    Row("自己有 Forget 的类，里面的由它管", nameof(RoomCapture), nameof(RoomGround), nameof(TakenItems)),
                };
            }

            private static string[] Row(params string[] whyThenNames) { return whyThenNames; }
#endif

            internal static void Clear(ClearAt when)
            {
                switch (when)
                {
                    case ClearAt.Arrive:
                        _trip = new TripState();
                        _loot.Clear(LootClear.NewTrip);
                        WindowPieces.Clear();
                        _rooms = new TripRooms();
                        RoomCapture.Forget();
                        _challengeNote = "";
                        _end.BountyHeads = 0;
                        _end.BountyPaid = 0;
                        _end.ThievesKilled = 0;
                        _end.CareGuns.Clear();
                        _devRoute = false;
                        RoomGround.Forget();
                        TakenItems.Forget();
                        return;
                    case ClearAt.ArriveLate:
                        _route = null;
                        _location = null;
                        _alert = 0;
                        return;
                    case ClearAt.DepartEarly:
                        _challengeNote = "";
                        _refundTonight = false;
                        return;
                    case ClearAt.Depart:
                        _exitUsed = -1;
                        _exitRoute = null;
                        _devRoute = false;
                        return;
                    case ClearAt.Boxes:
                        _boxes = new TripBoxes();
                        _backpackMarked.Clear();
                        return;
                    case ClearAt.Ambush:
                        _move = new TripMove();
                        return;
                    case ClearAt.Home:
                        _lootBox = 0;
                        return;
                    case ClearAt.DropAlways:
                        _refundTonight = false;
                        _refundByQuota = false;
                        _awaitLeave = false;

                        _backpackMarked.Clear();
                        Drugs.ForgetScans();
                        Provisions.ForgetTests();
                        HomeReturn.ShutReturnGate();
                        ReturnLedger.Forget();
                        return;
                    case ClearAt.DropStale:

                        Clear(ClearAt.Arrive);
                        Clear(ClearAt.ArriveLate);
                        Clear(ClearAt.Depart);
                        Clear(ClearAt.Boxes);
                        Clear(ClearAt.Home);
                        _end = new EndResult();
                        _carried = null;
                        _state = null;
                        _note = "";
                        _rubbleNode = null;
                        _rubbleEdge = null;
                        _ammoHand = -1;
                        _armorItems = new GameItem[0]; _armorBefore = new int[0];
                        _openRemains = false;
                        _luckEnded = false;
                        _barterHeld.Clear();
                        _preview = null;
                        _previewKey = null;
                        _leftDay = -1;
                        _leftOutingDay = 0;
                        _leftVisits = 1;
                        _leftWent = false;
                        _caseEquipped = false;
                        _caseNote = "";
                        _caseWorn.Clear();
                        _utilPrev.Clear();
                        _trashInner.Clear();
                        _aside.Clear();
                        _dangerOk = -1;
                        _packCard = null;
                        _packWin = null;
                        _packMissPage = 0;
                        _toolsBattle = null;
                        _junkLaid.Clear();
                        _prizeGiven.Clear();

                        RoomCapture.Guns.Clear();
                        RoomCapture.Rest = false;
                        RoomCapture.Quiet = false;
                        RoomCapture.Line = null;
                        RoomCapture.GateAfter = -1;
                        RoomCapture.GateRoute = null;
                        DevAfterArrive = null;
                        return;
                    default: throw new ArgumentOutOfRangeException("when", when, "没写这个时刻清什么");
                }
            }
        }
    }
}
