using PocketOrbit.Core.Physics;
using UnityEngine;

namespace PocketOrbit
{
    /// <summary>The one place doubles meet floats. The sim works in world metres, so this is a plain copy.</summary>
    public static class Conv
    {
        public static Vector3 ToUnity(this Vec3 v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
        public static Vec3 ToSim(this Vector3 v) => new Vec3(v.x, v.y, v.z);
    }
}
