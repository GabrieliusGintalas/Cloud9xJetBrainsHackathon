using UnityEngine;

namespace Flickstep
{
    /// <summary>Named from the player's point of view.</summary>
    public enum TargetPosition { Above, UpperRight, UpperLeft, RightOfChest, LeftOfChest }

    [DefaultExecutionOrder(-10)]
    public class Enemy : MonoBehaviour
    {
        enum State { Standing, TargetUp, Respawning, Cleared }

        public const float HeadHeight = 1.6f;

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
        public GameObject figure;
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

        public void HitHead() => Drop();

        public void HitBody()
        {
            if (++bodyHits >= tuning.bodyShotsToDrop) Drop();
        }

        /// <summary>The player shot the target and is on the way here.</summary>
        public void Clear() => SetState(State.Cleared);

        /// <summary>Where the target sits when seen from <paramref name="eye"/>.</summary>
        public Vector3 GetTargetPoint(Vector3 eye, out float scale)
        {
            Vector3 toEnemy = transform.position + Vector3.up * HeadHeight - eye;
            Vector3 flat = new Vector3(toEnemy.x, 0f, toEnemy.z);
            // Looking away from the player makes local +X the player's right.
            if (flat.sqrMagnitude > 0.001f) targetPivot.rotation = Quaternion.LookRotation(flat);

            scale = Mathf.Clamp(toEnemy.magnitude / tuning.targetGrowDistance, 1f, tuning.targetMaxScale);
            Vector3 point = targetPoints[(int)targetPosition].localPosition;
            // Spread outward from the head, or sideways from the chest.
            Vector3 anchor = new Vector3(0f, Mathf.Min(point.y, HeadHeight), 0f);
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
        }

        void Stand()
        {
            bodyHits = 0;
            transform.position = home;
            if (strafeDistance > 0f) Strafe();
            SetState(State.Standing);
        }

        void Drop()
        {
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
