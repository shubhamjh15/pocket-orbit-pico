using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>
    /// Colours and materials, made in code so the app needs no art assets. The palette is chosen to
    /// read against a real room in passthrough: a warm clay planet and moons in soft, distinct
    /// colours, so two moons on crossing paths are never confused.
    /// </summary>
    public static class Look
    {
        public static readonly Color Planet = new Color(0.86f, 0.55f, 0.33f);
        public static readonly Color PlanetBand = new Color(0.98f, 0.86f, 0.68f);
        public static readonly Color Ghost = new Color(1f, 1f, 1f, 0.85f);
        public static readonly Color Danger = new Color(1f, 0.38f, 0.32f, 0.9f);
        public static readonly Color Beacon = new Color(0.55f, 0.95f, 0.85f, 0.9f);
        public static readonly Color Ink = new Color(0.96f, 0.95f, 0.92f);

        private static readonly Color[] MoonColours =
        {
            new Color(0.98f, 0.55f, 0.52f), // coral
            new Color(0.52f, 0.86f, 0.70f), // mint
            new Color(0.50f, 0.72f, 0.98f), // sky
            new Color(0.78f, 0.64f, 0.96f), // lilac
            new Color(0.99f, 0.86f, 0.45f), // butter
            new Color(0.98f, 0.66f, 0.86f), // rose
        };

        public static Color Moon(int id) => MoonColours[Mathf.Abs(id) % MoonColours.Length];

        public static Material Solid(Color c, float smoothness = 0.35f)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        /// <summary>Unlit, vertex-coloured, alpha-blended: for paths, rings and trails.</summary>
        public static Material Line()
        {
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            return new Material(shader);
        }

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
