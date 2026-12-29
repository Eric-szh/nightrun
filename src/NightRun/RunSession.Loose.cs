using NightRun.Rules;

namespace NightRun
{
    internal static partial class RunSession
    {






        private static int _looseToken;

        private static void StartLooseWatch()
        {
            int token = ++_looseToken;
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => LooseTick(token));
        }

        private static void LooseTick(int token)
        {
            if (token != _looseToken || !Active || _carried == null) return;
#if !NR_RELEASE
            DevLooseRuns++;
            if (!DevLooseHold)
#endif
                LooseOnce();
            ModHelper.Delay(NightRunMod.Id, 0.5f, () => LooseTick(token));
        }

        private static void LooseOnce()
        {
            ProbeLog.Try("对箱子里包里的货", () => SettleInside(LootWindow.BoxTops()));
            ProbeLog.Try("夜行中补登", () => RegisterLoose("夜行中"));
            if (_battle != null) ProbeLog.Try("房间里重数工具", WatchRoomTools);

            if (_battle != null && !UnityEngine.Input.GetMouseButton(0)) ProbeLog.Try("房间里重看身上的东西", () => { if (_battle.Guns.Pockets.Eye.Look()) BattleView.RefreshAfterMenuClose(); });

            if (_route != null && _trip.Pulled.Count > 0) ProbeLog.Try("预设：拿到身上的不再记着", () => PrunePulled("夜行中"));
        }


        internal static void DevLooseNow()
        {
            RegisterLoose("开发");
            if (_battle != null) WatchRoomTools();
        }

        private static Battle _toolsBattle;
        private static bool _toolCrowbar, _toolWire, _toolCutter, _toolLaser;
        private static int _toolCasings;
        private static string _toolFabrics = "";
        private static string _toolKeys = "";
        private static string _toolGrenades25;






        private static void WatchRoomTools()
        {
            if (_state == null || _battle.IsOver || UnityEngine.Input.GetMouseButton(0)) return;
            CountLockTools();

            int casings = GameBridge.CountCasings();
            if (_battle.Hero.Items[(int)ItemKind.Casing] != casings)
            {
                SyncCasings();
                ProbeLog.Line("[弹壳] 房间里重数：身上 " + casings + " 枚");
                if (_toolsBattle == _battle && casings != _toolCasings) BattleView.Reopen();
            }
            _toolCasings = casings;
            if (_toolsBattle != _battle)
            {
                _toolsBattle = _battle;
                _toolLaser = _state.LaserPen;
                _toolCrowbar = _state.Crowbar; _toolWire = _state.Wire; _toolCutter = _state.WireCutter; _toolFabrics = string.Join("/", _state.FabricPcts ?? new int[0]); _toolKeys = string.Join("/", KeyCards.Copy(_state.Keys)); _toolGrenades25 = string.Join("/", UnderRounds.Norm(_state.Grenades25By));
            }
            bool bar = HasCarried(Abilities.CrowbarId), wire = HasWire(), cutter = HasCutter(), laser = GameBridge.HasLaserPen();
            int[] fabricPcts = GameBridge.FabricPcts();
            string fabrics = string.Join("/", fabricPcts);
            int[] g25 = GameBridge.CountGrenades25By();
            string grenades25 = string.Join("/", g25);
            int[] keys = GameBridge.CountKeyCards();
            string keysText = string.Join("/", keys);
            if (bar == _toolCrowbar && wire == _toolWire && cutter == _toolCutter && laser == _toolLaser && fabrics == _toolFabrics && grenades25 == _toolGrenades25 && keysText == _toolKeys) return;
            RecMark("工具");
            if (bar != _toolCrowbar) _battle.HasCrowbar = bar;
            if (wire != _toolWire) _battle.HasWire = wire;
            if (cutter != _toolCutter) _battle.HasWireCutter = cutter;
            if (laser != _toolLaser) _battle.Hero.LaserPen = laser;
            if (fabrics != _toolFabrics) { _battle.Hero.Fabrics = fabricPcts.Length; _battle.Hero.FabricPcts = fabricPcts; }
            if (keysText != _toolKeys) _battle.Hero.Keys = keys;
            if (grenades25 != _toolGrenades25) _battle.Hero.Grenades25By = g25;
            RecFlush();
            PlayScreen.Outside(OutsidePart.Bag);
            _toolCrowbar = bar; _toolWire = wire; _toolCutter = cutter; _toolLaser = laser; _toolFabrics = fabrics; _toolKeys = keysText; _toolGrenades25 = grenades25;
            ProbeLog.Line("[装备] 房间里重数工具：撬棍 " + bar + "，线缆 " + wire + "，剪线钳 " + cutter + "，玩具激光笔 " + laser + "，韧棉织物 " + fabrics + "，25 毫米榴弹 " + grenades25);
            BattleView.Reopen();
        }
    }
}
