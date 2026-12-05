using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Foothill.Overworld;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class FlowerPlainsPreview
{
    private const string AssetPath = "Assets/Overworld/WindGrass";
    private const string Source = "Assets/Overworld/Overworld64x44_PainterlyMeadow.unity";
    private const string ScenePath = "Assets/Overworld/Overworld64x44_FlowerPlains.unity";
    private const string ReviewPending = "FoothillFlowerPlainsReview";
    private const float Ppu = 32f;
    private const int Frames = 48;
    private static readonly float[] Stages = { 0f, .26f, .56f, .82f, 1f };
    private static readonly float[] WidthProfile = { .64f, 1f, .81f, .52f, .035f };

    [Serializable] private sealed class RidgeTable
    {
        public RidgeCell[] cells;
    }

    [Serializable] private struct RidgeCell
    {
        public int x, y;
    }

    [Serializable] private sealed class Layout
    {
        public Stem[] stems;
    }

    [Serializable] private sealed class Stem
    {
        public int x, y, kind;
        public float height, lean, width, shade;
        public bool gold;
    }

    private sealed class BladeMesh
    {
        public readonly List<Vector3> Points = new();
        public readonly List<Vector2> Roots = new();
        public readonly List<Vector3> Sides = new();
        public readonly List<Color32> Colors = new();
        public readonly List<int> Indices = new();

        public void Add(Stem stem)
        {
            var root = new Vector2(stem.x / Ppu, (1408f - stem.y) / Ppu);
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

    static FlowerPlainsPreview()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    public static void Build()
    {
        string output = Output();
        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText("WindGrassPlacement.json"));
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetPath + "/WindGrassOverlay.shader");
        if (!shader || layout == null || layout.stems.Length == 0)
            throw new InvalidDataException("Missing wind shader or grass placement.");

        Material back = WindMaterial(shader, "WindGrass", false);
        Material front = WindMaterial(shader, "WindGrassAtFeet", true);
        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        ClearRidges();
        var actor = UnityEngine.Object.FindAnyObjectByType<OverworldWalker>();
        actor.GetComponent<SpriteRenderer>().sortingOrder = 9;
        var root = new GameObject("Cỏ động theo gió", typeof(MeadowWind));
        var layer = new GameObject("Lớp ngọn cỏ").transform;
        layer.SetParent(root.transform, false);

        var chunks = layout.stems.GroupBy(stem => new Vector2Int(stem.x / 512, stem.y / 512));
        foreach (var chunk in chunks)
        {
            string label = $"CoDong_{chunk.Key.x:D2}_{chunk.Key.y:D2}";
            var buffer = new BladeMesh();
            foreach (var stem in chunk)
                buffer.Add(stem);
            Mesh mesh = SaveMesh(buffer.Finish(label), label);
            AddRenderer(layer, mesh, back, label, 8);
            AddRenderer(layer, mesh, front, label + "_Chan", 10);
        }

        root.GetComponent<MeadowWind>().Configure(actor.transform, layer.gameObject);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new IOException("Could not save the wind grass scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        CaptureWind(output, cameraReady: false);
        CaptureOverview(output);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("The wind grass shader failed.");
        Debug.Log($"FLOWER_PLAINS_OK: {layout.stems.Count(stem => stem.kind == 0)} grasses and {layout.stems.Count(stem => stem.kind > 0)} flowers in {chunks.Count()} chunks.");
    }

    private static void ClearRidges()
    {
        var ridgeCells = JsonUtility.FromJson<RidgeTable>(File.ReadAllText("RidgeTiles.json"));
        var tilemaps = UnityEngine.Object.FindObjectsByType<Tilemap>();
        var ground = tilemaps.Single(map => map.name.StartsWith("00 "));
        var rocks = tilemaps.Single(map => map.name.StartsWith("05 "));
        foreach (RidgeCell cell in ridgeCells.cells)
        {
            var position = new Vector3Int(cell.x, cell.y, 0);
            if (!ground.HasTile(position) || !rocks.HasTile(position))
                throw new InvalidDataException($"Unexpected ridge footprint at {position}.");
            rocks.SetTile(position, null);
        }
        rocks.name = "05 Đá rời";

        var colliders = UnityEngine.Object.FindObjectsByType<PolygonCollider2D>();
        var slopes = colliders.Where(collider => collider.name is "Chân vách" or "Thềm đá bậc thấp").ToArray();
        if (slopes.Length != 4)
            throw new InvalidDataException("Expected three cliff faces and the western shelf.");
        foreach (var slope in slopes)
            UnityEngine.Object.DestroyImmediate(slope.gameObject);

        Debug.Log($"PLAINS_RIDGES_CLEARED: {ridgeCells.cells.Length} tiles and {slopes.Length} colliders; river still has {colliders.Count(c => c && c.name == "Lòng sông")} colliders.");
    }

    private static Material WindMaterial(Shader shader, string name, bool foreground)
    {
        string path = AssetPath + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetFloat("_Foreground", foreground ? 1f : 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh SaveMesh(Mesh mesh, string name)
    {
        string path = AssetPath + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        UnityEngine.Object.DestroyImmediate(mesh);
        return existing;
    }

    private static void AddRenderer(Transform layer, Mesh mesh, Material material, string label, int order)
    {
        var field = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        field.transform.SetParent(layer, false);
        field.transform.localPosition = Vector3.back * .035f;
        field.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = field.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static string Output()
    {
        return Environment.GetEnvironmentVariable("FLOWER_PLAINS_OUTPUT")
            ?? throw new InvalidOperationException("Set FLOWER_PLAINS_OUTPUT to the capture folder.");
    }

    private static void CaptureWind(string output, bool cameraReady)
    {
        var camera = Camera.main;
        var actor = UnityEngine.Object.FindAnyObjectByType<OverworldWalker>();
        var wind = UnityEngine.Object.FindAnyObjectByType<MeadowWind>();
        var layer = wind.transform.GetChild(0).gameObject;
        var clock = UnityEngine.Object.FindAnyObjectByType<MeadowDaylight>();
        clock.SetHour(8f);
        camera.GetComponent<FollowPixels>().enabled = false;
        camera.GetComponent<PixelPerfectCamera>().enabled = false;
        Vector3 target = actor.transform.position + new Vector3(0f, .5f, -10f);
        camera.transform.position = new Vector3(Mathf.Round(target.x * Ppu) / Ppu,
            Mathf.Round(target.y * Ppu) / Ppu, target.z);
        camera.orthographicSize = 5.625f;
        camera.aspect = 16f / 9f;
        camera.rect = new Rect(0f, 0f, 1f, 1f);

        string proof = Path.Combine(output, "frames");
        Directory.CreateDirectory(proof);
        var render = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        render.Create();
        var pixels = new Texture2D(640, 360, TextureFormat.RGB24, false);
        var request = new UniversalRenderPipeline.SingleCameraRequest { destination = render };
        var previous = RenderTexture.active;

        void Draw(string filename)
        {
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = render;
            pixels.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(filename, pixels.EncodeToPNG());
            RenderTexture.active = previous;
        }

        try
        {
            layer.SetActive(false);
            if (!cameraReady)
                RenderPipeline.SubmitRenderRequest(camera, request);
            Draw(Path.Combine(output, "Unity_Lop_Co_Tinh.png"));
            layer.SetActive(true);
            wind.ApplyPose(0f);
            RenderPipeline.SubmitRenderRequest(camera, request);

            for (int frame = 0; frame < Frames; frame++)
            {
                wind.ApplyPose(frame * 4f / Frames);
                Draw(Path.Combine(proof, $"Wind_{frame:D03}.png"));
            }
        }
        finally
        {
            RenderTexture.active = previous;
            render.Release();
            UnityEngine.Object.DestroyImmediate(render);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    private static void CaptureOverview(string output)
    {
        var camera = Camera.main;
        var wind = UnityEngine.Object.FindAnyObjectByType<MeadowWind>();
        wind.ApplyPose(1f);
        camera.transform.position = new Vector3(32f, 22f, -10f);
        camera.orthographicSize = 22f;
        camera.aspect = 1024f / 704f;
        var render = new RenderTexture(1024, 704, 24, RenderTextureFormat.ARGB32);
        var pixels = new Texture2D(1024, 704, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        render.Create();
        var request = new UniversalRenderPipeline.SingleCameraRequest { destination = render };
        try
        {
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = render;
            pixels.ReadPixels(new Rect(0, 0, 1024, 704), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Path.Combine(output, "Tong_Quan_Dong_Bang_Unity.png"), pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            render.Release();
            UnityEngine.Object.DestroyImmediate(render);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }

    public static void OpenForReview()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        double ready = EditorApplication.timeSinceStartup + 4;
        void EnterReview()
        {
            if (EditorApplication.timeSinceStartup < ready)
                return;
            EditorApplication.update -= EnterReview;
            SessionState.SetBool(ReviewPending, true);
            EditorApplication.EnterPlaymode();
        }
        EditorApplication.update += EnterReview;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(ReviewPending, false))
            return;
        SessionState.SetBool(ReviewPending, false);
        UnityEngine.Object.FindAnyObjectByType<MeadowDaylight>().SetHour(8f);
        var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameView != null)
            EditorWindow.GetWindow(gameView).Focus();

        int initialFrame = Time.frameCount;
        void VerifyWindAdvances()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= VerifyWindAdvances;
                return;
            }
            if (Time.frameCount - initialFrame < 18)
                return;
            EditorApplication.update -= VerifyWindAdvances;
            float windTime = Shader.GetGlobalVector("_MeadowWind").x;
            if (windTime < .02f)
                Debug.LogError("Wind did not advance in Play Mode.");
            else
                CheckWalkableGround(windTime);
        }
        EditorApplication.update += VerifyWindAdvances;
    }

    private static void CheckWalkableGround(float windTime)
    {
        var actor = UnityEngine.Object.FindAnyObjectByType<OverworldWalker>();
        var feet = actor.GetComponent<BoxCollider2D>();
        var oldRidges = new[]
        {
            new Vector2(5.84375f, 34.96875f),
            new Vector2(6.25f, 39.03125f),
            new Vector2(54.4375f, 39.5f),
            new Vector2(60.40625f, 5.625f)
        };
        Physics2D.SyncTransforms();
        foreach (Vector2 position in oldRidges)
        {
            var overlaps = Physics2D.OverlapBoxAll(position + feet.offset, feet.size, 0f);
            if (overlaps.Any(collider => !collider.isTrigger))
                throw new InvalidDataException($"Former ridge is still blocked at {position}.");
        }

        Debug.Log($"FLOWER_PLAINS_LIVE_OK: wind advanced to {windTime:F2}; all four former ridge footprints clear the player collider.");
    }
}
