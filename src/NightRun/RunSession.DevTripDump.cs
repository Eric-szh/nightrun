



































































































































































































































































#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Globalization;
using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {

        internal static List<string> DevTripDump()
        {
            var o = new List<string>();
            try { o.Add("Active=" + Active.ToString()); } catch (Exception e) { o.Add("Active=读不了 " + e.GetType().Name); }
            try { o.Add("DevAfterArrive=" + (DevAfterArrive == null ? "空" : "有")); } catch (Exception e) { o.Add("DevAfterArrive=读不了 " + e.GetType().Name); }
            try { o.Add("DevAfterBattleBuilt=" + (DevAfterBattleBuilt == null ? "空" : "有")); } catch (Exception e) { o.Add("DevAfterBattleBuilt=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushEndKey=" + TddS(DevAmbushEndKey)); } catch (Exception e) { o.Add("DevAmbushEndKey=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushEndNote=" + TddS(DevAmbushEndNote)); } catch (Exception e) { o.Add("DevAmbushEndNote=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushHold=" + DevAmbushHold.ToString()); } catch (Exception e) { o.Add("DevAmbushHold=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushLast=" + TddS(DevAmbushLast)); } catch (Exception e) { o.Add("DevAmbushLast=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushNext=" + (DevAmbushNext.HasValue ? DevAmbushNext.Value.ToString() : "空")); } catch (Exception e) { o.Add("DevAmbushNext=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushOff=" + (DevAmbushOff.HasValue ? DevAmbushOff.Value.ToString() : "空")); } catch (Exception e) { o.Add("DevAmbushOff=读不了 " + e.GetType().Name); }
            try { o.Add("DevAmbushPack=" + (DevAmbushPack.HasValue ? DevAmbushPack.Value.ToString(CultureInfo.InvariantCulture) : "空")); } catch (Exception e) { o.Add("DevAmbushPack=读不了 " + e.GetType().Name); }
            try { o.Add("DevBarterGroundFull=" + DevBarterGroundFull.ToString()); } catch (Exception e) { o.Add("DevBarterGroundFull=读不了 " + e.GetType().Name); }
            try { o.Add("DevBigForceRoll=" + DevBigForceRoll.ToString()); } catch (Exception e) { o.Add("DevBigForceRoll=读不了 " + e.GetType().Name); }
            try { o.Add("DevBigLastLost=" + TddSeq(DevBigLastLost, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevBigLastLost=读不了 " + e.GetType().Name); }
            try { o.Add("DevBigLossPct=" + DevBigLossPct.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevBigLossPct=读不了 " + e.GetType().Name); }
            try { o.Add("DevBountyShown=" + TddS(DevBountyShown)); } catch (Exception e) { o.Add("DevBountyShown=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureCount=" + DevCaptureCount.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevCaptureCount=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureFallback=" + DevCaptureFallback.ToString()); } catch (Exception e) { o.Add("DevCaptureFallback=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureGrounded=" + DevCaptureGrounded.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevCaptureGrounded=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureItems=" + TddSeq(DevCaptureItems, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("DevCaptureItems=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureLost=" + DevCaptureLost.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevCaptureLost=读不了 " + e.GetType().Name); }
            try { o.Add("DevCaptureTooBig=" + DevCaptureTooBig.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevCaptureTooBig=读不了 " + e.GetType().Name); }
            try { o.Add("DevCareFire=" + (DevCareFire == null ? "空" : "有")); } catch (Exception e) { o.Add("DevCareFire=读不了 " + e.GetType().Name); }
            try { o.Add("DevCarePad=" + DevCarePad.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevCarePad=读不了 " + e.GetType().Name); }
            try { o.Add("DevCareShown=" + TddSeq(DevCareShown, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevCareShown=读不了 " + e.GetType().Name); }
            try { o.Add("DevChaseLast=" + TddS(DevChaseLast)); } catch (Exception e) { o.Add("DevChaseLast=读不了 " + e.GetType().Name); }
            try { o.Add("DevCorridorIndex=" + (DevCorridorIndex.HasValue ? DevCorridorIndex.Value.ToString(CultureInfo.InvariantCulture) : "空")); } catch (Exception e) { o.Add("DevCorridorIndex=读不了 " + e.GetType().Name); }
            try { o.Add("DevCratesSpawned=" + TddSeq(DevCratesSpawned, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevCratesSpawned=读不了 " + e.GetType().Name); }
            try { o.Add("DevCutterOverride=" + (DevCutterOverride.HasValue ? DevCutterOverride.Value.ToString() : "空")); } catch (Exception e) { o.Add("DevCutterOverride=读不了 " + e.GetType().Name); }
            try { o.Add("DevDenSeen=" + (DevDenSeen.HasValue ? DevDenSeen.Value.ToString() : "空")); } catch (Exception e) { o.Add("DevDenSeen=读不了 " + e.GetType().Name); }
            try { o.Add("DevDenSupplies=" + DevDenSupplies.ToString()); } catch (Exception e) { o.Add("DevDenSupplies=读不了 " + e.GetType().Name); }
            try { o.Add("DevFailAt=" + TddSeq(DevFailAt, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevFailAt=读不了 " + e.GetType().Name); }
            try { o.Add("DevFailCaptureOnce=" + DevFailCaptureOnce.ToString()); } catch (Exception e) { o.Add("DevFailCaptureOnce=读不了 " + e.GetType().Name); }
            try { o.Add("DevFailOn=" + DevInspect.EtName(DevFailOn)); } catch (Exception e) { o.Add("DevFailOn=读不了 " + e.GetType().Name); }
            try { o.Add("DevForceDenBackpack=" + DevForceDenBackpack.ToString()); } catch (Exception e) { o.Add("DevForceDenBackpack=读不了 " + e.GetType().Name); }
            try { o.Add("DevForceDenSatchel=" + DevForceDenSatchel.ToString()); } catch (Exception e) { o.Add("DevForceDenSatchel=读不了 " + e.GetType().Name); }
            try { o.Add("DevGroundLastLost=" + TddSeq(DevGroundLastLost, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevGroundLastLost=读不了 " + e.GetType().Name); }
            try { o.Add("DevGroundLoseOnly=" + TddSeq(DevGroundLoseOnly, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("DevGroundLoseOnly=读不了 " + e.GetType().Name); }
            try { o.Add("DevGroundLossPct=" + DevGroundLossPct.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevGroundLossPct=读不了 " + e.GetType().Name); }
            try { o.Add("DevHoldNote=" + TddS(DevHoldNote)); } catch (Exception e) { o.Add("DevHoldNote=读不了 " + e.GetType().Name); }
            try { o.Add("DevJunkLaid=" + TddSeq(DevJunkLaid, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevJunkLaid=读不了 " + e.GetType().Name); }
            try { o.Add("DevKeepSite=" + DevKeepSite.ToString()); } catch (Exception e) { o.Add("DevKeepSite=读不了 " + e.GetType().Name); }
            try { o.Add("DevLastBarter=" + TddS(DevLastBarter)); } catch (Exception e) { o.Add("DevLastBarter=读不了 " + e.GetType().Name); }
            try { o.Add("DevLastConfirm=" + TddS(DevLastConfirm)); } catch (Exception e) { o.Add("DevLastConfirm=读不了 " + e.GetType().Name); }
            try { o.Add("DevLastLoot=" + TddSeq(DevLastLoot, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevLastLoot=读不了 " + e.GetType().Name); }
            try { o.Add("DevLastNotify=" + TddS(DevLastNotify)); } catch (Exception e) { o.Add("DevLastNotify=读不了 " + e.GetType().Name); }
            try { o.Add("DevLooseHold=" + DevLooseHold.ToString()); } catch (Exception e) { o.Add("DevLooseHold=读不了 " + e.GetType().Name); }
            try { o.Add("DevNextPlacement=" + (DevNextPlacement == null ? "空" : "有")); } catch (Exception e) { o.Add("DevNextPlacement=读不了 " + e.GetType().Name); }
            try { o.Add("DevPackMissing=" + TddSeq(DevPackMissing, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevPackMissing=读不了 " + e.GetType().Name); }
            try { o.Add("DevPrizeRoll=" + DevPrizeRoll.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("DevPrizeRoll=读不了 " + e.GetType().Name); }
            try { o.Add("DevRealKeys=" + DevRealKeys.ToString()); } catch (Exception e) { o.Add("DevRealKeys=读不了 " + e.GetType().Name); }
            try { o.Add("DevRemains=" + DevRemains.ToString()); } catch (Exception e) { o.Add("DevRemains=读不了 " + e.GetType().Name); }
            try { o.Add("DevSiteAlerted=" + DevSiteAlerted.ToString()); } catch (Exception e) { o.Add("DevSiteAlerted=读不了 " + e.GetType().Name); }
            try { o.Add("DevStrandExpected=" + DevStrandExpected.ToString()); } catch (Exception e) { o.Add("DevStrandExpected=读不了 " + e.GetType().Name); }
            try { o.Add("DevTargets=" + TddSeq(DevTargets, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("DevTargets=读不了 " + e.GetType().Name); }
            try { o.Add("RemainsArt=" + (RemainsTrip.Of(_route) == null ? 1 : RemainsTrip.Of(_route).Art).ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("RemainsArt=读不了 " + e.GetType().Name); }
            try { o.Add("RoomCapture.DroppedFound=" + RoomCapture.DroppedFound.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("RoomCapture.DroppedFound=读不了 " + e.GetType().Name); }
            try { o.Add("RoomCapture.From=" + (RoomCapture.From == null ? "空" : "有")); } catch (Exception e) { o.Add("RoomCapture.From=读不了 " + e.GetType().Name); }
            try { o.Add("_airDropped=" + _airDropped.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_airDropped=读不了 " + e.GetType().Name); }
            try { o.Add("_alert=" + _alert.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_alert=读不了 " + e.GetType().Name); }
            try { o.Add("_alertLocked=" + _trip.AlertLocked.ToString()); } catch (Exception e) { o.Add("_alertLocked=读不了 " + e.GetType().Name); }
            try { o.Add("_amb=" + (_move.Amb == null ? "空" : "有")); } catch (Exception e) { o.Add("_amb=读不了 " + e.GetType().Name); }
            try { o.Add("_ammoHand=" + _ammoHand.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_ammoHand=读不了 " + e.GetType().Name); }
            try { o.Add("_armorBefore=" + TddSeq(_armorBefore, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_armorBefore=读不了 " + e.GetType().Name); }
            try { o.Add("_armorItems=" + TddSeq(_armorItems, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_armorItems=读不了 " + e.GetType().Name); }
            try { o.Add("_aside=" + TddSeq(_aside, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_aside=读不了 " + e.GetType().Name); }
            try { o.Add("_awaitLeave=" + _awaitLeave.ToString()); } catch (Exception e) { o.Add("_awaitLeave=读不了 " + e.GetType().Name); }
            try { o.Add("_backpackMarked=" + TddMap(_backpackMarked, tdE0 => DevInspect.EtName(tdE0), tdV0 => TddS(tdV0))); } catch (Exception e) { o.Add("_backpackMarked=读不了 " + e.GetType().Name); }
            try { o.Add("_barterHeld=" + TddSeq(_barterHeld, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_barterHeld=读不了 " + e.GetType().Name); }
            try { o.Add("_battle=" + (_rooms.Battle == null ? "空" : "有")); } catch (Exception e) { o.Add("_battle=读不了 " + e.GetType().Name); }
            try { o.Add("_bigDrops=" + TddMap(RoomGround.BigDrops, tdE0 => DevInspect.EtName(tdE0), null)); } catch (Exception e) { o.Add("_bigDrops=读不了 " + e.GetType().Name); }
            try { o.Add("_bigEntering=" + RoomGround.BigEntering.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_bigEntering=读不了 " + e.GetType().Name); }
            try { o.Add("_bigHere=" + TddSeq(RoomGround.BigHere, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_bigHere=读不了 " + e.GetType().Name); }
            try { o.Add("_bigLeft=" + (RoomGround.BigLeft == null ? "空" : TddSeq(RoomGround.BigLeft.All(), tdE0 => DevInspect.EtName(tdE0)))); } catch (Exception e) { o.Add("_bigLeft=读不了 " + e.GetType().Name); }
            try { o.Add("_boardNeedsNote=" + TddS(_trip.BoardNeedsNote)); } catch (Exception e) { o.Add("_boardNeedsNote=读不了 " + e.GetType().Name); }
            try { o.Add("_bountyEach=" + _end.BountyEach.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_bountyEach=读不了 " + e.GetType().Name); }
            try { o.Add("_bountyHeads=" + _end.BountyHeads.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_bountyHeads=读不了 " + e.GetType().Name); }
            try { o.Add("_bountyPaid=" + _end.BountyPaid.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_bountyPaid=读不了 " + e.GetType().Name); }
            try { o.Add("_boxesOpened=" + TddSeq(_boxes.BoxesOpened, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("_boxesOpened=读不了 " + e.GetType().Name); }
            try { o.Add("_boxesTakenTonight=" + (_trip.LootPlan == null ? "0 件" : TddSeq(_trip.LootPlan.Report.TonightBoxes, tdE0 => TddS(tdE0)))); } catch (Exception e) { o.Add("_boxesTakenTonight=读不了 " + e.GetType().Name); }
            try { o.Add("_boxesUnlucky=" + (_trip.LootPlan == null ? "0 件" : TddSeq(_trip.LootPlan.Report.UnluckyBoxes, tdE0 => TddS(tdE0)))); } catch (Exception e) { o.Add("_boxesUnlucky=读不了 " + e.GetType().Name); }
            try { o.Add("_bypassAmbush=" + _bypassAmbush.ToString()); } catch (Exception e) { o.Add("_bypassAmbush=读不了 " + e.GetType().Name); }
            try { o.Add("_captureGuns=" + TddMap(RoomCapture.Guns, tdE0 => DevInspect.EtName(tdE0), null)); } catch (Exception e) { o.Add("_captureGuns=读不了 " + e.GetType().Name); }
            try { o.Add("_captureLine=" + TddS(RoomCapture.Line)); } catch (Exception e) { o.Add("_captureLine=读不了 " + e.GetType().Name); }
            try { o.Add("_captureOwn=" + TddSeq(RoomCapture.Own, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_captureOwn=读不了 " + e.GetType().Name); }
            try { o.Add("_captureQuiet=" + RoomCapture.Quiet.ToString()); } catch (Exception e) { o.Add("_captureQuiet=读不了 " + e.GetType().Name); }
            try { o.Add("_captureRest=" + RoomCapture.Rest.ToString()); } catch (Exception e) { o.Add("_captureRest=读不了 " + e.GetType().Name); }
            try { o.Add("_careGuns=" + TddCount(_end.CareGuns)); } catch (Exception e) { o.Add("_careGuns=读不了 " + e.GetType().Name); }
            try { o.Add("_careWatch=" + _careWatch.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_careWatch=读不了 " + e.GetType().Name); }
            try { o.Add("_carried=" + (_carried == null ? "空" : "有")); } catch (Exception e) { o.Add("_carried=读不了 " + e.GetType().Name); }
            try { o.Add("_caseEquipped=" + _caseEquipped.ToString()); } catch (Exception e) { o.Add("_caseEquipped=读不了 " + e.GetType().Name); }
            try { o.Add("_caseNote=" + TddS(_caseNote)); } catch (Exception e) { o.Add("_caseNote=读不了 " + e.GetType().Name); }
            try { o.Add("_caseWorn=" + TddSeq(_caseWorn, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_caseWorn=读不了 " + e.GetType().Name); }
            try { o.Add("_challengeNote=" + TddS(_challengeNote)); } catch (Exception e) { o.Add("_challengeNote=读不了 " + e.GetType().Name); }
            try { o.Add("_chaseFight=" + (GateTrip.Of(_route) == null || GateTrip.Of(_route).Fight == null ? "空" : "有")); } catch (Exception e) { o.Add("_chaseFight=读不了 " + e.GetType().Name); }
            try { o.Add("_corridorSeq=" + _corridorSeq.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_corridorSeq=读不了 " + e.GetType().Name); }
            try { o.Add("_counterMade=" + _counterMade.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_counterMade=读不了 " + e.GetType().Name); }
            try { o.Add("_dangerOk=" + _dangerOk.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_dangerOk=读不了 " + e.GetType().Name); }
            try { o.Add("_devMissing=" + TddS(_devMissing)); } catch (Exception e) { o.Add("_devMissing=读不了 " + e.GetType().Name); }
            try { o.Add("_devRoomSeed=" + (_devRoomSeed.HasValue ? _devRoomSeed.Value.ToString(CultureInfo.InvariantCulture) : "空")); } catch (Exception e) { o.Add("_devRoomSeed=读不了 " + e.GetType().Name); }
            try { o.Add("_devRoute=" + _devRoute.ToString()); } catch (Exception e) { o.Add("_devRoute=读不了 " + e.GetType().Name); }
            try { o.Add("_devShopWas=" + _devShopWas.ToString()); } catch (Exception e) { o.Add("_devShopWas=读不了 " + e.GetType().Name); }
            try { o.Add("_disarmed=" + TddMap(TakenItems.Book.Keyed(), tdE0 => tdE0.ToString(CultureInfo.InvariantCulture), tdV0 => DevInspect.EtName(tdV0))); } catch (Exception e) { o.Add("_disarmed=读不了 " + e.GetType().Name); }
            try { o.Add("_drAmmo0=" + TddMap(_drAmmo0, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture), tdV0 => tdV0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_drAmmo0=读不了 " + e.GetType().Name); }
            try { o.Add("_drItems0=" + TddSeq(_drItems0, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_drItems0=读不了 " + e.GetType().Name); }
            try { o.Add("_end.Shown=" + _end.Shown.ToString()); } catch (Exception e) { o.Add("_end.Shown=读不了 " + e.GetType().Name); }
            try { o.Add("_etLast=" + TddS(_etLast)); } catch (Exception e) { o.Add("_etLast=读不了 " + e.GetType().Name); }
            try { o.Add("_etLines=" + _etLines.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_etLines=读不了 " + e.GetType().Name); }
            try { o.Add("_etOn=" + _etOn.ToString()); } catch (Exception e) { o.Add("_etOn=读不了 " + e.GetType().Name); }
            try { o.Add("_etPart=" + TddS(_etPart)); } catch (Exception e) { o.Add("_etPart=读不了 " + e.GetType().Name); }
            try { o.Add("_etSum=" + TddS(_etSum)); } catch (Exception e) { o.Add("_etSum=读不了 " + e.GetType().Name); }
            try { o.Add("_exitGoodsClass=" + TddS(_end.ExitGoodsClass)); } catch (Exception e) { o.Add("_exitGoodsClass=读不了 " + e.GetType().Name); }
            try { o.Add("_exitGoodsGot=" + _end.ExitGoodsGot.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_exitGoodsGot=读不了 " + e.GetType().Name); }
            try { o.Add("_exitGoodsLost=" + _end.ExitGoodsLost.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_exitGoodsLost=读不了 " + e.GetType().Name); }
            try { o.Add("_exitRoute=" + (_exitRoute == null ? "空" : "有 " + TddS(_exitRoute.SiteId))); } catch (Exception e) { o.Add("_exitRoute=读不了 " + e.GetType().Name); }
            try { o.Add("_exitUsed=" + _exitUsed.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_exitUsed=读不了 " + e.GetType().Name); }
            try { o.Add("_fadeStart=" + (_fadeStart > -10f ? "淡过" : "没淡过")); } catch (Exception e) { o.Add("_fadeStart=读不了 " + e.GetType().Name); }
            try { o.Add("_feePaid=" + _trip.FeePaid.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_feePaid=读不了 " + e.GetType().Name); }
            try { o.Add("_firstRoom=" + (RemainsTrip.Of(_route) == null ? -1 : RemainsTrip.Of(_route).FirstRoom).ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_firstRoom=读不了 " + e.GetType().Name); }
            try { o.Add("_fixed=" + TddCount(_trip.Fixed)); } catch (Exception e) { o.Add("_fixed=读不了 " + e.GetType().Name); }
            try { o.Add("_gateExitAfter=" + RoomCapture.GateAfter.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_gateExitAfter=读不了 " + e.GetType().Name); }
            try { o.Add("_gateExitRoute=" + (RoomCapture.GateRoute == null ? "空" : "有 " + TddS(RoomCapture.GateRoute.SiteId))); } catch (Exception e) { o.Add("_gateExitRoute=读不了 " + e.GetType().Name); }
            try { o.Add("_groundRoom=" + RoomGround.Owner.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_groundRoom=读不了 " + e.GetType().Name); }
            try { o.Add("_groundRooms=" + (RoomGround.Rooms == null ? "空" : TddSeq(RoomGround.Rooms.All(), tdE0 => DevInspect.EtName(tdE0)))); } catch (Exception e) { o.Add("_groundRooms=读不了 " + e.GetType().Name); }
            try { o.Add("_groundRoute=" + (RoomGround.Route == null ? "空" : "有 " + TddS(RoomGround.Route.SiteId))); } catch (Exception e) { o.Add("_groundRoute=读不了 " + e.GetType().Name); }
            try { o.Add("_groundSpots=" + TddMap(RoomGround.Spots, tdE0 => DevInspect.EtName(tdE0), null)); } catch (Exception e) { o.Add("_groundSpots=读不了 " + e.GetType().Name); }
            try { o.Add("_headscarfWorn=" + _trip.HeadscarfWorn.ToString()); } catch (Exception e) { o.Add("_headscarfWorn=读不了 " + e.GetType().Name); }
            try { o.Add("_hurtAny=" + _trip.HurtAny.ToString()); } catch (Exception e) { o.Add("_hurtAny=读不了 " + e.GetType().Name); }
            try { o.Add("_incidents=" + TddCount(_trip.Incidents)); } catch (Exception e) { o.Add("_incidents=读不了 " + e.GetType().Name); }
            try { o.Add("_insured=" + _trip.Insured.ToString()); } catch (Exception e) { o.Add("_insured=读不了 " + e.GetType().Name); }
            try { o.Add("_itemNames=" + TddMap(_itemNames, tdE0 => TddS(tdE0), tdV0 => TddS(tdV0))); } catch (Exception e) { o.Add("_itemNames=读不了 " + e.GetType().Name); }
            try { o.Add("_junkLaid=" + TddCount(_junkLaid)); } catch (Exception e) { o.Add("_junkLaid=读不了 " + e.GetType().Name); }
            try { o.Add("_kitKept=" + _end.KitKept.ToString()); } catch (Exception e) { o.Add("_kitKept=读不了 " + e.GetType().Name); }
            try { o.Add("_lastLooseLine=" + TddS(_lastLooseLine)); } catch (Exception e) { o.Add("_lastLooseLine=读不了 " + e.GetType().Name); }
            try { o.Add("_ledgerRooms=" + TddSeq(CartelTrip.Of(_route) == null ? new SortedSet<int>() : CartelTrip.Of(_route).LedgerRooms, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_ledgerRooms=读不了 " + e.GetType().Name); }
            try { o.Add("_ledgerWins=" + (CartelTrip.Of(_route) == null ? 0 : CartelTrip.Of(_route).LedgerRooms.Count).ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_ledgerWins=读不了 " + e.GetType().Name); }
            try { o.Add("_leftDay=" + _leftDay.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_leftDay=读不了 " + e.GetType().Name); }
            try { o.Add("_leftOutingDay=" + _leftOutingDay.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_leftOutingDay=读不了 " + e.GetType().Name); }
            try { o.Add("_leftVisits=" + _leftVisits.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_leftVisits=读不了 " + e.GetType().Name); }
            try { o.Add("_leftWent=" + _leftWent.ToString()); } catch (Exception e) { o.Add("_leftWent=读不了 " + e.GetType().Name); }
            try { o.Add("_lightTaken=" + DevInspect.EtName(TakenItems.LightTaken)); } catch (Exception e) { o.Add("_lightTaken=读不了 " + e.GetType().Name); }
            try { o.Add("_location=" + (_location == null ? "空" : "有")); } catch (Exception e) { o.Add("_location=读不了 " + e.GetType().Name); }
            try { o.Add("_loot=" + (_loot == null ? "空" : "货 " + TddSeq(_loot.All, tdE0 => DevInspect.EtName(tdE0)) + " 偷价 " + _loot.Stolen.ToString(CultureInfo.InvariantCulture) + " 热 " + _loot.Hot.ToString(CultureInfo.InvariantCulture) + " 账 " + TddSeq(_loot.Thefts, tdK0 => DevInspect.EtName(tdK0.Key) + ":" + tdK0.Value.Worth.ToString(CultureInfo.InvariantCulture) + "/" + tdK0.Value.Hot.ToString(CultureInfo.InvariantCulture)))); } catch (Exception e) { o.Add("_loot=读不了 " + e.GetType().Name); }
            try { o.Add("_lootBox=" + _lootBox.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_lootBox=读不了 " + e.GetType().Name); }
            try { o.Add("_lootTrip=" + (_trip.LootPlan == null ? "空" : "有")); } catch (Exception e) { o.Add("_lootTrip=读不了 " + e.GetType().Name); }
            try { o.Add("_lostGear=" + _end.LostGear.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_lostGear=读不了 " + e.GetType().Name); }
            try { o.Add("_lostTold=" + _trip.LostTold.ToString()); } catch (Exception e) { o.Add("_lostTold=读不了 " + e.GetType().Name); }
            try { o.Add("_luck=" + (_trip.Luck == null ? "空" : "有")); } catch (Exception e) { o.Add("_luck=读不了 " + e.GetType().Name); }
            try { o.Add("_luckEnded=" + _luckEnded.ToString()); } catch (Exception e) { o.Add("_luckEnded=读不了 " + e.GetType().Name); }
            try { o.Add("_machines=" + TddMap(_trip.Machines, tdE0 => DevInspect.EtName(tdE0), tdV0 => TddS(tdV0))); } catch (Exception e) { o.Add("_machines=读不了 " + e.GetType().Name); }
            try { o.Add("_mercsDown=" + _end.MercsDown.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_mercsDown=读不了 " + e.GetType().Name); }
            try { o.Add("_moveRoll=" + (_move.MoveRoll == null ? "空" : "有")); } catch (Exception e) { o.Add("_moveRoll=读不了 " + e.GetType().Name); }
            try { o.Add("_moveRollFor=" + (_move.MoveRollFor == null ? "空" : "有")); } catch (Exception e) { o.Add("_moveRollFor=读不了 " + e.GetType().Name); }
            try { o.Add("_node=" + (_rooms.Old == null ? "空" : "有")); } catch (Exception e) { o.Add("_node=读不了 " + e.GetType().Name); }
            try { o.Add("_note=" + TddS(_note)); } catch (Exception e) { o.Add("_note=读不了 " + e.GetType().Name); }
            try { o.Add("_openRemains=" + _openRemains.ToString()); } catch (Exception e) { o.Add("_openRemains=读不了 " + e.GetType().Name); }
            try { o.Add("_packCard=" + (_packCard == null ? "空" : "有")); } catch (Exception e) { o.Add("_packCard=读不了 " + e.GetType().Name); }
            try { o.Add("_packMissPage=" + _packMissPage.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_packMissPage=读不了 " + e.GetType().Name); }
            try { o.Add("_packWin=" + (_packWin == null ? "空" : "有")); } catch (Exception e) { o.Add("_packWin=读不了 " + e.GetType().Name); }
            try { o.Add("_perfect=" + _trip.Perfect.ToString()); } catch (Exception e) { o.Add("_perfect=读不了 " + e.GetType().Name); }
            try { o.Add("_perfectHeat=" + _trip.PerfectHeat.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_perfectHeat=读不了 " + e.GetType().Name); }
            try { o.Add("_perfectMenlu=" + _end.PerfectMenlu.ToString()); } catch (Exception e) { o.Add("_perfectMenlu=读不了 " + e.GetType().Name); }
            try { o.Add("_plan=" + (_move.Plan == null ? "空" : "有")); } catch (Exception e) { o.Add("_plan=读不了 " + e.GetType().Name); }
            try { o.Add("_presetNote=" + TddS(_trip.PresetNote)); } catch (Exception e) { o.Add("_presetNote=读不了 " + e.GetType().Name); }
            try { o.Add("_preview=" + (_preview == null ? "空" : "有")); } catch (Exception e) { o.Add("_preview=读不了 " + e.GetType().Name); }
            try { o.Add("_previewKey=" + TddS(_previewKey)); } catch (Exception e) { o.Add("_previewKey=读不了 " + e.GetType().Name); }
            try { o.Add("_prizeGiven=" + TddCount(_prizeGiven)); } catch (Exception e) { o.Add("_prizeGiven=读不了 " + e.GetType().Name); }
            try { o.Add("_pulled=" + TddSeq(_trip.Pulled, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_pulled=读不了 " + e.GetType().Name); }
            try { o.Add("_rec=" + (_rec == null ? "空" : "有")); } catch (Exception e) { o.Add("_rec=读不了 " + e.GetType().Name); }
            try { o.Add("_recBattle=" + (_recBattle == null ? "空" : "有")); } catch (Exception e) { o.Add("_recBattle=读不了 " + e.GetType().Name); }
            try { o.Add("_recognized=" + (_route != null && _route.Recognized).ToString()); } catch (Exception e) { o.Add("_recognized=读不了 " + e.GetType().Name); }
            try { o.Add("_refundByQuota=" + _refundByQuota.ToString()); } catch (Exception e) { o.Add("_refundByQuota=读不了 " + e.GetType().Name); }
            try { o.Add("_refundTonight=" + _refundTonight.ToString()); } catch (Exception e) { o.Add("_refundTonight=读不了 " + e.GetType().Name); }
            try { o.Add("_remainsOpened=" + (RemainsTrip.Of(_route) != null && RemainsTrip.Of(_route).Opened).ToString()); } catch (Exception e) { o.Add("_remainsOpened=读不了 " + e.GetType().Name); }
            try { o.Add("_repApplied=" + TddMap(_trip.RepApplied, tdE0 => TddS(tdE0), tdV0 => tdV0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_repApplied=读不了 " + e.GetType().Name); }
            try { o.Add("_repRefused=" + TddMap(_trip.RepRefused, tdE0 => TddS(tdE0), tdV0 => tdV0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_repRefused=读不了 " + e.GetType().Name); }
            try { o.Add("_repTrip=" + (_trip.RepTrip == null ? "空" : "有")); } catch (Exception e) { o.Add("_repTrip=读不了 " + e.GetType().Name); }
            try { o.Add("_resyncing=" + _resyncing.ToString()); } catch (Exception e) { o.Add("_resyncing=读不了 " + e.GetType().Name); }
            try { o.Add("_rng=" + (_rng == null ? "空" : "有")); } catch (Exception e) { o.Add("_rng=读不了 " + e.GetType().Name); }
            try { o.Add("_roomSeq=" + _trip.RoomSeq.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_roomSeq=读不了 " + e.GetType().Name); }
            try { o.Add("_rooms.Last=" + (_rooms.Last == null ? "空" : _rooms.Last.Id.ToString(CultureInfo.InvariantCulture) + " " + _rooms.Last.Sort + (_rooms.Last.Battle != null ? " 有对局" : ""))); } catch (Exception e) { o.Add("_rooms.Last=读不了 " + e.GetType().Name); }
            try { o.Add("_rooms.LastRoom=" + (_rooms.LastRoom == null ? "空" : _rooms.LastRoom.Id.ToString(CultureInfo.InvariantCulture) + " " + _rooms.LastRoom.Sort + (_rooms.LastRoom.Battle != null ? " 有对局" : ""))); } catch (Exception e) { o.Add("_rooms.LastRoom=读不了 " + e.GetType().Name); }
            try { o.Add("_rooms.Now=" + (_rooms.Now == null ? "空" : _rooms.Now.Id.ToString(CultureInfo.InvariantCulture) + " " + _rooms.Now.Sort + (_rooms.Now.Battle != null ? " 有对局" : ""))); } catch (Exception e) { o.Add("_rooms.Now=读不了 " + e.GetType().Name); }
            try { o.Add("_roomsDone=" + _trip.RoomsDone.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_roomsDone=读不了 " + e.GetType().Name); }
            try { o.Add("_route=" + (_route == null ? "空" : "有 " + TddS(_route.SiteId))); } catch (Exception e) { o.Add("_route=读不了 " + e.GetType().Name); }
            try { o.Add("_rtLines=" + _rtLines.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_rtLines=读不了 " + e.GetType().Name); }
            try { o.Add("_rtOn=" + _rtOn.ToString()); } catch (Exception e) { o.Add("_rtOn=读不了 " + e.GetType().Name); }
            try { o.Add("_rtSeq0=" + _rtSeq0.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_rtSeq0=读不了 " + e.GetType().Name); }
            try { o.Add("_rubbleEdge=" + (_rubbleEdge == null ? "空" : "有")); } catch (Exception e) { o.Add("_rubbleEdge=读不了 " + e.GetType().Name); }
            try { o.Add("_rubbleNode=" + (_rubbleNode == null ? "空" : "有")); } catch (Exception e) { o.Add("_rubbleNode=读不了 " + e.GetType().Name); }
            try { o.Add("_scarfItem=" + DevInspect.EtName(_trip.ScarfItem)); } catch (Exception e) { o.Add("_scarfItem=读不了 " + e.GetType().Name); }
            try { o.Add("_score=" + (_trip.Score == null ? "空" : "有")); } catch (Exception e) { o.Add("_score=读不了 " + e.GetType().Name); }
            try { o.Add("_scoutBoxes=" + TddS(_trip.ScoutBoxes)); } catch (Exception e) { o.Add("_scoutBoxes=读不了 " + e.GetType().Name); }
            try { o.Add("_scoutPeople=" + TddMap(_trip.ScoutPeople, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture), tdV0 => "[" + TddSeq(tdV0, tdE1 => TddS(tdE1)) + "]")); } catch (Exception e) { o.Add("_scoutPeople=读不了 " + e.GetType().Name); }
            try { o.Add("_scoutPick=" + _trip.ScoutPick.ToString()); } catch (Exception e) { o.Add("_scoutPick=读不了 " + e.GetType().Name); }
            try { o.Add("_scoutSeed=" + (_trip.ScoutSeed.HasValue ? _trip.ScoutSeed.Value.ToString(CultureInfo.InvariantCulture) : "空")); } catch (Exception e) { o.Add("_scoutSeed=读不了 " + e.GetType().Name); }
            try { o.Add("_seen=" + (_route != null && _route.Seen).ToString()); } catch (Exception e) { o.Add("_seen=读不了 " + e.GetType().Name); }
            try { o.Add("_shelfRegistered=" + TddSeq(_shelfRegistered, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_shelfRegistered=读不了 " + e.GetType().Name); }
            try { o.Add("_spotted=" + (_route != null && _route.Spotted).ToString()); } catch (Exception e) { o.Add("_spotted=读不了 " + e.GetType().Name); }
            try { o.Add("_state=" + (_state == null ? "空" : "有")); } catch (Exception e) { o.Add("_state=读不了 " + e.GetType().Name); }
            try { o.Add("_stolenCash=" + _trip.StolenCash.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_stolenCash=读不了 " + e.GetType().Name); }
            try { o.Add("_summaryAbandonLost=" + _end.AbandonLost.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_summaryAbandonLost=读不了 " + e.GetType().Name); }
            try { o.Add("_summaryCut=" + TddS(_end.Cut)); } catch (Exception e) { o.Add("_summaryCut=读不了 " + e.GetType().Name); }
            try { o.Add("_summaryDown=" + _end.Down.ToString()); } catch (Exception e) { o.Add("_summaryDown=读不了 " + e.GetType().Name); }
            try { o.Add("_summaryLoot=" + _end.Loot.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_summaryLoot=读不了 " + e.GetType().Name); }
            try { o.Add("_summaryShed=" + _end.Shed.ToString()); } catch (Exception e) { o.Add("_summaryShed=读不了 " + e.GetType().Name); }
            try { o.Add("_swipeToastRoute=" + (GateTrip.Of(_route) == null || GateTrip.Of(_route).SwipeToasted.Count == 0 ? "空" : "有 " + TddS(_route.SiteId))); } catch (Exception e) { o.Add("_swipeToastRoute=读不了 " + e.GetType().Name); }
            try { o.Add("_swipeToasted=" + TddSeq(GateTrip.Of(_route) == null ? new SortedSet<int>() : GateTrip.Of(_route).SwipeToasted, tdE0 => tdE0.ToString(CultureInfo.InvariantCulture))); } catch (Exception e) { o.Add("_swipeToasted=读不了 " + e.GetType().Name); }
            try { o.Add("_takenLoot=" + TddSeq(TakenItems.Book.LootItems(), tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_takenLoot=读不了 " + e.GetType().Name); }
            try { o.Add("_takenWaiting=" + TddSeq(TakenItems.Book.Waiting, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_takenWaiting=读不了 " + e.GetType().Name); }
            try { o.Add("_theftRep=" + _trip.TheftRep.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_theftRep=读不了 " + e.GetType().Name); }
            try { o.Add("_thievesKilled=" + _end.ThievesKilled.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_thievesKilled=读不了 " + e.GetType().Name); }
            try { o.Add("_toolCasings=" + _toolCasings.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_toolCasings=读不了 " + e.GetType().Name); }
            try { o.Add("_toolCrowbar=" + _toolCrowbar.ToString()); } catch (Exception e) { o.Add("_toolCrowbar=读不了 " + e.GetType().Name); }
            try { o.Add("_toolCutter=" + _toolCutter.ToString()); } catch (Exception e) { o.Add("_toolCutter=读不了 " + e.GetType().Name); }
            try { o.Add("_toolFabrics=" + TddS(_toolFabrics)); } catch (Exception e) { o.Add("_toolFabrics=读不了 " + e.GetType().Name); }
            try { o.Add("_toolGrenades25=" + TddS(_toolGrenades25)); } catch (Exception e) { o.Add("_toolGrenades25=读不了 " + e.GetType().Name); }
            try { o.Add("_toolKeys=" + TddS(_toolKeys)); } catch (Exception e) { o.Add("_toolKeys=读不了 " + e.GetType().Name); }
            try { o.Add("_toolLaser=" + _toolLaser.ToString()); } catch (Exception e) { o.Add("_toolLaser=读不了 " + e.GetType().Name); }
            try { o.Add("_toolWire=" + _toolWire.ToString()); } catch (Exception e) { o.Add("_toolWire=读不了 " + e.GetType().Name); }
            try { o.Add("_toolsBattle=" + (_toolsBattle == null ? "空" : "有")); } catch (Exception e) { o.Add("_toolsBattle=读不了 " + e.GetType().Name); }
            try { o.Add("_trashInner=" + TddSeq(_trashInner, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_trashInner=读不了 " + e.GetType().Name); }
            try { o.Add("_useWhy=" + TddS(_useWhy)); } catch (Exception e) { o.Add("_useWhy=读不了 " + e.GetType().Name); }
            try { o.Add("_utilPrev=" + TddSeq(_utilPrev, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("_utilPrev=读不了 " + e.GetType().Name); }
            try { o.Add("_woundNow=" + _end.WoundNow.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_woundNow=读不了 " + e.GetType().Name); }
            try { o.Add("_woundPoints=" + _end.WoundPoints.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("_woundPoints=读不了 " + e.GetType().Name); }
            try { o.Add("Aftermath.DevUpperReal=" + Aftermath.DevUpperReal.ToString()); } catch (Exception e) { o.Add("Aftermath.DevUpperReal=读不了 " + e.GetType().Name); }
            try { o.Add("BagDock.DevSplit=" + (BagDock.DevSplit == null ? "空" : "有")); } catch (Exception e) { o.Add("BagDock.DevSplit=读不了 " + e.GetType().Name); }
            try { o.Add("BagDock.DevSummaryNoFit=" + BagDock.DevSummaryNoFit.ToString()); } catch (Exception e) { o.Add("BagDock.DevSummaryNoFit=读不了 " + e.GetType().Name); }
            try { o.Add("BagDock.KnownBagMods=" + TddSeq(BagDock.KnownBagMods, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("BagDock.KnownBagMods=读不了 " + e.GetType().Name); }
            try { o.Add("CaptureWindow.DevGridSize=" + TddS(CaptureWindow.DevGridSize)); } catch (Exception e) { o.Add("CaptureWindow.DevGridSize=读不了 " + e.GetType().Name); }
            try { o.Add("CaptureWindow.DevPlacedAt=" + TddS(CaptureWindow.DevPlacedAt)); } catch (Exception e) { o.Add("CaptureWindow.DevPlacedAt=读不了 " + e.GetType().Name); }
            try { o.Add("CaptureWindow.DevPlanOrder=" + TddSeq(CaptureWindow.DevPlanOrder, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("CaptureWindow.DevPlanOrder=读不了 " + e.GetType().Name); }
            try { o.Add("Drugs.DevAddicted=" + TddSeq(Drugs.DevAddicted, tdE0 => tdE0.ToString())); } catch (Exception e) { o.Add("Drugs.DevAddicted=读不了 " + e.GetType().Name); }
            try { o.Add("Drugs.Ids=" + TddMap(Drugs.Ids, tdE0 => TddS(tdE0), tdV0 => tdV0.ToString())); } catch (Exception e) { o.Add("Drugs.Ids=读不了 " + e.GetType().Name); }
            try { o.Add("Drugs.LastAddictionText=" + TddS(Drugs.LastAddictionText)); } catch (Exception e) { o.Add("Drugs.LastAddictionText=读不了 " + e.GetType().Name); }
            try { o.Add("GearWindow.DevBagSlid=" + GearWindow.DevBagSlid.ToString("0.###", CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("GearWindow.DevBagSlid=读不了 " + e.GetType().Name); }
            try { o.Add("GearWindow.DevForce=" + GearWindow.DevForce.ToString()); } catch (Exception e) { o.Add("GearWindow.DevForce=读不了 " + e.GetType().Name); }
            try { o.Add("GearWindow.DevRowScale=" + GearWindow.DevRowScale.ToString("0.###", CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("GearWindow.DevRowScale=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.DevFastReveal=" + LootWindow.DevFastReveal.ToString()); } catch (Exception e) { o.Add("LootWindow.DevFastReveal=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.DevPlacedAt=" + TddS(LootWindow.DevPlacedAt)); } catch (Exception e) { o.Add("LootWindow.DevPlacedAt=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.DevPlanOrder=" + TddSeq(LootWindow.DevPlanOrder, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("LootWindow.DevPlanOrder=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.DevRevealOrder=" + TddSeq(LootWindow.DevRevealOrder, tdE0 => TddS(tdE0))); } catch (Exception e) { o.Add("LootWindow.DevRevealOrder=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.DevTitle=" + TddS(LootWindow.DevTitle)); } catch (Exception e) { o.Add("LootWindow.DevTitle=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.FromHere=" + (LootWindow.FromHere == null ? "空" : "有")); } catch (Exception e) { o.Add("LootWindow.FromHere=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.OnForeignPut=" + (LootWindow.OnForeignPut == null ? "空" : "有")); } catch (Exception e) { o.Add("LootWindow.OnForeignPut=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.OnForeignTaken=" + (LootWindow.OnForeignTaken == null ? "空" : "有")); } catch (Exception e) { o.Add("LootWindow.OnForeignTaken=读不了 " + e.GetType().Name); }
            try { o.Add("LootWindow.OnMade=" + (LootWindow.OnMade == null ? "空" : "有")); } catch (Exception e) { o.Add("LootWindow.OnMade=读不了 " + e.GetType().Name); }
            try { o.Add("SleepWatch.Last=" + TddS(SleepWatch.Last)); } catch (Exception e) { o.Add("SleepWatch.Last=读不了 " + e.GetType().Name); }
            try { o.Add("StoreShelf.DevHint=" + TddS(StoreShelf.DevHint)); } catch (Exception e) { o.Add("StoreShelf.DevHint=读不了 " + e.GetType().Name); }
            try { o.Add("StoreShelf.IsOpen=" + StoreShelf.IsOpen.ToString()); } catch (Exception e) { o.Add("StoreShelf.IsOpen=读不了 " + e.GetType().Name); }
            try { o.Add("SummaryView.DevBack=" + (SummaryView.DevBack == null ? "空" : "有")); } catch (Exception e) { o.Add("SummaryView.DevBack=读不了 " + e.GetType().Name); }
            try { o.Add("SummaryView.DevBuilds=" + SummaryView.DevBuilds.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("SummaryView.DevBuilds=读不了 " + e.GetType().Name); }
            try { o.Add("SummaryView.DevNextPage=" + (SummaryView.DevNextPage == null ? "空" : "有")); } catch (Exception e) { o.Add("SummaryView.DevNextPage=读不了 " + e.GetType().Name); }
            try { o.Add("SummaryView.DevPage=" + TddS(SummaryView.DevPage)); } catch (Exception e) { o.Add("SummaryView.DevPage=读不了 " + e.GetType().Name); }
            try { o.Add("SummaryView.DevTexts=" + TddS(SummaryView.DevTexts)); } catch (Exception e) { o.Add("SummaryView.DevTexts=读不了 " + e.GetType().Name); }
            try { HomeReturn.DevTripDumpInto(o); } catch (Exception e) { o.Add("HomeReturn=读不了 " + e.GetType().Name); }
            try { ReturnLedger.DevTripDumpInto(o); } catch (Exception e) { o.Add("ReturnLedger=读不了 " + e.GetType().Name); }
            try { GameBridge.DevTripDumpInto(o); } catch (Exception e) { o.Add("GameBridge=读不了 " + e.GetType().Name); }
            try { BattleView.DevTripDumpInto(o); } catch (Exception e) { o.Add("BattleView=读不了 " + e.GetType().Name); }
            o.Sort((a, b) => string.CompareOrdinal(TddKey(a), TddKey(b)));
            return o;
        }

        private static string TddKey(string line) { int i = line.IndexOf('='); return i < 0 ? line : line.Substring(0, i); }

        internal static string TddS(string s) { return s == null ? "空" : s.Replace("\r", "\\r").Replace("\n", "\\n"); }

        internal static string TddCount<T>(IEnumerable<T> xs)
        {
            if (xs == null) return "空";
            int n = 0;
            foreach (T x in xs) n++;
            return n.ToString(CultureInfo.InvariantCulture) + " 件";
        }

        internal static string TddSeq<T>(IEnumerable<T> xs, Func<T, string> f)
        {
            if (xs == null) return "空";
            var l = new List<string>();
            foreach (T x in xs) l.Add(f(x));
            l.Sort(string.CompareOrdinal);
            return l.Count.ToString(CultureInfo.InvariantCulture) + " 件" + (l.Count > 0 ? " " + string.Join(",", l) : "");
        }

        internal static string TddMap<K, V>(IEnumerable<KeyValuePair<K, V>> d, Func<K, string> fk, Func<V, string> fv)
        {
            if (d == null) return "空";
            var l = new List<string>();
            foreach (KeyValuePair<K, V> kv in d) l.Add(fv == null ? fk(kv.Key) : fk(kv.Key) + ":" + fv(kv.Value));
            l.Sort(string.CompareOrdinal);
            return l.Count.ToString(CultureInfo.InvariantCulture) + " 件" + (l.Count > 0 ? " " + string.Join(",", l) : "");
        }
    }

    internal static partial class HomeReturn
    {

        internal static void DevTripDumpInto(List<string> o)
        {
            try { o.Add("HomeReturn.ReturnGate=" + ReturnGate.ToString()); } catch (Exception e) { o.Add("HomeReturn.ReturnGate=读不了 " + e.GetType().Name); }
            try { o.Add("HomeReturn._spots=" + RunSession.TddMap(_spots, tdE0 => DevInspect.EtName(tdE0), null)); } catch (Exception e) { o.Add("HomeReturn._spots=读不了 " + e.GetType().Name); }
        }
    }

    internal static partial class ReturnLedger
    {

        internal static void DevTripDumpInto(List<string> o)
        {
            try { o.Add("ReturnLedger.DevLastLines=" + RunSession.TddSeq(DevLastLines, tdE0 => RunSession.TddS(tdE0))); } catch (Exception e) { o.Add("ReturnLedger.DevLastLines=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._held=" + RunSession.TddSeq(_held, tdE0 => DevInspect.EtName(tdE0))); } catch (Exception e) { o.Add("ReturnLedger._held=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._heldIds=" + RunSession.TddSeq(_heldIds, tdE0 => RunSession.TddS(tdE0))); } catch (Exception e) { o.Add("ReturnLedger._heldIds=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._recs=" + RunSession.TddCount(_recs)); } catch (Exception e) { o.Add("ReturnLedger._recs=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._settledIn=" + (_settledIn == null ? "空" : "有")); } catch (Exception e) { o.Add("ReturnLedger._settledIn=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._token=" + _token.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("ReturnLedger._token=读不了 " + e.GetType().Name); }
            try { o.Add("ReturnLedger._units=" + RunSession.TddMap(_units, tdE0 => RunSession.TddS(tdE0), tdV0 => "[" + RunSession.TddCount(tdV0) + "]")); } catch (Exception e) { o.Add("ReturnLedger._units=读不了 " + e.GetType().Name); }
        }
    }

    internal static partial class GameBridge
    {

        internal static void DevTripDumpInto(List<string> o)
        {
            try { o.Add("GameBridge._gunActive=" + (_gunActive == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._gunActive=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._gunUse=" + (_gunUse == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._gunUse=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._homeRefused=" + (_homeRefused == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._homeRefused=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._hookGen=" + _hookGen.ToString(CultureInfo.InvariantCulture)); } catch (Exception e) { o.Add("GameBridge._hookGen=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._hooked=" + (_hooked == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._hooked=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._itemActive=" + (_itemActive == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._itemActive=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._itemUse=" + (_itemUse == null ? "空" : "有")); } catch (Exception e) { o.Add("GameBridge._itemUse=读不了 " + e.GetType().Name); }
            try { o.Add("GameBridge._skipLogged=" + RunSession.TddSeq(_skipLogged, tdS => RunSession.TddS(tdS.Substring(tdS.IndexOf('|') + 1)))); } catch (Exception e) { o.Add("GameBridge._skipLogged=读不了 " + e.GetType().Name); }
        }
    }

    internal static partial class BattleView
    {

        internal static void DevTripDumpInto(List<string> o)
        {
            try { o.Add("BattleView._b=" + (_b == null ? "空" : "有")); } catch (Exception e) { o.Add("BattleView._b=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._carried=" + (_carried == null ? "空" : "有")); } catch (Exception e) { o.Add("BattleView._carried=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._endedReported=" + _endedReported.ToString()); } catch (Exception e) { o.Add("BattleView._endedReported=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._holder=" + (_holder == null ? "空" : "有")); } catch (Exception e) { o.Add("BattleView._holder=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._onEnded=" + (_onEnded == null ? "空" : "有")); } catch (Exception e) { o.Add("BattleView._onEnded=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._onSearched=" + (_onSearched == null ? "空" : "有")); } catch (Exception e) { o.Add("BattleView._onSearched=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._overIdle=" + (_overIdle > 0f ? "在计" : "0")); } catch (Exception e) { o.Add("BattleView._overIdle=读不了 " + e.GetType().Name); }
            try { o.Add("BattleView._title=" + RunSession.TddS(_title)); } catch (Exception e) { o.Add("BattleView._title=读不了 " + e.GetType().Name); }
        }
    }
}
#endif
