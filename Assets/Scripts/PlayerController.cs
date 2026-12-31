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
        const float ShakeTime = 0.14f;
        const float SpeedLinesPerSecond = 90f;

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
        ShotGrade zipGrade;
        float missDelayLeft;
        float shakeLeft, shakeStrength, speedLinesDue;
        bool shotBuffered;

        public Vector3 EyePosition => transform.position;
        public bool IsZipping => zipSpot != null;
        /// <summary>The enemy being zipped to, or null.</summary>
        public Enemy ZipSpot => zipSpot;
        public float Yaw => yaw;
        public float Pitch => pitch;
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

            if (run.State == RunManager.RunState.Replaying)
            {
                UpdateZip();
                return;
            }

            // The result and leaderboard pages own the mouse.
            if (run.State == RunManager.RunState.Finished || run.IsMenuOpen) return;

            ReadLook();
            UpdateZip();

            if (shoot.WasPressedThisFrame())
            {
                NoteDevice(shoot);
                // The click that captures the mouse is not a shot.
                if (!UsingGamepad && Cursor.lockState != CursorLockMode.Locked) SetCursorCaptured(true);
                else if (IsZipping) shotBuffered = zipDuration - zipElapsed <= tuning.shotBuffer;
                else Shoot();
            }
            else if (shotBuffered && !IsZipping)
            {
                Shoot();
            }
        }

        /// <summary>Update sets the exact aim again before any shot, so the shake can never move a bullet.</summary>
        void LateUpdate()
        {
            shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
            float amount = shakeStrength * tuning.shakeAngle * (shakeLeft / ShakeTime);
            float wave = shakeLeft * 90f;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f) * Quaternion.Euler(Mathf.Sin(wave) * amount, 0f, Mathf.Cos(wave * 0.7f) * amount);
        }

        void Shake(float strength)
        {
            shakeLeft = ShakeTime;
            shakeStrength = strength;
        }

        public void SetLook(float newYaw, float newPitch)
        {
            yaw = Mathf.Repeat(newYaw, 360f);
            pitch = Mathf.Clamp(newPitch, -MaxPitch, MaxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        public void Shoot()
        {
            shotBuffered = false;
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
            run.ghost.AddShot(new ShotSample
            {
                time = run.RunTime, yaw = yaw, pitch = pitch, hit = box != null, miss = miss,
                kind = box != null ? box.kind : default, order = box != null && box.enemy != null ? box.enemy.order : 0
            });
            if (box == null && struck) run.effects.Impact(hit.point, hit.normal);
            Land(box, shot, hit.point, miss);
        }

        /// <summary>Everything a shot does once it is known what it hit.</summary>
        void Land(Hitbox box, Ray shot, Vector3 point, float miss)
        {
            ShotGrade grade = GetGrade(miss);
            if (box != null && box.kind == HitKind.Target && box.enemy.OnlyCracks(grade))
            {
                run.NotifyCrack();
                Shake(0.4f);
                box.enemy.CrackTarget(point, shot.direction);
                return;
            }
            run.NotifyHit(box, grade);
            if (box == null)
            {
                missDelayLeft = tuning.missDelay;
                return;
            }

            Shake(box.kind is HitKind.Target or HitKind.Finish ? 1f : 0.6f);
            switch (box.kind)
            {
                case HitKind.Head: box.enemy.HitHead(point, shot.direction); break;
                case HitKind.Body: box.enemy.HitBody(point, shot.direction); break;
                case HitKind.Target:
                    box.enemy.SmashTarget(shot);
                    ZipTo(box.enemy, grade);
                    break;
                case HitKind.Finish:
                    run.effects.SmashTarget(box.transform, box.GetComponent<SphereCollider>().radius, shot, true);
                    break;
            }
        }

        /// <summary>Carries out a recorded shot. The outcome is taken from the recording, so a replay can never drift off course.</summary>
        public void ReplayShot(ShotSample sample, Enemy enemy)
        {
            if (IsZipping) EndZip();
            SetLook(sample.yaw, sample.pitch);
            run.NotifyShot();
            var shot = new Ray(transform.position, transform.forward);
            Hitbox box = !sample.hit ? null : sample.kind == HitKind.Finish ? run.finishTarget.GetComponent<Hitbox>() : enemy.GetHitbox(sample.kind);
            Vector3 point = shot.GetPoint(box != null ? Vector3.Distance(shot.origin, box.transform.position) : ShotRange);
            weapon.Fire(point);
            Land(box, shot, point, sample.miss);
        }

        public void ResetToStart()
        {
            zipSpot = null;
            missDelayLeft = shakeLeft = 0f;
            shotBuffered = false;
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

        /// <summary>A perfect hit is close to an instant snap, and the others take their time.</summary>
        public float GetZipTime(ShotGrade grade, float distance)
        {
            float speed = grade switch
            {
                ShotGrade.Perfect => tuning.perfectZipSpeed,
                ShotGrade.Clean => tuning.cleanZipSpeed,
                _ => 1f
            };
            return (tuning.zipBaseTime + tuning.zipTimePerMeter * distance) / speed;
        }

        void ZipTo(Enemy enemy, ShotGrade grade)
        {
            zipSpot = enemy;
            zipFrom = transform.position;
            zipTo = enemy.transform.position + Vector3.up * Enemy.HeadHeight;
            zipElapsed = 0f;
            zipGrade = grade;
            zipDuration = GetZipTime(grade, Vector3.Distance(zipFrom, zipTo));
            speedLinesDue = 0f;
        }

        void UpdateZip()
        {
            view.fieldOfView = tuning.fieldOfView;
            if (!IsZipping) return;

            zipElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(zipElapsed / zipDuration);
            // Eases out, with a harder snap for a perfect hit.
            float eased = 1f - Mathf.Pow(1f - t, zipGrade == ShotGrade.Perfect ? 3f : 2f);
            transform.position = Vector3.LerpUnclamped(zipFrom, zipTo, eased);
            if (tuning.fieldOfViewKick)
                view.fieldOfView += Mathf.Sin(t * Mathf.PI) * tuning.fieldOfViewKickAmount;

            speedLinesDue += SpeedLinesPerSecond * (1f - t) * Time.deltaTime;
            speedLines.Emit((int)speedLinesDue);
            speedLinesDue %= 1f;

            if (t >= 1f) EndZip();
        }

        void EndZip()
        {
            transform.position = zipTo;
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
