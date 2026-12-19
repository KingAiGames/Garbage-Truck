using System.Collections;
using System.Collections.Generic;
using MangoMango.IAP;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Redesign screens: menu, garage, city, levels, store, loading.
// They are baked into the MainMenu scene by Tools > Garbage Truck > Bake Editable UI Into Scene;
// this file owns the builder, the serialized references and the runtime bind/refresh logic.
public partial class MainMenu
{
    const float DW = 1440f;
    const float DH = 810f;

    Texture2D artBg;
    Texture2D artBg2;
    Sprite artTitle;

    [Header("Baked design UI")]
    public GameObject uiRoot;
    public GameObject menuScreen;
    public GameObject garageScreen;
    public GameObject cityScreen;
    public GameObject levelsScreen;
    public GameObject storeScreen;
    public GameObject designRateUs;
    public GameObject designQuit;
    public Button cityActiveButton;

    [Header("Baked loading overlay")]
    public Image loadingBarFiller;
    public TextMeshProUGUI loadingNextLabel;
    public TextMeshProUGUI loadingPercentLabel;

    [Header("Baked garage, levels and store references")]
    public TextMeshProUGUI storeBalanceLabel;
    public RawImage garageHero;
    public TextMeshProUGUI garageNameLabel;
    public List<GarageRow> garageRows = new List<GarageRow>();
    public List<LevelTile> levelTiles = new List<LevelTile>();
    public TextMeshProUGUI levelProgressLabel;
    public RectTransform levelProgressFill;

    GameObject designLoading;

    static readonly string[] truckLiveries =
    {
        "Hazard orange · refuse body",
        "Midnight steel · refuse body",
        "Signal yellow · refuse body",
        "Rescue red · refuse body"
    };

    [System.Serializable]
    public class GarageRow
    {
        public Image border;
        public Image fill;
        public GameObject edge;
        public GameObject check;
        public RawImage thumb;
        public TextMeshProUGUI name;
        public Button button;
    }

    [System.Serializable]
    public class LevelTile
    {
        public Image border;
        public Image fill;
        public TextMeshProUGUI number;
        public TextMeshProUGUI status;
        public GameObject checkIcon;
        public GameObject statusIcon;
        public Button button;
    }

    #region Bootstrap

    private void InitDesignUi()
    {
        LoadArt();

        // The screens baked into the scene are used as they are; nothing is created here.
        if (uiRoot != null && menuScreen != null && garageScreen != null && cityScreen != null &&
            levelsScreen != null && storeScreen != null)
        {
            AdoptBakedDesignUi();
            return;
        }

        BuildDesignUi(ResolveCanvas());
    }

    private void LoadArt()
    {
        artBg = Resources.Load<Texture2D>("UI/background");
        artBg2 = Resources.Load<Texture2D>("UI/background2");
    }

    private Canvas ResolveCanvas()
    {
        if (uiRoot != null)
        {
            Canvas baked = uiRoot.GetComponentInParent<Canvas>(true);
            if (baked != null) return baked;
        }
        if (MainMenuPanel != null)
        {
            Canvas parent = MainMenuPanel.GetComponentInParent<Canvas>(true);
            if (parent != null) return parent;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas candidate in canvases)
        {
            if (candidate.gameObject.scene == gameObject.scene) return candidate;
        }
        return canvases.Length > 0 ? canvases[0] : null;
    }

    private void AdoptBakedDesignUi()
    {
        designLoading = LoadingPanel;

        if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
        if (LevelSelectionPanel != null) LevelSelectionPanel.SetActive(false);

        if (loadingBarFiller == null && LoadingPanel != null)
            CacheLoadingBar();

        ShowOnly(menuScreen);
        RefreshStoreBalance();
    }

    private void BuildDesignUi(Canvas canvas)
    {
        LoadArt();
        artTitle = UiKit.TextureSprite("UI/title");

        if (canvas == null)
        {
            Debug.LogError("[MainMenu] No canvas found - the redesigned UI cannot be built.");
            return;
        }

        uiRoot = UiKit.Stretch(canvas.transform, "DesignUIRoot").gameObject;
        uiRoot.transform.SetAsLastSibling();

        // If the scene nests the Setting panel under the menu panel, move it out before the old
        // panel is hidden so Settings can still be opened from the redesigned screens.
        if (SettingPanel != null && MainMenuPanel != null &&
            SettingPanel.transform.IsChildOf(MainMenuPanel.transform))
        {
            SettingPanel.transform.SetParent(canvas.transform, false);
        }

        BuildMenuScreen();
        BuildGarageScreen();
        BuildCityScreen();
        BuildLevelsScreen();
        BuildStoreScreen();
        BuildLoadingScreen();

        // The old scene panels are replaced by the design layer; the Setting panel still
        // opens from OldPanel path, so keep it alive.
        if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
        if (LevelSelectionPanel != null) LevelSelectionPanel.SetActive(false);

        ShowOnly(menuScreen);
        RefreshStoreBalance();
    }

