using UnityEditor;
using UnityEngine;

namespace Flickstep.EditorTools
{
    /// <summary>Import settings for the models from Tools/build_models.py and the logo.</summary>
    class ModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Art.ModelFolder)) return;
            var importer = (ModelImporter)assetImporter;
            // Without a rig type, Unity drops the skeleton and freezes the body in its T-pose.
            importer.animationType = assetPath.StartsWith(Art.ModelFolder + "Unity/") ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.importTangents = ModelImporterTangents.None;
        }

        void OnPreprocessTexture()
        {
            if (assetPath != HudBuilder.LogoPath) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 1024;
        }
    }
}
