using System;
using System.Collections.Generic;
using UnityEngine;

namespace Flickstep
{
    /// <summary>Owns the clock, the score, the best run and the state of the route.</summary>
    [DefaultExecutionOrder(-20)]
    public class RunManager : MonoBehaviour
    {
        public enum RunState { Ready, Running, Finished, Replaying }

        /// <summary>Raised for every shot. A null hitbox is a miss.</summary>
        public event Action<Hitbox, ShotGrade> ShotLanded;
        public event System.Action TargetCracked;
        public event Action Restarted;

        public PlayerController player;
        public Ghost ghost;
        public GameAudio sounds;
        public HitEffects effects;
        [Tooltip("Appears once the player stands on the last enemy's spot.")]
        public GameObject finishTarget;

        Enemy[] enemies = Array.Empty<Enemy>();
        int lastOrder;
        Enemy here;
        int headHits, bodyHits, targetHits;

        public RunState State { get; private set; }
        public float RunTime { get; private set; }
        public IReadOnlyList<Enemy> Enemies => enemies;
        public bool IsClockRunning => State is RunState.Running or RunState.Replaying;
        /// <summary>Null until a run has been finished.</summary>
        public RunRecord Best { get; private set; }
        /// <summary>A run picked from the leaderboard to race against. Null to race the best one.</summary>
        public RunRecord Rival { get; private set; }
        /// <summary>Whose ghost is running. Null on the very first run.</summary>
        public RunRecord Opponent => Rival ?? Best;
        /// <summary>The run that was just finished.</summary>
        public RunRecord Last { get; private set; }
        public bool IsNewBest => Last != null && Last == Best;
        /// <summary>Finished time minus the ghost's. Null if there was no ghost to race.</summary>
        public float? GapToGhost { get; private set; }
        public float HeadshotRate => headHits + bodyHits == 0 ? 0f : headHits / (float)(headHits + bodyHits);

        public int Shots { get; private set; }
        public int Bullseyes { get; private set; }
        public float BullseyeRate => targetHits == 0 ? 0f : Bullseyes / (float)targetHits;
        /// <summary>While true, the restart key types a letter instead.</summary>
        public bool IsEnteringName { get; set; }
        /// <summary>True while a page covers the game.</summary>
        public bool IsMenuOpen { get; set; }
        /// <summary>Every target hit in this run, for the chart.</summary>
        public List<RoutePoint> Route { get; private set; } = new();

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
            if (IsClockRunning) RunTime += Time.deltaTime;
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
                    Route.Add(new RoutePoint { time = RunTime, order = box.enemy.order, grade = grade });
                    bool bullseye = grade == ShotGrade.Perfect;
                    targetHits++;
                    if (bullseye) Bullseyes++;
                    sounds.Zip(bullseye);
                    break;
                case HitKind.Finish:
                    Route.Add(new RoutePoint { time = RunTime, order = Course.FinishOrder, grade = grade });
                    Finish();
                    break;
            }
        }

        /// <summary>A hit outside the bullseye that only damaged the target.</summary>
        public void NotifyCrack()
        {
            TargetCracked?.Invoke();
            sounds.Crack();
        }

        public void NotifyLanded(Enemy spot)
        {
            ghost.AddSample();
            effects.ClearParticles();
            here = spot;
            // Skipped enemies stay where they are, but shooting them would only lead backwards.
            foreach (Enemy enemy in enemies)
                if (enemy.order < spot.order) enemy.Pass();

            finishTarget.SetActive(spot.order == lastOrder);
        }

        /// <summary>Where the player should be looking: an open target, the finish, or the next enemy on the route.</summary>
        public bool TryGetNext(out Vector3 point)
        {
            point = Vector3.zero;
            foreach (Enemy enemy in enemies)
            {
                if (!enemy.IsTargetUp) continue;
                point = enemy.target.position;
                return true;
            }
            // During a zip, that is already the enemy after the one being zipped to.
            Enemy from = player.ZipSpot != null ? player.ZipSpot : here;
            if (from != null && from.order == lastOrder)
            {
                point = finishTarget.transform.position;
                return true;
            }
            Enemy next = GetNext(from);
            if (next == null) return false;
            point = next.head.position;
            return true;
        }

        /// <summary>The enemy that follows on the main route, or null after the last one. Null as input means the start.</summary>
        Enemy GetNext(Enemy from)
        {
            int atLeast = from == null ? 0 : from.IsShortcut ? from.exitOrder : from.order + 1;
            Enemy next = null;
            foreach (Enemy enemy in enemies)
                if (!enemy.IsShortcut && enemy.order >= atLeast && (next == null || enemy.order < next.order)) next = enemy;
            return next;
        }

        void Finish()
        {
            if (!IsClockRunning) return;
            sounds.Finish();
            finishTarget.SetActive(false);
            // A replay must not count as a run.
            if (State == RunState.Replaying) return;
            State = RunState.Finished;

            Last = ghost.EndRun();
            GapToGhost = Opponent == null ? null : Last.time - Opponent.time;
            if (Best != null && Last.time >= Best.time) return;
            Best = Last;
            Best.SaveBest();
        }

        /// <summary>Starts over with this run as the ghost.</summary>
        public void Race(RunRecord rival)
        {
            Rival = rival;
            Restart();
        }

        /// <summary>Starts the clock with nobody at the controls. <see cref="ReplayView"/> does the rest.</summary>
        public void BeginReplay() => State = RunState.Replaying;

        public void Restart()
        {
            State = RunState.Ready;
            RunTime = 0f;
            here = null;
            Last = null;
            headHits = bodyHits = targetHits = Shots = Bullseyes = 0;
            // A new list, because the old one may have been saved to the leaderboard.
            Route = new List<RoutePoint>();
            IsEnteringName = false;
            effects.ClearAll();
            GapToGhost = null;
            finishTarget.SetActive(false);
            sounds.ResetChain();
            player.ResetToStart();
            foreach (Enemy enemy in enemies) enemy.ResetForRun();
            ghost.BeginRun();
            Restarted?.Invoke();
        }
    }
}
