using System;
using System.Collections.Generic;
using NightRun.Rules;

namespace NightRun
{





    internal static partial class RunSession
    {

        private static int[] _drItems0;
        private static Dictionary<int, int> _drAmmo0;

        private static void DataRecDepart()
        {
            ProbeLog.Try("数据记录：出发", () =>
            {
                _drItems0 = _state != null ? (int[])_state.Items.Clone() : null;
                _drAmmo0 = _state != null ? new Dictionary<int, int>(_state.Ammo) : null;
                DataRec.Depart(DrDeparture());
            });
        }

        private static void DataRecRoomIn(RouteNode n)
        {
            if (DataRec.Current == null || n == null) return;
            ProbeLog.Try("数据记录：进房间", () => DataRec.RoomIn(DataRec.Obj(
                "node", n.Id, "layer", n.Layer, "kind", n.Kind.ToString(), "core", n.Core, "side", n.Side, "danger", n.Danger,
                "revisit", n.Memory != null, "before", DrState(_state))));
        }


        private static void DataRecRubble(string how, string result)
        {
            if (DataRec.Current == null) return;
            ProbeLog.Try("数据记录：过塌方", () => DataRec.Current.Rubble.Add(DataRec.Obj(
                "to_node", _rubbleNode != null ? (object)_rubbleNode.Id : null, "how", how, "result", result, "after_rooms", DataRec.Current.Rooms.Count)));
        }



        private static RoomRecorder _rec;
        private static Battle _recBattle;


        internal static RoomRecorder Rec { get { return _battle != null && ReferenceEquals(_battle, _recBattle) ? _rec : null; } }





        internal static void RecMark(string label)
        {
            RoomRecorder r = Rec;
            if (r == null) return;
            r.Sync(_battle);
            r.Note(label);
        }





        private static bool RecUtilityChanged()
        {
            RecMark("辅助格");
            bool changed = ArmorTakenOff();
            changed |= UtilityChanged();
            RecFlush();
            return changed;
        }




        private static bool RecPutOn()
        {
            RecMark("清场后装上");
            bool changed = ArmorPutOn();
            RecFlush();
            return changed;
        }


        internal static void RecFlush()
        {
            RoomRecorder r = Rec;
            if (r == null) return;
            r.Sync(_battle);
            r.Note(null);
        }





        private static void DataRecRecStart(RoomSetup setup, ulong seed)
        {
            _rec = null;
            _recBattle = null;
            if (_battle == null) return;
            bool trip = DataRec.Current != null && DataRec.Current.OpenRoom != null;
#if !NR_RELEASE

            if (!trip && !_devRoute) return;
#else
            if (!trip) return;
#endif
            Battle b = _battle;
            ProbeLog.Try("数据记录：开逐步记录", () => { _rec = RoomRecorder.Start(b, setup, seed, null); _recBattle = b; });
        }

#if !NR_RELEASE

        internal static string DevRoomRec(out bool ok)
        {
            ok = false;
            if (DataRec.Current != null && DataRec.Current.OpenRoom != null) return "这一趟在记数据，记录出门时写进去，这里不交（用 goto room 进房）";
            RoomRecorder rec = Rec;
            if (rec == null) return "没有逐步记录（要用 goto room 进房）";
            string json = rec.Finish(_battle);
            if (json == null) return "这间房的记录已经交出过了，重新 goto room";
            if (rec.Broken) return "记录器出错：" + rec.Error;
            ok = true;
            return json;
        }
#endif

        private static void DataRecRoomOut(Battle b)
        {
            RoomRecorder rec = b != null && ReferenceEquals(b, _recBattle) ? _rec : null;
            _rec = null;
            _recBattle = null;
            if (DataRec.Current == null || b == null) return;
            ProbeLog.Try("数据记录：出房间", () =>
            {
                BattleStats s = b.Stats;
                string replay = null, replayErr = null;
                if (rec == null) replayErr = "没有逐步记录";
                else
                {
                    ProbeLog.Try("数据记录：收逐步记录", () => replay = rec.Finish(b));
                    if (replay == null) replayErr = "逐步记录收尾没交出片段";
                    else if (rec.Broken) replayErr = rec.Error;
                    ProbeLog.Line("[数据记录] 这间房逐步记了 " + rec.Steps + " 步" + (rec.Broken ? "，记录器出错：" + rec.Error : ""));
                }
                DataRec.RoomOut(DataRec.Obj(
                    "outcome", b.Outcome.ToString(), "objective_done", b.ObjectiveDone,
                    "stats", DataRec.Obj("rounds", s.Rounds, "kills", s.Kills, "enemy_attacks", s.EnemyAttacks, "enemy_hits", s.EnemyHits,
                        "damage_taken", s.DamageTaken, "bled_hp", s.BledHp, "shoot_actions", s.ShootActions, "bullets_fired", s.BulletsFired,
                        "bullets_hit", s.BulletsHit, "jams", s.Jams, "melee_swings", s.MeleeSwings, "melee_hits", s.MeleeHits,
                        "ammo_used", s.AmmoUsed, "bandages_used", s.BandagesUsed, "containers_searched", s.ContainersSearched,
                        "noticed", s.Noticed, "spotted", s.Spotted, "theft_seen", s.TheftSeen),
                    "after", DrState(_state),

                    "replay", replay != null ? new MiniJson.Raw(replay) : null, "replay_error", replayErr));
            });
        }

