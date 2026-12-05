using System.Linq;
using System;
using System.IO;
using Foothill.Overworld;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class PainterlyMeadowPreview
{
    private const string Source = "Assets/Overworld/Overworld64x44_Daylight.unity";
    private const string Updated = "Assets/Overworld/Overworld64x44_PainterlyMeadow.unity";
    private const string Assets = "Assets/Overworld/PainterlyMeadow/";
    private const string ReviewPending = "FoothillPainterlyMeadowReviewPending";

    static PainterlyMeadowPreview()
    {
        EditorApplication.playModeStateChanged += FocusGame;
    }

    [Serializable] private sealed class Table
    {
        public Chunk[] chunks;
    }
    [Serializable] private sealed class Chunk
    {
        public string file;
        public int left, top, width, height;
    }

    public static void Build()
    {
        string output = Environment.GetEnvironmentVariable("PAINTERLY_MEADOW_OUTPUT")
            ?? throw new InvalidOperationException("Missing output folder.");
        var table = JsonUtility.FromJson<Table>(File.ReadAllText(Assets + "Chunks.json"));
        var grassColor = ImportVariation(Assets + "MeadowVariations.png");
        var grass = MaterialFor("PainterlyGround");
        var defaultGrass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Overworld/Daylight/DaylightMeadow.mat");
        grass.SetTexture("_DetailTex", defaultGrass.GetTexture("_DetailTex"));
        grass.SetTexture("_MeadowVariations", grassColor);
        EditorUtility.SetDirty(grass);
        var blade = MaterialFor("PainterlyBladeField");

        var scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Single);
        foreach (var renderer in UnityEngine.Object.FindObjectsByType<TilemapRenderer>())
        {
            if (renderer.name.StartsWith("00 "))
                renderer.sharedMaterial = grass;
        }

        var grassField = new GameObject("Cỏ đan liền · mép đường và bờ nước").transform;
        foreach (Chunk chunk in table.chunks)
        {
            var field = new GameObject(chunk.file.Replace(".png", ""), typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            field.transform.SetParent(grassField, false);
            field.transform.localPosition = new Vector3((chunk.left + chunk.width * .5f) / 32f,
                (1408f - chunk.top - chunk.height * .5f) / 32f, 0f);
            field.sprite = ImportBladeField(Assets + chunk.file);
            field.sharedMaterial = blade;
            field.sortingOrder = 7;
        }

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, Updated))
            throw new IOException("Could not save the meadow scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Updated, true) };
        EditorSceneManager.OpenScene(Updated, OpenSceneMode.Single);
        CaptureViews(output);
        EditorSceneManager.OpenScene(Updated, OpenSceneMode.Single);

        if (ShaderUtil.ShaderHasError(grass.shader) || ShaderUtil.ShaderHasError(blade.shader))
            throw new InvalidOperationException("A meadow shader did not compile.");
        Debug.Log($"PAINTERLY_MEADOW_OK: {table.chunks.Length} sections at PPU 32, 640x360 views.");
    }

    private static Material MaterialFor(string key)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Assets + key + ".shader");
        if (!shader)
            throw new InvalidDataException("Missing shader " + key);
        string path = Assets + key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static Texture2D ImportVariation(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Sprite ImportBladeField(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.spritePivot = new Vector2(.5f, .5f);
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite || sprite.pixelsPerUnit != 32 || sprite.rect.size != sprite.textureRect.size)
            throw new InvalidDataException("Invalid 32-PPU blade section " + path);
        return sprite;
    }
    public static void Recapture()
    {
        string output = Environment.GetEnvironmentVariable("PAINTERLY_MEADOW_OUTPUT")
            ?? throw new InvalidOperationException("Missing output folder.");
        EditorSceneManager.OpenScene(Updated, OpenSceneMode.Single);
        CaptureViews(output);
        EditorSceneManager.OpenScene(Updated, OpenSceneMode.Single);
        Debug.Log("PAINTERLY_MEADOW_RECAPTURE_OK");
    }

    private static void CaptureViews(string output)
    {
        DrawAt(8f, output, "Unity_Co_Dan_Lien_0800.png");
        DrawAt(17.75f, output, "Unity_Co_Dan_Lien_1745.png");
    }

    public static void OpenForReview()
    {
        EditorSceneManager.OpenScene(Updated, OpenSceneMode.Single);
        double readyAfter = EditorApplication.timeSinceStartup + 2.0;
        void EnterReview()
        {
            if (EditorApplication.timeSinceStartup < readyAfter)
                return;

            EditorApplication.update -= EnterReview;
            SessionState.SetBool(ReviewPending, true);
            EditorApplication.EnterPlaymode();
        }
        EditorApplication.update += EnterReview;
    }

    private static void FocusGame(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(ReviewPending, false))
            return;
        SessionState.SetBool(ReviewPending, false);
        UnityEngine.Object.FindAnyObjectByType<MeadowDaylight>().SetHour(8f);
        var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        if (gameView != null)
            EditorWindow.GetWindow(gameView).Focus();
        Debug.Log("PAINTERLY_MEADOW_LIVE");
    }

    private static void DrawAt(float hour, string output, string file)
    {
        var clock = UnityEngine.Object.FindAnyObjectByType<MeadowDaylight>();
        clock.SetHour(hour);
        var cam = Camera.main;
        cam.GetComponent<FollowPixels>().enabled = false;
        cam.GetComponent<PixelPerfectCamera>().enabled = false;
        var player = UnityEngine.Object.FindAnyObjectByType<OverworldWalker>().transform;
        Vector3 position = player.position + new Vector3(0, .5f, -10f);
        cam.transform.position = new Vector3(Mathf.Round(position.x * 32f) / 32f,
            Mathf.Round(position.y * 32f) / 32f, position.z);
        cam.orthographicSize = 5.625f;
        cam.aspect = 16f / 9f;
        cam.rect = new Rect(0f, 0f, 1f, 1f);
        var frame = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        var savedTarget = RenderTexture.active;
        var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
        try
        {
            frame.Create();
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = frame };
            RenderPipeline.SubmitRenderRequest(cam, request);
            RenderPipeline.SubmitRenderRequest(cam, request);
            RenderTexture.active = frame;
            image.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
            image.Apply();
            if (image.GetPixels32().All(p => p.Equals(default(Color32))))
                throw new InvalidDataException("No image was rendered.");
            File.WriteAllBytes(Path.Combine(output, file), image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = savedTarget;
            frame.Release();
            UnityEngine.Object.DestroyImmediate(frame);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
