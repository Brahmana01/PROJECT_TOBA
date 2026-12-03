using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Settings screen TOBA - Batak Adventure UI.
/// Seluruh visual dibangun dari komponen Unity UI dan warna procedural.
/// Tidak memuat Sprite, Texture, PNG, JPG, atau aset gambar eksternal.
/// </summary>
public class SettingScreen : BaseScreen
{
    // ============================================================
    // BATak ADVENTURE PALETTE
    // ============================================================

    private static readonly Color Forest = Hex("#142D1D");
    private static readonly Color ForestDeep = Hex("#0B1D13");
    private static readonly Color WoodDark = Hex("#38200F");
    private static readonly Color WoodMid = Hex("#70401F");
    private static readonly Color WoodLight = Hex("#98602F");
    private static readonly Color WoodHighlight = Hex("#B77A3D");
    private static readonly Color Parchment = Hex("#EAD9B2");
    private static readonly Color ParchmentLight = Hex("#F6E9C9");
    private static readonly Color ParchmentShade = Hex("#C9AD78");
    private static readonly Color Gold = Hex("#D6A642");
    private static readonly Color GoldLight = Hex("#F5D98B");
    private static readonly Color GoldDark = Hex("#80551E");
    private static readonly Color Ink = Hex("#392411");
    private static readonly Color ToggleOn = Hex("#34733A");
    private static readonly Color ToggleOff = Hex("#963F32");

    private const float ContentHeight = 1550f;

    public SettingScreen(Transform parent)
        : base(parent, "SettingScreen")
    {
    }

    // ============================================================
    // SHOW
    // ============================================================

    public override void Show()
    {
        if (screenObj == null)
            return;

        // Pastikan ukuran RectTransform Canvas sudah dihitung sebelum
        // menentukan skala responsif dan area scroll.
        Canvas.ForceUpdateCanvases();

        RectTransform screenRect = screenObj.GetComponent<RectTransform>();
        float screenWidth = screenRect != null && screenRect.rect.width > 0f
            ? screenRect.rect.width
            : 1080f;

        float screenHeight = screenRect != null && screenRect.rect.height > 0f
            ? screenRect.rect.height
            : 1920f;

        float layoutScale = CalculateResponsiveScale(screenWidth);
        float headerScale = Mathf.Clamp(
            Mathf.Min(layoutScale, (screenHeight * 0.20f) / 258f),
            0.40f,
            layoutScale
        );

        SetPureCodeBackground();
        CreateBackgroundOrnaments();
        CreateHeader(headerScale);

        // Header mengikuti lebar dan tinggi perangkat. Area konten dimulai
        // tepat di bawah tinggi header yang sudah diskalakan.
        float scrollTop = Mathf.Clamp01(
            1f - ((258f * headerScale) / screenHeight)
        );

        ScrollRect scroll = CreatePureCodeScrollView(
            screenObj.transform,
            new Vector2(0f, 0.035f),
            new Vector2(1f, scrollTop)
        );

        if (scroll == null || scroll.content == null)
        {
            Debug.LogError("[SettingScreen] Gagal membuat area scroll.");
            return;
        }

        scroll.content.sizeDelta = new Vector2(0f, ContentHeight);
        scroll.content.localScale = Vector3.one * layoutScale;

        // Pastikan lebar viewport/content tersedia sebelum menghitung lebar
        // panel dan teks yang menyesuaikan perangkat.
        Canvas.ForceUpdateCanvases();

        scroll.scrollSensitivity = 55f;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.horizontal = false;
        scroll.vertical = true;

        CreateAudioSection(scroll.content);
        CreatePreferenceSection(scroll.content);
        CreateInformationSection(scroll.content);
        CreateFooter(scroll.content);

        // Hitung ulang bounds setelah seluruh bagian dibuat. Posisi awal dipasang
        // paling akhir agar ScrollRect tidak menghitung bounds saat Content kosong.
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
        scroll.verticalNormalizedPosition = 1f;

        Debug.Log(
            "[SettingScreen] Pure-code UI dibuat. Content children: " +
            scroll.content.childCount +
            ", scale: " + layoutScale.ToString("F2")
        );
    }