    GameObject NewScreen(string name)
    {
        Transform root = UiKit.Stretch(uiRoot.transform, name);
        root.gameObject.AddComponent<CanvasGroup>();
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    RectTransform NewFrame(GameObject screen)
    {
        var frame = UiKit.Rect(screen.transform, "Frame", 0f, 0f, DW, DH);
        frame.gameObject.AddComponent<DesignFrameScale>();
        return frame;
    }

    void Backdrop(GameObject screen, Texture2D tex, float brightness)
    {
        var rt = UiKit.Stretch(screen.transform, "Backdrop");
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.color = new Color(brightness, brightness, brightness, 1f);
        raw.raycastTarget = false;
        var cover = rt.gameObject.AddComponent<CoverRawImage>();
        cover.texture = tex;
    }

    void ShowOnly(GameObject screen)
    {
        GameObject[] all = { menuScreen, garageScreen, cityScreen, levelsScreen, storeScreen };
        foreach (GameObject s in all)
        {
            if (s != null) s.SetActive(s == screen);
        }
        if (screen != null) screen.transform.SetAsLastSibling();
    }

    void ScreenHeader(RectTransform frame, string kicker, string title, string tag)
    {
        UiKit.Text(frame, kicker, 66f, 46f, 700f, 18f, 11f,
            UiKit.Hex(0xEF8B3C), TextAlignmentOptions.MidlineLeft, 24f);
        UiKit.Text(frame, title, 64f, 70f, 900f, 54f, 54f, UiKit.Bone,
            TextAlignmentOptions.MidlineLeft, 2f);
        UiKit.Image(frame, "Rule", 64f, 132f, 300f, 2f,
            UiKit.HorizontalGradient(new[] { 0f, 1f },
                new[] { UiKit.Orange, UiKit.Alpha(UiKit.Orange, 0.12f) }), Color.white);

        if (!string.IsNullOrEmpty(tag))
            UiKit.Text(frame, tag, 1000f, 46f, 376f, 18f, 10f, UiKit.Hex(0x6F7A82),
                TextAlignmentOptions.MidlineRight, 26f);
    }

    #endregion

    #region Menu

    private void BuildMenuScreen()
    {
        menuScreen = NewScreen("Screen_Menu");
        Backdrop(menuScreen, artBg, 1f);

        Transform bg = menuScreen.transform;
        UiW.Shade(bg, true);
        UiW.Shade(bg, false, 0.55f);
        UiW.Vignette(bg);

        RectTransform frame = NewFrame(menuScreen);

        if (artTitle != null)
            UiKit.Image(frame, "Logo", 64f, 26f, 520f, 228f, artTitle, Color.white, true);

        UiKit.Text(frame, "Heavy duty · city service", 66f, 290f, 700f, 18f, 11f,
            UiKit.Orange2, TextAlignmentOptions.MidlineLeft, 26f);

        UiW.Button(frame, "Play", 64f, 344f, 392f, 98f, "Play", "Start service",
            UiButtonStyle.Primary, null, PlayButton);

        UnityAction rateUs = RateUsButton;
        designRateUs = UiW.Button(frame, "RateUs", 64f, 474f, 184f, 56f, "Rate us", null,
            UiButtonStyle.Secondary, UiIcon.Star, rateUs).gameObject;

        UiW.Button(frame, "Settings", 264f, 474f, 184f, 56f, "Settings", null,
            UiButtonStyle.Secondary, UiIcon.Gear, SettingButton);

        UiW.Button(frame, "Privacy", 64f, 546f, 184f, 56f, "Privacy", null,
            UiButtonStyle.Secondary, UiIcon.Shield, PolicyButton);

        Button quit = UiW.Button(frame, "Quit", 264f, 546f, 184f, 56f, "Quit", null,
            UiButtonStyle.Ghost, UiIcon.Power, QuitGame);
        designQuit = quit.gameObject;

#if UNITY_IOS
        designQuit.SetActive(false);
#endif

        UiW.Button(frame, "StorePill", 1240f, 38f, 136f, 46f, "Store", null,
            UiButtonStyle.Pill, UiIcon.Bag, OpenStore);

        BuildStatusChip(frame);

        UiKit.Text(frame, "V" + Application.version + "  ·  SERVICE READY", 66f, 770f, 420f, 18f,
            10.5f, UiKit.Hex(0x76828A), TextAlignmentOptions.MidlineLeft, 14f);
    }

    void BuildStatusChip(RectTransform frame)
    {
        UiKit.RoundedBorder(frame, "Status", 1116f, 724f, 260f, 48f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0C1013), 0.74f), UiKit.Hex(0x333C44));
        Transform chip = frame.Find("Status");

        UiKit.Image(chip, "Dot", 12f, 19f, 10f, 10f, UiKit.Round(5f), UiKit.Yellow);

