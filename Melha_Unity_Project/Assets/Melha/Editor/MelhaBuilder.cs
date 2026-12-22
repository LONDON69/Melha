using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Melha;

/// <summary>
/// Builds the whole Melha game scene from the Blender models: level, hazards, lights, camera and UI.
/// Menu: Melha > Build All Scenes. 
/// </summary>
public static partial class MelhaBuilder
{
    const string Root = "Assets/Melha";

    // ------------------------------------------------------------------ materials
    struct MatDef
    {
        public Color color; public float metal, smooth, alpha, emission; public string tex; public Vector2 tiling;
        public MatDef(Color c, float m, float s, float a = 1f, float e = 0f, string t = null, float tile = 1f)
        { color = c; metal = m; smooth = s; alpha = a; emission = e; tex = t; tiling = new Vector2(tile, tile); }
    }

    static readonly Dictionary<string, MatDef> Defs = new Dictionary<string, MatDef>
    {
        { "Salt",     new MatDef(new Color(0.95f, 0.97f, 1f), 0f, 0.75f) },
        { "Eye",      new MatDef(new Color(0.02f, 0.02f, 0.03f), 0f, 0.85f) },
        { "EyeShine", new MatDef(Color.white, 0f, 0.8f, 1f, 1.2f) },
        { "Cheek",    new MatDef(new Color(1f, 0.45f, 0.55f), 0f, 0.4f) },
        { "Mouth",    new MatDef(new Color(0.3f, 0.05f, 0.08f), 0f, 0.5f) },
        { "Glass",    new MatDef(new Color(0.55f, 0.8f, 1f), 0f, 0.95f, 0.38f) },
        { "Metal",    new MatDef(new Color(0.85f, 0.86f, 0.88f), 1f, 0.85f) },
        { "Hole",     new MatDef(new Color(0.03f, 0.03f, 0.03f), 0f, 0.4f) },
        { "SaltFill", new MatDef(new Color(0.97f, 0.97f, 0.97f), 0f, 0.2f) },
        { "Sugar",    new MatDef(new Color(1f, 0.62f, 0.1f), 0f, 0.85f, 1f, 0.55f) },
        { "Water",    new MatDef(new Color(0.25f, 0.6f, 1f), 0f, 0.95f, 0.7f) },
        { "Steel",    new MatDef(new Color(0.78f, 0.8f, 0.83f), 1f, 0.75f) },
        { "Handle",   new MatDef(new Color(0.08f, 0.06f, 0.05f), 0f, 0.45f) },
        { "PanBlack", new MatDef(new Color(0.07f, 0.07f, 0.08f), 0.3f, 0.55f, 1f, 0.01f) },
        { "BaseRed",  new MatDef(new Color(0.85f, 0.15f, 0.15f), 0f, 0.65f) },
        { "Knob",     new MatDef(new Color(0.12f, 0.12f, 0.13f), 0.2f, 0.6f) },
        { "Ceramic",  new MatDef(new Color(0.95f, 0.95f, 0.92f), 0f, 0.85f) },
        { "CupTeal",  new MatDef(new Color(0.1f, 0.62f, 0.62f), 0f, 0.7f) },
        { "Puddle",   new MatDef(new Color(0.3f, 0.6f, 1f), 0f, 0.95f, 0.55f) },
        { "Shadow",   new MatDef(new Color(0.05f, 0.15f, 0.35f), 0f, 0f, 0.35f) },
        { "GoalGlow", new MatDef(new Color(1f, 0.85f, 0.35f), 0f, 0.5f, 0.35f, 2.5f) },
        { "TableWood",new MatDef(Color.white, 0f, 0.45f, 1f, 0f, "old_wooden_floor_03") },
        { "Floor",    new MatDef(new Color(0.8f, 0.75f, 0.7f), 0f, 0.4f, 1f, 0f, "old_wooden_floor_03", 30f) },
        { "Brick",    new MatDef(new Color(0.9f, 0.88f, 0.85f), 0f, 0.15f, 1f, 0f, "patterned_brick_floor", 12f) },
        { "Tex_Apple",    new MatDef(Color.white, 0f, 0.55f, 1f, 0f, "food_apple_01") },
        { "Tex_Avocado",  new MatDef(Color.white, 0f, 0.35f, 1f, 0f, "food_avocado_01") },
        { "Tex_LongLife", new MatDef(Color.white, 0.4f, 0.55f, 1f, 0f, "long_life_food") },
        { "Tex_Cans",     new MatDef(Color.white, 0.5f, 0.5f, 1f, 0f, "russian_food_cans_01") },
        { "Tex_Board",    new MatDef(Color.white, 0f, 0.35f, 1f, 0f, "wooden_cutting_board") },
        { "AntRed",   new MatDef(new Color(0.85f, 0.18f, 0.12f), 0f, 0.8f) },
        { "AntDark",  new MatDef(new Color(0.22f, 0.05f, 0.05f), 0f, 0.6f) },
        { "Sponge",   new MatDef(new Color(1f, 0.82f, 0.22f), 0f, 0.1f) },
        { "Scrub",    new MatDef(new Color(0.2f, 0.72f, 0.38f), 0f, 0.1f) },
        { "Cookie",   new MatDef(new Color(0.85f, 0.56f, 0.27f), 0f, 0.2f) },
        { "Choco",    new MatDef(new Color(0.22f, 0.1f, 0.05f), 0f, 0.7f) },
        { "WoodLight",new MatDef(new Color(0.9f, 0.66f, 0.4f), 0f, 0.5f) },
        { "FlagRed",  new MatDef(new Color(0.95f, 0.25f, 0.28f), 0f, 0.4f, 1f, 0.25f) },
        { "FlagGreen",new MatDef(new Color(0.25f, 0.95f, 0.4f), 0f, 0.4f, 1f, 0.9f) },
        { "Tray",     new MatDef(new Color(0.55f, 0.57f, 0.62f), 0.7f, 0.6f, 1f, 0f, "steel") },
        { "TileTeal", new MatDef(Color.white, 0f, 0.8f, 1f, 0f, "tile_teal") },
        { "TilePurple",new MatDef(Color.white, 0f, 0.75f, 1f, 0f, "tile_purple") },
        { "WoodNight",new MatDef(new Color(0.72f, 0.58f, 0.95f), 0f, 0.5f, 1f, 0f, "old_wooden_floor_03") },
        { "OvenMetal",new MatDef(new Color(0.62f, 0.5f, 0.46f), 0.5f, 0.5f, 1f, 0f, "steel") },
        { "OvenWall", new MatDef(new Color(0.2f, 0.12f, 0.12f), 0.3f, 0.45f, 1f, 0f, "steel") },
        { "HotPlate", new MatDef(new Color(0.5f, 0.1f, 0.05f), 0.2f, 0.5f, 1f, 1.2f) },
        { "Coil",     new MatDef(new Color(1f, 0.3f, 0.06f), 0f, 0.5f, 1f, 5f) },
        { "Flame",    new MatDef(new Color(1f, 0.5f, 0.1f), 0f, 0.2f, 0.75f, 5f) },
        { "Burner",   new MatDef(new Color(0.12f, 0.1f, 0.1f), 0.6f, 0.5f, 1f, 0.05f) },
        { "Bubble",   new MatDef(new Color(0.85f, 0.97f, 1f), 0f, 0.98f, 0.22f) },
        { "NeonPink", new MatDef(new Color(1f, 0.3f, 0.75f), 0f, 0.5f, 1f, 3f) },
        { "NeonBlue", new MatDef(new Color(0.3f, 0.65f, 1f), 0f, 0.5f, 1f, 3f) },
        { "Stripe",   new MatDef(new Color(1f, 0.8f, 0.2f), 0f, 0.5f, 1f, 0.3f) },
        { "SeaWater", new MatDef(new Color(0.12f, 0.62f, 0.78f), 0f, 0.95f, 0.82f) },
        { "Ember",    new MatDef(Color.white, 0f, 0.1f, 1f, 0f, "ember") },
    };

