using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Materials, shapes and models. Models come from the licensed Synty packs when those are installed,
    /// always recolored to one flat material, with original stand-ins for when they are not.
    /// </summary>
    public static class Art
    {
        public const string Military = "Assets/Synty/PolygonMilitary/Prefabs/";
        public const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/";

        // Blue, grays and black. Red belongs to the enemies and nothing else.
        public static readonly Color Cyan = Hex("00AEEF");
        public static readonly Color Red = Hex("FF2B2B");
        public static readonly Color Ink = Hex("0A0F1A");
        public static readonly Color Paper = Hex("F2F6FA");
        public static readonly Color Muted = Hex("8FA3BA");

        public static Material Top, Slab, Wall, Prop, Trim, Glow, Screen, Cloud, StormCloud, Skyline;
        public static Material Enemy, Flash, TargetInk, TargetPaper, TargetCyan, Ghost, Gun, GunDark, Tracer, TargetShards, FinishShards;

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
            TargetInk = Unlit("Target Ink", Ink);
            TargetPaper = Unlit("Target Paper", Color.white);
            TargetCyan = Unlit("Target Cyan", Cyan * 1.15f);
            Tracer = Unlit("Tracer", Hex("BFEBFF") * 1.5f);
            Gun = Metal("Gun", Hex("15181D"));
            GunDark = Metal("Gun Dark", Hex("08090B"));

            Ghost = Unlit("Ghost", new Color(0.35f, 0.85f, 1f, 0.35f));
            Ghost.SetFloat("_Surface", 1f);
            Ghost.SetFloat("_ZWrite", 0f);
            BaseShaderGUI.SetupMaterialBlendMode(Ghost);
        }

        /// <summary>The ring sizes and colors match the bullseyes in LevelBuilder.</summary>
        public static void CreateShardMaterials(float bullseyeSize)
        {
            TargetShards = Shards("Target Shards", new Vector4(0.9f, 0.62f, 0.54f, bullseyeSize), Ink, Color.white, Ink, Color.white, Cyan * 1.15f);
            FinishShards = Shards("Finish Shards", new Vector4(0.86f, 0.72f, 0.36f, 0f), Color.white, Ink, Color.white, Ink, Ink);

            static Material Shards(string name, Vector4 edges, params Color[] colors)
            {
                Material material = MaterialAsset(name, "Flickstep/Bullseye Shards");
                material.SetVector("_Edges", edges);
                for (int i = 0; i < colors.Length; i++) material.SetColor($"_Color{i}", colors[i]);
                return material;
            }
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

        /// <summary>A box between two corners. Static, for the level.</summary>
        public static GameObject Box(string name, Transform parent, Vector3 min, Vector3 max, Material material, bool solid = true)
        {
            GameObject box = Shape(name, PrimitiveType.Cube, parent, (min + max) / 2f, max - min, material, solid);
            box.isStatic = true;
            return box;
        }

        /// <summary>Flat discs stacked toward the viewer, who looks along local +Z.</summary>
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

        // ---------------------------------------------------------------- Licensed models

        /// <summary>A bare copy: one flat material, no scripts, no animator and no colliders. Null if not installed.</summary>
        public static GameObject Licensed(string path, Transform parent, Material material)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
            if (asset == null) return null;
            GameObject copy = UnityEngine.Object.Instantiate(asset, parent, false);
            copy.name = asset.name;
            // Character prefabs carry every other outfit, switched off.
            foreach (Renderer spare in copy.GetComponentsInChildren<Renderer>(true))
                if (spare != null && !spare.gameObject.activeSelf) UnityEngine.Object.DestroyImmediate(spare.gameObject);
            foreach (LODGroup lod in copy.GetComponentsInChildren<LODGroup>(true)) UnityEngine.Object.DestroyImmediate(lod);
            foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(script);
            foreach (Animator animator in copy.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(animator);
            foreach (Collider collider in copy.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>(true))
                part.sharedMaterials = part.sharedMaterials.Select(_ => material).ToArray();
            return copy;
        }

        /// <summary>
        /// A decoration standing on <paramref name="position"/>. The stand-in is a box of the given size,
        /// which is also the collider, so the level check notices props that block a view.
        /// </summary>
        public static GameObject PropModel(string path, Transform parent, Vector3 position, float yaw, float scale, Vector3 size, Material material = null)
        {
            material = material != null ? material : Prop;
            var root = new GameObject(path[(path.LastIndexOf('/') + 1)..]);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = Vector3.one * scale;
            GameObject standIn = Shape("Stand-in", PrimitiveType.Cube, root.transform, Vector3.up * size.y / 2f, size, material, false);
            var box = root.AddComponent<BoxCollider>();
            box.center = Vector3.up * size.y / 2f;
            box.size = size;
            Slot(root, Licensed(path, root.transform, material), standIn);
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = true;
            return root;
        }

        public static void Slot(GameObject root, GameObject licensed, params GameObject[] standIns)
        {
            var slot = root.AddComponent<ArtSlot>();
            // Stand-ins can hang off the licensed bones, so they have to be left out here.
            slot.licensed = licensed == null
                ? Array.Empty<Renderer>()
                : licensed.GetComponentsInChildren<Renderer>(true).Where(part => !standIns.Contains(part.gameObject)).ToArray();
            slot.standIns = standIns;
            // Same rule as ArtSlot, applied now so the saved scene already looks right.
            foreach (GameObject part in standIns) part.SetActive(licensed == null);
        }

        // ---------------------------------------------------------------- Enemy figure

        static readonly (string name, string parent, Vector3 position)[] Skeleton =
        {
            ("Spine_01", null, new Vector3(0f, 0.98f, -0.02f)),
            ("Head", "Spine_01", new Vector3(0f, 1.57f, 0f)),
            ("Shoulder_L", "Spine_01", new Vector3(-0.19f, 1.39f, -0.05f)),
            ("Shoulder_R", "Spine_01", new Vector3(0.19f, 1.39f, -0.05f)),
            ("Elbow_L", "Shoulder_L", new Vector3(-0.53f, 1.36f, -0.05f)),
            ("Elbow_R", "Shoulder_R", new Vector3(0.53f, 1.36f, -0.05f)),
            ("UpperLeg_L", null, new Vector3(-0.10f, 0.83f, -0.02f)),
            ("UpperLeg_R", null, new Vector3(0.10f, 0.83f, -0.02f))
        };

        /// <summary>The plain base character in one flat material, posed by <see cref="EnemyPose"/>.</summary>
        public static GameObject Figure(Transform parent, Material material, out EnemyPose pose)
        {
            const float scale = 1.15f;
            const float headScale = 1.25f;
            var figure = new GameObject("Figure");
            figure.transform.SetParent(parent, false);
            figure.transform.localScale = Vector3.one * scale;

            GameObject licensed = Licensed(Generic + "Characters/SM_Gen_Chr_Underwear_Male_01", figure.transform, material);
            var bones = new Dictionary<string, Transform>();
            foreach (var (name, parentName, position) in Skeleton)
            {
                Transform bone = licensed != null ? licensed.GetComponentsInChildren<Transform>(true).First(t => t.name == name) : null;
                if (bone == null)
                {
                    bone = new GameObject(name).transform;
                    bone.SetParent(parentName == null ? figure.transform : bones[parentName], false);
                    bone.position = figure.transform.TransformPoint(position);
                }
                bones[name] = bone;
            }

            // A block mannequin on the same bones, so it moves the same way.
            var standIns = new List<GameObject>
            {
                Limb("Torso", "Spine_01", new Vector3(0f, 1.18f, -0.02f), new Vector3(0.38f, 0.56f, 0.22f)),
                Limb("Upper arm L", "Shoulder_L", new Vector3(-0.35f, 1.38f, -0.05f), new Vector3(0.34f, 0.1f, 0.1f)),
                Limb("Upper arm R", "Shoulder_R", new Vector3(0.35f, 1.38f, -0.05f), new Vector3(0.34f, 0.1f, 0.1f)),
                Limb("Forearm L", "Elbow_L", new Vector3(-0.71f, 1.36f, -0.05f), new Vector3(0.38f, 0.09f, 0.09f)),
                Limb("Forearm R", "Elbow_R", new Vector3(0.71f, 1.36f, -0.05f), new Vector3(0.38f, 0.09f, 0.09f)),
                Limb("Leg L", "UpperLeg_L", new Vector3(-0.1f, 0.44f, -0.02f), new Vector3(0.15f, 0.88f, 0.17f)),
                Limb("Leg R", "UpperLeg_R", new Vector3(0.1f, 0.44f, -0.02f), new Vector3(0.15f, 0.88f, 0.17f))
            };
            GameObject skull = Limb("Head", "Head", new Vector3(0f, 1.68f, 0f), new Vector3(0.22f, 0.26f, 0.24f));
            standIns.Add(skull);
            bones["Head"].localScale *= headScale;
            Slot(figure, licensed, standIns.ToArray());

            pose = figure.AddComponent<EnemyPose>();
            pose.bones = new[] { "Spine_01", "Head", "Shoulder_L", "Shoulder_R", "Elbow_L", "Elbow_R", "UpperLeg_L", "UpperLeg_R" }
                .Select(name => bones[name]).ToArray();
            pose.rest = pose.bones.Select(bone => Quaternion.Inverse(figure.transform.rotation) * bone.rotation).ToArray();
            pose.Apply(0f);
            return figure;

            GameObject Limb(string name, string bone, Vector3 position, Vector3 size)
            {
                GameObject limb = Shape(name, name == "Head" ? PrimitiveType.Sphere : PrimitiveType.Cube, figure.transform, position, size, material, false);
                limb.transform.SetParent(bones[bone], true);
                return limb;
            }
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
