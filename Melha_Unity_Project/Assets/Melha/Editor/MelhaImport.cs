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
        if (assetPath.StartsWith("Assets/Melha/UI"))
        {
            var ui = (TextureImporter)assetImporter;
            ui.textureType = TextureImporterType.Sprite; ui.spriteImportMode = SpriteImportMode.Single; ui.mipmapEnabled = true; ui.alphaIsTransparency = true;
            ui.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.Contains("ui_button")) ui.spriteBorder = new Vector4(56, 64, 56, 56);
            if (assetPath.Contains("ui_panel")) ui.spriteBorder = new Vector4(56, 56, 56, 56);
            return;
        }
        if (!assetPath.StartsWith("Assets/Melha/Textures")) return;
        var ti = (TextureImporter)assetImporter;
        if (assetPath.Contains("_normal")) ti.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith(".exr")) { ti.maxTextureSize = 4096; ti.mipmapEnabled = true; }
        if (assetPath.Contains("fx_")) { ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; }
        if (assetPath.Contains("sky_")) { ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ; }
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