        private static void DataRecFinish(bool down, bool gaveUp, int lootCount, int lootLost)
        {
            if (DataRec.Current == null) { RecWrote("abandoned", "没有数据记录"); return; }
            ProbeLog.Try("数据记录：结算", () =>
            {
                var visited = new List<object>();
                foreach (object r in DataRec.Current.Rooms)
                {
                    var d = r as Dictionary<string, object>;
                    if (d != null && d.ContainsKey("node") && d["node"] != null) visited.Add(d["node"]);
                }
                bool abandoned = _route != null && !down && (_route.Current < 0 || gaveUp);
                RecWrote("abandoned", _route == null ? "没有路线" : abandoned ? "算放弃" : "不算放弃");
                Dictionary<string, object> route = _route == null ? null : DataRec.Obj(
                    "site", _route.SiteId, "map", _route.MapId, "visited", visited, "rubble", DataRec.Current.Rubble, "finished", _route.Finished, "shortcut_open", _route.ShortcutOpen,
                    "alarm_raised", _route.AlarmRaised,

                    "entry", _route.Net ? (object)_route.Entry : null, "exit", !down && ExitUsed >= 0 ? (object)ExitUsed : null, "abandoned", abandoned);
                var rep = new Dictionary<string, object>();
                if (_trip.RepApplied != null) foreach (KeyValuePair<string, int> kv in _trip.RepApplied) rep[kv.Key] = kv.Value;
                var consumed = new Dictionary<string, object>();
                if (_drItems0 != null && _state != null)
                    for (int i = 0; i < _drItems0.Length && i < _state.Items.Length; i++)
                        if (_drItems0[i] != _state.Items[i]) consumed[((ItemKind)i).ToString()] = _drItems0[i] - _state.Items[i];
                var ammoUsed = new Dictionary<string, object>();
                if (_drAmmo0 != null && _state != null)
                {
                    var keys = new HashSet<int>(_drAmmo0.Keys);
                    foreach (int k in _state.Ammo.Keys) keys.Add(k);
                    foreach (int k in keys)
                    {
                        int a, c;
                        _drAmmo0.TryGetValue(k, out a);
                        _state.Ammo.TryGetValue(k, out c);
                        if (a != c) ammoUsed[k.ToString()] = a - c;
                    }
                }
                var settlement = DataRec.Obj(
                    "rooms_done", _trip.RoomsDone, "loot_found", lootCount, "loot_lost", lootLost, "lost_gear", _end.LostGear,
                    "wound_points", _end.WoundPoints, "wound_now", _end.WoundNow, "kit_kept", _end.KitKept,
                    "reputation", rep, "theft_rep", _trip.TheftRep, "stolen_value", _loot.Stolen, "spotted", TripSpotted, "seen", TripSeen, "hot_count", _loot.Hot,
                    "captives", DataRec.Obj("thieves_caught", _end.BountyHeads, "bounty_paid", _end.BountyPaid, "thieves_killed", _end.ThievesKilled),
                    "spent", DataRec.Obj("insurance_fee", _trip.FeePaid, "consumed", consumed, "ammo_used", ammoUsed),
                    "state_end", DrState(_state));
                DataRec.Finish(down ? "downed" : "extracted", route, settlement, down ? null : _loot.All);
            });
        }



