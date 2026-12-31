using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flickstep.Tests
{
    /// <summary>Plays the real level by aiming the camera and firing, the way a player would.</summary>
    public class RouteTests
    {
        string saveFolder;
        RunManager run;
        PlayerController player;
        Enemy[] enemies;

        [UnitySetUp]
        public IEnumerator LoadLevel()
        {
            saveFolder = Path.Combine(Application.temporaryCachePath, "flickstep-tests");
            if (Directory.Exists(saveFolder)) Directory.Delete(saveFolder, true);
            Directory.CreateDirectory(saveFolder);
            SaveFile.FolderOverride = saveFolder;
            // Fixed steps: the same result on every machine, and faster than real time.
            Time.captureDeltaTime = 1f / 60f;
            SceneManager.LoadScene("Flickstep");
            yield return null;
            run = Object.FindAnyObjectByType<RunManager>();
            player = run.player;
            enemies = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order).ToArray();
        }

        [TearDown]
        public void CleanUp()
        {
            Time.captureDeltaTime = 0f;
            SaveFile.FolderOverride = null;
            Directory.Delete(saveFolder, true);
        }

        [UnityTest]
        public IEnumerator SafeRouteFinishesAndLeavesAGhost()
        {
            Assert.AreEqual(0f, run.RunTime);
            yield return PlayRoute(e => !e.IsShortcut);
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
            Assert.AreEqual(1f, run.HeadshotRate);
            Assert.IsNull(run.GapToGhost);
            Assert.AreEqual(run.RunTime, RunRecord.LoadBest().time, 0.001f);
            Assert.AreEqual(1f, run.BullseyeRate);
            Assert.AreEqual(enemies.Count(e => !e.IsShortcut) * 2 + 1, run.Shots);

            var screen = Object.FindAnyObjectByType<FinishScreen>();
            Assert.IsTrue(run.effects.smashes.Any(s => s.IsPlaying), "The finish target should break");
            yield return new WaitForSeconds(0.12f);
            yield return Capture("finish-smash");
            yield return WaitForResult(screen);
            Assert.IsTrue(run.IsEnteringName);
            screen.SaveScore();
            Assert.AreEqual(FinishScreen.Page.Result, screen.Current, "An empty name must not be saved");
            foreach (char letter in "gabe") screen.OnTextInput(letter);
            yield return null;
            yield return Capture("finish");
            int shots = run.Shots;
            screen.SaveScore();
            Assert.AreEqual(FinishScreen.Page.Leaderboard, screen.Current);
            LeaderboardEntry saved = Leaderboard.Load().entries.Single();
            Assert.AreEqual("GABE", saved.name);
            Assert.AreEqual(shots, saved.shots);
            Assert.AreEqual(enemies.Count(e => !e.IsShortcut) + 1, saved.route.Count, "The leaderboard must keep the route for the chart");
            Assert.AreEqual(Course.FinishOrder, saved.route[^1].order);
            yield return Capture("leaderboard");

            run.Restart();
            yield return null;
            Assert.AreEqual(0f, run.RunTime);
            Assert.AreEqual(FinishScreen.Page.Hidden, screen.Current);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("start");
            AimAt(Head(enemies[0]));
            player.Shoot();
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(run.ghost.figure.activeSelf, "The ghost should be ahead of a player who waits");
            yield return Capture("ghost");

            run.Restart();
            yield return null;
            Assert.IsFalse(run.ghost.figure.activeSelf);
            yield return PlayRoute(e => !e.IsShortcut, 0.05f);
            Assert.IsNotNull(run.GapToGhost);
        }

        [UnityTest]
        public IEnumerator ShortcutFinishes()
        {
            yield return PlayRoute(e => !enemies.Any(s => s.IsShortcut && e.order > s.order && e.order < s.exitOrder));
            Assert.AreEqual(enemies.Count(e => e.IsShortcut), run.Route.Count(p => Course.IsShortcut(p.order) && p.order < Course.FinishOrder));
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
            Assert.AreEqual(Course.ShortcutCount, enemies.Count(e => e.IsShortcut));
        }

        [Test]
        public void ShotsAreGradedByDistanceFromTheCenter()
        {
            Assert.AreEqual(ShotGrade.Perfect, player.GetGrade(0f));
            Assert.AreEqual(ShotGrade.Clean, player.GetGrade(0.4f));
            Assert.AreEqual(ShotGrade.Hit, player.GetGrade(0.95f));
        }

        [UnityTest]
        public IEnumerator HeadshotShowsTargetAtOnce()
        {
            AimAt(Head(enemies[0]));
            player.Shoot();
            Assert.IsTrue(enemies[0].IsTargetUp);
            Assert.AreEqual(1, run.Shots);
            Assert.AreEqual("HEADSHOT!", Object.FindAnyObjectByType<Hud>().callout.text);
            yield return null;
            yield return Capture("headshot");
            yield return new WaitForSeconds(0.12f);
            yield return Capture("headshot-2");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BodyTakesTwoShots()
        {
            Enemy enemy = enemies[0];
            AimAt(enemy.transform.position + Vector3.up * 0.9f);
            player.Shoot();
            Assert.IsTrue(enemy.IsStanding);
            Assert.AreEqual("HIT!", Object.FindAnyObjectByType<Hud>().callout.text);
            player.Shoot();
            Assert.IsTrue(enemy.IsTargetUp);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EdgeOfTargetZipsSlower()
        {
            Enemy enemy = enemies[0];
            AimAt(Head(enemy));
            player.Shoot();
            yield return null;
            Vector3 edge = enemy.target.position + Vector3.up * (enemy.targetRadius * 0.9f);
            Quaternion pose = enemy.targetVisual.rotation;
            Vector3 place = enemy.target.position, size = enemy.targetVisual.lossyScale;
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Quaternion.Angle(pose, enemy.targetVisual.rotation), 0.1f, "Targets hold still");
            Assert.Less(Vector3.Angle(enemy.targetVisual.forward, enemy.target.position - player.EyePosition), 0.1f, "Targets face the player");
            Assert.Less(Vector3.Distance(place, enemy.target.position), 0.001f);
            Assert.Less(Vector3.Distance(size, enemy.targetVisual.lossyScale), 0.001f);
            AimAt(edge);
            Physics.SyncTransforms();
            float miss = PlayerController.GetMiss(new Ray(player.EyePosition, player.transform.forward), enemy.target.GetComponent<Collider>());
            Assert.AreEqual(0.9f, miss, 0.03f);
            player.Shoot();
            Assert.IsTrue(player.IsZipping, "Any hit breaks a target");
            Assert.AreEqual(0, run.Bullseyes);
            yield return null;
            Assert.AreEqual("HIT!", Object.FindAnyObjectByType<Hud>().callout.text);
            float perfect = player.GetZipTime(ShotGrade.Perfect, 8f), edgeTime = player.GetZipTime(ShotGrade.Hit, 8f);
            Assert.AreEqual(2f, edgeTime / perfect, 0.01f, "A perfect hit travels twice as fast");
            Assert.AreEqual(1.25f, edgeTime / player.GetZipTime(ShotGrade.Clean, 8f), 0.01f);
            yield return new WaitForSeconds(perfect);
            Assert.IsTrue(player.IsZipping, "An edge hit must take longer than a bullseye");
            yield return new WaitForSeconds(edgeTime - perfect);
            Assert.IsFalse(player.IsZipping);
        }

        [UnityTest]
        public IEnumerator AimingWhileZippingWorks()
        {
            AimAt(Head(enemies[0]));
            player.Shoot();
            yield return null;
            AimAt(enemies[0].target.position);
            player.Shoot();
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(player.IsZipping, "There must be time to look around on the way");
            player.SetLook(35f, 5f);
            yield return null;
            Assert.AreEqual(35f, player.transform.eulerAngles.y, 0.3f);
        }

        [UnityTest]
        public IEnumerator AnyHitBreaksATargetInOneShot()
        {
            foreach (float offset in new[] { 0f, 0.4f, 0.9f })
            {
                run.Restart();
                yield return null;
                Enemy enemy = enemies.First(e => !e.IsShortcut), next = enemies.Where(e => !e.IsShortcut).ElementAt(1);
                AimAt(Head(enemy));
                player.Shoot();
                yield return null;
                AimAt(enemy.target.position + Vector3.up * (enemy.targetRadius * offset));
                player.Shoot();
                Assert.IsTrue(player.IsZipping, $"{offset} from the center");
                Assert.IsTrue(next.IsStanding, "The next enemy always needs its own headshot");
            }
        }

        [UnityTest]
        public IEnumerator ArrowPointsToWhatIsOutOfView()
        {
            var arrow = Object.FindAnyObjectByType<GuideArrow>();
            yield return null;
            Assert.IsFalse(arrow.IsShowing, "The first enemy is straight ahead");
            foreach (float yaw in new[] { 90f, -90f, 170f })
            {
                player.SetLook(yaw, 0f);
                yield return null;
                Assert.IsTrue(arrow.IsShowing);
                Assert.AreEqual(yaw > 0f, arrow.rectTransform.localPosition.x < 0f, "It must point back to the enemy");
            }
            player.SetLook(80f, 0f);
            yield return Capture("arrow");
            Mesh drawn = arrow.canvasRenderer.GetMesh();
            Assert.IsTrue(drawn != null && drawn.vertexCount > 0);
            Assert.IsTrue(((RectTransform)arrow.transform.parent).rect.Contains(arrow.rectTransform.localPosition), "It must be on the screen");
        }

        [UnityTest]
        public IEnumerator NothingAppearsOutOfNowhere()
        {
            yield return null;
            Enemy last = enemies[^1];
            Assert.IsTrue(last.IsStanding && last.figure.activeInHierarchy, "Every enemy stands there from the start");
            yield return PlayUpTo(3);
            Assert.IsTrue(last.figure.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator SavedRunCanBeRacedAndReplayed()
        {
            // With misses, body shots and off-center hits, so the replay has something to get wrong.
            player.SetLook(0f, -60f);
            player.Shoot();
            yield return new WaitForSeconds(player.tuning.missDelay + 0.05f);
            AimAt(enemies[0].transform.position + Vector3.up * 0.9f);
            player.Shoot();
            yield return PlayRoute(e => !enemies.Any(s => s.IsShortcut && e.order > s.order && e.order < s.exitOrder), 0.12f);
            var screen = Object.FindAnyObjectByType<FinishScreen>();
            yield return WaitForResult(screen);
            foreach (char letter in "rival") screen.OnTextInput(letter);
            screen.SaveScore();
            float time = run.RunTime;
            int shots = run.Shots, perfect = run.Bullseyes;
            var route = run.Route;
            yield return null;
            yield return Capture("race");

            screen.Select(0);
            screen.RaceSelected();
            yield return null;
            Assert.AreEqual(RunManager.RunState.Ready, run.State);
            Assert.AreEqual("RIVAL", run.Rival.name);
            Assert.AreEqual(time, run.Opponent.time, 0.001f);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("racing");

            string saved = File.ReadAllText(Path.Combine(saveFolder, SaveFile.BestRunName));
            var replay = Object.FindAnyObjectByType<ReplayView>();
            replay.startAfter = 1f;
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(RunManager.RunState.Replaying, run.State, "It must start by itself");
            Assert.IsNull(run.Rival, "The next person has not picked a rival");
            for (int i = 0; i < 3; i++)
            {
                float next = time * (0.2f + 0.3f * i);
                while (run.RunTime < next) yield return null;
                yield return Capture($"replay-{i + 1}");
            }
            while (run.RunTime < time + 0.3f) yield return null;
            Assert.AreEqual(RunManager.RunState.Replaying, run.State);
            Assert.AreEqual(shots, run.Shots);
            Assert.AreEqual(perfect, run.Bullseyes);
            CollectionAssert.AreEqual(route.Select(p => (p.order, p.grade)), run.Route.Select(p => (p.order, p.grade)));
            Assert.AreEqual(saved, File.ReadAllText(Path.Combine(saveFolder, SaveFile.BestRunName)), "A replay must not be saved as a run");
            Assert.AreEqual(1, Leaderboard.Load().entries.Count);
            run.Restart();
            yield return null;
            Assert.IsFalse(replay.frame.activeSelf);
            Assert.AreEqual(1f, AudioListener.volume);
        }

        IEnumerator PlayUpTo(int count)
        {
            foreach (Enemy enemy in enemies.Where(e => !e.IsShortcut).Take(count))
            {
                AimAt(Head(enemy));
                player.Shoot();
                yield return new WaitForSeconds(0.1f);
                AimAt(enemy.target.position);
                player.Shoot();
                while (player.IsZipping) yield return null;
            }
        }

        /// <summary>A run that makes the top ten is celebrated first.</summary>
        static IEnumerator WaitForResult(FinishScreen screen)
        {
            for (float waited = 0f; screen.Current != FinishScreen.Page.Result && waited < 8f; waited += Time.deltaTime) yield return null;
            Assert.AreEqual(FinishScreen.Page.Result, screen.Current);
        }

        [UnityTest]
        public IEnumerator TopRunsAreCelebratedBeforeTheResult()
        {
            var screen = Object.FindAnyObjectByType<FinishScreen>();
            foreach ((int faster, Celebration.Tier tier) in new[]
            {
                (0, Celebration.Tier.Best), (1, Celebration.Tier.TopFive), (4, Celebration.Tier.TopFive),
                (5, Celebration.Tier.TopTen), (9, Celebration.Tier.TopTen), (10, Celebration.Tier.None), (56, Celebration.Tier.None)
            })
            {
                var board = new Leaderboard();
                for (int i = 0; i < 90; i++)
                    board.Add(new LeaderboardEntry { name = $"P{i + 1}", id = "", time = i < faster ? 1f + i * 0.01f : 500f + i, shots = 60 });
                board.Save();
                run.Restart();
                yield return null;
                yield return PlayRoute(e => !e.IsShortcut);
                for (float waited = 0f; screen.Current == FinishScreen.Page.Hidden && waited < 3f; waited += Time.deltaTime) yield return null;

                bool celebrated = tier != Celebration.Tier.None;
                Assert.AreEqual(celebrated ? FinishScreen.Page.Celebration : FinishScreen.Page.Result, screen.Current, $"Place {faster + 1}");
                if (celebrated)
                {
                    Assert.AreEqual(tier, screen.celebration.Current);
                    yield return new WaitForSeconds(0.35f);
                    if (faster == 0) yield return Capture("celebrate-rolling");
                    yield return new WaitForSeconds(0.45f);
                    if (faster == 0) yield return Capture("celebrate-landing");
                    yield return new WaitForSeconds(0.6f);
                    Assert.AreEqual($"#{faster + 1}", screen.celebration.rank.text);
                    Mesh paper = screen.celebration.confetti.canvasRenderer.GetMesh();
                    Assert.IsTrue(paper != null && paper.vertexCount > 40, "Confetti must be drawn");
                    yield return Capture($"celebrate-{faster + 1}");
                    yield return WaitForResult(screen);
                    Assert.IsFalse(screen.celebration.gameObject.activeSelf);
                }
                screen.OnTextInput('m');
                screen.OnTextInput('e');
                screen.SaveScore();
                yield return null;
                Assert.AreEqual(91, Leaderboard.Load().entries.Count);
                LeaderboardRow own = screen.rows.Single(row => row.playerName.text == "ME");
                Assert.AreEqual((faster + 1).ToString(), own.rank.text, "Your own run must be in view");
                if (faster != 56) continue;
                Assert.AreEqual("YOU VS P56", screen.compareTitle.text, "The next one to beat");
                yield return Capture("leaderboard-57");
                screen.scrollbar.value = 1f;
                Assert.AreEqual("91", screen.rows[^1].rank.text);
                screen.Select(0);
                Assert.AreEqual("1", screen.rows[0].rank.text);
            }
        }

        [UnityTest]
        public IEnumerator LeaderboardComparesRuns()
        {
            var board = new Leaderboard();
            board.Add(Entry("SAFE", 1.6f, e => !e.IsShortcut));
            board.Add(Entry("RISKY", 1.7f, e => !enemies.Any(s => s.IsShortcut && e.order > s.order && e.order < s.exitOrder)));
            board.Save();
            var screen = Object.FindAnyObjectByType<FinishScreen>();
            screen.OpenBeforeRun();
            yield return null;
            Assert.AreEqual(FinishScreen.Page.Leaderboard, screen.Current);
            StringAssert.Contains("SHORTCUTS", screen.compareChart.readout.text);
            player.SetLook(0f, 0f);
            yield return Capture("scores-before-run");
            screen.Close();

            yield return PlayRoute(e => !e.IsShortcut, 0.35f);
            yield return WaitForResult(screen);
            foreach (char letter in "gabe") screen.OnTextInput(letter);
            screen.SaveScore();
            screen.Select(Leaderboard.Load().entries.FindIndex(e => e.name == "RISKY"));
            Assert.AreEqual("YOU VS RISKY", screen.compareTitle.text);
            yield return Capture("compare");
            Mesh drawn = screen.compareChart.canvasRenderer.GetMesh();
            Assert.IsTrue(drawn != null && drawn.vertexCount > 500, "The chart must draw both runs");

            LeaderboardEntry Entry(string name, float pace, System.Func<Enemy, bool> onRoute)
            {
                var random = new System.Random(5);
                float time = 0f;
                var route = enemies.Where(onRoute).Select(e => new RoutePoint
                    { time = time += pace * (0.7f + 0.6f * (float)random.NextDouble()), order = e.order, grade = (ShotGrade)random.Next(3) }).ToList();
                route.Add(new RoutePoint { time = time += 1f, order = Course.FinishOrder, grade = ShotGrade.Clean });
                return new LeaderboardEntry { name = name, time = time, shots = route.Count * 2, route = route };
            }
        }

        [UnityTest]
        public IEnumerator MissStartsClockAndDelaysNextShot()
        {
            player.SetLook(0f, -80f);
            player.Shoot();
            Assert.AreEqual(RunManager.RunState.Running, run.State);
            AimAt(Head(enemies[0]));
            player.Shoot();
            Assert.IsTrue(enemies[0].IsStanding);
            yield return new WaitForSeconds(player.tuning.missDelay + 0.05f);
            player.Shoot();
            Assert.IsTrue(enemies[0].IsTargetUp);
        }

        [UnityTest]
        public IEnumerator TargetStaysUntilItIsShot()
        {
            AimAt(Head(enemies[0]));
            player.Shoot();
            yield return new WaitForSeconds(8f);
            Assert.IsTrue(enemies[0].IsTargetUp);
            AimAt(enemies[0].target.position);
            player.Shoot();
            Assert.IsTrue(player.IsZipping);
        }

        [UnityTest]
        public IEnumerator EnemiesCanBeSeen()
        {
            yield return null;
            Enemy enemy = enemies[0];
            var visible = enemy.skins.Where(s => s.enabled && s.gameObject.activeInHierarchy && HasMesh(s)).ToArray();
            Assert.IsNotEmpty(visible, string.Join("\n", enemy.skins.Select(s => $"{s.name} enabled {s.enabled} active {s.gameObject.activeSelf} mesh {HasMesh(s)}")));
            Bounds bounds = visible[0].bounds;
            foreach (Renderer part in visible) bounds.Encapsulate(part.bounds);
            Assert.IsTrue(bounds.Contains(Head(enemy)), $"{bounds} does not cover the head at {Head(enemy)}");
            Assert.Greater(bounds.size.y, 1.5f);
            var hands = enemy.figure.GetComponentsInChildren<Transform>().Where(t => t.name is "LeftHand" or "RightHand").ToArray();
            Assert.AreEqual(2, hands.Length);
            Assert.IsTrue(enemy.skins.OfType<SkinnedMeshRenderer>().Any(s => hands.All(s.bones.Contains)), "The body must follow its skeleton");
            foreach (Transform hand in hands) Assert.Less(hand.position.y, enemy.transform.position.y + 1.3f, "The arms must hang down");

            static bool HasMesh(Renderer part) =>
                part is SkinnedMeshRenderer skinned ? skinned.sharedMesh != null : part.GetComponent<MeshFilter>().sharedMesh != null;
        }

        [Test]
        public void LeaderboardKeepsTheHundredFastest()
        {
            var board = new Leaderboard();
            for (int i = 0; i < Leaderboard.Size; i++) Assert.AreEqual(i, board.Add(new LeaderboardEntry { name = "A", time = 10 + i }));
            Assert.AreEqual(-1, board.Add(new LeaderboardEntry { name = "SLOW", time = 999 }));
            Assert.AreEqual(1, board.Add(new LeaderboardEntry { name = "TIE", time = 10 }));
            Assert.AreEqual(Leaderboard.Size, board.entries.Count);
            Assert.AreEqual(100, Leaderboard.Size);
        }

        IEnumerator PlayRoute(System.Func<Enemy, bool> onRoute, float pause = 0f)
        {
            foreach (Enemy enemy in enemies.Where(onRoute))
            {
                if (pause > 0f) yield return new WaitForSeconds(pause);
                AimAt(Head(enemy));
                if (enemy.order >= 20) yield return Capture($"enemy-{enemy.order}");
                AimAt(Head(enemy));
                player.Shoot();
                Assert.IsTrue(enemy.IsTargetUp, $"Headshot on {enemy.name} from {player.EyePosition}");
                Vector3 spot = enemy.transform.position + Vector3.up * Enemy.HeadHeight;
                if (enemy.order is 10 or 200) yield return Capture($"drop-{enemy.order}");
                yield return new WaitForSeconds(0.1f);
                if (enemy.order is 20 or 25 or 65 or 80 or 110 or 145 or 185) yield return Capture($"target-{enemy.order}");
                AimAt(enemy.target.position);
                float yaw = player.transform.eulerAngles.y;
                player.Shoot();
                Assert.IsTrue(player.IsZipping, $"Target of {enemy.name}");
                Assert.IsTrue(run.effects.smashes.Any(s => s.IsPlaying), "The target should break");
                if (enemy.order is 20 or 110)
                {
                    yield return Capture($"smash-{enemy.order}-1");
                    yield return null;
                    yield return Capture($"smash-{enemy.order}-2");
                    while (player.IsZipping) yield return null;
                    yield return Capture($"smash-{enemy.order}-3");
                }
                while (player.IsZipping) yield return null;
                Assert.Less(Vector3.Distance(spot, player.EyePosition), 0.001f);
                Assert.AreEqual(yaw, player.transform.eulerAngles.y, 0.01f, "The camera must not turn");
            }
            AimAt(run.finishTarget.transform.position);
            yield return Capture("finish-target");
            player.Shoot();
            yield return null;
        }

        static Vector3 Head(Enemy enemy) => enemy.head.position;

        void AimAt(Vector3 point)
        {
            Vector3 angles = Quaternion.LookRotation(point - player.EyePosition).eulerAngles;
            player.SetLook(angles.y, Mathf.DeltaAngle(0f, angles.x));
        }

        /// <summary>Saves a picture when FLICKSTEP_SHOTS names a folder; does nothing otherwise.</summary>
        IEnumerator Capture(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("FLICKSTEP_SHOTS");
            if (string.IsNullOrEmpty(folder)) yield break;

            var camera = player.GetComponent<Camera>();
            var canvas = GameObject.Find("HUD").GetComponent<Canvas>();
            var texture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = texture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.1f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(image);
            texture.Release();
        }
    }
}
