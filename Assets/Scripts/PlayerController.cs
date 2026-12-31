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

        Camera view;
        InputAction mouseLook, stickLook, shoot, restart;

        Vector3 startPosition;
        float startYaw, yaw, pitch;

        Enemy zipSpot;
        Vector3 zipFrom, zipTo;
        float zipElapsed;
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

            if (restart.WasPressedThisFrame())
            {
                NoteDevice(restart);
                run.Restart();
                return;
            }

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
            Hitbox box = null;
            if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, ShotRange))
                hit.collider.TryGetComponent(out box);

            run.NotifyHit(box);
            if (box == null)
            {
                missDelayLeft = tuning.missDelay;
                return;
            }

            switch (box.kind)
            {
                case HitKind.Head: box.enemy.HitHead(); break;
                case HitKind.Body: box.enemy.HitBody(); break;
                case HitKind.Target: ZipTo(box.enemy); break;
            }
        }

        public void ResetToStart()
        {
            zipSpot = null;
            missDelayLeft = 0f;
            transform.position = startPosition;
            view.fieldOfView = tuning.fieldOfView;
            SetLook(startYaw, 0f);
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

        void ZipTo(Enemy enemy)
        {
            enemy.Clear();
            zipSpot = enemy;
            zipFrom = transform.position;
            zipTo = enemy.transform.position + Vector3.up * Enemy.HeadHeight;
            zipElapsed = 0f;
        }

        void UpdateZip()
        {
            view.fieldOfView = tuning.fieldOfView;
            if (!IsZipping) return;

            zipElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(zipElapsed / tuning.zipTime);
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

        static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
