using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flickstep.Tests
{
    /// <summary>
    /// Simulated players with human limits: a reaction time, flicks that take longer the further and
    /// smaller the target is (Fitts's law), and aim error that grows with the size of the flick.
    /// They estimate whether the level can be finished and how long it takes. They cannot tell if it is fun.
    /// </summary>
    public class PlaytestBots
    {
        string saveFolder;

        [SetUp]
        public void SetUp()
        {
            saveFolder = Path.Combine(Application.temporaryCachePath, "flickstep-bots");
            Directory.CreateDirectory(saveFolder);
            SaveFile.FolderOverride = saveFolder;
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            SaveFile.FolderOverride = null;
            Directory.Delete(saveFolder, true);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FirstTimerFinishesInUnderTwoMinutes() =>
            Play("First-timer", reaction: 0.42f, flickBase: 0.14f, flickPerBit: 0.15f, steadyError: 0.26f, flickError: 0.035f, limit: 120f, shortcuts: false);

        [UnityTest, Timeout(600000)]
        public IEnumerator RegularPlayerFinishes() =>
            Play("Regular", reaction: 0.28f, flickBase: 0.1f, flickPerBit: 0.11f, steadyError: 0.17f, flickError: 0.022f, limit: 90f, shortcuts: false);

        [UnityTest, Timeout(600000)]
        public IEnumerator ProFinishesWithShortcuts() =>
            Play("Pro", reaction: 0.18f, flickBase: 0.07f, flickPerBit: 0.075f, steadyError: 0.1f, flickError: 0.012f, limit: 60f, shortcuts: true);

        [UnityTest, Timeout(600000)]
        public IEnumerator ProFinishesWithoutShortcuts() =>
            Play("Pro, main route", reaction: 0.18f, flickBase: 0.07f, flickPerBit: 0.075f, steadyError: 0.1f, flickError: 0.012f, limit: 70f, shortcuts: false);

        [UnityTest, Timeout(600000)]
        public IEnumerator RegularPlayerCanTryShortcuts() =>
            Play("Regular, shortcuts", reaction: 0.28f, flickBase: 0.1f, flickPerBit: 0.11f, steadyError: 0.17f, flickError: 0.022f, limit: 90f, shortcuts: true);

        /// <summary>The same skill, but one waits for the bullseye and the other clicks as soon as the crosshair touches the target.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TakingAimBeatsSpamming()
        {
            yield return Play("Regular, careful", 0.28f, 0.1f, 0.11f, 0.17f, 0.022f, 90f, false, Style.Careful);
            float careful = lastAverage;
            yield return Play("Regular, spamming", 0.28f, 0.1f, 0.11f, 0.17f, 0.022f, 120f, false, Style.Spamming);
            Assert.Less(careful, lastAverage * 0.95f);
        }

        enum Style { Normal, Careful, Spamming }

        static float lastAverage;

        static IEnumerator Play(string name, float reaction, float flickBase, float flickPerBit, float steadyError, float flickError, float limit, bool shortcuts, Style style = Style.Normal)
        {
            const int runs = 4;
            // How much of the target they are happy to hit, how far off they get, and how long they steady the crosshair.
            (float targetWidth, float sloppiness, float settle) = style switch
            {
                Style.Careful => (0.25f, 0.5f, 0.2f),
                Style.Spamming => (1f, 2.2f, 0f),
                _ => (0.5f, 1f, 0f)
            };
            var times = new float[runs];
            for (int seed = 0; seed < runs; seed++)
            {
                SceneManager.LoadScene("Flickstep");
                yield return null;
                Random.InitState(seed * 101 + 7);
                var run = Object.FindAnyObjectByType<RunManager>();
                PlayerController player = run.player;
                var route = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order)
                    .ToArray();
                route = route.Where(e => shortcuts ? !route.Any(s => s.IsShortcut && e.order > s.order && e.order < s.exitOrder) : !e.IsShortcut).ToArray();
                float yaw = 0f, pitch = 0f;

                foreach (Enemy enemy in route)
                {
                    bool done = false;
                    while (!done)
                    {
                        Assert.IsTrue(enemy.IsStanding, $"{enemy.name} was already passed");
                        while (enemy.IsStanding) yield return FlickAndShoot(() => enemy.head.position, 0.25f, () => enemy.IsStanding);
                        while (enemy.IsTargetUp)
                            yield return FlickAndShoot(() => enemy.target.position, enemy.targetRadius * enemy.target.localScale.x * targetWidth, () => enemy.IsTargetUp, sloppiness, settle);
                        done = player.IsZipping;
                        Assert.Less(run.RunTime, 300f, $"{name} is stuck at {enemy.name}");
                    }
                    // No waiting here: like a person, the bot turns toward the next enemy during the zip.
                }
                while (run.State == RunManager.RunState.Running)
                    yield return FlickAndShoot(() => run.finishTarget.transform.position, 2.6f, () => run.State == RunManager.RunState.Running);

                times[seed] = run.RunTime;
                Debug.Log($"PLAYTEST {name} run {seed + 1}: {run.RunTime:0.0} s, {run.Shots} shots, " +
                          $"{run.HeadshotRate * 100f:0}% headshots, {run.BullseyeRate * 100f:0}% bullseyes");

                IEnumerator FlickAndShoot(System.Func<Vector3> aim, float radius, System.Func<bool> stillThere, float sloppy = 1f, float extraTime = 0f)
                {
                    yield return new WaitForSeconds(reaction * Random.Range(0.8f, 1.25f));
                    if (!stillThere()) yield break;
                    Vector2 goal = Angles(aim());
                    float distance = Distance(goal);
                    float width = 2f * Mathf.Atan(radius / Vector3.Distance(aim(), player.EyePosition)) * Mathf.Rad2Deg;
                    float duration = flickBase + flickPerBit * Mathf.Log(distance / width + 1f, 2f) + extraTime;
                    float error = Mathf.Min(steadyError + flickError * distance, steadyError * 4f) * sloppy;
                    Vector2 miss = new Vector2(Gaussian(), Gaussian()) * error;

                    float fromYaw = yaw, fromPitch = pitch;
                    for (float t = 0f; t < duration || player.IsZipping; t += Time.deltaTime)
                    {
                        if (!stillThere()) yield break;
                        // Keeps tracking a moving head, about as well as it can hold still.
                        goal = Angles(aim());
                        float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                        yaw = Mathf.LerpAngle(fromYaw, goal.x + miss.x, eased);
                        pitch = Mathf.Lerp(fromPitch, goal.y + miss.y, eased);
                        player.SetLook(yaw, pitch);
                        yield return null;
                    }
                    while (player.IsMissDelayed) yield return null;
                    if (stillThere()) player.Shoot();
                }

                Vector2 Angles(Vector3 point)
                {
                    Vector3 angles = Quaternion.LookRotation(point - player.EyePosition).eulerAngles;
                    return new Vector2(angles.y, Mathf.DeltaAngle(0f, angles.x));
                }

                float Distance(Vector2 goal) => new Vector2(Mathf.DeltaAngle(yaw, goal.x), goal.y - pitch).magnitude;
            }
            lastAverage = times.Average();
            Debug.Log($"PLAYTEST {name} average: {times.Average():0.0} s");
            Assert.Less(times.Average(), limit);
        }

        static float Gaussian() => Mathf.Sqrt(-2f * Mathf.Log(1f - Random.value * 0.999f)) * Mathf.Cos(2f * Mathf.PI * Random.value);
    }
}
