using System.Collections.Generic;
using System.IO;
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

        /// <summary>Optional routes, as pairs of enemy orders. The main route uses the tens.</summary>
        public static readonly (int from, int to)[] Shortcuts = { (140, 145), (145, 205), (205, 210), (240, 245), (245, 300) };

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
            Art.CreateShardMaterials(tuning.bullseyeSize);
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
        // Walls hide later heads, so whole sections cannot be skipped by accident.
        // Orders go up in tens to leave room for the long shots in between.

        static void BuildRooftop()
        {
            Platform("Rooftop", 0f, 0f, 14f, 15.5f, 42f);
            Stander(10, 0f, 0f, 8f);
            Stander(20, 0f, 0f, 16f);
            Stander(30, 0f, 0f, 24f);
            Stander(40, 4f, 0f, 31f);
            Wall("Rooftop block", 2f, 5f, 0f, 4f, 20f, 22f);
            Wall("Rooftop gate left", -7f, 1.6f, 0f, 13f, 34f, 35f);
            Wall("Rooftop gate right", 5.6f, 20f, 0f, 13f, 34f, 35f);
            Wall("Rooftop gate top", 1.6f, 5.6f, 4.3f, 13f, 34f, 35f, false);
            HudBuilder.Sign(decor, new Vector3(-2.7f, 7.6f, 33.9f), "01", "ROOFTOP", 6f);

            AirCon(-5.6f, 0f, 3f, 90f);
            AirCon(-5.6f, 0f, 10f, 90f);
            AirCon(5.8f, 0f, 13f, -90f);
            Prop("Props/SM_Prop_WaterTank_01", -5.4f, 0f, 19f, 90f, 1.2f, new Vector3(1.84f, 4.18f, 2.24f));
            Prop("Props/SM_Prop_Satellite_Dish_01", 5.8f, 0f, 5f, 200f, 1.6f, new Vector3(1.21f, 1.54f, 0.98f));
            Prop("Props/SM_Prop_Aerial_01", -6f, 0f, 27f, 30f, 2f, new Vector3(0.3f, 1.97f, 0.3f));
        }

        static void BuildServerStacks()
        {
            Platform("Ledge 1", -1.5f, 3f, 45f, 19f, 8f);
            Platform("Ledge 2", -2.5f, 6.5f, 56f, 11f, 5f);
            Platform("Ledge 3", 7.5f, 10f, 66.5f, 13f, 12f);
            Stander(50, 0f, 3f, 42f);
            Stander(60, -8f, 3f, 46f);
            Stander(70, -4f, 6.5f, 55f);
            Stander(80, 4f, 10f, 62f);
            Stander(90, 10f, 10f, 68f);
            Rack("Rack 1", -3f, 8f, 3f, 9.6f, 45f, 46f);
            Rack("Rack 2", -0.2f, 3f, 6.5f, 14f, 56f, 57f);
            Rack("Rack 3", -11f, -9.6f, 3f, 7f, 48f, 48.8f);
            Rack("Rack 4", -8f, -6.6f, 6.5f, 10f, 57.4f, 58.2f);
            HudBuilder.Sign(decor, new Vector3(5.6f, 6.9f, 44.8f), "02", "SERVER STACKS", 3f);
            Column(-7f, 1.5f, 45f);
            Column(5f, 1.5f, 45f);
            Column(-2.5f, 5f, 56f);
            Column(7.5f, 8.5f, 66.5f, 3f);
        }

        static void BuildSkybridge()
        {
            Platform("Bridge east", 27f, 10f, 68f, 24f, 9f);
            Platform("Bridge north", 34.25f, 10f, 82f, 9f, 18f);
            Strafer(100, 20f, 10f, 68f, 90f, 0f);
            Strafer(110, 27f, 10f, 68f, 90f, 0.35f);
            Strafer(120, 34f, 10f, 68f, 90f, 0.7f);
            Strafer(130, 34f, 10f, 80f, 0f, 0.2f);
            Strafer(140, 34f, 10f, 88f, 0f, 0.6f);
            Wall("Bridge wall", -8f, 29f, -2f, 25f, 73.5f, 77f);
            Wall("Bridge side", 39.5f, 40.5f, 9f, 20f, 74f, 90f);
            HudBuilder.Sign(decor, new Vector3(20f, 17.5f, 73.4f), "03", "SKYBRIDGE", 5f);
            Column(18f, 8.5f, 68f, 2.5f);
            Column(34f, 8.5f, 70f, 2.5f);
            Column(34f, 8.5f, 88f, 2.5f);
            for (int i = 0; i < 3; i++) LampPost(18f + i * 8f, 10f, 64f);
            Rail(15.5f, 38.5f, 10f, 63.6f, 63.8f);
        }

        static void BuildStormGap()
        {
            // Safe route: around the outside of the storm wall.
            SafeStep(150, 45f, 9f, 98f);
            SafeStep(160, 52f, 8f, 106f);
            SafeStep(170, 58f, 7f, 115f);
            SafeStep(180, 60f, 6f, 126f);
            SafeStep(190, 54f, 5f, 137f);
            SafeStep(200, 46f, 4f, 146f);
            Wall("Storm wall", 30f, 54f, -20f, 27f, 110f, 134f);
            HudBuilder.Sign(decor, new Vector3(41f, 17.5f, 109.9f), "04", "STORM GAP", 8f);
            for (int i = 0; i < 5; i++) CloudModel(33f + i * 4.5f, 26f + i % 2 * 1.5f, 117f + i * 7 % 13, i * 40f, 0.45f, Art.StormCloud);

            // Shortcut: two long shots past the other side.
            LongShot(145, 24f, 15f, 124f);
            LongShot(205, -2f, 14f, 148f);
        }

        static void BuildControlDeck()
        {
            Platform("Deck", 35f, 3f, 178f, 42f, 44f);
            Platform("Podium", 34f, 6f, 188f, 5f, 5f, 3f);
            Stander(210, 34f, 3f, 160f);
            Stander(220, 24f, 3f, 168f);
            Stander(230, 46f, 3f, 174f);
            Stander(240, 34f, 6f, 188f);
            Wall("Deck screen", 31f, 37f, 3f, 9.5f, 177f, 179f);
            Wall("Deck left", 15f, 16.5f, 3f, 17f, 158f, 198f);
            Wall("Deck front", 22f, 32f, -4f, 17f, 150f, 152f);
            HudBuilder.Sign(decor, new Vector3(34f, 6.9f, 176.9f), "05", "CONTROL DECK", 3.4f);
            Column(24f, 1.5f, 170f, 4f);
            Column(46f, 1.5f, 186f, 4f);
            for (int i = 0; i < 4; i++) Rack($"Console {i + 1}", 17.6f, 19f, 3f, 6.4f, 174f + i * 5f, 175.2f + i * 5f);
            Prop("Props/SM_Prop_Generator_Large_01", 52f, 3f, 186f, 0f, 1.1f, new Vector3(1.95f, 2.18f, 4.29f));
            Prop("Props/SM_Prop_Light_Portable_01", 53f, 3f, 166f, -110f, 1.6f, new Vector3(1f, 2.08f, 0.87f));
            Prop("Props/SM_Prop_Light_Portable_01", 53f, 3f, 197f, -140f, 1.6f, new Vector3(1f, 2.08f, 0.87f));
        }

        static void BuildRelayTowers()
        {
            Tower(24f, 9f, 202f, 5f);
            Tower(11f, 12f, 209f, 8f);
            Tower(-3f, 15f, 206f, 5f);
            Tower(-12f, 18f, 217f, 5f);
            Tower(-3f, 21f, 230f, 8f);
            Stander(250, 24f, 9f, 202f);
            Strafer(260, 11f, 12f, 209f, 0f, 0.5f);
            Stander(270, -3f, 15f, 206f);
            Stander(280, -12f, 18f, 217f);
            Strafer(290, -3f, 21f, 230f, 30f, 0.1f);
            Wall("Relay wall", 4f, 14.5f, 6f, 36f, 214f, 216f);
            HudBuilder.Sign(decor, new Vector3(9.2f, 25f, 213.9f), "06", "RELAY TOWERS", 6f);
            Prop("Props/SM_Prop_Satellite_Dish_01", -4.6f, 15f, 204.4f, 160f, 1.4f, new Vector3(1.21f, 1.54f, 0.98f));
            Prop("Props/SM_Prop_Aerial_01", -13.8f, 18f, 218.6f, 0f, 1.8f, new Vector3(0.3f, 1.97f, 0.3f));

            // Shortcut: one very long shot straight to the stage.
            LongShot(245, 50f, 20f, 228f);
        }

        static GameObject BuildMainStage()
        {
            Platform("Stage", 22f, 20f, 282f, 44f, 64f);
            Platform("Stage podium", 22f, 23f, 288f, 6f, 6f, 3f);
            Stander(300, 14f, 20f, 258f);
            Stander(310, 30f, 20f, 264f);
            Strafer(320, 10f, 20f, 270f, 0f, 0.3f);
            Strafer(330, 34f, 20f, 278f, 0f, 0.8f);
            Stander(340, 22f, 23f, 288f);
            Column(8f, 18.5f, 270f, 5f);
            Column(36f, 18.5f, 270f, 5f);
            Column(22f, 18.5f, 300f, 6f);

            // The big screen that holds the finish target.
            Wall("Screen frame", -2f, 46f, 20f, 47f, 312.4f, 314f, false);
            Art.Box("Screen", decor, new Vector3(-0.5f, 23f, 312.1f), new Vector3(44.5f, 45.5f, 312.4f), Art.Screen);
            for (int i = 0; i < 4; i++)
            {
                Art.Box($"Screen edge {i + 1}", decor,
                    i < 2 ? new Vector3(-0.5f, i == 0 ? 23f : 45.3f, 311.95f) : new Vector3(i == 2 ? -0.5f : 44.3f, 23f, 311.95f),
                    i < 2 ? new Vector3(44.5f, i == 0 ? 23.2f : 45.5f, 312.1f) : new Vector3(i == 2 ? -0.3f : 44.5f, 45.5f, 312.1f), Art.Trim, false);
            }
            HudBuilder.Sign(decor, new Vector3(22f, 27.6f, 312f), "07", "MAIN STAGE", 6.5f);
            foreach (float x in new[] { 3.5f, 40.5f })
            {
                Prop("Props/SM_Prop_Stereo_Speaker_Large_01", x, 20f, 300f, 180f, 5f, new Vector3(0.42f, 0.72f, 0.49f));
                Prop("Props/SM_Prop_Stereo_Speaker_Large_01", x, 23.6f, 300f, 180f, 5f, new Vector3(0.42f, 0.72f, 0.49f));
                for (int i = 0; i < 4; i++) Pylon(x < 20f ? 1.2f : 42.8f, 20f, 256f + i * 13f, 7f);
            }

            var finish = new GameObject("Finish Target");
            finish.transform.position = new Vector3(22f, 38f, 311f);
            const float radius = 2.6f;
            Art.Bullseye(finish.transform, radius, (1f, Art.TargetPaper), (0.86f, Art.TargetInk), (0.72f, Art.TargetPaper), (0.36f, Art.TargetInk));
            finish.AddComponent<SphereCollider>().radius = radius;
            finish.AddComponent<Hitbox>().kind = HitKind.Finish;
            return finish;
        }

        // ---------------------------------------------------------------- Enemies

        static void SafeStep(int order, float x, float y, float z)
        {
            Platform($"Step {order}", x, y, z, 4.5f, 4.5f);
            Column(x, y - 1.5f, z);
            foreach (float corner in new[] { -1.9f, 1.9f })
                Art.Shape("Marker", PrimitiveType.Cube, decor, new Vector3(x + corner, y + 0.12f, z - corner), new Vector3(0.22f, 0.24f, 0.22f), Art.Trim, false).isStatic = true;
            Stander(order, x, y, z);
        }

        static void LongShot(int order, float x, float y, float z)
        {
            Platform($"Long shot {order}", x, y, z, 1.8f, 1.8f, 0.6f);
            Place(order, "Long shot", x, y, z);
        }

        static void Stander(int order, float x, float y, float z) => Place(order, "Stander", x, y, z);

        static void Strafer(int order, float x, float y, float z, float facing, float phase)
        {
            Enemy enemy = Place(order, "Strafer", x, y, z);
            enemy.transform.rotation = Quaternion.Euler(0f, facing, 0f);
            enemy.strafeDistance = 2.5f;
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
            enemy.figure = Art.Figure(root.transform, Art.Enemy, out enemy.pose);
            enemy.skins = enemy.figure.GetComponentsInChildren<Renderer>(true);

            var body = new GameObject("Body");
            body.transform.SetParent(enemy.figure.transform, false);
            var torso = body.AddComponent<BoxCollider>();
            torso.center = new Vector3(0f, 0.74f, 0f);
            torso.size = new Vector3(0.62f, 1.48f, 0.4f);
            AddHitbox(body, HitKind.Body, enemy);

            // Rides on the head bone, and is a little larger than the head looks.
            var head = new GameObject("Head Hitbox");
            head.transform.position = new Vector3(0f, Enemy.HeadHeight, 0.01f);
            head.transform.SetParent(enemy.pose.bones[(int)EnemyPose.Bone.Head], true);
            head.AddComponent<SphereCollider>().radius = 0.25f / head.transform.lossyScale.x * head.transform.localScale.x;
            AddHitbox(head, HitKind.Head, enemy);
            enemy.head = head.transform;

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
            Art.Bullseye(enemy.targetVisual, enemy.targetRadius,
                (1f, Art.TargetInk), (0.9f, Art.TargetPaper), (0.62f, Art.TargetInk), (0.54f, Art.TargetPaper), (tuning.bullseyeSize, Art.TargetCyan));
            target.SetActive(false);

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

        static void Tower(float x, float top, float z, float width)
        {
            Platform($"Tower {top}", x, top, z, width, 5f);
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

        static void AirCon(float x, float y, float z, float yaw) =>
            Art.PropModel(Art.Generic + "Props/SM_Gen_Prop_Aircon_Roof_03", decor, new Vector3(x, y, z), yaw, 1.7f, new Vector3(1f, 1.05f, 1f));

        static void Prop(string path, float x, float y, float z, float yaw, float scale, Vector3 size) =>
            Art.PropModel(Art.Military + path, decor, new Vector3(x, y, z), yaw, scale, size);

        // ---------------------------------------------------------------- Backdrop

        static void CloudModel(float x, float y, float z, float yaw, float scale, Material material)
        {
            var root = new GameObject("Cloud");
            root.transform.SetParent(decor, false);
            root.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * scale;
            int kind = Mathf.Abs(Mathf.RoundToInt(x * 7f + z * 3f)) % 3 + 1;
            GameObject licensed = Art.Licensed($"{Art.Generic}Environment/SM_Gen_Env_Cloud_0{kind}", root.transform, material);

            var puffs = new GameObject("Stand-in");
            puffs.transform.SetParent(root.transform, false);
            for (int i = 0; i < 5; i++)
                Art.Shape("Puff", PrimitiveType.Sphere, puffs.transform, new Vector3((i - 2) * 8f, 3f, i % 2 * 3f), new Vector3(14f, 9f - Mathf.Abs(i - 2) * 2f, 11f), material, false);
            Art.Slot(root, licensed, puffs);
            Art.NoShadows(root);
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = true;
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
            run.effects.finishShards = Art.FinishShards;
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
            const string pistol = Art.Military + "Weapons/SM_Wep_Pistol_Metal_01";
            var holder = new GameObject("Weapon");
            holder.transform.SetParent(player.transform, false);
            holder.transform.localPosition = new Vector3(0.2f, -0.2f, 0.44f);
            holder.transform.localRotation = Quaternion.Euler(-1f, -4f, 0f);
            var weapon = holder.AddComponent<Weapon>();
            weapon.player = player;

            var model = new GameObject("Model");
            model.transform.SetParent(holder.transform, false);
            weapon.model = model.transform;
            // Moves on its own, whichever art is showing.
            weapon.slide = new GameObject("Slide").transform;
            weapon.slide.SetParent(model.transform, false);

            GameObject licensed = Art.Licensed(pistol, model.transform, Art.Gun);
            var standIns = new List<GameObject>
            {
                Art.Shape("Grip", PrimitiveType.Cube, model.transform, new Vector3(0f, -0.045f, -0.02f), new Vector3(0.034f, 0.13f, 0.055f), Art.GunDark, false),
                Art.Shape("Frame", PrimitiveType.Cube, model.transform, new Vector3(0f, 0.03f, 0.09f), new Vector3(0.032f, 0.03f, 0.25f), Art.Gun, false),
                Art.Shape("Slide", PrimitiveType.Cube, weapon.slide, new Vector3(0f, 0.062f, 0.095f), new Vector3(0.036f, 0.036f, 0.28f), Art.Gun, false)
            };
            standIns[0].transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            if (licensed != null)
            {
                foreach (Renderer part in licensed.GetComponentsInChildren<Renderer>())
                    if (part.name.Contains("Mag") || part.name.Contains("Trigger")) part.sharedMaterial = Art.GunDark;
            }
            Art.Slot(model, licensed, standIns.ToArray());
            if (licensed != null)
                foreach (Transform part in licensed.GetComponentsInChildren<Transform>())
                    if (part.name.Contains("Slide")) part.SetParent(weapon.slide, true);

            weapon.muzzle = Point("Muzzle", new Vector3(0f, 0.065f, 0.25f));
            weapon.ejectionPort = Point("Ejection Port", new Vector3(0.02f, 0.075f, 0.09f));
            weapon.flash = Point("Flash", new Vector3(0f, 0.065f, 0.29f));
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
