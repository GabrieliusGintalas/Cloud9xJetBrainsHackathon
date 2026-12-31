using UnityEngine;
using UnityEngine.InputSystem;

namespace Flickstep
{
    /// <summary>Look, shoot and zip. Lives on the camera; there is no other way to move.</summary>
    [RequireComponent(typeof(Camera))]
    public class PlayerController : MonoBehaviour
    {
        const float MaxPitch = 89f;
        const float ShotRange = 500f;

        public GameTuning tuning;
        public RunManager run;
        public Weapon weapon;
        [Tooltip("Streaks past the camera while zipping.")]
        public ParticleSystem speedLines;

        Camera view;
        InputAction mouseLook, stickLook, shoot, restart;

        Vector3 startPosition;
        float startYaw, yaw, pitch;

        Enemy zipSpot;
        Vector3 zipFrom, zipTo;
        float zipElapsed, zipDuration;
        float missDelayLeft;

        public Vector3 EyePosition => transform.position;
        public bool IsZipping => zipSpot != null;
        public bool IsMissDelayed => missDelayLeft > 0f;
        public bool UsingGamepad { get; private set; }

        void Awake()
        {
            view = GetComponent<Camera>();
            view.fieldOfView = tuning.fieldOfView;
            startPosition = transform.position;
            startYaw = yaw = transform.eulerAngles.y;

            mouseLook = new InputAction("Mouse look", InputActionType.Value, "<Mouse>/delta");
            stickLook = new InputAction("Stick look", InputActionType.Value, "<Gamepad>/rightStick");
            shoot = new InputAction("Shoot", InputActionType.Button, "<Mouse>/leftButton");
            shoot.AddBinding("<Gamepad>/rightTrigger");
            restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
            restart.AddBinding("<Gamepad>/start");
        }

        void OnEnable()
        {
            mouseLook.Enable();
            stickLook.Enable();
            shoot.Enable();
            restart.Enable();
            SetCursorCaptured(true);
        }

        void OnDisable()
        {
            mouseLook.Disable();
            stickLook.Disable();
            shoot.Disable();
            restart.Disable();
            SetCursorCaptured(false);
        }

        void OnDestroy()
        {
            mouseLook.Dispose();
            stickLook.Dispose();
            shoot.Dispose();
            restart.Dispose();
        }

        void Update()
        {
            missDelayLeft -= Time.deltaTime;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorCaptured(false);

            if (restart.WasPressedThisFrame() && !run.IsEnteringName)
            {
                NoteDevice(restart);
                run.Restart();
                return;
            }

            // The finish screens own the mouse.
            if (run.State == RunManager.RunState.Finished) return;

            ReadLook();
            UpdateZip();

            if (shoot.WasPressedThisFrame())
            {
                NoteDevice(shoot);
                // The click that captures the mouse is not a shot.
                if (!UsingGamepad && Cursor.lockState != CursorLockMode.Locked) SetCursorCaptured(true);
                else Shoot();
            }
        }

        public void SetLook(float newYaw, float newPitch)
        {
            yaw = Mathf.Repeat(newYaw, 360f);
            pitch = Mathf.Clamp(newPitch, -MaxPitch, MaxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public void Shoot()
        {
            if (IsZipping || IsMissDelayed || run.State == RunManager.RunState.Finished) return;
            run.NotifyShot();

            // Strafers and targets moved this frame; make sure the ray sees where they are now.
            Physics.SyncTransforms();
            var shot = new Ray(transform.position, transform.forward);
            Hitbox box = null;
            bool struck = Physics.Raycast(shot, out RaycastHit hit, ShotRange);
            if (struck) hit.collider.TryGetComponent(out box);
            weapon.Fire(struck ? hit.point : shot.GetPoint(ShotRange));

            // Only the round things have a center worth aiming for.
            float miss = box != null && box.kind != HitKind.Body ? GetMiss(shot, hit.collider) : 1f;
            run.NotifyHit(box, GetGrade(miss));
            if (box == null)
            {
                missDelayLeft = tuning.missDelay;
                if (struck) run.effects.Impact(hit.point, hit.normal);
                return;
            }

            switch (box.kind)
            {
                case HitKind.Head: box.enemy.HitHead(hit.point, shot.direction); break;
                case HitKind.Body: box.enemy.HitBody(hit.point, shot.direction); break;
                case HitKind.Target:
                    box.enemy.SmashTarget(shot);
                    ZipTo(box.enemy, miss);
                    break;
                case HitKind.Finish:
                    run.effects.SmashTarget(box.transform, box.GetComponent<SphereCollider>().radius, shot, true);
                    break;
            }
        }

        public void ResetToStart()
        {
            zipSpot = null;
            missDelayLeft = 0f;
            transform.position = startPosition;
            view.fieldOfView = tuning.fieldOfView;
            SetLook(startYaw, 0f);
            speedLines.Clear();
            weapon.Raise();
            SetCursorCaptured(true);
        }

        void ReadLook()
        {
            Vector2 turn = Vector2.zero;

            Vector2 mouse = mouseLook.ReadValue<Vector2>();
            if (Cursor.lockState == CursorLockMode.Locked && mouse != Vector2.zero)
            {
                UsingGamepad = false;
                turn += mouse * tuning.mouseSensitivity;
            }

            Vector2 stick = stickLook.ReadValue<Vector2>();
            if (stick != Vector2.zero)
            {
                UsingGamepad = true;
                // Squared response: fine aim near the centre, fast flicks at the edge.
                turn += stick * (stick.magnitude * tuning.stickSpeed * Time.deltaTime);
            }

            SetLook(yaw + turn.x, pitch - turn.y);
        }

        /// <summary>How far from the center of a round collider the shot passed: 0 is dead center, 1 is the edge.</summary>
        public static float GetMiss(Ray shot, Collider round)
        {
            Bounds bounds = round.bounds;
            return Mathf.Clamp01(Vector3.Cross(shot.direction, bounds.center - shot.origin).magnitude / bounds.extents.x);
        }

        public ShotGrade GetGrade(float miss) =>
            miss <= tuning.bullseyeSize ? ShotGrade.Perfect : miss <= tuning.cleanSize ? ShotGrade.Clean : ShotGrade.Hit;

        /// <summary>Full speed in the bullseye, then slower toward the edge of the target.</summary>
        public float GetZipTime(float miss) =>
            Mathf.Lerp(tuning.zipTime, tuning.slowZipTime, Mathf.InverseLerp(tuning.bullseyeSize, 1f, miss));

        void ZipTo(Enemy enemy, float miss)
        {
            zipSpot = enemy;
            zipFrom = transform.position;
            zipTo = enemy.transform.position + Vector3.up * Enemy.HeadHeight;
            zipElapsed = 0f;
            zipDuration = GetZipTime(miss);
            speedLines.Emit(miss <= tuning.bullseyeSize ? 60 : 20);
        }

        void UpdateZip()
        {
            view.fieldOfView = tuning.fieldOfView;
            if (!IsZipping) return;

            zipElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(zipElapsed / zipDuration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            transform.position = Vector3.LerpUnclamped(zipFrom, zipTo, eased);
            if (tuning.fieldOfViewKick)
                view.fieldOfView += Mathf.Sin(t * Mathf.PI) * tuning.fieldOfViewKickAmount;

            if (t < 1f) return;
            Enemy landed = zipSpot;
            zipSpot = null;
            run.NotifyLanded(landed);
        }

        void NoteDevice(InputAction action) => UsingGamepad = action.activeControl?.device is Gamepad;

        public static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
