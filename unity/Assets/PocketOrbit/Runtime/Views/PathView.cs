using System.Collections.Generic;
using PocketOrbit.Core.Physics;
using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>
    /// The path a moon will take if you let go now, drawn as a line that fades with time. If the
    /// path ends on the planet its last stretch turns red, so the user learns to read a doomed throw
    /// before they make it.
    /// </summary>
    public sealed class PathView : MonoBehaviour
    {
        private LineRenderer _line;
        private readonly List<Vector3> _points = new List<Vector3>();

        public static PathView Make(Transform parent)
        {
            var go = new GameObject("Path");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PathView>();
            v._line = go.AddComponent<LineRenderer>();
            v._line.sharedMaterial = Look.Line();
            v._line.useWorldSpace = true;
            v._line.widthMultiplier = 0.004f;
            v._line.numCapVertices = 2;
            v._line.positionCount = 0;
            return v;
        }

        public void Show(Prediction p, Color colour)
        {
            _points.Clear();
            foreach (var pt in p.Points) _points.Add(pt.ToUnity());
            _line.positionCount = _points.Count;
            _line.SetPositions(_points.ToArray());

            var end = p.Fate == PredictedFate.Impact || p.Fate == PredictedFate.Merge ? Look.Danger : Look.WithAlpha(colour, 0f);
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(colour, 0), new GradientColorKey(colour, 0.7f), new GradientColorKey(end, 1) },
                new[] { new GradientAlphaKey(colour.a, 0), new GradientAlphaKey(colour.a * 0.6f, 0.7f), new GradientAlphaKey(end.a, 1) });
            _line.colorGradient = g;
        }

        public void Hide() => _line.positionCount = 0;
    }
}
