using UnityEngine;
#if PO_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PocketOrbit.Input
{
    /// <summary>
    /// Mouse stand-in for a pinching hand, for the Editor and for the emulator without hand
    /// simulation. Hold the left button to pinch; the point slides on a level plane through the
    /// planet, and the scroll wheel lifts or lowers that plane so throws can leave the table plane.
    /// </summary>
    public sealed class MousePinchSource : MonoBehaviour, IPinchSource
    {
        public Camera viewCamera;
        [Tooltip("Height of the plane the mouse point slides on; set by the app to the planet's height.")]
        public float planeHeight = 0.85f;
        public float liftPerNotch = 0.02f;

        public bool Tracking => _cam != null;
        public Vector3 Point { get; private set; }
        public bool Pinching { get; private set; }
        public bool Began { get; private set; }
        public bool Ended { get; private set; }

        private Camera _cam;
        private float _lift;

        private void Awake() => _cam = viewCamera != null ? viewCamera : Camera.main;

        private void Update()
        {
            Began = Ended = false;
            if (_cam == null) { _cam = Camera.main; return; }

            _lift = Mathf.Clamp(_lift + Scroll() * liftPerNotch, -0.3f, 0.3f);
            var plane = new Plane(Vector3.up, new Vector3(0, planeHeight + _lift, 0));
            var ray = _cam.ScreenPointToRay(MousePosition());
            if (plane.Raycast(ray, out var enter)) Point = ray.GetPoint(Mathf.Min(enter, 3f));

            if (!Pinching && ButtonDown()) { Pinching = true; Began = true; }
            else if (Pinching && !ButtonHeld()) { Pinching = false; Ended = true; _lift = 0; }
        }

#if PO_INPUT_SYSTEM
        private static Vector2 MousePosition() => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        private static bool ButtonDown() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        private static bool ButtonHeld() => Mouse.current != null && Mouse.current.leftButton.isPressed;
        private static float Scroll() => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
        private static Vector2 MousePosition() => UnityEngine.Input.mousePosition;
        private static bool ButtonDown() => UnityEngine.Input.GetMouseButtonDown(0);
        private static bool ButtonHeld() => UnityEngine.Input.GetMouseButton(0);
        private static float Scroll() => UnityEngine.Input.mouseScrollDelta.y;
#endif
    }
}
