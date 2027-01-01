using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightRun
{

    internal static partial class BattleView
    {

        internal static void PonderFigure(RectTransform layer, Battle b, Unit u, FigureLook look, PonderPose pose, FigurePosture posture, float px, float py, float cell, bool left)
        {
            using var shown = PlayScreen.Show(b);
            if (look != null && pose.Motion != null) { PonderCel(layer, look, u, pose, posture, px, py, cell); return; }
            if (u.Id == Battle.HeroId) { PonderHero(layer, b, u, px, py, cell, left); return; }
            string key;
            if (u.Down)
            {
                key = PictureOf(u, true).Key;
                SpriteIn(layer, key, px, py, cell, Color.white, left, NativeScale(key), null);
                return;
            }
            using var scope = new PonderScope(b, cell, 0f, 0f);
            Picture p = PictureOf(u, false);
            _lookKey.Remove(u.Id);
            _drawnKey.Remove(u.Id);
            SpriteIn(layer, p.Key, px, py, cell, Color.white, left, p.Own != null ? NativeScale(p.Key) : 1f, p.Tint);
        }

        internal static FigurePosture PonderPosture(Battle b, Unit u, float cell)
        {
            using (new PonderScope(b, cell, 0f, 0f)) return PostureOf(u);
        }


        internal static List<StatusEntry> PonderStatus(Battle b)
        {
            using (new PonderScope(b, 1f, 0f, 0f)) return StatusList.Ours(b, b.Find(Battle.HeroId));
        }

        private static void PonderHero(RectTransform layer, Battle b, Unit u, float px, float py, float cell, bool left)
        {
            WithHeldItems(u.Hands, item =>
            {
                if (HeroToken(layer, b, u, item, px, py, cell, left, u.Down, Color.white) == null)
                    SpriteIn(layer, "nr_player", px, py, cell, Color.white, left, 1f, null);
            });
        }


        internal static void PonderFloor(RectTransform layer, int x, int y, float px, float py, float cell)
        {
            bool fx, fy;
            Sprite s = Art.Get("nr_floor" + FloorPiece(x, y, out fx, out fy));
            LayTile(Ui.Box(layer, px, py, cell, cell, Color.white), s, px, py, cell, fx, fy);
        }

        internal static void PonderProp(RectTransform layer, bool wall, float px, float py, float cell)
        {
            if (!wall) { SpriteIn(layer, "nr_cover", px, py, cell, Color.white, false, 1f, null); return; }

            float h = cell * 0.45f;
            Ui.Box(layer, px, py - h, cell, cell, WallTopTintLight).sprite = WallTop(0);
            Ui.Box(layer, px, py + cell - h, cell, h, WallFrontTint).sprite = WallFront(0);
        }


        internal static void PonderCrate(RectTransform layer, Battle b, Container box, float px, float py, float cell)
        {
            using (new PonderScope(b, cell, 0f, 0f))
            {
                _objectLayer = layer;
                string key = "nr_crate" + CrateTail(box);
                DrawCrateMark(box, key, px, py);
                SpriteIn(layer, key, px, py, cell, BoxSpent(box) ? CrateEmptiedTint : Color.white, false, 1f, null);
            }
        }


        internal static void PonderAlarm(RectTransform layer, Battle b, float px, float py, float cell)
        {
            AlarmState st = b.Alarm.State;
            SpriteIn(layer, st == AlarmState.Cut ? "nr_alarm_cut" : st == AlarmState.Rung ? "nr_alarm_rung" : "nr_alarm", px, py, cell, Color.white, false, 1f, null);
        }


        internal static Color PonderTileTint { get { return TintPick; } }


        internal static void PonderBadge(RectTransform layer, float w, float h, PonderTag t)
        {
            BadgeCore(layer, 0f, 0f, w, h, ChanceColor(t.Hit), Loc.T(t.Melee ? "nightrun.battle.badge_melee" : "nightrun.battle.badge_hit", t.Hit), Loc.T("nightrun.battle.badge_damage", t.Damage));
        }


        internal static void PonderBarButton(RectTransform layer, float size, float h, string button, bool usable, bool down)
        {
            MakeBarButton(layer, 0f, 0f, size, h, IconOf(button), WordOf(button), null).Set(null, usable, down);
        }


        internal static bool PonderBarUsable(Battle b, string button)
        {
            using (new PonderScope(b, 1f, 0f, 0f)) return BarUsable(button);
        }

        internal const float PonderBarW = BarIconW, PonderBarH = HandRowH;


        internal static string PonderMarkState(Battle b, Unit u)
        {
            using var shown = PlayScreen.Show(b);
            return string.Join(",", System.Array.ConvertAll(MarksOf(b, u).ToArray(), e => e.Icon + e.Num)) + "|" + u.BleedOutLeft;
        }


        internal static List<KeyValuePair<string, Rect>> PonderMarkRow(RectTransform layer, Battle b, Unit u, float k)
        {
            using var shown = PlayScreen.Show(b);
            var spots = new List<KeyValuePair<string, Rect>>();
            List<StatusEntry> marks = MarksOf(b, u);
            if (marks.Count == 0) return spots;
            Color tailColor;
            string tail = MarkTail(u, marks, out tailColor);
            float step = 24f * k, size = 18f * k, h = 24f * k, tailW = tail == null ? 0f : 26f * k, w = marks.Count * step + tailW, x0 = -w / 2f;
            Ui.Box(layer, x0 - 2f * k, -h, w + 4f * k, h, HdPlate);
            for (int i = 0; i < marks.Count; i++)
            {
                float x = x0 + i * step;
                Ui.Box(layer, x + (step - size) / 2f, -h + (h - size) / 2f, size, size, HeadColor(marks[i])).sprite = HdIcon(marks[i].Icon);
                spots.Add(new KeyValuePair<string, Rect>(marks[i].Icon, new Rect(x, -h, step, h)));
            }
            if (tail != null) HdText(layer, x0 + marks.Count * step + k, -h, tailW, h, 14f * k, TextAlignmentOptions.Left, tailColor, tail);
            spots.Add(new KeyValuePair<string, Rect>("", new Rect(x0, -h, w, h)));
            return spots;
        }

        internal const float PonderVolume = 0.5f;

        internal static void PonderShot(WeaponSpec w) { GunSound(w, PonderVolume); }
        internal static void PonderHit(Battle b, Unit who, bool armor)
        {
            using var shown = PlayScreen.Show(b);
            HitSound(armor, who, PonderVolume);
        }

        internal static void PonderFall(Battle b, Unit who)
        {
            using var shown = PlayScreen.Show(b);
            PlayVanilla("倒地", FallSoundOf(who), PonderVolume);
        }
        internal static void PonderReload(WeaponSpec w) { ReloadSound(w, PonderVolume); }
    }
}
