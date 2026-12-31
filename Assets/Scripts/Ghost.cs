using UnityEngine;

namespace Flickstep
{
    /// <summary>Records the current run and replays the opponent's as a transparent figure.</summary>
    [DefaultExecutionOrder(10)]
    public class Ghost : MonoBehaviour
    {
        const float SampleInterval = 1f / 30f;
        /// <summary>Closer than this, the ghost would block the player's view.</summary>
        const float HideDistance = 1.5f;

        public RunManager run;
        public GameObject figure;
        public TrailRenderer trail;

        RunRecord recording = new();
        float nextSampleTime;
        int playbackIndex;

        public void BeginRun()
        {
            recording = new RunRecord();
            nextSampleTime = 0f;
            playbackIndex = 0;
            figure.SetActive(false);
            trail.emitting = false;
            trail.Clear();
        }

        /// <summary>Called on zip start and landing too, so fast moves replay exactly.</summary>
        public void AddSample()
        {
            Transform player = run.player.transform;
            recording.samples.Add(new GhostSample { time = run.RunTime, eye = player.position, yaw = run.player.Yaw, pitch = run.player.Pitch });
        }

        public void AddShot(ShotSample shot) => recording.shots.Add(shot);

        public RunRecord EndRun()
        {
            AddSample();
            recording.time = run.RunTime;
            return recording;
        }

        void LateUpdate()
        {
            if (run.State != RunManager.RunState.Running) return;

            if (run.RunTime >= nextSampleTime)
            {
                AddSample();
                nextSampleTime = run.RunTime + SampleInterval;
            }
            if (run.Opponent != null) Replay(run.Opponent, run.RunTime);
        }

        void Replay(RunRecord best, float time)
        {
            var samples = best.samples;
            while (playbackIndex < samples.Count - 2 && samples[playbackIndex + 1].time <= time) playbackIndex++;

            GhostSample from = samples[playbackIndex];
            GhostSample to = samples[Mathf.Min(playbackIndex + 1, samples.Count - 1)];
            float t = Mathf.InverseLerp(from.time, to.time, time);
            Vector3 eye = Vector3.Lerp(from.eye, to.eye, t);
            transform.SetPositionAndRotation(eye + Vector3.down * Enemy.HeadHeight,
                Quaternion.Euler(0f, Mathf.LerpAngle(from.yaw, to.yaw, t), 0f));
            bool visible = (eye - run.player.EyePosition).sqrMagnitude > HideDistance * HideDistance;
            figure.SetActive(visible);
            trail.emitting = visible;
        }
    }
}
