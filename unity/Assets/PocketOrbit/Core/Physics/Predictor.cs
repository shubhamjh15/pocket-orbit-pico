using System.Collections.Generic;

namespace PocketOrbit.Core.Physics
{
    public enum PredictedFate { StillFlying, Impact, Merge, Escape }

    /// <summary>The dotted path the app draws ahead of a moon, and how that path ends.</summary>
    public sealed class Prediction
    {
        public readonly List<Vec3> Points = new List<Vec3>();
        public PredictedFate Fate = PredictedFate.StillFlying;
        public double FateTime = -1;
    }

    /// <summary>
    /// Runs a copy of the world forward to see where a moon will go, including the pull of every
    /// other moon. Because it is the same integrator as the live sim, the path the user sees while
    /// aiming is the path the moon then flies.
    /// </summary>
    public static class Predictor
    {
        public static Prediction Predict(OrbitWorld world, int bodyId, double seconds, int maxPoints)
        {
            var copy = world.Clone();
            copy.Events.Clear();
            var result = new Prediction();
            var steps = (int)(seconds / OrbitWorld.Substep);
            var every = maxPoints > 1 ? System.Math.Max(1, steps / (maxPoints - 1)) : steps;

            var start = copy.Find(bodyId);
            if (start == null) return result;
            result.Points.Add(start.Position);

            for (var i = 1; i <= steps; i++)
            {
                copy.StepOnce(OrbitWorld.Substep);
                foreach (var ev in copy.Events)
                {
                    // Only the end of this moon counts; if it absorbs a smaller moon it keeps flying.
                    if (ev.BodyId != bodyId) continue;
                    result.Points.Add(ev.Where);
                    result.Fate = ev.Kind == WorldEventKind.Impact ? PredictedFate.Impact
                        : ev.Kind == WorldEventKind.Merge ? PredictedFate.Merge : PredictedFate.Escape;
                    result.FateTime = ev.Time - world.Time;
                    return result;
                }
                copy.Events.Clear();
                if (i % every == 0)
                {
                    var b = copy.Find(bodyId);
                    if (b != null) result.Points.Add(b.Position);
                }
            }
            return result;
        }

        /// <summary>Path for a moon that is still in the user's hand: as if released right now.</summary>
        public static Prediction PredictThrow(OrbitWorld world, double mu, double radius, Vec3 position, Vec3 velocity, double seconds, int maxPoints)
        {
            var copy = world.Clone();
            var ghost = copy.AddMoon(mu, radius, position, velocity);
            return Predict(copy, ghost.Id, seconds, maxPoints);
        }
    }
}
