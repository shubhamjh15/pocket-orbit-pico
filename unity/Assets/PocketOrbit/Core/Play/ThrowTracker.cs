using System;
using PocketOrbit.Core.Physics;

namespace PocketOrbit.Core.Play
{
    /// <summary>
    /// Turns the last few frames of a pinched hand into a release velocity. Hand tracking is noisy
    /// frame to frame, so instead of the last two samples it fits a straight line (least squares)
    /// through every sample in a short window and uses its slope. The result is a throw that goes
    /// where the hand was going, not where the last jittery frame pointed.
    /// </summary>
    public sealed class ThrowTracker
    {
        public const double DefaultWindow = 0.1;

        private readonly double[] _t;
        private readonly Vec3[] _p;
        private int _count;
        private int _head;
        private readonly double _window;

        public ThrowTracker(int capacity = 32, double window = DefaultWindow)
        {
            if (capacity < 2) throw new ArgumentOutOfRangeException(nameof(capacity));
            _t = new double[capacity];
            _p = new Vec3[capacity];
            _window = window;
        }

        public int Count => _count;

        public void Clear() { _count = 0; _head = 0; }

        public void Add(double time, Vec3 position)
        {
            _t[_head] = time;
            _p[_head] = position;
            _head = (_head + 1) % _t.Length;
            if (_count < _t.Length) _count++;
        }

        public Vec3 Latest => _count == 0 ? Vec3.Zero : _p[(_head - 1 + _t.Length) % _t.Length];

        /// <summary>Velocity over the last window of samples, clamped to maxSpeed.</summary>
        public Vec3 ReleaseVelocity(double maxSpeed = Tuning.MaxThrowSpeed)
        {
            if (_count < 2) return Vec3.Zero;
            var last = (_head - 1 + _t.Length) % _t.Length;
            var tEnd = _t[last];

            // Mean of the samples inside the window.
            int n = 0;
            double tMean = 0;
            var pMean = Vec3.Zero;
            for (var k = 0; k < _count; k++)
            {
                var i = (last - k + _t.Length) % _t.Length;
                if (tEnd - _t[i] > _window && n >= 2) break;
                tMean += _t[i];
                pMean += _p[i];
                n++;
            }
            if (n < 2) return Vec3.Zero;
            tMean /= n;
            pMean /= n;

            double denom = 0;
            var num = Vec3.Zero;
            for (var k = 0; k < n; k++)
            {
                var i = (last - k + _t.Length) % _t.Length;
                var dt = _t[i] - tMean;
                denom += dt * dt;
                num += (_p[i] - pMean) * dt;
            }
            if (denom < 1e-12) return Vec3.Zero;
            var v = num / denom;
            var speed = v.Length;
            return speed > maxSpeed ? v * (maxSpeed / speed) : v;
        }
    }
}
