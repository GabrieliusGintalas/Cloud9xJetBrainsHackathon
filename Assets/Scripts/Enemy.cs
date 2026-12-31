using UnityEngine;

namespace Flickstep
{
    /// <summary>Named from the player's point of view.</summary>
    public enum TargetPosition { Above, UpperRight, UpperLeft, RightOfChest, LeftOfChest }

    [DefaultExecutionOrder(-10)]
    public class Enemy : MonoBehaviour
    {
        enum State { Standing, TargetUp, Cleared, Passed }

        /// <summary>Also the player's standing eye height.</summary>
        public const float HeadHeight = 1.95f;
        const float FlashTime = 0.07f;

        [Header("Route")]
        [Tooltip("Place in the route. Higher is closer to the finish.")]
        public int order;
        [Tooltip("Assigned once by the level builder, so it is the same on every run.")]
        public TargetPosition targetPosition;

        [Header("Shortcut (0 = part of the main route)")]
        [Tooltip("The enemy this shortcut leads to. Everything in between can be skipped.")]
        public int exitOrder;
        [Tooltip("Smaller targets are harder to hit.")]
        [Range(0.3f, 1f)] public float targetSize = 1f;

        [Header("Strafing (0 = stands still)")]
        [Tooltip("How far it slides to each side, along its local X axis.")]
        public float strafeDistance;
        public float strafeSpeed = 3f;
        [Range(0f, 1f)] public float strafePhase;

        [Header("Parts")]
        public GameTuning tuning;
        [Tooltip("Turns to face the player.")]
        public GameObject figure;
        public EnemyPose pose;
        [Tooltip("The head collider. Follows the head bone.")]
        public Transform head;
        public Renderer[] skins;
        public Material skinMaterial;
        public Material flashMaterial;
        [Tooltip("Shown once the player is further along the route.")]
        public Material passedMaterial;
        [Tooltip("The head and body.")]
        public Collider[] hitColliders;
        public float targetRadius = 0.34f;
        [Tooltip("Turns to face the player. Holds the five target points.")]
        public Transform targetPivot;
        [Tooltip("In the same order as TargetPosition.")]
        public Transform[] targetPoints;
        public Transform target;
        [Tooltip("Scaled for the pop-in, so the collider is full size at once.")]
        public Transform targetVisual;
        [Tooltip("Shown on the target after a hit that was not a bullseye.")]
        public GameObject cracks;

        RunManager run;
        Vector3 home;
        State state;
        float stateTime;
        int bodyHits;
        bool cracked;
        float flashLeft;

        public bool IsShortcut => exitOrder > 0;
        public bool IsStanding => state == State.Standing;
        public bool IsTargetUp => state == State.TargetUp;

        public void Initialize(RunManager manager)
        {
            run = manager;
            home = transform.position;
            Stand();
        }

        /// <summary>Puts the enemy back as it was at the start of a run.</summary>
        public void ResetForRun() => Stand();

        /// <summary>The player is already further along. Still there, but grayed out and no longer in the way of a shot.</summary>
        public void Pass()
        {
            if (state != State.Standing)
            {
                SetState(State.Cleared);
                return;
            }
            state = State.Passed;
            pose.Velocity = Vector3.zero;
            flashLeft = 0f;
            SetSkin(passedMaterial);
            SetHittable(false);
        }

        void SetHittable(bool hittable)
        {
            foreach (Collider part in hitColliders) part.enabled = hittable;
        }

        /// <summary>Used to play back a recorded shot.</summary>
        public Hitbox GetHitbox(HitKind kind)
        {
            foreach (Hitbox box in GetComponentsInChildren<Hitbox>(true))
                if (box.kind == kind) return box;
            return null;
        }

        public void HitHead(Vector3 point, Vector3 shotDirection)
        {
            run.effects.Headshot(point, shotDirection);
            Drop(shotDirection);
        }

        public void HitBody(Vector3 point, Vector3 shotDirection)
        {
            run.effects.BodyShot(point, shotDirection);
            if (++bodyHits >= tuning.bodyShotsToDrop)
            {
                Drop(shotDirection);
                return;
            }
            pose.Flinch();
            flashLeft = FlashTime;
            SetSkin(flashMaterial);
        }

        /// <summary>True if a shot this good only damages the target.</summary>
        public bool OnlyCracks(ShotGrade grade) => tuning.onlyPerfectBreaks && grade != ShotGrade.Perfect && !cracked;

        /// <summary>The target survives, but jumps to another spot, so clicking again right away does not help.</summary>
        public void CrackTarget(Vector3 point, Vector3 shotDirection)
        {
            run.effects.Crack(point, shotDirection);
            cracked = true;
            cracks.SetActive(true);
            stateTime = 0f;
            PlaceTarget();
        }

