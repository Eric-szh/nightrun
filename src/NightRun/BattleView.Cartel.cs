using System;
using System.Collections.Generic;
using NightRun.Rules;
using UnityEngine;
using UnityEngine.UI;
using EventType = NightRun.Rules.EventType;

namespace NightRun
{










    internal static partial class BattleView
    {

        internal static bool InCartel { get { return RunSession.LocationId == Sites.CartelId; } }

        private static RectTransform _hoodLayer;

        private static readonly Color HoodFill = new Color(0.56f, 0.30f, 0.82f, 0.20f);
        private static readonly Color HoodEdge = new Color(0.74f, 0.50f, 0.98f, 0.80f);
        private static readonly Color BeatOn = new Color(0.74f, 0.50f, 0.98f, 1f);
        private static readonly Color BeatOff = new Color(0.30f, 0.27f, 0.34f, 1f);
        private static readonly Color BeatPlate = new Color(0.06f, 0.05f, 0.08f, 0.85f);




        private static string FloorPrefix { get { return InCartel && Art.Get("nr_floor_cartel000") != null ? "nr_floor_cartel" : "nr_floor"; } }


        private static Sprite WallTop(int k) { Sprite s = InCartel ? Art.Get("nr_wall_cartel_top" + k) : null; return s ?? Art.Get("nr_wall_top" + k) ?? Art.Get("nr_wall_top"); }
        private static Sprite WallFront(int k) { Sprite s = InCartel ? Art.Get("nr_wall_cartel_front" + k) : null; return s ?? Art.Get("nr_wall_front" + k) ?? Art.Get("nr_wall_front"); }


        private static string DoorKey(string key)
        {
            if (!InCartel) return key;
            string k = key.StartsWith("nr_door_side") ? "nr_door_side_cartel" + key.Substring("nr_door_side".Length)
                     : key.StartsWith("nr_door") ? "nr_door_cartel" + key.Substring("nr_door".Length) : key;
            return Art.Get(k) != null ? k : key;
        }


        private static string CartelCoverKey(int x, int y)
        {
            string k = "nr_cover_cartel" + DenCoverVariant(x, y);
            return Art.Get(k) != null ? k : "nr_cover";
        }


        private static string CartelLook(Unit u) { return Art.Get("nr_cartel") != null ? "nr_cartel" : "nr_thief"; }



        private static readonly Dictionary<string, Sprite> _outline = new Dictionary<string, Sprite>();





        private static Sprite OutlineOf(string key) { return OutlineOf(key, Art.Get(key), 0); }


        private static Sprite OutlineOf(string key, Sprite s, int kArt)
        {
            Sprite o;
            if (_outline.TryGetValue(key, out o)) return o;
            _outline[key] = null;
            if (s == null) return null;
            ProbeLog.Try("派系色描边：" + key, () =>
            {
                Pix p = HeldDownscale.SpritePixels(s);
                if (p == null) return;

                int fw = Mathf.RoundToInt(s.rect.width), fh = Mathf.RoundToInt(s.rect.height);
                Vector2 off = Vector2.zero;
                try { off = s.textureRectOffset; } catch (Exception) { }
                int ox = Mathf.RoundToInt(off.x), oy = fh - Mathf.RoundToInt(off.y) - p.H;
                int k = kArt > 0 ? kArt : Mathf.Max(1, Mathf.RoundToInt(fw / 48f));
                int w = fw + 2 * k, h = fh + 2 * k;
                var solid = new bool[w * h];
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                    {
                        int tx = x + ox + k, ty = y + oy + k;
                        if (tx >= 0 && ty >= 0 && tx < w && ty < h && p.Get(x, y).a > 40) solid[ty * w + tx] = true;
                    }
                var outp = new Pix(w, h);
                var white = new Color32(255, 255, 255, 255);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        if (solid[y * w + x]) continue;
                        bool near = false;
                        for (int d = 1; d <= k && !near; d++)
                            near = (x - d >= 0 && solid[y * w + x - d]) || (x + d < w && solid[y * w + x + d])
                                || (y - d >= 0 && solid[(y - d) * w + x]) || (y + d < h && solid[(y + d) * w + x]);
                        if (near) outp.Set(x, y, white);
                    }
                o = outp.ToSprite(false);
                _outline[key] = o;
                ProbeLog.Line("[卡特尔] " + key + " 的派系色描边：整张 " + fw + "×" + fh + "，取到 " + p.W + "×" + p.H + "（偏移 " + ox + "," + oy + "），扩 " + k + " 像素");
            });
            return _outline[key];
        }


