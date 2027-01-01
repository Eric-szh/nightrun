using System;
using UnityEngine;

namespace NightRun
{




    internal enum StandKind
    {
        Card,
        Flat,
        Body,
        Box,
        Wall,
        Lamp,
        Door,
        Board,
    }

    internal sealed class StandMark : MonoBehaviour
    {
        public StandKind Kind;

        internal static StandKind Of(Transform picture)
        {
            StandMark m = picture.GetComponent<StandMark>();
            return m != null ? m.Kind : StandKind.Card;
        }
    }

    internal static partial class BattleView
    {

        private static StandSpan Stands(StandKind kind) { return new StandSpan(kind, _objectLayer, _topLayer); }

        private struct StandSpan : IDisposable
        {
            private readonly StandKind _kind;
            private readonly RectTransform _objects, _top;
            private readonly int _objectsAt, _topAt;

            public StandSpan(StandKind kind, RectTransform objects, RectTransform top)
            {
                _kind = kind; _objects = objects; _top = top;
                _objectsAt = objects.childCount; _topAt = top.childCount;
            }

            public void Dispose()
            {
                Mark(_objects, _objectsAt);
                Mark(_top, _topAt);
            }

            private void Mark(RectTransform layer, int from)
            {
                for (int i = from; i < layer.childCount; i++) layer.GetChild(i).gameObject.AddComponent<StandMark>().Kind = _kind;
            }
        }
    }
}
