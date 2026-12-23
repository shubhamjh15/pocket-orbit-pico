using System.Collections.Generic;
using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;
using PocketOrbit.Input;
using PocketOrbit.Views;
using UnityEngine;

namespace PocketOrbit
{
    /// <summary>
    /// Pocket Orbit: a planet floats over your real table in passthrough. Pinch the air to pick up
    /// a moon, flick your wrist, and let go. Real gravity decides the rest. While you hold a moon,
    /// a line shows exactly where it will go, and the card says what kind of orbit you're about to
    /// make, so you learn orbital mechanics by feel: slower than circular falls in, faster stretches
    /// into an ellipse, faster still and it's gone.
    ///
    /// Put this on an empty GameObject in a scene with an XR Origin. Everything else is built here.
    /// </summary>
    public sealed class PocketOrbitApp : MonoBehaviour
    {
        [Tooltip("XR Origin of the rig; used for hand poses and to place the planet.")]
        public Transform xrOrigin;
        [Tooltip("Head camera. Falls back to Camera.main.")]
        public Transform head;
        [Tooltip("Planet distance in front of the user, metres.")]
        public float distance = 0.6f;
        [Tooltip("Planet height above the floor, metres; about a table top plus a hand's height.")]
        public float height = 0.95f;
        [Tooltip("How close (m) a pinch must be to the planet to clear the sky instead of making a moon.")]
        public float planetPinchMargin = 0.03f;

        private OrbitWorld _world;
        private LapCounter _laps;
        private MissionRunner _missions;
        private IPinchSource _pinch;
        private ThrowTracker _tracker;

        private Transform _root;
        private BodyView _held;
        private int _nextColour;
        private PathView _heldPath;
        private MissionCard _card;
        private RingView _ring;
        private Tones _tones;
        private readonly Dictionary<int, BodyView> _views = new Dictionary<int, BodyView>();
        private readonly List<WorldEvent> _newEvents = new List<WorldEvent>();
        private readonly MissionContext _ctx = new MissionContext();

        private void Start()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            _root = new GameObject("Pocket Orbit").transform;

            var forward = head != null ? Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized : Vector3.forward;
            if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
            var basePos = head != null ? head.position : Vector3.zero;
            var floor = xrOrigin != null ? xrOrigin.position.y : 0f;
            var centre = new Vector3(basePos.x, floor + height, basePos.z) + forward * distance;

            _world = new OrbitWorld();
            var planet = _world.AddPlanet(Tuning.PlanetMu, Tuning.PlanetRadius, centre.ToSim());
            _laps = new LapCounter();
            // Hang the beacon ring to the user's left of the planet, a little above it.
            var left = Vector3.Cross(forward, Vector3.up).normalized;
            _missions = MissionRunner.Default(planet.Position, (left * 0.32f + Vector3.up * 0.05f).ToSim());
            _tracker = new ThrowTracker();

            var planetView = BodyView.Make(_root, planet.Id, (float)planet.Radius, Look.Planet, trail: false);
            planetView.transform.position = centre;
            MakeBand(planetView.transform);

            _heldPath = PathView.Make(_root);
            _card = MissionCard.Make(_root, centre + Vector3.up * 0.22f);
            _card.faceTowards = head;
            _tones = Tones.Make(_root);

            foreach (var m in _missions.Missions)
                if (m is Beacon b)
                {
                    _ring = RingView.Make(_root, b.Position.ToUnity(), (float)b.Radius);
                    _ring.faceTowards = head;
                    _ring.gameObject.SetActive(false);
                }

            _pinch = MakePinchSource(centre.y);
            _ctx.World = _world;
            _ctx.Laps = _laps;
            _ctx.NewEvents = _newEvents;
        }

        private IPinchSource MakePinchSource(float planeHeight)
        {
#if PO_XR_HANDS
            var hands = gameObject.AddComponent<XRHandsPinchSource>();
            hands.origin = xrOrigin;
            _handsSource = hands;
#endif
            var mouse = gameObject.AddComponent<MousePinchSource>();
            mouse.planeHeight = planeHeight;
            _mouseSource = mouse;
            return mouse;
        }

        private IPinchSource _handsSource;
        private IPinchSource _mouseSource;

        /// <summary>Hands win whenever the headset sees them; otherwise the mouse drives.</summary>
        private IPinchSource ActivePinch()
        {
            if (_handsSource != null && (_handsSource.Tracking || _handsSource.Pinching)) return _handsSource;
            return _mouseSource;
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            HandleHand();

            var before = _world.Events.Count;
            _world.Advance(dt);
            _newEvents.Clear();
            for (var i = before; i < _world.Events.Count; i++) _newEvents.Add(_world.Events[i]);
            if (_world.Events.Count > 256) _world.Events.RemoveRange(0, _world.Events.Count - 64);

            _laps.Update(_world);
            // A soft chime as each moon closes a lap, so a stable orbit can be heard as well as seen.
            foreach (var id in _laps.Completed)
                if (_views.TryGetValue(id, out var lapped)) _tones.Lap(lapped.transform.position);
            _ctx.DeltaTime = dt;
            var finished = _missions.Update(_ctx);
            if (finished != null)
            {
                _card.Flash($"{finished.Title}: done!");
                _tones.MissionDone(_card.transform.position);
            }
            if (_ring != null) _ring.gameObject.SetActive(_missions.Current is Beacon);

            foreach (var ev in _newEvents) React(ev);
            SyncViews();
            _card.ShowMission(_missions);
        }

