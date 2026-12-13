using System;

namespace PocketOrbit.Core.Physics
{
    /// <summary>
    /// Double-precision vector for the simulation. Unity's Vector3 is single precision, which drifts
    /// visibly over hundreds of orbits; the sim stays in doubles and the runtime converts at the edge.
    /// Units are real metres and seconds on the user's table.
    /// </summary>
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        public readonly double X, Y, Z;

        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public double SqrLength => X * X + Y * Y + Z * Z;
        public double Length => Math.Sqrt(SqrLength);

        public Vec3 Normalized
        {
            get
            {
                var l = Length;
                return l > 1e-12 ? this / l : Zero;
            }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.X, -a.Y, -a.Z);
        public static Vec3 operator *(Vec3 a, double s) => new Vec3(a.X * s, a.Y * s, a.Z * s);
        public static Vec3 operator *(double s, Vec3 a) => a * s;
        public static Vec3 operator /(Vec3 a, double s) => new Vec3(a.X / s, a.Y / s, a.Z / s);

        public static double Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3 Cross(Vec3 a, Vec3 b) =>
            new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        public static double Distance(Vec3 a, Vec3 b) => (a - b).Length;

        /// <summary>Unsigned angle in radians between two directions.</summary>
        public static double Angle(Vec3 a, Vec3 b)
        {
            var d = a.Length * b.Length;
            if (d < 1e-18) return 0;
            var c = Dot(a, b) / d;
            return Math.Acos(c < -1 ? -1 : c > 1 ? 1 : c);
        }

        public bool Equals(Vec3 o) => X == o.X && Y == o.Y && Z == o.Z;
        public override bool Equals(object obj) => obj is Vec3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }
}
