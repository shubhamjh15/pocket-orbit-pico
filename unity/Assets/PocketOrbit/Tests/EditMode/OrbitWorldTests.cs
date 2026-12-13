using System;
using NUnit.Framework;
using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;

namespace PocketOrbit.Tests
{
    public class OrbitWorldTests
    {
        [Test]
        public void CircularOrbitHoldsItsRadiusForTenLaps()
        {
            var w = TestWorlds.WithPlanet();
            var moon = TestWorlds.CircularMoon(w, 0.25);
            var period = 2 * Math.PI * Math.Sqrt(Math.Pow(0.25, 3) / Tuning.PlanetMu);
            var steps = (int)(10 * period / OrbitWorld.Substep);
            double min = double.MaxValue, max = 0;
            for (var i = 0; i < steps; i++)
            {
                w.StepOnce(OrbitWorld.Substep);
                var r = Vec3.Distance(moon.Position, w.Planet.Position);
                min = Math.Min(min, r);
                max = Math.Max(max, r);
            }
            Assert.That(min, Is.EqualTo(0.25).Within(0.002));
            Assert.That(max, Is.EqualTo(0.25).Within(0.002));
        }

        [Test]
        public void AQuarterMetreOrbitTakesAboutSixSeconds()
        {
            var period = 2 * Math.PI * Math.Sqrt(Math.Pow(0.25, 3) / Tuning.PlanetMu);
            Assert.That(period, Is.EqualTo(6.0).Within(0.1));
            Assert.That(Orbit.CircularSpeed(0.25, Tuning.PlanetMu), Is.InRange(0.2, 0.3));
            Assert.That(Orbit.EscapeSpeed(0.25, Tuning.PlanetMu), Is.InRange(0.33, 0.4));
        }

        [Test]
        public void EnergyIsConservedWithSeveralMoons()
        {
            var w = TestWorlds.WithPlanet();
            var c = TestWorlds.Centre;
            TestWorlds.CircularMoon(w, 0.15, Tuning.MoonMu);
            // Three nested, slightly eccentric orbits going the same way round: they tug each other but never touch.
            w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, c + new Vec3(0, 0, 0.3), new Vec3(0.23, 0, 0));
            w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, c + new Vec3(-0.46, 0.02, 0), new Vec3(0, 0, 0.19));
            var before = w.TotalEnergy();
            TestWorlds.Run(w, 30);
            Assume.That(w.MoonCount, Is.EqualTo(3), "setup should not collide");
            Assert.That(Math.Abs((w.TotalEnergy() - before) / before), Is.LessThan(1e-3));
        }

        [Test]
        public void AMoonDroppedStraightDownHitsThePlanet()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.2, 0, 0), Vec3.Zero);
            TestWorlds.Run(w, 5);
            Assert.That(w.MoonCount, Is.EqualTo(0));
            Assert.That(w.Events, Has.Exactly(1).Matches<WorldEvent>(e => e.Kind == WorldEventKind.Impact && e.BodyId == moon.Id));
        }

        [Test]
        public void AFastThrowEscapesAndIsRemoved()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.2, 0, 0), new Vec3(0.6, 0, 0.1));
            TestWorlds.Run(w, 6);
            Assert.That(w.Find(moon.Id), Is.Null);
            Assert.That(w.Events, Has.Exactly(1).Matches<WorldEvent>(e => e.Kind == WorldEventKind.Escape));
        }

        [Test]
        public void ASlowMoonBeyondTheEscapeSphereIsKeptBecauseItWillFallBack()
        {
            var w = TestWorlds.WithPlanet();
            w.EscapeRadius = 0.3;
            // Bound, but its apoapsis is outside the escape sphere.
            var moon = w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.32));
            TestWorlds.Run(w, 4);
            Assert.That(w.Find(moon.Id), Is.Not.Null);
        }

        [Test]
        public void CollidingMoonsMergeAndKeepTheirMomentum()
        {
            var w = new OrbitWorld(); // no planet: just two moons heading at each other
            var a = w.AddMoon(2e-6, 0.014, new Vec3(-0.1, 0, 0), new Vec3(0.2, 0, 0));
            var b = w.AddMoon(1e-6, 0.014, new Vec3(0.1, 0, 0), new Vec3(-0.2, 0.05, 0));
            var momentum = a.Velocity * a.Mu + b.Velocity * b.Mu;
            TestWorlds.Run(w, 2);
            Assert.That(w.Bodies.Count, Is.EqualTo(1));
            var survivor = w.Bodies[0];
            Assert.That(survivor.Id, Is.EqualTo(a.Id), "the bigger moon absorbs the smaller one");
            Assert.That(survivor.Mu, Is.EqualTo(3e-6).Within(1e-15));
            var after = survivor.Velocity * survivor.Mu;
            Assert.That((after - momentum).Length, Is.LessThan(1e-9));
            Assert.That(survivor.Radius, Is.GreaterThan(0.014));
        }

        [Test]
        public void AdvanceCarriesLeftoverTimeBetweenFrames()
        {
            var w = TestWorlds.WithPlanet();
            for (var i = 0; i < 90; i++) w.Advance(1.0 / 90.0);
            Assert.That(w.Time, Is.EqualTo(1.0).Within(OrbitWorld.Substep));
        }

        [Test]
        public void AdvanceNeverCatchesUpMoreThanAQuarterSecond()
        {
            var w = TestWorlds.WithPlanet();
            w.Advance(3);
            Assert.That(w.Time, Is.LessThanOrEqualTo(0.25 + 1e-9));
        }

        [Test]
        public void ACloneDoesNotShareBodies()
        {
            var w = TestWorlds.WithPlanet();
            var moon = TestWorlds.CircularMoon(w, 0.2);
            var copy = w.Clone();
            TestWorlds.Run(copy, 1);
            Assert.That(moon.Position, Is.EqualTo(TestWorlds.Centre + new Vec3(0.2, 0, 0)));
            Assert.That(copy.Find(moon.Id).Position, Is.Not.EqualTo(moon.Position));
        }

        [Test]
        public void OnlyOnePlanetIsAllowed()
        {
            var w = TestWorlds.WithPlanet();
            Assert.Throws<InvalidOperationException>(() => w.AddPlanet(1, 1, Vec3.Zero));
        }
    }
}
