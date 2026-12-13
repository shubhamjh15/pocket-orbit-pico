using System;

namespace PocketOrbit.Core.Physics
{
    public enum OrbitShape { Impact, Circle, Ellipse, Escape }

    /// <summary>
    /// Two-body orbital elements of a moon around the planet, worked out from its position and
    /// velocity relative to the planet. This is what the app shows on the card next to a moon
    /// ("ellipse, 14 s per lap, closest 6 cm") and what most missions check.
    /// </summary>
    public readonly struct Orbit
    {
        /// <summary>Specific orbital energy, m^2/s^2. Negative means bound.</summary>
        public readonly double SpecificEnergy;
        public readonly double Eccentricity;
        /// <summary>Semi-major axis in metres; infinite for an escape.</summary>
        public readonly double SemiMajorAxis;
        /// <summary>Closest distance to the planet's centre.</summary>
        public readonly double Periapsis;
        /// <summary>Farthest distance; infinite for an escape.</summary>
        public readonly double Apoapsis;
        /// <summary>Seconds per lap; infinite for an escape.</summary>
        public readonly double Period;
        public readonly OrbitShape Shape;
        /// <summary>Unit normal of the orbital plane (direction of angular momentum).</summary>
        public readonly Vec3 Normal;

        /// <summary>Below this eccentricity an orbit reads as a circle on the table.</summary>
        public const double CircleEccentricity = 0.1;

        private Orbit(double energy, double e, double a, double peri, double apo, double period, OrbitShape shape, Vec3 normal)
        {
            SpecificEnergy = energy; Eccentricity = e; SemiMajorAxis = a; Periapsis = peri; Apoapsis = apo;
            Period = period; Shape = shape; Normal = normal;
        }

        public bool Bound => SpecificEnergy < 0;

        public static double Energy(Vec3 r, Vec3 v, double mu) => 0.5 * v.SqrLength - mu / r.Length;

        public static double CircularSpeed(double radius, double mu) => Math.Sqrt(mu / radius);

        public static double EscapeSpeed(double radius, double mu) => Math.Sqrt(2 * mu / radius);

        /// <summary>Elements from relative position r and velocity v. planetRadius decides Impact.</summary>
        public static Orbit From(Vec3 r, Vec3 v, double mu, double planetRadius)
        {
            var rLen = r.Length;
            var energy = Energy(r, v, mu);
            var h = Vec3.Cross(r, v);
            var eVec = Vec3.Cross(v, h) / mu - r / rLen;
            var e = eVec.Length;
            var hLen = h.Length;
            var p = hLen * hLen / mu; // semi-latus rectum
            var peri = p / (1 + e);
            var normal = hLen > 1e-12 ? h / hLen : Vec3.Up;

            double a, apo, period;
            if (energy < 0)
            {
                a = -mu / (2 * energy);
                apo = e < 1 ? p / (1 - e) : double.PositiveInfinity;
                period = 2 * Math.PI * Math.Sqrt(a * a * a / mu);
            }
            else
            {
                a = double.PositiveInfinity;
                apo = double.PositiveInfinity;
                period = double.PositiveInfinity;
            }

            OrbitShape shape;
            if (energy >= 0) shape = OrbitShape.Escape;
            else if (peri <= planetRadius) shape = OrbitShape.Impact;
            else if (e < CircleEccentricity) shape = OrbitShape.Circle;
            else shape = OrbitShape.Ellipse;

            // A moon falling straight in (no angular momentum) has peri 0 even if it is unbound.
            if (energy >= 0 && peri <= planetRadius && Vec3.Dot(r, v) < 0) shape = OrbitShape.Impact;

            return new Orbit(energy, e, a, peri, apo, period, shape, normal);
        }

        public static Orbit Of(Body moon, Body planet) =>
            From(moon.Position - planet.Position, moon.Velocity - planet.Velocity, planet.Mu, planet.Radius + moon.Radius);
    }
}
