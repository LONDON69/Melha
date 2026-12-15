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
/// Menu: Melha > Build Game Scene. Runs automatically the first time the project opens.
/// </summary>
[InitializeOnLoad]
public static class MelhaBuilder
{
    const string Root = "Assets/Melha";
    const string ScenePath = Root + "/Scenes/Melha.unity";

    static MelhaBuilder() { EditorApplication.delayCall += AutoBuild; }

    static void AutoBuild()
    {
        if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += AutoBuild; return; }
        Build();
    }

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
        { "Glass",    new MatDef(new Color(0.8f, 0.93f, 1f), 0f, 0.95f, 0.28f) },
        { "Metal",    new MatDef(new Color(0.85f, 0.86f, 0.88f), 1f, 0.85f) },
        { "Hole",     new MatDef(new Color(0.03f, 0.03f, 0.03f), 0f, 0.4f) },
        { "SaltFill", new MatDef(new Color(0.97f, 0.97f, 0.97f), 0f, 0.2f) },
        { "Sugar",    new MatDef(new Color(1f, 0.86f, 0.5f), 0f, 0.85f, 1f, 1.6f) },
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
        bc.isTrigger = true; bc.size = Vector3.one * 1.7f;
        root.AddComponent<SugarPickup>();
        var v = Spawn("Sugar", root.transform.position, Vector3.zero, 0.7f, Fit.Height, root.transform, false);
        v.transform.position = new Vector3(x, y + 0.9f - 0.35f, z);
        sugarCount++;
    }

    static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{n}.wav");

    // ------------------------------------------------------------------ build
    [MenuItem("Melha/Build Game Scene")]
    public static void Build()
    {
        mats.Clear(); sugarCount = 0;
        Directory.CreateDirectory($"{Root}/Materials");
        Directory.CreateDirectory($"{Root}/Scenes");

        // make sure models use our import settings
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { $"{Root}/Models" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var mi = AssetImporter.GetAtPath(p) as ModelImporter;
            if (mi && (mi.materialImportMode != ModelImporterMaterialImportMode.None || !mi.bakeAxisConversion))
            { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.bakeAxisConversion = true; mi.SaveAndReimport(); }
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- environment
        var sky = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/Sky.mat");
        if (sky == null) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, $"{Root}/Materials/Sky.mat"); }
        sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/kiara_interior_4k.exr"));
        sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f); sky.SetFloat("_Exposure", 1.1f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.8f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.56f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.32f, 0.26f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0022f;
        RenderSettings.fogColor = new Color(0.78f, 0.72f, 0.65f);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1.35f; sun.color = new Color(1f, 0.95f, 0.88f);
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.85f;
        sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

        var probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>();
        probe.transform.position = new Vector3(0f, 12f, 94f);
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(140f, 90f, 300f);
        probe.resolution = 256;

        // post processing
        string profPath = $"{Root}/Materials/MelhaVolume.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, profPath);
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.7f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.6f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.25f); vig.smoothness.Override(0.4f);
            var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(12f); ca.contrast.Override(8f);
            foreach (var comp in prof.components) AssetDatabase.AddObjectToAsset(comp, prof);
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();
        }
        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = prof;

        // ---------- kitchen
        var lvl = new GameObject("Level").transform;
        var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "Table"; table.transform.SetParent(lvl);
        table.transform.position = new Vector3(0f, -1.5f, 94f);
        table.transform.localScale = new Vector3(36f, 3f, 212f);
        var tw = Mat("TableWood"); tw.SetTextureScale("_BaseMap", new Vector2(6f, 30f));
        table.GetComponent<Renderer>().sharedMaterial = tw;

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Kitchen Floor"; floor.transform.SetParent(lvl);
        floor.transform.position = new Vector3(0f, -70f, 94f); floor.transform.localScale = new Vector3(80f, 1f, 80f);
        floor.GetComponent<Renderer>().sharedMaterial = Mat("Floor");
        Object.DestroyImmediate(floor.GetComponent<Collider>());

        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Kitchen Wall"; wall.transform.SetParent(lvl);
        wall.transform.position = new Vector3(0f, 40f, 290f); wall.transform.localScale = new Vector3(700f, 240f, 2f);
        wall.GetComponent<Renderer>().sharedMaterial = Mat("Brick");
        Object.DestroyImmediate(wall.GetComponent<Collider>());

        var props = new GameObject("Props").transform; props.SetParent(lvl);
        var hazards = new GameObject("Hazards").transform; hazards.SetParent(lvl);
        var sugars = new GameObject("Sugar Crystals").transform; sugars.SetParent(lvl);

        // --- start area
        Spawn("PH_SaltBox", new Vector3(-9f, 0f, -4f), new Vector3(0f, 30f, 90f), 12f, Fit.Max, props);
        Spawn("Mug", new Vector3(12.5f, 0f, -8f), new Vector3(0f, 200f, 0f), 10f, Fit.Height, props);
        SugarAt(sugars, 0f, 0f, 7f); SugarAt(sugars, 0f, 0f, 11f);

        // --- section 1: cutting board, fruit and a plate
        var board = Spawn("PH_CuttingBoard", new Vector3(5f, 0f, 26f), new Vector3(0f, 90f, 0f), 18f, Fit.Max, props);
        float boardTop = GetBounds(board).max.y;
        SugarAt(sugars, 5f, boardTop, 21f); SugarAt(sugars, 5f, boardTop, 26f); SugarAt(sugars, 5f, boardTop, 31f);
        Spawn("Spoon", new Vector3(-6f, 0f, 10f), new Vector3(0f, 30f, 0f), 14f, Fit.Max, props);
        Spawn("PH_Apple", new Vector3(-10f, 0f, 22f), Vector3.zero, 8f, Fit.Height, props);
        Spawn("PH_Avocado", new Vector3(-12f, 0f, 33f), new Vector3(0f, 40f, 0f), 11f, Fit.Height, props);
        Spawn("PH_Milk", new Vector3(14f, 0f, 38f), new Vector3(0f, 20f, 0f), 14f, Fit.Height, props);
        var plate = Spawn("Plate", new Vector3(-6f, 0f, 45f), Vector3.zero, 18f, Fit.Max, props);
        SugarAt(sugars, -6f, 0.25f, 45f);
        Spawn("Fork", new Vector3(8f, 0f, 45f), new Vector3(0f, 100f, 0f), 15f, Fit.Max, props);

        // --- section 2: taps and water drops
        var dropT = Spawn("WaterDrop", new Vector3(0f, -200f, 0f), Vector3.zero, 1.3f, Fit.Height, hazards, false);
        dropT.name = "WaterDrop (template)";
        var sc = dropT.AddComponent<SphereCollider>(); sc.isTrigger = true;
        var drb = dropT.AddComponent<Rigidbody>(); drb.isKinematic = true; drb.useGravity = false;
        dropT.AddComponent<FallingDrop>();
        dropT.SetActive(false);
        MakeTap(hazards, new Vector3(18.5f, 0f, 58f), 90f, dropT, 1.5f);   // spout points to -X (over the table)
        MakeTap(hazards, new Vector3(-18.5f, 0f, 72f), -90f, dropT, 1.3f);
        Spawn("PH_Beans", new Vector3(-11f, 0f, 56f), Vector3.zero, 9f, Fit.Height, props);
        Spawn("PH_Tomatoes", new Vector3(10f, 0f, 66f), new Vector3(0f, 60f, 0f), 8f, Fit.Height, props);
        SugarAt(sugars, 0f, 0f, 54f); SugarAt(sugars, 4f, 0f, 62f); SugarAt(sugars, -4f, 0f, 67f); SugarAt(sugars, 0f, 0f, 77f);

        // --- section 3: chopping knives
        float[] kz = { 90f, 99f, 108f };
        for (int i = 0; i < kz.Length; i++)
        {
            var knife = Spawn("Knife", new Vector3(0f, 0f, kz[i]), new Vector3(0f, i % 2 == 0 ? 0f : 180f, 0f), 30f, Fit.Max, hazards, false);
            foreach (var mf in knife.GetComponentsInChildren<MeshFilter>())
            { var bc = mf.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; }
            var krb = knife.AddComponent<Rigidbody>(); krb.isKinematic = true; krb.useGravity = false;
            var kc = knife.AddComponent<KnifeChopper>(); kc.offset = i * 0.95f;
            Spawn("PH_CanMilk", new Vector3(-16.4f, 0f, kz[i]), new Vector3(0f, i * 50f, 0f), 4.2f, Fit.Max, props);
            Spawn("PH_CanMilk", new Vector3(16.4f, 0f, kz[i]), new Vector3(0f, i * 70f, 0f), 4.2f, Fit.Max, props);
        }
        SugarAt(sugars, -5f, 0f, 94.5f); SugarAt(sugars, 5f, 0f, 103.5f); SugarAt(sugars, 0f, 0f, 113f);

        // --- section 4: hot frying pan
        var pan = Spawn("FryingPan", new Vector3(0f, 0f, 134f), Vector3.zero, 41.9f, Fit.Max, hazards);
        var panBody = FindPart(pan, "Pan__");
        if (panBody)
        {
            var hs = panBody.gameObject.AddComponent<HotSurface>();
            hs.glowRenderer = panBody.GetComponent<Renderer>();
        }
        Spawn("PH_Sardines", new Vector3(0f, 0f, 117.2f), Vector3.zero, 9f, Fit.Max, props);
        Vector3[] tins = { new Vector3(0f, 0.25f, 126.5f), new Vector3(-2.5f, 0.25f, 131.5f), new Vector3(1f, 0.25f, 136.5f), new Vector3(-1f, 0.25f, 141.5f) };
        foreach (var t in tins) Spawn("PH_CanFish", t, new Vector3(0f, t.z * 13f, 0f), 4.6f, Fit.Max, props);
        SugarAt(sugars, -2.5f, 2.1f, 131.5f); SugarAt(sugars, -1f, 2.1f, 141.5f);
        float[] cz = { 123.5f, 128.8f, 134.1f, 139.4f, 144.7f };
        for (int i = 0; i < cz.Length; i++)
        {
            Spawn(i % 2 == 0 ? "PH_Beans" : "PH_Tomatoes", new Vector3(-15.6f, 0f, cz[i]), new Vector3(0f, i * 40f, 0f), i % 2 == 0 ? 9f : 7f, Fit.Height, props);
            if (i == 2) continue; // the pan handle is here
            Spawn(i % 2 == 0 ? "PH_Tomatoes" : "PH_Beans", new Vector3(15.6f, 0f, cz[i]), new Vector3(0f, i * 65f, 0f), i % 2 == 0 ? 7f : 9f, Fit.Height, props);
        }
        Spawn("PH_CanMilk", new Vector3(14.3f, 0f, 134.1f), Vector3.zero, 2.6f, Fit.Max, props);
        Spawn("PH_CanMilk", new Vector3(16.9f, 0f, 134.1f), new Vector3(0f, 90f, 0f), 2.6f, Fit.Max, props);
        SugarAt(sugars, 0f, 0f, 151f);

        // --- section 5: the blender
        var mixer = Spawn("Mixer", new Vector3(7.5f, 0f, 166f), new Vector3(0f, -30f, 0f), 22f, Fit.Height, hazards);
        var mv = mixer.AddComponent<MixerVortex>();
        mv.blades = FindPart(mixer, "Blades__");
        Spawn("PH_Milk", new Vector3(-11f, 0f, 166f), new Vector3(0f, 80f, 0f), 14f, Fit.Height, props);
        Spawn("PH_Beans", new Vector3(-16f, 0f, 166f), Vector3.zero, 9f, Fit.Height, props);
        SugarAt(sugars, -4f, 0f, 160f); SugarAt(sugars, -5f, 0f, 171f); SugarAt(sugars, 0.5f, 0f, 166f);

        // --- goal: the salt shaker
        var shaker = Spawn("SaltShaker", new Vector3(0f, 0f, 188f), Vector3.zero, 18f, Fit.Height, lvl);
        shaker.name = "Salt Shaker (GOAL)";
        var goalT = new GameObject("Goal Trigger");
        goalT.transform.SetParent(shaker.transform.parent);
        goalT.transform.position = new Vector3(0f, 2f, 188f);
        var gbc = goalT.AddComponent<BoxCollider>(); gbc.isTrigger = true; gbc.size = new Vector3(13.5f, 4f, 13.5f);
        var goal = goalT.AddComponent<Goal>();
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Goal Glow"; Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.transform.SetParent(goalT.transform);
        ring.transform.position = new Vector3(0f, 0.02f, 188f);
        ring.transform.localScale = new Vector3(15f, 0.01f, 15f);
        ring.GetComponent<Renderer>().sharedMaterial = Mat("GoalGlow");
        ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        goal.glow = ring.transform;
        SugarAt(sugars, 0f, 0f, 177f); SugarAt(sugars, -3f, 0f, 181f);
        Spawn("PH_Apple", new Vector3(12f, 0f, 186f), new Vector3(0f, 120f, 0f), 8f, Fit.Height, props);
        Spawn("PH_Avocado", new Vector3(-12f, 0f, 190f), new Vector3(0f, -20f, 0f), 11f, Fit.Height, props);
        Spawn("PH_SaltBox", new Vector3(11f, 0f, 196f), new Vector3(0f, -15f, 0f), 13f, Fit.Height, props);
        Spawn("Plate", new Vector3(-10f, 0f, 176f), Vector3.zero, 14f, Fit.Max, props);

        // ---------- player
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0f, 0.05f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.5f, 0f);
        cc.stepOffset = 0.4f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
        var prb = player.AddComponent<Rigidbody>(); prb.isKinematic = true; prb.useGravity = false;
        var vis = Spawn("SaltGrain", player.transform.position, Vector3.zero, 1f, Fit.Height, player.transform, false);
        vis.name = "Visual";
        SetLayer(player, 2);
        var pc = player.AddComponent<PlayerController>();
        pc.visual = vis.transform;
        var siz = player.AddComponent<AudioSource>();
        siz.clip = Clip("sfx_sizzle"); siz.loop = true; siz.playOnAwake = false; siz.volume = 0.45f;
        pc.sizzle = siz;

        // ---------- camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000f;
        camGo.AddComponent<AudioListener>();
        var ucd = cam.GetUniversalAdditionalCameraData();
        ucd.renderPostProcessing = true;
        ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var follow = camGo.AddComponent<CameraFollow>();
        follow.target = player.transform;
        camGo.transform.position = new Vector3(0f, 4f, -8f);
        camGo.transform.LookAt(player.transform.position + Vector3.up);

        // ---------- game manager + audio
        var gmGo = new GameObject("Game Manager");
        var gm = gmGo.AddComponent<GameManager>();
        gm.player = pc; gm.cam = follow; gm.sugarTotal = sugarCount;
        gm.particleMat = ParticleMaterial();
        var music = gmGo.AddComponent<AudioSource>();
        music.clip = Clip("music_loop"); music.loop = true; music.playOnAwake = false; music.volume = 0.32f;
        var sfx = gmGo.AddComponent<AudioSource>(); sfx.playOnAwake = false;
        gm.music = music; gm.sfx = sfx;
        gm.clipJump = Clip("sfx_jump"); gm.clipPickup = Clip("sfx_pickup"); gm.clipDrop = Clip("sfx_drop");
        gm.clipHurt = Clip("sfx_hurt"); gm.clipWin = Clip("sfx_win"); gm.clipLose = Clip("sfx_lose");

        BuildUI(gm);

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log($"Melha: game scene built ({sugarCount} sugar crystals). Press Play!");
    }

    static void MakeTap(Transform parent, Vector3 pos, float yaw, GameObject dropT, float interval)
    {
        var tap = Spawn("Tap", pos, new Vector3(0f, yaw, 0f), 34f, Fit.Height, parent);
        var tip = FindPart(tap, "SpoutTip");
        var em = new GameObject("Drop Emitter").transform;
        em.SetParent(tap.transform, true);
        if (tip)
        {
            var b = tip.GetComponent<Renderer>().bounds;
            em.position = new Vector3(b.center.x, b.min.y - 0.6f, b.center.z);
        }
        else em.position = pos + Vector3.up * 22f;
        var wd = tap.AddComponent<WaterDropper>();
        wd.emitter = em; wd.dropTemplate = dropT; wd.interval = interval;
        wd.puddleMat = Mat("Puddle"); wd.shadowMat = Mat("Shadow");
    }

    // ------------------------------------------------------------------ UI
    static Font fontBold, fontMed;
    static Sprite rounded;

    static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static Image Panel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color c, bool round = true)
    {
        var rt = Rect(name, parent, aMin, aMax, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c; img.raycastTarget = false;
        if (round && rounded) { img.sprite = rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.35f; }
        return img;
    }

    static Text Label(string name, Transform parent, string text, int size, bool bold, Color c, TextAnchor align,
        Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sz, bool outline = true)
    {
        var rt = Rect(name, parent, aMin, aMax, pivot, pos, sz);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = bold ? fontBold : fontMed; t.fontSize = size; t.color = c; t.alignment = align; t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false; t.supportRichText = true;
        if (outline)
        {
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(3f, -3f);
        }
        return t;
    }

    static readonly Vector2 C = new Vector2(0.5f, 0.5f);

    static void BuildUI(GameManager gm)
    {
        fontBold = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/Fredoka-Bold.ttf");
        fontMed = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/Fredoka-Medium.ttf");
        rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var canvasGo = new GameObject("UI", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        var ct = canvasGo.transform;
        Color white = Color.white, sugarC = new Color(1f, 0.85f, 0.45f), saltBlue = new Color(0.55f, 0.8f, 1f);
        Color glass = new Color(0.05f, 0.08f, 0.14f, 0.55f);

        // flash overlay
        var flash = Panel("Flash", ct, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0f), false);
        gm.flash = flash;

        // HUD
        var hud = Rect("HUD", ct, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero);
        gm.hudPanel = hud.gameObject;
        var saltBox = Panel("Salt Panel", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(420f, 78f), glass);
        Label("Salt Label", saltBox.transform, "SALT", 32, true, saltBlue, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(110f, 0f));
        var barBg = Panel("Bar BG", saltBox.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(128f, 0f), new Vector2(266f, 30f), new Color(1f, 1f, 1f, 0.18f));
        var fill = Panel("Bar Fill", barBg.transform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.88f, 0.96f, 1f));
        fill.rectTransform.offsetMin = new Vector2(3f, 3f); fill.rectTransform.offsetMax = new Vector2(-3f, -3f);
        gm.saltFill = fill.rectTransform; gm.saltFillImage = fill;

        var timeBox = Panel("Timer Panel", hud, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(210f, 78f), glass);
        gm.timerText = Label("Timer", timeBox.transform, "3:00", 50, true, white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero);

        var sugarBox = Panel("Sugar Panel", hud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(300f, 78f), glass);
        gm.sugarText = Label("Sugar", sugarBox.transform, "Sugar 0/0", 36, true, sugarC, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero);

        gm.toastText = Label("Toast", hud, "", 52, true, white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), C, Vector2.zero, new Vector2(1500f, 90f));
        Label("Controls Hint", hud, "WASD  move    SPACE  jump    MOUSE  look    C  center camera    R  restart    ESC  free mouse", 24, false, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1400f, 40f));

        // TITLE
        var title = Panel("Title Screen", ct, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero, new Color(0.03f, 0.05f, 0.1f, 0.45f), false);
        gm.titlePanel = title.gameObject;
        Label("Game Name", title.transform, "MELHA", 190, true, white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), C, Vector2.zero, new Vector2(1400f, 230f));
        Label("Arabic Name", title.transform, "ﺔﺤﻠﻣ", 90, true, saltBlue, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.565f), new Vector2(0.5f, 0.565f), C, Vector2.zero, new Vector2(800f, 120f));
        Label("Tagline", title.transform, "A tiny grain of salt.  A giant kitchen.", 44, false, white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f), C, Vector2.zero, new Vector2(1400f, 70f));
        var box = Panel("How To Play", title.transform, new Vector2(0.5f, 0.29f), new Vector2(0.5f, 0.29f), C, Vector2.zero, new Vector2(980f, 230f), glass);
        Label("How To Play Text", box.transform,
            "<b>WASD</b>  move      <b>SPACE</b>  jump      <b>MOUSE</b>  look\n\nGet back to the <color=#9fd3ff>salt shaker</color>. Collect <color=#ffd873>sugar</color>.\nAvoid water drops, knives, the hot pan and the blender!",
            30, false, white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, C, Vector2.zero, new Vector2(-40f, -30f), false);
        var press = Label("Press Start", title.transform, "Press SPACE to start", 54, true, sugarC, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), C, Vector2.zero, new Vector2(1000f, 80f));
        press.gameObject.AddComponent<Blink>();

        // WIN
        var win = Panel("Win Screen", ct, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero, new Color(0.05f, 0.1f, 0.05f, 0.45f), false);
        gm.winPanel = win.gameObject;
        Label("Win Title", win.transform, "YOU MADE IT HOME!", 120, true, sugarC, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), C, Vector2.zero, new Vector2(1700f, 160f));
        var wb = Panel("Stats Box", win.transform, new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), C, Vector2.zero, new Vector2(760f, 230f), glass);
        gm.winStatsText = Label("Stats", wb.transform, "", 40, false, white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero);
        var w2 = Label("Again", win.transform, "Press R to play again", 46, true, white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.15f), C, Vector2.zero, new Vector2(1000f, 80f));
        w2.gameObject.AddComponent<Blink>();

        // LOSE
        var lose = Panel("Lose Screen", ct, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero, new Color(0.1f, 0.04f, 0.06f, 0.5f), false);
        gm.losePanel = lose.gameObject;
        Label("Lose Title", lose.transform, "YOU DISSOLVED...", 120, true, saltBlue, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), C, Vector2.zero, new Vector2(1700f, 160f));
        gm.loseReasonText = Label("Reason", lose.transform, "", 46, false, white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.47f), new Vector2(0.5f, 0.47f), C, Vector2.zero, new Vector2(1500f, 80f));
        var l2 = Label("Retry", lose.transform, "Press R to try again", 46, true, sugarC, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), C, Vector2.zero, new Vector2(1000f, 80f));
        l2.gameObject.AddComponent<Blink>();

        hud.gameObject.SetActive(false);
        win.gameObject.SetActive(false);
        lose.gameObject.SetActive(false);
    }
}
