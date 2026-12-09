using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class BatchSpriteSlicer
{
    [MenuItem("Cosmic Ore/Batch Slice Selected Sheets (Automatic)")]
    public static void BatchSliceAutomatic()
    {
        Object[] selected = Selection.GetFiltered(typeof(Texture2D), SelectionMode.Assets);
        if (selected.Length == 0)
        {
            Debug.LogWarning("[Cosmic Ore] Select your multi-icon images in the Project window first.");
            return;
        }

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        int slicedCount = 0;

        foreach (Object obj in selected)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;

            bool wasReadable = importer.isReadable;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.isReadable = true;
            importer.SaveAndReimport();

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) continue;

            Rect[] rects = UnityEditorInternal.InternalSpriteUtility.GenerateAutomaticSpriteRectangles(tex, 4, 2);
            var spriteRects = new List<SpriteRect>();

            for (int i = 0; i < rects.Length; i++)
            {
                spriteRects.Add(new SpriteRect
                {
                    name = $"{tex.name}_{i}",
                    rect = rects[i],
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate()
                });
            }

            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(spriteRects.ToArray());
            dataProvider.Apply();

            importer.isReadable = wasReadable;
            importer.SaveAndReimport();
            slicedCount++;
        }

        Debug.Log($"[Cosmic Ore] Automatically sliced {slicedCount} sprite sheets!");
    }

    [MenuItem("Cosmic Ore/Auto-Populate MainIconLibrary")]
    public static void AutoPopulateMainIconLibrary()
    {
        string[] libGuids = AssetDatabase.FindAssets("MainIconLibrary t:ScriptableObject");
        if (libGuids.Length == 0)
        {
            Debug.LogError("[Cosmic Ore] Could not find MainIconLibrary asset.");
            return;
        }

        string libPath = AssetDatabase.GUIDToAssetPath(libGuids[0]);
        ScriptableObject library = AssetDatabase.LoadAssetAtPath<ScriptableObject>(libPath);
        
        SetSpriteList(library, "Skills", LoadSpritesInFolder("Assets/Art/Skills"));
        SetSpriteList(library, "Pickaxes", LoadSpritesInFolder("Assets/Art/Pickaxes"));
        SetSpriteList(library, "Currency", LoadSpritesInFolder("Assets/Art/Currency"));
        SetSpriteList(library, "Ores", LoadSpritesInFolder("Assets/Art/Ores"));
        SetSpriteList(library, "UiMeta", LoadSpritesInFolder("Assets/Art/UI_Meta"));

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log("[Cosmic Ore] Successfully updated MainIconLibrary!");
    }

    private static void SetSpriteList(ScriptableObject target, string fieldName, List<Sprite> sprites)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null && field.FieldType == typeof(List<Sprite>))
        {
            field.SetValue(target, sprites);
            Debug.Log($"[Cosmic Ore] Loaded {sprites.Count} unique sprites into {fieldName}.");
        }
        else
        {
            Debug.LogWarning($"[Cosmic Ore] Field '{fieldName}' not found on {target.name}.");
        }
    }

    private static List<Sprite> LoadSpritesInFolder(string folderPath)
    {
        var sprites = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(folderPath)) return sprites;

        var uniquePaths = new HashSet<string>();
        string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
        foreach (string guid in guids)
        {
            uniquePaths.Add(AssetDatabase.GUIDToAssetPath(guid));
        }

        foreach (string path in uniquePaths)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    sprites.Add(sprite);
                }
            }
        }
        return sprites;
    }
}
