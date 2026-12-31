using System;
using System.Collections.Generic;
using NightRun.Rules;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{

    internal static partial class BattleView
    {

        public static Func<int, int, int> OnLockOpened;
        private static int _lockLost;


        private static LockedBoxKind LockKind(Container box)
        {
            LockedBox x = box.Locked ? _b.LockedBoxOf(box.Id) : null;
            return x != null ? _b.KindOf(x) : null;
        }


        private static bool StillLocked(Container box) { return box.Locked && _b.StillLocked(_b.LockedBoxOf(box.Id)); }


        private static bool BoxSpent(Container box) { return box.Emptied && !StillLocked(box); }


        private static string LockKey(Container box)
        {
            LockedBoxKind k = LockKind(box);
            if (k.Picture == LockedBoxKind.PlainPicture) return StillLocked(box) ? k.Picture : "nr_crate_open";
            return ModPictureKey(k.Source, k.Picture);
        }

        private static void ClickLocked(Container box, Pos p, Action search)
        {
            LockedBox x = _b.LockedBoxOf(box.Id);
            LockedBoxKind k = _b.KindOf(x);
            int id = box.Id;
            Action open = () =>
            {
                string why = PlayScreen.Asked.WhyNotOpen(id);
                if (why != null) { _hint = WhyText.Of(why, ActionType.TakeApart, 0); Refresh(false); return; }
                OpenLock(id);
            };
            var own = new MenuRows();
            own.Add(Loc.T("nightrun.lockbox.menu_take_apart"), open);
            if (k.PryChance > 0 && _b.HasCrowbar)
            {
                BattleAction pry = BattleAction.PryBox(id);
                own.Add(Loc.T("nightrun.battle.tool_crowbar") + "　" + ApText(_b.PryAp(k)), () => Do(pry, WhyText.Of(PlayScreen.Asked.Quote(pry), pry)), !PlayScreen.Asked.Quote(pry).Allowed);
            }
            if (x.Layer > 0 && !box.Emptied) own.Add(Loc.T("nightrun.battle.menu_search"), search);
            if (!ThingMenu(p, own, Loc.T(k.Name), own.Labels.Count > 1)) open();
        }

        private static void OpenLock(int container)
        {
            ProbeLog.Try("收起箱子窗口", LootWindow.Close);
            ProbeLog.Try("重数拆锁的工具", RunSession.CountLockTools);
            LockWindow.Open(_b, container);
        }


        private static Battle _resumeIn;
        private static int _resumeBox, _resumeFrom;


        private static void NoteLockResume(Battle b, BattleAction a)
        {
            _resumeIn = a.Type == ActionType.EndTurn && LockWindow.IsOpen && b.OutOfApToTakeApart() ? b : null;
            if (_resumeIn != null) { _resumeBox = LockWindow.Box; _resumeFrom = b.Events.Count; }
        }


        internal static void LockResumeTick()
        {
            if (_resumeIn == null || _playing || _introOn || AskQueue.IsOpen) return;
            Battle b = _resumeIn;
            _resumeIn = null;
            if (b != PlayScreen.Truth || b.IsOver || !b.MayResumeTakingApart(_resumeBox, _resumeFrom)) return;
            ProbeLog.Line("[上锁箱子] 轮到你了：接着拆箱子 " + _resumeBox + "（看板 1511）");
            OpenLock(_resumeBox);
        }


        internal static void TakeApart(int container, int part)
        {
            BattleAction a = BattleAction.TakeApart(container, part);
            Do(a, WhyText.Of(PlayScreen.Asked.Quote(a), a));
        }

        private static string LockTip(Container box)
        {
            LockedBox x = _b.LockedBoxOf(box.Id);
            LockedBoxKind k = _b.KindOf(x);
            string s = Loc.T(k.Name) + "\n" + Loc.T(x.Layer == 0 ? "nightrun.lockbox.tip_locked" : box.Emptied ? "nightrun.lockbox.tip_inner_emptied" : "nightrun.lockbox.tip_inner");
            LockBoard d = StillLocked(box) ? x.Board(k, x.Layer) : null;
            int locks = d != null ? d.LocksLeft(x.Off(x.Layer)) : 0;
            if (locks > 0) s += "\n" + Loc.T("nightrun.lockbox.tip_locks_left", locks);

            if (_b.Private && !x.Free) s += "\n" + (x.Hired ? Loc.T("nightrun.lockbox.tip_hired")
                : Loc.T("nightrun.battle.tip_box_private") + (_b.TheftWitnesses().Count > 0 ? "\n" + Loc.T("nightrun.lockbox.tip_watched") : ""));
            s += "\n" + Lb(Loc.T("nightrun.lockbox.tip_apart_label")) + Loc.T("nightrun.lockbox.tip_apart", _b.ChoreCost, k.PerAp, k.WrongRuin);
            if (k.PryChance > 0) s += "\n" + Lb(Loc.T("nightrun.battle.tip_door_crowbar_label")) + Loc.T("nightrun.cartel.tip_shutter_crowbar", _b.PryAp(k), k.PryChance) + Loc.T("nightrun.lockbox.tip_ruin", k.PryRuin) + AlertTail(_b.PryAlert(x));
            return WithHelp(s + XrayLine(box.Id), new List<string> { Loc.T("nightrun.battle.tip_shelf_down_help") });
        }

        private static string LockDescribe(BattleEvent e)
        {
            if (e.Type == EventType.LockPryFailed) return Loc.T("nightrun.lockbox.log_pry_failed");
            LockOpen how = _b.LockedBoxOf(e.TargetId).How(e.Amount);
            string s = Loc.T(how == LockOpen.Clean ? "nightrun.lockbox.log_open" : how == LockOpen.Wrong ? "nightrun.lockbox.log_wrong" : "nightrun.lockbox.log_pried");
            if (e.Amount + 1 < _b.KindOf(_b.LockedBoxOf(e.TargetId)).Layers.Length)
                s = how == LockOpen.Clean ? Loc.T("nightrun.lockbox.tip_inner") : Loc.T("nightrun.run.join2", s, Loc.T("nightrun.lockbox.tip_inner"));
            return _lockLost > 0 ? Loc.T("nightrun.run.join2", s, Loc.TN("nightrun.lockbox.log_ruined", _lockLost, _lockLost)) : s;
        }


        private static void LockSound(LockPartKind kind)
        {
            EmporiumAudioPlayer p = EmporiumAudioPlayer.Instance;
            if (p != null) (kind == LockPartKind.Wire ? p.wirecutter : p.ratchet).Play();
        }
    }
}