        /// <summary>The player shot the target and is on the way here.</summary>
        public void SmashTarget(Ray shot)
        {
            run.effects.SmashTarget(target, targetRadius * target.localScale.x, shot);
            SetState(State.Cleared);
        }

        /// <summary>Where the target sits when seen from <paramref name="eye"/>.</summary>
        public Vector3 GetTargetPoint(Vector3 eye, bool afterCrack, out float scale)
        {
            Vector3 toEnemy = transform.position + Vector3.up * HeadHeight - eye;
            Vector3 flat = new Vector3(toEnemy.x, 0f, toEnemy.z);
            // Looking away from the player makes local +X the player's right.
            if (flat.sqrMagnitude > 0.001f) targetPivot.rotation = Quaternion.LookRotation(flat);

            scale = Mathf.Clamp(toEnemy.magnitude / tuning.targetGrowDistance, 1f, tuning.targetMaxScale);
            Vector3 point = targetPoints[(int)(afterCrack ? KnockedTo(targetPosition) : targetPosition)].localPosition;
            Vector3 anchor = Vector3.up * HeadHeight;
            return targetPivot.TransformPoint(anchor + (point - anchor) * scale);
        }

        /// <summary>Always across the head, never right next to where it was.</summary>
        static TargetPosition KnockedTo(TargetPosition from) => from switch
        {
            TargetPosition.Above => TargetPosition.RightOfChest,
            TargetPosition.UpperRight => TargetPosition.LeftOfChest,
            TargetPosition.UpperLeft => TargetPosition.RightOfChest,
            TargetPosition.RightOfChest => TargetPosition.UpperLeft,
            _ => TargetPosition.UpperRight
        };

        void Update()
        {
            if (run == null) return;
            stateTime += Time.deltaTime;

            switch (state)
            {
                case State.Standing:
                    if (strafeDistance > 0f) Strafe();
                    FacePlayer();
                    if (flashLeft > 0f && (flashLeft -= Time.deltaTime) <= 0f) SetSkin(skinMaterial);
                    break;
                case State.TargetUp:
                    // It stays up until it is shot.
                    PlaceTarget();
                    break;
            }
        }

        /// <summary>Driven by the run clock, so strafers move identically on every run.</summary>
        void Strafe()
        {
            float lap = strafeDistance * 4f;
            float travelled = run.RunTime * strafeSpeed + strafePhase * lap;
            float offset = Mathf.PingPong(travelled, strafeDistance * 2f) - strafeDistance;
            transform.position = home + transform.right * offset;
            bool goingRight = Mathf.Repeat(travelled, lap) < lap * 0.5f;
            pose.Velocity = run.IsClockRunning ? transform.right * (goingRight ? strafeSpeed : -strafeSpeed) : Vector3.zero;
        }

        void Stand()
        {
            bodyHits = 0;
            flashLeft = 0f;
            SetSkin(skinMaterial);
            SetHittable(true);
            transform.position = home;
            if (strafeDistance > 0f) Strafe();
            SetState(State.Standing);
            FacePlayer();
        }

        void FacePlayer()
        {
            Vector3 toPlayer = run.player.EyePosition - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f) figure.transform.rotation = Quaternion.LookRotation(toPlayer);
        }

        void SetSkin(Material material)
        {
            foreach (Renderer skin in skins) skin.sharedMaterial = material;
        }

        void Drop(Vector3 shotDirection)
        {
            run.effects.Shatter(transform.position, shotDirection);
            cracked = false;
            cracks.SetActive(false);
            SetState(State.TargetUp);
            PlaceTarget();
        }

        void SetState(State next)
        {
            state = next;
            stateTime = 0f;
            figure.SetActive(next == State.Standing);
            target.gameObject.SetActive(next == State.TargetUp);
        }

        void PlaceTarget()
        {
            Vector3 eye = run.player.EyePosition;
            target.position = GetTargetPoint(eye, cracked, out float scale);
            target.rotation = Quaternion.LookRotation(target.position - eye);
            target.localScale = Vector3.one * (scale * targetSize);
            float pop = Mathf.Clamp01(stateTime / tuning.targetPopTime);
            targetVisual.localScale = Vector3.one * pop;
            // Leaning and swaying shows that it is solid. Only the picture turns; what counts as a hit stays put.
            targetVisual.localRotation = Quaternion.Euler(-tuning.targetLean * 0.6f, Mathf.Cos(stateTime * 2.5f) * tuning.targetLean + (1f - pop) * 120f, 0f);
        }
    }
}
