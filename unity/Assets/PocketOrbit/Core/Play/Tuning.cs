namespace PocketOrbit.Core.Play
{
    /// <summary>
    /// The numbers that make the toy feel right on a real table, in real metres and seconds.
    /// The planet's pull is chosen so that a moon 25 cm out goes round in about six seconds, which
    /// puts circular-orbit speed at about 0.26 m/s and escape speed at about 0.37 m/s: the speeds of
    /// a gentle flick of the wrist. That means a throw needs no hidden multiplier; what you do with
    /// your hand is what the moon does.
    /// </summary>
    public static class Tuning
    {
        public const double PlanetMu = 0.0171;
        public const double PlanetRadius = 0.06;
        /// <summary>A moon has 1/400 of the planet's pull: close passes bend each other's paths, but a sensible spread of orbits stays stable.</summary>
        public const double MoonMu = PlanetMu / 400.0;
        public const double MoonRadius = 0.014;
        public const int MaxMoons = 8;
        /// <summary>Fastest believable hand release; anything above is clamped so tracking glitches can't fire a moon across the room.</summary>
        public const double MaxThrowSpeed = 1.5;
        public const double PredictSeconds = 8.0;
        public const int PredictPoints = 120;
    }
}
