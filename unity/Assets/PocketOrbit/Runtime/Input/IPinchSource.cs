using UnityEngine;

namespace PocketOrbit.Input
{
    /// <summary>
    /// One pinching hand, read once per frame. Pocket Orbit only needs this: where the pinch is,
    /// and when it starts and ends. PICO hand tracking (through XR Hands) and the mouse fallback
    /// both provide it.
    /// </summary>
    public interface IPinchSource
    {
        bool Tracking { get; }
        /// <summary>World position between thumb tip and index tip (or the mouse on the table plane).</summary>
        Vector3 Point { get; }
        bool Pinching { get; }
        bool Began { get; }
        bool Ended { get; }
    }
}
