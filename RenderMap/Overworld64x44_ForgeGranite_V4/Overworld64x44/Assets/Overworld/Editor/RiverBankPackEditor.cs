using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Foothill.Overworld
{
    public sealed class RiverBankTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string folder = Path.GetFileName(Path.GetDirectoryName(assetPath));
            if (!assetPath.StartsWith("Assets/Overworld/RiverBankPack/", StringComparison.Ordinal)
                || (folder != "Turf" && folder != "Face" && folder != "Bed" && folder != "Legacy"))
                return;

            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Sprite;
            texture.spriteImportMode = SpriteImportMode.Single;
            texture.spritePixelsPerUnit = 32;
            var settings = new TextureImporterSettings();
            texture.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            texture.SetTextureSettings(settings);
            texture.filterMode = FilterMode.Point;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.alphaIsTransparency = true;
            texture.mipmapEnabled = false;
            texture.wrapMode = TextureWrapMode.Clamp;
        }
    }

    public static class RiverBankPackEditor
    {
        public const string SourceScene = "Assets/Overworld/Overworld64x44_BridgePilot.unity";
        public const string SampleScene = "Assets/Overworld/Overworld64x44_BridgeRockClusters.unity";
        public const string SampleFolder = "Assets/Overworld/RiverBankPack/Bridge_Clusters";
        public const string SampleName = "MẪU · Cụm gờ đá hai bờ";
        private const string PilotName = "THỬ NGHIỆM · Bờ trái dưới cầu";

        [MenuItem("Foothill/River Bank Pack/Apply Selected Texture Folder")]
        private static void ApplySelected()
        {
            string folder = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!AssetDatabase.IsValidFolder(folder)
                || !folder.StartsWith("Assets/Overworld/RiverBankPack/", StringComparison.Ordinal))
                throw new InvalidOperationException("Select a generated reach folder under Assets/Overworld/RiverBankPack.");
            if (EditorSceneManager.GetActiveScene().path == SourceScene)
                throw new InvalidOperationException("Open a copy of the approved scene before applying a new reach.");

            Place(folder, Path.GetFileName(folder));
        }

        public static void Place(string folder, string reachName)
        {
            var pilot = GameObject.Find(PilotName);
            if (!pilot || !pilot.transform.parent)
                throw new InvalidOperationException("The scene needs the approved bridge-pilot layers and Grid.");
            if (pilot.transform.parent.Find(reachName))
                throw new InvalidOperationException($"The scene already has a bank named {reachName}.");

            var layerNames = new[] { "Turf", "Face", "Bed" };
            var layerTiles = layerNames.Select(name => ReadLayer(folder, name)).ToArray();
            var sourceLayers = pilot.GetComponentsInChildren<TilemapRenderer>();
            var oldBank = pilot.transform.parent.GetComponentsInChildren<Tilemap>()
                .Single(map => map.name == "03 Bờ đá");
            var oldCells = Directory.Exists(folder + "/Legacy") ? ReadLayer(folder, "Legacy") : null;
            var allTiles = oldCells == null ? layerTiles : layerTiles.Append(oldCells).ToArray();
            if (sourceLayers.Length != 4)
                throw new InvalidOperationException("The approved turf, face, bed and water veil layers are required.");

            string tileAsset = folder + "/Tiles.asset";
            if (pilot.transform.parent.GetComponentsInChildren<Tilemap>(true).Any(map =>
                map != oldBank && UsesTilesFrom(map, tileAsset)))
                throw new InvalidOperationException($"The selected pack is already placed in this Grid: {folder}");

            var existing = AssetDatabase.LoadAllAssetsAtPath(tileAsset).OfType<Tile>()
                .Where(tile => tile.sprite).ToDictionary(tile => tile.sprite.name);
            foreach (var list in allTiles)
            foreach (var entry in list)
            {
                if (!existing.TryGetValue(entry.Sprite.name, out var tile))
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = entry.Sprite.name;
                    tile.colliderType = Tile.ColliderType.None;
                    if (existing.Count == 0)
                        AssetDatabase.CreateAsset(tile, tileAsset);
                    else
                        AssetDatabase.AddObjectToAsset(tile, tileAsset);
                    existing.Add(entry.Sprite.name, tile);
                }
                tile.sprite = entry.Sprite;
                EditorUtility.SetDirty(tile);
            }

            var root = new GameObject(reachName);
            Undo.RegisterCreatedObjectUndo(root, "Place river bank reach");
            root.transform.SetParent(pilot.transform.parent, false);
            for (int layer = 0; layer < sourceLayers.Length; layer++)
            {
                var source = sourceLayers[layer];
                var node = new GameObject(source.name, typeof(Tilemap), typeof(TilemapRenderer));
                node.transform.SetParent(root.transform, false);
                var renderer = node.GetComponent<TilemapRenderer>();
                renderer.sharedMaterial = source.sharedMaterial;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder;
                var entries = layerTiles[Math.Min(layer, 2)];
                node.GetComponent<Tilemap>().SetTiles(
                    entries.Select(e => e.Cell).ToArray(),
                    entries.Select(e => (TileBase)existing[e.Sprite.name]).ToArray());
            }
            if (oldCells != null)
            {
                Undo.RecordObject(oldBank, "Replace Legacy Edge Pixels");
                oldBank.SetTiles(oldCells.Select(e => e.Cell).ToArray(),
                    oldCells.Select(e => (TileBase)existing[e.Sprite.name]).ToArray());
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log($"RIVER_BANK_PACK: {reachName} · {layerTiles[0].Count} H1, {layerTiles[1].Count} face, {layerTiles[2].Count} bed and animated veil cells.");
        }

        private static bool UsesTilesFrom(Tilemap map, string assetPath)
        {
            int count = map.GetUsedTilesCount();
            var tiles = new TileBase[count];
            int used = map.GetUsedTilesNonAlloc(tiles);
            for (int index = 0; index < used; index++)
            {
                if (AssetDatabase.GetAssetPath(tiles[index]) == assetPath)
                    return true;
            }
            return false;
        }

        private static List<(Vector3Int Cell, Sprite Sprite)> ReadLayer(string folder, string layer)
        {
            var result = new List<(Vector3Int Cell, Sprite Sprite)>();
            string path = Path.Combine(folder, layer);
            if (!Directory.Exists(path))
                throw new DirectoryNotFoundException(path);

            foreach (string file in Directory.GetFiles(path, "*.png").OrderBy(file => file))
            {
                string[] parts = Path.GetFileNameWithoutExtension(file).Split('_');
                if (parts.Length != 3 || parts[0] != layer
                    || !int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
                    throw new InvalidDataException($"Invalid river bank tile name: {file}");
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{layer}/{Path.GetFileName(file)}");
                if (!sprite || sprite.rect.size != new Vector2(32, 32) || sprite.pixelsPerUnit != 32)
                    throw new InvalidDataException($"Expected an imported 32×32 Sprite at 32 PPU: {file}");
                result.Add((new Vector3Int(x, y, 0), sprite));
            }
            return result;
        }
    }
}



