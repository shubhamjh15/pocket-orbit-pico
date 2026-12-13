using System;
using System.Collections.Generic;

namespace PocketOrbit.Core.Physics
{
    public enum WorldEventKind { Impact, Merge, Escape }

    public readonly struct WorldEvent
    {
        public readonly WorldEventKind Kind;
        /// <summary>The body that was lost (or absorbed in a merge).</summary>
        public readonly int BodyId;
        /// <summary>The body it hit or merged into; -1 for an escape.</summary>
        public readonly int OtherId;
        public readonly Vec3 Where;
        public readonly double Speed;
        public readonly double Time;

        public WorldEvent(WorldEventKind kind, int bodyId, int otherId, Vec3 where, double speed, double time)
        {
            Kind = kind; BodyId = bodyId; OtherId = otherId; Where = where; Speed = speed; Time = time;
        }
    }

    /// <summary>
    /// A tiny N-body system that fits on a table. Every body pulls every other body; the planet is
    /// pinned. Integration is kick-drift-kick leapfrog on a fixed substep, which is symplectic, so a
    /// circular orbit stays circular for as long as the user watches instead of spiralling out.
    /// Moons that hit the planet are lost, moons that hit each other merge (momentum conserved),
    /// and moons that leave the escape sphere with positive energy are gone for good.
    /// </summary>
    public sealed class OrbitWorld
    {
        /// <summary>Fixed substep in seconds. 1/240 keeps a 0.25 m orbit accurate to well under a millimetre.</summary>
        public const double Substep = 1.0 / 240.0;
        /// <summary>Softening length so two moons passing very close never produce a huge kick.</summary>
        public const double Softening = 0.004;

        public readonly List<Body> Bodies = new List<Body>();
        public readonly List<WorldEvent> Events = new List<WorldEvent>();
        public double Time { get; private set; }
        /// <summary>Distance from the planet beyond which an unbound moon counts as escaped.</summary>
        public double EscapeRadius = 1.2;

        private int _nextId;
        private double _carry;
        private Vec3[] _acc = new Vec3[0];

        public Body Planet => Bodies.Count > 0 && Bodies[0].Kind == BodyKind.Planet ? Bodies[0] : null;

        public Body AddPlanet(double mu, double radius, Vec3 position)
        {
            if (Planet != null) throw new InvalidOperationException("The world already has a planet.");
            var b = new Body(_nextId++, BodyKind.Planet, mu, radius, position, Vec3.Zero, pinned: true);
            Bodies.Insert(0, b);
            return b;
        }

        public Body AddMoon(double mu, double radius, Vec3 position, Vec3 velocity)
        {
            var b = new Body(_nextId++, BodyKind.Moon, mu, radius, position, velocity);
            Bodies.Add(b);
            return b;
        }

        public Body Find(int id)
        {
            foreach (var b in Bodies) if (b.Id == id) return b;
            return null;
        }

        public int MoonCount
        {
            get
            {
                var n = 0;
                foreach (var b in Bodies) if (b.Alive && b.Kind == BodyKind.Moon) n++;
                return n;
            }
        }

        public void RemoveMoons()
        {
            Bodies.RemoveAll(b => b.Kind == BodyKind.Moon);
        }

        /// <summary>Advances by real seconds. Leftover time below one substep is carried to the next call.</summary>
        public void Advance(double seconds)
        {
            if (seconds <= 0) return;
            _carry += Math.Min(seconds, 0.25); // never try to catch up more than a quarter second after a hitch
            while (_carry >= Substep)
            {
                StepOnce(Substep);
                _carry -= Substep;
            }
        }

        public void StepOnce(double dt)
        {
            var n = Bodies.Count;
            if (_acc.Length < n) _acc = new Vec3[n];

            Accelerations();
            for (var i = 0; i < n; i++)
            {
                var b = Bodies[i];
                if (b.Pinned) continue;
                b.Velocity += _acc[i] * (dt * 0.5);
                b.Position += b.Velocity * dt;
            }
            Accelerations();
            for (var i = 0; i < n; i++)
            {
                var b = Bodies[i];
                if (b.Pinned) continue;
                b.Velocity += _acc[i] * (dt * 0.5);
                b.Age += dt;
            }
            Time += dt;
            Resolve();
        }

