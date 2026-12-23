using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>
    /// Every sound in Pocket Orbit is synthesised here at start-up, so there are no audio files.
    /// A soft rising pluck when a moon is released (its pitch follows the throw speed), a low
    /// muffled thump for an impact, a glassy two-note chime when moons merge or a mission is done,
    /// and a falling whistle when a moon leaves for good.
    /// </summary>
    public sealed class Tones : MonoBehaviour
    {
        private const int Rate = 44100;
        private AudioSource _source;
        private AudioClip _pluck, _thump, _chime, _whistle;

        public static Tones Make(Transform parent)
        {
            var go = new GameObject("Tones");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Tones>();
            t._source = go.AddComponent<AudioSource>();
            t._source.spatialBlend = 1f;
            t._source.minDistance = 0.3f;
            t._pluck = Make("pluck", 0.35f, (time, k) => Mathf.Sin(2 * Mathf.PI * (440f + 220f * k) * time) * Mathf.Exp(-9f * time));
            t._thump = Make("thump", 0.45f, (time, k) =>
                (Mathf.Sin(2 * Mathf.PI * (70f - 30f * k) * time) + 0.25f * (Random.value * 2f - 1f) * Mathf.Exp(-30f * time)) * Mathf.Exp(-7f * time));
            t._chime = Make("chime", 0.9f, (time, k) =>
            {
                var first = Mathf.Sin(2 * Mathf.PI * 784f * time) * Mathf.Exp(-5f * time);
                var second = time > 0.12f ? Mathf.Sin(2 * Mathf.PI * 1175f * (time - 0.12f)) * Mathf.Exp(-4f * (time - 0.12f)) : 0f;
                return 0.6f * (first + second);
            });
            t._whistle = Make("whistle", 0.8f, (time, k) =>
                Mathf.Sin(2 * Mathf.PI * (1200f - 700f * k) * time) * Mathf.Sin(Mathf.PI * k) * 0.5f);
            return t;
        }

        /// <summary>k runs 0..1 over the clip, for sweeps and envelopes.</summary>
        private static AudioClip Make(string name, float seconds, System.Func<float, float, float> wave)
        {
            var n = (int)(seconds * Rate);
            var data = new float[n];
            for (var i = 0; i < n; i++)
            {
                var time = (float)i / Rate;
                data[i] = Mathf.Clamp(wave(time, (float)i / n), -1f, 1f) * 0.5f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Release(Vector3 at, float speed) => Play(_pluck, at, 0.7f, Mathf.Lerp(0.85f, 1.4f, speed / 0.6f));
        public void Impact(Vector3 at) => Play(_thump, at, 1f, 1f);
        public void Merge(Vector3 at) => Play(_chime, at, 0.6f, 1.2f);
        public void Escape(Vector3 at) => Play(_whistle, at, 0.6f, 1f);
        public void MissionDone(Vector3 at) => Play(_chime, at, 1f, 1f);
        /// <summary>A small, high, quiet version of the chime each time a moon closes a lap.</summary>
        public void Lap(Vector3 at) => Play(_chime, at, 0.25f, 1.5f);

        private void Play(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            transform.position = at;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }
    }
}
