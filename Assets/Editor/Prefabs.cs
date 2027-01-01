using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Flickstep.EditorTools
{
    /// <summary>
    /// Makes and reuses the prefabs the level is put together from. Small ones (blocks, props, clouds, signs) are made
    /// the first time they are needed. Big ones (sections, player, HUD) are built in the scene and then saved.
    /// </summary>
    static class Prefabs
    {
        const string Folder = "Assets/Prefabs/";
        static readonly Dictionary<string, GameObject> made = new();

        public static void StartBuild() => made.Clear();

        /// <summary>A linked copy of the prefab at <paramref name="path"/>, which <paramref name="make"/> builds the first time.</summary>
        public static GameObject Add(string path, Transform parent, Func<GameObject> make)
        {
            if (!made.TryGetValue(path, out GameObject prefab))
            {
                GameObject model = make();
                model.name = Path.GetFileName(path);
                prefab = made[path] = PrefabUtility.SaveAsPrefabAsset(model, FileFor(path));
                UnityEngine.Object.DestroyImmediate(model);
            }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        /// <summary>Saves an object that is already in the scene as a prefab, and leaves a linked copy in its place.</summary>
        public static void Save(GameObject item, string path)
        {
            KeepChanges(item);
            PrefabUtility.SaveAsPrefabAssetAndConnect(item, FileFor(path), InteractionMode.AutomatedAction, out bool saved);
            if (!saved) throw new InvalidOperationException($"Could not save the prefab {path}");
        }

        /// <summary>Changes that a script makes to a linked copy are lost on saving unless they are recorded.</summary>
        static void KeepChanges(GameObject item)
        {
            foreach (Transform part in item.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(part)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
                foreach (Component component in part.GetComponents<Component>()) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }

        /// <summary>Every link the game's scripts in the open scene have to another object. Saving prefabs must not lose any.</summary>
        public static HashSet<string> FindLinks()
        {
            var links = new HashSet<string>();
            foreach (MonoBehaviour script in EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                SerializedProperty property = new SerializedObject(script).GetIterator();
                while (property.Next(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && !property.propertyPath.StartsWith("m_") && property.objectReferenceValue != null)
                        links.Add($"{script.transform.root.name}/{script.name} {script.GetType().Name}.{property.propertyPath} = {property.objectReferenceValue.name}");
            }
            return links;
        }

        static string FileFor(string path)
        {
            Directory.CreateDirectory(Folder + Path.GetDirectoryName(path));
            return $"{Folder}{path}.prefab";
        }
    }
}
