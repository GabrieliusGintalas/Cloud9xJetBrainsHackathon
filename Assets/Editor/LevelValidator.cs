using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Flickstep.EditorTools
{
    /// <summary>Checks that the next head and its target can be seen from every landing spot.</summary>
    public static class LevelValidator
    {
        /// <summary>Long shots sit between the tens that make up the main route.</summary>
        static bool IsLongShot(Enemy enemy) => enemy.order % 10 != 0;

        [MenuItem("Flickstep/Validate Level")]
        public static void Validate()
        {
            var enemies = UnityEngine.Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).OrderBy(e => e.order).ToList();
            var finish = UnityEngine.Object.FindAnyObjectByType<RunManager>().finishTarget;
            var start = UnityEngine.Object.FindAnyObjectByType<PlayerController>().transform.position;
            var problems = new List<string>();
            var report = new StringBuilder("Flickstep level check\n");

            Check(null, new[] { start });
            foreach (Enemy enemy in enemies) Check(enemy, Spots(enemy).Select(EyeAt).ToArray());
            foreach (Enemy enemy in enemies) enemy.figure.SetActive(true);
            Physics.SyncTransforms();

            Debug.Log(report);
            if (problems.Count > 0) throw new Exception("Level check failed:\n" + string.Join("\n", problems));

            void Check(Enemy from, Vector3[] eyes)
            {
                int order = from ? from.order : 0;
                string name = from ? from.name : "Start";
                // Everything up to here has been cleared by the time the player arrives.
                foreach (Enemy enemy in enemies) enemy.figure.SetActive(enemy.order > order);
                Physics.SyncTransforms();

                foreach (Enemy next in RequiredNext(from))
                    foreach (Vector3 eye in eyes)
                        if (!Sees(eye, next, true)) problems.Add($"{name} cannot always see {next.name} and its target");

                if (from == enemies[^1] && !Hits(eyes[0], finish.transform.position, finish.transform))
                    problems.Add($"{name} cannot see the finish");

                var visible = enemies.Where(e => e.order > order && Vector3.Distance(eyes[0], e.transform.position) < e.tuning.enemyRange && eyes.Any(eye => Sees(eye, e, false)))
                    .Select(e => $"{e.order} ({Vector3.Distance(eyes[0], EyeAt(e.transform.position)):0}m)");
                report.AppendLine($"{name} sees {string.Join(", ", visible)}");
            }

            IEnumerable<Enemy> RequiredNext(Enemy from)
            {
                int order = from ? from.order : 0;
                foreach (var (start, end) in LevelBuilder.Shortcuts)
                    if (start == order) yield return enemies.First(e => e.order == end);
                // From a long shot, only the shortcut itself has to be visible.
                if (from && IsLongShot(from)) yield break;
                Enemy next = enemies.FirstOrDefault(e => e.order > order && !IsLongShot(e));
                if (next) yield return next;
            }
        }

        static Vector3 EyeAt(Vector3 feet) => feet + Vector3.up * Enemy.HeadHeight;

        static IEnumerable<Vector3> Spots(Enemy enemy)
        {
            Vector3 home = enemy.transform.position;
            if (enemy.strafeDistance <= 0f) return new[] { home };
            return new[] { -1f, -0.5f, 0f, 0.5f, 1f }.Select(t => home + enemy.transform.right * (t * enemy.strafeDistance));
        }

        /// <summary>True if the enemy can be hit from the eye wherever it has strafed to.</summary>
        static bool Sees(Vector3 eye, Enemy enemy, bool includeTarget)
        {
            Vector3 home = enemy.transform.position;
            bool sees = true;
            foreach (Vector3 spot in Spots(enemy).ToArray())
            {
                enemy.transform.position = spot;
                Physics.SyncTransforms();
                sees &= Hits(eye, enemy.head.position, enemy.transform);
                if (!includeTarget) continue;

                Vector3 point = enemy.GetTargetPoint(eye, out _);
                enemy.figure.SetActive(false);
                Physics.SyncTransforms();
                sees &= !Physics.Linecast(eye, point);
                enemy.figure.SetActive(true);
            }
            enemy.transform.position = home;
            Physics.SyncTransforms();
            return sees;
        }

        static bool Hits(Vector3 eye, Vector3 point, Transform expected) =>
            Physics.Raycast(eye, point - eye, out RaycastHit hit, 500f) && hit.transform.IsChildOf(expected);
    }
}
