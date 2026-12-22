using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Melha;

/// <summary>Mobile-style menus and HUD.</summary>
public static partial class MelhaBuilder
{
    static Font bold, med; static readonly Vector2 C = new Vector2(0.5f, 0.5f);
    static readonly Color Green = new Color(0.36f, 0.85f, 0.35f), Blue = new Color(0.25f, 0.68f, 1f), Orange = new Color(1f, 0.65f, 0.15f), Red = new Color(1f, 0.38f, 0.4f), Navy = new Color(0.10f, 0.16f, 0.32f), Glass = new Color(0.08f, 0.13f, 0.28f, 0.72f), Gold = new Color(1f, 0.85f, 0.35f);
    static Sprite S(string n, string ext = "png") { var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/UI/{n}.{ext}"); if (!s) Debug.LogError("Melha: missing sprite " + n); return s; }

    static RectTransform R(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rt.SetParent(parent, false); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size; return rt;
    }
    static RectTransform Fill(string n, Transform p) => R(n, p, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero);
    static Image Img(RectTransform rt, Sprite s, Color c, bool sliced = false, bool ray = false) { var i = rt.gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = ray; if (sliced) i.type = Image.Type.Sliced; return i; }
    static Image Box(string n, Transform p, Vector2 a, Vector2 pos, Vector2 size, Color c, Vector2? pivot = null) { var i = Img(R(n, p, a, a, pivot ?? C, pos, size), S("ui_panel"), c, true); i.pixelsPerUnitMultiplier = Mathf.Max(1f, 118f / size.y); return i; }
    static Text Txt(string n, Transform p, string t, int size, Color c, Vector2 a, Vector2 pos, Vector2 box, bool heavy = true, float outline = 3f, TextAnchor al = TextAnchor.MiddleCenter)
    {
        var x = R(n, p, a, a, C, pos, box).gameObject.AddComponent<Text>(); x.font = heavy ? bold : med; x.text = t; x.fontSize = size; x.color = c; x.alignment = al; x.raycastTarget = false; x.horizontalOverflow = HorizontalWrapMode.Overflow; x.verticalOverflow = VerticalWrapMode.Overflow;
        if (outline > 0f) { var o = x.gameObject.AddComponent<Outline>(); o.effectColor = new Color(Navy.r, Navy.g, Navy.b, 0.95f); o.effectDistance = new Vector2(outline, -outline); var s = x.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(Navy.r, Navy.g, Navy.b, 0.6f); s.effectDistance = new Vector2(0f, -outline * 2.2f); }
        return x;
    }
    static Button Btn(string n, Transform p, Vector2 a, Vector2 pos, Vector2 size, Color c, UnityAction act, string label = null, string icon = null, int font = 54)
    {
        var i = Img(R(n, p, a, a, C, pos, size), S("ui_button"), c, true, true); i.pixelsPerUnitMultiplier = Mathf.Max(1f, 150f / size.y);
        var b = i.gameObject.AddComponent<Button>(); var cb = b.colors; cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f); cb.pressedColor = new Color(0.7f, 0.7f, 0.7f); cb.selectedColor = Color.white; b.colors = cb; b.navigation = new Navigation { mode = Navigation.Mode.None };
        if (act != null) UnityEventTools.AddPersistentListener(b.onClick, act);
        float lift = size.y * 0.045f;
        if (icon != null) Img(R("Icon", i.transform, label == null ? C : new Vector2(0f, 0.5f), label == null ? C : new Vector2(0f, 0.5f), C, new Vector2(label == null ? 0f : size.y * 0.62f, lift), Vector2.one * size.y * 0.56f), S(icon), Color.white);
        if (label != null) Txt("Label", i.transform, label, font, Color.white, C, new Vector2(icon != null ? size.y * 0.26f : 0f, lift), size, true, 2.5f);
        return b;
    }
    static Transform Canvas(string n)
    {
        bold = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/Fredoka-Bold.ttf"); med = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/Fredoka-Medium.ttf");
        var g = new GameObject(n, typeof(RectTransform)); var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10;
        var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920f, 1080f); s.matchWidthOrHeight = 0.5f; g.AddComponent<GraphicRaycaster>();
        var e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); return g.transform;
    }
    static Image FadeImg(Transform c) { var f = Img(Fill("Fade", c), null, new Color(0.05f, 0.08f, 0.16f, 0f)); f.gameObject.SetActive(false); return f; }

    static void BuildHud(GameManager gm)
    {
        var ct = Canvas("UI"); Vector2 TL = new Vector2(0f, 1f), T = new Vector2(0.5f, 1f), TR = new Vector2(1f, 1f), B = new Vector2(0.5f, 0f);
        gm.flash = Img(Fill("Flash", ct), null, Color.clear); gm.starOn = S("ui_star"); gm.starOff = S("ui_star_off");
        var hud = Fill("HUD", ct); gm.hudPanel = hud.gameObject;
        // salt bar
        var sb = Box("Salt", hud, TL, new Vector2(270f, -72f), new Vector2(400f, 66f), Glass); var tr = Box("Track", sb.transform, C, new Vector2(20f, 0f), new Vector2(330f, 38f), new Color(1f, 1f, 1f, 0.16f));
        var f = Img(R("Fill", tr.transform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero), S("ui_panel"), Color.white, true); f.pixelsPerUnitMultiplier = 3.2f; f.rectTransform.offsetMin = new Vector2(4f, 4f); f.rectTransform.offsetMax = new Vector2(-4f, -4f); gm.saltFill = f.rectTransform; gm.saltFillImage = f;
        Img(R("Icon", sb.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), C, new Vector2(0f, 2f), Vector2.one * 98f), S("ic_salt"), Color.white);
        // sugar
        var gb = Box("Sugar", hud, TL, new Vector2(180f, -166f), new Vector2(220f, 62f), Glass); Img(R("Icon", gb.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), C, new Vector2(4f, 2f), Vector2.one * 78f), S("ic_sugar"), Color.white); gm.sugarText = Txt("Count", gb.transform, "0/0", 40, Gold, C, new Vector2(20f, 0f), new Vector2(180f, 60f), true, 2f);
        // progress to the goal
        var pb = Box("Progress", hud, T, new Vector2(0f, -58f), new Vector2(560f, 30f), Glass); var pf = Img(R("Fill", pb.transform, Vector2.zero, new Vector2(0.05f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero), S("ui_panel"), Green, true); pf.pixelsPerUnitMultiplier = 5f; pf.rectTransform.offsetMin = new Vector2(4f, 4f); pf.rectTransform.offsetMax = new Vector2(-4f, -4f); gm.progressFill = pf.rectTransform;
        Img(R("Head", pf.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), C, Vector2.zero, Vector2.one * 58f), S("ic_salt"), Color.white); Img(R("Goal", pb.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), C, new Vector2(16f, 2f), Vector2.one * 62f), S("ui_star"), Color.white);
        // timer + pause
        var tb = Box("Time", hud, TR, new Vector2(-300f, -72f), new Vector2(220f, 66f), Glass); Img(R("Icon", tb.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), C, new Vector2(38f, 0f), Vector2.one * 48f), S("ic_clock"), Color.white); gm.timerText = Txt("Clock", tb.transform, "2:00", 42, Color.white, C, new Vector2(24f, 0f), new Vector2(160f, 60f), true, 2f);
        Btn("Pause", hud, TR, new Vector2(-96f, -80f), new Vector2(116f, 112f), Blue, gm.TogglePause, null, "ic_pause");
        gm.toastText = Txt("Toast", hud, "", 46, Color.white, new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(1700f, 80f)); gm.comboText = Txt("Combo", hud, "", 58, Gold, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900f, 80f));
        Txt("Keys", hud, "WASD move     SPACE jump  (x2 in the air)     ESC pause", 24, new Color(1f, 1f, 1f, 0.8f), B, new Vector2(0f, 30f), new Vector2(1400f, 40f), false, 1.5f);
        // intro card
        var ic = R("Intro", ct, C, C, C, new Vector2(0f, 60f), new Vector2(900f, 260f)); gm.introCard = ic; Txt("Level", ic, "LEVEL " + gm.level, 60, Gold, C, new Vector2(0f, 80f), new Vector2(900f, 80f)); Txt("Name", ic, gm.levelName, 130, Color.white, C, new Vector2(0f, -30f), new Vector2(1500f, 150f), true, 5f);

        // pause
        var pp = Panel("Pause Menu", ct, out var pc0); gm.pausePanel = pp; Txt("Title", pc0, "PAUSED", 90, Color.white, C, new Vector2(0f, 215f), new Vector2(800f, 100f), true, 4f);
        Btn("Resume", pc0, C, new Vector2(0f, 75f), new Vector2(460f, 130f), Green, gm.TogglePause, "RESUME", "ic_play"); Btn("Retry", pc0, C, new Vector2(-122f, -75f), new Vector2(216f, 124f), Orange, gm.Restart, null, "ic_retry"); Btn("Home", pc0, C, new Vector2(122f, -75f), new Vector2(216f, 124f), Blue, gm.Home, null, "ic_home");
        var mb = Btn("Music", pc0, C, new Vector2(-72f, -215f), new Vector2(120f, 112f), Navy + new Color(0.15f, 0.18f, 0.25f, 0f), gm.ToggleMusic, null, "ic_music"); var sbn = Btn("Sound", pc0, C, new Vector2(72f, -215f), new Vector2(120f, 112f), Navy + new Color(0.15f, 0.18f, 0.25f, 0f), gm.ToggleSound, null, "ic_sound");
        gm.musicIcon = mb.transform.GetChild(0).GetComponent<Image>(); gm.soundIcon = sbn.transform.GetChild(0).GetComponent<Image>();
        // win
        var wp = Panel("Win Menu", ct, out var wc); gm.winPanel = wp; Txt("Title", wc, gm.level == 4 ? "MELHA IS HOME!" : "LEVEL CLEAR!", 88, Gold, C, new Vector2(0f, 262f), new Vector2(1000f, 100f), true, 4f);
        gm.winStars = new Image[3]; for (int i = 0; i < 3; i++) gm.winStars[i] = Img(R("Star" + i, wc, C, C, C, new Vector2((i - 1) * 190f, i == 1 ? 128f : 100f), Vector2.one * (i == 1 ? 210f : 170f)), gm.starOff, Color.white);
        gm.winStatsText = Txt("Stats", wc, "", 36, Color.white, C, new Vector2(0f, -68f), new Vector2(900f, 110f), false, 1.5f);
        Btn("Home", wc, C, new Vector2(-270f, -218f), new Vector2(150f, 130f), Blue, gm.Home, null, "ic_home"); Btn("Retry", wc, C, new Vector2(-105f, -218f), new Vector2(150f, 130f), Orange, gm.Restart, null, "ic_retry"); gm.nextButton = Btn("Next", wc, C, new Vector2(165f, -218f), new Vector2(360f, 130f), Green, gm.Next, gm.level == 4 ? "MENU" : "NEXT", "ic_play");
        // lose
        var lp = Panel("Lose Menu", ct, out var lc); gm.losePanel = lp; Txt("Title", lc, "OH NO!", 110, Red, C, new Vector2(0f, 190f), new Vector2(900f, 120f), true, 4f); gm.loseReasonText = Txt("Reason", lc, "", 42, Color.white, C, new Vector2(0f, 60f), new Vector2(900f, 60f), false, 2f);
        Btn("Retry", lc, C, new Vector2(90f, -125f), new Vector2(430f, 140f), Green, gm.Restart, "TRY AGAIN", "ic_retry", 48); Btn("Home", lc, C, new Vector2(-235f, -125f), new Vector2(160f, 140f), Blue, gm.Home, null, "ic_home");
        gm.fade = FadeImg(ct); pp.SetActive(false); wp.SetActive(false); lp.SetActive(false);
    }

    static GameObject Panel(string n, Transform ct, out Transform card)
    {
        var dim = Img(Fill(n, ct), null, new Color(0.04f, 0.07f, 0.16f, 0.62f), false, true); var edge = Box("Card Edge", dim.transform, C, Vector2.zero, new Vector2(916f, 676f), new Color(0.55f, 0.8f, 1f, 1f)); edge.pixelsPerUnitMultiplier = 0.8f;
        var b = Box("Card", dim.transform, C, Vector2.zero, new Vector2(896f, 656f), new Color(0.14f, 0.24f, 0.48f, 1f)); b.pixelsPerUnitMultiplier = 0.85f; card = b.transform; return dim.gameObject;
    }

    static void BuildMenu()
    {
        EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Navy; cam.cullingMask = 0; cam.gameObject.AddComponent<AudioListener>();
        var ct = Canvas("Menu"); var go = new GameObject("Menu Controller"); var m = go.AddComponent<MenuController>(); m.starOn = S("ui_star"); m.starOff = S("ui_star_off");
        m.music = Src(go, 0.42f); m.music.clip = Clip("music_day"); m.music.loop = true; m.sfx = Src(go, 1f); m.click = Clip("sfx_click");
        var cov = Fill("Cover", ct); cov.offsetMin = new Vector2(-40f, -40f); cov.offsetMax = new Vector2(40f, 40f); Img(cov, S("art_cover", "jpg"), Color.white); var ar = cov.gameObject.AddComponent<AspectRatioFitter>(); ar.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; ar.aspectRatio = 16f / 9f; m.cover = cov;
        // home
        var h = Fill("Home", ct); m.homePanel = h.gameObject; var lg = R("Logo", h, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), C, Vector2.zero, new Vector2(900f, 220f)); m.logo = lg;
        Txt("Name", lg, "MELHA", 210, Color.white, C, new Vector2(-190f, 0f), new Vector2(800f, 230f), true, 8f); Txt("Arabic", lg, "\uFE94\uFEA4\uFEE0\uFEE3", 130, Gold, C, new Vector2(350f, 10f), new Vector2(500f, 200f), true, 6f);
        Txt("Tag", h, "A tiny grain of salt. A giant kitchen.", 42, Color.white, new Vector2(0.5f, 0.725f), Vector2.zero, new Vector2(1200f, 60f), false, 2.5f);
        m.playButton = (RectTransform)Btn("Play", h, new Vector2(0.5f, 0.15f), new Vector2(0f, 20f), new Vector2(520f, 176f), Green, m.OpenLevels, "PLAY", "ic_play", 92).transform;
        Btn("How", h, new Vector2(0f, 0f), new Vector2(225f, 110f), new Vector2(330f, 116f), Orange, m.OpenHelp, "HOW TO PLAY", null, 38);
        var mb = Btn("Music", h, new Vector2(1f, 0f), new Vector2(-390f, 110f), new Vector2(124f, 116f), Blue, m.ToggleMusic, null, "ic_music"); var sb = Btn("Sound", h, new Vector2(1f, 0f), new Vector2(-250f, 110f), new Vector2(124f, 116f), Blue, m.ToggleSound, null, "ic_sound"); Btn("Quit", h, new Vector2(1f, 0f), new Vector2(-110f, 110f), new Vector2(124f, 116f), Red, m.Quit, null, "ic_close");
        m.musicIcon = mb.transform.GetChild(0).GetComponent<Image>(); m.soundIcon = sb.transform.GetChild(0).GetComponent<Image>();
        // levels
        var l = Fill("Levels", ct); m.levelsPanel = l.gameObject; Img(Fill("Dim", l), null, new Color(0.05f, 0.1f, 0.25f, 0.72f)); Txt("Title", l, "CHOOSE A LEVEL", 92, Color.white, new Vector2(0.5f, 0.9f), Vector2.zero, new Vector2(1200f, 110f), true, 4f);
        Btn("Back", l, new Vector2(0f, 1f), new Vector2(120f, -108f), new Vector2(136f, 124f), Blue, m.OpenHome, null, "ic_home"); var tb = Box("Total", l, new Vector2(1f, 1f), new Vector2(-170f, -104f), new Vector2(240f, 84f), Glass); Img(R("S", tb.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), C, new Vector2(52f, 2f), Vector2.one * 76f), S("ui_star"), Color.white); m.totalText = Txt("N", tb.transform, "0/12", 46, Gold, C, new Vector2(34f, 0f), new Vector2(160f, 70f), true, 2f);
        string[] names = { "THE TABLE", "THE SINK", "THE OVEN", "BLENDER NIGHT" }; Color[] cols = { new Color(1f, 0.72f, 0.3f), new Color(0.3f, 0.82f, 0.95f), new Color(1f, 0.42f, 0.25f), new Color(0.68f, 0.45f, 1f) };
        m.cards = new Button[4]; m.locks = new GameObject[4]; m.cardStars = new Image[12];
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = new Vector2(i % 2 == 0 ? 0.31f : 0.69f, i < 2 ? 0.625f : 0.235f); var im = Img(R("Card" + (i + 1), l, a, a, C, Vector2.zero, new Vector2(620f, 370f)), S("ui_panel"), cols[i], true, true); im.pixelsPerUnitMultiplier = 1.1f;
            var b = im.gameObject.AddComponent<Button>(); var cb = b.colors; cb.disabledColor = new Color(0.55f, 0.55f, 0.6f); cb.highlightedColor = new Color(1f, 1f, 0.85f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb; b.navigation = new Navigation { mode = Navigation.Mode.None }; UnityEventTools.AddIntPersistentListener(b.onClick, m.PlayLevel, i + 1); m.cards[i] = b;
            var mask = Img(R("Mask", im.transform, Vector2.zero, Vector2.one, C, new Vector2(0f, 0f), Vector2.zero), S("ui_panel"), Color.white, true); mask.rectTransform.offsetMin = new Vector2(12f, 78f); mask.rectTransform.offsetMax = new Vector2(-12f, -12f); mask.pixelsPerUnitMultiplier = 1.4f; mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pic = R("Picture", mask.transform, Vector2.zero, Vector2.one, C, Vector2.zero, Vector2.zero); Img(pic, S("art_level" + (i + 1), "jpg"), Color.white); var af = pic.gameObject.AddComponent<AspectRatioFitter>(); af.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; af.aspectRatio = 640f / 368f;
            var nb = Img(R("Num", im.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), C, new Vector2(34f, -34f), Vector2.one * 92f), S("ui_circle"), cols[i]); Txt("N", nb.transform, (i + 1).ToString(), 58, Color.white, C, new Vector2(0f, 2f), Vector2.one * 90f, true, 2.5f);
            Txt("Name", im.transform, names[i], 40, Color.white, new Vector2(0f, 0f), new Vector2(200f, 42f), new Vector2(380f, 60f), true, 2.5f);
            for (int s = 0; s < 3; s++) m.cardStars[i * 3 + s] = Img(R("Star" + s, im.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), C, new Vector2(-170f + s * 62f, 42f), Vector2.one * 66f), m.starOff, Color.white);
            var lk = Img(R("Lock", im.transform, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), C, Vector2.zero, Vector2.one * 130f), S("ui_circle"), new Color(0.08f, 0.13f, 0.28f, 0.88f)); Img(R("I", lk.transform, C, C, C, new Vector2(0f, 3f), Vector2.one * 78f), S("ic_lock"), Color.white); m.locks[i] = lk.gameObject;
        }
        // help
        var hp = Panel("Help", ct, out var hc); m.helpPanel = hp; Txt("Title", hc, "HOW TO PLAY", 76, Gold, C, new Vector2(0f, 248f), new Vector2(800f, 90f), true, 4f);
        Txt("Body", hc, "<b>WASD</b> or arrows : move\n<b>SPACE</b> : jump, press again for a double jump\nLand on <color=#FF9A8A>ants</color> to squash them\nCollect <color=#FFD873>sugar</color> to get your salt back\nTouch <color=#7CFF8A>flags</color> to save your place\nReach the <color=#9FD3FF>salt shaker</color> to win\n\n<color=#FFD873>3 stars</color> : finish + 70% of the sugar + be fast", 36, Color.white, C, new Vector2(0f, 18f), new Vector2(820f, 400f), false, 1.5f);
        Btn("OK", hc, C, new Vector2(0f, -248f), new Vector2(280f, 118f), Green, m.OpenHome, "GOT IT", null, 48);
        m.fade = FadeImg(ct); l.gameObject.SetActive(false); hp.SetActive(false);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{Root}/Scenes/Menu.unity");
    }
}
