using UnityEditor;

/// <summary>
/// New card, ritual, portrait, icon and compendium art (dropped in by hand or by Tools/Art/board.py) imports the way the existing art does: a
/// single sprite, alpha as transparency, no mipmaps (trinket icons keep Unity's default mipmaps, as theirs have them).
/// Only on a file's first import (no .meta yet), so anything changed in the inspector afterwards stays.
/// Without this a new PNG imports as a plain texture and Resources.Load&lt;Sprite&gt; finds nothing.
/// </summary>
public class ArtImportDefaults : AssetPostprocessor
{
    static readonly string[] Folders =
    {
        "Assets/Resources/Images/Cards/",
        "Assets/Resources/Images/Rituals/",
        "Assets/Resources/Images/Portraits/",
        "Assets/Resources/Images/Icons/",
        "Assets/Resources/Images/Compendium/",
    };

    void OnPreprocessTexture()
    {
        TextureImporter importer = (TextureImporter)assetImporter;
        if (!importer.importSettingsMissing) return;

        bool ours = false;
        foreach (string folder in Folders)
            if (assetPath.StartsWith(folder)) ours = true;
        if (!ours) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        if (!assetPath.StartsWith("Assets/Resources/Images/Icons/Trinkets/"))
            importer.mipmapEnabled = false;
    }
}
