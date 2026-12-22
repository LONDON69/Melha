using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Melha;

/// <summary>The four levels. Each one is laid out in code from the Blender models.</summary>
public static partial class MelhaBuilder
{
    static Transform world, props, hazards, sugars; static LevelPath path; static GameManager gm; static PlayerController pc;
    static GameObject dropT;

    [MenuItem("Melha/Build All Scenes")]
    public static void BuildAll()
    {
        mats.Clear(); Directory.CreateDirectory($"{Root}/Materials"); Directory.CreateDirectory($"{Root}/Scenes");
        TuneRenderPipeline();
        BuildMenu(); Level1(); Level2(); Level3(); Level4();
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene($"{Root}/Scenes/Menu.unity", true) };
        for (int i = 1; i <= 4; i++) list.Add(new EditorBuildSettingsScene($"{Root}/Scenes/Level{i}.unity", true));
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene($"{Root}/Scenes/Menu.unity");
        Debug.Log("Melha: all scenes built.");
    }

    static void TuneRenderPipeline()
    {
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (rp) { rp.shadowDistance = 75f; rp.msaaSampleCount = 4; EditorUtility.SetDirty(rp); }
    }

    // ------------------------------------------------------------------ helpers
    struct Look { public string sky; public Color ambSky, ambMid, ambGround, fog, sun; public float fogStart, fogEnd, sunPower, rot; public Vector3 sunDir; }

    static void Begin(int n, string name, string intro, Look k, float time, float par, float fallY, string fallText, string musicClip)
    {
        sugarCount = 0;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        world = new GameObject("Level").transform;
        props = Sub("Props"); hazards = Sub("Hazards"); sugars = Sub("Sugar");
        path = new GameObject("Level Path").AddComponent<LevelPath>();
        Atmosphere(k);

        var player = new GameObject("Player"); player.transform.position = new Vector3(0f, 0.05f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1f; cc.radius = 0.42f; cc.center = new Vector3(0f, 0.5f, 0f); cc.stepOffset = 0.45f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
        var rb = player.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var vis = Spawn("SaltGrain", player.transform.position, Vector3.zero, 1.1f, Fit.Height, player.transform, false); vis.name = "Visual";
        var trailGo = new GameObject("Trail"); trailGo.transform.SetParent(player.transform, false); trailGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        var tr = trailGo.AddComponent<TrailRenderer>(); tr.sharedMaterial = ParticleMaterial(); tr.time = 0.28f; tr.startWidth = 0.7f; tr.endWidth = 0f; tr.minVertexDistance = 0.15f;
        tr.startColor = new Color(1f, 1f, 1f, 0.35f); tr.endColor = new Color(0.7f, 0.9f, 1f, 0f); tr.shadowCastingMode = ShadowCastingMode.Off;
        SetLayer(player, 2);
        pc = player.AddComponent<PlayerController>(); pc.visual = vis.transform; pc.trail = tr;
        var sh = Disc("Blob Shadow", world, Vector3.zero, 1.2f, "Shadow"); pc.shadow = sh.transform;
        var siz = player.AddComponent<AudioSource>(); siz.clip = Clip("sfx_sizzle"); siz.loop = true; siz.playOnAwake = false; siz.volume = 0.45f; pc.sizzle = siz;

        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 55f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 900f; camGo.AddComponent<AudioListener>();
        var ucd = cam.GetUniversalAdditionalCameraData(); ucd.renderPostProcessing = true; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var follow = camGo.AddComponent<CameraFollow>(); follow.target = player.transform;

        var gmGo = new GameObject("Game Manager"); gm = gmGo.AddComponent<GameManager>();
        gm.level = n; gm.levelName = name; gm.intro = intro; gm.timeLimit = time; gm.parTime = par; gm.fallY = fallY; gm.fallText = fallText;
        gm.player = pc; gm.cam = follow; gm.particleMat = ParticleMaterial();
        gm.music = Src(gmGo, 0.42f); gm.music.clip = Clip(musicClip); gm.music.loop = true; gm.sfx = Src(gmGo, 1f); gm.pitched = Src(gmGo, 1f);
        gm.clipJump = Clip("sfx_jump"); gm.clipDouble = Clip("sfx_double"); gm.clipPickup = Clip("sfx_pickup"); gm.clipDrop = Clip("sfx_drop"); gm.clipHurt = Clip("sfx_hurt");
        gm.clipWin = Clip("sfx_win"); gm.clipLose = Clip("sfx_lose"); gm.clipClick = Clip("sfx_click"); gm.clipBounce = Clip("sfx_bounce"); gm.clipStar = Clip("sfx_star");
        gm.clipCheckpoint = Clip("sfx_checkpoint"); gm.clipStomp = Clip("sfx_stomp"); gm.clipCrumble = Clip("sfx_crumble"); gm.clipFire = Clip("sfx_fire");

        dropT = Spawn("WaterDrop", new Vector3(0f, -300f, 0f), Vector3.zero, 1.5f, Fit.Height, hazards, false); dropT.name = "WaterDrop (template)";
        var sc = dropT.AddComponent<SphereCollider>(); sc.isTrigger = true;
        var drb = dropT.AddComponent<Rigidbody>(); drb.isKinematic = true; drb.useGravity = false; dropT.AddComponent<FallingDrop>(); dropT.SetActive(false);
    }

    static void End(int n)
    {
        gm.sugarTotal = sugarCount; BuildHud(gm);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{Root}/Scenes/Level{n}.unity");
    }

    static AudioSource Src(GameObject g, float v) { var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.volume = v; return a; }
    static Transform Sub(string n) { var t = new GameObject(n).transform; t.SetParent(world, false); return t; }

    static void Atmosphere(Look k)
    {
        string p = $"{Root}/Materials/Sky_{k.sky}.mat"; var sky = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!sky) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, p); }
        sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/sky_{k.sky}.jpg")); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f); sky.SetFloat("_Rotation", k.rot); EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = k.ambSky; RenderSettings.ambientEquatorColor = k.ambMid; RenderSettings.ambientGroundColor = k.ambGround;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = k.fogStart; RenderSettings.fogEndDistance = k.fogEnd; RenderSettings.fogColor = k.fog;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = k.sun; sun.intensity = k.sunPower; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f; sun.transform.rotation = Quaternion.Euler(k.sunDir);
        var probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>(); probe.transform.position = new Vector3(0f, 9f, 60f); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.OnAwake; probe.size = new Vector3(300f, 200f, 700f); probe.resolution = 128;
        string profPath = $"{Root}/Materials/MelhaVolume2.asset"; var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (!prof)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, profPath);
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.9f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.65f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.5f);
            var ca = prof.Add<ColorAdjustments>(true); ca.saturation.Override(20f); ca.contrast.Override(10f); ca.postExposure.Override(0.1f);
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
        }
        var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
    }

    /// <summary>Box with soft rounded edges and textures in world size (no stretching).</summary>
    static Mesh BevelBox(Vector3 s, float b, float uv)
    {
        var v = new List<Vector3>(); var nrm = new List<Vector3>(); var uvs = new List<Vector2>(); var tri = new List<int>(); Vector3 h = s * 0.5f;
        int Idx(int cx, int cy, int cz, int axis) => (cx * 4 + cy * 2 + cz) * 3 + axis;
        for (int cx = 0; cx < 2; cx++) for (int cy = 0; cy < 2; cy++) for (int cz = 0; cz < 2; cz++) for (int a = 0; a < 3; a++)
        {
            Vector3 sg = new Vector3(cx * 2 - 1, cy * 2 - 1, cz * 2 - 1), p = Vector3.Scale(sg, h), n = Vector3.zero; n[a] = sg[a];
            for (int i = 0; i < 3; i++) if (i != a) p[i] -= sg[i] * b;
            v.Add(p); nrm.Add(n); uvs.Add((a == 0 ? new Vector2(p.z, p.y) : a == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) / uv);
        }
        void T(int i, int j, int k)
        {
            Vector3 n = Vector3.Cross(v[j] - v[i], v[k] - v[i]), o = nrm[i] + nrm[j] + nrm[k];
            if (Vector3.Dot(n, o) < 0f) (j, k) = (k, j); tri.Add(i); tri.Add(j); tri.Add(k);
        }
        void Q(int i, int j, int k, int l) { T(i, j, k); T(i, k, l); }
        for (int q = 0; q < 2; q++)
        {
            Q(Idx(q, 0, 0, 0), Idx(q, 0, 1, 0), Idx(q, 1, 1, 0), Idx(q, 1, 0, 0)); Q(Idx(0, q, 0, 1), Idx(0, q, 1, 1), Idx(1, q, 1, 1), Idx(1, q, 0, 1)); Q(Idx(0, 0, q, 2), Idx(0, 1, q, 2), Idx(1, 1, q, 2), Idx(1, 0, q, 2));
            for (int r = 0; r < 2; r++)
            {
                Q(Idx(0, q, r, 1), Idx(1, q, r, 1), Idx(1, q, r, 2), Idx(0, q, r, 2)); Q(Idx(q, 0, r, 0), Idx(q, 1, r, 0), Idx(q, 1, r, 2), Idx(q, 0, r, 2)); Q(Idx(q, r, 0, 0), Idx(q, r, 1, 0), Idx(q, r, 1, 1), Idx(q, r, 0, 1));
                for (int t = 0; t < 2; t++) T(Idx(q, r, t, 0), Idx(q, r, t, 1), Idx(q, r, t, 2));
            }
        }
        var m = new Mesh { name = "BevelBox" }; m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uvs); m.SetTriangles(tri, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
    }

    static GameObject Block(string name, float x, float top, float z, float sx, float sz, string mat, float h = 2f, float uv = 8f, Transform parent = null, bool collide = true)
    {
        var g = new GameObject(name); g.transform.SetParent(parent ? parent : world, false); g.transform.position = new Vector3(x, top - h * 0.5f, z);
        var size = new Vector3(sx, h, sz); g.AddComponent<MeshFilter>().sharedMesh = BevelBox(size, Mathf.Min(0.22f, h * 0.35f), uv); g.AddComponent<MeshRenderer>().sharedMaterial = Mat(mat);
        if (collide) g.AddComponent<BoxCollider>().size = size; return g;
    }

    static GameObject Disc(string n, Transform parent, Vector3 p, float d, string mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.position = p; g.transform.localScale = new Vector3(d, 0.005f, d);
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = Mat(mat); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g;
    }

    /// <summary>Empty holder at the TOP of a platform model, with a simple flat collider.</summary>
    static GameObject Pad(string model, float x, float top, float z, float size, bool round, float h = 0.6f, float yaw = 0f)
    {
        var root = new GameObject(model + " Platform"); root.transform.SetParent(world, false); root.transform.position = new Vector3(x, top, z);
        var v = Spawn(model, Vector3.zero, new Vector3(0f, yaw, 0f), size, Fit.Max, root.transform, false); var b = GetBounds(v);
        v.transform.position += new Vector3(x - b.center.x, top - b.max.y + (model == "Tray" ? 0.18f : model == "Plate" ? 0.45f : 0.06f), z - b.center.z);
        if (round) { var mc = root.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = CylMesh(size * 0.49f, h); } else { var bc = root.AddComponent<BoxCollider>(); bc.size = new Vector3(b.size.x * 0.98f, h, b.size.z * 0.98f); bc.center = new Vector3(0f, -h * 0.5f, 0f); }
        return root;
    }
    static Mesh CylMesh(float r, float h)
    {
        int n = 24; var v = new List<Vector3> { Vector3.zero, Vector3.down * h }; var t = new List<int>();
        for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); v.Add(p); v.Add(p + Vector3.down * h); }
        for (int i = 0; i < n; i++) { int a = 2 + i * 2, b = 2 + (i + 1) % n * 2; t.AddRange(new[] { 0, b, a, 1, a + 1, b + 1, a, b, a + 1, b, b + 1, a + 1 }); }
        var m = new Mesh { name = "DiscCollider" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    static MovingPlatform Move(GameObject g, Vector3 offset, float period, float phase = 0f)
    {
        g.transform.position -= offset * 0.5f; var m = g.AddComponent<MovingPlatform>(); m.offset = offset; m.period = period; m.phase = phase; return m;
    }

    static GameObject Trigger(string n, Transform parent, Vector3 p, Vector3 size, bool rb = true)
    {
        var g = new GameObject(n); g.transform.SetParent(parent, false); g.transform.position = p; var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
        if (rb) { var r = g.AddComponent<Rigidbody>(); r.isKinematic = true; r.useGravity = false; } return g;
    }

    static Transform SpongePad(float x, float top, float z, float power)
    {
        var g = Trigger("Bouncy Sponge", world, new Vector3(x, top, z), Vector3.one, false); var bc = g.GetComponent<BoxCollider>(); bc.size = new Vector3(3.4f, 0.9f, 2.4f); bc.center = new Vector3(0f, 1.35f, 0f);
        var v = Spawn("Sponge", new Vector3(x, top, z), Vector3.zero, 3.9f, Fit.Max, g.transform, false);
        var solid = new GameObject("Solid"); solid.transform.SetParent(g.transform, false); var sb = solid.AddComponent<BoxCollider>(); sb.size = new Vector3(3.7f, 1f, 2.6f); sb.center = new Vector3(0f, 0.5f, 0f);
        var b = g.AddComponent<BouncePad>(); b.power = power; b.visual = v.transform; return g.transform;
    }

    static void AntAt(float x, float top, float z, Vector3 walk, float speed)
    {
        var g = Trigger("Ant", hazards, new Vector3(x, top, z), Vector3.one); var bc = g.GetComponent<BoxCollider>(); bc.size = new Vector3(1.35f, 1f, 1.35f); bc.center = new Vector3(0f, 0.55f, 0f);
        var v = Spawn("Ant", new Vector3(x, top, z), Vector3.zero, 2.1f, Fit.Max, g.transform, false); var a = g.AddComponent<Ant>(); a.walk = walk; a.speed = speed; a.visual = v.transform;
    }

    static void KnifeAt(float x, float top, float z, float offset, float waitUp, float size = 17f)
    {
        var k = Spawn("Knife", new Vector3(x, top, z), new Vector3(0f, Mathf.RoundToInt(z) % 2 == 0 ? 0f : 180f, 0f), size, Fit.Max, hazards, false); var b = GetBounds(k); k.transform.position += Vector3.right * (x - b.center.x);
        foreach (var mf in k.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<BoxCollider>().isTrigger = true;
        var rb = k.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var c = k.AddComponent<KnifeChopper>(); c.offset = offset; c.waitUp = waitUp; c.upHeight = 3.4f; c.damage = 30f;
        // warning stripes on the floor where it lands
        for (int i = -4; i <= 4; i++) { var s = Block("Stripe", x + i * size * 0.105f, top + 0.05f, z, size * 0.055f, 0.35f, "Stripe", 0.08f, 4f, hazards, false); s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
    }

    static void SpinnerAt(float x, float top, float z, float len, float dps)
    {
        var g = new GameObject("Rolling Pin Spinner"); g.transform.SetParent(hazards, false); g.transform.position = new Vector3(x, top + 0.62f, z);
        var v = Spawn("RollingPin", Vector3.zero, Vector3.zero, len, Fit.Max, g.transform, false); var b = GetBounds(v); v.transform.position += g.transform.position - b.center;
        var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(len * 0.97f, 0.85f, 0.85f); var rb = g.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        g.AddComponent<Spinner>().degreesPerSecond = dps; Disc("Hub", g.transform, new Vector3(x, top + 0.03f, z), len, "Shadow");
    }

    static void Jet(float x, float top, float z, float period, float on, float offset)
    {
        var g = Trigger("Flame Jet", hazards, new Vector3(x, top, z), Vector3.one); var bc = g.GetComponent<BoxCollider>(); bc.size = new Vector3(1.5f, 3.4f, 1.5f); bc.center = new Vector3(0f, 1.7f, 0f);
        var burner = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(burner.GetComponent<Collider>()); burner.name = "Burner"; burner.transform.SetParent(g.transform, false); burner.transform.localPosition = new Vector3(0f, 0.05f, 0f); burner.transform.localScale = new Vector3(2f, 0.09f, 2f); burner.GetComponent<Renderer>().sharedMaterial = Mat("Burner");
        var fl = new GameObject("Flame"); fl.transform.SetParent(g.transform, false); fl.AddComponent<MeshFilter>().sharedMesh = FlameMesh(); var fr = fl.AddComponent<MeshRenderer>(); fr.sharedMaterial = Mat("Flame"); fr.shadowCastingMode = ShadowCastingMode.Off;
        var lg = new GameObject("Glow").AddComponent<Light>(); lg.transform.SetParent(g.transform, false); lg.transform.localPosition = new Vector3(0f, 1.6f, 0f); lg.type = LightType.Point; lg.range = 8f; lg.color = new Color(1f, 0.5f, 0.15f); lg.intensity = 0f;
        var j = g.AddComponent<FlameJet>(); j.period = period; j.onTime = on; j.offset = offset; j.flame = fl.transform; j.burner = burner.GetComponent<Renderer>(); j.glow = lg;
    }
    static Mesh flameMesh;
    static Mesh FlameMesh()
    {
        if (flameMesh) return flameMesh; string p = $"{Root}/Materials/Flame.mesh"; flameMesh = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (flameMesh) return flameMesh;
        var v = new List<Vector3>(); var t = new List<int>(); int n = 12, R = 7;
        for (int r = 0; r <= R; r++) for (int i = 0; i < n; i++) { float k = r / (float)R, a = i * Mathf.PI * 2f / n + k * 1.6f, w = 0.75f * Mathf.Pow(1f - k, 0.7f) * (1f + 0.35f * Mathf.Sin(k * 5f)) * (1f + 0.16f * Mathf.Cos(i * Mathf.PI)); v.Add(new Vector3(Mathf.Cos(a) * w, k * 3.6f, Mathf.Sin(a) * w)); }
        for (int r = 0; r < R; r++) for (int i = 0; i < n; i++) { int a = r * n + i, b = r * n + (i + 1) % n; t.AddRange(new[] { a, a + n, b, b, a + n, b + n }); }
        flameMesh = new Mesh { name = "Flame" }; flameMesh.SetVertices(v); flameMesh.SetTriangles(t, 0); flameMesh.RecalculateNormals(); flameMesh.RecalculateBounds(); AssetDatabase.CreateAsset(flameMesh, p); return flameMesh;
    }

    static void TapAt(float side, float z, float top, float interval, float reach = 16.5f)
    {
        var tap = Spawn("Tap", new Vector3(side * reach, top - 6f, z), new Vector3(0f, side * 90f, 0f), 30f, Fit.Height, hazards, false); var tip = FindPart(tap, "SpoutTip"); var b = tip.GetComponent<Renderer>().bounds;
        tap.transform.position += Vector3.left * b.center.x;     // drip exactly on the path
        var em = new GameObject("Drop Emitter").transform; em.SetParent(tap.transform, true); em.position = new Vector3(0f, b.min.y - 0.6f, z);
        var wd = tap.AddComponent<WaterDropper>(); wd.emitter = em; wd.dropTemplate = dropT; wd.interval = interval; wd.damage = 25f; wd.spread = 3f; wd.puddleMat = Mat("Puddle"); wd.shadowMat = Mat("Shadow");
    }

    static void Flag(float x, float top, float z)
    {
        var g = Trigger("Checkpoint", world, new Vector3(x, top, z), new Vector3(14f, 6f, 1.6f), false); g.GetComponent<BoxCollider>().center = new Vector3(-x, 2.5f, 0f);
        var v = Spawn("Flag", new Vector3(x, top, z), Vector3.zero, 3.4f, Fit.Height, g.transform, false); var pivot = new GameObject("Pivot").transform; pivot.SetParent(g.transform, false); v.transform.SetParent(pivot, true);
        var c = g.AddComponent<CheckpointFlag>(); c.visual = pivot; c.cloth = FindPart(v, "Cloth__").GetComponent<Renderer>(); c.onMat = Mat("FlagGreen");
    }

    static void GoalAt(float x, float top, float z)
    {
        var s = Spawn("SaltShaker", new Vector3(x, top, z + 2f), Vector3.zero, 6.6f, Fit.Height, world, false); s.name = "Salt Shaker (GOAL)"; var gt = Trigger("Goal Trigger", world, new Vector3(x, top + 2f, z + 1.5f), new Vector3(7f, 5f, 6f), false);
        var ring = Disc("Goal Glow", gt.transform, new Vector3(x, top + 0.04f, z + 2f), 9.5f, "GoalGlow"); var g = gt.AddComponent<Goal>(); var rp = new GameObject("Ring").transform; rp.SetParent(gt.transform, false); rp.position = ring.transform.position; ring.transform.SetParent(rp, true); g.glow = rp; gm.goal = gt.transform;
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(beam.GetComponent<Collider>()); beam.name = "Beam"; beam.transform.SetParent(gt.transform, false); beam.transform.position = new Vector3(x, top + 31f, z + 2f); beam.transform.localScale = new Vector3(4f, 24f, 4f); var br = beam.GetComponent<Renderer>(); br.shadowCastingMode = ShadowCastingMode.Off;
        string bp = $"{Root}/Materials/Beam.mat"; var bm = AssetDatabase.LoadAssetAtPath<Material>(bp); if (!bm) { bm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(bm, bp); } bm.SetColor("_BaseColor", new Color(1f, 0.92f, 0.55f, 0.13f)); SetTransparent(bm); EditorUtility.SetDirty(bm); br.sharedMaterial = bm;
        W(x, top, z - 3f); W(x, top, z + 1f);
    }

    static void W(float x, float y, float z, bool jump = false) => path.points.Add(new LevelPath.Point { pos = new Vector3(x, y, z), jump = jump });
    static void J(float x, float y, float z) => W(x, y, z, true);
    static void On(Transform t, bool jump = true, bool bounce = false, float dy = 0f) => path.points.Add(new LevelPath.Point { on = t, pos = new Vector3(0f, dy, 0f), jump = jump, bounce = bounce });
    static void Line(float x, float y, float z0, float z1, int n, float arc = 0f) { for (int i = 0; i < n; i++) { float k = n > 1 ? i / (n - 1f) : 0f; SugarAt(sugars, x, y + Mathf.Sin(k * Mathf.PI) * arc, Mathf.Lerp(z0, z1, k)); } }
    static void Ring(float x, float y, float z, float r, int n) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; SugarAt(sugars, x + Mathf.Cos(a) * r, y, z + Mathf.Sin(a) * r); } }
    static GameObject Deco(string m, float x, float y, float z, float yaw, float size, bool bob = false)
    {
        var g = Spawn(m, new Vector3(x, y, z), new Vector3(0f, yaw, 0f), size, Fit.Max, props, !bob); if (bob) { var b = g.AddComponent<Bobber>(); b.height = 0.25f; } return g;
    }
    static void Lamp(float x, float y, float z, Color c, float range, float power)
    {
        var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(props, false); l.transform.position = new Vector3(x, y, z); l.type = LightType.Point; l.range = range; l.color = c; l.intensity = power;
    }
    static void Surface(string n, string mat, float y, Vector2 scroll)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Plane); g.name = n; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(world, false); g.transform.position = new Vector3(0f, y, 90f); g.transform.localScale = new Vector3(14f, 1f, 40f); g.GetComponent<Renderer>().sharedMaterial = Mat(mat); g.AddComponent<ScrollTexture>().speed = scroll;
    }

    // ------------------------------------------------------------------ LEVEL 1 : the table
    static void Level1()
    {
        Begin(1, "THE TABLE", "Run with WASD, jump with SPACE. Press SPACE again in the air!", new Look { sky = "kitchen", ambSky = new Color(0.82f, 0.86f, 0.95f), ambMid = new Color(0.68f, 0.62f, 0.56f), ambGround = new Color(0.4f, 0.32f, 0.26f), fog = new Color(0.93f, 0.84f, 0.72f), fogStart = 60f, fogEnd = 260f, sun = new Color(1f, 0.93f, 0.8f), sunPower = 1.7f, sunDir = new Vector3(48f, -38f, 0f) }, 90f, 38f, -8f, "You fell off the table!", "music_day");
        const string M = "TableWood";
        Block("Table A", 0f, 0f, 12f, 20f, 44f, M, 3f, 10f);                         // z -10..34
        W(0, 0, 8); Line(0, 0, 6, 15, 4); AntAt(0, 0, 21, new Vector3(3.5f, 0, 0), 2.6f); Line(-4, 0, 25, 31, 3); W(-3, 0, 25); W(0, 0, 32.6f);
        Deco("PH_Apple", -7.6f, 0, 6, 0, 4.4f); Deco("Mug", 7.8f, 0, 3, 200, 5f); Deco("PH_Avocado", 7.7f, 0, 16, 40, 4.6f); Deco("Spoon", -7.8f, 0, 18, 80, 9f); Deco("PH_Milk", 8.2f, 0, 29, 20, 7f); Deco("PH_SaltBox", -8f, 0, 30, 60, 6f);
        Block("Table B", 0f, 0f, 50f, 20f, 24f, M, 3f, 10f); Line(0, 0.6f, 34, 38.5f, 3, 1.6f);  // z 38..62
        J(0, 0, 40); Flag(-5f, 0, 41.5f); TapAt(1, 50, 0, 0.75f); Line(-5, 0, 46, 54, 3); Line(5, 0, 46, 54, 3); W(-5, 0, 46); W(-5, 0, 54); W(0, 0, 60.6f);
        Deco("PH_Beans", -8f, 0, 48, 0, 5.5f); Deco("PH_Tomatoes", 8f, 0, 58, 50, 5f); Deco("Fork", 8f, 0, 44, 95, 9f);
        var c1 = Pad("Cookie", 0, 0, 65.8f, 5f, true); var c2 = Pad("Cookie", 2.5f, 0.8f, 72f, 5f, true); On(c1.transform); On(c2.transform); SugarAt(sugars, 0, 0, 65.8f); SugarAt(sugars, 2.5f, 0.8f, 72f);
        Block("Table C", 0f, 0f, 91f, 20f, 30f, M, 3f, 10f);                          // z 76..106
        J(0, 0, 78); Flag(-5f, 0, 78.5f); KnifeAt(0, 0, 84.5f, 0f, 1.7f); KnifeAt(0, 0, 91.5f, 1.2f, 1.7f); Line(0, 0, 86.5f, 89.5f, 2); W(0, 0, 88); AntAt(0, 0, 97, new Vector3(4f, 0, 0), 3.2f); W(0, 0, 97); Line(3, 0, 95, 100, 2);
        Deco("PH_CanMilk", -8.4f, 0, 88, 0, 3f); Deco("PH_CanFish", 8.3f, 0, 88, 30, 4f); Deco("PH_Apple", 7.6f, 0, 101, 90, 4.4f); Deco("PH_Beans", -7.8f, 0, 101, 30, 5.5f);
        var sp = SpongePad(0, 0, 103f, 19f); On(sp, true, true, 1.2f); Line(0, 2.6f, 104, 110, 4, 3f);
        Block("Shelf", 0f, 4.5f, 125f, 16f, 34f, M, 2f, 10f);                          // z 108..142
        W(0, 4.5f, 111); AntAt(-2, 4.5f, 118, new Vector3(3f, 0, 0), 3.4f); AntAt(2, 4.5f, 124, new Vector3(-3f, 0, 0), 3.8f); Ring(0, 4.5f, 121, 2.6f, 6);
        Deco("PH_Milk", -6.3f, 4.5f, 114, 80, 6.5f); Deco("Plate", 5.6f, 4.5f, 130, 0, 4f); Deco("PH_Tomatoes", -6f, 4.5f, 129, 0, 4.6f); GoalAt(0, 4.5f, 136f);
        var fl = Block("Kitchen Floor", 0, -60f, 90f, 500f, 500f, "Floor", 1f, 900f, props, false); fl.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        End(1);
    }

    // ------------------------------------------------------------------ LEVEL 2 : the sink
    static void Level2()
    {
        Begin(2, "THE SINK", "Salt melts in water. Don't fall in!", new Look { sky = "sink", ambSky = new Color(0.72f, 0.92f, 1f), ambMid = new Color(0.55f, 0.78f, 0.85f), ambGround = new Color(0.2f, 0.45f, 0.55f), fog = new Color(0.62f, 0.9f, 0.95f), fogStart = 50f, fogEnd = 230f, sun = new Color(1f, 0.98f, 0.92f), sunPower = 1.6f, sunDir = new Vector3(52f, 30f, 0f) }, 100f, 50f, -4.2f, "You melted in the water!", "music_day");
        const string M = "TileTeal";
        Surface("Water", "SeaWater", -3.2f, new Vector2(0.03f, 0.05f)); var bed = Block("Sink Bottom", 0, -9f, 90f, 140f, 400f, "TileTeal", 1f, 12f, props, false);
        for (int s = -1; s <= 1; s += 2) { Block("Sink Wall", s * 40f, 14f, 90f, 3f, 400f, M, 26f, 12f, props, false); }
        Block("Start", 0, 0, 0, 13f, 16f, M, 3f, 6f); W(0, 0, 6.6f); Line(0, 0, 3, 7, 2);
        var p1 = Pad("Plate", 0, 0, 13f, 7f, true); var p2 = Pad("Plate", -3f, 0.5f, 21.5f, 7f, true); On(p1.transform); On(p2.transform); Ring(0, 0, 13, 1.7f, 3); SugarAt(sugars, -3, 0.5f, 21.5f);
        var m1 = Pad("PH_CuttingBoard", 0, 0.6f, 30f, 7.5f, false, 0.7f, 90f); Move(m1, new Vector3(8f, 0, 0), 4.4f); On(m1.transform); SugarAt(sugars, 0, 1.2f, 30);
        Block("Tile Island 1", 0, 0, 43f, 11f, 16f, M, 3f, 6f); J(0, 0, 37); Flag(-4f, 0, 37.5f); TapAt(-1, 43.5f, 0, 0.6f); Line(-3.5f, 0, 41, 46, 3); Line(3.5f, 0, 41, 46, 3); W(3.5f, 0, 42); W(0, 0, 46.5f);
        var s1 = SpongePad(0, 0, 49.4f, 19f); On(s1, true, true, 1.2f); Line(0, 3f, 50.5f, 55, 3, 2.6f);
        Block("High Tiles", 0, 4.5f, 61f, 10f, 14f, M, 7f, 6f); W(0, 4.5f, 57); AntAt(0, 4.5f, 61, new Vector3(3f, 0, 0), 3.6f); W(0, 4.5f, 66.6f);
        var m2 = Pad("Plate", 0, 4.5f, 76f, 6f, true); Move(m2, new Vector3(0, 0, 9f), 4.6f); On(m2.transform); SugarAt(sugars, -2f, 5f, 74); SugarAt(sugars, 2f, 5f, 78);
        Block("High Tiles 2", 0, 4.5f, 90f, 10f, 12f, M, 7f, 6f); J(0, 4.5f, 85.5f); Flag(-4f, 4.5f, 86f); SpinnerAt(0, 4.5f, 91f, 8f, 95f); Ring(0, 4.5f, 91, 3f, 4); W(3.5f, 4.5f, 90); W(0, 4.5f, 95.4f);
        for (int i = 0; i < 3; i++) { float z = 101.5f + i * 8.2f, x = i == 1 ? 3f : 0f; var s = SpongePad(x, 0f, z, 15.5f); On(s, i == 0, true, 1.2f); SugarAt(sugars, x, 4.3f, z); }
        Block("Tile Island 2", 0, 1f, 131f, 12f, 16f, M, 4f, 6f); W(0, 1, 125f); Flag(-4.5f, 1, 125.5f); TapAt(1, 132f, 1, 0.55f); AntAt(0, 1, 131, new Vector3(4f, 0, 0), 4f); Line(-4, 1, 129, 135, 3); W(0, 1, 138.4f);
        var a = Pad("PH_CuttingBoard", 0, 1.5f, 144f, 7f, false, 0.7f, 90f); Move(a, new Vector3(9f, 0, 0), 4f); var c = Pad("PH_CuttingBoard", 0, 2.3f, 152f, 7f, false, 0.7f, 90f); Move(c, new Vector3(-9f, 0, 0), 4f); On(a.transform); On(c.transform); SugarAt(sugars, 0, 2f, 144); SugarAt(sugars, 0, 2.8f, 152);
        Block("Goal Island", 0, 2f, 166f, 14f, 19f, M, 5f, 6f); J(0, 2, 159); GoalAt(0, 2, 168f);
        var r = new System.Random(4);
        for (int i = 0; i < 26; i++) { float x = (r.Next(2) == 0 ? -1 : 1) * (12f + (float)r.NextDouble() * 18f), z = i * 7.5f - 5f; string[] o = { "Sponge", "Plate", "Mug", "PH_Apple", "Plate", "Spoon" }; string m = o[i % o.Length]; Deco(m, x, m == "Plate" ? -3.1f : -4.1f, z, i * 47, m == "Plate" ? 9f : m == "Spoon" ? 11f : 6f, true); }
        for (int i = 0; i < 70; i++)
        {
            float x = (float)r.NextDouble() * 60f - 30f; if (Mathf.Abs(x) < 8f) x += Mathf.Sign(x) * 8f; float sz = 0.5f + (float)r.NextDouble() * 1.8f;
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Bubble"; g.transform.SetParent(props, false); g.transform.position = new Vector3(x, -2.5f + (float)r.NextDouble() * 13f, (float)r.NextDouble() * 190f - 8f); g.transform.localScale = Vector3.one * sz;
            var gr = g.GetComponent<Renderer>(); gr.sharedMaterial = Mat("Bubble"); gr.shadowCastingMode = ShadowCastingMode.Off; g.AddComponent<Bobber>().height = 1f;
        }
        End(2);
    }

    // ------------------------------------------------------------------ LEVEL 3 : the oven
    static void Level3()
    {
        Begin(3, "THE OVEN", "Watch the burners glow, then run!", new Look { sky = "oven", ambSky = new Color(0.62f, 0.36f, 0.32f), ambMid = new Color(0.62f, 0.32f, 0.2f), ambGround = new Color(0.85f, 0.32f, 0.1f), fog = new Color(0.45f, 0.12f, 0.05f), fogStart = 40f, fogEnd = 200f, sun = new Color(1f, 0.72f, 0.48f), sunPower = 1.5f, sunDir = new Vector3(55f, -25f, 0f) }, 105f, 55f, -5f, "You fell into the fire!", "music_danger");
        const string M = "OvenMetal";
        Surface("Embers", "Ember", -5f, new Vector2(0.004f, 0.01f));
        for (int s = -1; s <= 1; s += 2)
        {
            Block("Oven Wall", s * 30f, 26f, 90f, 3f, 420f, "OvenWall", 34f, 14f, props, false);
            for (int i = 0; i < 5; i++) Block("Heater", s * 28f, 4f + i * 4.5f, 90f, 0.6f, 400f, "Coil", 0.45f, 4f, props, false);
        }
        Block("Start", 0, 0, 0, 12f, 14f, M, 2f, 6f); W(0, 0, 5.6f);
        var t1 = Pad("Tray", 0, 0, 12.5f, 6f, false); var t2 = Pad("Tray", -3.5f, 0.6f, 20.5f, 6f, false); On(t1.transform); On(t2.transform); Ring(0, 0, 12.5f, 1.6f, 3); SugarAt(sugars, -3.5f, 0.6f, 20.5f);
        Block("Burner Row", 0, 0, 37f, 10f, 24f, M, 2f, 6f); J(0, 0, 27);       // z 25..49
        for (int i = 0; i < 3; i++) for (int x = -1; x <= 1; x++) Jet(x * 3.1f, 0, 31f + i * 6f, 2.8f, 1.25f, i * 0.9f + (x == 0 ? 1.4f : 0f));
        Line(0, 0, 34, 34, 1); Line(-3, 0, 40, 40, 1); Line(3, 0, 40, 40, 1); W(1.5f, 0, 34); W(-1.5f, 0, 40); W(0, 0, 45.5f); Flag(-4f, 0, 46f); W(0, 0, 47.8f);
        float[,] ck = { { 0, 0, 53.5f }, { -2.5f, 0.6f, 60f }, { 1.5f, 1.2f, 66.5f }, { -1f, 1.8f, 73f } };
        for (int i = 0; i < 4; i++) { var c = Pad("Cookie", ck[i, 0], ck[i, 1], ck[i, 2], 4.6f, true); c.AddComponent<Crumbler>(); J(ck[i, 0], ck[i, 1], ck[i, 2]); SugarAt(sugars, ck[i, 0], ck[i, 1], ck[i, 2]); }
        Block("Grill", 0, 2f, 88f, 13f, 22f, M, 2f, 6f); J(0, 2, 79f); Flag(-5f, 2, 79.5f); SpinnerAt(0, 2, 88.5f, 11.5f, 120f); Ring(0, 2, 88.5f, 4f, 6); W(-4.5f, 2, 88); W(0, 2, 97.6f);
        var hp = Block("Hot Plate", 0, 1.4f, 112f, 12f, 25f, "HotPlate", 1.4f, 6f); var hs = hp.AddComponent<HotSurface>(); hs.glowRenderer = hp.GetComponent<Renderer>(); hs.fxRadius = 7f;  // z 99.5..124.5
        float[,] tn = { { 0, 103.5f }, { -3f, 109f }, { 0.8f, 114.5f }, { -1.5f, 120.3f } };
        for (int i = 0; i < 4; i++) { var tin = Pad("PH_CanFish", tn[i, 0], 2.9f, tn[i, 1], 3.7f, true, 1.5f); J(tn[i, 0], 2.9f, tn[i, 1]); SugarAt(sugars, tn[i, 0], 2.9f, tn[i, 1]); }
        Block("Grill 2", 0, 2f, 133f, 11f, 13f, M, 2f, 6f); J(0, 2, 128f); Flag(-4.3f, 2, 128.5f); Jet(-2.6f, 2, 133.5f, 2.6f, 1.2f, 0f); Jet(2.6f, 2, 133.5f, 2.6f, 1.2f, 1.3f); Jet(0, 2, 133.5f, 2.6f, 1.2f, 0.6f); W(0, 2, 138.3f);
        var e1 = Pad("Tray", 0, 3.5f, 144.5f, 5.5f, false); Move(e1, new Vector3(0, 4f, 0), 4.4f); On(e1.transform); SugarAt(sugars, 0, 6.3f, 144.5f);
        var k1 = Pad("Cookie", -2.5f, 6f, 151.5f, 4.6f, true); k1.AddComponent<Crumbler>(); J(-2.5f, 6f, 151.5f); var k2 = Pad("Cookie", 2f, 6.6f, 158f, 4.6f, true); k2.AddComponent<Crumbler>(); J(2f, 6.6f, 158f); SugarAt(sugars, -2.5f, 6f, 151.5f); SugarAt(sugars, 2, 6.6f, 158);
        Block("Goal Shelf", 0, 6.5f, 172f, 13f, 21f, M, 2f, 6f); J(0, 6.5f, 163.5f); AntAt(0, 6.5f, 167, new Vector3(4f, 0, 0), 5f); GoalAt(0, 6.5f, 176f);
        for (int i = 0; i < 9; i++) { string[] o = { "Tray", "PH_CanFish", "FryingPan", "Tray", "Cookie" }; float s = i % 2 == 0 ? -1 : 1; Deco(o[i % 5], s * (15f + i % 3 * 3f), -3f + i % 3 * 3.5f, 8f + i * 20f, i * 31, 11f, true); }
        for (int i = 0; i < 6; i++) Lamp(i % 2 == 0 ? -9f : 9f, 3f, 10f + i * 32f, new Color(1f, 0.42f, 0.12f), 24f, 26f);
        for (int i = 0; i < 5; i++) { var e = new GameObject("Embers FX"); e.transform.SetParent(props, false); e.transform.position = new Vector3(0, -4f, 10f + i * 38f); e.AddComponent<EmberFx>(); }
        End(3);
    }

    // ------------------------------------------------------------------ LEVEL 4 : blender night
    static void Level4()
    {
        Begin(4, "BLENDER NIGHT", "The last kitchen. Everything is out to get you!", new Look { sky = "night", ambSky = new Color(0.52f, 0.46f, 0.85f), ambMid = new Color(0.5f, 0.32f, 0.62f), ambGround = new Color(0.22f, 0.14f, 0.38f), fog = new Color(0.24f, 0.12f, 0.4f), fogStart = 45f, fogEnd = 210f, sun = new Color(0.75f, 0.78f, 1f), sunPower = 1.4f, sunDir = new Vector3(50f, 28f, 0f) }, 110f, 60f, -9f, "You fell into the dark!", "music_danger");
        const string M = "WoodNight";
        Block("Start", 0, 0, 0, 12f, 14f, M, 2.5f, 8f); W(0, 0, 5.6f);
        Block("Knife Alley", 0, 0, 27f, 10f, 34f, M, 2.5f, 8f); J(0, 0, 12f); Line(0, 0.8f, 7.4f, 9.8f, 2, 0.6f);      // z 10..44
        for (int i = 0; i < 4; i++) { KnifeAt(0, 0, 17f + i * 6.5f, i * 0.65f, 1.05f, 13f); if (i < 3) Line(i % 2 == 0 ? -2.5f : 2.5f, 0, 20.2f + i * 6.5f, 20.2f + i * 6.5f, 1); } W(0, 0, 42.6f);
        var b1 = Pad("Tray", 0, 0.5f, 49.5f, 5.5f, false); Move(b1, new Vector3(9f, 0, 0), 3.4f); On(b1.transform); SugarAt(sugars, 0, 1.2f, 49.5f);
        Block("Can Alley", 0, 0.5f, 76f, 10f, 42f, M, 2.5f, 8f); J(0, 0.5f, 57); Flag(-4f, 0.5f, 57.5f);                   // z 55..97
        var can = Trigger("Rolling Can (template)", hazards, new Vector3(0, -300, 0), new Vector3(2.7f, 1.8f, 1.8f)); var cv = Spawn("PH_CanMilk", new Vector3(0, -300, 0), new Vector3(0, 0, 90), 2.9f, Fit.Max, can.transform, false); var cb = GetBounds(cv); cv.transform.position += can.transform.position - cb.center; float rad = cb.size.y * 0.5f; can.GetComponent<BoxCollider>().size = cb.size * 0.92f;
        var rc = can.AddComponent<RollingCan>(); rc.radius = rad; rc.visual = cv.transform; can.SetActive(false);
        var roller = new GameObject("Can Roller").AddComponent<CanRoller>(); roller.transform.SetParent(hazards, false); roller.transform.position = new Vector3(0, 0.5f + rad, 95f); roller.template = can; roller.interval = 1.05f; roller.speed = 11.5f; roller.length = 39f;
        Line(0, 0.5f, 64, 64, 1); Line(-3, 0.5f, 70, 70, 1); Line(3, 0.5f, 76, 76, 1); Line(0, 0.5f, 82, 82, 1); Line(-3, 0.5f, 88, 88, 1); W(0, 0.5f, 95.8f);
        float[,] ck = { { 2f, 1f, 102.5f }, { -2f, 1.6f, 109f }, { 1.5f, 2.2f, 115.5f } };
        for (int i = 0; i < 3; i++) { var c = Pad("Cookie", ck[i, 0], ck[i, 1], ck[i, 2], 4.2f, true); var cr = c.AddComponent<Crumbler>(); cr.delay = 0.6f; J(ck[i, 0], ck[i, 1], ck[i, 2]); SugarAt(sugars, ck[i, 0], ck[i, 1], ck[i, 2]); }
        Block("Spin Floor", 0, 2.2f, 132f, 14f, 26f, M, 2.5f, 8f); J(0, 2.2f, 121f); Flag(-5.5f, 2.2f, 121.5f); SpinnerAt(0, 2.2f, 128.5f, 12f, 135f); SpinnerAt(0, 2.2f, 138f, 12f, -150f); Ring(0, 2.2f, 128.5f, 4.2f, 4); Ring(0, 2.2f, 138f, 4.2f, 4); W(5f, 2.2f, 129); W(-5f, 2.2f, 138); W(0, 2.2f, 143.8f);  // z 119..145
        Block("Blender Table", 0, 2.2f, 167f, 28f, 34f, M, 2.5f, 8f); J(-4, 2.2f, 152f); Flag(-11f, 2.2f, 152.5f);      // z 150..184
        var mixer = Spawn("Mixer", new Vector3(7f, 2.2f, 168f), new Vector3(0, -30, 0), 17f, Fit.Height, hazards, false); var mv = mixer.AddComponent<MixerVortex>(); mv.blades = FindPart(mixer, "Blades__"); mv.radius = 17f; mv.pullStrength = 6.5f; mv.killRadius = 5.4f;
        AntAt(-9, 2.2f, 163, new Vector3(3f, 0, 0), 5f); Line(-9, 2.2f, 158, 178, 5); W(-10.5f, 2.2f, 160); W(-11f, 2.2f, 170); W(-8f, 2.2f, 178); W(0, 2.2f, 182.6f); Lamp(7, 9, 168, new Color(1f, 0.35f, 0.9f), 26f, 60f);
        var l1 = Pad("Tray", 0, 4.5f, 189.5f, 5.5f, false); Move(l1, new Vector3(0, 4.5f, 0), 4f); On(l1.transform); SugarAt(sugars, 0, 7.4f, 189.5f);
        var l2 = Pad("Tray", 0, 7f, 197f, 5.5f, false); Move(l2, new Vector3(8f, 0, 0), 3.6f); On(l2.transform); SugarAt(sugars, 0, 7.8f, 197f);
        Block("Goal Shelf", 0, 7f, 211f, 13f, 20f, M, 2.5f, 8f); J(0, 7, 203f); AntAt(0, 7, 207, new Vector3(4f, 0, 0), 5.5f); GoalAt(0, 7, 214.5f);
        Block("Night Wall", 0, 60f, 262f, 300f, 2f, "TilePurple", 400f, 22f, props, false);
        for (int i = 0; i < 12; i++) { float s = i % 2 == 0 ? -1 : 1; string[] o = { "Mug", "PH_Milk", "FryingPan", "PH_Beans", "Plate", "PH_Tomatoes" }; Deco(o[i % 6], s * (17f + i % 3 * 4f), -7f + i % 4 * 3f, 6f + i * 19f, i * 53, 11f, true); }
        for (int i = 0; i < 9; i++) { var n = Block("Neon", (i % 2 == 0 ? -1 : 1) * 14f, 13f - i % 3 * 3f, 5f + i * 25f, 0.35f, 9f, i % 2 == 0 ? "NeonPink" : "NeonBlue", 0.35f, 4f, props, false); Lamp((i % 2 == 0 ? -1 : 1) * 9f, 6f, 5f + i * 25f, i % 2 == 0 ? new Color(1f, 0.4f, 0.8f) : new Color(0.4f, 0.65f, 1f), 24f, 22f); }
        End(4);
    }
}
