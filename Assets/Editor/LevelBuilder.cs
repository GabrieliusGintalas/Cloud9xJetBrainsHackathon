using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Generates the prefabs, materials and level scene from the layout below.
    /// Rebuilding overwrites the scene and prefabs, but never the tuning asset.
    /// </summary>
    public static class LevelBuilder
    {
        const string Root = "Assets/Flickstep";
        const string ScenePath = Root + "/Scenes/Flickstep.unity";
        const string TuningPath = Root + "/GameTuning.asset";
        const int TargetSeed = 2027;

        static readonly Color EnemyColor = Hex("FF3B30");
        static readonly Color TargetColor = Hex("FFD400");
        static readonly Color InkColor = Hex("14213D");

        static Material blockMaterial, wallMaterial, enemyMaterial, targetMaterial, inkMaterial, paperMaterial;
        static GameTuning tuning;
        static GameObject enemyPrefab;
        static Transform world, enemyRoot;
        static List<Enemy> enemies;

        [MenuItem("Flickstep/Rebuild Level")]
        static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild level?",
                    "This overwrites the Flickstep scene and prefabs, including any changes made by hand. GameTuning is kept.",
                    "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        /// <summary>Also the batch mode entry point.</summary>
        public static void Build()
        {
            foreach (string folder in new[] { "Scenes", "Prefabs", "Materials" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            enemies = new List<Enemy>();
            CreateAssets();

            world = new GameObject("World").transform;
            enemyRoot = new GameObject("Enemies").transform;
            BuildRooftop();
            BuildServerStacks();
            BuildSkybridge();
            BuildStormGap();
            GameObject finish = BuildMainStage();
            AssignTargetPositions();
            BuildLighting();
            BuildPlayerAndHud(finish);

            LevelValidator.Validate();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- Layout
        // Z is forward from the start, Y is the height of the platform top.
        // Walls hide later heads, so sections cannot be skipped by accident.
        // Orders go up in tens to leave room for the long shots in between.

        static void BuildRooftop()
        {
            Platform("Rooftop", 0f, 0f, 15.5f, 14f, 39f);
            Stander(10, 0f, 0f, 8f);
            Stander(20, 0f, 0f, 16f);
            Stander(30, 0f, 0f, 24f);
            Stander(40, 4f, 0f, 31f);
            Wall("Rooftop block", 2f, 5f, 0f, 3.5f, 20f, 22f);
            Wall("Rooftop gate left", -7f, 1.8f, 0f, 12f, 34f, 35f);
            Wall("Rooftop gate right", 5.2f, 19.5f, 0f, 12f, 34f, 35f);
            Wall("Rooftop gate top", 1.8f, 5.2f, 3.6f, 12f, 34f, 35f);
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
            Wall("Stack 1", -3f, 8f, 3f, 9f, 45f, 46f);
            Wall("Stack 2", -0.3f, 3f, 6.5f, 13.5f, 56f, 57f);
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
            Wall("Bridge wall", -8f, 29f, -2f, 24f, 73.5f, 77f);
            Wall("Bridge side", 39.5f, 40.5f, 9f, 20f, 74f, 90f);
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
            Wall("Storm wall", 30f, 54f, -20f, 26f, 110f, 134f);

            // Shortcut: two long shots past the other side.
            LongShot(145, 24f, 15f, 124f);
            LongShot(205, -2f, 14f, 148f);
        }

        static GameObject BuildMainStage()
        {
            Platform("Stage", 35f, 3f, 178f, 42f, 44f);
            Platform("Podium", 34f, 6f, 188f, 5f, 5f, 3f);
            Stander(210, 34f, 3f, 160f);
            Stander(220, 24f, 3f, 168f);
            Stander(230, 46f, 3f, 174f);
            Stander(240, 34f, 6f, 188f);
            Wall("Stage screen", 31f, 37f, 3f, 9f, 177f, 179f);
            Wall("Stage left", 15f, 16.5f, 3f, 16f, 158f, 198f);
            Wall("Stage front", 22f, 32f, -4f, 16f, 150f, 152f);

            var finish = new GameObject("Finish Target");
            finish.transform.position = new Vector3(34f, 18f, 214f);
            // The brief's black and white finish, so it does not read as a zip target.
            Bullseye(finish.transform, 2.4f, paperMaterial, inkMaterial);
            var collider = finish.AddComponent<SphereCollider>();
            collider.radius = 2.4f;
            finish.AddComponent<Hitbox>().kind = HitKind.Finish;
            return finish;
        }

        static void SafeStep(int order, float x, float y, float z)
        {
            Platform($"Step {order}", x, y, z, 4.5f, 4.5f);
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
            enemies.Add(enemy);
            return enemy;
        }

        static void Platform(string name, float x, float top, float z, float width, float depth, float thickness = 1.5f)
        {
            Block(name, new Vector3(x, top - thickness / 2f, z), new Vector3(width, thickness, depth), blockMaterial);
        }

        static void Wall(string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            Block(name, new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f, new Vector3(x1 - x0, y1 - y0, z1 - z0), wallMaterial);
        }

        static void Block(string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject block = Shape(name, PrimitiveType.Cube, world, center, size, material, true);
            block.isStatic = true;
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

        // ---------------------------------------------------------------- Assets

        static void CreateAssets()
        {
            blockMaterial = MaterialAsset("Block", "Universal Render Pipeline/Simple Lit", Hex("F7F9FC"));
            wallMaterial = MaterialAsset("Wall", "Universal Render Pipeline/Simple Lit", Hex("D5DDE7"));
            enemyMaterial = MaterialAsset("Enemy", "Universal Render Pipeline/Simple Lit", EnemyColor);
            targetMaterial = MaterialAsset("Target", "Universal Render Pipeline/Unlit", TargetColor);
            inkMaterial = MaterialAsset("Ink", "Universal Render Pipeline/Unlit", InkColor);
            paperMaterial = MaterialAsset("Paper", "Universal Render Pipeline/Unlit", Color.white);

            tuning = AssetDatabase.LoadAssetAtPath<GameTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<GameTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
            }
            enemyPrefab = CreateEnemyPrefab();
        }

        static GameObject CreateEnemyPrefab()
        {
            const float headRadius = 0.28f;
            var root = new GameObject("Enemy");
            var enemy = root.AddComponent<Enemy>();
            enemy.tuning = tuning;

            var figure = new GameObject("Figure").transform;
            figure.SetParent(root.transform, false);
            enemy.figure = figure.gameObject;

            GameObject body = Shape("Body", PrimitiveType.Cube, figure, new Vector3(0f, 0.62f, 0f), new Vector3(0.7f, 1.24f, 0.45f), enemyMaterial, true);
            AddHitbox(body, HitKind.Body, enemy);
            GameObject head = Shape("Head", PrimitiveType.Sphere, figure, Vector3.up * Enemy.HeadHeight, Vector3.one * headRadius * 2f, enemyMaterial, true);
            // 15% larger than the visible head, so close shots feel generous.
            head.GetComponent<SphereCollider>().radius = 0.5f * 1.15f;
            AddHitbox(head, HitKind.Head, enemy);

            enemy.targetPivot = new GameObject("Target Points").transform;
            enemy.targetPivot.SetParent(root.transform, false);
            Vector2[] points = { new(0f, 2.7f), new(1.1f, 2.4f), new(-1.1f, 2.4f), new(1.7f, 1.1f), new(-1.7f, 1.1f) };
            enemy.targetPoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Transform point = new GameObject($"{i + 1} {(TargetPosition)i}").transform;
                point.SetParent(enemy.targetPivot, false);
                point.localPosition = points[i];
                enemy.targetPoints[i] = point;
            }

            const float targetRadius = 0.42f;
            var target = new GameObject("Target");
            target.transform.SetParent(root.transform, false);
            target.AddComponent<SphereCollider>().radius = targetRadius;
            AddHitbox(target, HitKind.Target, enemy);
            enemy.target = target.transform;
            enemy.targetVisual = new GameObject("Bullseye").transform;
            enemy.targetVisual.SetParent(target.transform, false);
            Bullseye(enemy.targetVisual, targetRadius, targetMaterial, inkMaterial);
            target.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/Enemy.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void AddHitbox(GameObject part, HitKind kind, Enemy enemy)
        {
            var box = part.AddComponent<Hitbox>();
            box.kind = kind;
            box.enemy = enemy;
        }

        /// <summary>Flat discs stacked toward the viewer, who looks along local +Z.</summary>
        static void Bullseye(Transform parent, float radius, Material fill, Material ink)
        {
            float[] sizes = { 1f, 0.84f, 0.36f };
            for (int i = 0; i < sizes.Length; i++)
            {
                float width = radius * 2f * sizes[i];
                GameObject disc = Shape($"Disc {i + 1}", PrimitiveType.Cylinder, parent,
                    Vector3.back * (radius * 0.06f * i), new Vector3(width, radius * 0.02f, width), i == 1 ? fill : ink, false);
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool solid)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape;
        }

        static Material MaterialAsset(string name, string shaderName, Color? color = null)
        {
            string path = $"{Root}/Materials/{name}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Shader not found: {shaderName}");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            if (color.HasValue) material.SetColor("_BaseColor", color.Value);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- Scene

        static void BuildLighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.skybox = MaterialAsset("Sky", "Flickstep/Sky Gradient");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("9FB3CC");
        }

        static void BuildPlayerAndHud(GameObject finish)
        {
            var cameraObject = new GameObject("Player") { tag = "MainCamera" };
            cameraObject.transform.position = Vector3.up * Enemy.HeadHeight;
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 600f;
            camera.fieldOfView = tuning.fieldOfView;
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var player = cameraObject.AddComponent<PlayerController>();
            var run = new GameObject("Run Manager").AddComponent<RunManager>();
            player.tuning = tuning;
            player.run = run;
            run.player = player;
            run.finishTarget = finish;
            run.sounds = run.gameObject.AddComponent<GameAudio>();
            run.ghost = BuildGhost(run);

            var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var hud = canvasObject.AddComponent<Hud>();
            hud.run = run;
            hud.player = player;
            Vector2 topLeft = new(0f, 1f), topRight = new(1f, 1f);
            hud.controls = Label("Controls", canvasObject.transform, topLeft, new Vector2(40f, -32f), 30, TextAnchor.UpperLeft);
            hud.controls.lineSpacing = 1.2f;
            hud.time = Label("Time", canvasObject.transform, topRight, new Vector2(-40f, -24f), 72, TextAnchor.UpperRight);
            hud.bestTime = Label("Best Time", canvasObject.transform, topRight, new Vector2(-40f, -106f), 34, TextAnchor.UpperRight);
            hud.crosshairReady = InkColor;
            hud.crosshairDelayed = new Color(InkColor.r, InkColor.g, InkColor.b, 0.25f);

            Image outline = Dot("Crosshair Outline", canvasObject.transform, 12f, Color.white);
            hud.crosshair = Dot("Crosshair", outline.transform, 7f, InkColor);

            Text hint = Label("Hint", canvasObject.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), 40, TextAnchor.MiddleCenter);
            hint.rectTransform.sizeDelta = new Vector2(1400f, 60f);
            hint.text = "Shoot the head.  Flick to the target.  Zip.";
            hud.hint = hint.gameObject;

            var panel = new GameObject("Finish Panel", typeof(RectTransform)).AddComponent<Image>();
            panel.rectTransform.SetParent(canvasObject.transform, false);
            panel.rectTransform.sizeDelta = new Vector2(860f, 520f);
            panel.color = new Color(1f, 1f, 1f, 0.92f);
            panel.raycastTarget = false;
            hud.finishPanel = panel.gameObject;
            hud.finishText = Label("Summary", panel.transform, Vector2.one * 0.5f, Vector2.zero, 38, TextAnchor.MiddleCenter);
            panel.gameObject.SetActive(false);
        }

        static Ghost BuildGhost(RunManager run)
        {
            Material material = MaterialAsset("Ghost", "Universal Render Pipeline/Unlit", new Color(0.05f, 0.35f, 0.7f, 0.35f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_ZWrite", 0f);
            BaseShaderGUI.SetupMaterialBlendMode(material);

            var ghost = new GameObject("Ghost").AddComponent<Ghost>();
            ghost.run = run;
            ghost.figure = new GameObject("Figure");
            ghost.figure.transform.SetParent(ghost.transform, false);
            // No colliders: the ghost must never block a shot.
            foreach (GameObject part in new[]
                     {
                         Shape("Body", PrimitiveType.Cube, ghost.figure.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.7f, 1.24f, 0.45f), material, false),
                         Shape("Head", PrimitiveType.Sphere, ghost.figure.transform, Vector3.up * Enemy.HeadHeight, Vector3.one * 0.56f, material, false)
                     })
                part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            ghost.figure.SetActive(false);
            return ghost;
        }

        static Text Label(string name, Transform parent, Vector2 corner, Vector2 offset, int size, TextAnchor alignment)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            var rect = label.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(600f, size * 1.3f);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = InkColor;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        static Image Dot(string name, Transform parent, float size, Color color)
        {
            var dot = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            dot.rectTransform.SetParent(parent, false);
            dot.rectTransform.sizeDelta = Vector2.one * size;
            dot.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            dot.color = color;
            dot.raycastTarget = false;
            return dot;
        }

        static Color Hex(string hex) =>
            ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
    }
}