        UiKit.Text(chip, "Routes ready", 30f, 0f, 120f, 48f, 9.5f,
            UiKit.Hex(0x9AA5AC), TextAlignmentOptions.MidlineLeft, 20f);
        UiKit.Solid(chip, "Divider", 152f, 16f, 1f, 16f, UiKit.Hex(0x333C44));
        UiKit.Text(chip, "Modern City", 164f, 0f, 84f, 48f, 9.5f,
            UiKit.Bone, TextAlignmentOptions.MidlineLeft, 16f);
    }

    #endregion

    #region Garage

    private void BuildGarageScreen()
    {
        garageScreen = NewScreen("Screen_Garage");

        var bgRt = UiKit.Stretch(garageScreen.transform, "Backdrop");
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.sprite = UiKit.VerticalGradient(new[] { 0f, 0.42f, 1f },
            new[] { UiKit.Hex(0x080A0C), UiKit.Hex(0x0D1013), UiKit.Hex(0x14181C) });
        bg.raycastTarget = false;

        var glowRt = UiKit.Stretch(garageScreen.transform, "Glow");
        var glow = glowRt.gameObject.AddComponent<Image>();
        glow.sprite = UiKit.Vignette();
        glow.color = UiKit.Alpha(UiKit.Orange2, 0.10f);
        glow.raycastTarget = false;

        for (int i = 1; i < 11; i++)
            UiKit.Solid(garageScreen.transform, "Wall" + i, i * 132f, 0f, 1f, DH,
                UiKit.Alpha(Color.white, 0.022f));

        UiKit.Solid(garageScreen.transform, "Floor", 0f, 652f, DW, 1f, UiKit.Alpha(Color.white, 0.10f));
        UiW.Shade(garageScreen.transform, false, 0.85f);

        RectTransform frame = NewFrame(garageScreen);
        ScreenHeader(frame, "Depot · unit select", "Garage", "STORAGE");

        for (int i = 0; i < 4; i++)
            BuildGarageRow(frame, i);

        UiKit.Text(frame, "4 units in fleet · preview rendered live", 64f, 596f, 700f, 20f,
            10.5f, UiKit.Hex(0x7E8990), TextAlignmentOptions.MidlineLeft, 12f);

        // hero bay
        UiKit.RoundedBorder(frame, "Bay", 600f, 150f, 780f, 446f, 3f, UiKit.Hex(0x101418), UiKit.Edge);
        Transform bay = frame.Find("Bay");
        var heroRt = UiKit.Rect(bay, "Preview", 1f, 1f, 778f, 444f);
        garageHero = heroRt.gameObject.AddComponent<RawImage>();
        garageHero.texture = artBg;
        garageHero.raycastTarget = false;
        var heroCover = heroRt.gameObject.AddComponent<CoverRawImage>();
        heroCover.texture = artBg;

        UiKit.Solid(bay, "BayShade", 1f, 1f, 778f, 444f, UiKit.Alpha(Color.black, 0.10f));
        var shade = UiKit.Image(bay, "BayGrad", 1f, 1f, 778f, 444f, UiKit.ShadeVertical(), Color.white);
        shade.color = UiKit.Alpha(Color.white, 0.85f);

        UiKit.RoundedBorder(bay, "BayChip", 18f, 16f, 86f, 24f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0A0D10), 0.68f), UiKit.Hex(0x3E474F));
        UiKit.Text(bay.Find("BayChip"), "Bay 01", 0f, 0f, 86f, 24f, 9f,
            UiKit.Hex(0xB9C2C8), TextAlignmentOptions.Center, 20f);

        UiKit.RoundedBorder(bay, "LiveChip", 674f, 16f, 88f, 24f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0A0D10), 0.62f), UiKit.Alpha(UiKit.Yellow, 0.35f));
        UiKit.Image(bay.Find("LiveChip"), "Dot", 10f, 8f, 8f, 8f, UiKit.Round(4f), UiKit.Yellow, false);
        UiKit.Text(bay.Find("LiveChip"), "Live", 24f, 0f, 60f, 24f, 9f,
            UiKit.Hex(0xE8CF85), TextAlignmentOptions.MidlineLeft, 18f);

        // name plate
        UiKit.RoundedBorder(frame, "Plate", 600f, 610f, 780f, 78f, 2f,
            UiKit.Hex(0x14191D), UiKit.Edge);
        UiKit.Solid(frame.Find("Plate"), "EdgeBar", 1f, 2f, 3f, 74f, UiKit.Orange);
        UiKit.Text(frame.Find("Plate"), "Selected unit", 20f, 12f, 300f, 14f, 9f,
            UiKit.Hex(0x8A959D), TextAlignmentOptions.MidlineLeft, 24f);
        garageNameLabel = UiKit.Text(frame.Find("Plate"), "Truck 01", 20f, 28f, 440f, 34f, 22f,
            UiKit.Hex(0xEFE9DE), TextAlignmentOptions.MidlineLeft, 6f);

        UiKit.RoundedBorder(frame.Find("Plate"), "SelChip", 640f, 26f, 120f, 26f, 2f,
            UiKit.Alpha(UiKit.Orange, 0.13f), UiKit.Alpha(UiKit.Orange, 0.55f));
        UiKit.Text(frame.Find("Plate").Find("SelChip"), "Selected", 0f, 0f, 120f, 26f, 9.5f,
            UiKit.Hex(0xFFB271), TextAlignmentOptions.Center, 18f);

        UiW.Button(frame, "Back", 64f, 704f, 168f, 58f, "Back", null,
            UiButtonStyle.Ghost, UiIcon.ChevronLeft, BackToMenuFromGarage);

        UiW.Button(frame, "Continue", 1064f, 700f, 312f, 66f, "Continue", "City selection",
            UiButtonStyle.Primary, null, ContinueFromGarage);

        RefreshGarageUi();
    }

    void BuildGarageRow(RectTransform frame, int index)
    {
        float y = 176f + index * 104f;
        var row = new GarageRow();

        var root = UiKit.Rect(frame, "TruckRow" + index, 64f, y, 474f, 88f);

        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x343D45);
        border.raycastTarget = false;
        row.border = border;

        row.fill = UiKit.Rounded(root, "Fill", 1f, 1f, 472f, 86f, 2.5f, UiKit.Hex(0x171C21));

        var edge = UiKit.Solid(root, "EdgeBar", 1f, 1f, 3f, 86f, UiKit.Orange);
        row.edge = edge.gameObject;

        var thumbRt = UiKit.Rect(root, "Thumb", 12f, 13f, 104f, 62f);
        row.thumb = thumbRt.gameObject.AddComponent<RawImage>();
        row.thumb.texture = artBg;
        row.thumb.raycastTarget = false;
        row.thumb.uvRect = ThumbCrop(index);

        UiKit.Solid(root, "ThumbEdge", 12f, 13f, 104f, 1f, UiKit.Alpha(Color.white, 0.10f));

        UiKit.RoundedBorder(root, "Badge", 22f, 22f, 26f, 18f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0A0D10), 0.66f), UiKit.Hex(0x3E474F));
        UiKit.Text(root.Find("Badge"), "0" + (index + 1), 0f, 0f, 26f, 18f, 9f,
            UiKit.Hex(0xC7D0D5), TextAlignmentOptions.Center, 6f);

        row.name = UiKit.Text(root, "", 134f, 16f, 300f, 28f, 20f, UiKit.Bone,
            TextAlignmentOptions.MidlineLeft, 5f);

        UiKit.Text(root, "Livery", 134f, 44f, 300f, 18f, 10f, UiKit.Hex(0x8A959D),
            TextAlignmentOptions.MidlineLeft, 10f).text =
            index < truckLiveries.Length ? truckLiveries[index] : "Refuse body";

        var check = UiKit.Rect(root, "Check", 434f, 32f, 24f, 24f);
        var checkBg = check.gameObject.AddComponent<Image>();
        checkBg.sprite = UiKit.Round(12f);
        checkBg.type = Image.Type.Sliced;
        checkBg.color = UiKit.Orange;
        checkBg.raycastTarget = false;
        UiKit.Icon(check, "Icon", 5f, 5f, 14f, UiIcon.Check, UiKit.Hex(0x1A0C02));
        row.check = check.gameObject;

        var btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = row.fill;
        row.fill.raycastTarget = true;
        int captured = index;
        btn.onClick.AddListener(() => SelectTruck(captured));
        root.gameObject.AddComponent<PressScale>();
        row.button = btn;

        garageRows.Add(row);
    }

    static Rect ThumbCrop(int index)
    {
        switch (index)
        {
            case 0: return new Rect(0.30f, 0.30f, 0.34f, 0.44f);
            case 1: return new Rect(0.58f, 0.34f, 0.32f, 0.42f);
            case 2: return new Rect(0.06f, 0.32f, 0.34f, 0.44f);
            default: return new Rect(0.62f, 0.18f, 0.34f, 0.44f);
        }
    }

    #endregion

    #region City

    private void BuildCityScreen()
    {
        cityScreen = NewScreen("Screen_City");
        Backdrop(cityScreen, artBg2, 0.42f);
        UiW.Shade(cityScreen.transform, false, 0.9f);
        UiW.Vignette(cityScreen.transform);

        RectTransform frame = NewFrame(cityScreen);
        ScreenHeader(frame, "Service area · 5 regions", "City Selection", "CITY");

        UiKit.RoundedBorder(frame, "OpenChip", 1116f, 96f, 260f, 30f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0C1013), 0.72f), UiKit.Edge);
        UiKit.Text(frame.Find("OpenChip"), "01", 12f, 0f, 30f, 30f, 9.5f,
            UiKit.Hex(0xFFA35C), TextAlignmentOptions.MidlineLeft, 18f);
        UiKit.Text(frame.Find("OpenChip"), "/  05 open", 42f, 0f, 120f, 30f, 9.5f,
            UiKit.Hex(0xA7B1B8), TextAlignmentOptions.MidlineLeft, 18f);

        BuildCityCard(frame, 0, "Modern City", "Downtown grid · 20 jobs", true);
        BuildCityCard(frame, 1, "Industrial Zone", "Freight yards · heavy loads", false);
        BuildCityCard(frame, 2, "Desert Highway", "Long haul · high speed", false);
        BuildCityCard(frame, 3, "Mountain Roads", "Grades · hairpins · fog", false);
        BuildCityCard(frame, 4, "Rural Countryside", "Farm tracks · low bridges", false);

        UiW.Button(frame, "Back", 64f, 704f, 168f, 58f, "Back", null,
            UiButtonStyle.Ghost, UiIcon.ChevronLeft, BackToGarage);

        UiW.Button(frame, "Continue", 1064f, 700f, 312f, 66f, "Continue", "Level selection",
            UiButtonStyle.Primary, null, ContinueFromCity);
    }

    void BuildCityCard(RectTransform frame, int index, string name, string sub, bool unlocked)
    {
        float x = 64f + index * 264f;
        var root = UiKit.Rect(frame, "City" + index, x, 196f, 248f, 430f);

        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = unlocked ? UiKit.Orange : UiKit.Hex(0x3A434B);
        border.raycastTarget = false;

        float inset = unlocked ? 2f : 1f;
        var fill = UiKit.Rounded(root, "Fill", inset, inset, 248f - inset * 2f, 430f - inset * 2f,
            Mathf.Max(1f, 3f - inset), UiKit.Hex(0x15191D));
        if (unlocked) fill.color = UiKit.Hex(0x1B2126);

        var prev = UiKit.Rect(root, "Preview", inset, inset, 248f - inset * 2f, 196f);
        // RawImage carries the photo for the open area; a locked card draws a single Image
        // instead, because a GameObject can only host one Graphic (RawImage or Image, not both).
        if (unlocked)
        {
            var prevImg = prev.gameObject.AddComponent<RawImage>();
            prevImg.raycastTarget = false;
            prevImg.texture = artBg2;
            var cover = prev.gameObject.AddComponent<CoverRawImage>();
            cover.texture = artBg2;
            UiKit.Image(prev, "PrevShade", 0f, 0f, 244f, 196f, UiKit.ShadeVertical(), Color.white);
            UiW.HazardStrip(prev, 0f, 0f, 244f, 4f);
        }
        else
        {
            UiKit.Image(prev, "LockShade", 0f, 0f, 246f, 196f,
                UiKit.VerticalGradient(new[] { 0f, 1f }, new[] { UiKit.Hex(0x14181B), UiKit.Hex(0x2A3239) }),
                Color.white);
            UiKit.Icon(prev, "Lock", 111f, 86f, 26f, UiIcon.Lock, UiKit.Hex(0x5D686F));
        }

        UiKit.Text(root, "Area 0" + (index + 1) + (unlocked ? " · unlocked" : ""), 16f, 212f, 210f, 16f,
            9f, unlocked ? UiKit.Orange2 : UiKit.Hex(0x6E7981), TextAlignmentOptions.MidlineLeft, 18f);

        UiKit.Text(root, name, 16f, 234f, 216f, 46f, 22f, unlocked ? UiKit.Bone : UiKit.Hex(0x9FA9B0),
            TextAlignmentOptions.TopLeft, 4f);

        UiKit.Text(root, sub, 16f, 284f, 216f, 18f, 10.5f, UiKit.Hex(0x8A959D),
            TextAlignmentOptions.MidlineLeft, 8f);

        UiKit.RoundedBorder(root, "State", 16f, 386f, unlocked ? 84f : 108f, 22f, 2f,
            unlocked ? UiKit.Alpha(UiKit.Orange, 0.13f) : UiKit.Alpha(UiKit.Ink, 0.5f),
            unlocked ? UiKit.Alpha(UiKit.Orange, 0.55f) : UiKit.Hex(0x3A434B));
        UiKit.Text(root.Find("State"), unlocked ? "Active" : "Coming soon", 0f, 0f, unlocked ? 84f : 108f, 22f,
            9.5f, unlocked ? UiKit.Hex(0xFFB271) : UiKit.Hex(0x7E8990), TextAlignmentOptions.Center, 18f);

        UiKit.Text(root, "0" + (index + 1), 150f, 292f, 90f, 110f, 74f,
            UiKit.Alpha(Color.white, 0.045f), TextAlignmentOptions.BottomRight, 2f);

        if (unlocked)
        {
            var disc = UiKit.Image(root, "Check", 208f, 206f, 30f, 30f, UiKit.Round(15f), UiKit.Orange);
            disc.type = Image.Type.Sliced;
            UiKit.Icon(root.Find("Check"), "Icon", 8f, 8f, 14f, UiIcon.Check, UiKit.Hex(0x1A0C02));

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = fill;
            fill.raycastTarget = true;
            btn.onClick.AddListener(ContinueFromCity);
            root.gameObject.AddComponent<PressScale>();
            cityActiveButton = btn;
        }
    }

    #endregion

    #region Levels

    private void BuildLevelsScreen()
    {
        levelsScreen = NewScreen("Screen_Levels");
        Backdrop(levelsScreen, artBg2, 0.34f);
        UiW.Shade(levelsScreen.transform, false, 0.9f);
        UiW.Vignette(levelsScreen.transform);

        RectTransform frame = NewFrame(levelsScreen);
        ScreenHeader(frame, "Modern City · route sheet", "Level Selection", "LEVELS");

        // info panel
        UiKit.RoundedBorder(frame, "Info", 64f, 176f, 360f, 540f, 3f, UiKit.Hex(0x0D1014), UiKit.Edge);
        Transform info = frame.Find("Info");

        var thumbRt = UiKit.Rect(info, "CityThumb", 1f, 1f, 358f, 175f);
        var thumb = thumbRt.gameObject.AddComponent<RawImage>();
        thumb.texture = artBg2;
        thumb.raycastTarget = false;
        var cover = thumbRt.gameObject.AddComponent<CoverRawImage>();
        cover.texture = artBg2;
        UiKit.Image(info, "ThumbShade", 1f, 1f, 358f, 175f, UiKit.ShadeVertical(), Color.white);

        UiKit.Text(info, "Active area", 20f, 126f, 300f, 14f, 9f,
            UiKit.Hex(0xFFA35C), TextAlignmentOptions.MidlineLeft, 24f);
        UiKit.Text(info, "Modern City", 20f, 143f, 320f, 30f, 24f,
            UiKit.Hex(0xF2EEE6), TextAlignmentOptions.MidlineLeft, 5f);

        UiKit.Text(info, "Route progress", 20f, 208f, 200f, 14f, 9.5f,
            UiKit.Hex(0x8A959D), TextAlignmentOptions.MidlineLeft, 20f);
        levelProgressLabel = UiKit.Text(info, "00 / 20", 200f, 204f, 140f, 22f, 15f,
            UiKit.Bone, TextAlignmentOptions.MidlineRight, 6f);

        var barTrack = UiKit.RoundedBorder(info, "Track", 20f, 232f, 320f, 8f, 2f,
            UiKit.Hex(0x222A31), UiKit.Hex(0x333C44));
        levelProgressFill = UiKit.Rect(info.Find("Track"), "Fill", 1f, 1f, 10f, 6f).GetComponent<RectTransform>();
        var fillImg = levelProgressFill.gameObject.AddComponent<Image>();
        fillImg.sprite = UiKit.Round(1.5f);
        fillImg.type = Image.Type.Sliced;
        fillImg.color = UiKit.Orange2;
        fillImg.raycastTarget = false;

        UiKit.RoundedBorder(info, "Hint", 20f, 262f, 320f, 56f, 2f,
            UiKit.Alpha(Color.white, 0.025f), UiKit.Hex(0x2E363D));
        var hint = UiKit.Text(info.Find("Hint"),
            "Pick a bay to deploy. Locked bays open as earlier jobs are cleared.",
            14f, 10f, 292f, 40f, 11f, UiKit.Hex(0x98A3AB), TextAlignmentOptions.TopLeft, 0f, false);
        hint.enableWordWrapping = true;

        UiKit.Solid(info, "Sep", 20f, 336f, 320f, 1f, UiKit.Hex(0x2A3239));

        LegendRow(info, 352f, UiIcon.Check, "Cleared bay", UiKit.Orange2);
        LegendRow(info, 380f, UiIcon.Lock, "Locked", UiKit.Hex(0x5F6A72));

        UiKit.RoundedBorder(info, "NextLegend", 20f, 404f, 14f, 14f, 1.5f,
            Color.clear, UiKit.Orange, 2f);
        UiKit.Text(info, "Next job", 44f, 400f, 200f, 20f, 9f, UiKit.Hex(0x8A959D),
            TextAlignmentOptions.MidlineLeft, 18f);

        UiW.Button(info, "Back", 20f, 466f, 160f, 54f, "Back", null,
            UiButtonStyle.Ghost, UiIcon.ChevronLeft, BackToCity);

        for (int i = 0; i < 20; i++)
        {
            int col = i % 5;
            int row = i / 5;
            BuildLevelTile(frame, i, 456f + col * 178f, 176f + row * 130f);
        }

        RefreshLevelsUi();
    }

    void LegendRow(Transform info, float y, UiIcon icon, string label, Color color)
    {
        UiKit.Icon(info, "Legend" + label, 22f, y - 4f, 14f, icon, color);
        UiKit.Text(info, label, 44f, y - 10f, 240f, 24f, 9f, UiKit.Hex(0x8A959D),
            TextAlignmentOptions.MidlineLeft, 18f);
    }

    void BuildLevelTile(RectTransform frame, int index, float x, float y)
    {
        var tile = new LevelTile();
        var root = UiKit.Rect(frame, "Level" + (index + 1), x, y, 164f, 116f);

        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x3A434B);
        border.raycastTarget = false;
        tile.border = border;

        tile.fill = UiKit.Rounded(root, "Fill", 1f, 1f, 162f, 114f, 2.5f, UiKit.Hex(0x1D2429));

        tile.number = UiKit.Text(root, "Num", 14f, 12f, 100f, 34f, 26f, UiKit.Bone,
            TextAlignmentOptions.MidlineLeft, 6f);
        tile.number.text = (index + 1).ToString("00");

        tile.status = UiKit.Text(root, "", 14f, 82f, 120f, 18f, 9f, UiKit.Orange2,
            TextAlignmentOptions.MidlineLeft, 16f);

        tile.checkIcon = UiKit.Icon(root, "Check", 130f, 12f, 14f, UiIcon.Check, UiKit.Orange2).gameObject;
        tile.statusIcon = UiKit.Icon(root, "Lock", 130f, 12f, 14f, UiIcon.Lock, UiKit.Hex(0x5F6A72)).gameObject;

        var btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = tile.fill;
        tile.fill.raycastTarget = true;
        int captured = index;
        btn.onClick.AddListener(() => LevelSelect(captured));
        root.gameObject.AddComponent<PressScale>();
        tile.button = btn;

        levelTiles.Add(tile);
    }

    #endregion

    #region Store

    private void BuildStoreScreen()
    {
        storeScreen = NewScreen("Screen_Store");

        Backdrop(storeScreen, artBg, 0.42f);

        var dim = UiKit.Stretch(storeScreen.transform, "Dim");
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = UiKit.Alpha(UiKit.Ink, 0.62f);
        dimImg.raycastTarget = true;

        RectTransform frame = NewFrame(storeScreen);

        RectTransform body;
        RectTransform panel = UiW.Panel(frame, "StorePanel", 180f, 55f, 1080f, 700f,
            "Store", "Supply depot", out body);

        // header extras
        UiW.Square(panel, "Close", 1022f, 19f, 34f, UiIcon.Close, UiKit.Hex(0xC3CAD0),
            UiKit.Hex(0x2A333A), CloseStore);

        var bal = UiKit.RoundedBorder(panel, "Balance", 872f, 19f, 140f, 36f, 2f,
            UiKit.Hex(0x1A1F24), UiKit.Hex(0x4A535B));
        CoinIcon(panel.Find("Balance"), 10f, 8f, 20f);
        storeBalanceLabel = UiKit.Text(panel.Find("Balance"), "0", 38f, 0f, 92f, 36f, 17f,
            UiKit.Bone, TextAlignmentOptions.MidlineLeft, 5f);

        BuildFeatured(body);
        BuildCoinPack(body, 440f, 34f, ProductName.Coins1, "1,000", "Starter pack", "$0.99", false, null);
        BuildCoinPack(body, 756f, 34f, ProductName.Coins2, "2,000", "Plus bonus", "$3.99", true, "Popular");
        BuildCoinPack(body, 440f, 226f, ProductName.Coins3, "4,000", "Full tank", "$9.99", false, null);
        BuildRemoveAds(body, 756f, 226f);

        BuildFreeCoinsRow(body);

        var restore = UiKit.Rect(body, "Restore", 440f, 492f, 240f, 32f);
        var restoreHit = restore.gameObject.AddComponent<Image>();
        restoreHit.color = Color.clear;
        restoreHit.raycastTarget = true;
        UiKit.Text(restore, "Restore purchases", 0f, 0f, 240f, 32f, 11f,
            UiKit.Hex(0x6F7A83), TextAlignmentOptions.MidlineLeft, 0f, false);
        var restoreBtn = restore.gameObject.AddComponent<Button>();
        restoreBtn.targetGraphic = restoreHit;
        restoreBtn.onClick.AddListener(RestorePurchases);

        UiKit.Icon(body, "LockNote", 440f, 596f, 12f, UiIcon.Lock, UiKit.Hex(0x5F6A72));
        UiKit.Text(body, "Processed by the platform store", 460f, 590f, 420f, 20f, 9.5f,
            UiKit.Hex(0x5F6A72), TextAlignmentOptions.MidlineLeft, 12f);

        UiW.Button(body, "Back", 872f, 552f, 184f, 56f, "Back", null,
            UiButtonStyle.Ghost, UiIcon.ChevronLeft, CloseStore);

        RefreshStoreBalance();
    }

    void BuildFeatured(RectTransform body)
    {
        var root = UiKit.Rect(body, "Featured", 24f, 34f, 392f, 560f);
        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x3B444C);
        border.raycastTarget = false;

        var imgRt = UiKit.Rect(root, "Art", 1f, 1f, 390f, 251f);
        var img = imgRt.gameObject.AddComponent<RawImage>();
        img.texture = artBg;
        img.uvRect = new Rect(0.22f, 0.30f, 0.42f, 0.34f);
        img.raycastTarget = false;
        UiKit.Image(root, "ArtShade", 1f, 1f, 390f, 251f, UiKit.ShadeVertical(), Color.white);

        UiKit.Solid(root, "ValueTab", 278f, 22f, 112f, 30f, UiKit.Yellow);
        UiKit.Text(root, "Best value", 278f, 22f, 112f, 30f, 9.5f, UiKit.Hex(0x221802),
            TextAlignmentOptions.Center, 20f);

        UiKit.Text(root, "Featured supply drop", 20f, 206f, 350f, 16f, 9f,
            UiKit.Hex(0xFFB271), TextAlignmentOptions.MidlineLeft, 24f);
        UiKit.Text(root, "Starter bundle", 20f, 226f, 352f, 34f, 26f,
            UiKit.Hex(0xF2EEE6), TextAlignmentOptions.MidlineLeft, 5f);

        FeatureLine(root, 300f, "5,000 coins");
        FeatureLine(root, 328f, "Remove ads");
        FeatureLine(root, 356f, "Exclusive livery");

        var buy = UiW.Button(root, "Buy", 20f, 474f, 352f, 64f, "Get bundle", "One-time purchase",
            UiButtonStyle.Primary, null, null);
        var price = UiKit.Text(root.Find("Buy"), "$4.99", 240f, 0f, 96f, 64f, 22f,
            UiKit.Hex(0x1A0C02), TextAlignmentOptions.MidlineRight, 4f);
        var iap = buy.gameObject.AddComponent<IAPButton>();
        iap.productName = ProductName.BestBundle;
        iap.priceText = price;
        price.text = "$4.99";
    }

    void FeatureLine(Transform parent, float y, string text)
    {
        UiKit.Icon(parent, "Tick" + y, 20f, y, 14f, UiIcon.Check, UiKit.Hex(0xFF9A4A));
        UiKit.Text(parent, text, 44f, y - 2f, 300f, 18f, 12f, UiKit.Hex(0xC2CBCF),
            TextAlignmentOptions.MidlineLeft, 0f, false);
    }

    void BuildCoinPack(RectTransform body, float x, float y, ProductName product,
        string amount, string caption, string price, bool highlighted, string ribbon)
    {
        var root = UiKit.Rect(body, "Pack" + product, x, y, 300f, 176f);
        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = highlighted ? UiKit.Alpha(UiKit.Orange, 0.60f) : UiKit.Hex(0x3B444C);
        border.raycastTarget = false;

        UiKit.Rounded(root, "Fill", 1f, 1f, 298f, 174f, 2.5f,
            highlighted ? UiKit.Hex(0x191612) : UiKit.Hex(0x14181D));

        if (ribbon != null)
        {
            UiKit.Solid(root, "Ribbon", 228f, 0f, 71f, 24f, UiKit.Alpha(UiKit.Orange, 0.9f));
            UiKit.Text(root, ribbon, 228f, 0f, 71f, 24f, 8.5f, UiKit.Hex(0x1A0C02),
                TextAlignmentOptions.Center, 18f);
        }

        CoinIcon(root, 16f, 18f, 26f);
        UiKit.Text(root, amount, 52f, 14f, 220f, 32f, 26f, UiKit.Hex(0xEFE9DE),
            TextAlignmentOptions.MidlineLeft, 4f);

        UiKit.Text(root, caption, 16f, 58f, 240f, 18f, 10f,
            highlighted ? UiKit.Hex(0xA08E82) : UiKit.Hex(0x87929A),
            TextAlignmentOptions.MidlineLeft, 10f);

        var priceText = UiKit.Text(root, "Price", 16f, 132f, 120f, 24f, 15f,
            highlighted ? UiKit.Hex(0xFFB271) : UiKit.Hex(0xD9D3C8), TextAlignmentOptions.MidlineLeft, 4f);
        priceText.text = price;

        var get = UiKit.Rect(root, "Get", 236f, 130f, 48f, 28f);
        var getBorder = get.gameObject.AddComponent<Image>();
        getBorder.sprite = UiKit.Round(2f);
        getBorder.type = Image.Type.Sliced;
        getBorder.color = highlighted ? UiKit.Alpha(UiKit.Orange, 0.6f) : UiKit.Hex(0x3B444C);
        getBorder.raycastTarget = false;
        UiKit.Rounded(get, "Fill", 1f, 1f, 46f, 26f, 1.5f, Color.clear);
        UiKit.Text(get, "Get", 0f, 0f, 48f, 28f, 9f,
            highlighted ? UiKit.Hex(0xFFB271) : UiKit.Hex(0x6F7A83), TextAlignmentOptions.Center, 16f);

        var btn = get.gameObject.AddComponent<Button>();
        btn.targetGraphic = getBorder;
        getBorder.raycastTarget = true;
        var iap = get.gameObject.AddComponent<IAPButton>();
        iap.productName = product;
        iap.priceText = priceText;
        get.gameObject.AddComponent<PressScale>();
    }

    void BuildRemoveAds(RectTransform body, float x, float y)
    {
        var root = UiKit.Rect(body, "RemoveAds", x, y, 300f, 176f);
        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(3f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x3B444C);
        border.raycastTarget = false;
        UiKit.Rounded(root, "Fill", 1f, 1f, 298f, 174f, 2.5f, UiKit.Hex(0x14181D));

        UiKit.Icon(root, "Shield", 16f, 18f, 26f, UiIcon.Shield, UiKit.Hex(0xC2CBCF));
        UiKit.Text(root, "Remove ads", 52f, 14f, 220f, 46f, 19f, UiKit.Hex(0xEFE9DE),
            TextAlignmentOptions.MidlineLeft, 5f);

        UiKit.Text(root, "Permanent · all modes", 16f, 62f, 240f, 18f, 10f,
            UiKit.Hex(0x87929A), TextAlignmentOptions.MidlineLeft, 8f);

        var priceText = UiKit.Text(root, "Price", 16f, 132f, 120f, 24f, 15f,
            UiKit.Hex(0xD9D3C8), TextAlignmentOptions.MidlineLeft, 4f);
        priceText.text = "$2.99";

        var get = UiKit.Rect(root, "Get", 236f, 130f, 48f, 28f);
        var getBorder = get.gameObject.AddComponent<Image>();
        getBorder.sprite = UiKit.Round(2f);
        getBorder.type = Image.Type.Sliced;
        getBorder.color = UiKit.Hex(0x3B444C);
        getBorder.raycastTarget = false;
        UiKit.Text(get, "Get", 0f, 0f, 48f, 28f, 9f, UiKit.Hex(0x6F7A83),
            TextAlignmentOptions.Center, 16f);

        var btn = get.gameObject.AddComponent<Button>();
        btn.targetGraphic = getBorder;
        getBorder.raycastTarget = true;
        var iap = get.gameObject.AddComponent<IAPButton>();
        iap.productName = ProductName.RemoveAds;
        iap.priceText = priceText;
        get.gameObject.AddComponent<PressScale>();
    }

    void BuildFreeCoinsRow(RectTransform body)
    {
        var root = UiKit.Rect(body, "FreeCoins", 440f, 418f, 616f, 62f);
        var border = root.gameObject.AddComponent<Image>();
        border.sprite = UiKit.Round(2f);
        border.type = Image.Type.Sliced;
        border.color = UiKit.Hex(0x4A535B);
        border.raycastTarget = false;
        var fill = UiKit.Rounded(root, "Fill", 1f, 1f, 614f, 60f, 1.5f, UiKit.Hex(0x161B20));
        UiKit.Solid(root, "YellowEdge", 1f, 1f, 3f, 60f, UiKit.Yellow);

        UiKit.Icon(root, "Play", 16f, 21f, 20f, UiIcon.Play, UiKit.Yellow);
        UiKit.Text(root, "Free coins", 48f, 12f, 260f, 18f, 13f, UiKit.Bone,
            TextAlignmentOptions.MidlineLeft, 12f);
        UiKit.Text(root, "Watch a short ad", 48f, 32f, 260f, 16f, 9.5f, UiKit.Hex(0x87929A),
            TextAlignmentOptions.MidlineLeft, 12f);
        UiKit.Text(root, "+500", 540f, 0f, 60f, 62f, 11f, UiKit.Hex(0xF0D27A),
            TextAlignmentOptions.MidlineRight, 14f);

        var btn = root.gameObject.AddComponent<Button>();
        btn.targetGraphic = fill;
        fill.raycastTarget = true;
        root.gameObject.AddComponent<StoreRewardedButton>();
        root.gameObject.AddComponent<PressScale>();
    }

    void CoinIcon(Transform parent, float x, float y, float size)
    {
        var disc = UiKit.Image(parent, "Coin", x, y, size, size, UiKit.Round(size * 0.5f), UiKit.Yellow);
        disc.type = Image.Type.Sliced;
        UiKit.Text(parent, "C", x, y, size, size, size * 0.52f, UiKit.Hex(0x6B4B05),
            TextAlignmentOptions.Center, 0f);
    }

    public void RestorePurchases()
    {
        if (IAPManager.Instance != null)
            IAPManager.Instance.RestorePurchases();
        else
            UiW.Toast(storeScreen.transform, "Purchases are not available yet.");
    }

    #endregion

    #region Loading

    private void BuildLoadingScreen()
    {
        designLoading = NewScreen("Screen_Loading");
        LoadingPanel = designLoading;

        Backdrop(designLoading, artBg2, 0.50f);
        UiW.Shade(designLoading.transform, false, 0.95f);
        UiW.Vignette(designLoading.transform);

        RectTransform frame = NewFrame(designLoading);

        if (artTitle != null)
            UiKit.Image(frame, "Logo", 570f, 212f, 300f, 132f, artTitle, Color.white, true);

        UiKit.RoundedBorder(frame, "NextChip", 630f, 364f, 180f, 28f, 2f,
            UiKit.Alpha(UiKit.Hex(0x0A0D10), 0.68f), UiKit.Hex(0x3B444C));
        loadingNextLabel = UiKit.Text(frame.Find("NextChip"), "Next · Garage", 0f, 0f, 180f, 28f, 9.5f,
            UiKit.Hex(0xB9C2C8), TextAlignmentOptions.Center, 20f);

        UiKit.Text(frame, "Loading", 0f, 402f, DW, 46f, 40f, UiKit.Hex(0xF2EEE6),
            TextAlignmentOptions.Center, 16f);

        var track = UiKit.RoundedBorder(frame, "Track", 340f, 462f, 760f, 12f, 2f,
            UiKit.Hex(0x20272D), UiKit.Hex(0x414A52));

        var fillRt = UiKit.Rect(track.transform, "BarFiller", 1f, 1f, 758f, 10f);
        var fill = fillRt.gameObject.AddComponent<Image>();
        fill.sprite = UiKit.SolidSprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0f;
        fill.color = UiKit.Orange;
        fill.raycastTarget = false;
        loadingBarFiller = fill;

        UiW.HazardStrip(frame, 334f, 458f, 12f, 20f, true);
        UiW.HazardStrip(frame, 1094f, 458f, 12f, 20f, true);

        UiKit.Text(frame, "Tip — watch for traffic on tight streets", 340f, 486f, 560f, 22f, 11f,
            UiKit.Hex(0x87929A), TextAlignmentOptions.MidlineLeft, 16f);
        loadingPercentLabel = UiKit.Text(frame, "0%", 980f, 484f, 120f, 24f, 24f,
            UiKit.Hex(0xF2EEE6), TextAlignmentOptions.MidlineRight, 6f);

        // The overlay lives on the canvas itself so SetAsLastSibling always raises it above the
        // design screens and the scene Setting panel, whichever happens to be on top.
        designLoading.transform.SetParent(uiRoot.transform.parent, false);
        designLoading.transform.SetAsLastSibling();

        var overlayCanvas = designLoading.AddComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 100;
        designLoading.AddComponent<GraphicRaycaster>();
        designLoading.AddComponent<CanvasGroup>();
    }

    #endregion

    #region Bake

