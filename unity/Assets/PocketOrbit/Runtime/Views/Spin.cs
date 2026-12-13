using UnityEngine;

namespace PocketOrbit.Views
{
    /// <summary>Turns the planet slowly so it reads as a world, not a ball.</summary>
    public sealed class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 12f;
        private void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
