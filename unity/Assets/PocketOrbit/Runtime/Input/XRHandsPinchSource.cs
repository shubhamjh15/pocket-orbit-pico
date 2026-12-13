#if PO_XR_HANDS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace PocketOrbit.Input
{
    /// <summary>
    /// Pinch from real hands through Unity XR Hands, which the PICO OpenXR runtime feeds on the
    /// headset and the PICO Emulator feeds with simulated or webcam hands. Whichever hand pinches
    /// first owns the throw until it lets go. Hysteresis (2 cm to close, 3.5 cm to open) stops a
    /// pinch from flickering open mid-throw, which would release the moon early.
    /// </summary>
    public sealed class XRHandsPinchSource : MonoBehaviour, IPinchSource
    {
        [Tooltip("XR Origin; joint poses are relative to it.")]
        public Transform origin;
        public float closeAt = 0.02f;
        public float openAt = 0.035f;

        public bool Tracking { get; private set; }
        public Vector3 Point { get; private set; }
        public bool Pinching { get; private set; }
        public bool Began { get; private set; }
        public bool Ended { get; private set; }

        private XRHandSubsystem _hands;
        private Handedness _owner = Handedness.Invalid;

        private void Update()
        {
            Began = Ended = false;
            if (_hands == null || !_hands.running)
            {
                var list = new List<XRHandSubsystem>();
                SubsystemManager.GetSubsystems(list);
                _hands = list.Find(s => s.running);
                if (_hands == null) { Tracking = false; Release(); return; }
            }

            var leftOk = Read(_hands.leftHand, out var leftPoint, out var leftGap);
            var rightOk = Read(_hands.rightHand, out var rightPoint, out var rightGap);
            Tracking = leftOk || rightOk;

            if (_owner == Handedness.Invalid)
            {
                if (rightOk && rightGap < closeAt) Grab(Handedness.Right, rightPoint);
                else if (leftOk && leftGap < closeAt) Grab(Handedness.Left, leftPoint);
                return;
            }

            var ok = _owner == Handedness.Right ? rightOk : leftOk;
            var gap = _owner == Handedness.Right ? rightGap : leftGap;
            if (!ok || gap > openAt) { Release(); return; }
            Point = _owner == Handedness.Right ? rightPoint : leftPoint;
        }

        private void Grab(Handedness hand, Vector3 point)
        {
            _owner = hand;
            Pinching = true;
            Began = true;
            Point = point;
        }

        private void Release()
        {
            if (!Pinching) return;
            Pinching = false;
            Ended = true;
            _owner = Handedness.Invalid;
        }

        private bool Read(XRHand hand, out Vector3 point, out float gap)
        {
            point = default;
            gap = float.MaxValue;
            if (!hand.isTracked) return false;
            if (!hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index)) return false;
            if (!hand.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb)) return false;
            if (origin != null)
            {
                index = index.GetTransformedBy(origin);
                thumb = thumb.GetTransformedBy(origin);
            }
            point = (index.position + thumb.position) * 0.5f;
            gap = Vector3.Distance(index.position, thumb.position);
            return true;
        }
    }
}
#endif
