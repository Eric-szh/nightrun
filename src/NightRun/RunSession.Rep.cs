using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{




    internal static partial class RunSession
    {
        private static int _roomSeq;
        private static bool _hurtAny;
        private static bool _recognized;
        private static bool _lostTold;
        private static bool _alertLocked;
        private static RepTrip _repTrip;
        private static bool _perfect;
        private static int _perfectHeat;
        private static bool _scoutPick;
        private static int _ledgerWins;
        private static readonly HashSet<int> _ledgerRooms = new HashSet<int>();


        internal static bool PickingEntry { get { return _scoutPick && _route != null && _route.Net; } }

#if !NR_RELEASE

        internal static System.Action DevShowOther(Route r, bool pick)
        {
            Route was = _route; bool wasPick = _scoutPick;
            _route = r; _scoutPick = pick;
            ShowRoute();
            return () => { _route = was; _scoutPick = wasPick; ShowRoute(); };
        }

        internal static void DevWithPicking(Route r, System.Action act)
        {
            Route was = _route; bool pick = _scoutPick;
            _route = r; _scoutPick = true;
            try { act(); }
            finally { _route = was; _scoutPick = pick; }
        }

        internal static bool DevPerfect { get { return _perfect; } }

        internal static int DevPerfectHeat { get { return _perfectHeat; } }

        internal static RepTrip DevRepTrip { get { return _repTrip; } }
#endif





        private static void RepCapsRead()
        {
            Cfg.RepTripMax = -ModSettings.RepLossMax();
            Cfg.RepTripGainMax = ModSettings.RepGainMax();
            Cfg.CartelNoRepLoss = ModSettings.CartelNoRepLoss;
            ProbeLog.Line("[声望] 这一趟每个派系最多扣 " + (-Cfg.RepTripMax) + "、最多加 " + Cfg.RepTripGainMax + "（治安部 " + Cfg.RepGainCap(Factions.Security) + "）" + (Cfg.CartelNoRepLoss ? "；袭击卡特尔不损失声望 开" : ""));
        }


        private static void RepReset()
        {
            RepCapsRead();
            _roomSeq = 0;
            _hurtAny = false;
            _recognized = false;
            _lostTold = false;
            _headscarfWorn = false;
            _scarfItem = null;
            _alertLocked = false;
            _repTrip = null;
            _perfect = false;
            _perfectHeat = 0;
            _scoutPick = false;
            _scoutSeed = null;
            _scoutBoxes = null;
            _scoutPeople = null;
            _ledgerWins = 0;
            _ledgerRooms.Clear();
        }


        private static int HeadscarfNow()
        {
            GameItem scarf = GearWindow.HeadscarfIn();
            return scarf == null ? -1 : GameBridge.ArmorNow(scarf, Cfg);
        }





        private static void NoteScarfLost()
        {
            if (!_headscarfWorn || _devRoute || DevInspect.Running || DevAutoTest.Active) return;
            ModHelper.SetModDataBool(NightRunMod.Id, Mentor.ScarfLostKey, true);
            ProbeLog.Line("[头巾] 倒下没投保，头巾丢了：下一个早上导师再放一条");
        }


        private static GameItem _scarfItem;

        private static void SetScarfDur(GameItem scarf, int dur)
        {
            int per = System.Math.Max(0, System.Math.Min(dur, GameBridge.ArmorMax(scarf, Cfg)));
            if (per != GameBridge.ArmorNow(scarf, Cfg)) GameBridge.SetArmorNow(scarf, per);
        }

        private static bool InArmorSlot(GameItem item)
        {
            for (int k = 0; k < GearWindow.MaxArmorLayers; k++) if (GearWindow.ArmorIn(k) == item) return true;
            return false;
        }


        private static bool HeadscarfTakenOff()
        {
            if (_battle == null || _scarfItem == null || _battle.MaskDur < 0 || InArmorSlot(_scarfItem)) return false;
            SetScarfDur(_scarfItem, _battle.MaskDur);
            _battle.MaskDur = -1;
            _battle.Masked = false;
            ProbeLog.Line("[头巾] 战斗中拿下了头巾：这间房按没戴算");
            return true;
        }


        private static bool HeadscarfPutBack()
        {
            if (_battle == null || _scarfItem == null || _battle.MaskDur >= 0 || !InArmorSlot(_scarfItem)) return false;
            _battle.MaskDur = GameBridge.ArmorNow(_scarfItem, Cfg);
            ProbeLog.Line("[头巾] 清场后把进门戴的头巾戴回去了（耐久 " + _battle.MaskDur + "）");
            return true;
        }


        private static void RepRoomStarted(Battle b)
        {
            if (b == null) return;
            _scarfItem = GearWindow.HeadscarfIn();
            int dur = HeadscarfNow();
            if (dur < 0) return;
            _headscarfWorn = true;
            b.Mask(dur);
            ProbeLog.Line("[头巾] 戴着进来（耐久 " + dur + "）：" + (b.Masked ? "目击者认不出你，护地盘的人见了直接翻脸、不能给予" : "耐久已经是 0，按没戴算"));
        }





        private static void HeadscarfWitnessWear(Battle b)
        {
            if (b == null || _scarfItem == null || b.MaskDur < 0) return;
            int n = b.Masked ? b.Witnesses().Count : 0;
            int before = b.MaskDur;
            int after = System.Math.Max(0, before - n * Cfg.HeadscarfWitnessDur);
            SetScarfDur(_scarfItem, after);
            if (n <= 0) return;
            ProbeLog.Line("[头巾] 留下 " + n + " 个目击者，耐久 " + before + " → " + after + (after == 0 ? "（磨光了，之后的房间不算蒙面）" : ""));
        }





        private static void RepRoomEnded(Battle b, List<Incident> done)
        {
            if (b == null) return;
            for (int i = 0; i < done.Count; i++) { Incident x = done[i]; x.Room = _roomSeq; done[i] = x; }
            _roomSeq++;
            if (b.HurtAnyone()) _hurtAny = true;
            if (Recognized(b))
            {

                if (!_recognized && !_lostTold && !b.Player.Down && !NobodyToAnswer) { _lostTold = true; Toast.Bad(Loc.T("nightrun.rep.toast_witness_left")); }
                _recognized = true;
            }

            if (b.BossCleared && _route != null && _route.SiteId == Sites.CartelId && _ledgerRooms.Add(_node != null ? _node.Id : -1))
            {
                _ledgerWins++;
                ProbeLog.Line("[声望] 打通卡特尔账房，这一趟第 " + _ledgerWins + " 次：黑市 +" + Cfg.RepLedgerCleared + "（结算时算，受每趟最多加管）");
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


        internal static bool NobodyToAnswer { get { return _location != null && string.IsNullOrEmpty(_location.Owner); } }


        internal static void NoteLostTold() { _lostTold = true; }


        private static bool Recognized(Battle b) { return !b.Masked && b.Witnesses().Count > 0; }





        internal static bool RepLossFree { get { return Cfg.CartelNoRepLoss && _route != null && _route.SiteId == Sites.CartelId; } }


        private static int TheftNow(Battle cur)
        {
            if (_location == null || _location.Owner == null) return 0;
            bool spotted = _spotted || (cur != null && cur.CoverBlown);
            bool seen = _seen || (cur != null && cur.Stats.TheftSeen > 0);
            return Economy.Theft(_stolenValue, spotted, seen, Cfg);
        }





        internal static RepTrip RepNow(Battle cur)
        {
            var all = new List<Incident>(_incidents);
            if (cur != null)
                foreach (Incident x in cur.Incidents()) { Incident y = x; y.Room = _roomSeq; all.Add(y); }
            return Repute.Trip(all, _location != null ? _location.Owner : null, TheftNow(cur), Cfg, RepLossFree, _ledgerWins,
                !_recognized && (cur == null || !Recognized(cur)), Perks.Has(Perks.RobinHood));
        }




        private static void RepFinish(bool down)
        {
            if (down && !_insured) ProbeLog.Try("头巾丢了", NoteScarfLost);
            _theftRep = 0;
            if (!down && _location != null && _location.Owner != null)
            {
                _theftRep = Economy.Theft(_stolenValue, _spotted, _seen, Cfg);
                ProbeLog.Line("[盗窃] 货值 " + _stolenValue + "，被发现过=" + _spotted + "，翻箱子被看见=" + _seen + "，扣 " + Aftermath.FactionName(_location.Owner) + " " + _theftRep);
            }
            _repTrip = Repute.Trip(_incidents, _location != null ? _location.Owner : null, _theftRep, Cfg, RepLossFree, _ledgerWins, !_recognized, Perks.Has(Perks.RobinHood));
            ProbeLog.Line("[声望] 打折前 " + RepText(_repTrip.Raw) + "；打折后 " + RepText(_repTrip.Discounted) + "；封顶后 " + RepText(_repTrip.Final)
                + "；整趟没人认出=" + _repTrip.Unrecognized + "，死了人=" + _repTrip.Died + "，最多扣 " + _repTrip.LossCap + "；减半的房间 " + _repTrip.NoWitnessRooms + "（其中靠头巾 " + _repTrip.MaskedRooms + "）" + (_repTrip.Capped.Count > 0 ? "；封顶的派系 " + string.Join("、", _repTrip.Capped.ToArray()) : "")
                + (_repTrip.GainCapped.Count > 0 ? "；加分封顶的派系 " + string.Join("、", _repTrip.GainCapped.ToArray()) : "")
                + (_repTrip.LedgerRep != 0 ? "；打通账房 黑市 +" + _repTrip.LedgerRep : "")
                + (_repTrip.Waived.Count > 0 ? "；袭击卡特尔不损失声望，免扣 " + string.Join("、", _repTrip.Waived.ToArray()) : ""));

            bool cartelSite = _route != null && _route.SiteId == Sites.CartelId;
            Repute.CartelGloat(_repTrip, cartelSite, _rng, Cfg);
            if (_repTrip.GloatFaction != null)
                ProbeLog.Line("[声望] 乐见卡特尔倒霉：" + Aftermath.FactionName(_repTrip.GloatFaction) + " +" + _repTrip.GloatRep + "（黑市本趟 " + (Get(_repTrip.Final, Factions.BlackMarket)) + "）");
            _repRefused.Clear();
            _repApplied = Aftermath.ApplyReputation(new Dictionary<string, int>(_repTrip.Final), Cfg, _repRefused);

            if (_repTrip.Unrecognized && _repTrip.Died && !_devRoute && _location != null && _location.Owner != null)
            {
                TargetBoard.LockAlert(_location, Cfg);
                WildCalm.Sync(_location);
                _alertLocked = true;
            }
        }

        private static string Signed(int v) { return v > 0 ? "+" + v : v.ToString(); }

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
            _perfect = owned && !down && !_spotted && !_hurtAny && _incidents.Count == 0 && _roomsDone >= 1;
            ProbeLog.Line("[完美潜行] " + (_perfect ? "是" : "不是") + "（有失主 " + owned + "，倒下 " + down + "，被发现过 " + _spotted + "，动过手 " + _hurtAny + "，记的笔 " + _incidents.Count + "，做完 " + _roomsDone + " 间）");
            if (!_perfect) return;

            _perfectHeat = 0;
            foreach (KeyValuePair<GameItem, KeyValuePair<long, int>> kv in _boxTheft)
            {
                if (kv.Value.Value <= 0 || kv.Key == null) continue;
                GameItem it = kv.Key;
                ProbeLog.Try("完美潜行：去掉赃物标记", () => StolenHelper.RemoveStolenStatus(it));
                _perfectHeat++;
            }
            _hotCount = 0;
            ProbeLog.Line("[完美潜行] 撤掉热度 " + _perfectHeat + " 件");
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
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert", alertBefore);
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".alert_day", Economy.AlertRecordDay(ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".alert_day", 0), today));
            ProbeLog.Line("[完美潜行] " + card.Name + " 的戒备退回 " + alertBefore + "，记在第 " + today + " 天");
            WildCalm.Sync(card);
        }


        internal static bool Scouted(LocationCard card)
        {
            return card != null && ModHelper.GetModDataInt(NightRunMod.Id, card.Id + ".scouted", 0) > 0;
        }

        internal static void SetScouted(LocationCard card, bool on)
        {
            if (card == null) return;
            ModHelper.SetModDataInt(NightRunMod.Id, card.Id + ".scouted", on ? 1 : 0);
            ProbeLog.Line("[踩点] " + card.Name + (on ? " 记下踩过点：下次自己挑入口" : " 踩点用掉了"));
        }


        private static void ScoutOnDepart()
        {
            _scoutPick = false;
            if (_devRoute || _location == null || _route == null || !_route.Net || _route.Entries.Count < 2) return;
            if (!Scouted(_location)) return;
            _scoutPick = true;
            ProbeLog.Line("[踩点] " + _location.Name + " 踩过点：这一趟入口自己挑（抽到的 " + _route.Entry + " 先不算）");
        }


        internal static void PickEntry(int i)
        {
            if (!PickingEntry || i < 0 || i >= _route.Entries.Count) return;
            _route.SetEntry(i);
            _scoutPick = false;
            LocationCard card = _location;
            _note = Loc.T("nightrun.run.arrived", card.Name);
            ProbeLog.Try("踩点用掉", () => SetScouted(card, false));
            ProbeLog.Line("[踩点] 挑了入口 " + i);
            ProbeLog.Try("重画路线图", ShowRoute);
        }
    }
}