    private float CalculateResponsiveScale(float availableWidth)
    {
        if (availableWidth <= 0f)
            return 1f;

        // Layout dirancang pada lebar referensi 1080 unit.
        // Perkecil secara proporsional pada viewport yang lebih sempit.
        float scale = (availableWidth - 40f) / 960f;
        return Mathf.Clamp(scale, 0.55f, 1f);
    }

    // ============================================================
    // BACKGROUND - SOLID COLOR + PROCEDURAL GEOMETRIC ORNAMENTS
    // ============================================================

    private void SetPureCodeBackground()
    {
        Image background = screenObj.GetComponent<Image>();

        if (background == null)
            background = screenObj.AddComponent<Image>();

        // Lepas sprite default dari BaseScreen. Latar hanya warna solid.
        background.sprite = null;
        background.type = Image.Type.Simple;
        background.color = Forest;
        background.raycastTarget = false;
    }

    private void CreateBackgroundOrnaments()
    {
        Color motif = new Color(Gold.r, Gold.g, Gold.b, 0.13f);

        // Rangkaian motif geometris di sisi kiri dan kanan layar.
        float[] yPositions = { -350f, -520f, -690f, -860f, -1030f };

        for (int i = 0; i < yPositions.Length; i++)
        {
            CreateAnchoredDiamond(
                screenObj.transform,
                "BackgroundGorgaLeft_" + i,
                new Vector2(0f, 1f),
                new Vector2(25f, yPositions[i]),
                22f,
                motif
            );

            CreateAnchoredDiamond(
                screenObj.transform,
                "BackgroundGorgaRight_" + i,
                new Vector2(1f, 1f),
                new Vector2(-25f, yPositions[i]),
                22f,
                motif
            );
        }
    }

    // ============================================================
    // CUSTOM HEADER - NO HEADERBAR / NO IMAGE SPRITE
    // ============================================================

    private void CreateHeader(float layoutScale)
    {
        GameObject header = CreateImageObject(
            screenObj.transform,
            "SettingsHeader",
            WoodDark
        );

        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.sizeDelta = new Vector2(0f, 258f);
        headerRect.anchoredPosition = Vector2.zero;
        // Header mengecil pada viewport sempit, tanpa mengubah ukuran desain
        // pada perangkat yang cukup lebar.
        header.transform.localScale = Vector3.one * layoutScale;

        AddOutline(header, Gold, new Vector2(2f, -2f));
        AddShadow(header, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -8f));

        CreateStretchPanel(
            header.transform,
            "HeaderWoodFace",
            Vector2.zero,
            Vector2.one,
            new Vector2(12f, 12f),
            new Vector2(-12f, -12f),
            WoodMid,
            false
        );

        // Highlight atas dan garis emas bawah memberi efek bevel.
        CreateStretchPanel(
            header.transform,
            "HeaderTopHighlight",
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(18f, -25f),
            new Vector2(-18f, -18f),
            new Color(1f, 0.82f, 0.48f, 0.16f),
            false
        );

        CreateStretchPanel(
            header.transform,
            "HeaderBottomGoldTrim",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(12f, 0f),
            new Vector2(-12f, 12f),
            Gold,
            false
        );

        // Tombol kembali menggunakan konstruksi tombol 3D yang sama
        // dengan tombol ON/OFF di dalam halaman.
        GameObject backButton = CreateCoCButton(
            header.transform,
            "BtnBackSettings",
            "‹ KEMBALI",
            new Vector2(205f, 68f),
            WoodLight,
            25,
            () =>
            {
                ScreenManager.Instance?.ChangeScreen(
                    new MainMenuScreen(container)
                );
            }
        );

        SetRect(
            backButton.GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(205f, 68f),
            new Vector2(30f, 72f)
        );

        // Lencana TOBA di kanan atas.
        GameObject brand = CreateCenteredPanel(
            header.transform,
            "TobaBrandPlaque",
            new Vector2(142f, 62f),
            Vector2.zero,
            WoodDark,
            Gold,
            true,
            true
        );

        SetRect(
            brand.GetComponent<RectTransform>(),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(142f, 62f),
            new Vector2(-30f, 72f)
        );

        CreateCenteredPanel(
            brand.transform,
            "TobaBrandFace",
            new Vector2(130f, 50f),
            Vector2.zero,
            WoodMid,
            WoodLight,
            false,
            false
        );