        private static Dictionary<string, object> DrDeparture()
        {
            var d = new Dictionary<string, object>();
            d["day"] = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            d["difficulty"] = DataRec.Difficulty();
            d["location"] = _location != null ? _location.Id : null;
            d["location_tier"] = _location != null ? _location.Tier : -1;
            d["alert"] = _alert;

            d["loot_value_pct"] = _trip.LootPlan != null ? _trip.LootPlan.Report.ValuePct : ModSettings.LootValuePct(_location != null ? _location.Id : null);

            d["loot_count_pct"] = _trip.LootPlan != null ? _trip.LootPlan.Report.CountPct : ModSettings.LootCountPct(_location != null ? _location.Id : null);
            string newsId = null;
            string tonight = null;
            ProbeLog.Try("数据记录：今晚", () => tonight = _location != null ? Tonight.KeyOf(TargetBoard.TonightOf(_location, Cfg, out newsId)) : null);
            d["tonight"] = tonight;
            d["tonight_news"] = newsId;
            d["challenge"] = _route != null ? new List<object>(_route.Challenge.ConvertAll(x => (object)x)) : new List<object>();
            d["challenge_points"] = _route != null && _location != null ? Challenge.Total(_route.Challenge, _location.Id, Cfg) : 0;
            d["map"] = _route != null ? _route.MapId : null;
            DrNet(d);
            d["shortcut_open"] = _route != null && _route.ShortcutOpen;
            d["insured"] = _trip.Insured;
            d["insurance_fee"] = _trip.FeePaid;
            d["state"] = DrState(_state);
            d["wounds"] = DrWounds();
            d["addiction"] = DrAddiction();
            d["skills"] = DrSkills(_state);
            d["perks"] = DataRec.Perks();
            d["startScenarioId"] = ModHelper.GetStartingScenarioId();
            string backpack = null;
            d["items"] = DrItems(out backpack);
            d["backpack"] = backpack;
            return d;
        }


        private static Dictionary<string, object> DrState(Rules.Loadout s)
        {
            if (s == null) return null;
            var items = new Dictionary<string, object>();
            for (int i = 0; i < s.Items.Length; i++) if (s.Items[i] != 0) items[((ItemKind)i).ToString()] = s.Items[i];
            var usesLeft = new Dictionary<string, object>();
            if (s.UsesLeft != null) for (int i = 0; i < s.UsesLeft.Length; i++) if (s.UsesLeft[i] != 0) usesLeft[((ItemKind)i).ToString()] = s.UsesLeft[i];
            var ammo = new Dictionary<string, object>();
            foreach (KeyValuePair<int, int> kv in s.Ammo) if (kv.Value != 0) ammo[kv.Key.ToString()] = kv.Value;
            var cells = new List<object>();
            if (s.Cells != null) foreach (CellCharge c in s.Cells) cells.Add(DataRec.Obj("type", c.Type, "energy", c.Energy, "max", c.MaxEnergy, "per_shot", c.PerShot, "shots", c.Shots, "cap", c.Cap));
            return DataRec.Obj(
                "hp", s.Hp < 0 ? Cfg.PlayerMaxHp : s.Hp, "hp_max", s.MaxHp(Cfg), "pain", s.Pain, "bleeding", BleedState.Now(s.States), "bleed_left", BleedState.LeftOf(s.States),
                "stamina", s.Stamina, "luck", s.Luck, "salts_used", SaltsState.Spent(s.States), "light_injury", s.LightInjury, "heavy_injury", s.HeavyInjury,
                "armor", s.Worn != null ? s.Worn.Length : 0, "armor_dur", RunSession.SumDur(s.Worn), "flat_armor", s.FlatArmor, "armor_weight", s.ArmorWeight.ToString(),
                "passives", s.Passives.ToString(), "uses_left", usesLeft.Count > 0 ? usesLeft : null,
                "needs", s.Needs == null ? null : DataRec.Obj("fed", s.Needs.Fed, "water", s.Needs.Water, "sick", s.Needs.Sick, "poisoned", s.Needs.Poisoned,
                    "appetite_rooms", s.Needs.AppetiteRooms, "chewing", s.Needs.Chewing),
                "intake", s.Intake == null ? null : DataRec.Obj("daze", s.Intake.Daze, "poisoned", s.Intake.Poisoned, "lock_rounds", s.Intake.LockRounds, "lock_room", s.Intake.LockRoom),
                "left", DrHeld(s.Left), "right", DrHeld(s.Right),
                "items", items, "ammo", ammo, "cells", cells);
        }

        private static Dictionary<string, object> DrHeld(HeldItem h)
        {
            if (h == null) return null;
            WeaponSpec w = h.Weapon;
            return DataRec.Obj("weapon", w != null ? w.Id : null, "light", h.IsLight, "loaded", h.Loaded, "jammed", h.Jammed,
                "rounds", h.Rounds.ToString(), "care", w != null ? w.Care : 0);
        }


        private static Dictionary<string, object> DrWounds()
        {
            if (!PlayerStore.HasInstance || PlayerStore.Instance.healthData == null) return null;
            HealthData h = PlayerStore.Instance.healthData;
            return DataRec.Obj("state", h.woundState, "fresh", h.isWoundedFresh, "stable", h.isWoundStable);
        }


