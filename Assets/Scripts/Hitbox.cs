using UnityEngine;

namespace Flickstep
{
    public enum HitKind { Head, Body, Target, Finish }

    /// <summary>How close a landed shot was to the center of what it hit.</summary>
    public enum ShotGrade { Hit, Clean, Perfect }

    /// <summary>Marks a collider that counts as a hit. Anything without one is a miss.</summary>
    public class Hitbox : MonoBehaviour
    {
        public HitKind kind;
        [Tooltip("Empty for the finish target.")]
        public Enemy enemy;
    }
}
