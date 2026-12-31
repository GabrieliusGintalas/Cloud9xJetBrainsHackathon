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
            yield return PlayRoute(e => e.order % 10 == 0);
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
            Assert.AreEqual(1f, run.HeadshotRate);
            Assert.IsNull(run.GapToGhost);
            Assert.AreEqual(run.RunTime, RunRecord.LoadBest().time, 0.001f);
            Assert.AreEqual(1f, run.BullseyeRate);
            Assert.AreEqual(enemies.Count(e => e.order % 10 == 0) * 2 + 1, run.Shots);

            var screen = Object.FindAnyObjectByType<FinishScreen>();
            Assert.IsTrue(run.effects.smashes.Any(s => s.IsPlaying), "The finish target should break");
            yield return new WaitForSeconds(0.12f);
            yield return Capture("finish-smash");
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(FinishScreen.Page.Result, screen.Current);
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
            yield return PlayRoute(e => e.order % 10 == 0, 0.05f);
            Assert.IsNotNull(run.GapToGhost);
        }

        [UnityTest]
        public IEnumerator ShortcutFinishes()
        {
            yield return PlayRoute(e => e.order <= 145 || e.order == 205 || e.order is >= 210 and <= 245 || e.order >= 300);
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
        }

        [Test]
        public void ShotsAreGradedByDistanceFromTheCenter()
        {
            Assert.AreEqual(ShotGrade.Perfect, player.GetGrade(0f));
            Assert.AreEqual(ShotGrade.Clean, player.GetGrade(0.5f));
            Assert.AreEqual(ShotGrade.Hit, player.GetGrade(0.95f));
        }

        [UnityTest]
        public IEnumerator HeadshotShowsTargetAtOnce()
        {
            AimAt(Head(enemies[0]));
            player.Shoot();
            Assert.IsTrue(enemies[0].IsTargetUp);
            Assert.AreEqual(1, run.Shots);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BodyTakesTwoShots()
        {
            Enemy enemy = enemies[0];
            AimAt(enemy.transform.position + Vector3.up * 0.9f);
            player.Shoot();
            Assert.IsTrue(enemy.IsStanding);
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
            AimAt(edge);
            Physics.SyncTransforms();
            float miss = PlayerController.GetMiss(new Ray(player.EyePosition, player.transform.forward), enemy.target.GetComponent<Collider>());
            Assert.AreEqual(0.9f, miss, 0.03f);
            player.Shoot();
            Assert.IsTrue(player.IsZipping);
            Assert.AreEqual(0, run.Bullseyes);
            yield return null;
            Assert.AreEqual("HIT!", Object.FindAnyObjectByType<Hud>().callout.text);
            yield return new WaitForSeconds(player.tuning.zipTime + 0.05f);
            Assert.IsTrue(player.IsZipping, "An edge hit must take longer than a bullseye");
            yield return new WaitForSeconds(player.tuning.slowZipTime);
            Assert.IsFalse(player.IsZipping);
            Assert.AreEqual(player.tuning.zipTime, player.GetZipTime(0f), 0.001f);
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
        public IEnumerator ExpiredTargetBringsEnemyBack()
        {
            AimAt(Head(enemies[0]));
            player.Shoot();
            yield return new WaitForSeconds(player.tuning.targetLifetime + 0.1f);
            Assert.IsFalse(enemies[0].IsTargetUp);
            Assert.IsFalse(enemies[0].IsStanding);
            yield return new WaitForSeconds(player.tuning.enemyRespawnDelay + 0.1f);
            Assert.IsTrue(enemies[0].IsStanding);
        }

        /// <summary>Holds with the licensed art and with the stand-ins used by a fresh clone.</summary>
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

            static bool HasMesh(Renderer part) =>
                part is SkinnedMeshRenderer skinned ? skinned.sharedMesh != null : part.GetComponent<MeshFilter>().sharedMesh != null;
        }

        [Test]
        public void LeaderboardKeepsTheTenFastest()
        {
            var board = new Leaderboard();
            for (int i = 0; i < Leaderboard.Size; i++) Assert.AreEqual(i, board.Add(new LeaderboardEntry { name = "A", time = 10 + i }));
            Assert.AreEqual(-1, board.Add(new LeaderboardEntry { name = "SLOW", time = 99 }));
            Assert.AreEqual(1, board.Add(new LeaderboardEntry { name = "TIE", time = 10 }));
            Assert.AreEqual(Leaderboard.Size, board.entries.Count);
        }

        IEnumerator PlayRoute(System.Func<Enemy, bool> onRoute, float pause = 0f)
        {
            foreach (Enemy enemy in enemies.Where(onRoute))
            {
                if (pause > 0f) yield return new WaitForSeconds(pause);
                AimAt(Head(enemy));
                if (enemy.order is 40 or 50 or 60 or 80 or 100 or 130 or 145 or 150 or 190 or 210 or 240 or 250 or 270 or 290 or 300 or 340) yield return Capture($"enemy-{enemy.order}");
                AimAt(Head(enemy));
                player.Shoot();
                Assert.IsTrue(enemy.IsTargetUp, $"Headshot on {enemy.name} from {player.EyePosition}");
                Vector3 spot = enemy.transform.position + Vector3.up * Enemy.HeadHeight;
                if (enemy.order is 10 or 300) yield return Capture($"drop-{enemy.order}");
                yield return new WaitForSeconds(0.1f);
                if (enemy.order is 20 or 110 or 145) yield return Capture($"target-{enemy.order}");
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
