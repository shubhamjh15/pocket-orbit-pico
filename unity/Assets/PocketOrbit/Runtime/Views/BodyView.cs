using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>A moon or the planet on the table: a sphere, and for moons a fading trail of where it has been.</summary>
    public sealed class BodyView : MonoBehaviour
    {
        public int BodyId { get; private set; }
        private TrailRenderer _trail;
        private float _targetScale;
        private float _scale;

        public static BodyView Make(Transform parent, int id, float radius, Color colour, bool trail)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = trail ? $"Moon {id}" : "Planet";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = Look.Solid(colour);
            var v = go.AddComponent<BodyView>();
            v.BodyId = id;
            v._targetScale = radius * 2f;
            v._scale = trail ? 0f : v._targetScale; // moons pop in, the planet is just there
            go.transform.localScale = Vector3.one * v._scale;

            if (trail)
            {
                v._trail = go.AddComponent<TrailRenderer>();
                v._trail.sharedMaterial = Look.Line();
                v._trail.time = 2.2f;
                v._trail.minVertexDistance = 0.004f;
                v._trail.widthCurve = new AnimationCurve(new Keyframe(0, radius * 0.9f), new Keyframe(1, 0));
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(colour, 0), new GradientColorKey(colour, 1) },
                    new[] { new GradientAlphaKey(0.55f, 0), new GradientAlphaKey(0, 1) });
                v._trail.colorGradient = g;
            }
            return v;
        }

        public void SetRadius(float radius) => _targetScale = radius * 2f;

        private void Update()
        {
            // Springy pop-in and a gentle swell when two moons merge.
            _scale = Mathf.Lerp(_scale, _targetScale, 1f - Mathf.Exp(-14f * Time.deltaTime));
            transform.localScale = Vector3.one * _scale;
        }
    }
}
