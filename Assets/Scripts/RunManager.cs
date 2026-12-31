using System;
using UnityEngine;

namespace Flickstep
{
    /// <summary>Owns the clock, the score, the best run and the state of the route.</summary>
    [DefaultExecutionOrder(-20)]
    public class RunManager : MonoBehaviour
    {
        public enum RunState { Ready, Running, Finished }

        /// <summary>Raised for every shot. A null hitbox is a miss.</summary>
        public event Action<Hitbox, ShotGrade> ShotLanded;

        public PlayerController player;
        public Ghost ghost;
        public GameAudio sounds;
        public HitEffects effects;
        [Tooltip("Appears once the player stands on the last enemy's spot.")]
        public GameObject finishTarget;

        Enemy[] enemies = Array.Empty<Enemy>();
        int lastOrder;
        int headHits, bodyHits, targetHits;

        public RunState State { get; private set; }
        public float RunTime { get; private set; }
        /// <summary>Null until a run has been finished.</summary>
        public RunRecord Best { get; private set; }
        /// <summary>Finished time minus the ghost's. Null if there was no ghost to race.</summary>
        public float? GapToGhost { get; private set; }
        public float HeadshotRate => headHits + bodyHits == 0 ? 0f : headHits / (float)(headHits + bodyHits);

        public int Shots { get; private set; }
        public int Bullseyes { get; private set; }
        public float BullseyeRate => targetHits == 0 ? 0f : Bullseyes / (float)targetHits;
        /// <summary>While true, the restart key types a letter instead.</summary>
        public bool IsEnteringName { get; set; }

        void Awake()
        {
            Best = RunRecord.LoadBest();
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
            Shots++;
            sounds.Shot();
        }

        /// <summary>A null hitbox is a miss.</summary>
        public void NotifyHit(Hitbox box, ShotGrade grade)
        {
            ShotLanded?.Invoke(box, grade);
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
                    bool bullseye = grade == ShotGrade.Perfect;
                    targetHits++;
                    if (bullseye) Bullseyes++;
                    sounds.Zip(bullseye);
                    break;
                case HitKind.Finish:
                    Finish();
                    break;
            }
        }

        public void NotifyLanded(Enemy spot)
        {
            ghost.AddSample();
            effects.ClearParticles();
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
            Best.SaveBest();
        }

        public void Restart()
        {
            State = RunState.Ready;
            RunTime = 0f;
            headHits = bodyHits = targetHits = Shots = Bullseyes = 0;
            IsEnteringName = false;
            effects.ClearAll();
            GapToGhost = null;
            finishTarget.SetActive(false);
            sounds.ResetChain();
            player.ResetToStart();
            foreach (Enemy enemy in enemies) enemy.ResetForRun();
            ghost.BeginRun();
        }
    }
}
