using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Foothill.EditorTools
{
    public sealed class FoothillGrassBaker : EditorWindow
    {
        private const float Ppu = 32f;
        private const int ChunkSize = 512;
        private static readonly float[] Stages = { 0f, .26f, .56f, .82f, 1f };
        private static readonly float[] WidthProfile = { .64f, 1f, .81f, .52f, .035f };

        [SerializeField] private string placementPath = "";
        [SerializeField] private Vector2Int mapTiles = new(64, 44);
        [SerializeField] private DefaultAsset outputParent;
        [SerializeField] private TextAsset bladeChunks;
        [SerializeField] private Material bladeMaterial;

        // These fields are filled by JsonUtility.
#pragma warning disable CS0649
        [Serializable] private sealed class Layout
        {
            public int widthPx;
            public int heightPx;
            public Stem[] stems;
        }

        [Serializable] private struct Stem
        {
            public int x, y, kind;
            public float height, lean, width, shade;
            public bool gold;
        }

        [Serializable] private sealed class BladeSheet { public BladeChunk[] chunks; }

        [Serializable] private struct BladeChunk
        {
            public string file;
            public int left, top, width, height;
        }

#pragma warning restore CS0649

        [MenuItem("Tools/Foothill/Grass Baker")]
        public static void ShowTool() => GetWindow<FoothillGrassBaker>("Foothill Grass Baker");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("WindGrass", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                placementPath = EditorGUILayout.TextField("Placement JSON", placementPath);
                if (GUILayout.Button("Browse…", GUILayout.Width(85)))
                {
                    string selected = EditorUtility.OpenFilePanel("Select WindGrass placement", "", "json");
                    if (!string.IsNullOrEmpty(selected)) placementPath = selected;
                }
            }

            mapTiles = EditorGUILayout.Vector2IntField("Legacy size in tiles", mapTiles);
            outputParent = (DefaultAsset)EditorGUILayout.ObjectField(
                "Parent folder", outputParent, typeof(DefaultAsset), false);
            EditorGUILayout.HelpBox("A new child folder keeps earlier mesh bakes intact. JSON with widthPx and heightPx supplies its own map size.", MessageType.Info);
            using (new EditorGUI.DisabledScope(Application.isPlaying || !File.Exists(placementPath)))
            {
                if (GUILayout.Button("Bake WindGrass mesh assets"))
                    Run(() =>
                    {
                        string parent = outputParent ? AssetDatabase.GetAssetPath(outputParent) : "Assets";
                        string folder = BakeWindMeshes(placementPath, mapTiles, parent);
                        Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
                    });
            }

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("BladeField PNG", EditorStyles.boldLabel);
            bladeChunks = (TextAsset)EditorGUILayout.ObjectField(
                "Chunks.json", bladeChunks, typeof(TextAsset), false);
            bladeMaterial = (Material)EditorGUILayout.ObjectField(
                "BladeField material", bladeMaterial, typeof(Material), false);
            using (new EditorGUI.DisabledScope(Application.isPlaying || !bladeChunks || !bladeMaterial))
            {
                if (GUILayout.Button("Place BladeField sprites in active scene"))
                    Run(() => Selection.activeGameObject = PlaceBladeSprites(bladeChunks, bladeMaterial));
            }
        }

        private static void Run(Action action)
        {
            try { action(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Foothill Grass Baker", error.Message, "OK");
            }
        }

        public static string BakeWindMeshes(string jsonPath, Vector2Int fallbackTiles, string assetsParent)
        {
            if (assetsParent != "Assets" &&
                (!assetsParent.StartsWith("Assets/", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(assetsParent)))
                throw new ArgumentException("Choose an existing folder under Assets.");

            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(jsonPath));
            if (layout?.stems == null || layout.stems.Length == 0)
                throw new InvalidDataException("The placement JSON needs at least one stem.");
            bool includesSize = layout.widthPx != 0 || layout.heightPx != 0;
            int width = includesSize ? layout.widthPx : checked(fallbackTiles.x * (int)Ppu);
            int height = includesSize ? layout.heightPx : checked(fallbackTiles.y * (int)Ppu);
            if (width <= 0 || height <= 0 || width % (int)Ppu != 0 || height % (int)Ppu != 0)
                throw new InvalidDataException("The map width and height must be positive multiples of 32 pixels.");

            for (int i = 0; i < layout.stems.Length; i++)
            {
                Stem stem = layout.stems[i];
                // The legacy generator could place one root one pixel left of the map.
                int leftEdge = includesSize ? 0 : -1;
                if (stem.x < leftEdge || stem.x >= width || stem.y < 0 || stem.y >= height ||
                    !Finite(stem.width) || stem.width <= 0 || !Finite(stem.height) || stem.height <= 0 ||
                    !Finite(stem.lean) || !Finite(stem.shade) || stem.shade < 0 || stem.shade > 1 ||
                    stem.kind < 0 || stem.kind > 4)
                    throw new InvalidDataException($"Invalid WindGrass placement at stems[{i}].");
            }

            string path = AssetDatabase.GenerateUniqueAssetPath(assetsParent + "/WindGrassBake");
            string folderGuid = AssetDatabase.CreateFolder(assetsParent, Path.GetFileName(path));
            string folder = AssetDatabase.GUIDToAssetPath(folderGuid);
            if (string.IsNullOrEmpty(folder))
                throw new IOException("Could not create the output folder.");

            try
            {
                foreach (var chunk in layout.stems.GroupBy(stem => new Vector2Int(stem.x / ChunkSize, stem.y / ChunkSize)))
                {
                    string label = $"CoDong_{chunk.Key.x:D2}_{chunk.Key.y:D2}";
                    var builder = new BladeMesh(height);
                    foreach (var stem in chunk) builder.Add(stem);
                    var mesh = builder.Finish(label);
                    ValidateChannels(mesh);
                    AssetDatabase.CreateAsset(mesh, folder + "/" + label + ".asset");
                }
                AssetDatabase.SaveAssets();
                Debug.Log($"Baked {layout.stems.Length} WindGrass stems into {folder}.");
                return folder;
            }
            catch
            {
                AssetDatabase.DeleteAsset(folder);
                throw;
            }
        }

        private static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

        private static void ValidateChannels(Mesh mesh)
        {
            if (mesh.GetVertexAttributeDimension(VertexAttribute.Position) != 3 ||
                mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0) != 2 ||
                mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord1) != 3 ||
                mesh.GetVertexAttributeDimension(VertexAttribute.Color) != 4 ||
                mesh.GetVertexAttributeFormat(VertexAttribute.Color) != VertexAttributeFormat.UNorm8)
                throw new InvalidDataException("The baked WindGrass mesh has an invalid vertex layout.");
        }

        public static GameObject PlaceBladeSprites(TextAsset manifest, Material material)
        {
            if (!manifest || !material || !material.shader || material.shader.name != "Foothill/PainterlyBladeField")
                throw new ArgumentException("Select Chunks.json and a Foothill/PainterlyBladeField material.");

            var sheet = JsonUtility.FromJson<BladeSheet>(manifest.text);
            if (sheet?.chunks == null || sheet.chunks.Length == 0)
                throw new InvalidDataException("Chunks.json needs at least one PNG chunk.");
            string manifestPath = AssetDatabase.GetAssetPath(manifest);
            string directory = Path.GetDirectoryName(manifestPath)?.Replace('\\','/');
            if (string.IsNullOrEmpty(directory) || (directory != "Assets" && !directory.StartsWith("Assets/", StringComparison.Ordinal)))
                throw new ArgumentException("Put the PNG chunks and Chunks.json together under Assets.");

            var sprites = new List<(BladeChunk chunk, Sprite sprite)>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var chunk in sheet.chunks)
            {
                if (string.IsNullOrEmpty(chunk.file) || Path.GetFileName(chunk.file) != chunk.file ||
                    !chunk.file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || !names.Add(chunk.file) ||
                    chunk.left < 0 || chunk.top < 0 || chunk.width < 1 || chunk.width > ChunkSize ||
                    chunk.height < 1 || chunk.height > ChunkSize ||
                    AssetImporter.GetAtPath(directory + "/" + chunk.file) is not TextureImporter)
                    throw new InvalidDataException($"Invalid BladeField PNG entry: {chunk.file}");
            }

            foreach (var chunk in sheet.chunks)
            {
                string path = directory + "/" + chunk.file;
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = Ppu;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(.5f, .5f);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite || sprite.rect.size != new Vector2(chunk.width, chunk.height) || sprite.pixelsPerUnit != Ppu)
                    throw new InvalidDataException($"Incorrect 32 PPU or PNG size for {chunk.file}.");
                sprites.Add((chunk, sprite));
            }

            int mapHeight = sheet.chunks.Max(chunk => checked(chunk.top + chunk.height));
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Place BladeField sprites");
            var root = new GameObject("BladeField · cỏ đan liền");
            Undo.RegisterCreatedObjectUndo(root, "Place BladeField sprites");
            foreach (var (chunk, sprite) in sprites)
            {
                var field = new GameObject(sprite.name, typeof(SpriteRenderer));
                Undo.RegisterCreatedObjectUndo(field, "Place BladeField sprite");
                field.transform.SetParent(root.transform, false);
                field.transform.localPosition = new Vector3(
                    (chunk.left + chunk.width * .5f) / Ppu,
                    (mapHeight - chunk.top - chunk.height * .5f) / Ppu, 0);
                var renderer = field.GetComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sharedMaterial = material;
                renderer.sortingOrder = 7;
            }
            Undo.CollapseUndoOperations(group);
            return root;
        }

        private sealed class BladeMesh
        {
            public readonly List<Vector3> Points = new();
            public readonly List<Vector2> Roots = new();
            public readonly List<Vector3> Sides = new();
            public readonly List<Color32> Colors = new();
            public readonly List<int> Indices = new();

            private readonly int mapHeightPx;

            public BladeMesh(int mapHeightPx) => this.mapHeightPx = mapHeightPx;

            public void Add(Stem stem)
            {
                var root = new Vector2(stem.x / Ppu, (mapHeightPx - stem.y) / Ppu);
                Color from = Color.Lerp(new Color32(43, 69, 43, 108), new Color32(57, 80, 44, 150), stem.shade);
                Color to = Color.Lerp(new Color32(88, 111, 59, 176), new Color32(143, 144, 76, 225), stem.shade);
                float height = stem.height / Ppu;
                float lean = stem.lean / Ppu;
                float width = stem.width / Ppu;
                int start = Points.Count;
                for (int i = 0; i < Stages.Length; i++)
                {
                    float t = Stages[i];
                    float x = root.x + lean * t * t;
                    float y = root.y + height * t;
                    Color color = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                    Pair(root, x, y, width * WidthProfile[i] * .5f, t, color);
                }
                Connect(start, Stages.Length);
                if (stem.kind != 0)
                    AddFlowers(stem, root, height, lean);
                if (stem.gold)
                {
                    start = Points.Count;
                    Pair(root, root.x + lean * .80f, root.y + height * .86f, width * .35f, .86f, new Color32(130, 111, 53, 167));
                    Pair(root, root.x + lean * .93f, root.y + height + .021f, width * .68f, 1f, new Color32(183, 143, 67, 216));
                    Pair(root, root.x + lean, root.y + height + .066f, width * .19f, 1f, new Color32(206, 170, 82, 202));
                    Connect(start, 3);
                }
            }

            private void AddFlowers(Stem stem, Vector2 root, float height, float lean)
            {
                float topX = root.x + lean;
                float topY = root.y + height;
                float tune = .92f + .30f * stem.shade;
                if (stem.kind == 2)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float t = .75f + i * .058f;
                        float x = root.x + lean * t * t + ((i % 2 == 0) ? -.023f : .021f);
                        float y = root.y + height * t;
                        Color violet = Color.Lerp(new Color32(111, 91, 179, 232), new Color32(179, 151, 230, 242), i / 5f);
                        Petal(root, x, y, (.044f - .0027f * i) * tune, .033f * tune, Mathf.Min(1f, t), violet);
                    }
                    return;
                }

                Color shadow, petal, pollen;
                int count;
                switch (stem.kind)
                {
                    case 1:
                        shadow = new Color32(160, 171, 143, 213);
                        petal = new Color32(235, 232, 195, 248);
                        pollen = new Color32(183, 142, 62, 237);
                        count = 5;
                        break;
                    case 3:
                        shadow = new Color32(156, 88, 84, 205);
                        petal = new Color32(230, 126, 144, 247);
                        pollen = new Color32(158, 105, 71, 222);
                        count = 4;
                        break;
                    default:
                        shadow = new Color32(175, 126, 47, 205);
                        petal = new Color32(241, 187, 65, 246);
                        pollen = new Color32(151, 105, 51, 230);
                        count = 5;
                        break;
                }
                float diameter = stem.kind == 3 ? .046f : .056f;
                for (int i = 0; i < count; i++)
                {
                    float fly = i * Mathf.PI * 2f / count + stem.shade * Mathf.PI;
                    float x = topX + Mathf.Cos(fly) * diameter * tune;
                    float y = topY + Mathf.Sin(fly) * diameter * .77f * tune;
                    Petal(root, x, y, .040f * tune, .032f * tune, 1f, y < topY ? Color.Lerp(shadow, petal, .43f) : petal);
                }
                Petal(root, topX, topY, .026f * tune, .021f * tune, 1f, pollen);
            }

            private void Petal(Vector2 root, float x, float y, float halfWidth, float halfHeight, float t, Color color)
            {
                int start = Points.Count;
                Pair(root, x, y - halfHeight, halfWidth * .26f, t, color, blossom: true);
                Pair(root, x, y, halfWidth, t, color, blossom: true);
                Pair(root, x, y + halfHeight, halfWidth * .37f, t, color, blossom: true);
                Connect(start, 3);
            }

            private void Pair(Vector2 root, float x, float y, float halfWidth, float height, Color color, bool blossom = false)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Points.Add(new Vector3(x + side * halfWidth, y, 0f));
                    Roots.Add(root);
                    Sides.Add(new Vector3(height, side, blossom ? 1f : 0f));
                    Colors.Add(color);
                }
            }

            private void Connect(int start, int rows)
            {
                for (int i = 0; i < rows - 1; i++)
                {
                    int a = start + i * 2;
                    Indices.Add(a);
                    Indices.Add(a + 1);
                    Indices.Add(a + 2);
                    Indices.Add(a + 2);
                    Indices.Add(a + 1);
                    Indices.Add(a + 3);
                }
            }

            public Mesh Finish(string label)
            {
                var mesh = new Mesh { name = label, indexFormat = Points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(Points);
                mesh.SetUVs(0, Roots);
                mesh.SetUVs(1, Sides);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Indices, 0);
                var bounds = mesh.bounds;
                bounds.Expand(new Vector3(.65f, .31f, .04f));
                mesh.bounds = bounds;
                return mesh;
            }
        }
    }
}
