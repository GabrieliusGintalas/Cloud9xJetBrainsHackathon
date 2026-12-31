using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Generates the prefab, materials and level scene from the layout below.
    /// Rebuilding overwrites the scene, prefab and materials, but never the tuning asset.
    /// </summary>
    public static class LevelBuilder
    {
        const string ScenePath = "Assets/Scenes/Flickstep.unity";
        const string TuningPath = "Assets/GameTuning.asset";
        const string LookPath = "Assets/Settings/FlickstepLook.asset";
        const int TargetSeed = 2027;

        static GameTuning tuning;
        static GameObject enemyPrefab;
        static Transform world, decor, enemyRoot;
        static List<Enemy> enemies;

        [MenuItem("Flickstep/Rebuild Level")]
        static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild level?",
                    "This overwrites the Flickstep scene, enemy prefab and materials, including any changes made by hand. GameTuning is kept.",
                    "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Also the batch mode entry point.</summary>
        public static void Build()
        {
            foreach (string folder in new[] { "Scenes", "Prefabs", "Materials" })
                Directory.CreateDirectory($"Assets/{folder}");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            enemies = new List<Enemy>();
            Art.CreateMaterials();
            tuning = AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<GameTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            Art.CreateShardMaterial(tuning);
            enemyPrefab = CreateEnemyPrefab();

            world = new GameObject("World").transform;
            decor = new GameObject("Decor").transform;
            enemyRoot = new GameObject("Enemies").transform;
            BuildRooftop();
            BuildServerStacks();
            BuildSkybridge();
            BuildStormGap();
            BuildControlDeck();
            BuildRelayTowers();
            GameObject finish = BuildMainStage();
            AssignTargetPositions();
            BuildBackdrop();
            BuildLighting();
            BuildPlayer(finish);

            LevelValidator.Validate();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- Layout
        // Z is forward from the start, Y is the height of the platform top.
        // The route always moves forward in easy bends. Every bend goes around a blocker, so each spot shows the next
        // enemy and nothing after it. Orders go up in tens. A runner's order sits just after the spot its shortcut starts from.

        static void BuildRooftop()
        {
            Platform("Rooftop", 0f, 0f, 14f, 15.5f, 42f);
            Stander(10, 0f, 0f, 9f);
            Stander(20, -4.5f, 0f, 18f);
            Stander(30, 3f, 0f, 28f);
            Panel("Rooftop panel 1", -3.4f, -2.6f, 0f, 2.6f, 9.7f, 12.7f);
            Panel("Rooftop panel 2", -0.3f, 2.7f, 0f, 3.8f, 12.1f, 12.9f);
            Wall("Rooftop gantry", -7.2f, -1f, 3.2f, 5.6f, 16.2f, 16.8f);
            Panel("Rooftop gantry leg 1", -7.2f, -6.9f, 0f, 3.2f, 16.3f, 16.7f);
            Panel("Rooftop gantry leg 2", -1.3f, -1f, 0f, 3.2f, 16.3f, 16.7f);
            Window("Rooftop gate left", -18f, 3.7f, 0f, 13f, 34f, 35f, -13.6f, -5.4f, 5.4f, 10.4f);
            Wall("Rooftop gate right", 7.2f, 18f, 0f, 13f, 34f, 35f);
            Wall("Rooftop gate top", 3.4f, 7.2f, 7f, 13f, 34f, 35f, false);
            HudBuilder.Sign(decor, new Vector3(9.8f, 7.6f, 33.9f), 1, 5.5f);
            Banner(14.8f, 7.6f, 34f, 5f);
            Model("AirCon", -6.4f, 0f, 3f, 90f);
            Model("AirCon", 6.4f, 0f, 22f, -90f);
            Model("WaterTank", -5.9f, 0f, 10f, 0f);
            Model("Dish", 6.2f, 0f, 2.5f, 200f);
            Model("Antenna", 6.9f, 0f, 7f, 30f);

            // Shortcut: over the gate and down onto the server stacks.
            Runner(25, 60, -12f, 8f, 42f, 0f, 0.15f);
        }

        static void BuildServerStacks()
        {
            Platform("Ledge 1", 1f, 3f, 46.5f, 17f, 11f);
            Platform("Ledge 2", 0f, 7f, 55.5f, 14f, 6f);
            Platform("Ledge 3", 1.5f, 10f, 66.5f, 17f, 11f);
            Stander(40, 7f, 3f, 43f);
            Stander(50, 0f, 7f, 55f);
            Stander(60, 5.5f, 10f, 65f);
            Panel("Stacks panel 1", 6.1f, 6.9f, 7f, 9.7f, 52.7f, 55.7f);
            Panel("Stacks panel 2", 7.6f, 8.4f, 10f, 16.9f, 61.4f, 65.4f);
            Rack("Rack 1", -6.6f, 5.4f, 10f, 17.7f, 67.1f, 67.9f);
            Wall("Stacks wall", 10.1f, 10.9f, -20f, 12.8f, 56.2f, 66.2f);
            HudBuilder.Sign(decor, new Vector3(-1f, 14f, 67f), 2, 4f);
            Column(-5f, 1.5f, 47f);
            Column(7f, 1.5f, 47f);
            Column(0f, 5.5f, 55.5f);
            Column(1.5f, 8.5f, 66.5f, 3f);
        }

        static void BuildSkybridge()
        {
            Platform("Bridge", 26f, 10f, 72f, 26f, 16f);
            Strafer(70, 17f, 10f, 71.5f, 90f, 0f);
            Strafer(80, 28f, 10f, 68.5f, 90f, 0.35f);
            Window("Bridge wall", -20f, 29.6f, -2f, 25f, 81f, 83f, 7f, 14.8f, 12.4f, 16.6f);
            Wall("Bridge wall right", 38.6f, 48f, -2f, 25f, 81f, 83f);
            Platform("Bridge exit", 36f, 10f, 87.5f, 8f, 5f);
            Strafer(90, 36f, 10f, 87.5f, 0f, 0.6f);
            Wall("Bridge back", 13.4f, 25.4f, -20f, 15f, 61.1f, 61.9f);
            Panel("Bridge panel", 24.9f, 29.9f, 10f, 13.1f, 78.1f, 78.9f);
            Wall("Bridge screen 1", 9.9f, 19.9f, -20f, 17.2f, 96.1f, 96.9f);
            Wall("Bridge screen 2", 18.9f, 22.9f, -20f, 15.9f, 94.6f, 95.4f);
            Wall("Bridge corner", 40.8f, 43.8f, -20f, 12.7f, 88.1f, 88.9f);
            HudBuilder.Sign(decor, new Vector3(22.4f, 18f, 80.9f), 3, 5f);
            Banner(1.5f, 17.5f, 81f, 6f);
            Column(18f, 8.5f, 72f, 2.5f);
            Column(34f, 8.5f, 72f, 2.5f);
            Column(36f, 8.5f, 87.5f, 2.5f);

            // Shortcut: through the window in the bridge wall.
            Runner(65, 90, 14f, 14f, 94f, 0f, 0.4f);
        }

        static void BuildStormGap()
        {
            Step(100, 48f, 9f, 95.5f);
            Step(110, 45f, 8f, 109f);
            Step(120, 54f, 7f, 121f);
            Step(130, 58f, 5f, 134f);
            Wall("Storm wall 1", 41.6f, 42.4f, -20f, 13.2f, 94.6f, 104.6f);
            Wall("Storm wall 2", 50.1f, 58f, -20f, 16f, 109.6f, 110.4f);
            Wall("Storm wall 3", 50.5f, 54.5f, -20f, 9.6f, 124.1f, 124.9f);
            HudBuilder.Sign(decor, new Vector3(54f, 13f, 109.5f), 4, 4f);
            for (int i = 0; i < 5; i++) CloudModel(35f + i * 7f, -6f - i % 2 * 3f, 104f + i * 7f, i * 40f, 0.45f, Art.StormCloud);

            // Shortcut: straight across the gap.
            Runner(95, 130, 30f, 13f, 114f, 0f, 0.7f);
        }

        static void BuildControlDeck()
        {
            Platform("Deck", 36f, 3f, 175.2f, 42f, 42.55f);
            Platform("Podium", 36f, 6f, 183f, 5f, 5f, 3f);
            Stander(140, 47f, 3f, 158f);
            Stander(150, 33f, 3f, 168f);
            Stander(160, 36f, 6f, 183f);
            Panel("Deck panel 1", 41.4f, 44.4f, 3f, 9.1f, 165.1f, 165.9f);
            Panel("Deck panel 2", 24.6f, 34.6f, 3f, 10.5f, 184.1f, 184.9f);
            Panel("Deck panel 3", 32.7f, 44.7f, 3f, 15.2f, 192.1f, 192.9f);
            Wall("Deck front", 14f, 47.6f, -4f, 17f, 150f, 152f);
            Wall("Deck gate side", 53.6f, 66f, -4f, 17f, 150f, 152f);
            Wall("Deck gate top", 47.6f, 53.6f, 9f, 17f, 150f, 152f, false);
            HudBuilder.Sign(decor, new Vector3(29.6f, 7f, 184f), 5, 4.5f);
            Banner(20f, 8f, 150f, 7f);
            Column(24f, 1.5f, 166f, 4f);
            Column(46f, 1.5f, 182f, 4f);
            for (int i = 0; i < 3; i++) Rack($"Console {i + 1}", 53f, 54.6f, 3f, 6.4f, 170f + i * 6f, 171.2f + i * 6f);
            Model("Generator", 52f, 3f, 191f, 0f);
            Model("FloodLight", 54f, 3f, 160f, -110f);
            Model("FloodLight", 18f, 3f, 161f, 110f);

            // Shortcut: high along the edge of the deck.
            Runner(145, 180, 23f, 11f, 181f, 90f, 0.25f);
        }

        static void BuildRelayTowers()
        {
            Tower(28f, 9f, 200f, 5f, 5f);
            Tower(13f, 12f, 209f, 5f, 8f);
            Tower(17f, 17f, 224f, 5f, 5f);
            Stander(170, 28f, 9f, 200f);
            Strafer(180, 13f, 12f, 209f, 90f, 0.5f);
            Stander(190, 17f, 17f, 224f);
            Wall("Relay wall 1", 18.2f, 36.4f, -20f, 23.6f, 210.6f, 211.4f);
            Wall("Relay wall 2", 9.3f, 12.3f, -20f, 20.7f, 229.6f, 230.4f);
            HudBuilder.Sign(decor, new Vector3(24.2f, 18.5f, 210.5f), 6, 4f);
            Model("Dish", 29.7f, 9f, 201.6f, 160f);

            // Shortcut: around the last tower, straight onto the stage.
            Runner(185, 220, 32.5f, 20.5f, 234f, 0f, 0.55f);
        }

        static GameObject BuildMainStage()
        {
            Platform("Stage", 22f, 20f, 272f, 44f, 70f);
            Platform("Stage podium", 20f, 23f, 286f, 6f, 6f, 3f);
            Stander(200, 9f, 20f, 240f);
            Strafer(210, 21f, 20f, 250f, 90f, 0.3f);
            Stander(220, 14f, 20f, 263f);
            Strafer(230, 26f, 20f, 274f, 90f, 0.8f);
            Stander(240, 20f, 23f, 286f);
            Panel("Stage panel 1", 18.6f, 19.4f, 20f, 22.6f, 237f, 240f);
            Panel("Stage panel 2", 10f, 13f, 20f, 22.9f, 248.6f, 249.4f);
            Panel("Stage panel 3", 18.5f, 30.5f, 20f, 26f, 262.1f, 262.9f);
            Panel("Stage panel 4", 12.3f, 15.3f, 20f, 23.7f, 266.1f, 266.9f);
            Column(8f, 18.5f, 256f, 5f);
            Column(36f, 18.5f, 256f, 5f);
            Column(22f, 18.5f, 294f, 6f);

            // The big screen that holds the finish target.
            Wall("Screen frame", -2f, 46f, 20f, 47f, 306.4f, 308f, false);
            Art.Box("Screen", decor, new Vector3(-0.5f, 23f, 306.1f), new Vector3(44.5f, 45.5f, 306.4f), Art.Screen);
            for (int i = 0; i < 4; i++)
            {
                Art.Box($"Screen edge {i + 1}", decor,
                    i < 2 ? new Vector3(-0.5f, i == 0 ? 23f : 45.3f, 305.95f) : new Vector3(i == 2 ? -0.5f : 44.3f, 23f, 305.95f),
                    i < 2 ? new Vector3(44.5f, i == 0 ? 23.2f : 45.5f, 306.1f) : new Vector3(i == 2 ? -0.3f : 44.5f, 45.5f, 306.1f), Art.Trim, false);
            }
            HudBuilder.Sign(decor, new Vector3(22f, 27.6f, 306f), 7, 6.5f);
            Banner(6.5f, 35f, 306.1f, 8.5f);
            Banner(37.5f, 35f, 306.1f, 8.5f);
            foreach (float x in new[] { 3.5f, 40.5f })
            {
                Model("Speaker", x, 20f, 294f, 180f);
                Model("Speaker", x, 23.56f, 294f, 180f);
                for (int i = 0; i < 4; i++) Pylon(x < 20f ? 1.2f : 42.8f, 20f, 246f + i * 14f, 7f);
            }

            var finish = new GameObject("Finish Target");
            finish.transform.position = new Vector3(22f, 38f, 304.7f);
            const float radius = 2.6f;
            Art.Bullseye(finish.transform, radius, Art.TargetRings(tuning));
            finish.AddComponent<SphereCollider>().radius = radius;
            finish.AddComponent<Hitbox>().kind = HitKind.Finish;
            return finish;
        }

        // ---------------------------------------------------------------- Enemies

        static void Step(int order, float x, float y, float z)
        {
            Platform($"Step {order}", x, y, z, 4.5f, 4.5f);
            Column(x, y - 1.5f, z);
            foreach (float corner in new[] { -1.9f, 1.9f })
                Art.Shape("Marker", PrimitiveType.Cube, decor, new Vector3(x + corner, y + 0.12f, z - corner), new Vector3(0.22f, 0.24f, 0.22f), Art.Trim, false).isStatic = true;
            Stander(order, x, y, z);
        }

        /// <summary>
        /// A shortcut enemy: fast, on a narrow rail, with a small target. Hitting it leads straight to
        /// <paramref name="exit"/>, skipping everything in between.
        /// </summary>
        static void Runner(int order, int exit, float x, float y, float z, float facing, float phase)
        {
            const float reach = 3f, length = 8f, width = 1.6f;
            bool sideways = facing == 0f;
            Platform($"Rail {order}", x, y, z, sideways ? length : width, sideways ? width : length, 0.6f);
            Enemy enemy = Place(order, "Runner", x, y, z);
            enemy.transform.rotation = Quaternion.Euler(0f, facing, 0f);
            enemy.strafeDistance = reach;
            enemy.strafeSpeed = 4.5f;
            enemy.strafePhase = phase;
            enemy.exitOrder = exit;
            enemy.targetSize = 0.6f;
        }

        static void Stander(int order, float x, float y, float z) => Place(order, "Stander", x, y, z);

        static void Strafer(int order, float x, float y, float z, float facing, float phase)
        {
            Enemy enemy = Place(order, "Strafer", x, y, z);
            enemy.transform.rotation = Quaternion.Euler(0f, facing, 0f);
            enemy.strafeDistance = 2f;
            enemy.strafePhase = phase;
        }

        static Enemy Place(int order, string kind, float x, float y, float z)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, enemyRoot);
            instance.name = $"{order:000} {kind}";
            instance.transform.position = new Vector3(x, y, z);
            var enemy = instance.GetComponent<Enemy>();
            enemy.order = order;
            enemy.pose.phase = order * 0.37f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.pose);
            enemies.Add(enemy);
            return enemy;
        }

        /// <summary>One fixed seed, equal odds, never three in a row.</summary>
        static void AssignTargetPositions()
        {
            enemies.Sort((a, b) => a.order.CompareTo(b.order));
            var random = new System.Random(TargetSeed);
            for (int i = 0; i < enemies.Count; i++)
            {
                TargetPosition pick;
                do pick = (TargetPosition)random.Next(5);
                while (i >= 2 && enemies[i - 1].targetPosition == pick && enemies[i - 2].targetPosition == pick);
                enemies[i].targetPosition = pick;
                // Without this, edits to a prefab instance made from script are not saved.
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemies[i]);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemies[i].transform);
            }
        }

        static GameObject CreateEnemyPrefab()
        {
            var root = new GameObject("Enemy");
            var enemy = root.AddComponent<Enemy>();
            enemy.tuning = tuning;
            enemy.skinMaterial = Art.Enemy;
            enemy.flashMaterial = Art.Flash;
            enemy.passedMaterial = Art.EnemyPassed;
            enemy.figure = Art.Figure(root.transform, Art.Enemy, out enemy.pose);
            enemy.skins = enemy.figure.GetComponentsInChildren<Renderer>(true);

            var body = new GameObject("Body");
            body.transform.SetParent(enemy.figure.transform, false);
            var torso = body.AddComponent<BoxCollider>();
            torso.center = new Vector3(0f, 0.85f, 0f);
            torso.size = new Vector3(0.66f, 1.7f, 0.42f);
            AddHitbox(body, HitKind.Body, enemy);

            // Rides on the head bone, and is a little larger than the head looks.
            var head = new GameObject("Head Hitbox");
            head.transform.position = new Vector3(0f, Enemy.HeadHeight, 0.01f);
            head.transform.SetParent(enemy.pose.bones[(int)EnemyPose.Bone.Head], true);
            head.AddComponent<SphereCollider>().radius = 0.24f / head.transform.lossyScale.x * head.transform.localScale.x;
            AddHitbox(head, HitKind.Head, enemy);
            enemy.head = head.transform;
            enemy.hitColliders = new Collider[] { torso, head.GetComponent<Collider>() };

            enemy.targetPivot = new GameObject("Target Points").transform;
            enemy.targetPivot.SetParent(root.transform, false);
            // Close to the head, but always far enough to need a flick off it.
            const float high = Enemy.HeadHeight;
            Vector2[] points = { new(0f, high + 0.68f), new(0.52f, high + 0.46f), new(-0.52f, high + 0.46f), new(0.66f, high - 0.34f), new(-0.66f, high - 0.34f) };
            enemy.targetPoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Transform point = new GameObject($"{i + 1} {(TargetPosition)i}").transform;
                point.SetParent(enemy.targetPivot, false);
                point.localPosition = points[i];
                enemy.targetPoints[i] = point;
            }

            var target = new GameObject("Target");
            target.transform.SetParent(root.transform, false);
            target.AddComponent<SphereCollider>().radius = enemy.targetRadius;
            AddHitbox(target, HitKind.Target, enemy);
            enemy.target = target.transform;
            enemy.targetVisual = new GameObject("Bullseye").transform;
            enemy.targetVisual.SetParent(target.transform, false);
            Art.Bullseye(enemy.targetVisual, enemy.targetRadius, Art.TargetRings(tuning));
            enemy.cracks = new GameObject("Cracks");
            enemy.cracks.transform.SetParent(enemy.targetVisual, false);
            foreach ((float angle, float length) in new[] { (12f, 0.9f), (75f, 0.55f), (128f, 0.92f), (196f, 0.7f), (247f, 0.9f), (318f, 0.55f) })
            {
                // The gray step stands out from the white one, so a crack that crosses both needs two parts.
                Crack(angle, tuning.bullseyeSize, tuning.cleanSize, 0.05f);
                if (length > tuning.cleanSize) Crack(angle, tuning.cleanSize, length, 0.18f);
            }
            Art.NoShadows(enemy.cracks);
            enemy.cracks.SetActive(false);
            target.SetActive(false);

            void Crack(float angle, float from, float to, float face)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, angle);
                Vector3 middle = turn * Vector3.right * ((from + to) / 2f) + Vector3.forward * face;
                Transform line = Art.Shape("Crack", PrimitiveType.Cube, enemy.cracks.transform, middle * enemy.targetRadius,
                    new Vector3(to - from, 0.075f, 0.02f) * enemy.targetRadius, Art.TargetInk, false).transform;
                line.localRotation = turn;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Enemy.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void AddHitbox(GameObject part, HitKind kind, Enemy enemy)
        {
            var box = part.AddComponent<Hitbox>();
            box.kind = kind;
            box.enemy = enemy;
        }

        // ---------------------------------------------------------------- Building blocks

        static void Platform(string name, float x, float top, float z, float width, float depth, float thickness = 1.5f)
        {
            const float cap = 0.12f;
            var min = new Vector3(x - width / 2f, top - thickness, z - depth / 2f);
            var max = new Vector3(x + width / 2f, top, z + depth / 2f);
            Art.Box(name, world, min, new Vector3(max.x, top - cap, max.z), Art.Slab);
            Art.Box(name + " top", world, new Vector3(min.x, top - cap, min.z), max, Art.Top);
            var lip = new Vector3(0.04f, 0f, 0.04f);
            Art.Box(name + " trim", world, new Vector3(min.x, top - cap - 0.14f, min.z) - lip, new Vector3(max.x, top - cap - 0.05f, max.z) + lip, Art.Trim, false);
        }

        static void Wall(string name, float x0, float x1, float y0, float y1, float z0, float z1, bool trim = true)
        {
            Art.Box(name, world, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), Art.Wall);
            if (!trim) return;
            Art.Box(name + " cap", world, new Vector3(x0 - 0.08f, y1, z0 - 0.08f), new Vector3(x1 + 0.08f, y1 + 0.35f, z1 + 0.08f), Art.Slab);
            Art.Box(name + " trim", world, new Vector3(x0 - 0.04f, y1 - 0.45f, z0 - 0.04f), new Vector3(x1 + 0.04f, y1 - 0.3f, z1 + 0.04f), Art.Trim, false);
        }

        /// <summary>A free-standing blocker, the kind that hides an enemy further along.</summary>
        static void Panel(string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Art.Box(name, world, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), Art.Wall);
            Art.Box(name + " foot", world, new Vector3(x0 - 0.1f, y0, z0 - 0.1f), new Vector3(x1 + 0.1f, y0 + 0.25f, z1 + 0.1f), Art.Slab, false);
            Art.Box(name + " trim", world, new Vector3(x0 - 0.03f, y1 - 0.12f, z0 - 0.03f), new Vector3(x1 + 0.03f, y1 + 0.02f, z1 + 0.03f), Art.Trim, false);
        }

        /// <summary>A wall with a glowing opening. Every window looks out on a shortcut.</summary>
        static void Window(string name, float x0, float x1, float y0, float y1, float z0, float z1, float left, float right, float bottom, float top)
        {
            Art.Box(name + " left", world, new Vector3(x0, y0, z0), new Vector3(left, y1, z1), Art.Wall);
            Art.Box(name + " right", world, new Vector3(right, y0, z0), new Vector3(x1, y1, z1), Art.Wall);
            Art.Box(name + " below", world, new Vector3(left, y0, z0), new Vector3(right, bottom, z1), Art.Wall);
            Art.Box(name + " above", world, new Vector3(left, top, z0), new Vector3(right, y1, z1), Art.Wall);
            Art.Box(name + " cap", world, new Vector3(x0 - 0.08f, y1, z0 - 0.08f), new Vector3(x1 + 0.08f, y1 + 0.35f, z1 + 0.08f), Art.Slab);
            const float edge = 0.14f, front = 0.06f;
            Art.Box("Window edge", decor, new Vector3(left - edge, bottom - edge, z0 - front), new Vector3(right + edge, bottom, z0), Art.Trim, false);
            Art.Box("Window edge", decor, new Vector3(left - edge, top, z0 - front), new Vector3(right + edge, top + edge, z0), Art.Trim, false);
            Art.Box("Window edge", decor, new Vector3(left - edge, bottom, z0 - front), new Vector3(left, top, z0), Art.Trim, false);
            Art.Box("Window edge", decor, new Vector3(right, bottom, z0 - front), new Vector3(right + edge, top, z0), Art.Trim, false);
        }

        /// <summary>The Cloud9 logo on a plain board, with the clear space its guidelines ask for. <paramref name="z"/> is the wall's face.</summary>
        static void Banner(float x, float y, float z, float width)
        {
            const float depth = 0.12f, frame = 0.12f;
            float half = width / 2f;
            Art.Box("Banner frame", decor, new Vector3(x - half - frame, y - half - frame, z - depth), new Vector3(x + half + frame, y + half + frame, z), Art.Slab, false);
            Art.Box("Banner", decor, new Vector3(x - half, y - half, z - depth - 0.02f), new Vector3(x + half, y + half, z - depth), Art.Banner, false);
            HudBuilder.Logo(decor, new Vector3(x, y, z - depth - 0.05f), width * 0.6f);
        }

        /// <summary>A server rack wall with rows of small lights on the side facing the start.</summary>
        static void Rack(string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Art.Box(name, world, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), Art.Slab);
            var random = new System.Random(name.Length * 31 + name[^1]);
            for (float x = x0 + 0.15f; x + 1.1f <= x1 + 0.01f; x += 1.25f)
                for (float y = y0 + 0.35f; y < y1 - 0.4f; y += 0.55f)
                {
                    Art.Box("Unit", decor, new Vector3(x, y, z0 - 0.05f), new Vector3(x + 1.05f, y + 0.4f, z0), Art.Prop, false);
                    float light = x + 0.08f + (float)random.NextDouble() * 0.5f;
                    Art.Box("Light", decor, new Vector3(light, y + 0.15f, z0 - 0.07f), new Vector3(light + 0.35f, y + 0.23f, z0 - 0.05f), random.Next(4) == 0 ? Art.Glow : Art.Trim, false);
                }
        }

        /// <summary>A support that disappears into the clouds below.</summary>
        static void Column(float x, float top, float z, float width = 1.4f)
        {
            float half = width / 2f;
            Art.Box("Column", world, new Vector3(x - half, top - 60f, z - half), new Vector3(x + half, top, z + half), Art.Slab);
        }

        static void Tower(float x, float top, float z, float width, float depth)
        {
            Platform($"Tower {top}", x, top, z, width, depth);
            Column(x, top - 1.5f, z, 2.2f);
        }

        static void Pylon(float x, float y, float z, float height)
        {
            Art.Box("Pylon", decor, new Vector3(x - 0.3f, y, z - 0.3f), new Vector3(x + 0.3f, y + height, z + 0.3f), Art.Slab);
            Art.Box("Pylon light", decor, new Vector3(x - 0.08f, y + 0.4f, z - 0.36f), new Vector3(x + 0.08f, y + height - 0.4f, z - 0.3f), Art.Trim, false);
        }

        static void LampPost(float x, float y, float z)
        {
            Art.Box("Lamp post", decor, new Vector3(x - 0.08f, y, z - 0.08f), new Vector3(x + 0.08f, y + 4.6f, z + 0.08f), Art.Slab);
            Art.Box("Lamp", decor, new Vector3(x - 0.12f, y + 4.5f, z - 0.1f), new Vector3(x + 0.12f, y + 4.62f, z + 1.2f), Art.Glow, false);
        }

        static void Rail(float x0, float x1, float y, float z0, float z1)
        {
            Art.Box("Rail", decor, new Vector3(x0, y, z0), new Vector3(x1, y + 0.7f, z1), Art.Slab);
            Art.Box("Rail light", decor, new Vector3(x0, y + 0.7f, z0), new Vector3(x1, y + 0.76f, z1), Art.Trim, false);
        }

        static void Model(string name, float x, float y, float z, float yaw) => Art.PropModel(name, decor, new Vector3(x, y, z), yaw);

        // ---------------------------------------------------------------- Backdrop

        static void CloudModel(float x, float y, float z, float yaw, float scale, Material material)
        {
            int kind = Mathf.Abs(Mathf.RoundToInt(x * 7f + z * 3f)) % 3 + 1;
            GameObject cloud = Art.Model($"Cloud{kind}", decor, material);
            cloud.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            cloud.transform.localScale = Vector3.one * scale;
            Art.NoShadows(cloud);
            foreach (Transform part in cloud.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
        }

        /// <summary>Clouds and a distant skyline. All of it stays well clear of the route.</summary>
        static void BuildBackdrop()
        {
            var random = new System.Random(9);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            // A cloud floor below everything.
            for (int row = 0; row < 11; row++)
                for (int column = 0; column < 7; column++)
                    CloudModel(-130f + column * 50f + Range(-14f, 14f), Range(-40f, -26f), -70f + row * 45f + Range(-14f, 14f), Range(0f, 360f), Range(1f, 1.7f), Art.Cloud);

            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                CloudModel(20f + side * Range(110f, 230f), Range(5f, 75f), Range(-60f, 420f), Range(0f, 360f), Range(0.7f, 1.6f), Art.Cloud);
            }

            for (int i = 0; i < 44; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                bool ahead = i % 5 == 0;
                float x = ahead ? Range(-160f, 200f) : 20f + side * Range(95f, 220f);
                float z = ahead ? Range(390f, 460f) : Range(-60f, 400f);
                float width = Range(9f, 20f), top = Range(-8f, 42f);
                var min = new Vector3(x - width / 2f, -60f, z - width / 2f);
                var max = new Vector3(x + width / 2f, top, z + width / 2f);
                Art.NoShadows(Art.Box("Skyline", decor, min, max, Art.Skyline, false));
                float line = top - Range(1.5f, 6f);
                Art.NoShadows(Art.Box("Skyline light", decor, new Vector3(min.x - 0.1f, line, min.z - 0.1f), new Vector3(max.x + 0.1f, line + 0.5f, max.z + 0.1f), Art.Trim, false));
            }
        }

        static void BuildLighting()
        {
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.transform.rotation = Quaternion.Euler(48f, 28f, 0f);
            moon.color = Art.Hex("E4F2FF");
            moon.intensity = 1.05f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            RenderSettings.sun = moon;
            Material sky = Art.MaterialAsset("Sky", "Flickstep/Sky Gradient");
            sky.SetColor("_Top", Art.Hex("050B1F"));
            sky.SetColor("_Middle", Art.Hex("0B3A78"));
            sky.SetColor("_Horizon", Art.Hex("2FA4E0"));
            sky.SetColor("_Bottom", Art.Hex("0A3468"));
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Art.Hex("5C7596");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Art.Hex("2C7DB8");
            RenderSettings.fogStartDistance = 110f;
            RenderSettings.fogEndDistance = 520f;

            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
            if (look == null)
            {
                look = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(look, LookPath);
                Bloom bloom = look.Add<Bloom>();
                bloom.threshold.Override(1f);
                bloom.intensity.Override(0.7f);
                bloom.scatter.Override(0.6f);
                Vignette vignette = look.Add<Vignette>();
                vignette.intensity.Override(0.18f);
                foreach (VolumeComponent part in look.components)
                {
                    part.name = part.GetType().Name;
                    AssetDatabase.AddObjectToAsset(part, look);
                }
                EditorUtility.SetDirty(look);
            }
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.sharedProfile = look;
        }

        // ---------------------------------------------------------------- Player

        static void BuildPlayer(GameObject finish)
        {
            var cameraObject = new GameObject("Player") { tag = "MainCamera" };
            cameraObject.transform.position = Vector3.up * Enemy.HeadHeight;
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 700f;
            camera.fieldOfView = tuning.fieldOfView;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.renderPostProcessing = true;

            var player = cameraObject.AddComponent<PlayerController>();
            var run = new GameObject("Run Manager").AddComponent<RunManager>();
            player.tuning = tuning;
            player.run = run;
            player.speedLines = SpeedLines(cameraObject.transform);
            run.player = player;
            run.finishTarget = finish;
            run.sounds = run.gameObject.AddComponent<GameAudio>();
            run.effects = run.gameObject.AddComponent<HitEffects>();
            run.effects.shards = Art.Particles("Shards", run.transform, Art.Enemy, 1.6f, Art.CubeMesh);
            run.effects.sparks = Art.Particles("Sparks", run.transform, Art.Flash, 0.8f, Art.CubeMesh);
            run.effects.targetShards = Art.TargetShards;
            run.effects.smashes = new TargetSmash[3];
            for (int i = 0; i < run.effects.smashes.Length; i++)
            {
                run.effects.smashes[i] = new GameObject($"Target Smash {i + 1}").AddComponent<TargetSmash>();
                run.effects.smashes[i].transform.SetParent(run.transform, false);
                Art.NoShadows(run.effects.smashes[i].gameObject);
            }
            run.ghost = BuildGhost(run);
            player.weapon = BuildWeapon(player);
            HudBuilder.Build(run, player);
        }

        static ParticleSystem SpeedLines(Transform camera)
        {
            ParticleSystem lines = Art.Particles("Speed Lines", camera, Art.Tracer, 0f, null);
            var main = lines.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(-60f, -90f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startRotation3D = false;
            // A ring ahead of the camera, streaming back past it and leaving the middle clear.
            lines.transform.localPosition = Vector3.forward * 14f;
            var shape = lines.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.angle = 0f;
            shape.radius = 6f;
            shape.radiusThickness = 0.5f;
            shape.length = 6f;
            var renderer = lines.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1f;
            return lines;
        }

        static Weapon BuildWeapon(PlayerController player)
        {
            var holder = new GameObject("Weapon");
            holder.transform.SetParent(player.transform, false);
            holder.transform.localPosition = new Vector3(0.235f, -0.235f, 0.48f);
            holder.transform.localScale = Vector3.one * 1.12f;
            holder.transform.localRotation = Quaternion.Euler(-1f, -4f, 0f);
            var weapon = holder.AddComponent<Weapon>();
            weapon.player = player;

            var model = new GameObject("Model");
            model.transform.SetParent(holder.transform, false);
            weapon.model = model.transform;
            weapon.slide = Art.Model("Pistol", model.transform).GetComponentsInChildren<Transform>().First(part => part.name == "Slide");

            weapon.muzzle = Point("Muzzle", new Vector3(0f, 0.074f, 0.255f));
            weapon.ejectionPort = Point("Ejection Port", new Vector3(0.026f, 0.09f, 0.086f));
            weapon.flash = Point("Flash", new Vector3(0f, 0.074f, 0.295f));
            for (int i = 0; i < 4; i++)
            {
                Transform petal = Art.Shape($"Petal {i + 1}", PrimitiveType.Cube, weapon.flash, Vector3.zero, new Vector3(i % 2 == 0 ? 0.15f : 0.08f, 0.009f, 0.009f), Art.Flash, false).transform;
                petal.localRotation = Quaternion.Euler(0f, 0f, 45f * i);
            }
            Art.Shape("Core", PrimitiveType.Sphere, weapon.flash, Vector3.zero, Vector3.one * 0.055f, Art.Flash, false);
            Art.NoShadows(model);

            weapon.tracer = new GameObject("Tracer").AddComponent<LineRenderer>();
            weapon.tracer.transform.SetParent(holder.transform, false);
            weapon.tracer.useWorldSpace = true;
            weapon.tracer.sharedMaterial = Art.Tracer;
            weapon.tracer.shadowCastingMode = ShadowCastingMode.Off;
            weapon.tracer.enabled = false;

            weapon.casings = Art.Particles("Casings", holder.transform, Art.Top, 1.2f, Art.CubeMesh);
            var casing = weapon.casings.main;
            casing.startLifetime = 0.5f;
            casing.startSize3D = true;
            casing.startSizeX = casing.startSizeY = 0.008f;
            casing.startSizeZ = 0.022f;
            return weapon;

            Transform Point(string name, Vector3 position)
            {
                Transform point = new GameObject(name).transform;
                point.SetParent(model.transform, false);
                point.localPosition = position;
                return point;
            }
        }

        static Ghost BuildGhost(RunManager run)
        {
            var ghost = new GameObject("Ghost").AddComponent<Ghost>();
            ghost.run = run;
            // No colliders: the ghost must never block a shot.
            ghost.figure = Art.Figure(ghost.transform, Art.Ghost, out _);
            Art.NoShadows(ghost.figure);
            ghost.figure.SetActive(false);

            var trail = new GameObject("Trail");
            trail.transform.SetParent(ghost.transform, false);
            trail.transform.localPosition = Vector3.up * 1.2f;
            ghost.trail = trail.AddComponent<TrailRenderer>();
            ghost.trail.sharedMaterial = Art.Ghost;
            ghost.trail.time = 0.6f;
            ghost.trail.widthCurve = AnimationCurve.Linear(0f, 0.35f, 1f, 0f);
            ghost.trail.minVertexDistance = 0.3f;
            ghost.trail.shadowCastingMode = ShadowCastingMode.Off;
            ghost.trail.emitting = false;
            return ghost;
        }
    }
}
