using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>The beacon ring for "Thread the ring": a glowing circle that turns to face the user and breathes.</summary>
    public sealed class RingView : MonoBehaviour
    {
        private const int Segments = 48;
        private LineRenderer _line;
        private float _radius;
        public Transform faceTowards;

        public static RingView Make(Transform parent, Vector3 position, float radius)
        {
            var go = new GameObject("Beacon");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var v = go.AddComponent<RingView>();
            v._radius = radius;
            v._line = go.AddComponent<LineRenderer>();
            v._line.sharedMaterial = Look.Line();
            v._line.useWorldSpace = false;
            v._line.loop = true;
            v._line.widthMultiplier = 0.005f;
            v._line.positionCount = Segments;
            v._line.startColor = v._line.endColor = Look.Beacon;
            for (var i = 0; i < Segments; i++)
            {
                var a = i * Mathf.PI * 2f / Segments;
                v._line.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius);
            }
            return v;
        }

        private void Update()
        {
            if (faceTowards != null)
                transform.rotation = Quaternion.LookRotation(transform.position - faceTowards.position, Vector3.up);
            var breathe = 1f + 0.06f * Mathf.Sin(Time.time * 2.4f);
            transform.localScale = Vector3.one * breathe;
            _line.widthMultiplier = 0.004f + 0.002f * (breathe - 0.94f) / 0.12f;
        }

        public float Radius => _radius;
    }
}
