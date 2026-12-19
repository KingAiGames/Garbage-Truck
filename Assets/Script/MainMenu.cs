using System.Collections;
using MangoMango.Advertisement;
using MangoMango.IAP;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class MainMenu : MonoBehaviour
{
    public GameObject MainMenuPanel;
    public GameObject LevelSelectionPanel;
    public GameObject LoadingPanel;
    public GameObject SettingPanel;

    public GameObject[] Levels;

    public string PrivacyLink;

    [Tooltip("Numeric App Store ID (the number after 'id' in the App Store link). iOS review sheet needs it.")]
    public string iOSAppStoreId = "";

    [Tooltip("Names shown in the Garage, in the same order as GameManger.Trucks.")]
    public string[] truckNames = { "Truck 1", "Truck 2", "Truck 3", "Truck 4" };

    private const int TotalJobs = 20;

    private int LevelNum;

    private CanvasGroup loadingCanvasGroup;
    private Coroutine loadingRoutine;

    private RemoteConfigManager remoteConfig;

    void Start()
    {
        Time.timeScale = 1;
        CheckLevelsStatus();

        if (truckNames == null || truckNames.Length == 0)
            truckNames = new[] { "Truck 1", "Truck 2", "Truck 3", "Truck 4" };

        remoteConfig = RemoteConfigManager.Instance;

        InitDesignUi();
        RebindPanelBackButtons();
        RefreshRateUsVisibility();

        if (remoteConfig != null)
            remoteConfig.onInitializationComplete += RefreshRateUsVisibility;

        CoinManager.OnCoinsChanged += HandleCoinsChanged;

        if (PlayerPrefs.GetInt("HasPlayedGame", 0) == 1)
            ShowLoadingTransition("Main menu", () => StartCoroutine(Delay()));
        else
            StartCoroutine(Delay());
    }

    private void OnDestroy()
    {
        CoinManager.OnCoinsChanged -= HandleCoinsChanged;
        if (remoteConfig != null)
            remoteConfig.onInitializationComplete -= RefreshRateUsVisibility;
    }

    IEnumerator Delay()
    {
        yield return new WaitForSeconds(1);
        ShowMainBanner();
    }

    private void ShowMainBanner()
    {
        if (AdsManager.instance)
            AdsManager.instance.Show_AdMob_Banner();
    }

    public void CheckLevelsStatus()
    {
        if (Levels == null) return;

        for (int i = 0; i < Levels.Length; i++)
        {
            if (Levels[i] == null) continue;
            if (i <= PlayerPrefs.GetInt("TotalUnlocked"))
                Levels[i].GetComponent<Button>().interactable = true;
        }
    }

    #region Loading Overlay
    // Every screen switch in this menu runs through here: the LoadingPanel is shown on top, the
    // MRec is raised for the whole loading window, the bar fills over RCInt.LoadingTime, then the
    // MRec is taken down and the real transition runs. The splash Loading.cs is separate.
    private void ShowLoadingTransition(UnityAction onLoaded)
    {
        ShowLoadingTransition(null, onLoaded);
    }

    private void ShowLoadingTransition(string destination, UnityAction onLoaded)
    {
        if (loadingRoutine != null) return;

        SetLoadingDestination(destination);

        if (LoadingPanel == null)
        {
            onLoaded?.Invoke();
            return;
        }

        loadingRoutine = StartCoroutine(LoadingRoutine(onLoaded));
    }

    private IEnumerator LoadingRoutine(UnityAction onLoaded)
    {
        if (loadingCanvasGroup == null)
        {
            loadingCanvasGroup = LoadingPanel.GetComponent<CanvasGroup>();
            if (loadingCanvasGroup == null)
                loadingCanvasGroup = LoadingPanel.AddComponent<CanvasGroup>();
        }

        LoadingPanel.SetActive(true);
        LoadingPanel.transform.SetAsLastSibling();

        // A short fade avoids the hard cut between the menu and the loading screen.
        loadingCanvasGroup.alpha = 0f;
        loadingCanvasGroup.blocksRaycasts = true;
        yield return FadeCanvas(loadingCanvasGroup, 0f, 1f, 0.15f);

        if (loadingBarFiller == null)
            CacheLoadingBar();
        if (loadingBarFiller != null)
            loadingBarFiller.fillAmount = 0f;
        UpdateLoadingPercent(0f);

        if (ApplovinAdManager.Instance != null)
            ApplovinAdManager.Instance.ShowMRecBanner();

        float duration = GetLoadingSeconds();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            if (loadingBarFiller != null)
                loadingBarFiller.fillAmount = progress;
            UpdateLoadingPercent(progress);
            yield return null;
        }
        if (loadingBarFiller != null)
            loadingBarFiller.fillAmount = 1f;
        UpdateLoadingPercent(1f);

        // Switch screens while the overlay is fully opaque, then fade it out over the new screen.
        onLoaded?.Invoke();
        LoadingPanel.transform.SetAsLastSibling();
        yield return FadeCanvas(loadingCanvasGroup, 1f, 0f, 0.15f);

        loadingCanvasGroup.alpha = 1f;
        LoadingPanel.SetActive(false);

        if (ApplovinAdManager.Instance != null)
            ApplovinAdManager.Instance.HideMRecBanner();

        loadingRoutine = null;
    }

    private static IEnumerator FadeCanvas(CanvasGroup group, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = to;
    }

    private float GetLoadingSeconds()
    {
        if (remoteConfig == null) return 3f;

        // The cloud key is published as an int; a float value is also accepted.
        int intValue = remoteConfig.GetInt(RCInt.LoadingTime, -1);
        float seconds = intValue >= 0 ? intValue : remoteConfig.GetFloat(RCFloat.LoadingTime, 3f);
        return Mathf.Clamp(seconds, 0.25f, 30f);
    }

    private void SetLoadingDestination(string destination)
    {
        if (loadingNextLabel == null || string.IsNullOrEmpty(destination)) return;
        loadingNextLabel.text = "Next · " + destination;
    }

    private void UpdateLoadingPercent(float progress)
    {
        if (loadingPercentLabel == null) return;
        loadingPercentLabel.text = Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f) + "%";
    }

    private void CacheLoadingBar()
    {
        if (LoadingPanel == null) return;
        Transform bar = FindDeep(LoadingPanel.transform, "BarFiller");
        if (bar != null) loadingBarFiller = bar.GetComponent<Image>();
    }
    #endregion

    #region Pre-Game Flow
    // Menu -> loading -> Garage -> loading -> City -> loading -> Levels -> loading -> GamePlay.
    // Store is a leaf reachable from the menu pill only, so it opens without the overlay.
    public void PlayButton()
    {
        ShowLoadingTransition("Garage", () =>
        {
            ShowOnly(garageScreen);
            RefreshGarageUi();

            if (AdsManager.instance)
                AdsManager.instance.Show_AdMob_Interstitial();
        });
    }

    public void ContinueFromGarage()
    {
        ShowLoadingTransition("City selection", () => ShowOnly(cityScreen));
    }

    public void ContinueFromCity()
    {
        ShowLoadingTransition("Level selection", () =>
        {
            ShowOnly(levelsScreen);
            RefreshLevelsUi();
        });
    }

    public void BackToMenuFromGarage()
    {
        ShowLoadingTransition("Main menu", () => ShowOnly(menuScreen));
    }

    public void BackToGarage()
    {
        ShowLoadingTransition("Garage", () =>
        {
            ShowOnly(garageScreen);
            RefreshGarageUi();
        });
    }

    public void BackToCity()
    {
        ShowLoadingTransition("City selection", () => ShowOnly(cityScreen));
    }

    public void OpenStore()
    {
        if (loadingRoutine != null || storeScreen == null) return;
        ShowOnly(storeScreen);
        RefreshStoreBalance();
    }

    public void CloseStore()
    {
        ShowOnly(menuScreen);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    public void LevelSelect(int levelNo)
    {
        LevelNum = Mathf.Clamp(levelNo, 0, TotalJobs - 1);
        ShowLoadingTransition("Modern City · Job " + (LevelNum + 1).ToString("00"), NowLoadLevel);
    }

    public void NowLoadLevel()
    {
        PlayerPrefs.SetInt("CurrentLevel", LevelNum);
        SceneManager.LoadScene("GamePlay");
    }

    public void SettingButton()
    {
        ShowLoadingTransition("Settings", () => OpenPanel(SettingPanel));
    }

    private void OpenPanel(GameObject panel)
    {
        if (panel == null) return;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
    }

    private void ClosePanel(GameObject panel)
    {
        if (panel == null) return;
        ShowLoadingTransition(CurrentDestination(), () => panel.SetActive(false));
    }

    private string CurrentDestination()
    {
        if (storeScreen != null && storeScreen.activeSelf) return "Store";
        if (levelsScreen != null && levelsScreen.activeSelf) return "Level selection";
        if (cityScreen != null && cityScreen.activeSelf) return "City selection";
        if (garageScreen != null && garageScreen.activeSelf) return "Garage";
        return "Main menu";
    }

    private void RebindPanelBackButtons()
    {
        BindBackButton(SettingPanel, () => ClosePanel(SettingPanel));
    }

    private void BindBackButton(GameObject panel, UnityAction onBack)
    {
        if (panel == null) return;
        Transform back = FindDeep(panel.transform, "BackButton");
        if (back == null) return;

        Button button = back.GetComponent<Button>();
        if (button == null) return;

        ClearButtonActions(button);
        button.onClick.AddListener(onBack);
    }

    // RemoveAllListeners leaves the inspector (persistent) onClick wiring in place, so every
    // persistent call is switched off before the runtime action is added.
    private static void ClearButtonActions(Button button)
    {
        if (button == null) return;

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        button.onClick.RemoveAllListeners();
    }
    #endregion

    #region Screens
    public void BackButton()
    {
        if (storeScreen != null && storeScreen.activeSelf) { CloseStore(); return; }
        if (levelsScreen != null && levelsScreen.activeSelf) { BackToCity(); return; }
        if (cityScreen != null && cityScreen.activeSelf) { BackToGarage(); return; }
        if (garageScreen != null && garageScreen.activeSelf) { BackToMenuFromGarage(); return; }
        if (SettingPanel != null && SettingPanel.activeInHierarchy) { ClosePanel(SettingPanel); return; }

        Application.Quit();
    }
    #endregion

    #region Garage & Store
    public void SelectTruck(int index)
    {
        if (truckNames == null || index < 0 || index >= truckNames.Length) return;

        PlayerPrefs.SetInt("CurrentVehicle", index);
        PlayerPrefs.Save();
        RefreshGarageUi();
    }

    private void RefreshGarageUi()
    {
        if (truckNames == null || truckNames.Length == 0) return;

        int current = Mathf.Clamp(PlayerPrefs.GetInt("CurrentVehicle", 0), 0, truckNames.Length - 1);

        for (int i = 0; i < garageRows.Count && i < truckNames.Length; i++)
        {
            GarageRow row = garageRows[i];
            bool selected = i == current;

            if (row.border != null)
                row.border.color = selected ? UiKit.Orange : UiKit.Hex(0x343D45);
            if (row.fill != null)
                row.fill.color = selected ? UiKit.Hex(0x231A12) : UiKit.Hex(0x171C21);
            if (row.edge != null) row.edge.SetActive(selected);
            if (row.check != null) row.check.SetActive(selected);
            if (row.name != null)
            {
                row.name.text = truckNames[i];
                row.name.color = selected ? UiKit.Bone : UiKit.Hex(0xA6B0B7);
            }
        }

        if (garageNameLabel != null)
            garageNameLabel.text = truckNames[current];

        if (garageHero != null)
        {
            garageHero.texture = artBg;
            var cover = garageHero.GetComponent<CoverRawImage>();
            if (cover != null) cover.texture = artBg;
        }
    }

    private void RefreshLevelsUi()
    {
        int unlocked = Mathf.Clamp(PlayerPrefs.GetInt("TotalUnlocked", 0), 0, TotalJobs - 1);
        int next = unlocked;          // the job on deck
        int cleared = unlocked;       // every job before it is behind us

        if (levelProgressLabel != null)
            levelProgressLabel.text = cleared.ToString("00") + " / " + TotalJobs;

        if (levelProgressFill != null)
            levelProgressFill.sizeDelta = new Vector2(318f * (cleared / (float)TotalJobs),
                levelProgressFill.sizeDelta.y);

        for (int i = 0; i < levelTiles.Count && i < TotalJobs; i++)
        {
            LevelTile tile = levelTiles[i];
            bool isNext = i == next;
            bool isCleared = i < next;
            bool isLocked = i > next;

            if (tile.border != null)
                tile.border.color = isNext ? UiKit.Orange : UiKit.Hex(0x3A434B);

            if (tile.fill != null)
                tile.fill.color = isLocked ? UiKit.Hex(0x151A1E)
                    : (isNext ? UiKit.Hex(0x241B13) : UiKit.Hex(0x1D2429));

            if (tile.number != null)
                tile.number.color = isLocked ? UiKit.Hex(0x5C666D) : UiKit.Bone;

            if (tile.status != null)
            {
                tile.status.text = isLocked ? "Locked" : (isNext ? "Next job" : "Cleared");
                tile.status.color = isLocked ? UiKit.Hex(0x6F7A82) : UiKit.Orange2;
            }

            if (tile.checkIcon != null) tile.checkIcon.SetActive(isCleared);
            if (tile.statusIcon != null) tile.statusIcon.SetActive(isLocked);

            Button button = tile.border != null ? tile.border.GetComponent<Button>() : null;
            if (button != null) button.interactable = !isLocked;
        }
    }

    private void HandleCoinsChanged(int balance)
    {
        RefreshStoreBalance();
    }

    private void RefreshStoreBalance()
    {
        if (storeBalanceLabel == null) return;
        storeBalanceLabel.text = CoinManager.Balance.ToString("N0");
    }
    #endregion

    #region Rate Us
    private void RefreshRateUsVisibility()
    {
        if (designRateUs == null) return;

        bool show = true;
        if (remoteConfig != null)
            show = remoteConfig.GetBool(RCBool.EnableRateUs, true);

        designRateUs.SetActive(show);
    }

    public void RateUsButton()
    {
#if UNITY_IOS
        string appStoreId = iOSAppStoreId != null ? iOSAppStoreId.Trim() : "";
        if (string.IsNullOrEmpty(appStoreId))
        {
            Debug.LogWarning("[MainMenu] Rate Us on iOS needs the numeric App Store ID in the iOSAppStoreId field.");
            return;
        }
        Application.OpenURL("itms-apps://itunes.apple.com/app/id" + appStoreId + "?action=write-review");
#else
        Application.OpenURL("market://details?id=" + Application.identifier);
#endif
    }
    #endregion

    public void PolicyButton()
    {
        Application.OpenURL(PrivacyLink);
    }

    public void SettingsCheck()
    {
        if (PlayerPrefs.GetInt("SoundVol") == 1)
        {
            //sound on

        }
        else
        {
            //sound off

        }
        if (PlayerPrefs.GetInt("MusicVol") == 1)
        {
            //Music on

        }
        else
        {
            //Music off

        }
        if (PlayerPrefs.GetInt("VibrationVol") == 1)
        {
            //Vibration on

        }
        else
        {
            //Vibration off

        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
