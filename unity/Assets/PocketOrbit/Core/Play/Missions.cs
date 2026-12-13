using System;
using System.Collections.Generic;
using PocketOrbit.Core.Physics;

namespace PocketOrbit.Core.Play
{
    /// <summary>What a mission can look at each frame.</summary>
    public sealed class MissionContext
    {
        public OrbitWorld World;
        public LapCounter Laps;
        /// <summary>Events since the last update (impacts, merges, escapes).</summary>
        public IReadOnlyList<WorldEvent> NewEvents;
        public double DeltaTime;
    }

    /// <summary>
    /// A small goal shown on the card above the planet. Missions only read the simulation; they
    /// never nudge it, so finishing one always means the physics really did it.
    /// </summary>
    public abstract class Mission
    {
        public abstract string Title { get; }
        /// <summary>One line telling the user what to try with their hands.</summary>
        public abstract string Hint { get; }
        /// <summary>0..1, shown as the ring filling around the card.</summary>
        public double Progress { get; protected set; }
        public bool Done => Progress >= 1;

        public void Update(MissionContext ctx)
        {
            if (Done) return;
            var now = Evaluate(ctx); // may reset Progress itself, so read it after
            Progress = Math.Min(1, Math.Max(Progress, now));
        }

        /// <summary>Progress right now; the card never moves backwards except where a mission resets on purpose.</summary>
        protected abstract double Evaluate(MissionContext ctx);

        public virtual void Reset() => Progress = 0;

        protected static IEnumerable<(Body moon, Orbit orbit)> Moons(OrbitWorld world)
        {
            var planet = world.Planet;
            if (planet == null) yield break;
            foreach (var b in world.Bodies)
                if (b.Kind == BodyKind.Moon) yield return (b, Orbit.Of(b, planet));
        }
    }

    /// <summary>Get any moon all the way around once.</summary>
    public sealed class FirstLap : Mission
    {
        public override string Title => "First lap";
        public override string Hint => "Pinch a moon from the dock and flick it sideways past the planet.";

        protected override double Evaluate(MissionContext ctx)
        {
            double best = 0;
            foreach (var (moon, _) in Moons(ctx.World)) best = Math.Max(best, ctx.Laps.Laps(moon.Id));
            return best;
        }
    }

    /// <summary>A near-circular orbit that holds for two laps.</summary>
    public sealed class PerfectCircle : Mission
    {
        public const double LapsNeeded = 2;
        public override string Title => "Perfect circle";
        public override string Hint => "Release level and square to the planet, at a gentle speed. Watch the path close into a ring.";

        protected override double Evaluate(MissionContext ctx)
        {
            double best = 0;
            foreach (var (moon, orbit) in Moons(ctx.World))
                if (orbit.Shape == OrbitShape.Circle) best = Math.Max(best, ctx.Laps.Laps(moon.Id) / LapsNeeded);
            return best;
        }
    }

    /// <summary>Skim the surface: periapsis close to the planet without hitting it, for a full lap.</summary>
    public sealed class CloseShave : Mission
    {
        public const double SkimFactor = 1.6;
        public override string Title => "Close shave";
        public override string Hint => "Throw slower, so the path dips close to the surface without touching it.";

        protected override double Evaluate(MissionContext ctx)
        {
            var planet = ctx.World.Planet;
            double best = 0;
            foreach (var (moon, orbit) in Moons(ctx.World))
            {
                if (orbit.Shape == OrbitShape.Impact || orbit.Shape == OrbitShape.Escape) continue;
                if (orbit.Periapsis - moon.Radius > planet.Radius * SkimFactor) continue;
                best = Math.Max(best, ctx.Laps.Laps(moon.Id));
            }
            return best;
        }
    }

    /// <summary>Keep three moons going at once for twenty seconds. Losing one starts the clock again.</summary>
    public sealed class CrowdedSky : Mission
    {
        public const int MoonsNeeded = 3;
        public const double SecondsNeeded = 20;
        private double _held;

        public override string Title => "Crowded sky";
        public override string Hint => "Three moons, twenty seconds, no crashes. Spread them out so they don't tug each other into trouble.";

