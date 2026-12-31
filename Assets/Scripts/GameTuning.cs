using UnityEngine;

namespace Flickstep
{
    /// <summary>Every number worth playtesting. Can be edited while the game is running.</summary>
    [CreateAssetMenu(menuName = "Flickstep/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        [Header("Core loop (seconds)")]
        [Tooltip("Zip time for a shot in the bullseye.")]
        [Min(0.01f)] public float zipTime = 0.12f;
        [Tooltip("Zip time for a shot on the very edge of the target.")]
        [Min(0.01f)] public float slowZipTime = 0.45f;
        [Min(0.1f)] public float targetLifetime = 1.5f;
        [Min(0f)] public float enemyRespawnDelay = 1f;
        [Min(0f)] public float missDelay = 0.3f;

        [Header("Enemies")]
        [Min(1)] public int bodyShotsToDrop = 2;
        [Tooltip("Enemies further away than this stay hidden, so nobody can snipe past whole sections.")]
        [Min(50f)] public float enemyRange = 75f;

        [Header("Target")]
        [Tooltip("Beyond this distance, targets grow so they stay readable and still need a flick.")]
        [Min(1f)] public float targetGrowDistance = 14f;
        [Min(1f)] public float targetMaxScale = 2f;
        [Min(0.01f)] public float targetPopTime = 0.08f;

        [Header("Shot grades (share of the radius, for heads and targets)")]
        [Tooltip("Inside this is PERFECT. It is also the size of the colored bullseye, so rebuild the level after changing it.")]
        [Range(0.1f, 0.9f)] public float bullseyeSize = 0.36f;
        [Tooltip("Inside this is CLEAN. Everything further out is HIT.")]
        [Range(0.1f, 1f)] public float cleanSize = 0.68f;

        [Header("Look")]
        [Tooltip("Degrees turned per mouse count.")]
        [Min(0.001f)] public float mouseSensitivity = 0.08f;
        [Tooltip("Degrees per second at full stick.")]
        [Min(1f)] public float stickSpeed = 240f;

        [Header("Camera")]
        [Tooltip("Vertical field of view.")]
        [Range(50f, 90f)] public float fieldOfView = 68f;
        [Tooltip("Turn off for players who get motion sick.")]
        public bool fieldOfViewKick = true;
        [Range(0f, 25f)] public float fieldOfViewKickAmount = 10f;
    }
}
