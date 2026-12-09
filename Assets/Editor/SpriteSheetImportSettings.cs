using UnityEditor;

// Boss sheets are 3072x2048 by the render contract, so they must not be
// silently downscaled to Unity's default 2048 maximum when imported.
public sealed class SpriteSheetImportSettings : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Art/Sprites/") || !assetPath.EndsWith("_sheet.png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = assetPath.Contains("/boss_") ? 4096 : 2048;
    }
}
