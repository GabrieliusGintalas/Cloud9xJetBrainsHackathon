using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Checks every landing spot twice: the next enemy, its target and any shortcut must be visible,
    /// and nothing further along may be, so a section can only be skipped where the level means it to be.
    /// </summary>
    public static class LevelValidator
    {
        [MenuItem("Flickstep/Validate Level")]
        public static void Validate()
        {
            var enemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order).ToList();
            GameObject finish = UnityEngine.Object.FindAnyObjectByType<RunManager>().finishTarget;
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
            Debug.Log($"Flickstep level check passed: {enemies.Count} enemies, {enemies.Count(e => e.IsShortcut)} shortcuts.");

            void Check(Enemy from, Vector3[] eyes)
            {
                int order = from ? from.order : 0;
                string name = from ? from.name : "The start";
                var next = new List<Enemy>();
                if (from && from.IsShortcut) next.Add(enemies.First(e => e.order == from.exitOrder));
                else
                {
                    next.AddRange(enemies.Where(e => !e.IsShortcut && e.order > order).Take(1));
                    // A shortcut starts from the spot just before its own order.
                    next.AddRange(enemies.Where(e => e.IsShortcut && e.order > order && e.order < order + 10));
                }
                int limit = next.Count == 0 ? int.MaxValue : next.Where(e => !e.IsShortcut).Max(e => e.order);

                foreach (Enemy enemy in next)
                    if (!AlwaysSees(eyes, enemy)) problems.Add($"{name} cannot always see {enemy.name} and its target");
                foreach (Enemy enemy in enemies.Where(e => e.order > limit && !next.Contains(e)))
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
                    foreach (bool afterCrack in new[] { false, true })
                    {
                        Vector3 target = enemy.GetTargetPoint(eye, afterCrack, out float scale);
                        Vector3 side = Side(eye, spot) * (enemy.targetRadius * scale * enemy.targetSize), up = Vector3.up * (enemy.targetRadius * scale * enemy.targetSize);
                        foreach (Vector3 edge in new[] { Vector3.zero, side, -side, up, -up }) sees &= !Physics.Linecast(eye, target + edge);
                    }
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
