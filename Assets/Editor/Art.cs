using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Materials, shapes and models. The models are built by Tools/build_models.py, and name the materials they want.
    /// </summary>
    public static class Art
    {
        public const string ModelFolder = "Assets/Models/";
        /// <summary>Puts the middle of the head at <see cref="Flickstep.Enemy.HeadHeight"/>.</summary>
        const float FigureScale = 1.18f;

        // Blue, grays and black. Red is for what the player shoots.
        public static readonly Color Cyan = Hex("00AEEF");
        public static readonly Color Red = Hex("FF2B2B");
        public static readonly Color Ink = Hex("0A0F1A");
        public static readonly Color Paper = Hex("F2F6FA");
        public static readonly Color Muted = Hex("8FA3BA");

        public static Material Top, Slab, Wall, Prop, Trim, Glow, Screen, Cloud, StormCloud, Skyline;
        public static Material Enemy, Flash, TargetInk, TargetWhite, TargetGray, TargetRed, Ghost, Gun, GunLight, GunDark, Tracer, Banner, TargetShards;

        public static void CreateMaterials()
        {
            Top = Lit("Top", Hex("C3CEDA"));
            Slab = Lit("Slab", Hex("1B2434"));
            Wall = Lit("Wall", Hex("4A5B73"));
            Prop = Lit("Prop", Hex("2C384B"));
            Cloud = Lit("Cloud", Hex("DCEBFA"), Hex("24405F"));
            StormCloud = Lit("Storm Cloud", Hex("56657A"));
            Skyline = Lit("Skyline", Hex("13233D"));
            Enemy = Lit("Enemy", Red, Hex("D41C1C"));
            Trim = Unlit("Trim", Cyan * 1.7f);
            Glow = Unlit("Glow", Hex("D8F3FF") * 1.4f);
            Screen = Unlit("Screen", Hex("0B1626"));
            Flash = Unlit("Flash", Color.white * 1.6f);
            TargetInk = Unlit("Target Ink", Hex("050608"));
            TargetWhite = Unlit("Target White", Hex("E9EDF1"));
            TargetGray = Unlit("Target Gray", Hex("8E98A5"));
            TargetRed = Unlit("Target Red", Hex("F01818"));
            Tracer = Unlit("Tracer", Hex("BFEBFF") * 1.5f);
            Banner = Unlit("Banner", Cyan);
            Gun = Metal("Gun", Hex("232A35"));
            GunLight = Metal("Gun Light", Hex("6E8096"));
            GunDark = Metal("Gun Dark", Hex("0B0C0F"));

            Ghost = Unlit("Ghost", new Color(0.35f, 0.85f, 1f, 0.35f));
            Ghost.SetFloat("_Surface", 1f);
            Ghost.SetFloat("_ZWrite", 0f);
            BaseShaderGUI.SetupMaterialBlendMode(Ghost);
        }

        /// <summary>
        /// Outside in. White is a HIT, gray is CLEAN and red is PERFECT, each with a black outline.
        /// Every target and its broken pieces use these.
        /// </summary>
        public static (float size, Material material)[] TargetRings(GameTuning tuning) => new[]
        {
            (1f, TargetInk), (0.93f, TargetWhite), (tuning.cleanSize + 0.05f, TargetInk),
            (tuning.cleanSize, TargetGray), (tuning.bullseyeSize + 0.05f, TargetInk), (tuning.bullseyeSize, TargetRed)
        };

        public static void CreateShardMaterial(GameTuning tuning)
        {
            var rings = TargetRings(tuning);
            TargetShards = MaterialAsset("Target Shards", "Flickstep/Bullseye Shards");
            TargetShards.SetVector("_Edges", new Vector4(rings[1].size, rings[2].size, rings[3].size, rings[4].size));
            TargetShards.SetFloat("_Center", rings[5].size);
            for (int i = 0; i < rings.Length; i++) TargetShards.SetColor($"_Color{i}", rings[i].material.GetColor("_BaseColor"));
        }

        static Material Lit(string name, Color color, Color emission = default)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Simple Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetColor("_SpecColor", Color.black);
            if (emission != default)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                material.SetColor("_EmissionColor", emission);
            }
            return material;
        }

        static Material Unlit(string name, Color color)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", color);
            return material;
        }

        static Material Metal(string name, Color color)
        {
            Material material = MaterialAsset(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0.2f);
            material.SetFloat("_Smoothness", 0.55f);
            return material;
        }

        public static Material MaterialAsset(string name, string shaderName)
        {
            string path = $"Assets/Materials/{name}.mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Shader not found: {shaderName}");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- Shapes

        public static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, bool solid)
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

        /// <summary>A box between two corners, in world space. Static, for the level. A copy of the block prefab for its material.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 min, Vector3 max, Material material, bool solid = true)
        {
            GameObject box = Prefabs.Add($"Blocks/{material.name}{(solid ? "" : " (no collider)")}", parent, () =>
            {
                GameObject block = Shape(material.name, PrimitiveType.Cube, null, Vector3.zero, Vector3.one, material, solid);
                block.isStatic = true;
                return block;
            });
            box.name = name;
            box.transform.position = (min + max) / 2f;
            box.transform.localScale = max - min;
            return box;
        }

        /// <summary>Flat rings, each just in front of the one before. Faces -Z.</summary>
        public static void Bullseye(Transform parent, float radius, params (float size, Material material)[] rings)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                float width = radius * 2f * rings[i].size;
                GameObject disc = Shape($"Ring {i + 1}", PrimitiveType.Cylinder, parent, Vector3.back * (radius * 0.05f * i),
                    new Vector3(width, radius * 0.015f, width), rings[i].material, false);
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                NoShadows(disc);
            }
        }

        public static void NoShadows(GameObject item)
        {
            foreach (Renderer part in item.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- Models

        /// <summary>A copy of a model, with its material names swapped for the game's materials, or for one material throughout.</summary>
        public static GameObject Model(string name, Transform parent, Material material = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}{name}.fbx");
            if (asset == null) throw new InvalidOperationException($"Model not found: {name}. Run Tools/build_models.py.");
            GameObject copy = UnityEngine.Object.Instantiate(asset, parent, false);
            copy.name = name;
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>())
                part.sharedMaterials = part.sharedMaterials.Select(m => material != null ? material : Named(m.name)).ToArray();
            return copy;
        }

        static Material Named(string name) => name switch
        {
            "Gun" => Gun,
            "GunLight" => GunLight,
            "GunDark" => GunDark,
            "Prop" => Prop,
            "Slab" => Slab,
            "Wall" => Wall,
            "Trim" => Trim,
            "Glow" => Glow,
            "Cloud" => Cloud,
            _ => throw new InvalidOperationException($"No material for {name}")
        };

        /// <summary>A solid decoration. Its collider follows the shape, so the level check notices props that block a view.</summary>
        public static GameObject PropModel(string name, Transform parent, Vector3 position, float yaw)
        {
            GameObject prop = Prefabs.Add($"Props/{name}", parent, () =>
            {
                GameObject model = Model(name, null);
                foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>()) part.gameObject.AddComponent<MeshCollider>();
                return Still(model);
            });
            prop.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return prop;
        }

        public static GameObject CloudModel(int kind, Transform parent, Material material) =>
            Prefabs.Add($"Props/{material.name} {kind}", parent, () =>
            {
                GameObject cloud = Model($"Cloud{kind}", null, material);
                NoShadows(cloud);
                return Still(cloud);
            });

        static GameObject Still(GameObject model)
        {
            foreach (Transform part in model.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
            return model;
        }

        /// <summary>Unity's default humanoid, for the enemy and the ghost. Posed by <see cref="EnemyPose"/>.</summary>
        public static GameObject Figure(Transform parent, Material material, out EnemyPose pose)
        {
            var figure = new GameObject("Figure");
            figure.transform.SetParent(parent, false);
            GameObject body = Model("Unity/DefaultMale", figure.transform, material);
            body.name = "Body Model";
            // EnemyPose moves the bones instead.
            if (body.TryGetComponent(out Animator animator)) UnityEngine.Object.DestroyImmediate(animator);
            body.transform.localScale *= FigureScale;
            Transform[] parts = figure.GetComponentsInChildren<Transform>();
            pose = figure.AddComponent<EnemyPose>();
            pose.bones = new[] { "Spine", "Head", "LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftUpperLeg", "RightUpperLeg" }
                .Select(name => parts.First(part => part.name == name)).ToArray();
            pose.rest = pose.bones.Select(bone => Quaternion.Inverse(figure.transform.rotation) * bone.rotation).ToArray();
            pose.Apply(0f);
            return figure;
        }

        // ---------------------------------------------------------------- Particles

        /// <summary>Emits only from script, and always in world space unless told otherwise.</summary>
        public static ParticleSystem Particles(string name, Transform parent, Material material, float gravity, Mesh mesh)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.SetParent(parent, false);
            system.Stop();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.startRotation3D = true;
            main.maxParticles = 600;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.8f), new Keyframe(1f, 0f)));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (mesh != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
            }
            return system;
        }

        public static Mesh CubeMesh => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        public static Color Hex(string hex) =>
            ColorUtility.TryParseHtmlString("#" + hex, out Color color) ? color : Color.magenta;
    }
}
