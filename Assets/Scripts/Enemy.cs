using UnityEngine;

namespace Flickstep
{
    /// <summary>Named from the player's point of view.</summary>
    public enum TargetPosition { Above, UpperRight, UpperLeft, RightOfChest, LeftOfChest }

    [DefaultExecutionOrder(-10)]
    public class Enemy : MonoBehaviour
    {
        enum State { Standing, TargetUp, Respawning, Cleared }

        /// <summary>Also the player's standing eye height.</summary>
        public const float HeadHeight = 1.95f;
        const float FlashTime = 0.07f;

        [Header("Route")]
        [Tooltip("Place in the route. Higher is closer to the finish.")]
        public int order;
        [Tooltip("Assigned once by the level builder, so it is the same on every run.")]
        public TargetPosition targetPosition;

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
        public float targetRadius = 0.34f;
        [Tooltip("Turns to face the player. Holds the five target points.")]
        public Transform targetPivot;
        [Tooltip("In the same order as TargetPosition.")]
        public Transform[] targetPoints;
        public Transform target;
        [Tooltip("Scaled for the pop-in, so the collider is full size at once.")]
        public Transform targetVisual;

        RunManager run;
        Vector3 home;
        State state;
        float stateTime;
        int bodyHits;
        float flashLeft;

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

        public void ReviveIfCleared()
        {
            if (state == State.Cleared) Stand();
        }

        public void HitHead(Vector3 point, Vector3 shotDirection)
        {
            run.effects.Hit(point, shotDirection, true);
            Drop(shotDirection);
        }

        public void HitBody(Vector3 point, Vector3 shotDirection)
        {
            run.effects.Hit(point, shotDirection, false);
            if (++bodyHits >= tuning.bodyShotsToDrop)
            {
                Drop(shotDirection);
                return;
            }
            pose.Flinch();
            flashLeft = FlashTime;
            SetSkin(flashMaterial);
        }

        /// <summary>The player shot the target and is on the way here.</summary>
        public void SmashTarget(Ray shot)
        {
            run.effects.SmashTarget(target, targetRadius * target.localScale.x, shot);
            SetState(State.Cleared);
        }

        /// <summary>Where the target sits when seen from <paramref name="eye"/>.</summary>
        public Vector3 GetTargetPoint(Vector3 eye, out float scale)
        {
            Vector3 toEnemy = transform.position + Vector3.up * HeadHeight - eye;
            Vector3 flat = new Vector3(toEnemy.x, 0f, toEnemy.z);
            // Looking away from the player makes local +X the player's right.
            if (flat.sqrMagnitude > 0.001f) targetPivot.rotation = Quaternion.LookRotation(flat);

            scale = Mathf.Clamp(toEnemy.magnitude / tuning.targetGrowDistance, 1f, tuning.targetMaxScale);
            Vector3 point = targetPoints[(int)targetPosition].localPosition;
            Vector3 anchor = Vector3.up * HeadHeight;
            return targetPivot.TransformPoint(anchor + (point - anchor) * scale);
        }

        void Update()
        {
            if (run == null) return;
            stateTime += Time.deltaTime;

            switch (state)
            {
                case State.Standing:
                    if (strafeDistance > 0f) Strafe();
                    FacePlayer();
                    ShowInRange();
                    if (flashLeft > 0f && (flashLeft -= Time.deltaTime) <= 0f) SetSkin(skinMaterial);
                    break;
                case State.TargetUp:
                    if (stateTime >= tuning.targetLifetime) SetState(State.Respawning);
                    else PlaceTarget();
                    break;
                case State.Respawning:
                    if (stateTime >= tuning.enemyRespawnDelay) Stand();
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
            pose.Velocity = run.State == RunManager.RunState.Running ? transform.right * (goingRight ? strafeSpeed : -strafeSpeed) : Vector3.zero;
        }

        void Stand()
        {
            bodyHits = 0;
            flashLeft = 0f;
            SetSkin(skinMaterial);
            transform.position = home;
            if (strafeDistance > 0f) Strafe();
            SetState(State.Standing);
            FacePlayer();
            ShowInRange();
        }

        void ShowInRange()
        {
            bool inRange = (run.player.EyePosition - transform.position).sqrMagnitude < tuning.enemyRange * tuning.enemyRange;
            if (figure.activeSelf != inRange) figure.SetActive(inRange);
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
            target.position = GetTargetPoint(eye, out float scale);
            target.rotation = Quaternion.LookRotation(target.position - eye);
            target.localScale = Vector3.one * scale;
            targetVisual.localScale = Vector3.one * Mathf.Clamp01(stateTime / tuning.targetPopTime);
        }
    }
}
