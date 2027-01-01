using System;
using System.Collections.Generic;
using NightRun.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using EventType = NightRun.Rules.EventType;

namespace NightRun
{
    internal static partial class BattleView
    {


        private static void Clear(RectTransform layer)
        {
            for (int i = layer.childCount - 1; i >= 0; i--)
            {
                GameObject go = layer.GetChild(i).gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }





        private static void RebuildObjects()
        {
            _rebuildDue = _sceneDue = false;
            _drawnVersion = PlayScreen.Version;
            DevRebuildsDone++;
            long t0 = Hitch.Now();
            try { RebuildObjectsNow(); }
            finally { Hitch.Add(Hitch.Rebuild, t0); }
        }


        internal static int DevObjCount, DevLightRebuilds;






        private static readonly List<RectTransform> _objS = new List<RectTransform>(), _objD = new List<RectTransform>(),
                                                    _topS = new List<RectTransform>(), _topD = new List<RectTransform>();
        private static bool _lightOk;


        private static void EnsureCellBoxes(Grid g)
        {
            int n = g.W * g.H;
            bool ok = _objS.Count == n && _objS[0] != null && _objS[0].parent == _objectLayer && _topS[0] != null && _topS[0].parent == _topLayer;
            if (ok) return;
            Clear(_objectLayer);
            Clear(_topLayer);
            _objS.Clear(); _objD.Clear(); _topS.Clear(); _topD.Clear();
            for (int i = 0; i < n; i++)
            {
                _objS.Add(Ui.Rect(_objectLayer, "cs", 0f, 0f, CanvasW, CanvasH));
                _objD.Add(Ui.Rect(_objectLayer, "cd", 0f, 0f, CanvasW, CanvasH));
                _topS.Add(Ui.Rect(_topLayer, "cs", 0f, 0f, CanvasW, CanvasH));
                _topD.Add(Ui.Rect(_topLayer, "cd", 0f, 0f, CanvasW, CanvasH));
            }
            _lightOk = false;
        }


        private static void ClearStrays(RectTransform layer, List<RectTransform> a, List<RectTransform> b)
        {
            if (layer.childCount == a.Count + b.Count) return;
            var keep = new HashSet<Transform>();
            foreach (RectTransform r in a) keep.Add(r);
            foreach (RectTransform r in b) keep.Add(r);
            for (int i = layer.childCount - 1; i >= 0; i--)
            {
                Transform t = layer.GetChild(i);
                if (keep.Contains(t)) continue;
                t.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(t.gameObject);
            }
        }





        private static int GlobalSig()
        {
            unchecked
            {
                int h = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(PlayScreen.Truth);
                h = h * 31 + Mathf.RoundToInt(_cell * 16f); h = h * 31 + Mathf.RoundToInt(_ox * 16f); h = h * 31 + Mathf.RoundToInt(_oy * 16f);
                h = h * 31 + Ambient.GetHashCode();
                Grid g = _b.Grid;
                h = h * 31 + g.W * 1000 + g.H;
                for (int i = 0; i < g.Count; i++) h = h * 7 + (int)g.Get(g.At(i));

                h = h * 31 + _b.Entry.X * 101 + _b.Entry.Y; h = h * 31 + (_b.HasExit ? _b.Exit.X * 101 + _b.Exit.Y + 1 : 0);
                h = h * 31 + (_b.HasBackDoor ? _b.BackDoor.X * 101 + _b.BackDoor.Y + 1 : 0);
                if (_b.Alarm != null) h = h * 31 + _b.Alarm.Cell.X * 101 + _b.Alarm.Cell.Y + 7;
                foreach (Door d in _b.Doors) h = h * 31 + d.Pos.X * 101 + d.Pos.Y + (d.Shutter ? 5 : 3);
                foreach (Container k in _b.Containers) h = h * 31 + k.Pos.X * 101 + k.Pos.Y;
                foreach (Hole o in _b.Holes) h = h * 31 + o.Pos.X * 101 + o.Pos.Y;
                foreach (Trap t in _b.Traps) h = h * 31 + t.Pos.X * 101 + t.Pos.Y;
                foreach (Trap t in _b.FoeTraps) h = h * 31 + t.Pos.X * 101 + t.Pos.Y;
                foreach (Machine m in _b.Machines) h = h * 31 + m.Pos.X * 101 + m.Pos.Y + (int)m.Kind * 7;
                foreach (ShutterSwitch s in _b.Switches) h = h * 31 + s.Pos.X * 101 + s.Pos.Y;
                if (_b.LedgerRoom) foreach (LedgerSpawn sp in _b.LedgerSpawns) h = h * 31 + sp.Cell.X * 101 + sp.Cell.Y + (int)sp.Side * 7;
                return h;
            }
        }


        private static void CellSigs(int[] into)
        {
            unchecked
            {
                for (int i = 0; i < into.Length; i++) into[i] = 17;
                Grid g = _b.Grid;
                System.Func<Pos, int> at = p => g.InBounds(p) ? p.Y * g.W + p.X : -1;
                int k;
                foreach (Hole o in _b.Holes) if ((k = at(o.Pos)) >= 0) into[k] = into[k] * 31 + (o.Pending ? 2 : 1);
                foreach (Pos c in _tipping) if ((k = at(c)) >= 0) into[k] = into[k] * 31 + 11;
                for (int i = 0; i < into.Length; i++)
                    if (_b.IsShelf(g.At(i))) into[i] = into[i] * 31 + (SeeThrough(new Pos(g.At(i).X, g.At(i).Y - 1)) ? 2 : 1);
                _marksNow = RoomMarks();
                foreach (SceneMarksState.Mark m in _marksNow) if ((k = at(m.Cell)) >= 0) into[k] = into[k] * 31 + m.No + 9;
                for (int i = 0; i < into.Length; i++)
                    if (Opening(g.At(i))) into[i] = into[i] * 31 + (StandingAt(g.At(i)).Count > 0 ? 2 : 1);
                foreach (Trap t in _b.Traps)
                    if ((k = at(t.Pos)) >= 0) into[k] = into[k] * 31 + (t.Sprung ? 2 : 1);
                foreach (Trap t in _b.FoeTraps)
                    if ((k = at(t.Pos)) >= 0) into[k] = into[k] * 31 + 3;
                foreach (PoolsState.Pool p in PoolsState.All(_b))
                    if (p.Kind.Form != GroundForm.Patch) foreach (Pos c in p.Cells) if ((k = at(c)) >= 0) into[k] = into[k] * 31 + p.No * 7 + 5;
                foreach (Container c in _b.Containers)
                    if ((k = at(c.Pos)) >= 0) into[k] = into[k] * 31 + (c.Searched ? 1 : 0) + (BoxSpent(c) ? 2 : 0) + (c.Marked ? 4 : 0) + CrateKey(c).GetHashCode();
                foreach (Door d in _b.Doors)
                {
                    if ((k = at(d.Pos)) < 0) continue;
                    into[k] = into[k] * 31 + (d.Open ? 1 : 0) + (d.Locked ? 2 : 0);
                    if (d.Shutter && _b.LedgerRoom) foreach (bool on in _b.ShutterBeat(d, 4)) into[k] = into[k] * 3 + (on ? 1 : 2);
                }
                if (_b.Alarm != null && (k = at(_b.Alarm.Cell)) >= 0)
                    into[k] = into[k] * 31 + (int)_b.Alarm.State;
                foreach (Machine m in _b.Machines)
                    if ((k = at(m.Pos)) >= 0) foreach (bool on in _b.MachineBeat(m, 4)) into[k] = into[k] * 3 + (on ? 1 : 2);
                foreach (ShutterSwitch s in _b.Switches) if ((k = at(s.Pos)) >= 0) into[k] = into[k] * 31 + (_b.SwitchOn(s) ? 2 : 1);
                if (_b.LedgerRoom)
                    for (int i = 0; i < _b.LedgerSpawns.Count; i++)
                        if ((k = at(_b.LedgerSpawns[i].Cell)) >= 0) into[k] = into[k] * 31 + (_b.SpawnWarned(i) ? 2 : 1);
            }
        }


        private static int HoodSig()
        {
            unchecked
            {
                int h = 5;
                if (_b.Machines.Count > 0) foreach (Pos c in _b.HoodCells()) h = h * 31 + c.X * 101 + c.Y;
                return h;
            }
        }

        private static int[] _cellSig = new int[0], _cellSigNow = new int[0];
        private static bool[] _redraw = new bool[0];
        private static int _globalSig, _hoodSig;

        internal static int DevStaticCellsRedrawn;


        private static readonly List<List<string>> _devBeatsAt = new List<List<string>>(), _devShutterAt = new List<List<string>>(), _devSideAt = new List<List<string>>();
        private static int[] _devMachAt = new int[0], _devMachArtAt = new int[0];

        private static void RebuildObjectsNow()
        {
            Grid g = _b.Grid;
            long clearT0 = Hitch.Now();
            EnsureCellBoxes(g);
            int n = _objS.Count;
            if (_cellSig.Length != n) { _cellSig = new int[n]; _cellSigNow = new int[n]; _redraw = new bool[n]; _lightOk = false; }
            int gs = GlobalSig(), hs = HoodSig();
            CellSigs(_cellSigNow);
            DrawPatchPictures();
            DrawHarmEdges();
            DrawFloorMarks();
            RelightIfGroundChanged();


            bool whole = !_lightOk || gs != _globalSig;

            bool audit = !whole && DevAuditStatic && !_playing;
            int redrawn = 0;
            for (int i = 0; i < n; i++)
            {
                _redraw[i] = whole || audit || _cellSigNow[i] != _cellSig[i];
                if (whole || _cellSigNow[i] != _cellSig[i]) redrawn++;
            }
            ClearStrays(_objectLayer, _objS, _objD);
            ClearStrays(_topLayer, _topS, _topD);
            List<string> before = audit ? StaticPrint() : null;
            for (int i = 0; i < n; i++)
            {
                if (_redraw[i]) { Clear(_objS[i]); Clear(_topS[i]); }
                ClearKeepUnits(_objD[i]); ClearKeepUnits(_topD[i]);
            }
            Hitch.Add(Hitch.ClearOld, clearT0);
            DevStaticCellsRedrawn = redrawn;
            if (redrawn == 0) DevLightRebuilds++;
            DevCratesDrawn.Clear();
            DevAlarmBell = "";
            _headIcons.Clear();
            _headStack.Clear();
            _headFrames.Clear();
            AllyLooksClear();
            _headBody.Clear();
            TraitIconsClear();
            if (whole || audit || hs != _hoodSig) DrawHood();
            DevCellRecordsSize(n);
            RectTransform objLayer = _objectLayer, topLayer = _topLayer;
            UnitBoxesBegin();
            try { DrawCells(g, _redraw); }
            finally { _objectLayer = objLayer; _topLayer = topLayer; UnitBoxesEnd(); }
            DevCellRecordsJoin();
            if (before != null) AuditCompare(before);
            System.Array.Copy(_cellSigNow, _cellSig, n);
            _globalSig = gs;
            _hoodSig = hs;
            _lightOk = true;
            int count = 0;
            for (int i = 0; i < n; i++) count += _objS[i].childCount + _objD[i].childCount + _topS[i].childCount + _topD[i].childCount;
            DevObjCount = count;
        }

        private static void DevCellRecordsSize(int n)
        {
            if (_devMachAt.Length == n) return;
            _devBeatsAt.Clear(); _devShutterAt.Clear(); _devSideAt.Clear();
            for (int i = 0; i < n; i++) { _devBeatsAt.Add(new List<string>()); _devShutterAt.Add(new List<string>()); _devSideAt.Add(new List<string>()); }
            _devMachAt = new int[n]; _devMachArtAt = new int[n];
        }


        private static void DevCellRecordsStart()
        {
            DevBeats.Clear(); DevShutterBeats.Clear(); DevSideDoors.Clear();
            DevMachinesDrawn = DevMachinesArt = 0;
        }

        private static void DevCellRecordsTake(int ci)
        {
            _devBeatsAt[ci].Clear(); _devBeatsAt[ci].AddRange(DevBeats);
            _devShutterAt[ci].Clear(); _devShutterAt[ci].AddRange(DevShutterBeats);
            _devSideAt[ci].Clear(); _devSideAt[ci].AddRange(DevSideDoors);
            _devMachAt[ci] = DevMachinesDrawn; _devMachArtAt[ci] = DevMachinesArt;
        }


        private static void DevCellRecordsJoin()
        {
            DevCellRecordsStart();
            for (int i = 0; i < _devMachAt.Length; i++)
            {
                DevBeats.AddRange(_devBeatsAt[i]); DevShutterBeats.AddRange(_devShutterAt[i]); DevSideDoors.AddRange(_devSideAt[i]);
                DevMachinesDrawn += _devMachAt[i]; DevMachinesArt += _devMachArtAt[i];
            }
        }


        private static void DrawCells(Grid g, bool[] redraw)
        {
            for (int y = 0; y < g.H; y++)
            {
                for (int x = 0; x < g.W; x++)
                {
                    Pos c = new Pos(x, y);
                    float px = _ox + x * _cell, py = _oy + y * _cell;
                    int ci = y * g.W + x;
                    _objectLayer = _objS[ci]; _topLayer = _topS[ci];
                    if (redraw[ci]) {
                    DevCellRecordsStart();

                    foreach (Hole h in _b.Holes)
                    {
                        if (h.Pos != c) continue;
                        using (Stands(StandKind.Flat))
                            if (!Sprite(_objectLayer, "nr_hole", px, py, false))
                                Ui.Box(_objectLayer, px + _cell * 0.20f, py + _cell * 0.36f, _cell * 0.60f, _cell * 0.36f, ColHole);
                        if (h.Pending) Ui.Text(_topLayer, px, py + _cell * 0.02f, _cell, _cell * 0.4f, _cell * 0.30f, TextAlignmentOptions.Center, Ui.Bad, "!");
                    }


                    using (Stands(StandKind.Flat)) DrawTrapAt(c, px, py);
                    using (Stands(StandKind.Flat)) DrawGroundItem(c, px, py);
                    using (Stands(StandKind.Door)) DrawSideDoor(c, px, py);
                    DrawUpperProp(c, px, py);




                    if (Opening(c))
                    using (Stands(StandKind.Flat))
                    {
                        Sprite(_objectLayer, "nr_doorway", px, py, x >= g.W / 2);
                        if (StandingAt(c).Count == 0) Sprite(_objectLayer, "nr_doorway_arrows", px, py, x >= g.W / 2);
                    }

                    Terrain t = g.Get(c);
                    Container box = null;
                    foreach (Container k in _b.Containers) if (k.Pos == c && !k.Cover) box = k;
                    if (box != null)
                    {
                        string key = CrateKey(box);
                        DrawCrateMark(box, key, px, py);

                        using (Stands(StandKind.Box))
                            if (!Standing(key, px, py, BoxSpent(box) ? (Color?)CrateEmptiedTint : null))
                                Block(px, py, 0.12f, 0.30f, box.Searched ? ColCrateDone : box.Marked ? ColCrateTarget : ColCrateTop);
                        if (box.Marked && !box.Searched)

                        {

                            Ui.Box(_objectLayer, px + _cell * 0.24f, py + _cell * 0.02f, _cell * 0.52f, _cell * 0.26f, new Color(0.08f, 0.06f, 0.07f, 0.75f));
                            Ui.Text(_objectLayer, px, py - _cell * 0.06f, _cell, _cell * 0.4f, _cell * 0.22f, TextAlignmentOptions.Center, Ui.Warn, Loc.T("nightrun.battle.box_target_tag"));
                        }
                    }
                    else if (_b.HasBackDoor && c == _b.BackDoor) using (Stands(StandKind.Door)) DrawBackDoor(px, py);
                    else if (t == Terrain.FullCover && PoolsState.Thing(_b, c) != null)
                    {
                        using (Stands(StandKind.Box)) if (!DrawGroundCover(c, px, py)) Block(px, py, 0f, 0.45f, ColDoor);
                    }
                    else if (t == Terrain.FullCover && _b.IsShelf(c)) using (Stands(StandKind.Box)) DrawShelf(x, y, px, py);
                    else if (t == Terrain.FullCover)
                    using (Stands(StandKind.Wall))
                    {
                        if (!Sprite(_objectLayer, "nr_wall", px, py, false)) Wall(x, y, px, py);
                        DrawUpperWallDecor(c, px, py);
                    }
                    else if (_tipping.Contains(c)) { }
                    else if (t == Terrain.HalfCover && MachineAt(c) != null) using (Stands(StandKind.Box)) DrawMachine(MachineAt(c), px, py);
                    else if (t == Terrain.HalfCover && SwitchAt(c) != null) using (Stands(StandKind.Box)) DrawSwitch(SwitchAt(c), px, py);
                    else if (t == Terrain.HalfCover)
                    {

                        bool raised;
                        using (Stands(StandKind.Box)) raised = DrawGroundCover(c, px, py);
                        if (!raised)
                        {
                        string ck = CoverKey(x, y);
                        DrawCoverMark(c, ck, px, py);
                        using (Stands(StandKind.Box)) if (!Standing(ck, px, py)) Block(px, py, 0.07f, 0.24f, ColCoverTop, ColCoverFront);
                        }
                    }


                    if (_b.Alarm != null && _b.Alarm.Cell == c) DrawAlarm(x, y, px, py);

                    using (Stands(StandKind.Door)) foreach (Door d in _b.Doors) if (d.Pos == c) DrawDoor(d, x, y, px, py);

                    using (Stands(StandKind.Lamp)) DrawSceneLamps(c, px, py);
                    using (Stands(StandKind.Wall)) DrawWallMarks(c, px, py);

                    DevCellRecordsTake(ci);
                    }
                    _objectLayer = _objD[ci]; _topLayer = _topD[ci];
                    using (Stands(StandKind.Box)) DrawDroppedCrate(c, px, py);
                    Unit lying = _b.BodyAt(c);
                    if (lying != null)
                    {



                        string bodyKey = PictureOf(lying, true).Key;

                        int before = _objectLayer.childCount;
                        bool figure;
                        using (Stands(StandKind.Body)) figure = FigureLying(_objectLayer, lying, px, py);
                        var lies = Stands(StandKind.Flat);
                        if (figure) { }
                        else if (lying.Id == Battle.HeroId && PlayerLook(_objectLayer, lying, px, py, lying.Facing == Dir.Left, true)) { }
                        else if (bodyKey == null || !Sprite(_objectLayer, bodyKey, px, py, false, NativeScale(bodyKey)))
                            Ui.Box(_objectLayer, px + _cell * 0.12f, py + _cell * 0.56f, _cell * 0.76f, _cell * 0.26f, ColBody);
                        lies.Dispose();
                        ShadeAt(_objectLayer, ShadeKind.Lying, before);
                        bool bleeding = lying.Body == BodyState.Bleeding;
                        DrawFallingBar(_topLayer, lying, px, py);
                        string word = IsMate(lying) ? MateDownWord(lying) : bleeding ? null : Loc.T(lying.Body == BodyState.Dead ? "nightrun.battle.body_dead" : "nightrun.battle.body_ko");
                        if (word != null)
                        {

                            float ww = Ui.TextW(word, _cell * 0.18f) + _cell * 0.12f;
                            Ui.Box(_topLayer, px + (_cell - ww) / 2f, py + _cell * 0.33f, ww, _cell * 0.24f, new Color(0.09f, 0.07f, 0.12f, 0.84f));
                            Ui.Text(_topLayer, px, py + _cell * 0.30f, _cell, _cell * 0.30f, _cell * 0.18f, TextAlignmentOptions.Center, Ui.Ink, word);
                        }
                    }

                    using (Stands(StandKind.Flat)) DrawGateCard(c, px, py);
                    bool bell = false;
                    foreach (Unit u in StandingAt(c))
                    {
                        DrawUnit(u, px, py);
                        bell |= ReachesAbove(u, py);
                    }
                    if (bell && _b.Alarm != null && _b.Alarm.Cell == new Pos(c.X, c.Y - 1)) AlarmBell(px, py - _cell);



                    foreach (Hole h in _b.Holes)
                        if (h.Pos == c && HoleCovered(c)) using (Stands(StandKind.Flat)) HoleLip(px, py);
                }
            }
        }


        private static Sprite GroundPicture(PoolsState.Pool p)
        {
            string name = p.PictureName;
            return name == null ? null : ModPicture(p.Source, name);
        }

        private static int _patchSig;


        private static void DrawPatchPictures()
        {
            int now = 17;
            foreach (PoolsState.Pool p in PoolsState.All(_b)) if (p.Kind.Form == GroundForm.Patch) now = now * 31 + p.Pos.GetHashCode() * 7 + (p.KindId ?? "").GetHashCode();
            if (_patchLayer != null && now == _patchSig) return;
            _patchSig = now;
            if (_patchLayer != null) UnityEngine.Object.Destroy(_patchLayer.gameObject);
            _patchLayer = Ui.Rect(_floorLayer, "patches", 0f, 0f, CanvasW, CanvasH);
            if (_standPatches != null) UnityEngine.Object.Destroy(_standPatches.gameObject);
            _standPatches = Ui.Rect(_standLayer, "patches", 0f, 0f, CanvasW, CanvasH);
            foreach (bool edge in new[] { true, false })
                foreach (PoolsState.Pool p in PoolsState.All(_b))
                {
                    if (p.Kind.Form != GroundForm.Patch || edge && !HarmsYou(p.Pos)) continue;
                    Sprite s = PatchPicture(p);
                    if (s == null) continue;
                    float w = ArtSize(s).x, h = ArtSize(s).y, x = _ox + (p.Pos.X + 0.5f) * _cell - w / 2f, y = _oy + (p.Pos.Y + 0.5f) * _cell - h / 2f;
                    RectTransform layer = p.Kind.Upright ? _standPatches : _patchLayer;
                    if (edge) { HarmMark(layer, s, x, y, w, h); continue; }
                    Image img = Ui.Box(layer, x, y, w, h, Ambient);
                    img.sprite = s;
                    if (p.Kind.Upright) ShadeUnder(img, ShadeKind.Thing);
                }
        }

        private static readonly Color HarmEdge = new Color(1f, 0.20f, 0.16f);
        private static RectTransform _harmEdges;
        private static string _harmSig;


        private static void HarmMark(RectTransform layer, Sprite s, float x, float y, float w, float h)
        {
            if (s != null) DrawOutline(layer, "harm:" + s.GetInstanceID(), s, HarmEdge, x, y, w, h);
        }

        private static bool HarmsYou(Pos c) { HashSet<Pos> h = _b.HarmsKnownTo(_b.Hero); return h != null && h.Contains(c); }


        private static void DrawHarmEdges()
        {
            var cells = new HashSet<Pos>();
            foreach (PoolsState.Pool p in PoolsState.All(_b))
                if (p.Kind.Form == GroundForm.Patch && HarmsYou(p.Pos) && PatchPicture(p) == null) cells.Add(p.Pos);
            string now = OutlineKey(cells, HarmEdge);
            if (_harmEdges != null && now == _harmSig) return;
            _harmSig = now;
            if (_harmEdges != null) UnityEngine.Object.Destroy(_harmEdges.gameObject);
            _harmEdges = Ui.Rect(_tintLayer, "harm", 0f, 0f, CanvasW, CanvasH);
            Outline(_harmEdges, cells, HarmEdge, Mathf.Max(2f, Mathf.Round(_cell / 48f)));
        }


        private static readonly int[,] JoinDirs = { { 0, -1 }, { 1, 0 }, { 0, 1 }, { -1, 0 }, { 1, -1 }, { 1, 1 }, { -1, 1 }, { -1, -1 } };


        private static Sprite PatchPicture(PoolsState.Pool p) { return JoinedPicture(p) ?? GroundPicture(p); }


        private static Sprite JoinedPicture(PoolsState.Pool p)
        {
            if (p.Kind.Picture == null || p.Kind.Pictures != null) return null;
            var on = new bool[8];
            for (int i = 0; i < 8; i++)
            {
                PoolsState.Pool? o = PoolsState.On(_b, new Pos(p.Pos.X + JoinDirs[i, 0], p.Pos.Y + JoinDirs[i, 1]));
                on[i] = o != null && o.Value.KindId == p.KindId;
            }
            on[4] &= on[0] && on[1]; on[5] &= on[2] && on[1]; on[6] &= on[2] && on[3]; on[7] &= on[0] && on[3];
            int m = 0;
            for (int i = 0; i < 8; i++) if (on[i]) m |= 1 << i;
            return ModPicture(p.Source, p.Kind.Picture + "_" + m);
        }

        private static void DrawGroundItem(Pos c, float px, float py)
        {
            PoolsState.Pool? on = PoolsState.Thing(_b, c);
            if (on == null || on.Value.Kind.Form != GroundForm.Item) return;
            DrawLying(GroundPicture(on.Value), px, py, HarmsYou(c));
        }


        private static void DrawLying(Sprite s, float px, float py, bool harm = false)
        {
            float w = _cell * 0.5f;
            if (s == null) { Ui.Box(_objectLayer, px + _cell * 0.34f, py + _cell * 0.60f, _cell * 0.32f, _cell * 0.24f, Ui.Warn); return; }
            float h = w * s.rect.height / s.rect.width;
            if (harm) HarmMark(_objectLayer, s, px + (_cell - w) / 2f, py + _cell * 0.92f - h, w, h);
            Ui.Box(_objectLayer, px + (_cell - w) / 2f, py + _cell * 0.92f - h, w, h, Ambient).sprite = s;
        }


        private static bool DrawGroundCover(Pos c, float px, float py)
        {
            PoolsState.Pool? on = PoolsState.Thing(_b, c);
            if (on == null || !on.Value.Kind.Solid || (on.Value.Look == null && on.Value.Kind.Picture == "nr_cover")) return false;
            Sprite s = GroundPicture(on.Value);
            if (s == null) return false;
            if (c != on.Value.Pos) return true;
            if (on.Value.Kind.Form == GroundForm.Cover) DrawGroundMark(on.Value, s, px, py, _cell * on.Value.Kind.Width);
            ShadeUnder(DrawGroundUpright(_objectLayer, on.Value, s, px, py), ShadeKind.Thing);
            return true;
        }


        private static Image DrawGroundUpright(RectTransform layer, PoolsState.Pool on, Sprite s, float px, float py)
        {
            float w = _cell * on.Kind.Width, h = w * s.rect.height / s.rect.width;
            Image img = Ui.Box(layer, px, py + _cell - h, w, h, Ambient);
            img.sprite = s;
            return img;
        }


        internal static readonly HashSet<Pos> DevGateCardDrawn = new HashSet<Pos>();





        private static void DrawGateCard(Pos c, float px, float py)
        {
            DevGateCardDrawn.Remove(c);
            if (!_b.GateCardAt(c)) return;
            if (!Sprite(_topLayer, "nr_gatecard", px, py, false)) return;
            DevGateCardDrawn.Add(c);
        }

        private static readonly Color ColAlarm = new Color(0.47f, 0.44f, 0.51f);
        private static readonly Color ColCable = new Color(0.16f, 0.14f, 0.20f);
        private static readonly Color ColCableCut = new Color(0.85f, 0.55f, 0.30f);





        private static void DrawAlarm(int x, int y, float px, float py)
        {
            AlarmState st = _b.Alarm.State;
            using (Stands(StandKind.Wall)) AlarmCable(x, y, px, py, st == AlarmState.Cut);
            string key = st == AlarmState.Cut ? "nr_alarm_cut" : st == AlarmState.Rung ? "nr_alarm_rung" : "nr_alarm";
            using (Stands(StandKind.Box))
                if (!Standing(key, px, py))
                {
                    Block(px, py, 0.27f, 0.30f, ColAlarm);
                    Ui.Box(_objectLayer, px + _cell * 0.42f, py + _cell * 0.12f, _cell * 0.16f, _cell * 0.10f, st == AlarmState.Cut ? Ui.Off : Ui.Bad);
                }
        }


        private static bool ReachesAbove(Unit u, float py)
        {
            HeadRow.Stack s;
            return _headStack.TryGetValue(u.Id, out s) && s.Top < py - _cell * 0.25f;
        }


        internal static string DevAlarmBell = "";





        private static void AlarmBell(float px, float py)
        {
            AlarmState st = _b.Alarm.State;
            Ui.Box(_topLayer, px + _cell * 0.375f, py + _cell * 0.01f, _cell * 0.25f, _cell * 0.23f, HdPlate);
            Ui.Box(_topLayer, px + _cell * 0.40f, py + _cell * 0.025f, _cell * 0.20f, _cell * 0.20f,
                st == AlarmState.Cut ? HdNoShield : st == AlarmState.Rung ? HdYellow : HdHot).sprite = HdIcon("nr_icon_alarm");
            DevAlarmBell = st.ToString();
        }


        private static void AlarmCable(int x, int y, float px, float py, bool cut)
        {
            float t = Mathf.Max(2f, Mathf.Round(_cell * 0.06f));
            float x0, y0, x1, y1;
            bool vertical;
            if (IsWall(x, y - 1)) { vertical = true; x0 = x1 = px + _cell * 0.36f; y0 = py; y1 = py + _cell * 0.52f; }
            else if (IsWall(x - 1, y)) { vertical = false; y0 = y1 = py + _cell * 0.70f; x0 = px; x1 = px + _cell * 0.28f; }
            else if (IsWall(x + 1, y)) { vertical = false; y0 = y1 = py + _cell * 0.70f; x0 = px + _cell * 0.72f; x1 = px + _cell; }
            else if (IsWall(x, y + 1)) { vertical = true; x0 = x1 = px + _cell * 0.36f; y0 = py + _cell * 0.90f; y1 = py + _cell; }
            else return;
            if (!cut)
            {
                if (vertical) Ui.Box(_objectLayer, x0 - t / 2f, y0, t, y1 - y0, ColCable);
                else Ui.Box(_objectLayer, x0, y0 - t / 2f, x1 - x0, t, ColCable);
                return;
            }

            float len = vertical ? y1 - y0 : x1 - x0, a = len * 0.35f, b = len * 0.65f;
            if (vertical)
            {
                Ui.Box(_objectLayer, x0 - t / 2f, y0, t, a, ColCable);
                Ui.Box(_objectLayer, x0 - t / 2f, y0 + b, t, len - b, ColCable);
                Ui.Box(_objectLayer, x0 - t / 2f, y0 + a - t, t, t, ColCableCut);
                Ui.Box(_objectLayer, x0 - t / 2f, y0 + b, t, t, ColCableCut);
            }
            else
            {
                Ui.Box(_objectLayer, x0, y0 - t / 2f, a, t, ColCable);
                Ui.Box(_objectLayer, x0 + b, y0 - t / 2f, len - b, t, ColCable);
                Ui.Box(_objectLayer, x0 + a - t, y0 - t / 2f, t, t, ColCableCut);
                Ui.Box(_objectLayer, x0 + b, y0 - t / 2f, t, t, ColCableCut);
            }
        }


        private static List<Unit> StandingAt(Pos c)
        {
            var l = new List<Unit>();
            if (!_playing)
            {
                Unit one = _b.UnitAt(c);
                if (one != null) l.Add(one);
                return l;
            }
            foreach (Unit u in _b.Units)
            {
                if (u.Pos != c || (u.Down && !u.Captive && !BitesLeft(u))) continue;
                if (u.Captive && _b.IsOccupied(c)) continue;
                l.Add(u);
            }
            return l;
        }





        private static bool BitesLeft(Unit u)
        {
            if (!u.IsAlly) return false;
            for (int i = Math.Max(0, _queueAt - 1); i < _queue.Count; i++)
                if (_queue[i].UnitId == u.Id && (_queue[i].Type == EventType.MeleeHit || _queue[i].Type == EventType.MeleeMiss)) return true;
            return false;
        }


        private static bool HoleCovered(Pos c)
        {
            if (_b.BodyAt(c) != null) return true;
            foreach (Unit u in StandingAt(c)) if (!IsRat(u)) return true;
            return false;
        }


        private static void HoleLip(float px, float py)
        {
            const float part = 0.35f;
            Sprite s = Art.Get("nr_hole");
            if (s == null)
            {
                Ui.Box(_objectLayer, px + _cell * 0.20f, py + _cell * 0.62f, _cell * 0.60f, _cell * 0.10f, ColHole);
                return;
            }
            float h = _cell * s.rect.height / s.rect.width;
            TexturePart(s, px, py + _cell - h * part, _cell, h * part, 0f, part, Ambient);
        }








        private static void Wall(int x, int y, float px, float py)
        {
            const float lift = 0.45f;
            float h = _cell * lift;
            bool fade = OverFloor(new Pos(x, y - 1)) && !DoorAt(new Pos(x, y - 1));


            bool frontRun = FrontRun(x, y);
            bool doorBelow = SideDoorAt(x, y + 1) && Art.Get("nr_door_side") != null && !frontRun;

            Sprite top, front;
            Color frontTint;
            bool wallFlip;
            WallArt(x, y, out top, out front, out frontTint, out wallFlip);
            if (top != null && front != null)
            {

                Color tint = WallTopTintLight * Ambient;
                if (InUpper) tint *= UpWallTint;
                if (fade)
                {


                    TexturePart(top, px, py - h, _cell, h, 1f - lift, 1f, tint, wallFlip);
                    TexturePart(top, px, py, _cell, _cell - h, 0f, 1f - lift, tint, wallFlip);
                }
                else TexturePart(top, px, py - h, _cell, _cell, 0f, 1f, tint, wallFlip);




                if (!OutsideLip(x, y, px, py, h)) TexturePart(front, px, py + _cell - h, _cell, h, 0f, 1f, frontTint * Ambient, wallFlip);
                FootLine(x, y, px, py);
                return;
            }
            if (fade)
            {
                Ui.Box(_objectLayer, px, py - h, _cell, h, ColWallTop);
                Ui.Box(_objectLayer, px, py, _cell, _cell - h, ColWallTop);
                Ui.Box(_objectLayer, px, py + _cell - h, _cell, h, ColWallFront);
                return;
            }
            Block(px, py, 0f, lift, ColWallTop, ColWallFront);
        }


        private static void FootLine(int x, int y, float px, float py)
        {
            if (OverFloor(new Pos(x, y + 1)))
                Ui.Box(_objectLayer, px, py + _cell, _cell, Mathf.Round(_cell * 0.16f), new Color(0.04f, 0.03f, 0.06f, 0.45f));
        }


        private static void WallArt(int x, int y, out Sprite top, out Sprite front, out Color frontTint, out bool flip)
        {


            int k = WallVariant(x, y, out flip);
            top = WallTop(k);
            front = WallFront(k);
            frontTint = WallFrontTint;
            if (!InUpper) return;

            Sprite ut = UpperWallTop(x, y), uf = UpperWallFront(x);
            if (ut != null && uf != null) { top = ut; front = uf; flip = false; frontTint = Color.white; }
        }


        private static Sprite WallPlate(int x, int y, int row, out Color tint, out bool flip)
        {
            float k = row == 0 ? 0.62f : row == 1 ? 0.74f : 0.60f;
            Sprite upper = InUpper ? UpperWallPlate : null;
            if (upper != null) k *= 0.62f;
            tint = new Color(k * 0.96f, k * 0.92f, k * 1.08f, 1f);
            Sprite own = WallTop(WallVariant(x + row * 5, y + row * 3, out flip));
            if (upper == null) return own;
            flip = false;
            return upper;
        }


        private static readonly Color WallFrontTint = new Color(0.50f, 0.48f, 0.58f, 1f);
        private static readonly Color WallTopTintLight = new Color(0.98f, 0.96f, 1.00f, 1f);

        private static readonly Color DoorLeaf = new Color(0.36f, 0.44f, 0.46f);
        private static readonly Color DoorLeafDark = new Color(0.20f, 0.24f, 0.27f);
        private static readonly Color DoorHazard = new Color(0.86f, 0.66f, 0.24f);


        private static void DrawDoor(Door d, int x, int y, float px, float py)
        {
            if (d.Shutter) { DrawShutter(d, x, y, px, py); DrawShutterBeat(d, px, py); return; }
            bool locked = d.Locked && !d.Open;

            if (SideWalled(x, y)) { DoorSide(x, y, px, py, d.Open, locked, d); return; }


            if (Sprite(_objectLayer, DoorFront(d), px, py, false))
            {
                if (locked && Art.Get("nr_door_locked") == null) LockMark(px, py);
                return;
            }
            if (locked) { Block(px, py, 0f, 0.45f, ColDoor); LockMark(px, py); return; }
            if (!d.Open) Block(px, py, 0f, 0.45f, ColDoor);
            else
            {

                Ui.Box(_objectLayer, px, py - _cell * 0.45f, _cell * 0.10f, _cell * 1.45f, ColDoor);
                Ui.Box(_objectLayer, px + _cell * 0.90f, py - _cell * 0.45f, _cell * 0.10f, _cell * 1.45f, ColDoor);
            }
        }


        private static void LockMark(float px, float py) { Ui.Box(_objectLayer, px + _cell * 0.39f, py + _cell * 0.36f, _cell * 0.22f, _cell * 0.24f, Ui.Warn); }


        private static string DoorFront(Door d)
        {
            if (d.Shutter) return d.Open ? "nr_shutter_open" : "nr_shutter";
            return DoorKey(d.Open ? "nr_door_open" : d.Locked && Art.Get("nr_door_locked") != null ? "nr_door_locked" : "nr_door", d);
        }












        private static void DoorSide(int x, int y, float px, float py, bool open, bool locked, Door d = null)
        {
            const float lift = 0.45f;
            float h = _cell * lift, leafW = Mathf.Round(_cell * 0.30f), lx = px + (_cell - leafW) / 2f;
            Sprite tile = Art.Get(DoorKey(open ? "nr_door_side_open" : locked ? "nr_door_side_locked" : "nr_door_side", d));
            if (tile != null)
            {
                Image img = Ui.Box(_objectLayer, px, py - h, _cell, _cell, WallTopTintLight * Ambient * (InUpper ? UpWallTint : Color.white));
                img.sprite = tile;


                return;
            }
            if (open)
            {


                Ui.Box(_objectLayer, px + _cell / 2f - 2f, py, 4f, _cell, new Color(0.05f, 0.04f, 0.07f, 0.45f));
                return;
            }
            Wall(x, y, px, py);

            Ui.Box(_objectLayer, lx - 2f, py - h, leafW + 4f, _cell, DoorLeafDark);
            Ui.Box(_objectLayer, lx, py - h, leafW, _cell - h + h, DoorLeaf);
            for (float sy = py - h + _cell * 0.08f; sy < py + _cell - h - _cell * 0.06f; sy += _cell * 0.22f)
                Ui.Box(_objectLayer, lx, sy, leafW, _cell * 0.08f, DoorHazard);
            Ui.Box(_objectLayer, lx, py + _cell - h, leafW, h, DoorLeafDark);
            if (locked) LockMark(px, py);
        }


        private static bool IsWall(int x, int y) { return TallAt(x, y) && !_b.IsShelf(new Pos(x, y)); }


        private static bool TallAt(int x, int y)
        {
            Pos p = new Pos(x, y);
            return _b.Grid.InBounds(p) && _b.Grid.Get(p) == Terrain.FullCover;
        }













        internal static Color Ambient = Color.white;
        private static readonly Color SpriteBalance = new Color(0.87f, 0.85f, 0.92f, 1f);



        private struct HeadLook { public string Icon, Icon2, Tag, Tip, TraitTip; public Color Color; public List<HeadAct> Acts; public bool Grab; }
#if !NR_RELEASE

        private static readonly Dictionary<int, HeadLook> _devHeadDrawn = new Dictionary<int, HeadLook>();
#endif

        private static bool BalancedSprite(string key)
        {

            if (key.EndsWith("_up")) key = key.Substring(0, key.Length - 3);
            else if (key.EndsWith("_down")) key = key.Substring(0, key.Length - 5);
            return key.IndexOf(':') > 0 || key == "nr_player" || key == "nr_scav" || key == ScavDualKey || key.StartsWith("nr_rat") || key == "nr_thief" || key == "nr_thief_gun" || key == "nr_thief_blade" || key == "nr_body" || key.StartsWith("nr_thief_body")
                || key.StartsWith("nr_cartel") || key.StartsWith("nr_merc") || key.StartsWith("nr_switch")
                || key.StartsWith("nr_crate") || key.StartsWith("nr_cover") || key.StartsWith("nr_alarm");
        }
    }
}
