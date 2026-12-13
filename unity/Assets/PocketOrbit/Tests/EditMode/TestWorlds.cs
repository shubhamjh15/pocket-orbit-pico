using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;

namespace PocketOrbit.Tests
{
    internal static class TestWorlds
    {
        public static readonly Vec3 Centre = new Vec3(0, 0.8, 0);

        public static OrbitWorld WithPlanet()
        {
            var w = new OrbitWorld();
            w.AddPlanet(Tuning.PlanetMu, Tuning.PlanetRadius, Centre);
            return w;
        }

        /// <summary>A moon at radius r on a circular orbit in the table plane (counter-clockwise seen from above).</summary>
        public static Body CircularMoon(OrbitWorld w, double r, double mu = 1e-9)
        {
            var v = Orbit.CircularSpeed(r, Tuning.PlanetMu);
            return w.AddMoon(mu, Tuning.MoonRadius, Centre + new Vec3(r, 0, 0), new Vec3(0, 0, -v));
        }

        public static double Run(OrbitWorld w, double seconds, LapCounter laps = null)
        {
            var steps = (int)(seconds / OrbitWorld.Substep);
            for (var i = 0; i < steps; i++)
            {
                w.StepOnce(OrbitWorld.Substep);
                laps?.Update(w);
            }
            return steps * OrbitWorld.Substep;
        }
    }
}
