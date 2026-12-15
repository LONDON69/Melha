using UnityEditor;
using UnityEngine;

/// <summary>Import settings for the Melha assets (models from Blender, textures, audio).</summary>
public class MelhaImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Melha/Models")) return;
        var mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.bakeAxisConversion = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importCameras = false;
        mi.importLights = false;
        mi.isReadable = true;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Melha/Textures")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("_normal")) ti.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith(".exr")) { ti.maxTextureSize = 4096; ti.mipmapEnabled = true; }
        if (assetPath.Contains("fx_")) { ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; }
        ti.wrapMode = TextureWrapMode.Repeat;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Melha/Audio")) return;
        var ai = (AudioImporter)assetImporter;
        if (assetPath.Contains("music"))
        {
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            ai.defaultSampleSettings = s;
        }
    }
}
