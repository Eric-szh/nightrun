using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{
    internal static partial class RunSession
    {












        private static bool _refundTonight, _refundByQuota;
        private static int _leftDay = -1, _leftOutingDay, _leftVisits = 1;
        private static bool _leftWent;


        public static void NoteShutterClosed()
        {
            _refundTonight = false;
            ProbeLog.Try("交通配额：登记", CompatTransitQuota.Ensure);
            ProbeLog.Flush();
        }





        public static void NoteLeavingStore()
        {
            ProbeLog.Try("记出门前的值", () =>
            {
                if (MapUIManager.Instance != null && MapUIManager.Instance.Current != null) return;
                PlayerStore ps = PlayerStore.Instance;
                _leftDay = StoreStation.Instance.dayCounter;
                _leftOutingDay = ps.lastAfterhourOutingDay;
                _leftWent = ps.healthData != null && ps.healthData.wentToAfterhoursLastNight;
                _leftVisits = ps.visitLeftTonight;
                ProbeLog.Line("[出门] 第 " + _leftDay + " 天：上次外出是第 " + _leftOutingDay + " 天，昨晚外出 " + _leftWent + "，今晚可外出 " + _leftVisits + " 次");
            });
            ProbeLog.Flush();
        }





        public static void RefundSkippedNight()
        {
            ProbeLog.Try("交通配额：回店", CompatTransitQuota.OnHome);
            if (!_refundTonight) return;
            _refundTonight = false;
            ProbeLog.Try("退还当晚外出", () =>
            {
                PlayerStore ps = PlayerStore.Instance;
                int day = StoreStation.Instance.dayCounter;
                bool known = _leftDay == day;

                if (!_refundByQuota) ps.visitLeftTonight = Math.Max(ps.visitLeftTonight, known ? _leftVisits : 1);
                if (ps.healthData != null) ps.healthData.wentToAfterhoursLastNight = known && _leftWent;
                if (known) ps.lastAfterhourOutingDay = _leftOutingDay;
                ProbeLog.Line("[回店] 今晚不外出：退还当晚外出，" + (_refundByQuota ? "可外出次数由交通配额回店后自己写" : "可外出 " + ps.visitLeftTonight + " 次") + "，昨晚外出 " + (ps.healthData != null && ps.healthData.wentToAfterhoursLastNight)
                    + "，上次外出 " + (known ? "第 " + ps.lastAfterhourOutingDay + " 天（出门时记的）" : "没记到，未改（第 " + ps.lastAfterhourOutingDay + " 天）"));
            });
            ProbeLog.Flush();
        }


        public static bool DevSkipTonight()
        {
            if (!Active || _route != null || _battle != null) return false;
            SkipTonight();
            return true;
        }




        internal const string ChallengeIntroKey = "nightrun.challenge_intro";


        private static string _challengeNote = "";







        internal static List<string> ChallengeKeysFor(LocationCard card)
        {
            string id = card != null ? card.Id : null;
            List<string> keys = Challenge.Effective(TargetBoard.ReadChallenge(card), id, id != null && BossClearedAt(id));
            if (_insured) keys = Challenge.WithLevel(keys, Challenge.NoInsure, 0);
            return keys;
        }


        internal static void OpenChallenge(LocationCard card)
        {
            if (_route != null || !Active || card == null || StoreShelf.IsOpen || LookWindow.IsOpen || ChallengeWindow.IsOpen) return;
            bool seen = false;
            ProbeLog.Try("读挑战提示弹过没有", () => seen = ModHelper.GetModDataInt(NightRunMod.Id, ChallengeIntroKey, 0) > 0);
            if (!seen)
            {
                ChallengeWindow.OpenIntro(() =>
                {
                    ProbeLog.Try("记挑战提示弹过", () => ModHelper.SetModDataInt(NightRunMod.Id, ChallengeIntroKey, 1));
                    OpenChallengeWindow(card);
                });
                ProbeLog.Flush();
                return;
            }
            OpenChallengeWindow(card);
        }

        private static void OpenChallengeWindow(LocationCard card)
        {
            if (_route != null || !Active) return;
            ChallengeWindow.Open(card, TargetBoard.ReadChallenge(card), _insured, Cfg,
                keys =>
                {
                    TargetBoard.WriteChallenge(card, keys);
                    _challengeNote = "";
                    if (Active && _route == null) ShowBoard();
                },
                () => { if (Active && _route == null) ShowBoard(); });
            ProbeLog.Flush();
        }





        private static bool ChallengeLetsGo(LocationCard card)
        {
            List<string> chal = ChallengeKeysFor(card);
            if (!Challenge.Has(chal, Challenge.Light)) return true;
            int filled = 0;
            bool weapon = true;
            var names = new List<string>();
            ProbeLog.Try("看两只手", () =>
            {
                for (int h = 0; h < 2; h++)
                {
                    GameItem it = GearWindow.ItemIn(h);
                    if (it == null) continue;
                    filled++;
                    names.Add(it.name);
                    int o = _carried != null ? _carried.OptionOf(it) : -1;
                    if (o < 0 || _carried.Options[o].Held == null || _carried.Options[o].Held.Weapon == null) weapon = false;
                }
            });
            if (!Challenge.LightBlocks(chal, filled, weapon)) return true;
            _challengeNote = Loc.T("nightrun.run.challenge_light_block");
            ProbeLog.Line("[挑战] 轻装：手上 " + filled + " 件（" + string.Join("、", names.ToArray()) + "）" + (weapon ? "" : "，有不是武器的") + "，不让出发");
            ShowBoard();
            ProbeLog.Flush();
            return false;
        }


        internal static bool LightLocked { get { return Active && _route != null && Challenge.LightLocks(_route.Challenge); } }


        internal static string DevChallengeNote { get { return _challengeNote; } }


        internal static void DevSetChallenge(LocationCard card, IEnumerable<string> keys)
        {
            TargetBoard.WriteChallenge(card, keys);
            _challengeNote = "";
            if (Active && _route == null && TargetBoard.IsOpen) ShowBoard();
        }



        private static bool StorageBayLetsGo()
        {
            if (ModSettings.CarryStorageBay || EmporiumEntry.Instance == null) return true;
            GameItem bay = null;
            ProbeLog.Try("查带着的储藏区", () =>
            {
                foreach (GameItem g in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())
                    if (g != null && IsStorageBay(g.identifier)) { bay = g; break; }
            });
            if (bay == null) return true;
            GearHint(Rules.Loc.T("nightrun.board.no_storage_bay"));
            return false;
        }


        private static bool IsStorageBay(string id)
        {
            return id != null && (id.Contains("storage_bay") || id.StartsWith("smuggler_bay") || id == "hypertech_bay") && !id.Contains("expansion_kit");
        }

        private static void StartRun(LocationCard card, int alert)
        {
            if (!NRD.DirectorHost.Native)
            {
                StartRunBase(card, alert);
                return;
            }
            bool hiveDepartureState = default;
            try
            {
                bool runBase = NRD.HiveDeparture.Allow(card, out hiveDepartureState);
                if (runBase) StartRunBase(card, alert);
            }
            finally
            {
                NRD.HiveDeparture.Restore(hiveDepartureState);
            }
        }

        private static void StartRunBase(LocationCard card, int alert)
        {
            if (HeadingHome) return;

            if (!card.Open)
            {
                ProbeLog.Line("[门槛] " + card.Name + " 尚未开放，不出发");
                return;
            }
            if (!ChallengeLetsGo(card)) return;
            if (!StorageBayLetsGo()) return;
            if (!PayInsuranceAtDeparture(card)) return;
            _challengeNote = "";
            List<string> challenge = ChallengeKeysFor(card);
            CloseShelf("出发", false);
            ProbeLog.Try("登记库存来的", () => SyncShelfCarried("出发"));
            ProbeLog.Try("出发清扫库存来的东西", () => StoreShelf.SweepToStore());
            ProbeLog.Try("库存来的登记收尾", () => FinishShelfCarried("出发"));
            ProbeLog.Try("预设：拿到身上的不再记着", () => PrunePulled("出发"));
            TargetBoard.SetShown(true);
            _refundTonight = false;
            ProbeLog.Try("交通配额：撤销退还", CompatTransitQuota.CancelSkip);
            _location = card;
            _alert = alert;
            TargetBoard.Close();
            ProbeLog.Section("出发去 " + card.Name + "，戒备 " + alert + " 档，" + (_insured ? "有保险" : "没保险"));
            NightMusic.Site(card.Id);
            RepCapsRead();

            ProbeLog.Try("记装备预设", () =>
            {
                string preset = GameBridge.EncodeEntries(GameBridge.CarriedEntries());
                WritePreset(preset);
                ProbeLog.Line("[预设] 记下：" + preset);
            });

            ProbeLog.Try("记戒备", () => TargetBoard.RecordVisit(card, alert, Cfg));

            ProbeLog.Try("记出发过", Mentor.NoteDeparted);





            ProbeLog.Try("出发前重读枪", () => GameBridge.RefreshGuns(_carried, Cfg, null, "出发"));
            ProbeLog.Try("装弹匣", () => { GameBridge.LoadMagazines(_carried); _carried.StoreHands(_state); });
            ProbeLog.Try("看踩点的种子", () => ScoutBegin(card));

            _route = RollTrip(card, alert, challenge, _rng);
            _exitUsed = -1;
            _exitRoute = null;
            ResetAmbush("出发");
            ProbeLog.Try("今晚的特殊情况", () =>
            {
                string newsId;
                TonightKind k = TargetBoard.TonightOf(card, Cfg, out newsId);
                ProbeLog.Line("[今晚] " + card.Name + "：" + Tonight.KeyOf(k) + (newsId != null ? "（原版事件 " + newsId + "）" : ""));
                int wound = _state != null ? Challenge.ApplyLoadout(_route, _state, Cfg) : 0;
                if (_route.Challenge.Count > 0)
                    ProbeLog.Line("[挑战] " + Challenge.Encode(_route.Challenge) + "，共 " + Challenge.Total(_route.Challenge, card.Id, Cfg) + " 点；敌人生命 " + _route.ChallengeHpPct + "%、伤害 "
                        + _route.ChallengeDamagePct + "%、多走 " + _route.ChallengeMoveBonus + " 格、" + (_route.ChallengeEnemyFirst ? "先手" : "不先手") + "、" + (_route.ChallengeWary ? "开局提防" : "不提防")
                        + "；医疗品回血 " + _route.ChallengeHealPct + "%；旧伤扣了 " + wound + " 点");
                foreach (RouteNode n in _route.Nodes)
                    if (n.TonightExtra + n.TonightFewer + n.TonightToGun + n.TonightToPipe + n.TonightReturners + n.ChallengeArmored > 0 || (k == TonightKind.FreshTrash || k == TonightKind.Crowded || Challenge.Has(_route.Challenge, Challenge.Crowded)) && n.Extra > 0)
                        ProbeLog.Line("[今晚] #" + n.Id + "：多 " + n.TonightExtra + " 人，少 " + n.TonightFewer + " 人，换枪 +" + n.TonightToGun + " / -" + n.TonightToPipe
                            + "，之后回来 " + n.TonightReturners + " 人，鼠洞多 " + n.Extra + " 只（含戒备），披甲 " + n.ChallengeArmored + " 人（含挑战）");
            });
            if (LightLocked)
            {
                GearWindow.RefreshHandTips();
                ProbeLog.Line("[挑战] 轻装：这一趟两只手锁着（左手 " + (GearWindow.ItemIn(0) != null ? GearWindow.ItemIn(0).identifier : "空") + "，右手 " + (GearWindow.ItemIn(1) != null ? GearWindow.ItemIn(1).identifier : "空") + "）");
            }
            _devRoute = false;

            foreach (RouteNode n in _route.Nodes)
                if (n.Alarm != null) ProbeLog.Line("[警报] #" + n.Id + " " + KindName(n) + " 装有报警器，在 " + n.Alarm.Cell);

            ProbeLog.Try("读手气", () =>
            {
                _luck = LuckFile.Load(DevInspect.Running || DevAutoTest.Active);
                _lootTrip = _luck.BeginTrip(Cfg);
                if (_lootTrip.Guarantee) ProbeLog.Line("[掉落] 已连续 " + _luck.DryTrips + " 趟没见过抢手货：这一趟核心房的目标箱保证一件");
            });
            PlanBoxes();

            ulong tonightSeed = _rng.NextU64();
            ProbeLog.Try("今晚的箱子", () => ApplyTonightBoxes(tonightSeed));
            ProbeLog.Line("[路线] 地点 " + _route.SiteId + "，抽到的图 " + _route.MapId + "「" + _route.MapName + "」，检修通道的键 " + _route.ShortcutKey);


            ProbeLog.Try("读检修通道", () => _route.ShortcutOpen = ModHelper.GetModDataInt(NightRunMod.Id, _route.ShortcutKey, 0) > 0);
            foreach (RouteNode n in _route.Nodes)
                ProbeLog.Line("[路线] #" + n.Id + " 第 " + (n.Layer + 1) + " 列 " + KindName(n) + (n.Side ? "（旁支）" : "") + " 危险 " + n.Danger
                    + (n.Extra > 0 ? " 戒备多 " + n.Extra + " 只" : ""));
            foreach (RouteEdge e in _route.Edges)
                ProbeLog.Line("[路线] 线 " + NetName(e.A) + " — " + NetName(e.B) + (e.Kind == EdgeKind.Normal ? "" : " " + e.Kind));
            ProbeLog.Line("[路线] 检修通道" + (_route.ShortcutOpen ? "开着（以前打通过）" : "没开"));
            ProbeLog.Line("[路线] 抽到的入口 " + _route.Entry + "（共 " + _route.Entries.Count + " 个）；撤离点：" + string.Join("；", _route.Exits.ConvertAll(x => x.Index + " 连 #" + x.Room + "，" + x.Goods + "（" + SiteLoot.ClassName(x.Goods) + "）").ToArray()));
            foreach (RouteNode n in _route.Nodes)
                if (n.Goods != null) ProbeLog.Line("[路线] #" + n.Id + " 箱内物品：" + n.Goods + "（" + RoomGoods.Name(n.Goods) + "）");
            ProbeLog.Try("看踩点", ScoutOnDepart);
            ProbeLog.Try("踩点：数每间房的人", () => ScoutPeopleOnDepart(card, alert, challenge));
            _note = Loc.T(_scoutPick ? "nightrun.rep.arrived_pick" : "nightrun.run.arrived", card.Name);
            StartNeeds(card);
            DataRecDepart();
            ShowRoute();
            ProbeLog.Flush();
        }
    }
}