        private static Dictionary<string, object> DrAddiction()
        {
            var d = new Dictionary<string, object>();
            int[] dep = null;
            ProbeLog.Try("数据记录：依赖值", () => dep = Drugs.LoadDep());
            for (int i = 0; i < 3; i++)
            {
                Habit h = (Habit)i;
                bool addicted = false;
                int ii = i;
                ProbeLog.Try("数据记录：成瘾", () => addicted = Drugs.Addicted(h));
                d[h.ToString().ToLowerInvariant()] = DataRec.Obj("dependence", dep != null && ii < dep.Length ? dep[ii] : 0, "addicted", addicted);
            }
            return d;
        }


        private static Dictionary<string, object> DrSkills(Rules.Loadout s)
        {
            if (s == null) return null;
            Func<HeldItem, object> gear = h => h == null || h.Weapon == null ? null : (object)DataRec.Obj(
                "red_dot", h.Weapon.RedDot, "grip_gel", h.Weapon.GripGel, "night_owl", h.Weapon.NightOwl, "tactical_light", h.Weapon.TacticalLight,
                "laser", h.Weapon.LaserOnGun, "counter", h.Weapon.Counter, "suppressed", h.Weapon.Suppressed, "style", h.Weapon.Style);
            return DataRec.Obj("passives", s.Passives.ToString(), "utility_light", s.UtilityLight, "utility_blade", s.UtilityBlade != null ? s.UtilityBlade.Id : null,
                "utility_crowbar", s.UtilityCrowbar, "toolbox", s.Toolbox, "rat_traps", s.RatTraps, "crowbar", s.Crowbar, "wire", s.Wire, "wire_cutter", s.WireCutter,
                "left", gear(s.Left), "right", gear(s.Right));
        }





        private static List<object> DrItems(out string backpack)
        {
            backpack = null;
            var list = new List<object>();
            if (EmporiumEntry.Instance == null) return list;
            List<GameItem> all = ItemPlaces.List(PlaceRules.DataRecItems), gearItems = GearWindow.Items();
            GameItem left = GearWindow.ItemIn(0), right = GearWindow.ItemIn(1);

            var inner = new HashSet<GameItem>();
            foreach (GameItem it in all)
            {
                if (it == null || it.IsTag("BACKPACK_TAG")) continue;
                foreach (GameItem c in it.FindAllChildItems()) inner.Add(c);
            }
            foreach (GameItem it in all)
            {
                if (it == null || inner.Contains(it)) continue;
                string where;
                if (it == left) where = "hand_left";
                else if (it == right) where = "hand_right";
                else if (gearItems.Contains(it)) where = "gear";
                else if (it.IsTag("BACKPACK_TAG")) { where = "backpack"; backpack = it.identifier; }
                else
                {
                    GameItem parent = null;
                    try { parent = it.parentInventory != null ? it.parentInventory.GetParentItem() : null; } catch (Exception) { }
                    where = parent != null && parent.IsTag("BACKPACK_TAG") ? "bag" : "carried";
                }
                int count = Math.Max(1, it.unitCount);
                var d = DataRec.Obj("id", it.identifier, "count", count, "uid", it.uniqueId, "where", where, "value", GameBridge.Worth(it));
                if (!it.IsTag("BACKPACK_TAG"))
                {
                    var kids = new List<object>();
                    foreach (GameItem c in it.FindAllChildItems()) if (c != null && c != it) kids.Add(c.identifier);
                    if (kids.Count > 0) d["children"] = kids;
                }
                if (GameBridge.IsGunItem(it))
                {
                    int care = -1;
                    if (_carried != null)
                    {
                        int o = _carried.OptionOf(it);
                        if (o >= 0) care = _carried.Options[o].CareAtStart;
                    }
                    d["gun"] = DataRec.Obj(
                        "caliber", GameBridge.Tag(it, "GUN_CALIBER_TAG"),
                        "firepower", GameBridge.Tag(it, "GUN_CURRENT_FIREPOWER_TAG"),
                        "accuracy", GameBridge.Tag(it, "GUN_CURRENT_ACCURACY_TAG"),
                        "recoil", GameBridge.Tag(it, "GUN_CURRENT_RECOIL_TAG"),
                        "reliability", GameBridge.Tag(it, "GUN_CURRENT_RELIABILITY_TAG"),
                        "ergonomics", GameBridge.Tag(it, "GUN_CURRENT_ERGONOMICS_TAG"),
                        "size", GameBridge.Tag(it, "GUN_SIZE_TAG"),
                        "suppressed", GameBridge.Tag(it, "GUN_SUPPRESSED_TAG"),
                        "care", care);
                }
                list.Add(d);
            }
            return list;
        }
    }
}
