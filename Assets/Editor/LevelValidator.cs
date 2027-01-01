using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Checks every landing spot twice: the next enemy and its target must be visible,
    /// and nothing further along may be, so there is always exactly one enemy to shoot.
    /// </summary>
    public static class LevelValidator
    {
        [MenuItem("Flickstep/Validate Level")]
        public static void Validate()
        {
            var enemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order).ToList();
            GameObject finish = UnityEngine.Object.FindObjectsByType<Hitbox>(FindObjectsSortMode.None).First(box => box.kind == HitKind.Finish).gameObject;
            Vector3 start = UnityEngine.Object.FindAnyObjectByType<PlayerController>().transform.position;
            var problems = new List<string>();

            // Enemies come and go, so only the level itself counts as a blocker.
            foreach (Enemy enemy in enemies) enemy.figure.SetActive(false);
            Physics.SyncTransforms();

            Check(null, new[] { start });
            foreach (Enemy enemy in enemies) Check(enemy, Spots(enemy).Select(EyeAt).ToArray());
            foreach (Enemy enemy in enemies) enemy.figure.SetActive(true);

            Vector3 last = EyeAt(enemies[^1].transform.position);
            if (!Physics.Raycast(last, finish.transform.position - last, out RaycastHit hit) || hit.transform != finish.transform)
                problems.Add("The finish cannot be seen from the last enemy");
            if (problems.Count > 0) throw new Exception("Level check failed:\n" + string.Join("\n", problems));
            Debug.Log($"Flickstep level check passed: {enemies.Count} enemies.");

            void Check(Enemy from, Vector3[] eyes)
            {
                string name = from ? from.name : "The start";
                Enemy[] ahead = enemies.Where(e => !from || e.order > from.order).ToArray();
                if (ahead.Length > 0 && !AlwaysSees(eyes, ahead[0])) problems.Add($"{name} cannot always see {ahead[0].name} and its target");
                foreach (Enemy enemy in ahead.Skip(1))
                    if (EverSees(eyes, enemy)) problems.Add($"{name} can skip ahead to {enemy.name}");
            }
        }

        static Vector3 EyeAt(Vector3 feet) => feet + Vector3.up * Enemy.HeadHeight;

        static Vector3[] Spots(Enemy enemy)
        {
            Vector3 home = enemy.transform.position;
            if (enemy.strafeDistance <= 0f) return new[] { home };
            return new[] { -1f, -0.5f, 0f, 0.5f, 1f }.Select(t => home + enemy.transform.right * (t * enemy.strafeDistance)).ToArray();
        }

        static bool AlwaysSees(Vector3[] eyes, Enemy enemy)
        {
            Vector3 home = enemy.transform.position;
            bool sees = true;
            foreach (Vector3 spot in Spots(enemy))
            {
                enemy.transform.position = spot;
                foreach (Vector3 eye in eyes)
                {
                    sees &= !Physics.Linecast(eye, EyeAt(spot));
                    Vector3 target = enemy.GetTargetPoint(eye, out float scale);
                    Vector3 side = Side(eye, spot) * (enemy.targetRadius * scale), up = Vector3.up * (enemy.targetRadius * scale);
                    foreach (Vector3 edge in new[] { Vector3.zero, side, -side, up, -up }) sees &= !Physics.Linecast(eye, target + edge);
                }
            }
            enemy.transform.position = home;
            return sees;
        }

        /// <summary>True if any part of the enemy shows from any of the spots, at any distance. Nothing hides an enemy but the level itself.</summary>
        static bool EverSees(Vector3[] eyes, Enemy enemy) =>
            eyes.Any(eye => Spots(enemy).Any(spot =>
            {
                Vector3 side = Side(eye, spot);
                foreach (float height in new[] { 0.4f, 1.3f, Enemy.HeadHeight })
                    foreach (float width in new[] { -0.3f, 0f, 0.3f })
                        if (!Physics.Linecast(eye, spot + Vector3.up * height + side * width)) return true;
                return false;
            }));

        static Vector3 Side(Vector3 eye, Vector3 spot) => Vector3.Cross(Vector3.up, spot - eye).normalized;
    }
}