        CreateText(
            brand.transform,
            "TOBA",
            29,
            GoldLight,
            new Vector2(122f, 46f),
            Vector2.zero,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            true
        );

        // Judul dan subjudul.
        CreateText(
            header.transform,
            "PENGATURAN",
            58,
            GoldLight,
            new Vector2(570f, 76f),
            new Vector2(0f, 2f),
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            true
        );

        CreateText(
            header.transform,
            "ATUR PETUALANGANMU",
            24,
            ParchmentLight,
            new Vector2(650f, 38f),
            new Vector2(0f, -57f),
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            false
        );

        CreateGorgaDivider(
            header.transform,
            new Vector2(0f, -103f),
            500f,
            new Color(GoldLight.r, GoldLight.g, GoldLight.b, 0.85f)
        );
    }

    // ============================================================
    // AUDIO SECTION
    // ============================================================

    private void CreateAudioSection(Transform parent)
    {
        CreateSectionHeader(parent, "PENGATURAN SUARA", 22f);

        Transform card = CreateCard(
            parent,
            "AudioSettingsCard",
            new Vector2(960f, 320f),
            116f
        );

        float bgm = SoundManager.Instance != null
            ? SoundManager.Instance.GetBGMVolume()
            : PlayerPrefs.GetFloat("BGMVol", 0.55f);

        float sfx = SoundManager.Instance != null
            ? SoundManager.Instance.GetSFXVolume()
            : PlayerPrefs.GetFloat("SFXVol", 0.85f);

        CreateSliderRow(
            card,
            "MUSIK LATAR",
            bgm,
            76f,
            value => SoundManager.Instance?.SetBGMVolume(value)
        );

        CreateSliderRow(
            card,
            "EFEK SUARA",
            sfx,
            -76f,
            value => SoundManager.Instance?.SetSFXVolume(value)
        );
    }

    // ============================================================
    // PREFERENCE SECTION
    // ============================================================

    private void CreatePreferenceSection(Transform parent)
    {
        CreateSectionHeader(parent, "PREFERENSI", 470f);

        Transform card = CreateCard(
            parent,
            "PreferenceSettingsCard",
            new Vector2(960f, 300f),
            564f
        );

        bool soundEnabled = SoundManager.Instance == null ||
                            !SoundManager.Instance.IsMuted();

        bool hapticEnabled = HapticManager.Instance == null ||
                             HapticManager.Instance.IsEnabled();

        CreateToggleRow(
            card,
            "SUARA UTAMA",
            "Audio permainan",
            soundEnabled,
            72f,
            enabled => SoundManager.Instance?.SetMuted(!enabled)
        );

        CreateToggleRow(
            card,
            "GETARAN",
            "Umpan balik saat bermain",
            hapticEnabled,
            -72f,
            enabled => HapticManager.Instance?.SetEnabled(enabled)
        );
    }

    // ============================================================
    // APPLICATION INFORMATION
    // ============================================================

    private void CreateInformationSection(Transform parent)
    {
        CreateSectionHeader(parent, "INFORMASI APLIKASI", 884f);

        Transform card = CreateCard(
            parent,
            "ApplicationInformationCard",
            new Vector2(960f, 220f),
            978f
        );

        CreateInfoRow(
            card,
            "Versi aplikasi",
            "v" + Application.version,
            49f
        );

        CreateInfoRow(
            card,
            "Platform",
            Application.platform.ToString(),
            -49f
        );
    }

    // ============================================================
    // FOOTER
    // ============================================================

    private void CreateFooter(Transform parent)
    {
        GameObject footer = CreateTopPanel(
            parent,
            "SettingsFooter",
            new Vector2(960f, 112f),
            1225f,
            WoodDark,
            Gold,
            true
        );

        CreateCenteredPanel(
            footer.transform,
            "FooterWoodFace",
            new Vector2(944f, 96f),
            Vector2.zero,
            WoodMid,
            WoodLight,
            false,
            false
        );

        CreateGorgaDivider(
            footer.transform,
            new Vector2(0f, 29f),
            510f,
            Gold
        );

        CreateText(
            footer.transform,
            "TOBA ADVENTURE",
            30,
            GoldLight,
            new Vector2(700f, 42f),
            new Vector2(0f, -5f),
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            true
        );

        CreateText(
            footer.transform,
            "JELAJAHI  •  PELAJARI  •  LESTARIKAN",
            19,
            ParchmentLight,
            new Vector2(780f, 30f),
            new Vector2(0f, -34f),
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            false
        );
    }

    // ============================================================
    // SECTION HEADER
    // ============================================================

    private void CreateSectionHeader(
        Transform parent,
        string title,
        float topY
    )
    {
        GameObject header = CreateTopPanel(
            parent,
            "SectionHeader_" + title.Replace(" ", ""),
            new Vector2(960f, 76f),
            topY,
            WoodDark,
            Gold,
            true
        );

        CreateCenteredPanel(
            header.transform,
            "SectionHeaderFace",
            new Vector2(944f, 60f),
            Vector2.zero,
            WoodMid,
            WoodLight,
            false,
            false
        );

        CreateText(
            header.transform,
            title,
            34,
            GoldLight,
            new Vector2(790f, 58f),
            Vector2.zero,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            true
        );

        CreateDiamond(
            header.transform,
            "SectionGorgaLeft",
            new Vector2(-425f, 0f),
            18f,
            GoldLight,
            WoodDark
        );

        CreateDiamond(
            header.transform,
            "SectionGorgaRight",
            new Vector2(425f, 0f),
            18f,
            GoldLight,
            WoodDark
        );
    }

    // ============================================================
    // CARD BUILDER
    // ============================================================

    private Transform CreateCard(
        Transform parent,
        string name,
        Vector2 size,
        float topY
    )
    {
        GameObject outer = CreateTopPanel(
            parent,
            name,
            size,
            topY,
            WoodDark,
            Gold,
            true
        );

        CreateCenteredPanel(
            outer.transform,
            name + "_WoodInset",
            size - new Vector2(14f, 14f),
            Vector2.zero,
            WoodMid,
            WoodLight,
            false,
            false
        );

        GameObject parchment = CreateCenteredPanel(
            outer.transform,
            name + "_Parchment",
            size - new Vector2(30f, 30f),
            Vector2.zero,
            Parchment,
            ParchmentShade,
            false,
            false
        );

        // Trim atas dan bawah dibuat dari bidang warna, bukan gambar.
        CreateCenteredPanel(
            parchment.transform,
            name + "_TopGoldTrim",
            new Vector2(size.x - 90f, 3f),
            new Vector2(0f, size.y * 0.5f - 28f),
            new Color(Gold.r, Gold.g, Gold.b, 0.8f),
            Color.clear,
            false,
            false
        );

        CreateCenteredPanel(
            parchment.transform,
            name + "_BottomGoldTrim",
            new Vector2(size.x - 90f, 3f),
            new Vector2(0f, -size.y * 0.5f + 28f),
            new Color(Gold.r, Gold.g, Gold.b, 0.8f),
            Color.clear,
            false,
            false
        );

        return parchment.transform;
    }

    // ============================================================
    // SLIDER ROW
    // ============================================================

    private void CreateSliderRow(
        Transform parent,
        string label,
        float currentValue,
        float y,
        Action<float> onChange
    )
    {
        currentValue = Mathf.Clamp01(currentValue);

        GameObject row = CreateCenteredPanel(
            parent,
            "SliderRow_" + label.Replace(" ", ""),
            new Vector2(900f, 96f),
            new Vector2(0f, y),
            ParchmentLight,
            ParchmentShade,
            true,
            true
        );

        CreateText(
            row.transform,
            label,
            29,
            Ink,
            new Vector2(270f, 58f),
            new Vector2(-310f, 0f),
            TextAlignmentOptions.Left,
            FontStyles.Bold,
            true,
            true
        );

        TextMeshProUGUI valueText = CreateText(
            row.transform,
            Mathf.RoundToInt(currentValue * 100f) + "%",
            28,
            WoodDark,
            new Vector2(90f, 56f),
            new Vector2(390f, 0f),
            TextAlignmentOptions.Right,
            FontStyles.Bold,
            true,
            false
        );

        CreateSliderControl(
            row.transform,
            "Slider_" + label.Replace(" ", ""),
            currentValue,
            new Vector2(65f, 0f),
            new Vector2(370f, 48f),
            value =>
            {
                onChange?.Invoke(value);

                if (valueText != null)
                    valueText.text = Mathf.RoundToInt(value * 100f) + "%";
            }
        );
    }

    private void CreateSliderControl(
        Transform parent,
        string objectName,
        float value,
        Vector2 position,
        Vector2 size,
        Action<float> onChanged
    )
    {
        GameObject sliderObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        sliderObject.transform.SetParent(parent, false);

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = size;
        sliderRect.anchoredPosition = position;

        Image hitArea = sliderObject.GetComponent<Image>();
        hitArea.sprite = null;
        hitArea.color = new Color(1f, 1f, 1f, 0.001f);
        hitArea.raycastTarget = true;

        // Track gelap dengan bibir emas dan highlight.
        GameObject track = CreateCenteredPanel(
            sliderObject.transform,
            "Track",
            new Vector2(size.x - 24f, 20f),
            Vector2.zero,
            WoodDark,
            GoldDark,
            false,
            false
        );

        CreateCenteredPanel(
            track.transform,
            "TrackTopHighlight",
            new Vector2(size.x - 36f, 3f),
            new Vector2(0f, 5f),
            new Color(GoldLight.r, GoldLight.g, GoldLight.b, 0.32f),
            Color.clear,
            false,
            false
        );

        // Fill area harus menjadi anak langsung root Slider.
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform, false);

        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRect.offsetMin = new Vector2(12f, 0f);
        fillAreaRect.offsetMax = new Vector2(-12f, 0f);

        GameObject fill = new GameObject(
            "Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        fill.transform.SetParent(fillArea.transform, false);

        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(value, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fillImage = fill.GetComponent<Image>();
        fillImage.sprite = null;
        fillImage.color = Gold;
        fillImage.raycastTarget = false;

        // Handle area.
        GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObject.transform, false);

        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(12f, 0f);
        handleAreaRect.offsetMax = new Vector2(-12f, 0f);

        GameObject handle = new GameObject(
            "Handle",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        handle.transform.SetParent(handleArea.transform, false);

        RectTransform handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = handleRect.anchorMax = new Vector2(value, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(42f, 42f);
        handleRect.anchoredPosition = Vector2.zero;

        Image handleImage = handle.GetComponent<Image>();
        handleImage.sprite = null;
        handleImage.color = GoldLight;
        handleImage.raycastTarget = false;

        AddOutline(handle, WoodDark, new Vector2(2.5f, -2.5f));
        AddShadow(handle, new Color(0f, 0f, 0f, 0.38f), new Vector2(1f, -3f));

        GameObject handleGem = CreateCenteredPanel(
            handle.transform,
            "HandleGem",
            new Vector2(15f, 15f),
            Vector2.zero,
            GoldDark,
            GoldLight,
            false,
            false
        );
        handleGem.GetComponent<RectTransform>().localRotation =
            Quaternion.Euler(0f, 0f, 45f);

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.targetGraphic = handleImage;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.interactable = true;
        slider.SetValueWithoutNotify(value);

        slider.onValueChanged.AddListener(newValue =>
        {
            onChanged?.Invoke(newValue);
        });
    }

    // ============================================================
    // TOGGLE ROW
    // ============================================================

    private void CreateToggleRow(
        Transform parent,
        string label,
        string description,
        bool initialState,
        float y,
        Action<bool> onChanged
    )
    {
        GameObject row = CreateCenteredPanel(
            parent,
            "ToggleRow_" + label.Replace(" ", ""),
            new Vector2(900f, 96f),
            new Vector2(0f, y),
            ParchmentLight,
            ParchmentShade,
            true,
            true
        );

        CreateText(
            row.transform,
            label,
            29,
            Ink,
            new Vector2(570f, 42f),
            new Vector2(-125f, 15f),
            TextAlignmentOptions.Left,
            FontStyles.Bold,
            true,
            true
        );

        CreateText(
            row.transform,
            description,
            20,
            new Color(0.43f, 0.31f, 0.17f, 1f),
            new Vector2(570f, 32f),
            new Vector2(-125f, -20f),
            TextAlignmentOptions.Left,
            FontStyles.Normal,
            false,
            false
        );

        CreateToggleButton(
            row.transform,
            "Toggle_" + label.Replace(" ", ""),
            initialState,
            new Vector2(345f, 0f),
            onChanged
        );
    }

    private void CreateToggleButton(
        Transform parent,
        string objectName,
        bool initialState,
        Vector2 position,
        Action<bool> onChanged
    )
    {
        GameObject root = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        root.transform.SetParent(parent, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(164f, 72f);
        rootRect.anchoredPosition = position;

        Image hitArea = root.GetComponent<Image>();
        hitArea.sprite = null;
        hitArea.color = new Color(1f, 1f, 1f, 0.001f);
        hitArea.raycastTarget = true;

        Image faceImage;
        TextMeshProUGUI stateText;
        CreateButtonLayers(
            root.transform,
            "ToggleVisual",
            new Vector2(164f, 72f),
            initialState ? ToggleOn : ToggleOff,
            initialState ? "ON" : "OFF",
            27,
            out faceImage,
            out stateText
        );

        Button button = root.AddComponent<Button>();
        ConfigureButton(button, faceImage);

        bool state = initialState;
        button.onClick.AddListener(() =>
        {
            state = !state;
            faceImage.color = state ? ToggleOn : ToggleOff;
            stateText.text = state ? "ON" : "OFF";

            PlayButtonFeedback();
            onChanged?.Invoke(state);
        });
    }

    // ============================================================
    // COMMON CLASH-STYLE BUTTON BUILDER
    // ============================================================

    private GameObject CreateCoCButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 size,
        Color faceColor,
        int fontSize,
        Action onClick
    )
    {
        GameObject root = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        root.transform.SetParent(parent, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = size;

        Image hitArea = root.GetComponent<Image>();
        hitArea.sprite = null;
        hitArea.color = new Color(1f, 1f, 1f, 0.001f);
        hitArea.raycastTarget = true;

        Image faceImage;
        TextMeshProUGUI buttonText;
        CreateButtonLayers(
            root.transform,
            objectName + "Visual",
            size,
            faceColor,
            label,
            fontSize,
            out faceImage,
            out buttonText
        );

        Button button = root.AddComponent<Button>();
        ConfigureButton(button, faceImage);
        button.onClick.AddListener(() =>
        {
            PlayButtonFeedback();
            onClick?.Invoke();
        });

        return root;
    }

    private void CreateButtonLayers(
        Transform parent,
        string prefix,
        Vector2 size,
        Color faceColor,
        string label,
        int fontSize,
        out Image faceImage,
        out TextMeshProUGUI buttonText
    )
    {
        // Lapisan bawah gelap: membuat tombol tampak terangkat.
        CreateCenteredPanel(
            parent,
            prefix + "_Depth",
            size,
            new Vector2(0f, -7f),
            WoodDark,
            WoodDark,
            false,
            false
        );

        // Bingkai emas.
        CreateCenteredPanel(
            parent,
            prefix + "_GoldRim",
            size,
            Vector2.zero,
            Gold,
            GoldLight,
            false,
            false
        );

        // Permukaan tombol.
        GameObject face = CreateCenteredPanel(
            parent,
            prefix + "_Face",
            size - new Vector2(10f, 10f),
            new Vector2(0f, 3f),
            faceColor,
            WoodDark,
            false,
            false
        );

        faceImage = face.GetComponent<Image>();
        faceImage.raycastTarget = false;

        // Highlight dan shade memberi ilusi bevel tanpa tekstur gambar.
        CreateCenteredPanel(
            face.transform,
            prefix + "_TopHighlight",
            new Vector2(size.x - 28f, 5f),
            new Vector2(0f, (size.y * 0.5f) - 11f),
            new Color(1f, 1f, 1f, 0.22f),
            Color.clear,
            false,
            false
        );

        CreateCenteredPanel(
            face.transform,
            prefix + "_BottomShade",
            new Vector2(size.x - 28f, 5f),
            new Vector2(0f, -(size.y * 0.5f) + 11f),
            new Color(0f, 0f, 0f, 0.18f),
            Color.clear,
            false,
            false
        );

        // Studs berbentuk wajik pada kedua ujung tombol.
        CreateDiamond(
            face.transform,
            prefix + "_LeftStud",
            new Vector2(-(size.x * 0.5f) + 17f, 0f),
            10f,
            GoldLight,
            WoodDark
        );

        CreateDiamond(
            face.transform,
            prefix + "_RightStud",
            new Vector2((size.x * 0.5f) - 17f, 0f),
            10f,
            GoldLight,
            WoodDark
        );

        buttonText = CreateText(
            face.transform,
            label,
            fontSize,
            ParchmentLight,
            size - new Vector2(30f, 16f),
            Vector2.zero,
            TextAlignmentOptions.Center,
            FontStyles.Bold,
            true,
            true
        );
    }

    private void ConfigureButton(Button button, Graphic target)
    {
        button.targetGraphic = target;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.96f, 0.82f, 1f);
        colors.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    private void PlayButtonFeedback()
    {
        SoundManager.Instance?.PlaySFX("sfx_click");
        HapticManager.Instance?.Vibrate(HapticType.Light);
    }

    // ============================================================
    // INFORMATION ROW
    // ============================================================

    private void CreateInfoRow(
        Transform parent,
        string label,
        string value,
        float y
    )
    {
        GameObject row = CreateCenteredPanel(
            parent,
            "InfoRow_" + label.Replace(" ", ""),
            new Vector2(900f, 68f),
            new Vector2(0f, y),
            ParchmentLight,
            ParchmentShade,
            false,
            false
        );

        CreateText(
            row.transform,
            label,
            25,
            new Color(0.43f, 0.31f, 0.17f, 1f),
            new Vector2(390f, 54f),
            new Vector2(-225f, 0f),
            TextAlignmentOptions.Left,
            FontStyles.Bold,
            false,
            false
        );

        CreateText(
            row.transform,
            value,
            27,
            Ink,
            new Vector2(390f, 54f),
            new Vector2(225f, 0f),
            TextAlignmentOptions.Right,
            FontStyles.Bold,
            true,
            true
        );
    }

    // ============================================================
    // PURE CODE SCROLL VIEW
    // ============================================================

    private ScrollRect CreatePureCodeScrollView(
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax
    )
    {
        GameObject scrollObject = new GameObject(
            "SettingScroll",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        scrollObject.transform.SetParent(parent, false);

        RectTransform scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.anchorMin = anchorMin;
        scrollRect.anchorMax = anchorMax;
        scrollRect.offsetMin = Vector2.zero;
        scrollRect.offsetMax = Vector2.zero;

        Image scrollImage = scrollObject.GetComponent<Image>();
        scrollImage.sprite = null;
        scrollImage.color = new Color(1f, 1f, 1f, 0.001f);
        scrollImage.raycastTarget = true;

        GameObject viewport = new GameObject(
            "Viewport",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(RectMask2D)
        );
        viewport.transform.SetParent(scrollObject.transform, false);

        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImage = viewport.GetComponent<Image>();
        viewportImage.sprite = null;
        viewportImage.color = new Color(1f, 1f, 1f, 0.001f);
        viewportImage.raycastTarget = true;

        // RectMask2D mengklip UI berdasarkan batas RectTransform.
        // Tidak membutuhkan sprite, texture, atau material Mask.
        RectMask2D rectMask = viewport.GetComponent<RectMask2D>();
        rectMask.padding = Vector4.zero;
        rectMask.softness = Vector2Int.zero;

        GameObject content = new GameObject(
            "Content",
            typeof(RectTransform)
        );
        content.transform.SetParent(viewport.transform, false);

        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, ContentHeight);
        contentRect.localScale = Vector3.one;

        // Pasang ScrollRect setelah viewport dan content siap.
        ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 55f;

        return scroll;
    }

    // PROCEDURAL UI PRIMITIVES - NO SPRITE / NO TEXTURE / NO FILE
    // ============================================================

    private GameObject CreateTopPanel(
        Transform parent,
        string objectName,
        Vector2 size,
        float topY,
        Color fill,
        Color border,
        bool withShadow
    )
    {
        GameObject go = CreateImageObject(parent, objectName, fill);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, -topY);

        if (border.a > 0f)
            AddOutline(go, border, new Vector2(3f, -3f));

        if (withShadow)
            AddShadow(go, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -7f));

        return go;
    }

    private GameObject CreateCenteredPanel(
        Transform parent,
        string objectName,
        Vector2 size,
        Vector2 position,
        Color fill,
        Color border,
        bool withShadow,
        bool withOutline
    )
    {
        GameObject go = CreateImageObject(parent, objectName, fill);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        if (withOutline && border.a > 0f)
            AddOutline(go, border, new Vector2(2f, -2f));

        if (withShadow)
            AddShadow(go, new Color(0f, 0f, 0f, 0.22f), new Vector2(0f, -4f));

        return go;
    }

    private GameObject CreateStretchPanel(
        Transform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        Color fill,
        bool raycastTarget
    )
    {
        GameObject go = CreateImageObject(parent, objectName, fill);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        Image image = go.GetComponent<Image>();
        image.raycastTarget = raycastTarget;

        return go;
    }

    private GameObject CreateImageObject(
        Transform parent,
        string objectName,
        Color color
    )
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;

        return go;
    }

    private TextMeshProUGUI CreateText(
        Transform parent,
        string value,
        int fontSize,
        Color color,
        Vector2 size,
        Vector2 position,
        TextAlignmentOptions alignment,
        FontStyles style,
        bool addOutline,
        bool addShadow
    )
    {
        GameObject go = new GameObject(
            "Text_" + value.Replace(" ", "_").Replace("\n", "_"),
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.enableAutoSizing = true;
        text.fontSizeMin = Mathf.Max(14f, fontSize * 0.72f);
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.richText = true;

        if (addOutline)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(
                WoodDark.r,
                WoodDark.g,
                WoodDark.b,
                0.92f
            );
            outline.effectDistance = new Vector2(2.2f, -2.2f);
            outline.useGraphicAlpha = true;
        }

        if (addShadow)
        {
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.36f);
            shadow.effectDistance = new Vector2(1.5f, -3.5f);
            shadow.useGraphicAlpha = true;
        }

        return text;
    }

    private void CreateDiamond(
        Transform parent,
        string objectName,
        Vector2 position,
        float size,
        Color fill,
        Color outlineColor
    )
    {
        GameObject diamond = CreateCenteredPanel(
            parent,
            objectName,
            new Vector2(size, size),
            position,
            fill,
            outlineColor,
            false,
            outlineColor.a > 0f
        );

        diamond.GetComponent<RectTransform>().localRotation =
            Quaternion.Euler(0f, 0f, 45f);
    }

    private void CreateAnchoredDiamond(
        Transform parent,
        string objectName,
        Vector2 anchor,
        Vector2 position,
        float size,
        Color fill
    )
    {
        GameObject diamond = CreateImageObject(parent, objectName, fill);

        RectTransform rect = diamond.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = position;
        rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
    }

    private void CreateGorgaDivider(
        Transform parent,
        Vector2 position,
        float width,
        Color color
    )
    {
        CreateCenteredPanel(
            parent,
            "GorgaDividerLine",
            new Vector2(width, 2f),
            position,
            color,
            Color.clear,
            false,
            false
        );

        const int count = 7;
        const float spacing = 28f;
        float start = -((count - 1) * spacing) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            CreateDiamond(
                parent,
                "GorgaDividerDiamond_" + i,
                new Vector2(start + i * spacing, position.y),
                10f,
                color,
                WoodDark
            );
        }
    }

    private void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 size,
        Vector2 position
    )
    {
        if (rect == null)
            return;

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private void AddOutline(
        GameObject target,
        Color color,
        Vector2 distance
    )
    {
        if (target == null)
            return;

        Outline outline = target.GetComponent<Outline>();
        if (outline == null)
            outline = target.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private void AddShadow(
        GameObject target,
        Color color,
        Vector2 distance
    )
    {
        if (target == null)
            return;

        Shadow shadow = target.GetComponent<Shadow>();
        if (shadow == null)
            shadow = target.AddComponent<Shadow>();

        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    private static Color Hex(string value)
    {
        Color color = Color.white;
        ColorUtility.TryParseHtmlString(value, out color);
        return color;
    }
}