        private void HandleHand()
        {
            // Keep the source that picked the moon up until it lets go, so a throw never switches input halfway.
            if (_held == null) _pinch = ActivePinch();
            var planet = _world.Planet;
            var point = _pinch.Point;

            if (_pinch.Began)
            {
                var onPlanet = Vector3.Distance(point, planet.Position.ToUnity()) < planet.Radius + planetPinchMargin;
                if (onPlanet) { ClearSky(); return; }
                if (_world.MoonCount >= Tuning.MaxMoons) { _card.Flash("Sky's full. Pinch the planet to clear it"); return; }
                _tracker.Clear();
                _nextColour++;
                _held = BodyView.Make(_root, -_nextColour, (float)Tuning.MoonRadius, Look.Moon(_nextColour), trail: false);
            }

            if (_held != null && _pinch.Pinching)
            {
                _held.transform.position = point;
                _tracker.Add(Time.timeAsDouble, point.ToSim());
                var v = _tracker.ReleaseVelocity();
                var p = Predictor.PredictThrow(_world, Tuning.MoonMu, Tuning.MoonRadius, point.ToSim(), v, Tuning.PredictSeconds, Tuning.PredictPoints);
                var o = Orbit.From(point.ToSim() - planet.Position, v, planet.Mu, planet.Radius + Tuning.MoonRadius);
                _heldPath.Show(p, Look.Ghost);
                _card.ShowThrow(p, o);
            }

            if (_held != null && _pinch.Ended)
            {
                var v = _tracker.ReleaseVelocity();
                var colour = Look.Moon(_nextColour);
                Destroy(_held.gameObject);
                _held = null;
                _heldPath.Hide();
                _card.ClearThrow();
                var moon = _world.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, _tracker.Latest, v);
                var view = BodyView.Make(_root, moon.Id, (float)moon.Radius, colour, trail: true);
                view.transform.position = moon.Position.ToUnity();
                _views[moon.Id] = view;
                _tones.Release(view.transform.position, (float)v.Length);
            }
        }

        private void React(WorldEvent ev)
        {
            var at = ev.Where.ToUnity();
            switch (ev.Kind)
            {
                case WorldEventKind.Impact: _tones.Impact(at); Burst(at, Look.Danger); break;
                case WorldEventKind.Merge: _tones.Merge(at); break;
                case WorldEventKind.Escape: _tones.Escape(at); break;
            }
        }

        private void SyncViews()
        {
            var alive = new HashSet<int>();
            foreach (var b in _world.Bodies)
            {
                if (b.Kind != BodyKind.Moon) continue;
                alive.Add(b.Id);
                if (!_views.TryGetValue(b.Id, out var v)) continue;
                v.transform.position = b.Position.ToUnity();
                v.SetRadius((float)b.Radius);
            }
            var gone = new List<int>();
            foreach (var kv in _views) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (var id in gone)
            {
                Destroy(_views[id].gameObject);
                _views.Remove(id);
            }
        }

        private void ClearSky()
        {
            _world.RemoveMoons();
            _laps.Clear();
            foreach (var v in _views.Values) Destroy(v.gameObject);
            _views.Clear();
            if (_missions.AllDone) _missions.Restart();
            _card.Flash("Clear skies");
        }

        /// <summary>A pale band around the planet's equator so you can see it turn and read its tilt.</summary>
        private static void MakeBand(Transform planet)
        {
            var band = new GameObject("Band").AddComponent<LineRenderer>();
            band.transform.SetParent(planet, false);
            band.sharedMaterial = Look.Line();
            band.useWorldSpace = false;
            band.loop = true;
            band.widthMultiplier = 0.06f;
            band.startColor = band.endColor = Look.WithAlpha(Look.PlanetBand, 0.8f);
            const int n = 64;
            band.positionCount = n;
            for (var i = 0; i < n; i++)
            {
                var a = i * Mathf.PI * 2f / n;
                band.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.52f);
            }
            planet.gameObject.AddComponent<Spin>();
        }

        /// <summary>A short ring of red sparks where a moon hit the planet.</summary>
        private void Burst(Vector3 at, Color colour)
        {
            var go = new GameObject("Impact");
            go.transform.SetParent(_root, false);
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = 0.5f;
            main.startSpeed = 0.25f;
            main.startSize = 0.008f;
            main.startColor = colour;
            main.gravityModifier = 0f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.005f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Look.Line();
            ps.Play();
        }
    }
}
