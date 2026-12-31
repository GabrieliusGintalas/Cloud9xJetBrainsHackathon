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
        string savePath;
        RunManager run;
        PlayerController player;
        Enemy[] enemies;

        [UnitySetUp]
        public IEnumerator LoadLevel()
        {
            savePath = Path.Combine(Application.temporaryCachePath, "flickstep-test-run.json");
            File.Delete(savePath);
            RunManager.SavePathOverride = savePath;
            SceneManager.LoadScene("Flickstep");
            yield return null;
            run = Object.FindAnyObjectByType<RunManager>();
            player = run.player;
            enemies = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order).ToArray();
        }

        [TearDown]
        public void CleanUp()
        {
            RunManager.SavePathOverride = null;
            File.Delete(savePath);
        }

        [UnityTest]
        public IEnumerator SafeRouteFinishesAndLeavesAGhost()
        {
            Assert.AreEqual(0f, run.RunTime);
            yield return PlayRoute(e => e.order % 10 == 0);
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
            Assert.AreEqual(1f, run.HeadshotRate);
            Assert.IsNull(run.GapToGhost);
            Assert.AreEqual(run.RunTime, RunRecord.Load(savePath).time, 0.001f);
            yield return Capture("finish");

            run.Restart();
            yield return null;
            Assert.AreEqual(0f, run.RunTime);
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
            yield return PlayRoute(e => e.order < 150 || e.order == 205 || e.order >= 210);
            Assert.AreEqual(RunManager.RunState.Finished, run.State);
        }

        [UnityTest]
        public IEnumerator BodyTakesTwoShots()
        {
            Enemy enemy = enemies[0];
            AimAt(enemy.transform.position + Vector3.up * 0.6f);
            player.Shoot();
            Assert.IsTrue(enemy.IsStanding);
            player.Shoot();
            Assert.IsTrue(enemy.IsTargetUp);
            yield return null;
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

        IEnumerator PlayRoute(System.Func<Enemy, bool> onRoute, float pause = 0f)
        {
            foreach (Enemy enemy in enemies.Where(onRoute))
            {
                if (pause > 0f) yield return new WaitForSeconds(pause);
                AimAt(Head(enemy));
                if (enemy.order is 50 or 110 or 145 or 150 or 210) yield return Capture($"enemy-{enemy.order}");
                AimAt(Head(enemy));
                player.Shoot();
                Assert.IsTrue(enemy.IsTargetUp, $"Headshot on {enemy.name} from {player.EyePosition}");
                Vector3 spot = Head(enemy);
                yield return new WaitForSeconds(0.1f);
                if (enemy.order is 10 or 110 or 145) yield return Capture($"target-{enemy.order}");
                AimAt(enemy.target.position);
                float yaw = player.transform.eulerAngles.y;
                player.Shoot();
                Assert.IsTrue(player.IsZipping, $"Target of {enemy.name}");
                while (player.IsZipping) yield return null;
                Assert.Less(Vector3.Distance(spot, player.EyePosition), 0.001f);
                Assert.AreEqual(yaw, player.transform.eulerAngles.y, 0.01f, "The camera must not turn");
            }
            AimAt(run.finishTarget.transform.position);
            yield return Capture("finish-target");
            player.Shoot();
            yield return null;
        }

        static Vector3 Head(Enemy enemy) => enemy.transform.position + Vector3.up * Enemy.HeadHeight;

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
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var texture = new RenderTexture(1600, 900, 24);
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