        private void Accelerations()
        {
            var n = Bodies.Count;
            for (var i = 0; i < n; i++) _acc[i] = Vec3.Zero;
            for (var i = 0; i < n; i++)
            {
                var a = Bodies[i];
                for (var j = i + 1; j < n; j++)
                {
                    var b = Bodies[j];
                    var d = b.Position - a.Position;
                    var r2 = d.SqrLength + Softening * Softening;
                    var inv = 1.0 / (r2 * Math.Sqrt(r2));
                    _acc[i] += d * (b.Mu * inv);
                    _acc[j] -= d * (a.Mu * inv);
                }
            }
        }

        private void Resolve()
        {
            var planet = Planet;
            for (var i = 0; i < Bodies.Count; i++)
            {
                var a = Bodies[i];
                if (!a.Alive || a.Kind != BodyKind.Moon) continue;

                if (planet != null && Vec3.Distance(a.Position, planet.Position) <= a.Radius + planet.Radius)
                {
                    a.Alive = false;
                    Events.Add(new WorldEvent(WorldEventKind.Impact, a.Id, planet.Id, a.Position, (a.Velocity - planet.Velocity).Length, Time));
                    continue;
                }

                for (var j = i + 1; j < Bodies.Count; j++)
                {
                    var b = Bodies[j];
                    if (!b.Alive || b.Kind != BodyKind.Moon) continue;
                    if (Vec3.Distance(a.Position, b.Position) > a.Radius + b.Radius) continue;
                    // Merge the smaller into the larger; momentum (mu * v) and volume are conserved.
                    var big = a.Mu >= b.Mu ? a : b;
                    var small = big == a ? b : a;
                    var mu = big.Mu + small.Mu;
                    var speed = (a.Velocity - b.Velocity).Length;
                    big.Velocity = (big.Velocity * big.Mu + small.Velocity * small.Mu) / mu;
                    big.Position = (big.Position * big.Mu + small.Position * small.Mu) / mu;
                    big.Radius = Math.Pow(Math.Pow(big.Radius, 3) + Math.Pow(small.Radius, 3), 1.0 / 3.0);
                    big.Mu = mu;
                    small.Alive = false;
                    Events.Add(new WorldEvent(WorldEventKind.Merge, small.Id, big.Id, big.Position, speed, Time));
                    if (small == a) break;
                }

                if (a.Alive && planet != null && Vec3.Distance(a.Position, planet.Position) > EscapeRadius
                    && Orbit.Energy(a.Position - planet.Position, a.Velocity - planet.Velocity, planet.Mu) > 0)
                {
                    a.Alive = false;
                    Events.Add(new WorldEvent(WorldEventKind.Escape, a.Id, -1, a.Position, (a.Velocity - planet.Velocity).Length, Time));
                }
            }
            Bodies.RemoveAll(b => !b.Alive);
        }

        /// <summary>Total energy of the system (kinetic plus pairwise potential), per unit G.</summary>
        public double TotalEnergy()
        {
            double e = 0;
            for (var i = 0; i < Bodies.Count; i++)
            {
                var a = Bodies[i];
                if (!a.Pinned) e += 0.5 * a.Mu * a.Velocity.SqrLength;
                for (var j = i + 1; j < Bodies.Count; j++)
                {
                    var b = Bodies[j];
                    e -= a.Mu * b.Mu / Math.Sqrt((a.Position - b.Position).SqrLength + Softening * Softening);
                }
            }
            return e;
        }

        public OrbitWorld Clone()
        {
            var w = new OrbitWorld { EscapeRadius = EscapeRadius, Time = Time, _nextId = _nextId };
            foreach (var b in Bodies) w.Bodies.Add(b.Clone());
            return w;
        }
    }
}
