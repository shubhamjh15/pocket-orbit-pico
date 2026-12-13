using NUnit.Framework;
using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;

namespace PocketOrbit.Tests
{
    public class OrbitTests
    {
        private const double Mu = Tuning.PlanetMu;

        [Test]
        public void CircularSpeedGivesACircle()
        {
            var r = new Vec3(0.25, 0, 0);
            var v = new Vec3(0, 0, -Orbit.CircularSpeed(0.25, Mu));
            var o = Orbit.From(r, v, Mu, 0.07);
            Assert.That(o.Shape, Is.EqualTo(OrbitShape.Circle));
            Assert.That(o.Eccentricity, Is.LessThan(1e-9));
            Assert.That(o.SemiMajorAxis, Is.EqualTo(0.25).Within(1e-9));
            Assert.That(o.Period, Is.EqualTo(6.0).Within(0.1));
        }

        [Test]
        public void SlowerThanCircularIsAnEllipseWithTheMoonAtItsFarthest()
        {
            var r = new Vec3(0.25, 0, 0);
            var v = new Vec3(0, 0, -0.8 * Orbit.CircularSpeed(0.25, Mu));
            var o = Orbit.From(r, v, Mu, 0.07);
            Assert.That(o.Shape, Is.EqualTo(OrbitShape.Ellipse));
            Assert.That(o.Apoapsis, Is.EqualTo(0.25).Within(1e-9));
            Assert.That(o.Periapsis, Is.LessThan(0.25));
            Assert.That(o.Periapsis, Is.GreaterThan(0.07));
        }

        [Test]
        public void MuchTooSlowDipsIntoThePlanet()
        {
            var o = Orbit.From(new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.05), Mu, 0.07);
            Assert.That(o.Shape, Is.EqualTo(OrbitShape.Impact));
        }

        [Test]
        public void EscapeSpeedOrMoreIsUnbound()
        {
            var r = new Vec3(0.25, 0, 0);
            var o = Orbit.From(r, new Vec3(0, 0, -1.01 * Orbit.EscapeSpeed(0.25, Mu)), Mu, 0.07);
            Assert.That(o.Shape, Is.EqualTo(OrbitShape.Escape));
            Assert.That(o.Bound, Is.False);
            Assert.That(double.IsPositiveInfinity(o.Period));
        }

        [Test]
        public void FastButAimedAtThePlanetIsStillAnImpact()
        {
            var o = Orbit.From(new Vec3(0.25, 0, 0), new Vec3(-1, 0, 0), Mu, 0.07);
            Assert.That(o.Shape, Is.EqualTo(OrbitShape.Impact));
        }

        [Test]
        public void NormalFollowsTheDirectionOfTravel()
        {
            var ccw = Orbit.From(new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.26), Mu, 0.07);
            var cw = Orbit.From(new Vec3(0.25, 0, 0), new Vec3(0, 0, 0.26), Mu, 0.07);
            Assert.That(ccw.Normal.Y, Is.EqualTo(1).Within(1e-9));
            Assert.That(cw.Normal.Y, Is.EqualTo(-1).Within(1e-9));
        }

        [Test]
        public void ElementsMatchWhatTheSimulationFlies()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.22));
            var o = Orbit.Of(moon, w.Planet);
            double min = double.MaxValue;
            TestWorlds.Run(w, 0);
            var steps = (int)(o.Period / OrbitWorld.Substep);
            for (var i = 0; i < steps; i++)
            {
                w.StepOnce(OrbitWorld.Substep);
                min = System.Math.Min(min, Vec3.Distance(moon.Position, w.Planet.Position));
            }
            Assert.That(min, Is.EqualTo(o.Periapsis).Within(0.002));
            Assert.That(Vec3.Distance(moon.Position, TestWorlds.Centre + new Vec3(0.25, 0, 0)), Is.LessThan(0.01), "back where it started after one period");
        }
    }
}