    // model -> material key for single-mesh models (Unity names those after the file)
    static readonly Dictionary<string, string> SingleMeshKey = new Dictionary<string, string>
    {
        { "Sugar", "Sugar" }, { "WaterDrop", "Water" }, { "Plate", "Ceramic" }, { "Spoon", "Steel" },
        { "Fork", "Steel" }, { "Mug", "CupTeal" },
        { "PH_Apple", "Tex_Apple" }, { "PH_Avocado", "Tex_Avocado" },
        { "PH_Beans", "Tex_LongLife" }, { "PH_Milk", "Tex_LongLife" }, { "PH_Sardines", "Tex_LongLife" }, { "PH_Tomatoes", "Tex_LongLife" },
        { "PH_CanMilk", "Tex_Cans" }, { "PH_CanFish", "Tex_Cans" }, { "PH_SaltBox", "Tex_Cans" },
        { "PH_CuttingBoard", "Tex_Board" },
    };

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static Material Mat(string key)
    {
        if (mats.TryGetValue(key, out var m) && m) return m;
        string path = $"{Root}/Materials/{key}.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool unlit = key == "Shadow";
        var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else m.shader = shader;
        var d = Defs.ContainsKey(key) ? Defs[key] : new MatDef(Color.magenta, 0f, 0.5f);
        var c = d.color; c.a = d.alpha;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Metallic", d.metal);
        m.SetFloat("_Smoothness", d.smooth);
        if (d.tex != null)
        {
            var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{d.tex}_diff.jpg");
            m.SetTexture("_BaseMap", diff);
            m.SetTextureScale("_BaseMap", d.tiling);
            string np = $"{Root}/Textures/{d.tex}_normal.png";
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(np);
            if (nrm)
            {
                var ti = AssetImporter.GetAtPath(np) as TextureImporter;
                if (ti && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(np); }
                m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f);
            }
        }
        if (key == "SeaWater") { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/water_normal.png")); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.1f); m.SetTextureScale("_BaseMap", new Vector2(14f, 40f)); }
        if (key == "Ember")
        {
            m.SetTextureScale("_BaseMap", new Vector2(8f, 26f)); m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/ember_diff.jpg")); m.SetColor("_EmissionColor", Color.white * 2.4f);
        }
        if (d.emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(d.color.r, d.color.g, d.color.b) * d.emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
        }
        if (d.alpha < 1f) SetTransparent(m);
        EditorUtility.SetDirty(m);
        mats[key] = m;
        return m;
    }

