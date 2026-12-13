using PocketOrbit.Core.Physics;
using PocketOrbit.Core.Play;
using TMPro;
using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>
    /// The floating card above the planet: the current mission with a progress bar, and while a
    /// moon is in your hand, a plain-language reading of the throw you're about to make
    /// ("Ellipse, 8.4 s a lap, closest 9 cm").
    /// </summary>
    public sealed class MissionCard : MonoBehaviour
    {
        private TextMeshPro _title;
        private TextMeshPro _body;
        private TextMeshPro _readout;
        private float _flashUntil;
        private string _flash;
        public Transform faceTowards;

        public static MissionCard Make(Transform parent, Vector3 position)
        {
            var go = new GameObject("Mission card");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var c = go.AddComponent<MissionCard>();
            c._title = Text(go.transform, "Title", new Vector3(0, 0.05f, 0), 0.32f, FontStyles.Bold);
            c._body = Text(go.transform, "Body", new Vector3(0, 0.0f, 0), 0.2f, FontStyles.Normal);
            c._readout = Text(go.transform, "Readout", new Vector3(0, -0.06f, 0), 0.22f, FontStyles.Italic);
            return c;
        }

        private static TextMeshPro Text(Transform parent, string name, Vector3 local, float size, FontStyles style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var t = go.AddComponent<TextMeshPro>();
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Look.Ink;
            t.rectTransform.sizeDelta = new Vector2(0.42f, 0.06f);
            return t;
        }

        public void ShowMission(MissionRunner runner)
        {
            if (Time.time < _flashUntil) { _title.text = _flash; return; }
            if (runner.AllDone)
            {
                _title.text = "All six done";
                _body.text = "The sky is yours. Pinch the planet to clear it and play.";
                return;
            }
            var m = runner.Current;
            _title.text = $"{runner.Index + 1}/{runner.Missions.Count}  {m.Title}";
            _body.text = $"{m.Hint}\n<size=80%>{Bar(m.Progress)}</size>";
        }

        public void Flash(string text, float seconds = 1.6f)
        {
            _flash = text;
            _flashUntil = Time.time + seconds;
        }

        public void ShowThrow(Prediction p, Orbit o)
        {
            _readout.text = Describe(p, o);
            _readout.color = p.Fate == PredictedFate.Impact || p.Fate == PredictedFate.Merge ? Look.Danger : Look.Ink;
        }

        public void ClearThrow() => _readout.text = "";

        /// <summary>What the throw will do, in words anyone can read at a glance.</summary>
        public static string Describe(Prediction p, Orbit o)
        {
            if (p.Fate == PredictedFate.Impact) return $"Crashes in {p.FateTime:0.0} s";
            if (p.Fate == PredictedFate.Merge) return $"Hits another moon in {p.FateTime:0.0} s";
            switch (o.Shape)
            {
                case OrbitShape.Escape: return "Escapes. Too fast to keep";
                case OrbitShape.Circle: return $"Circle, {o.Period:0.0} s a lap";
                case OrbitShape.Ellipse:
                    return $"Ellipse, {o.Period:0.0} s a lap, closest {o.Periapsis * 100:0} cm";
                default: return "Falls in";
            }
        }

        /// <summary>A text progress bar that only uses characters every TextMeshPro default font has.</summary>
        private static string Bar(double progress)
        {
            const int cells = 12;
            var filled = (int)System.Math.Round(progress * cells);
            return "<mspace=0.6em>[" + new string('=', filled) + new string('.', cells - filled) + "]</mspace>  " + (int)System.Math.Round(progress * 100) + "%";
        }

        private void LateUpdate()
        {
            if (faceTowards == null) return;
            var away = transform.position - faceTowards.position;
            away.y = 0;
            if (away.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}
