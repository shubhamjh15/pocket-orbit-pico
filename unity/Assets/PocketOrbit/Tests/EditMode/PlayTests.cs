using System;
using System.Collections.Generic;
using NUnit.Framework;
using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;

namespace PocketOrbit.Tests
{
    public class ThrowTrackerTests
    {
        [Test]
        public void SteadyHandMotionGivesItsVelocity()
        {
            var t = new ThrowTracker();
            var v = new Vec3(0.3, 0.05, -0.1);
            for (var i = 0; i < 20; i++) t.Add(i / 90.0, new Vec3(0, 0.8, 0) + v * (i / 90.0));
            Assert.That((t.ReleaseVelocity() - v).Length, Is.LessThan(1e-9));
        }

        [Test]
        public void OneJitteryFrameBarelyChangesTheThrow()
        {
            var t = new ThrowTracker();
            var v = new Vec3(0.25, 0, 0);
            for (var i = 0; i < 9; i++) t.Add(i / 90.0, v * (i / 90.0));
            t.Add(9 / 90.0, v * (9 / 90.0) + new Vec3(0, 0, 0.01)); // a 1 cm tracking glitch on the last frame
            var naive = (0.01 * 90.0); // what last-two-frames would add sideways: 0.9 m/s
            Assert.That(Math.Abs(t.ReleaseVelocity().Z), Is.LessThan(naive / 3));
        }

        [Test]
        public void OnlyTheLastWindowCounts()
        {
            var t = new ThrowTracker(window: 0.1);
            for (var i = 0; i < 30; i++) t.Add(i / 90.0, new Vec3(-0.5 * (i / 90.0), 0, 0)); // moving left for a third of a second
            var start = 30 / 90.0;
            for (var i = 0; i < 12; i++) t.Add(start + i / 90.0, new Vec3(-0.5 * start + 0.4 * (i / 90.0), 0, 0)); // then right
            Assert.That(t.ReleaseVelocity().X, Is.GreaterThan(0.3));
        }

        [Test]
        public void ReleaseSpeedIsClamped()
        {
            var t = new ThrowTracker();
            for (var i = 0; i < 10; i++) t.Add(i / 90.0, new Vec3(10 * (i / 90.0), 0, 0));
            Assert.That(t.ReleaseVelocity().Length, Is.EqualTo(Tuning.MaxThrowSpeed).Within(1e-9));
        }

        [Test]
        public void TooFewSamplesMeansAGentleDrop()
        {
            var t = new ThrowTracker();
            Assert.That(t.ReleaseVelocity(), Is.EqualTo(Vec3.Zero));
            t.Add(0, Vec3.Zero);
            Assert.That(t.ReleaseVelocity(), Is.EqualTo(Vec3.Zero));
        }
    }

    public class LapCounterTests
    {
        [Test]
        public void CountsLapsOfACircularOrbit()
        {
            var w = TestWorlds.WithPlanet();
            var moon = TestWorlds.CircularMoon(w, 0.25);
            var laps = new LapCounter();
            laps.Update(w);
            TestWorlds.Run(w, 6.0 * 2.5, laps);
            Assert.That(laps.Laps(moon.Id), Is.EqualTo(2.5).Within(0.1));
        }

