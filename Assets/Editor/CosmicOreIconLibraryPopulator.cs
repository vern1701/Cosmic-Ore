using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CosmicOre.Numbers;
using UnityEditor;
using UnityEngine;

namespace CosmicOre.Editor
{
    public static class CosmicOreIconLibraryPopulator
    {
        private const string LibraryAssetPath = "Assets/MainIconLibrary.asset";

        [MenuItem("Cosmic Ore/Populate Icon Library")]
        private static void PopulateIconLibrary()
        {
            CosmicOreIconLibrary library = AssetDatabase.LoadAssetAtPath<CosmicOreIconLibrary>(LibraryAssetPath);
            if (library == null)
            {
                Debug.LogError($"[Cosmic Ore] Could not load icon library at '{LibraryAssetPath}'.");
                return;
            }

            if (!EnsureCurrencySpritesAreImported())
            {
                return;
            }

            if (!EnsureFolderTexturesAreSprites("Assets/Art/Skills/PNG"))
            {
                return;
            }

            List<Sprite> ores = LoadUniqueOreSprites();
            List<Sprite> skillSprites = LoadSprites("Assets/Art/Skills/PNG");
            List<Sprite> pickaxeSprites = LoadSprites("Assets/Art/Pickaxes", IsNotLaserFrame);
            List<CosmicOreIconLibrary.CurrencySpriteEntry> currencyEntries = LoadCurrencyEntries();
            if (currencyEntries.Count != GetCurrencyPaths().Length)
            {
                Debug.LogError($"[Cosmic Ore] Expected {GetCurrencyPaths().Length} currency sprites but loaded {currencyEntries.Count}; icon library was not updated.");
                return;
            }

            List<Sprite> uiMetaSprites = LoadSprites("Assets/Art/UI_Meta");

            SetField(library, "Ores", ores);
            SetField(library, "skillIcons", CreateNamedEntries(skillSprites));
            SetField(library, "pickaxeIcons", CreateNamedEntries(pickaxeSprites));
            SetField(library, "currencyIcons", currencyEntries);
            SetField(library, "UiMeta", uiMetaSprites);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Cosmic Ore] Populated icon library: Ores={ores.Count}, Currencies={currencyEntries.Count}, Skills={skillSprites.Count}, Pickaxes={pickaxeSprites.Count}, UI Meta={uiMetaSprites.Count}.");
        }

        private static List<Sprite> LoadUniqueOreSprites()
        {
            var uniqueSprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            string[] oreFolders =
            {
                "Assets/Art/Ores/crystal_and_ore_sprites_25_pack/sprite/96px_studio",
                "Assets/Art/Ores/Vol15_Raw_Ores_Rough_Gemstones"
            };

            foreach (string folder in oreFolders)
            {
                foreach (Sprite sprite in LoadSprites(folder, IsCleanOreAlbedo))
                {
                    if (!uniqueSprites.ContainsKey(sprite.name))
                    {
                        uniqueSprites.Add(sprite.name, sprite);
                    }
                }
            }

            var ores = new List<Sprite>(uniqueSprites.Values);
            ores.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.name, right.name));
            return ores;
        }

        private static bool EnsureCurrencySpritesAreImported()
        {
            string[] currencyPaths = GetCurrencyPaths();
            foreach (string path in currencyPaths)
            {
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Cosmic Ore] Could not load texture importer for currency sprite '{path}'.");
                    return false;
                }

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }

                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return true;
        }

        private static List<CosmicOreIconLibrary.CurrencySpriteEntry> LoadCurrencyEntries()
        {
            var entries = new List<CosmicOreIconLibrary.CurrencySpriteEntry>();
            CurrencyType[] currencyTypes =
            {
                CurrencyType.SkillStones,
                CurrencyType.Elementium,
                CurrencyType.CosmicShards,
                CurrencyType.Gold,
                CurrencyType.Taskium
            };
            string[] paths = GetCurrencyPaths();

            for (int i = 0; i < paths.Length; i++)
            {
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(paths[i]);
                Sprite currencySprite = null;
                foreach (UnityEngine.Object asset in assets)
                {
                    if (asset is Sprite sprite)
                    {
                        currencySprite = sprite;
                        break;
                    }
                }

                if (currencySprite == null)
                {
                    Debug.LogError($"[Cosmic Ore] No Sprite was imported from currency texture '{paths[i]}'.");
                    continue;
                }

                entries.Add(new CosmicOreIconLibrary.CurrencySpriteEntry
                {
                    currencyType = currencyTypes[i],
                    icon = currencySprite
                });
            }

            return entries;
        }

        private static bool EnsureFolderTexturesAreSprites(string folderPath)
        {
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogError($"[Cosmic Ore] Skill sprite folder not found: '{folderPath}'.");
                return false;
            }

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogError($"[Cosmic Ore] Could not load texture importer for skill icon '{path}'.");
                    return false;
                }

                if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.SaveAndReimport();
                }
            }

            return true;
        }

        private static string[] GetCurrencyPaths()
        {
            return new[]
            {
                "Assets/Art/Currencies/crystal-bars.png",
                "Assets/Art/Currencies/fire-ray.png",
                "Assets/Art/Currencies/rainbow-star.png",
                "Assets/Art/Currencies/two-coins.png",
                "Assets/Art/Currencies/unstable-orb.png"
            };
        }

        private static List<Sprite> LoadSprites(string folderPath, Func<string, bool> includePath = null)
        {
            var sprites = new List<Sprite>();
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                Debug.LogWarning($"[Cosmic Ore] Sprite folder not found: '{folderPath}'.");
                return sprites;
            }

            var paths = new List<string>();
            var uniquePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if ((includePath == null || includePath(path)) && uniquePaths.Add(path))
                {
                    paths.Add(path);
                }
            }

            paths.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string path in paths)
            {
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                Array.Sort(assets, (left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.name, right.name));
                foreach (UnityEngine.Object asset in assets)
                {
                    if (asset is Sprite sprite)
                    {
                        sprites.Add(sprite);
                    }
                }
            }

            return sprites;
        }

        private static List<CosmicOreIconLibrary.NamedSpriteEntry> CreateNamedEntries(List<Sprite> sprites)
        {
            var entries = new List<CosmicOreIconLibrary.NamedSpriteEntry>(sprites.Count);
            foreach (Sprite sprite in sprites)
            {
                entries.Add(new CosmicOreIconLibrary.NamedSpriteEntry
                {
                    id = sprite.name,
                    icon = sprite
                });
            }

            return entries;
        }

        private static bool IsCleanOreAlbedo(string path)
        {
            string normalizedPath = path.Replace('\\', '/').ToLowerInvariant();
            return !normalizedPath.Contains("/heightmaps/") &&
                   !normalizedPath.Contains("/heightmap/") &&
                   !normalizedPath.Contains("/normals/") &&
                   !normalizedPath.Contains("/normal/") &&
                   !normalizedPath.Contains("_normal.") &&
                   !normalizedPath.Contains("-normal.") &&
                   !normalizedPath.Contains("_height.") &&
                   !normalizedPath.Contains("-height.");
        }

        private static bool IsNotLaserFrame(string path)
        {
            return path.IndexOf("laser", StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static void SetField<T>(CosmicOreIconLibrary library, string fieldName, T value)
        {
            FieldInfo field = typeof(CosmicOreIconLibrary).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || !field.FieldType.IsAssignableFrom(typeof(T)))
            {
                throw new InvalidOperationException($"Could not assign '{fieldName}' on {nameof(CosmicOreIconLibrary)}.");
            }

            field.SetValue(library, value);
        }
    }
}