    static void SetTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("ShadowCaster", false);
    }

    static Material ParticleMaterial()
    {
        string texPath = $"{Root}/Textures/fx_circle.png";
        if (!File.Exists(texPath))
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f)) / 32f;
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            AssetDatabase.ImportAsset(texPath);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        string path = $"{Root}/Materials/Particle.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        SetTransparent(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ spawning
    enum Fit { Height, Max }

    static Bounds GetBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject Spawn(string model, Vector3 pos, Vector3 euler, float size, Fit fit, Transform parent, bool collide = true)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{model}.fbx");
        if (src == null) { Debug.LogError("Melha: missing model " + model); return new GameObject(model + "_MISSING"); }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = model;
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.Euler(euler) * go.transform.rotation;

        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            string n = r.gameObject.name;
            string key = n.Contains("__") ? n.Substring(n.IndexOf("__") + 2) : null;
            if (key == null || key == "Tex") SingleMeshKey.TryGetValue(model, out key);
            if (key == null) key = "Steel";
            var m = Mat(key);
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
            if (key == "Glass" || key == "Water") r.shadowCastingMode = ShadowCastingMode.Off;
        }

        var b = GetBounds(go);
        float cur = fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (cur > 0.0001f) go.transform.localScale *= size / cur;
        b = GetBounds(go);
        go.transform.position = pos + new Vector3(0f, -b.min.y, 0f);

        if (collide)
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
        return go;
    }

    static Transform FindPart(GameObject go, string prefix)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>())
            if (t.name.StartsWith(prefix)) return t;
        return null;
    }

    static void SetLayer(GameObject go, int layer)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static int sugarCount;

    static void SugarAt(Transform parent, float x, float y, float z)
    {
        var root = new GameObject("Sugar");
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(x, y + 0.9f, z);
        var bc = root.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.size = Vector3.one * 2.3f;
        root.AddComponent<SugarPickup>();
        var v = Spawn("Sugar", root.transform.position, Vector3.zero, 0.7f, Fit.Height, root.transform, false);
        v.transform.position = new Vector3(x, y + 0.9f - 0.35f, z);
        sugarCount++;
    }

    static AudioClip Clip(string n)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{n}.wav"); if (!c) c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{n}.ogg");
        if (!c) Debug.LogError("Melha: missing sound " + n); return c;
    }

    // ------------------------------------------------------------------ build
}
