using System;
using System.Collections.Generic;
using PocketOrbit.Core.Physics;

namespace PocketOrbit.Core.Play
{
    /// <summary>
    /// Counts how far each moon has travelled around the planet, in laps. It adds up the angle
    /// swept between frames, signed by the moon's own direction of travel, so a moon that swings
    /// out and comes back doesn't count as a lap and a figure-eight around two moons doesn't either.
    /// </summary>
    public sealed class LapCounter
    {
        private sealed class Track
        {
            public Vec3 LastR;
            public Vec3 Normal;
            public double Swept;
            public int Whole;   // whole laps already reported in Completed
        }

        /// <summary>
        /// The moons that finished a whole lap in the last Update, one entry per lap (in their own
        /// direction of travel, so swinging back over old ground never counts twice).
        /// </summary>
        public readonly List<int> Completed = new List<int>();

        private readonly Dictionary<int, Track> _tracks = new Dictionary<int, Track>();

        public void Update(OrbitWorld world)
        {
            Completed.Clear();
            var planet = world.Planet;
            if (planet == null) return;
            var seen = new HashSet<int>();
            foreach (var b in world.Bodies)
            {
                if (b.Kind != BodyKind.Moon) continue;
                seen.Add(b.Id);
                var r = b.Position - planet.Position;
                if (!_tracks.TryGetValue(b.Id, out var t))
                {
                    var h = Vec3.Cross(r, b.Velocity - planet.Velocity);
                    _tracks[b.Id] = new Track { LastR = r, Normal = h.Length > 1e-12 ? h.Normalized : Vec3.Up };
                    continue;
                }
                var angle = Vec3.Angle(t.LastR, r);
                var sign = Math.Sign(Vec3.Dot(Vec3.Cross(t.LastR, r), t.Normal));
                t.Swept += angle * (sign == 0 ? 1 : sign);
                t.LastR = r;
                var whole = (int)Math.Floor(Math.Max(0, t.Swept) / (2 * Math.PI));
                for (; t.Whole < whole; t.Whole++) Completed.Add(b.Id);
            }
            var gone = new List<int>();
            foreach (var id in _tracks.Keys) if (!seen.Contains(id)) gone.Add(id);
            foreach (var id in gone) _tracks.Remove(id);
        }

        /// <summary>Completed laps in the moon's own direction (0 if unknown).</summary>
        public double Laps(int bodyId) =>
            _tracks.TryGetValue(bodyId, out var t) ? Math.Max(0, t.Swept) / (2 * Math.PI) : 0;

        public void Clear() => _tracks.Clear();
    }
}
