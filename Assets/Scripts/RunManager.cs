using System;
using UnityEngine;

namespace Flickstep
{
    /// <summary>Owns the clock, the score, the best run and the state of the route.</summary>
    [DefaultExecutionOrder(-20)]
    public class RunManager : MonoBehaviour
    {
        public enum RunState { Ready, Running, Finished }

        /// <summary>Set before the scene loads to keep tests away from the real best run.</summary>
        public static string SavePathOverride;

        public PlayerController player;
        public Ghost ghost;
        public GameAudio sounds;
        [Tooltip("Appears once the player stands on the last enemy's spot.")]
        public GameObject finishTarget;

        Enemy[] enemies = Array.Empty<Enemy>();
        int lastOrder;
        int headHits, bodyHits;

        public RunState State { get; private set; }
        public float RunTime { get; private set; }
        /// <summary>Null until a run has been finished.</summary>
        public RunRecord Best { get; private set; }
        /// <summary>Finished time minus the ghost's. Null if there was no ghost to race.</summary>
        public float? GapToGhost { get; private set; }
        public float HeadshotRate => headHits + bodyHits == 0 ? 0f : headHits / (float)(headHits + bodyHits);

        static string SavePath => SavePathOverride ?? RunRecord.DefaultPath;

        void Awake()
        {
            Best = RunRecord.Load(SavePath);
            enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
            foreach (Enemy enemy in enemies)
            {
                enemy.Initialize(this);
                lastOrder = Mathf.Max(lastOrder, enemy.order);
            }
            finishTarget.SetActive(false);
            ghost.BeginRun();
        }

        void Update()
        {
            if (State == RunState.Running) RunTime += Time.deltaTime;
        }

        /// <summary>The first shot of a run starts the clock, hit or miss.</summary>
        public void NotifyShot()
        {
            if (State == RunState.Ready) State = RunState.Running;
        }

        /// <summary>A null hitbox is a miss.</summary>
        public void NotifyHit(Hitbox box)
        {
            if (box == null)
            {
                sounds.Miss();
                return;
            }
            switch (box.kind)
            {
                case HitKind.Head:
                    headHits++;
                    sounds.Headshot();
                    break;
                case HitKind.Body:
                    bodyHits++;
                    sounds.BodyShot();
                    break;
                case HitKind.Target:
                    ghost.AddSample();
                    sounds.Zip();
                    break;
                case HitKind.Finish:
                    Finish();
                    break;
            }
        }

        public void NotifyLanded(Enemy spot)
        {
            ghost.AddSample();
            // Going backwards brings back everything ahead, so nobody can get stuck.
            foreach (Enemy enemy in enemies)
                if (enemy.order > spot.order) enemy.ReviveIfCleared();

            finishTarget.SetActive(spot.order == lastOrder);
        }

        void Finish()
        {
            if (State != RunState.Running) return;
            State = RunState.Finished;
            sounds.Finish();
            finishTarget.SetActive(false);

            RunRecord record = ghost.EndRun();
            GapToGhost = Best == null ? null : record.time - Best.time;
            if (Best != null && record.time >= Best.time) return;
            Best = record;
            Best.Save(SavePath);
        }

        public void Restart()
        {
            State = RunState.Ready;
            RunTime = 0f;
            headHits = bodyHits = 0;
            GapToGhost = null;
            finishTarget.SetActive(false);
            sounds.ResetChain();
            player.ResetToStart();
            foreach (Enemy enemy in enemies) enemy.ResetForRun();
            ghost.BeginRun();
        }
    }
}
