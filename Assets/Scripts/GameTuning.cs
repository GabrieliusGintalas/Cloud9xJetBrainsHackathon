using UnityEngine;

namespace Flickstep
{
    /// <summary>Every number worth playtesting. Can be edited while the game is running.</summary>
    [CreateAssetMenu(menuName = "Flickstep/Game Tuning")]
    public class GameTuning : ScriptableObject
    {
        [Header("Core loop (seconds)")]
        [Tooltip("For a plain hit. The part of every zip that does not depend on distance.")]
        [Min(0.01f)] public float zipBaseTime = 0.42f;
        [Tooltip("For a plain hit. Added per meter, so long shortcuts are not free.")]
        [Min(0f)] public float zipTimePerMeter = 0.008f;
        [Tooltip("How many times faster a clean hit travels than a plain one.")]
        [Min(1f)] public float cleanZipSpeed = 1.25f;
        [Tooltip("How many times faster a perfect hit travels than a plain one.")]
        [Min(1f)] public float perfectZipSpeed = 2f;
        [Tooltip("A click this close to landing still counts, and fires on landing.")]
        [Min(0f)] public float shotBuffer = 0.15f;
        [Min(0f)] public float missDelay = 0.3f;

        [Header("Enemies")]
        [Min(1)] public int bodyShotsToDrop = 2;

        [Header("Target")]
        [Tooltip("Beyond this distance, targets grow so they stay readable and still need a flick.")]
        [Min(1f)] public float targetGrowDistance = 14f;
        [Min(1f)] public float targetMaxScale = 2f;
        [Min(0.01f)] public float targetPopTime = 0.08f;
        [Tooltip("How far targets sway from side to side, in degrees. Only for looks.")]
        [Range(0f, 30f)] public float targetLean = 24f;

        [Header("Accuracy")]
        [Tooltip("A bullseye breaks a target in one shot. Any other hit only cracks it and knocks it to another spot, and the next hit breaks it, wherever it lands.")]
        public bool onlyPerfectBreaks = true;

        [Header("Shot grades (share of the radius, for heads and targets)")]
        [Tooltip("Inside this is PERFECT. It is also the size of the colored bullseye, so rebuild the level after changing it.")]
        [Range(0.1f, 0.9f)] public float bullseyeSize = 0.18f;
        [Tooltip("Inside this is CLEAN. It is also the size of the gray part, so rebuild the level after changing it. Everything further out is HIT.")]
        [Range(0.1f, 1f)] public float cleanSize = 0.55f;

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
        [Tooltip("Degrees of camera shake when an enemy or target is hit. It never moves the aim. 0 turns it off.")]
        [Range(0f, 2f)] public float shakeAngle = 0.18f;
    }
}
