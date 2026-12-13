namespace PocketOrbit.Core.Physics
{
    public enum BodyKind { Planet, Moon }

    /// <summary>
    /// One body in the toy system. Mass is stored as its gravitational parameter Mu (G times mass,
    /// in m^3/s^2) so the sim never needs a value for G.
    /// </summary>
    public sealed class Body
    {
        public readonly int Id;
        public readonly BodyKind Kind;
        public double Mu;
        public double Radius;
        public Vec3 Position;
        public Vec3 Velocity;
        /// <summary>A pinned body feels no pull. The planet is pinned so the table stays tidy.</summary>
        public bool Pinned;
        public bool Alive = true;
        /// <summary>Seconds since this body was released into the sim.</summary>
        public double Age;

        public Body(int id, BodyKind kind, double mu, double radius, Vec3 position, Vec3 velocity, bool pinned = false)
        {
            Id = id;
            Kind = kind;
            Mu = mu;
            Radius = radius;
            Position = position;
            Velocity = velocity;
            Pinned = pinned;
        }

        public Body Clone() =>
            new Body(Id, Kind, Mu, Radius, Position, Velocity, Pinned) { Alive = Alive, Age = Age };
    }
}
