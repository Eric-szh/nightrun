using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {

        internal static bool PickingEntry { get { return _trip.ScoutPick && _route != null && _route.Net; } }

#if !NR_RELEASE

        internal static System.Action DevShowOther(Route r, bool pick)
        {
            Route was = _route; bool wasPick = _trip.ScoutPick;
            _route = r; _trip.ScoutPick = pick;
            ShowRoute();
            return () => { _route = was; _trip.ScoutPick = wasPick; ShowRoute(); };
        }

        internal static void DevWithPicking(Route r, System.Action act)
        {
            Route was = _route; bool pick = _trip.ScoutPick;
            _route = r; _trip.ScoutPick = true;
            try { act(); }
            finally { _route = was; _trip.ScoutPick = pick; }
        }

        internal static bool DevPerfect { get { return _trip.Perfect; } }

        internal static int DevPerfectHeat { get { return _trip.PerfectHeat; } }

        internal static RepTrip DevRepTrip { get { return _trip.RepTrip; } }
#endif





        private static void RepCapsRead()
        {
            Cfg.RepTripMax = -ModSettings.RepLossMax();
            Cfg.RepTripGainMax = ModSettings.RepGainMax();
            Cfg.CartelNoRepLoss = ModSettings.CartelNoRepLoss;
            ProbeLog.Line("[声望] 这一趟每个派系最多扣 " + (-Cfg.RepTripMax) + "、最多加 " + Cfg.RepTripGainMax + "（治安部 " + Cfg.RepGainCap(Factions.Security) + "）" + (Cfg.CartelNoRepLoss ? "；袭击卡特尔不损失声望 开" : ""));
        }


        internal static bool HatTakenOff()
        {
            if (_battle == null || !SantaHatState.Worn(_battle) || WornGear.In(SantaHatState.ItemId) != null) return false;
            SantaHatState.Wear(_battle, false);
            ProbeLog.Line("[圣诞帽] 战斗中拿下了帽子");
            return true;
        }


        internal static bool HatPutBack()
        {
            if (_battle == null || SantaHatState.Worn(_battle) || WornGear.In(SantaHatState.ItemId) == null) return false;
            SantaHatState.Wear(_battle, true);
            return SantaHatState.Worn(_battle);
        }


        private static int HeadscarfNow()
        {
            GameItem scarf = GearWindow.HeadscarfIn();
            return scarf == null ? -1 : GameBridge.ArmorNow(scarf, Cfg);
        }





        private static void NoteScarfLost()
        {
            if (!_trip.HeadscarfWorn || _devRoute || DevInspect.Running || DevAutoTest.Active) return;
            ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, true);
            ProbeLog.Line("[头巾] 倒下没投保，头巾丢了：下一个早上导师再放一条");
        }


        private static void NoteHandbookCheck()
        {
            if (_devRoute || DevInspect.Running || DevAutoTest.Active) return;
            ModHelper.SetModDataBool(NightRunMod.Id, Mentor.CheckKey, true);
        }

        private static void SetScarfDur(GameItem scarf, int dur)
        {
            int per = System.Math.Max(0, System.Math.Min(dur, GameBridge.ArmorMax(scarf, Cfg)));
            _trip.Score.ScarfNow = per;
            if (per != GameBridge.ArmorNow(scarf, Cfg)) GameBridge.SetArmorNow(scarf, per);
        }

        private static bool InArmorSlot(GameItem item)
        {
            for (int k = 0; k < GearWindow.MaxArmorLayers; k++) if (GearWindow.ArmorIn(k) == item) return true;
            return false;
        }


        internal static bool HeadscarfTakenOff()
        {
            if (_battle == null || _trip.ScarfItem == null || _battle.MaskDur < 0 || InArmorSlot(_trip.ScarfItem)) return false;
            SetScarfDur(_trip.ScarfItem, _battle.MaskDur);
            _battle.MaskDur = -1;
            _battle.Masked = false;
            ProbeLog.Line("[头巾] 战斗中拿下了头巾：这间房按没戴算");
            return true;
        }


        internal static bool ScarfAnytime { get { return Fighting && ZoneOf(NowNode).ScarfAnytime == true; } }





        internal static bool HeadscarfPutBack()
        {
            bool anytime = ScarfAnytime;
            if (anytime && _battle.MaskDur < 0 && GearWindow.HeadscarfIn() != null)
            {
                _trip.ScarfItem = GearWindow.HeadscarfIn();
                _trip.HeadscarfWorn = true;
            }
            if (_battle == null || _trip.ScarfItem == null || _battle.MaskDur >= 0 || !InArmorSlot(_trip.ScarfItem)) return false;
            int dur = GameBridge.ArmorNow(_trip.ScarfItem, Cfg);
            WoreScarf(dur);
            if (anytime) { _battle.MaskNow(dur); BattleView.TellNow(); }
            else _battle.Mask(dur);
            ProbeLog.Line("[头巾] 在房间里把头巾戴上了（耐久 " + _battle.MaskDur + "）");
            return true;
        }


        private static void WoreScarf(int dur)
        {
            if (dur <= 0) return;
            if (_trip.Score.ScarfFrom < 0) _trip.Score.ScarfFrom = dur;
            _trip.Score.ScarfNow = dur;
        }


        internal static void RepRoomStarted(Battle b)
        {
            if (b == null) return;
            _trip.ScarfItem = GearWindow.HeadscarfIn();
            int dur = HeadscarfNow();
            if (dur < 0) return;
            _trip.HeadscarfWorn = true;
            WoreScarf(dur);
            b.Mask(dur);
            ProbeLog.Line("[头巾] 戴着进来（耐久 " + dur + "）：" + (b.Masked ? "目击者认不出你，护地盘的人见了直接翻脸、不能给予" : "耐久已经是 0，按没戴算"));
        }





        private static void HeadscarfWitnessWear(RouteNode node, Battle b)
        {
            if (b == null || _trip.ScarfItem == null || b.MaskDur < 0) return;
            int n = b.Masked && ZoneOf(node).Scarf == true ? b.Witnesses().Count : 0;
            int before = b.MaskDur;
            int after = System.Math.Max(0, before - n * Cfg.HeadscarfWitnessDur);
            SetScarfDur(_trip.ScarfItem, after);
            if (n <= 0) return;
            ProbeLog.Line("[头巾] 留下 " + n + " 个目击者，耐久 " + before + " → " + after + (after == 0 ? "（磨光了，之后的房间不算蒙面）" : ""));
        }





        private static void RepRoomEnded(RouteNode node, Battle b, List<Incident> done)
        {
            if (b == null) return;
            SiteZone zone = ZoneOf(node);
            for (int i = 0; i < done.Count; i++) { Incident x = done[i]; x.Room = _trip.RoomSeq; x.DeathIgnored = zone.Deaths != true; done[i] = x; }
            _trip.RoomSeq++;
            if (b.HurtAnyone()) _trip.HurtAny = true;
            if (zone.Spotted == true) _trip.Score.Watched(node, b.Witnesses().Count, Recognized(b));
            if (zone.Spotted == true && Recognized(b))
            {

                if (!TripRecognized && !_trip.LostTold && !b.Hero.Down && !NobodyToAnswer) { _trip.LostTold = true; Toast.Bad(Loc.T("nightrun.rep.toast_witness_left")); }
                if (_route != null) _route.Recognized = true;
            }
            bool people = false, unseen = false, masked = false, died = false;
            foreach (Incident x in done)
            {
                if (x.Kind == IncidentKind.Killed) died = true;
                if (x.Identity != Identity.Target) { people = true; unseen = x.Unseen; masked = x.Masked; }
            }
            bool half = (unseen || masked) && !died;
            if (people) ProbeLog.Line("[声望] 这间房" + (unseen ? "没有目击者" : masked ? "有 " + b.Witnesses().Count + " 个目击者，戴着头巾认不出你" : "有 " + b.Witnesses().Count + " 个目击者")
                + (died ? "，死了人" : "") + "：非致命的 × " + (half ? Cfg.RepNoWitnessPct : 100) + "%，打死的照扣");
            if (people && BattleView.IsOpen && half) BattleView.LogLine(Loc.T(unseen ? "nightrun.rep.log_no_witness" : "nightrun.rep.log_masked"));
        }


        internal static bool NobodyToAnswer { get { return _location != null && string.IsNullOrEmpty(_location.Owner) || ZoneOf(NowNode).Spotted != true; } }


        internal static void NoteLostTold() { _trip.LostTold = true; }


        private static bool Recognized(Battle b) { return !b.FaceHidden && b.Witnesses().Count > 0; }





        internal static bool RepLossFree
        {
            get
            {
                SiteDef site = _route != null ? Sites.ById(_route.SiteId) : null;
                return Cfg.CartelNoRepLoss && site != null && site.RepWaiver == true;
            }
        }


        private static bool TripSpotted { get { return _route != null && _route.Spotted; } }
        private static bool TripSeen { get { return _route != null && _route.Seen; } }
        private static bool TripRecognized { get { return _route != null && _route.Recognized; } }


        internal static SiteZone ZoneNow { get { return ZoneOf(NowNode); } }


        private static SiteZone ZoneOf(RouteNode n) { return Sites.ZoneOf(_route != null ? _route.SiteId : null, n); }


        private static int TheftNow(Battle cur)
        {
            if (_location == null || _location.Owner == null) return 0;
            bool here = cur != null && ZoneOf(NowNode).Spotted == true;
            bool spotted = TripSpotted || (here && cur.CoverBlown);
            bool seen = TripSeen || (here && cur.Stats.TheftSeen > 0);
            return Economy.Theft(_loot.Stolen, spotted, seen, Cfg);
        }





        internal static RepTrip RepNow(Battle cur)
        {
            var all = new List<Incident>(_trip.Incidents);
            SiteZone zone = ZoneOf(NowNode);
            bool here = cur != null && zone.Spotted == true;
            if (cur != null)
                foreach (Incident x in cur.Incidents()) { Incident y = x; y.Room = _trip.RoomSeq; y.DeathIgnored = zone.Deaths != true; all.Add(y); }
            return Repute.Trip(all, _location != null ? _location.Owner : null, TheftNow(cur), Cfg, RepLossFree, _route != null ? _route.Rep : null, TripSpotted || (here && cur.CoverBlown),
                !TripRecognized && !(here && Recognized(cur)), Perks.Has(Perks.RobinHood));
        }




        private static void RepFinish(EndRule rule)
        {
            RepTrip rep = null;
            ProbeLog.Try("结算声望", () => rep = RepCount(rule));
            if (_route != null)
            {
                TripCtx c = MomentCtx(null, null, "结算");
                c.Way = rule.Way;
                c.Rep = rep;
                c.MainRng = _rng;
                TripMoments.TripEnd.Run(c);
            }
            if (rep != null) ProbeLog.Try("声望交给原版", () => RepApply(rep));
        }


        private static RepTrip RepCount(EndRule rule)
        {
            DevFail("算声望");
            bool down = rule.Down;
            if (down && !_trip.Insured && !_end.ScarfHome) ProbeLog.Try("头巾丢了", NoteScarfLost);
            if (down && !_trip.Insured) ProbeLog.Try("倒下过", NoteHandbookCheck);
            long stolen = _location == null || _location.Owner == null ? 0 : down ? _end.HomeStolen : _loot.Stolen + _end.HomeStolen;
            _trip.TheftRep = Economy.Theft(stolen, TripSpotted, TripSeen, Cfg);
            if ((!down || stolen > 0) && _location != null && _location.Owner != null)
            {
                ProbeLog.Line("[盗窃] 货值 " + stolen + "，被发现过=" + TripSpotted + "，翻箱子被看见=" + TripSeen + "，扣 " + Aftermath.FactionName(_location.Owner) + " " + _trip.TheftRep);
            }
            _trip.RepTrip = RepOf(_trip.Incidents, stolen, TripSeen, TripRecognized);

            TripScore score = _trip.Score;
            if (score.ScarfFrom >= 0) _end.ScarfSaved = Repute.Between(_trip.RepTrip, RepOf(Repute.Bare(_trip.Incidents), stolen, TripSeen || score.BareSeen, TripRecognized || score.Witnesses > 0));
            ProbeLog.Line("[声望] 打折前 " + RepText(_trip.RepTrip.Raw) + "；打折后 " + RepText(_trip.RepTrip.Discounted) + "；封顶后 " + RepText(_trip.RepTrip.Final)
                + "；整趟没人认出=" + _trip.RepTrip.Unrecognized + "，死了人=" + _trip.RepTrip.Died + "，最多扣 " + _trip.RepTrip.LossCap + "；减半的房间 " + _trip.RepTrip.NoWitnessRooms + "（其中靠头巾 " + _trip.RepTrip.MaskedRooms + "）" + (_trip.RepTrip.Capped.Count > 0 ? "；封顶的派系 " + string.Join("、", _trip.RepTrip.Capped.ToArray()) : "")
                + (_trip.RepTrip.GainCapped.Count > 0 ? "；加分封顶的派系 " + string.Join("、", _trip.RepTrip.GainCapped.ToArray()) : "")
                + string.Concat(_trip.RepTrip.Road.ConvertAll(r => "；" + r.Say + " +" + r.Points).ToArray())
                + (_trip.RepTrip.Waived.Count > 0 ? "；袭击卡特尔不损失声望，免扣 " + string.Join("、", _trip.RepTrip.Waived.ToArray()) : ""));
            return _trip.RepTrip;
        }

        private static RepTrip RepOf(List<Incident> incidents, long stolen, bool seen, bool recognized)
        {
            return Repute.Trip(incidents, _location != null ? _location.Owner : null, Economy.Theft(stolen, TripSpotted, seen, Cfg), Cfg, RepLossFree, _route != null ? _route.Rep : null, TripSpotted,
                !recognized, Perks.Has(Perks.RobinHood), Repute.TheftKey(stolen, TripSpotted, seen));
        }


        private static void RepApply(RepTrip rep)
        {
            DevFail("交给原版");
            _trip.RepRefused.Clear();
            _trip.RepApplied = Aftermath.ApplyReputation(new Dictionary<string, int>(rep.Final), Cfg, _trip.RepRefused);

            if (rep.Unrecognized && rep.Died && !_devRoute && _location != null && _location.Owner != null)
            {
                TargetBoard.LockAlert(_location, Cfg);
                WildCalm.Sync(_location);
                _trip.AlertLocked = true;
            }
        }

        private static string Signed(long v) { return v > 0 ? "+" + v : v.ToString(); }

        private static int Get(Dictionary<string, int> d, string k) { int v; return d != null && d.TryGetValue(k, out v) ? v : 0; }

        private static string RepText(Dictionary<string, int> d)
        {
            if (d == null || d.Count == 0) return "（无）";
            var parts = new List<string>();
            foreach (var kv in d) parts.Add(Aftermath.FactionName(kv.Key) + " " + (kv.Value > 0 ? "+" : "") + kv.Value);
            return string.Join("，", parts.ToArray());
        }





        private static void PerfectStealth(bool down)
        {

            bool owned = _location != null && _location.Owner != null;
            _trip.Perfect = owned && !down && !TripSpotted && !_trip.HurtAny && _trip.Incidents.Count == 0 && _trip.RoomsDone >= 1;
            ProbeLog.Line("[完美潜行] " + (_trip.Perfect ? "是" : "不是") + "（有失主 " + owned + "，倒下 " + down + "，被发现过 " + TripSpotted + "，动过手 " + _trip.HurtAny + "，记的笔 " + _trip.Incidents.Count + "，做完 " + _trip.RoomsDone + " 间）");
            if (!_trip.Perfect) return;

            _trip.PerfectHeat = 0;
            foreach (KeyValuePair<GameItem, Theft> kv in _loot.Thefts)
            {
                if (kv.Value.Hot <= 0 || kv.Key == null) continue;
                GameItem it = kv.Key;
                ProbeLog.Try("完美潜行：去掉赃物标记", () => { foreach (GameItem x in _loot.Kin(it)) if (x == it || (x.unitCount > 0 && StolenHelper.IsStolenItem(x))) StolenHelper.RemoveStolenStatus(x); });
                _trip.PerfectHeat++;
            }
            _loot.Cool();
            ProbeLog.Line("[完美潜行] 撤掉热度 " + _trip.PerfectHeat + " 件");
            if (_devRoute || _location == null) return;

            LocationCard card = _location;
            int before = _alert;
            ProbeLog.Try("完美潜行：戒备退回", () => UndoVisit(card, before));

            ProbeLog.Try("完美潜行：记踩点", () => SetScouted(card, true));
            ProbeLog.Try("完美潜行：提前掷好下一趟", () => SetScoutSeed(card));
        }


        private static void UndoVisit(LocationCard card, int alertBefore)
        {
            if (card == null) return;
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".alert", alertBefore);
            ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".alert_day", Economy.AlertRecordDay(ModHelper.GetModDataInt(NightRunMod.Id, card.SaveId + ".alert_day", 0), today));
            ProbeLog.Line("[完美潜行] " + card.Name + " 的戒备退回 " + alertBefore + "，记在第 " + today + " 天");
            WildCalm.Sync(card);
        }


        internal static bool Scouted(LocationCard card)
        {
            return card != null && ModHelper.GetModDataInt(NightRunMod.Id, card.SaveId + ".scouted", 0) > 0;
        }

        internal static void SetScouted(LocationCard card, bool on)
        {
            if (card == null) return;
            ModHelper.SetModDataInt(NightRunMod.Id, card.SaveId + ".scouted", on ? 1 : 0);
            ProbeLog.Line("[踩点] " + card.Name + (on ? " 记下踩过点：下次自己挑入口" : " 踩点用掉了"));
        }


        private static bool HasEntryChoice { get { return _route != null && _route.Net && _route.Entries.Count >= 2; } }


        private static void ScoutOnDepart()
        {
            _trip.ScoutPick = false;
            if (_devRoute || _location == null || !HasEntryChoice) return;
            if (!Scouted(_location)) return;
            _trip.ScoutPick = true;
            ProbeLog.Line("[踩点] " + _location.Name + " 踩过点：这一趟入口自己挑（抽到的 " + _route.Entry + " 先不算）");
        }


        internal static void PickEntry(int i)
        {
            if (!PickingEntry || i < 0 || i >= _route.Entries.Count) return;
            _route.SetEntry(i);
            _trip.ScoutPick = false;
            LocationCard card = _location;
            _note = Loc.T("nightrun.run.arrived", card.Name);
            ProbeLog.Try("踩点用掉", () => SetScouted(card, false));
            ProbeLog.Line("[踩点] 挑了入口 " + i);
            ProbeLog.Try("重画路线图", ShowRoute);
        }
    }
}
