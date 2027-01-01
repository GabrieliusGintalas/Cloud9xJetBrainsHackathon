using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Flickstep
{
    /// <summary>
    /// Plays back the best run when nobody has touched the controls for a while, framed like a camera recording.
    /// Every recorded shot is carried out again on the real level, so enemies drop and targets smash as they did.
    /// </summary>
    // After the player, so the click that ends a replay cannot also fire a shot.
    [DefaultExecutionOrder(5)]
    public class ReplayView : MonoBehaviour
    {
        const float HoldAtFinish = 2.5f;
        const float Volume = 0.35f;
        const float MouseWake = 4f;
        /// <summary>A mouse lying still can report tiny movements, which must not keep the replay away.</summary>
        const float MouseJitter = 2f;

        public RunManager run;
        public PlayerController player;
        [Tooltip("The camera frame. Shown only during a replay.")]
        public GameObject frame;
        public Graphic recordDot;
        public Text caption;
        public ClockText timecode;
        [Tooltip("Seconds without input before the replay starts.")]
        [Min(1f)] public float startAfter = 20f;
        [Tooltip("Seconds without input before an abandoned run or page is closed.")]
        [Min(1f)] public float giveUpAfter = 30f;

        Enemy[] enemies;
        RunRecord record;
        float idleFor, finishedFor;
        int nextShot, sample, shotsSeen;

        void Start()
        {
            enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
            frame.SetActive(false);
        }

        void OnDestroy() => AudioListener.volume = 1f;

        void Update()
        {
            // Any movement counts as someone being there, but it takes more than a bumped table to end a replay.
            bool touched = WasTouched(frame.activeSelf ? MouseWake : MouseJitter);
            if (!frame.activeSelf && run.Shots != shotsSeen) touched = true;
            shotsSeen = run.Shots;
            idleFor = touched ? 0f : idleFor + Time.deltaTime;

            if (frame.activeSelf)
            {
                // The restart key has already ended the replay by now.
                if (touched || run.State != RunManager.RunState.Replaying) Stop();
                else Play();
                return;
            }
            if (run.State == RunManager.RunState.Ready && !run.IsMenuOpen)
            {
                if (idleFor >= startAfter) Begin();
            }
            // Someone walked away. The replay follows at once, since the wait for it is over as well.
            else if (idleFor >= giveUpAfter)
            {
                run.Race(null);
                shotsSeen = 0;
            }
        }

        public void Begin()
        {
            if (run.Best == null || run.Best.shots.Count == 0) return;
            // The next person has not picked anyone to race.
            run.Race(null);
            record = run.Best;
            run.BeginReplay();
            nextShot = sample = 0;
            finishedFor = 0f;
            AudioListener.volume = Volume;
            caption.text = $"BEST RUN   {(string.IsNullOrEmpty(record.name) ? "" : record.name + "   ")}{TimeFormat.Format(record.time)}";
            frame.SetActive(true);
        }

        void Stop()
        {
            frame.SetActive(false);
            AudioListener.volume = 1f;
            idleFor = 0f;
            run.Restart();
        }

        void Play()
        {
            float time = Mathf.Min(run.RunTime, record.time);
            timecode.Show(time);
            recordDot.enabled = Time.unscaledTime % 1.2f < 0.8f;

            while (nextShot < record.shots.Count && record.shots[nextShot].time <= time)
            {
                ShotSample shot = record.shots[nextShot++];
                player.ReplayShot(shot, enemies.FirstOrDefault(e => e.order == shot.order));
            }
            var samples = record.samples;
            while (sample < samples.Count - 2 && samples[sample + 1].time <= time) sample++;
            GhostSample from = samples[sample], to = samples[Mathf.Min(sample + 1, samples.Count - 1)];
            float t = Mathf.InverseLerp(from.time, to.time, time);
            player.SetLook(Mathf.LerpAngle(from.yaw, to.yaw, t), Mathf.Lerp(from.pitch, to.pitch, t));

            if (run.RunTime < record.time) return;
            finishedFor += Time.deltaTime;
            if (finishedFor >= HoldAtFinish) Begin();
        }

        static bool WasTouched(float mouseThreshold)
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.delta.ReadValue().magnitude > mouseThreshold)) return true;
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.rightStick.ReadValue().magnitude > 0.3f || gamepad.leftStick.ReadValue().magnitude > 0.3f
                || gamepad.rightTrigger.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame || gamepad.selectButton.wasPressedThisFrame
                || gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame || gamepad.dpad.ReadValue() != Vector2.zero);
        }
    }
}