        internal static string DevOutlined = "";


        private static void FactionOutline(RectTransform layer, string key, float px, float py, bool flip, float scale)
        {
            Sprite s = Art.Get(key), o = OutlineOf(key);
            if (s == null || o == null) return;
            float w = _cell * scale, h = w * s.rect.height / s.rect.width;
            if (scale != 1f) px += (_cell - w) / 2f;
            float pad = w / s.rect.width * ((o.rect.width - s.rect.width) / 2f);
            float x = px - pad, y = py + _cell - h - pad, ow = w + 2f * pad, oh = h + 2f * pad;
            Image img = Ui.Box(layer, x, y, ow, oh, ColFaction);
            img.sprite = o;
            if (flip)
            {
                RectTransform rt = img.rectTransform;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(x + ow / 2f, -y);
                rt.localScale = new Vector3(-1f, 1f, 1f);
            }
            DevOutlined = key;
        }



        private static readonly Dictionary<MachineKind, Sprite> _machineArt = new Dictionary<MachineKind, Sprite>();


        private static Sprite MachineSprite(MachineKind k)
        {
            Sprite s;
            if (_machineArt.TryGetValue(k, out s)) return s;
            string name = k == MachineKind.HeatingPlate ? "heating_plate_b" : k == MachineKind.Evaporator ? "evaporator_b" : "chem_finisher";
            ProbeLog.Try("机器贴图 " + name, () => s = RenderHandler.TryLoadFromAtlas("Items/items_tool2", name));
            if (s != null && s.texture != null) s.texture.filterMode = FilterMode.Point;
            _machineArt[k] = s;
            ProbeLog.Line("[卡特尔] 机器贴图 " + name + "：" + (s != null ? s.rect.width + "×" + s.rect.height : "没拿到，画色块"));
            return s;
        }


        private static Vector2 MachineSpan(MachineKind k)
        {
            return k == MachineKind.HeatingPlate ? new Vector2(4f, 44f) : k == MachineKind.Evaporator ? new Vector2(1f, 47f) : new Vector2(2f, 47f);
        }

        private static Machine MachineAt(Pos c)
        {
            if (_b == null) return null;
            foreach (Machine m in _b.Machines) if (m.Pos == c) return m;
            return null;
        }

        private static ShutterSwitch SwitchAt(Pos c)
        {
            if (_b == null) return null;
            foreach (ShutterSwitch s in _b.Switches) if (s.Pos == c) return s;
            return null;
        }


        internal static int DevMachinesDrawn, DevMachinesArt;
        internal static readonly List<string> DevBeats = new List<string>();


        private static void DrawMachine(Machine m, float px, float py)
        {
            DevMachinesDrawn++;
            Sprite s = MachineSprite(m.Kind);
            Vector2 span = MachineSpan(m.Kind);
            FootShadow(px, py, span.x / 48f, span.y / 48f);
            DrawMachineMark(m, px, py);
            if (s != null)
            {
                DevMachinesArt++;
                float unit = _cell / 48f, w = s.rect.width * unit, h = s.rect.height * unit;
                Image img = Ui.Box(_objectLayer, Mathf.Round(px + (_cell - w) / 2f), Mathf.Round(py + _cell - h), w, h, SpriteBalance * Ambient);
                img.sprite = s;
            }
            else Block(px, py, 0.10f, 0.30f, new Color(0.40f, 0.42f, 0.46f));
            DrawBeat(m, px, py);
        }


        private static void DrawBeat(Machine m, float px, float py)
        {
            bool[] beat = _b.MachineBeat(m, 4);
            float a = Mathf.Max(2f, Mathf.Round(_cell / 48f));
            float sz = 4f * a, gap = a, pad = a;
            float total = beat.Length * sz + (beat.Length - 1) * gap;
            float x0 = Mathf.Round(px + (_cell - total) / 2f), y0 = Mathf.Round(py - sz - 3f * a);
            Ui.Box(_topLayer, x0 - pad, y0 - pad, total + 2f * pad, sz + 2f * pad, BeatPlate);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < beat.Length; i++)
            {
                Ui.Box(_topLayer, x0 + i * (sz + gap), y0, sz, sz, beat[i] ? BeatOn : BeatOff);
                sb.Append(beat[i] ? '1' : '0');
            }