        [Test]
        public void ClockwiseOrbitsCountToo()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, Orbit.CircularSpeed(0.25, Tuning.PlanetMu)));
            var laps = new LapCounter();
            laps.Update(w);
            TestWorlds.Run(w, 6.2, laps);
            Assert.That(laps.Laps(moon.Id), Is.GreaterThan(1));
        }

        [Test]
        public void ReportsEachFinishedLapOnce()
        {
            var w = TestWorlds.WithPlanet();
            var moon = TestWorlds.CircularMoon(w, 0.25);
            var laps = new LapCounter();
            laps.Update(w);
            var reported = 0;
            for (var i = 0; i < (int)(6.0 * 2.5 / OrbitWorld.Substep); i++)
            {
                w.StepOnce(OrbitWorld.Substep);
                laps.Update(w);
                foreach (var id in laps.Completed) if (id == moon.Id) reported++;
            }
            Assert.That(reported, Is.EqualTo(2));
        }

        [Test]
        public void AMoonThatEscapesNeverCountsALap()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0.2, 0, 0), new Vec3(0.3, 0, -0.35));
            var laps = new LapCounter();
            laps.Update(w);
            double most = 0;
            for (var i = 0; i < 2000; i++)
            {
                w.StepOnce(OrbitWorld.Substep);
                laps.Update(w);
                most = Math.Max(most, laps.Laps(moon.Id));
            }
            Assert.That(most, Is.LessThan(0.5));
        }
    }

    public class PredictorTests
    {
        [Test]
        public void ThePredictedPathIsThePathFlown()
        {
            var w = TestWorlds.WithPlanet();
            var moon = w.AddMoon(Tuning.MoonMu, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.22, 0.03, 0), new Vec3(0.02, 0, -0.24));
            var p = Predictor.Predict(w, moon.Id, 3.0, 31);
            Assert.That(p.Fate, Is.EqualTo(PredictedFate.StillFlying));
            TestWorlds.Run(w, 3.0);
            Assert.That(Vec3.Distance(p.Points[p.Points.Count - 1], moon.Position), Is.LessThan(0.005));
        }

        [Test]
        public void ADropIsPredictedAsAnImpactBeforeItHappens()
        {
            var w = TestWorlds.WithPlanet();
            var p = Predictor.PredictThrow(w, Tuning.MoonMu, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.2, 0, 0), Vec3.Zero, 5, 50);
            Assert.That(p.Fate, Is.EqualTo(PredictedFate.Impact));
            Assert.That(p.FateTime, Is.GreaterThan(0).And.LessThan(5));
            Assert.That(w.MoonCount, Is.EqualTo(0), "predicting a throw never adds a moon to the real world");
        }

        [Test]
        public void PredictionIncludesThePullOfOtherMoons()
        {
            var w = TestWorlds.WithPlanet();
            var heavy = w.AddMoon(Tuning.PlanetMu / 3, 0.03, TestWorlds.Centre + new Vec3(-0.3, 0, 0), new Vec3(0, 0, 0.2));
            var lonely = TestWorlds.WithPlanet();
            var a = Predictor.PredictThrow(w, 1e-9, 0.01, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.26), 4, 20);
            var b = Predictor.PredictThrow(lonely, 1e-9, 0.01, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.26), 4, 20);
            Assert.That(heavy, Is.Not.Null);
            Assert.That(Vec3.Distance(a.Points[a.Points.Count - 1], b.Points[b.Points.Count - 1]), Is.GreaterThan(0.01));
        }
    }

    public class MissionTests
    {
        private static MissionContext Ctx(OrbitWorld w, LapCounter laps, double dt, List<WorldEvent> events = null) =>
            new MissionContext { World = w, Laps = laps, DeltaTime = dt, NewEvents = events ?? new List<WorldEvent>() };

        /// <summary>Steps the world one frame at a time, the way the app does, feeding the runner.</summary>
        private static void Play(OrbitWorld w, LapCounter laps, Mission m, double seconds)
        {
            const double frame = 1.0 / 72.0;
            for (double t = 0; t < seconds; t += frame)
            {
                var before = w.Events.Count;
                w.Advance(frame);
                laps.Update(w);
                m.Update(Ctx(w, laps, frame, w.Events.GetRange(before, w.Events.Count - before)));
            }
        }

        [Test]
        public void FirstLapFinishesAfterOneOrbit()
        {
            var w = TestWorlds.WithPlanet();
            TestWorlds.CircularMoon(w, 0.25);
            var laps = new LapCounter();
            var m = new FirstLap();
            Play(w, laps, m, 5);
            Assert.That(m.Done, Is.False);
            Assert.That(m.Progress, Is.GreaterThan(0.7));
            Play(w, laps, m, 2);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void PerfectCircleIgnoresEllipses()
        {
            var w = TestWorlds.WithPlanet();
            w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.2));
            var laps = new LapCounter();
            var m = new PerfectCircle();
            Play(w, laps, m, 15);
            Assert.That(m.Progress, Is.EqualTo(0));
        }

        [Test]
        public void PerfectCircleFinishesAfterTwoRoundLaps()
        {
            var w = TestWorlds.WithPlanet();
            TestWorlds.CircularMoon(w, 0.2);
            var laps = new LapCounter();
            var m = new PerfectCircle();
            Play(w, laps, m, 2 * 2 * Math.PI * Math.Sqrt(0.008 / Tuning.PlanetMu) + 0.3);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void CloseShaveNeedsALowPassThatMissesTheSurface()
        {
            var w = TestWorlds.WithPlanet();
            // Apoapsis 0.25 m, periapsis just above the surface.
            w.AddMoon(1e-9, Tuning.MoonRadius, TestWorlds.Centre + new Vec3(0.25, 0, 0), new Vec3(0, 0, -0.186));
            var o = Orbit.Of(w.Bodies[1], w.Planet);
            Assume.That(o.Shape, Is.EqualTo(OrbitShape.Ellipse));
            Assume.That(o.Periapsis - Tuning.MoonRadius, Is.LessThan(Tuning.PlanetRadius * CloseShave.SkimFactor));
            var laps = new LapCounter();
            var m = new CloseShave();
            Play(w, laps, m, o.Period + 0.5);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void CrowdedSkyRestartsWhenAMoonIsLost()
        {
            var w = TestWorlds.WithPlanet();
            TestWorlds.CircularMoon(w, 0.18);
            w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0, 0, 0.26), new Vec3(-Orbit.CircularSpeed(0.26, Tuning.PlanetMu), 0, 0));
            w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(-0.34, 0, 0), new Vec3(0, 0, Orbit.CircularSpeed(0.34, Tuning.PlanetMu)));
            var laps = new LapCounter();
            var m = new CrowdedSky();
            Play(w, laps, m, 10);
            Assert.That(m.Progress, Is.EqualTo(0.5).Within(0.05));

            m.Update(Ctx(w, laps, 0.01, new List<WorldEvent> { new WorldEvent(WorldEventKind.Impact, 99, 0, Vec3.Zero, 0.3, w.Time) }));
            Assert.That(m.Progress, Is.EqualTo(0));

            Play(w, laps, m, 20.2);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void BeaconShowsHowCloseTheBestMoonGot()
        {
            var w = TestWorlds.WithPlanet();
            var target = TestWorlds.Centre + new Vec3(-0.25, 0, 0);
            var m = new Beacon(target);
            var laps = new LapCounter();
            TestWorlds.CircularMoon(w, 0.4); // never comes near a ring at 0.25 m
            Play(w, laps, m, 7);
            Assert.That(m.Progress, Is.GreaterThan(0).And.LessThan(0.9));
            TestWorlds.CircularMoon(w, 0.25); // this one sweeps right through it
            Play(w, laps, m, 4);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void EscapeVelocityFinishesWhenAMoonLeaves()
        {
            var w = TestWorlds.WithPlanet();
            w.AddMoon(1e-9, 0.01, TestWorlds.Centre + new Vec3(0.2, 0, 0), new Vec3(0.7, 0, 0));
            var laps = new LapCounter();
            var m = new Goodbye();
            Play(w, laps, m, 0.2);
            Assert.That(m.Progress, Is.EqualTo(0.5));
            Play(w, laps, m, 5);
            Assert.That(m.Done, Is.True);
        }

        [Test]
        public void TheRunnerHandsOverToTheNextMission()
        {
            var w = TestWorlds.WithPlanet();
            TestWorlds.CircularMoon(w, 0.2);
            var laps = new LapCounter();
            var runner = MissionRunner.Default(TestWorlds.Centre);
            Assert.That(runner.Current, Is.TypeOf<FirstLap>());
            Mission finished = null;
            const double frame = 1.0 / 72.0;
            for (double t = 0; t < 6 && finished == null; t += frame)
            {
                w.Advance(frame);
                laps.Update(w);
                finished = runner.Update(Ctx(w, laps, frame));
            }
            Assert.That(finished, Is.TypeOf<FirstLap>());
            Assert.That(runner.Current, Is.TypeOf<PerfectCircle>());
            runner.Restart();
            Assert.That(runner.Index, Is.EqualTo(0));
            Assert.That(runner.Missions[0].Progress, Is.EqualTo(0));
        }
    }
}
