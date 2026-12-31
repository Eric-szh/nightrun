using System;
using System.Collections.Generic;
using System.Linq;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal struct PonderAim
    {

        internal Pos? Hover;

        internal int Picked, Target;
        internal Pos? PickedMove;

        internal bool Intents;

        internal int Menu;

        internal Pos? MenuAt;
        internal static PonderAim None { get { return new PonderAim { Picked = -1, Target = -1, Menu = -1 }; } }
        internal string Key { get { return (Hover != null ? Hover.Value.ToString() : "") + "|" + Picked + "|" + Target + "|" + (PickedMove != null ? PickedMove.Value.ToString() : "") + "|" + Intents + "|" + Menu + "|" + (MenuAt != null ? MenuAt.Value.ToString() : ""); } }
    }





    internal static partial class BattleView
    {




        private static bool _forPonder;


        internal struct PonderBoxes { internal Rect? Menu, Badge, Preview; internal List<Rect> Rows; }




        internal static PonderBoxes PonderOverlay(RectTransform ground, RectTransform over, Battle b, float cell, float ox, float oy, PonderAim aim)
        {
            using (new PonderScope(b, cell, ox, oy))
            {
                _objectLayer = Ui.Rect(ground, "doors", 0f, 0f, 0f, 0f);
                _topLayer = _objectLayer;
                foreach (Door d in b.Doors) DrawDoor(d, d.Pos.X, d.Pos.Y, ox + d.Pos.X * cell, oy + d.Pos.Y * cell);
                _tintLayer = Ui.Rect(ground, "tints", 0f, 0f, 0f, 0f);
                _rangeLayer = Ui.Rect(ground, "range", 0f, 0f, 0f, 0f);
                _tagLayer = Ui.Rect(over, "tags", 0f, 0f, 0f, 0f);
                _aimLayer = Ui.Rect(over, "aim", 0f, 0f, 0f, 0f);
                _boxLayer = Ui.Rect(over, "box", 0f, 0f, 0f, 0f);
                _menuLayer = Ui.Rect(over, "menu", 0f, 0f, 0f, 0f);
                _tints = new Image[b.Grid.W, b.Grid.H];
                for (int y = 0; y < b.Grid.H; y++)
                    for (int x = 0; x < b.Grid.W; x++) _tints[x, y] = Ui.Box(_tintLayer, ox + x * cell, oy + y * cell, cell, cell, TintNone);
                if (aim.Hover != null) { _hoverX = aim.Hover.Value.X; _hoverY = aim.Hover.Value.Y; }
                _pendTargetId = aim.Picked;
                _targetId = aim.Target;
                _pendMove = aim.PickedMove != null;
                if (_pendMove) _pendMovePos = aim.PickedMove.Value;
                _showAllIntents = aim.Intents;
                DrawTints(null);
                DrawAim(null);
                HpAimClear();
                Unit who = aim.Menu >= 0 ? b.Find(aim.Menu) : null;
                _menuRows.Clear();
                if (who != null) PonderMenu(who);
                foreach (Door d in b.Doors)
                {
                    if (aim.MenuAt == null || d.Pos != aim.MenuAt.Value) continue;
                    List<string> labels;
                    List<System.Action> acts;
                    LockChoices(d.Id, out labels, out acts);
                    DrawMenuList(d.Pos, LockTitle(), labels, acts);
                }
                return new PonderBoxes { Menu = _menuRect, Badge = _badgeRect, Preview = _infoRect, Rows = new List<Rect>(_menuRows) };
            }
        }


        internal static void PonderDoor(RectTransform layer, Battle b, Door d, float cell)
        {
            using (new PonderScope(b, cell, 0f, 0f))
            {
                _objectLayer = _topLayer = layer;
                DrawDoor(d, d.Pos.X, d.Pos.Y, d.Pos.X * cell, d.Pos.Y * cell);
            }
        }


        private static void PonderMenu(Unit u)
        {
            var labels = new List<string>();
            if (u.Down) labels.Add(Loc.T("nightrun.battle.menu_bandage"));
            else
            {
                if (_b.AcceptsGift(u)) labels.Add(Loc.T("nightrun.battle.menu_give"));
                labels.Add(Loc.T("nightrun.battle.menu_attack"));
            }
            DrawMenuList(u.Pos, Name(u.Id), labels, labels.ConvertAll<Action>(x => () => { }));
        }


        internal static Rect PonderActs(RectTransform layer, Battle b, Unit u, float cell, float x, float bottom, PonderAim aim)
        {
            using (new PonderScope(b, cell, 0f, 0f))
            {
                _showAllIntents = aim.Intents;
                HeadLook look = HeadLookOf(u);
                if (look.Acts.Count == 0) return new Rect();
                float h = HeadRow.ActsH * HdK * (look.Acts.Exists(a => a.NewRow) ? 2f : 1f), w = HeadRow.Wide * HdK;
                var box = new HeadRow.Box { X = x - w / 2f, Y = bottom - h, W = w, H = h };
                int had = _headIcons.Count;
                DrawActs(layer, u, box, look);
                _headIcons.RemoveRange(had, _headIcons.Count - had);
                return _devActs[u.Id];
            }
        }


        internal sealed class PonderBars
        {
            private readonly ArmorUi _armor;
            private readonly HpUi _hp;
            private readonly float _at;


            internal PonderBars(RectTransform layer, float cell, HeadRow.Stack rows, int max, int temp)
            {
                float was = _cell;
                _cell = _at = cell;
                _armor = ArmorBarLay(layer, rows.Armor);
                float y, h;
                _hp = HpBarLay(layer, rows.Bar, false, out y, out h);
                HpBarPips(layer, _hp, y, h, max, temp);
                _cell = was;
            }

            internal void Put(int hp, int temp, int max, float guard, float dur, int durMax, float eff)
            {
                HpBarPut(_hp, hp, temp, max);
                _hp.Num.text = hp.ToString();
                if (_armor.Fill == null) return;
                float was = _cell;
                _cell = _at;
                ArmorBarPut(_armor, dur, durMax, Mathf.FloorToInt(guard + 1e-4f), Mathf.FloorToInt(eff + 1e-4f));
                _cell = was;
            }
        }


        internal static Vector2? PonderTip(FigureLook look, Battle b, Unit u, double angle, int hand)
        {
            const float cell = FigureLook.CellPixels;
            Vector2? at = PonderMuzzle(look, u, PonderPosture(b, u, cell), angle, hand, cell);
            return at != null ? at.Value / cell : (Vector2?)null;
        }


        internal static ShotScar? PonderScarOf(Battle b, BattleEvent e, Func<int, Pos> where) { using (new PonderScope(b, 1f, 0f, 0f)) return ScarOf(e, where); }


        internal static void PonderScars(RectTransform layer, Battle b, float cell, float ox, float oy, List<ShotScar> all)
        {
            using (new PonderScope(b, cell, ox, oy))
            {
                var kept = new SceneMarksState();
                foreach (ShotScar s in all) Record(kept, s.Mark, s.Cell, s.X, s.Y);
                foreach (SceneMarksState.Mark m in kept.List())
                {
                    MarkKind k = b.Guns.Mods.MarkOf(m.Kind);
                    if (!k.OnWall || StillThere(m)) DrawMark(layer, k, m, ox + m.Cell.X * cell, oy + m.Cell.Y * cell);
                }
            }
        }


        internal static Floater.Spot PonderSpot(Battle b, float cell, float ox, float oy, Rect clip, List<Rect> icons, List<Floater.Line> lines, Pos on, float w, float h)
        {
            Rect wasClip = Floater.Clip;
            Func<List<Rect>> wasIcons = Floater.Icons;
            using (new PonderScope(b, cell, ox, oy))
            {
                Floater.Clip = clip;
                Floater.Icons = () => icons;
                List<Floater.Spot> spots = LandSpots(NoUnit, on);
                if (StacksDown(on)) spots = spots.OrderBy(s => s.Rise).ToList();
                Floater.Spot at = spots[Floater.Pick(lines, spots, cell, w, h)];
                Floater.Clip = wasClip;
                Floater.Icons = wasIcons;
                return at;
            }
        }


        internal static void PonderFacing(RectTransform layer, Battle b, Unit u, float cell, float px, float py)
        {
            if (!ShowsFacing(u)) return;
            using (new PonderScope(b, cell, 0f, 0f)) FacingMark(layer, px, py, ShownFacing(u));
        }


        internal static Rect PonderAlert(RectTransform layer, Battle b, bool full, float centre, float y)
        {
            using (new PonderScope(b, _cell, 0f, 0f))
            {
                int max = Math.Max(1, b.Cfg.AlertBarMax), total = full ? max : Mathf.Clamp(b.AlertLevel, 0, max), solid = full ? max : total - Mathf.Clamp(b.AlertSoft, 0, total);
                float barW = AlertBarW(max), x = centre - barW / 2f;
                Ui.Text(layer, x - AlertLabelW - 6f, y - 2f, AlertLabelW, 28f, 17f, TextAlignmentOptions.Left, Ui.Ink, Loc.T("nightrun.battle.alert_label")).enableWordWrapping = false;
                DrawAlertCells(layer, x, y, solid, total, 0, -1, 1, 0);
                bool red = b.AlertTier >= 2;
                string clock = AlertClockText(b.AlertGraceLeft);
                TextMeshProUGUI t = Ui.Text(layer, x + barW + 10f, y - 2f, AlertClockMaxW, 28f, 15f, TextAlignmentOptions.Left, red ? Ui.Bad : Ui.Dim, clock);
                t.enableWordWrapping = false;
                return new Rect(x - AlertLabelW - 6f, y - 2f, AlertLabelW + 16f + barW + Mathf.Ceil(t.GetPreferredValues(clock, 999f, 28f).x), 28f);
            }
        }

        private static readonly List<Lamp> NoLamps = new List<Lamp>();


        private struct PonderScope : IDisposable
        {
            private readonly float _wasCell, _wasOx, _wasOy;
            private readonly Image[,] _wasTints;
            private readonly RectTransform _wasTint, _wasRange, _wasTag, _wasAim, _wasBox, _wasMenu, _wasOutline;
            private readonly string _wasRangeSig, _wasOutlineSig, _wasNext;
            private readonly int _wasHoverX, _wasHoverY, _wasTarget, _wasPend;
            private readonly bool _wasPendMove, _wasAll, _wasPlaying;
            private readonly Pos _wasPendMovePos;
            private readonly int _wasHand;
            private readonly bool _wasForPonder;
            private readonly Rect? _wasBadge, _wasHover, _wasInfo;

            private readonly bool _wasFan, _wasLaser;
            private readonly int _wasTrap, _wasMenuAttack;
            private readonly ItemKind? _wasThrow;
            private readonly ActDef _wasPick;

            private readonly UiButton _wasHand0, _wasHand1;
            private readonly int _wasKick0, _wasKick1;
            private readonly bool _wasRecoil0, _wasRecoil1;
            private readonly RectTransform _wasObject, _wasTop;
            private readonly GameObject _wasMenuBox;
            private readonly Rect? _wasMenuRect;
            private readonly string[] _wasTags;
            private readonly Battle.AlertPreview _wasAlert;
            private readonly PlayScreen.ShowScope _shown;
            private readonly List<Lamp> _wasLamps;
            private readonly Color _wasAmbient;

            internal PonderScope(Battle b, float cell, float ox, float oy)
            {
                _wasCell = _cell; _wasOx = _ox; _wasOy = _oy; _wasTints = _tints;
                _wasTint = _tintLayer; _wasRange = _rangeLayer; _wasTag = _tagLayer; _wasAim = _aimLayer; _wasBox = _boxLayer; _wasMenu = _menuLayer;
                _wasOutline = _rangeOutline; _wasRangeSig = _rangeSig; _wasOutlineSig = _rangeOutlineSig; _wasNext = _nextKey;
                _wasHoverX = _hoverX; _wasHoverY = _hoverY; _wasTarget = _targetId; _wasPend = _pendTargetId;
                _wasPendMove = _pendMove; _wasPendMovePos = _pendMovePos; _wasAll = _showAllIntents; _wasPlaying = _playing;
                _wasMenuBox = _menu; _wasMenuRect = _menuRect; _wasTags = HoverTags; _wasAlert = _alertPv;
                _wasHand = _hand; _wasForPonder = _forPonder; _wasBadge = _badgeRect; _wasHover = DevHoverBoxRect; _wasInfo = _infoRect; _wasObject = _objectLayer; _wasTop = _topLayer;
                _hand = b.Player.Hands[PonderMoves.GunHand] != null ? PonderMoves.GunHand : 1 - PonderMoves.GunHand;
                _forPonder = true; _badgeRect = null; _infoRect = null;
                _wasFan = _fanAim; _wasLaser = _laserPick; _wasTrap = _trapMode; _wasMenuAttack = _menuAttackId; _wasThrow = _throwKind; _wasPick = _actPick;
                _fanAim = _laserPick = false; _trapMode = 0; _menuAttackId = -1; _throwKind = null; _actPick = null;
                _wasHand0 = _btnHand[0]; _wasHand1 = _btnHand[1]; _btnHand[0] = _btnHand[1] = null;
                _wasKick0 = _kickAdd[0]; _wasKick1 = _kickAdd[1]; _wasRecoil0 = _recoilAim[0]; _wasRecoil1 = _recoilAim[1];
                _shown = PlayScreen.Show(b);
                _wasLamps = _lamps; _wasAmbient = Ambient;
                _lamps = NoLamps; Ambient = Color.white;
                _cell = cell; _ox = ox; _oy = oy;
                _rangeOutline = null; _rangeSig = null; _nextKey = null; _menu = null;
                _hoverX = _hoverY = _targetId = _pendTargetId = -1;
                _pendMove = _showAllIntents = _playing = false;
            }

            public void Dispose()
            {
                _shown.Dispose();
                _lamps = _wasLamps; Ambient = _wasAmbient;
                _fanAim = _wasFan; _laserPick = _wasLaser; _trapMode = _wasTrap; _menuAttackId = _wasMenuAttack; _throwKind = _wasThrow; _actPick = _wasPick;
                _btnHand[0] = _wasHand0; _btnHand[1] = _wasHand1;
                _kickAdd[0] = _wasKick0; _kickAdd[1] = _wasKick1; _recoilAim[0] = _wasRecoil0; _recoilAim[1] = _wasRecoil1;
                _hand = _wasHand; _forPonder = _wasForPonder; _badgeRect = _wasBadge; DevHoverBoxRect = _wasHover; _infoRect = _wasInfo; _objectLayer = _wasObject; _topLayer = _wasTop;
                _cell = _wasCell; _ox = _wasOx; _oy = _wasOy; _tints = _wasTints;
                _tintLayer = _wasTint; _rangeLayer = _wasRange; _tagLayer = _wasTag; _aimLayer = _wasAim; _boxLayer = _wasBox; _menuLayer = _wasMenu;
                _rangeOutline = _wasOutline; _rangeSig = _wasRangeSig; _rangeOutlineSig = _wasOutlineSig; _nextKey = null;
                _hoverX = _wasHoverX; _hoverY = _wasHoverY; _targetId = _wasTarget; _pendTargetId = _wasPend;
                _pendMove = _wasPendMove; _pendMovePos = _wasPendMovePos; _showAllIntents = _wasAll; _playing = _wasPlaying;
                _menu = _wasMenuBox; _menuRect = _wasMenuRect; HoverTags = _wasTags; _alertPv = _wasAlert;
            }
        }
    }
}
