using UnityEngine;

namespace Flickstep
{
    /// <summary>Every number worth playtesting. Can be edited while the game is running.</summary>
    [CreateAssetMenu(menuName = "Flickstep/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        [Header("Core loop (seconds)")]
        [Min(0.01f)] public float zipTime = 0.12f;
        [Min(0.1f)] public float targetLifetime = 1.5f;
        [Min(0f)] public float enemyRespawnDelay = 1f;
        [Min(0f)] public float missDelay = 0.3f;

        [Header("Enemies")]
        [Min(1)] public int bodyShotsToDrop = 2;

        [Header("Target")]
        [Tooltip("Beyond this distance, targets grow so they stay readable and still need a flick.")]
        [Min(1f)] public float targetGrowDistance = 14f;
        [Min(1f)] public float targetMaxScale = 2f;
        [Min(0.01f)] public float targetPopTime = 0.08f;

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