        protected override double Evaluate(MissionContext ctx)
        {
            var bound = 0;
            foreach (var (_, orbit) in Moons(ctx.World))
                if (orbit.Shape == OrbitShape.Circle || orbit.Shape == OrbitShape.Ellipse) bound++;
            // Any moon lost to a crash, a merge or an escape breaks the streak.
            var lost = ctx.NewEvents != null && ctx.NewEvents.Count > 0;

            if (bound >= MoonsNeeded && !lost) _held += ctx.DeltaTime;
            else
            {
                _held = 0;
                Progress = 0; // starting over is the point of this one
            }
            return _held / SecondsNeeded;
        }

        public override void Reset() { base.Reset(); _held = 0; }
    }

    /// <summary>Thread a moon through a glowing ring hanging beside the planet.</summary>
    public sealed class Beacon : Mission
    {
        public readonly Vec3 Position;
        public readonly double Radius;
        private double _startGap = -1;

        public Beacon(Vec3 position, double radius = 0.035)
        {
            Position = position;
            Radius = radius;
        }

        public override string Title => "Thread the ring";
        public override string Hint => "Aim for the ring, and let the planet bend the path for you.";

        protected override double Evaluate(MissionContext ctx)
        {
            var planet = ctx.World.Planet;
            if (_startGap < 0 && planet != null) _startGap = Vec3.Distance(planet.Position, Position);
            double best = 0;
            foreach (var (moon, _) in Moons(ctx.World))
            {
                var gap = Vec3.Distance(moon.Position, Position) - moon.Radius;
                if (gap <= Radius) return 1;
                if (_startGap > 0) best = Math.Max(best, 0.9 * (1 - Math.Min(1, (gap - Radius) / _startGap)));
            }
            // Partial credit only for moons that are still flying, so the ring shows how close you are.
            return best;
        }

        public override void Reset() { base.Reset(); _startGap = -1; }
    }

    /// <summary>Throw hard enough that a moon leaves the system for good.</summary>
    public sealed class Goodbye : Mission
    {
        public override string Title => "Escape velocity";
        public override string Hint => "Throw fast, straight out. Faster than about 0.37 m/s and the planet can't pull it back.";

        protected override double Evaluate(MissionContext ctx)
        {
            foreach (var ev in ctx.NewEvents) if (ev.Kind == WorldEventKind.Escape) return 1;
            double best = 0;
            foreach (var (_, orbit) in Moons(ctx.World))
                if (orbit.Shape == OrbitShape.Escape) best = Math.Max(best, 0.5);
            return best;
        }
    }

    /// <summary>The missions in order. The card shows one at a time; finishing it brings the next.</summary>
    public sealed class MissionRunner
    {
        public readonly List<Mission> Missions;
        public int Index { get; private set; }
        public Mission Current => Index < Missions.Count ? Missions[Index] : null;
        public bool AllDone => Index >= Missions.Count;

        public MissionRunner(IEnumerable<Mission> missions) => Missions = new List<Mission>(missions);

        /// <summary>Where the beacon ring hangs relative to the planet unless the app says otherwise.</summary>
        public static readonly Vec3 DefaultBeaconOffset = new Vec3(-0.32, 0.05, 0.0);

        /// <summary>The six missions in teaching order. beaconOffset lets the app hang the ring to the user's left.</summary>
        public static MissionRunner Default(Vec3 planetPosition, Vec3? beaconOffset = null) => new MissionRunner(new Mission[]
        {
            new FirstLap(),
            new PerfectCircle(),
            new CloseShave(),
            new Beacon(planetPosition + (beaconOffset ?? DefaultBeaconOffset)),
            new CrowdedSky(),
            new Goodbye(),
        });

        /// <summary>Updates the current mission and returns it if it was finished by this update.</summary>
        public Mission Update(MissionContext ctx)
        {
            var m = Current;
            if (m == null) return null;
            m.Update(ctx);
            if (!m.Done) return null;
            Index++;
            return m;
        }

        public void Restart()
        {
            foreach (var m in Missions) m.Reset();
            Index = 0;
        }
    }
}