#if UNITY_EDITOR
    // Runs from Tools > Garbage Truck > Bake Editable UI Into Scene. The screens become real
    // scene objects with serialized references on this component and persistent onClick calls.
    [ContextMenu("Bake Editable UI Into Scene")]
    public void BakeDesignUiEditor()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("[MainMenu] Exit play mode before baking the design UI.");
            return;
        }

        Canvas canvas = ResolveCanvas();
        if (canvas == null)
        {
            Debug.LogError("[MainMenu] No Canvas found - cannot bake the design UI.");
            return;
        }

        if (uiRoot != null) DestroyImmediate(uiRoot);
        Transform stale = canvas.transform.Find("Screen_Loading");
        if (stale != null) DestroyImmediate(stale.gameObject);

        UiKit.ResetCaches();
        ResetDesignUiFields();
        BuildDesignUi(canvas);
        if (uiRoot == null) return;

        WireBakedActions();

        // The build added script listeners for the current editor session; persistent calls are
        // the ones that survive, so drop the closures view.
        foreach (Button button in uiRoot.GetComponentsInChildren<Button>(true))
            button.onClick.RemoveAllListeners();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(gameObject.scene);
        Debug.Log("[MainMenu] Design UI baked into scene '" + gameObject.scene.name + "'.");
    }

    void ResetDesignUiFields()
    {
        uiRoot = null;
        menuScreen = null;
        garageScreen = null;
        cityScreen = null;
        levelsScreen = null;
        storeScreen = null;
        designRateUs = null;
        designQuit = null;
        cityActiveButton = null;
        designLoading = null;
        loadingBarFiller = null;
        loadingNextLabel = null;
        loadingPercentLabel = null;
        storeBalanceLabel = null;
        garageHero = null;
        garageNameLabel = null;
        levelProgressLabel = null;
        levelProgressFill = null;
        garageRows.Clear();
        levelTiles.Clear();
        LoadingPanel = null;
    }

    void WireBakedActions()
    {
        RectTransform menu = FrameOf(menuScreen);
        WireButton(menu, "Play", PlayButton);
        WireButton(menu, "RateUs", RateUsButton);
        WireButton(menu, "Settings", SettingButton);
        WireButton(menu, "Privacy", PolicyButton);
        WireButton(menu, "Quit", QuitGame);
        WireButton(menu, "StorePill", OpenStore);

        RectTransform garage = FrameOf(garageScreen);
        WireButton(garage, "Back", BackToMenuFromGarage);
        WireButton(garage, "Continue", ContinueFromGarage);
        for (int i = 0; i < garageRows.Count; i++)
            WireInt(garageRows[i].button, SelectTruck, i);

        RectTransform city = FrameOf(cityScreen);
        WireButton(city, "Back", BackToGarage);
        WireButton(city, "Continue", ContinueFromCity);
        WireButton(cityActiveButton, ContinueFromCity);

        RectTransform levels = FrameOf(levelsScreen);
        WireButton(levels, "Info/Back", BackToCity);
        for (int i = 0; i < levelTiles.Count; i++)
            WireInt(levelTiles[i].button, LevelSelect, i);

        RectTransform store = FrameOf(storeScreen);
        WireButton(store, "StorePanel/Close", CloseStore);
        WireButton(store, "StorePanel/Body/Back", CloseStore);
        WireButton(store, "StorePanel/Body/Restore", RestorePurchases);
    }

    static RectTransform FrameOf(GameObject screen)
    {
        if (screen == null) return null;
        return screen.transform.Find("Frame") as RectTransform;
    }

    static void WireButton(RectTransform frame, string path, UnityAction action)
    {
        Transform target = frame != null ? frame.Find(path) : null;
        if (target == null) return;
        WireButton(target.GetComponent<Button>(), action);
    }

    static void WireButton(Button button, UnityAction action)
    {
        if (button == null || action == null) return;
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    static void WireInt(Button button, UnityAction<int> action, int value)
    {
        if (button == null || action == null) return;
        UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, action, value);
    }
#endif

    #endregion
}