            Ui.Box(_topLayer, x0, y0 + sz + Mathf.Max(1f, a / 2f), sz, Mathf.Max(1f, a / 2f), new Color(1f, 1f, 1f, 0.85f));
            DevBeats.Add(m.Pos.X + "," + m.Pos.Y + ":" + sb);
        }




        internal static int DevHoodCells, DevHoodEdges;


        private static void DrawHood()
        {
            DevHoodCells = DevHoodEdges = 0;
            if (_hoodLayer == null) return;
            Clear(_hoodLayer);
            if (_b == null || _b.Machines.Count == 0) return;
            List<Pos> cells = _b.HoodCells();
            var set = new HashSet<Pos>(cells);
            float t = Mathf.Max(2f, Mathf.Round(_cell / 48f) * 2f);
            foreach (Pos c in cells)
            {
                float x = _ox + c.X * _cell, y = _oy + c.Y * _cell;
                Ui.Box(_hoodLayer, x, y, _cell, _cell, HoodFill);
                DevHoodCells++;
                if (!set.Contains(new Pos(c.X, c.Y - 1))) { Ui.Box(_hoodLayer, x, y, _cell, t, HoodEdge); DevHoodEdges++; }
                if (!set.Contains(new Pos(c.X, c.Y + 1))) { Ui.Box(_hoodLayer, x, y + _cell - t, _cell, t, HoodEdge); DevHoodEdges++; }
                if (!set.Contains(new Pos(c.X - 1, c.Y))) { Ui.Box(_hoodLayer, x, y, t, _cell, HoodEdge); DevHoodEdges++; }
                if (!set.Contains(new Pos(c.X + 1, c.Y))) { Ui.Box(_hoodLayer, x + _cell - t, y, t, _cell, HoodEdge); DevHoodEdges++; }
            }
        }







        private static void DrawShutter(Door d, int x, int y, float px, float py)
        {
            bool side = IsWall(x, y - 1) && IsWall(x, y + 1);
            string key = (side ? "nr_shutter_side" : "nr_shutter") + (ShownOpen(d) ? "_open" : "");
            Sprite tile = Art.Get(key);
            if (tile != null && side)
            {
                const float lift = 0.45f;
                Image img = Ui.Box(_objectLayer, px, py - _cell * lift, _cell, _cell, WallTopTintLight * Ambient);
                img.sprite = tile;
                return;
            }
            if (tile != null && Sprite(_objectLayer, key, px, py, false)) return;
            if (!ShownOpen(d)) Block(px, py, 0f, 0.45f, new Color(0.36f, 0.26f, 0.42f));
        }






        private static readonly Dictionary<int, bool> _preShutter = new Dictionary<int, bool>(), _visShutter = new Dictionary<int, bool>();

        private static void SnapShutters()
        {
            _preShutter.Clear();
            foreach (Door d in _b.Doors) if (d.Shutter) _preShutter[d.Id] = d.Open;
        }


        private static void StartShutterPlayback(bool pre)
        {
            _visShutter.Clear();
            if (!pre) return;
            foreach (Door d in _b.Doors)
            {
                bool was;
                if (d.Shutter && _preShutter.TryGetValue(d.Id, out was) && was != d.Open) _visShutter[d.Id] = was;
            }
        }


        internal static bool ShownOpen(Door d)
        {
            bool open;
            return _playing && _visShutter.TryGetValue(d.Id, out open) ? open : d.Open;
        }


        private static bool ShownClosedAt(Pos p)
        {
            foreach (Door d in _b.Doors) if (d.Pos == p && !ShownOpen(d)) return true;
            return false;
        }


        private static void ShutterStep(BattleEvent e)
        {
            bool changed = false;
            switch (e.Type)
            {
                case EventType.ShuttersFlipped:
                    foreach (Door d in _b.Doors)
                    {
                        if (!d.Shutter || !d.Beat || d.Pried || ShownOnDoor(d.Pos)) continue;
                        bool now = !ShownOpen(d);
                        if (now == d.Open) _visShutter.Remove(d.Id); else _visShutter[d.Id] = now;
                        changed = true;
                    }
                    break;
                case EventType.DoorOrdered:
                    foreach (Door d in _b.Doors)
                    {
                        if (d.Id != e.TargetId) continue;
                        if (d.Open) _visShutter.Remove(d.Id); else _visShutter[d.Id] = true;
                        changed = true;
                    }
                    break;
                case EventType.ShuttersCycled: case EventType.LedgerOpened: case EventType.RoundStart:
                    changed = _visShutter.Count > 0;
                    _visShutter.Clear();
                    break;
                case EventType.ShutterRaised: case EventType.ShutterLowered:
                    changed = RevealSwitch(e.TargetId);
                    break;
                case EventType.HardCardFx:
                    if (e.Amount == (int)CardKind.CartelWeld) changed = RevealSwitch(e.TargetId);
                    break;
                case EventType.Unlocked:
                    if (ShutterEvent(e)) changed = _visShutter.Remove(e.TargetId);
                    break;
            }
            if (changed) RebuildSoon();
        }

        private static bool RevealSwitch(int id)
        {
            if (id < 0 || id >= _b.Switches.Count) return false;
            bool changed = false;
            foreach (int d in _b.Switches[id].Doors) changed |= _visShutter.Remove(d);
            return changed;
        }

        private static bool ShownOnDoor(Pos p)
        {
            foreach (Unit u in _b.Units)
                if (!_visHidden.Contains(u.Id) && u.Body != BodyState.Fled && PosOf(u.Id) == p) return true;
            return false;
        }



        private static void DrawSwitch(ShutterSwitch s, float px, float py)
        {
            string key = _b.SwitchOn(s) ? "nr_switch_on" : "nr_switch";
            if (Art.Get(key) != null) FootShadow(px, py, 9f / 48f, 39f / 48f);
            DrawCoverMark(s.Pos, key, px, py);
            if (Sprite(_objectLayer, key, px, py, false)) return;
            Block(px, py, 0.32f, 0.40f, new Color(0.45f, 0.45f, 0.50f));
            Ui.Box(_objectLayer, px + _cell * 0.44f, py + _cell * 0.10f, _cell * 0.12f, _cell * 0.10f, _b.SwitchOn(s) ? Ui.Good : Ui.Warn);
        }




        private static bool CartelClick(Pos p)
        {
            if (!NRD.DirectorHost.Native) return CartelClickBase(p);
            bool outcome = CartelClickBase(p);
            NRD.TerminalMenu.After(_b, p, ref outcome);
            return outcome;
        }

        private static bool CartelClickBase(Pos p)
        {
            ShutterSwitch s = SwitchAt(p);
            if (s != null)
            {
                RulesConfig cfg = _b.Cfg;
                if (_b.SwitchOn(s)) { _hint = Loc.T("nightrun.cartel.switch_already"); Refresh(false); return true; }
                Do(BattleAction.PressSwitch(s.Id), OrEndTurn(Loc.T("nightrun.cartel.switch_fail", cfg.ShutterSwitchCost * cfg.CostOther)));
                return true;
            }
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != p || !d.Shutter || d.Open) continue;
                ClickShutter(d, p);
                return true;
            }
            return false;
        }


        private static void ClickShutter(Door d, Pos p)
        {
            RulesConfig cfg = _b.Cfg;
            if (!_b.HasCrowbar) { _hint = Loc.T("nightrun.cartel.shutter_need"); Refresh(false); return; }
            int id = d.Id;
            OpenMenu(p, Loc.T("nightrun.cartel.menu_shutter"), Loc.T("nightrun.battle.tool_crowbar"),
                () => { Do(BattleAction.Unlock(id, true), Loc.T("nightrun.battle.unlock_fail_cost", cfg.ShutterPryCost * cfg.CostOther)); }, null, null);
        }




        private static string AlertTail(Battle.AlertPreview v)
        {
            if (!v.Shown) return "";
            _alertPv = v;
            string s = "";
            foreach (KeyValuePair<string, Color> l in AlertPreviewLines(v))
                s += "\n<color=#" + ColorUtility.ToHtmlStringRGB(l.Value) + ">" + l.Key + "</color>";
            return s;
        }


        private static string CartelInfo(Pos c)
        {
            if (!NRD.DirectorHost.Native) return CartelInfoBase(c);
            string outcome = CartelInfoBase(c);
            NRD.VaultTip.After(_b, c, ref outcome);
            NRD.TerminalTip.After(_b, c, ref outcome);
            return outcome;
        }

        private static string CartelInfoBase(Pos c)
        {
            RulesConfig cfg = _b.Cfg;
            Machine m = MachineAt(c);
            if (m != null)
            {
                string name = MachineName(m.Kind);
                return Loc.T(_b.Roaring(m, _b.Round) ? "nightrun.cartel.tip_machine_on" : "nightrun.cartel.tip_machine_off", name, cfg.MachineHoodRadius, cfg.MachineHoodNoiseCut);
            }
            ShutterSwitch s = SwitchAt(c);
            if (s != null)
            {
                if (_b.SwitchOn(s)) return Loc.T("nightrun.cartel.tip_switch_on");
                bool near = _b.Grid.Adjacent(_b.Player.Pos, s.Pos);
                return Loc.T("nightrun.cartel.tip_switch", cfg.ShutterSwitchCost * cfg.CostOther)
                    + (near ? AlertTail(_b.PreviewSwitchAlert(s)) : "");
            }
            foreach (Door d in _b.Doors)
            {
                if (d.Pos != c || !d.Shutter) continue;
                if (d.Open) return Loc.T("nightrun.cartel.tip_shutter_open");
                bool near = _b.HasCrowbar && _b.Grid.Adjacent(_b.Player.Pos, d.Pos);
                return WithHelp(Loc.T("nightrun.cartel.tip_shutter_title") + "\n"
                    + Lb(Loc.T("nightrun.battle.tip_door_crowbar_label")) + Loc.T("nightrun.cartel.tip_shutter_crowbar", cfg.ShutterPryCost * cfg.CostOther, _b.ShutterPryChance)
                    + (near ? AlertTail(_b.PreviewShutterPryAlert()) : "")
                    + (_b.HasCrowbar ? "" : "\n" + Loc.T("nightrun.cartel.tip_shutter_no_bar")),
                    new List<string> { Loc.T("nightrun.battle.tip_door_locked_help") });
            }
            return null;
        }


        private static string MachineName(MachineKind k)
        {
            return k == MachineKind.HeatingPlate ? Loc.T("nightrun.cartel.machine_heating_plate") : k == MachineKind.Evaporator ? Loc.T("nightrun.cartel.machine_evaporator") : Loc.T("nightrun.cartel.machine_chem_finisher");
        }


        private static string CartelGiftLine(Unit u)
        {
            if (u == null || u.Down || u.Mood == Mood.Hostile || u.Mood == Mood.Pacified || !u.Def.IsCartel || _b.CartelGiftsLeft < 0) return "";
            if (!_b.CartelTakesGifts) return Loc.T("nightrun.cartel.tip_cartel_full") + "\n";
            return Loc.TN("nightrun.cartel.tip_cartel_gifts", _b.CartelGiftsLeft, _b.Cfg.CartelGiftPurityMin, _b.CartelGiftsLeft) + "\n";
        }


        private static string HoodMoveLine(Pos dest)
        {
            return _b != null && _b.Machines.Count > 0 && _b.InHood(dest) ? Loc.T("nightrun.cartel.mp_hood") : null;
        }




        internal static Unit CartelGiftTarget()
        {
            if (_b == null || _b.IsOver) return null;
            Unit t = Target();
            return t != null && !t.Down && t.Def.IsCartel ? t : null;
        }





        internal static bool GiveChem(ItemKind kind, int purity)
        {
            Unit t = CartelGiftTarget();
            if (t == null) return false;
            if (RefuseWhilePlaying("nightrun.battle.busy_use", ItemKinds.Name(kind))) return false;
            string why;
            string no = null;
            if (!_b.CartelAccepts(t, kind, purity, out why))
                no = why == "full" ? Loc.T("nightrun.cartel.cartel_refuse_full")
                   : why == "impure" ? Loc.T("nightrun.cartel.cartel_refuse_impure", _b.Cfg.CartelGiftPurityMin)
                   : Loc.T("nightrun.cartel.cartel_refuse_notchem");
            else if (!_b.Grid.Adjacent(_b.Player.Pos, t.Pos)) no = Loc.T("nightrun.battle.give_too_far");
            else if (_b.MyApShort(_b.Cfg.CostOther)) no = Loc.T("nightrun.battle.give_ap");
            if (no != null) { _hint = no; Refresh(false); return false; }
            bool gave = Do(BattleAction.GiveChem(t.Id, kind, purity), Loc.T("nightrun.battle.give_fail"));
            if (gave) _targetId = -1;
            return gave;
        }




        private static string CartelDescribe(BattleEvent e)
        {
            switch (e.Type)
            {
                case EventType.ShutterRaised: return Loc.T("nightrun.cartel.log_shutter_raised");
                case EventType.ShutterLowered: return Loc.T("nightrun.cartel.log_shutter_lowered", Name(e.UnitId));
                case EventType.GiftLimit: return Loc.T("nightrun.cartel.log_gift_limit");
                case EventType.Unlocked: return Loc.T("nightrun.cartel.log_shutter_pried");
                case EventType.UnlockFailed: return Loc.T("nightrun.cartel.log_shutter_pry_failed");
                case EventType.HardCard: return HardDescribe(e) ?? NormalDescribe(e);
            }
            return LedgerDescribe(e);
        }


        private static bool ShutterEvent(BattleEvent e)
        {
            return (e.Type == EventType.Unlocked || e.Type == EventType.UnlockFailed) && _b != null && e.TargetId >= 0 && e.TargetId < _b.Doors.Count && _b.Doors[e.TargetId].Shutter;
        }




        private const float SwitchClickVolume = 0.35f;

        private const float ShutterRollVolume = 1f;







        internal static string DevShutterSound;

        private static void ShutterSound(bool raise)
        {
            ProbeLog.Try("卷帘门声", () =>
            {
                StoreShutterButton btn = StoreShutterButton.Instance;
                AudioManager am = AudioManager.Exists ? AudioManager.Instance : null;
                bool click = false, roll = false;
                if (btn != null && am != null && am.audioSource != null)
                {
                    AudioSource door = raise ? btn.audioSourceShutterOpen : btn.audioSourceShutterClose;
                    if (btn.audioSource != null && btn.audioSource.clip != null) { am.audioSource.PlayOneShot(btn.audioSource.clip, SwitchClickVolume); click = true; }
                    if (door != null && door.clip != null) { am.audioSource.PlayOneShot(door.clip, ShutterRollVolume); roll = true; }
                }
                DevShutterSound = (click ? "按钮" : "按钮没播") + "，" + (roll ? (raise ? "升门" : "落门") : "门没播");
                SoundLog("开关", "StoreShutterButton.audioSource", click);
                SoundLog(raise ? "卷帘门升起" : "卷帘门落下", raise ? "StoreShutterButton.audioSourceShutterOpen" : "StoreShutterButton.audioSourceShutterClose", roll);
            });
        }




        internal static string DevCartelState()
        {
            if (_b == null) return "没有战斗";
            var sb = new System.Text.StringBuilder();
            sb.Append("回合 ").Append(_b.Round).Append("；机器 ").Append(DevMachinesDrawn).Append(" 台（原版图 ").Append(DevMachinesArt).Append("），节奏 [")
              .Append(string.Join(" ", DevBeats.ToArray())).Append("]；罩 ").Append(DevHoodCells).Append(" 格、边 ").Append(DevHoodEdges).Append(" 段；");
            foreach (Door d in _b.Doors) if (d.Shutter) sb.Append("卷帘门 ").Append(d.Pos).Append(d.Open ? " 开" : " 关").Append("；");
            foreach (ShutterSwitch s in _b.Switches) sb.Append("开关 ").Append(s.Pos).Append(_b.SwitchOn(s) ? " 按过" : " 没按").Append("；");
            sb.Append("还收 ").Append(_b.CartelGiftsLeft).Append(" 次；描边 ").Append(DevOutlined);
            return sb.ToString();
        }
    }
}
