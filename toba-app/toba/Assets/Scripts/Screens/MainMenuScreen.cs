using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MainMenuScreen : BaseScreen
{
    private TextMeshProUGUI nameTxt;
    private TextMeshProUGUI titleTxt;
    private TextMeshProUGUI starTxt;
    private TextMeshProUGUI levelTxt;
    private GameObject xpBarFill;

    private static Sprite _circleSprite;

    // Karakter player dari backend
    private int selectedCharacterID = 1;
    private Character3DView homeCharacter3DView;
    private Butet3DView homeButet3DView;
    private Transform homeCharacterVisual;

    // Referensi footer
    private GameObject footerGO;

    private bool premiumStatus;
    private bool premiumStatusLoaded;
    private GameObject premiumPopup;

    public MainMenuScreen(Transform parent)
        : base(parent, "MainMenu")
    {
    }

    public override void Show()
    {
        selectedCharacterID = PlayerPrefs.GetInt(
            "SelectedCharacterID",
            1
        );
        SetBackground(TOBATheme.BGDark);

        // ============================================================
        // BACKGROUND
        // ============================================================

        Sprite bgSprite =
            LoadSpriteFlexible("gambar/bg_mainmenu")
            ?? LoadSpriteFlexible("bg_toba");

        UIBuilder.CreateBackground(
            screenObj.transform,
            bgSprite
        );

        UIBuilder.CreatePanel(
            screenObj.transform,
            "Overlay",
            new Color(0f, 0f, 0f, 0.08f),
            Vector2.zero,
            Vector2.one
        );

        // ============================================================
        // HEADER
        // ============================================================

        BuildHeader();

        // ============================================================
        // FOOTER
        // ============================================================

        footerGO =
            FooterNavbar.Create(
                screenObj.transform,
                "Beranda",

                // Home
                () =>
                {
                    // Tetap kosong
                },

                // Gallery
                () =>
                {
                    ScreenManager.Instance.ChangeScreen(
                        new GalleryScreen(container)
                    );
                },

                // Battle
                () =>
                {
                    ScreenManager.Instance.ChangeScreen(
                        new BattleMenuScreen(container)
                    );
                },

                // Leaderboard
                () =>
                {
                    ScreenManager.Instance.ChangeScreen(
                        new LeaderboardScreen(container)
                    );
                },

                // Profile
                () =>
                {
                    ScreenManager.Instance.ChangeScreen(
                        new ProfileScreen(container)
                    );
                }
            );

        // ============================================================
        // MAIN MENU
        // ============================================================

        BuildMenuGrid();

        // ============================================================
        // CHARACTER DECORATION
        // ============================================================

        CreateCharacterDecoration();

        // ============================================================
        // PROFILE
        // ============================================================

        if (AdManager.Instance != null)
        {
            AdManager.Instance.ResumeRequested -=
                RefreshPremiumOnResume;

            AdManager.Instance.ResumeRequested +=
                RefreshPremiumOnResume;
        }

        FetchProfile();

        FloatingChallengeButton.CheckAndShow(
            screenObj.transform
        );
    }


    // ============================================================
    // SPRITE LOADER
    // ============================================================

    Sprite LoadSpriteFlexible(string path)
    {
        Sprite sprite =
            Resources.Load<Sprite>(path);

        if (sprite != null)
            return sprite;

        Texture2D tex =
            Resources.Load<Texture2D>(path);

        if (tex != null)
        {
            return Sprite.Create(
                tex,
                new Rect(
                    0,
                    0,
                    tex.width,
                    tex.height
                ),
                new Vector2(
                    0.5f,
                    0.5f
                ),
                100f
            );
        }

        Debug.LogWarning(
            "[MainMenu] Sprite tidak ditemukan: " + path
        );

        return null;
    }


    // ============================================================
    // HEADER
    // ============================================================

    void BuildHeader()
    {
        Sprite headerSprite =
            LoadSpriteFlexible(
                "gambar/toba_header_panel"
            );

        GameObject header =
            new GameObject("Header");

        header.transform.SetParent(
            screenObj.transform,
            false
        );

        RectTransform rtHeader =
            header.AddComponent<RectTransform>();

        rtHeader.anchorMin =
            new Vector2(
                0f,
                0.84f
            );

        rtHeader.anchorMax =
            Vector2.one;

        rtHeader.offsetMin =
            rtHeader.offsetMax =
            Vector2.zero;

        Image headerImg =
            header.AddComponent<Image>();

        headerImg.sprite =
            headerSprite
            ?? LoadSpriteFlexible("panel_wood")
            ?? UIBuilder.GetDefaultSprite();

        headerImg.type =
            Image.Type.Sliced;

        headerImg.color =
            Color.white;

        headerImg.raycastTarget =
            false;

        Shadow headerShadow =
            header.AddComponent<Shadow>();

        headerShadow.effectColor =
            new Color(
                0f,
                0f,
                0f,
                0.65f
            );

        headerShadow.effectDistance =
            new Vector2(
                0f,
                -5f
            );


        // ============================================================
        // GOLD LINE
        // ============================================================

        GameObject goldLine =
            new GameObject("HeaderGoldLine");

        goldLine.transform.SetParent(
            screenObj.transform,
            false
        );

        RectTransform rtLine =
            goldLine.AddComponent<RectTransform>();

        rtLine.anchorMin =
            new Vector2(
                0f,
                0.837f
            );

        rtLine.anchorMax =
            new Vector2(
                1f,
                0.842f
            );

        rtLine.offsetMin =
            rtLine.offsetMax =
            Vector2.zero;

        Image goldImg =
            goldLine.AddComponent<Image>();

        goldImg.sprite =
            UIBuilder.GetDefaultSprite();

        goldImg.color =
            TOBATheme.BatakGold;

        goldImg.raycastTarget =
            false;


        // ============================================================
        // HEADER AVATAR
        // ============================================================

        selectedCharacterID =
            PlayerPrefs.GetInt(
                "SelectedCharacterID",
                1
            );

        string characterPath =
            selectedCharacterID == 2
                ? "char_butet"
                : "char_ucok";

        Sprite characterSprite =
            LoadSpriteFlexible(
                characterPath
            );

        Sprite borderSprite =
            LoadSpriteFlexible(
                "gambar/border"
            );

        CreateProfileAvatar(
            header.transform,
            characterSprite,
            borderSprite
        );


        // ============================================================
        // PLAYER INFO
        // ============================================================

        GameObject info =
            new GameObject("PlayerInfo");

        info.transform.SetParent(
            header.transform,
            false
        );

        RectTransform rtInfo =
            info.AddComponent<RectTransform>();

        rtInfo.anchorMin =
            rtInfo.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rtInfo.sizeDelta =
            new Vector2(
                500f,
                170f
            );

        rtInfo.anchoredPosition =
            new Vector2(
                -50f,
                0f
            );


        // ============================================================
        // NAME
        // ============================================================

        nameTxt =
            UIBuilder.CreateTextSized(
                info.transform,
                "MEMUAT...",
                52,
                Color.white,
                TextAlignmentOptions.Left,
                new Vector2(
                    480f,
                    64f
                ),
                new Vector2(
                    0f,
                    42f
                )
            ).GetComponent<TextMeshProUGUI>();

        nameTxt.fontStyle =
            FontStyles.Bold;

        nameTxt.characterSpacing =
            1.2f;

        nameTxt.raycastTarget =
            false;


        // ============================================================
        // TITLE
        // ============================================================

        titleTxt =
            UIBuilder.CreateTextSized(
                info.transform,
                "Wisatawan",
                29,
                TOBATheme.BatakGold,
                TextAlignmentOptions.Left,
                new Vector2(
                    480f,
                    40f
                ),
                new Vector2(
                    0f,
                    3f
                )
            ).GetComponent<TextMeshProUGUI>();

        titleTxt.fontStyle =
            FontStyles.Bold;

        titleTxt.characterSpacing =
            0.8f;

        titleTxt.raycastTarget =
            false;


        // ============================================================
        // LEVEL
        // ============================================================

        levelTxt =
            UIBuilder.CreateTextSized(
                info.transform,
                "Level 1",
                22,
                TOBATheme.TextLight,
                TextAlignmentOptions.Left,
                new Vector2(
                    100f,
                    30f
                ),
                new Vector2(
                    0f,
                    -50f
                )
            ).GetComponent<TextMeshProUGUI>();

        levelTxt.fontStyle =
            FontStyles.Bold;

        levelTxt.characterSpacing =
            0.6f;

        levelTxt.raycastTarget =
            false;


        // ============================================================
        // XP BAR
        // ============================================================

        GameObject xpBackground =
            UIBuilder.CreatePanelSized(
                info.transform,
                "XPBackground",
                new Color(
                    0f,
                    0f,
                    0f,
                    0.55f
                ),
                new Vector2(
                    310f,
                    18f
                ),
                new Vector2(
                    85f,
                    -50f
                )
            );

        xpBackground
            .GetComponent<Image>()
            .raycastTarget = false;

        Outline xpOutline =
            xpBackground.AddComponent<Outline>();

        xpOutline.effectColor =
            new Color(
                TOBATheme.BatakGold.r,
                TOBATheme.BatakGold.g,
                TOBATheme.BatakGold.b,
                0.5f
            );

        xpOutline.effectDistance =
            new Vector2(
                1f,
                1f
            );

        xpBarFill =
            UIBuilder.CreatePanel(
                xpBackground.transform,
                "Fill",
                TOBATheme.BatakGold,
                Vector2.zero,
                new Vector2(
                    0.05f,
                    1f
                )
            );

        xpBarFill
            .GetComponent<Image>()
            .raycastTarget = false;


        // ============================================================
        // STAR BOX
        // ============================================================

        GameObject starBox =
            UIBuilder.CreateSpritePanel(
                header.transform,
                "StarBox",
                headerSprite
                ?? LoadSpriteFlexible("panel_wood"),
                new Vector2(
                    170f,
                    92f
                ),
                new Vector2(
                    330f,
                    0f
                )
            );

        Image starBoxImg =
            starBox.GetComponent<Image>();

        starBoxImg.color =
            Color.white;

        starBoxImg.raycastTarget =
            false;

        Outline starOutline =
            starBox.AddComponent<Outline>();

        starOutline.effectColor =
            TOBATheme.BatakGold;

        starOutline.effectDistance =
            new Vector2(
                2f,
                2f
            );


        UIBuilder.CreateTextSized(
            starBox.transform,
            "★",
            42,
            TOBATheme.StarActive,
            TextAlignmentOptions.Center,
            new Vector2(
                55f,
                55f
            ),
            new Vector2(
                -45f,
                0f
            )
        );


        starTxt =
            UIBuilder.CreateTextSized(
                starBox.transform,
                "0",
                38,
                Color.white,
                TextAlignmentOptions.Center,
                new Vector2(
                    65f,
                    55f
                ),
                new Vector2(
                    32f,
                    0f
                )
            ).GetComponent<TextMeshProUGUI>();

        starTxt.fontStyle =
            FontStyles.Bold;

        starTxt.characterSpacing =
            0.5f;

        starTxt.raycastTarget =
            false;


        // ============================================================
        // SETTINGS
        // ============================================================

        CreateSettingsButton(
            header.transform
        );
    }


    // ============================================================
    // PROFILE AVATAR + BORDER
    // ============================================================

    void CreateProfileAvatar(
        Transform parent,
        Sprite characterSprite,
        Sprite borderSprite)
    {
        GameObject root =
            new GameObject(
                "ProfileAvatar"
            );

        root.transform.SetParent(
            parent,
            false
        );

        RectTransform rtRoot =
            root.AddComponent<RectTransform>();

        rtRoot.anchorMin =
            rtRoot.anchorMax =
            new Vector2(
                0f,
                0.5f
            );

        rtRoot.sizeDelta =
            new Vector2(
                148f,
                148f
            );

        rtRoot.anchoredPosition =
            new Vector2(
                92f,
                0f
            );


        // ============================================================
        // BORDER
        // ============================================================

        if (borderSprite != null)
        {
            GameObject border =
                UIBuilder.CreateImage(
                    root.transform,
                    "Border",
                    borderSprite,
                    new Vector2(
                        148f,
                        148f
                    ),
                    Vector2.zero
                );

            Image borderImg =
                border.GetComponent<Image>();

            borderImg.preserveAspect =
                true;

            borderImg.raycastTarget =
                false;
        }
        else
        {
            Image ring =
                root.AddComponent<Image>();

            ring.sprite =
                GetCircleSprite();

            ring.color =
                TOBATheme.BatakGold;

            ring.raycastTarget =
                false;
        }


        // ============================================================
        // MASK
        // ============================================================

        GameObject maskObject =
            new GameObject(
                "AvatarMask"
            );

        maskObject.transform.SetParent(
            root.transform,
            false
        );

        RectTransform rtMask =
            maskObject.AddComponent<RectTransform>();

        rtMask.anchorMin =
            rtMask.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rtMask.sizeDelta =
            new Vector2(
                108f,
                108f
            );

        rtMask.anchoredPosition =
            Vector2.zero;


        Image maskImage =
            maskObject.AddComponent<Image>();

        maskImage.sprite =
            GetCircleSprite();

        maskImage.color =
            Color.white;

        maskImage.raycastTarget =
            false;


        Mask mask =
            maskObject.AddComponent<Mask>();

        mask.showMaskGraphic =
            false;


        // ============================================================
        // CHARACTER
        // ============================================================

        if (characterSprite != null)
        {
            GameObject avatar =
                new GameObject(
                    "Character"
                );

            avatar.transform.SetParent(
                maskObject.transform,
                false
            );

            RectTransform rtAvatar =
                avatar.AddComponent<RectTransform>();

            rtAvatar.anchorMin =
                Vector2.zero;

            rtAvatar.anchorMax =
                Vector2.one;

            rtAvatar.offsetMin =
                Vector2.zero;

            rtAvatar.offsetMax =
                Vector2.zero;


            Image avatarImage =
                avatar.AddComponent<Image>();

            avatarImage.sprite =
                characterSprite;

            avatarImage.preserveAspect =
                true;

            avatarImage.color =
                Color.white;

            avatarImage.raycastTarget =
                false;
        }
    }


    // ============================================================
    // CIRCLE SPRITE
    // ============================================================

    static Sprite GetCircleSprite()
    {
        if (_circleSprite != null)
            return _circleSprite;

        const int size = 128;

        Texture2D texture =
            new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false
            );

        Color[] pixels =
            new Color[
                size * size
            ];

        float center =
            (size - 1) / 2f;

        float radius =
            size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx =
                    x - center;

                float dy =
                    y - center;

                float distance =
                    Mathf.Sqrt(
                        dx * dx +
                        dy * dy
                    );

                pixels[
                    y * size + x
                ] =
                    distance <= radius
                        ? Color.white
                        : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        texture.wrapMode =
            TextureWrapMode.Clamp;

        _circleSprite =
            Sprite.Create(
                texture,
                new Rect(
                    0,
                    0,
                    size,
                    size
                ),
                new Vector2(
                    0.5f,
                    0.5f
                ),
                100f
            );

        return _circleSprite;
    }


    // ============================================================
    // SETTINGS
    // ============================================================

    void CreateSettingsButton(
        Transform parent)
    {
        GameObject button =
            new GameObject(
                "BtnSetting"
            );

        button.transform.SetParent(
            parent,
            false
        );

        RectTransform rt =
            button.AddComponent<RectTransform>();

        rt.anchorMin =
            rt.anchorMax =
            new Vector2(
                1f,
                1f
            );

        rt.sizeDelta =
            new Vector2(
                124f,
                124f
            );

        rt.anchoredPosition =
            new Vector2(
                -58f,
                -58f
            );


        Image hit =
            button.AddComponent<Image>();

        hit.sprite =
            UIBuilder.GetDefaultSprite();

        hit.color =
            Color.clear;

        hit.raycastTarget =
            true;


        Sprite settings =
            LoadSpriteFlexible(
                "gambar/icon_settings"
            );

        if (settings != null)
        {
            GameObject icon =
                UIBuilder.CreateImage(
                    button.transform,
                    "Icon",
                    settings,
                    new Vector2(
                        112f,
                        112f
                    ),
                    Vector2.zero
                );

            Image iconImg =
                icon.GetComponent<Image>();

            iconImg.preserveAspect =
                true;

            iconImg.raycastTarget =
                false;

            Outline outline =
                icon.AddComponent<Outline>();

            outline.effectColor =
                new Color(
                    TOBATheme.BatakGold.r,
                    TOBATheme.BatakGold.g,
                    TOBATheme.BatakGold.b,
                    0.35f
                );

            outline.effectDistance =
                new Vector2(
                    2f,
                    2f
                );
        }


        Button btn =
            button.AddComponent<Button>();

        btn.targetGraphic =
            hit;


        ColorBlock colors =
            btn.colors;

        colors.normalColor =
            Color.white;

        colors.highlightedColor =
            new Color(
                1f,
                1f,
                0.82f,
                1f
            );

        colors.pressedColor =
            new Color(
                0.8f,
                0.8f,
                0.6f,
                1f
            );

        btn.colors =
            colors;


        btn.onClick.AddListener(() =>
        {
            SoundManager.Instance.PlaySFX(
                "sfx_click"
            );

            ScreenManager.Instance.ChangeScreen(
                new SettingScreen(container)
            );
        });
    }


    // ============================================================
    // MAIN MENU GRID
    // ============================================================

    void BuildMenuGrid()
    {
        var menus =
            new (
                string name,
                string iconPath
            )[]
            {
                (
                    "Jelajah Budaya",
                    "gambar/icon_jelajah"
                ),
                (
                    "Trivia Budaya",
                    "gambar/icon_trivia"
                ),
                (
                    "Battle Quiz",
                    "gambar/icon_battle"
                ),
                (
                    "Galeri Budaya",
                    "gambar/icon_gallery"
                ),
                (
                    "Leaderboard",
                    "gambar/icon_leaderboard"
                ),
                (
                    "Profil",
                    "gambar/icon_profil"
                )
            };

        float[] xPositions =
        {
            -215f,
             215f
        };

        float[] yPositions =
        {
             355f,
               5f,
            -345f
        };

        for (int i = 0; i < menus.Length; i++)
        {
            CreateMenuIcon(
                menus[i].name,
                menus[i].iconPath,
                xPositions[i % 2],
                yPositions[i / 2],
                i
            );
        }
    }


    // ============================================================
    // MENU ICON
    // ============================================================

    void CreateMenuIcon(
        string menuName,
        string iconPath,
        float x,
        float y,
        int index)
    {
        Sprite sprite =
            LoadSpriteFlexible(
                iconPath
            );

        if (sprite == null)
        {
            Debug.LogWarning(
                "[MainMenu] Icon tidak ditemukan: " +
                iconPath
            );

            return;
        }


        GameObject root =
            new GameObject(
                "MenuIcon_" +
                menuName
            );

        root.transform.SetParent(
            screenObj.transform,
            false
        );

        RectTransform rt =
            root.AddComponent<RectTransform>();

        rt.anchorMin =
            rt.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rt.sizeDelta =
            new Vector2(
                360f,
                360f
            );

        rt.anchoredPosition =
            new Vector2(
                x,
                y
            );

        CanvasGroup cg =
            root.AddComponent<CanvasGroup>();

        cg.alpha =
            0f;


        // Shadow
        GameObject shadow =
            UIBuilder.CreateImage(
                root.transform,
                "Shadow",
                sprite,
                new Vector2(
                    338f,
                    338f
                ),
                new Vector2(
                    9f,
                    -11f
                ),
                new Color(
                    0f,
                    0f,
                    0f,
                    0.38f
                )
            );

        shadow.GetComponent<Image>()
            .raycastTarget = false;


        // Icon
        GameObject icon =
            UIBuilder.CreateImage(
                root.transform,
                "Icon",
                sprite,
                new Vector2(
                    325f,
                    325f
                ),
                Vector2.zero
            );

        Image iconImage =
            icon.GetComponent<Image>();

        iconImage.preserveAspect =
            true;

        iconImage.raycastTarget =
            false;


        // Hitbox
        GameObject hit =
            new GameObject(
                "Hitbox"
            );

        hit.transform.SetParent(
            root.transform,
            false
        );

        RectTransform rtHit =
            hit.AddComponent<RectTransform>();

        rtHit.anchorMin =
            Vector2.zero;

        rtHit.anchorMax =
            Vector2.one;

        rtHit.offsetMin =
            Vector2.zero;

        rtHit.offsetMax =
            Vector2.zero;


        Image hitImage =
            hit.AddComponent<Image>();

        hitImage.sprite =
            UIBuilder.GetDefaultSprite();

        hitImage.color =
            Color.clear;

        hitImage.raycastTarget =
            true;


        Button btn =
            hit.AddComponent<Button>();

        btn.targetGraphic =
            hitImage;


        ColorBlock colors =
            btn.colors;

        colors.normalColor =
            Color.clear;

        colors.highlightedColor =
            new Color(
                1f,
                1f,
                1f,
                0.05f
            );

        colors.pressedColor =
            new Color(
                0f,
                0f,
                0f,
                0.12f
            );

        btn.colors =
            colors;


        string capturedMenu =
            menuName;

        btn.onClick.AddListener(() =>
        {
            SoundManager.Instance.PlaySFX(
                "sfx_click"
            );

            ScreenManager.Instance.StartCoroutine(
                PressAndNavigate(
                    root.transform,
                    capturedMenu
                )
            );
        });


        ScreenManager.Instance.StartCoroutine(
            AnimateMenuIn(
                root,
                index
            )
        );
    }


    // ============================================================
    // CHARACTER DECORATION
    // ============================================================

 

    void CreateCharacterDecoration()
    {
        Transform existing =
            screenObj.transform.Find("CharacterDecoration");

        if (existing != null)
            UnityEngine.Object.Destroy(existing.gameObject);

        homeCharacter3DView = null;
        homeButet3DView = null;
        homeCharacterVisual = null;

        // =====================================================
        // UCOK 3D
        // =====================================================

        if (selectedCharacterID == 1)
        {
            Character3DView candidate =
                Character3DView.Create(
                    screenObj.transform,
                    "CharacterDecoration"
                );

            if (candidate != null && candidate.IsReady)
            {
                homeCharacter3DView = candidate;
                homeCharacterVisual = candidate.transform;

                SetCharacterDecorationLayout(
                    candidate.GetComponent<RectTransform>()
                );

                candidate.PlayIdle();
                candidate.transform.SetAsLastSibling();

                if (ScreenManager.Instance != null)
                {
                    ScreenManager.Instance.StartCoroutine(
                        FloatCharacter(candidate.transform)
                    );
                }

                Debug.Log("[MainMenu] Ucok 3D berhasil ditampilkan di Home.");
                return;
            }

            if (candidate != null)
                UnityEngine.Object.Destroy(candidate.gameObject);

            Debug.LogWarning(
                "[MainMenu] Ucok 3D belum siap. Menggunakan sprite fallback."
            );
        }

        // =====================================================
        // BUTET 3D
        // =====================================================

        if (selectedCharacterID == 2)
        {
            Butet3DView candidate =
                Butet3DView.Create(
                    screenObj.transform,
                    "CharacterDecoration"
                );

            if (candidate != null && candidate.IsReady)
            {
                homeButet3DView = candidate;
                homeCharacterVisual = candidate.transform;

                SetCharacterDecorationLayout(
                    candidate.GetComponent<RectTransform>()
                );

                candidate.PlayIdle();
                candidate.transform.SetAsLastSibling();

                if (ScreenManager.Instance != null)
                {
                    ScreenManager.Instance.StartCoroutine(
                        FloatCharacter(candidate.transform)
                    );
                }

                Debug.Log("[MainMenu] Butet 3D berhasil ditampilkan di Home.");
                return;
            }

            if (candidate != null)
                UnityEngine.Object.Destroy(candidate.gameObject);

            Debug.LogWarning(
                "[MainMenu] Butet 3D belum siap. Menggunakan sprite fallback."
            );
        }

        // =====================================================
        // FALLBACK SPRITE JIKA PREFAB 3D GAGAL DIMUAT
        // =====================================================

        string path = selectedCharacterID == 2
            ? "gambar/butet_berpikir"
            : "gambar/ucok_berpikir";

        Sprite character = LoadSpriteFlexible(path);

        if (character == null)
        {
            Debug.LogWarning(
                "[MainMenu] Sprite fallback tidak ditemukan: " + path
            );
            return;
        }

        GameObject obj = UIBuilder.CreateImage(
            screenObj.transform,
            "CharacterDecoration",
            character,
            new Vector2(180f, 275f),
            new Vector2(20f, -78f)
        );

        if (obj == null)
            return;

        Image image = obj.GetComponent<Image>();

        if (image != null)
        {
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        SetCharacterDecorationLayout(
            obj.GetComponent<RectTransform>()
        );

        homeCharacterVisual = obj.transform;
        obj.transform.SetAsLastSibling();

        if (ScreenManager.Instance != null)
        {
            ScreenManager.Instance.StartCoroutine(
                FloatCharacter(obj.transform)
            );
        }
    }


    void RefreshCharacterDecoration(bool force = false)
    {
        if (screenObj == null)
            return;

        // Seluruh jalur refresh memakai factory yang sama agar
        // Ucok dan Butet tidak memiliki implementasi visual berbeda.
        CreateCharacterDecoration();
    }

void SetCharacterDecorationLayout(RectTransform decoRt)
{
    if (decoRt == null)
        return;

    decoRt.anchorMin =
        decoRt.anchorMax = new Vector2(0f, 0.17f);

    decoRt.pivot = new Vector2(0f, 0f);
    decoRt.sizeDelta = new Vector2(180f, 275f);
    decoRt.anchoredPosition = new Vector2(20f, -78f);
}


    // ============================================================
    // UPDATE CHARACTER VISUALS
    // ============================================================

    

void UpdateCharacterVisuals()
{
    bool isButet = selectedCharacterID == 2;

    string characterSpritePath = isButet
        ? "char_butet"
        : "char_ucok";

    Sprite characterSprite =
        LoadSpriteFlexible(characterSpritePath);

    // =====================================================
    // 1. HEADER AVATAR
    // =====================================================

    Transform avatar =
        screenObj.transform.Find(
            "Header/ProfileAvatar/AvatarMask/Character"
        );

    if (avatar != null && characterSprite != null)
    {
        Image img = avatar.GetComponent<Image>();

        if (img != null)
        {
            img.sprite = characterSprite;
            img.preserveAspect = true;
        }
    }

    // =====================================================
    // 2. HOME CHARACTER
    // =====================================================

    CreateCharacterDecoration();

    // =====================================================
    // 3. PROFILE TAB FOOTER
    // =====================================================

    if (footerGO != null)
    {
        FooterNavbar.SetProfileCharacter(
            footerGO,
            selectedCharacterID
        );
    }
}




    // ============================================================
    // MENU ANIMATION
    // ============================================================

    IEnumerator AnimateMenuIn(
        GameObject root,
        int index)
    {
        if (root == null)
            yield break;

        yield return
            new WaitForSecondsRealtime(
                index * 0.05f
            );

        CanvasGroup cg =
            root.GetComponent<CanvasGroup>();

        RectTransform rt =
            root.GetComponent<RectTransform>();

        if (rt == null)
            yield break;

        Vector2 target =
            rt.anchoredPosition;

        Vector2 start =
            target +
            new Vector2(
                0f,
                -75f
            );

        float elapsed =
            0f;

        float duration =
            0.42f;

        root.transform.localScale =
            Vector3.one * 0.78f;

        while (
            elapsed < duration &&
            root != null)
        {
            elapsed +=
                Time.deltaTime;

            float t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    elapsed / duration
                );

            if (cg != null)
                cg.alpha =
                    t;

            if (rt != null)
            {
                rt.anchoredPosition =
                    Vector2.Lerp(
                        start,
                        target,
                        t
                    );
            }

            root.transform.localScale =
                Vector3.one *
                Mathf.Lerp(
                    0.78f,
                    1f,
                    t
                );

            yield return null;
        }

        if (cg != null)
            cg.alpha = 1f;

        if (rt != null)
            rt.anchoredPosition =
                target;

        root.transform.localScale =
            Vector3.one;


        ScreenManager.Instance.StartCoroutine(
            FloatMenu(
                root,
                index
            )
        );
    }

    // ============================================================
    // FLOAT MENU
    // ============================================================

    IEnumerator FloatMenu(
        GameObject root,
        int index)
    {
        if (root == null)
            yield break;

        RectTransform rt =
            root.GetComponent<RectTransform>();

        if (rt == null)
            yield break;

        Vector2 origin =
            rt.anchoredPosition;

        float phase =
            index * 0.75f;

        while (
            root != null &&
            rt != null)
        {
            phase +=
                Time.deltaTime *
                (
                    0.70f +
                    index * 0.04f
                );

            rt.anchoredPosition =
                new Vector2(
                    origin.x,
                    origin.y +
                    Mathf.Sin(phase) *
                    7f
                );

            rt.localEulerAngles =
                new Vector3(
                    0f,
                    0f,
                    Mathf.Sin(
                        phase * 0.85f
                    ) * 1.1f
                );

            yield return null;
        }
    }


    // ============================================================
    // FLOAT CHARACTER
    // ============================================================

    IEnumerator FloatCharacter(Transform target)
    {
        if (target == null)
            yield break;

        Vector3 origin = target.localPosition;
        float phase = 0f;

        while (target != null)
        {
            if (screenObj == null)
                yield break;

            // Jangan mengganggu karakter ketika dipindahkan
            // dari Home menuju Level Up Popup.
            if (target.parent != screenObj.transform)
            {
                yield return null;
                continue;
            }

            phase += Time.deltaTime * 0.65f;

            target.localPosition = new Vector3(
                origin.x,
                origin.y + Mathf.Sin(phase) * 4f,
                origin.z
            );

            target.localEulerAngles = new Vector3(
                0f,
                0f,
                Mathf.Sin(phase * 0.8f) * 0.8f
            );

            yield return null;
        }
    }


    // ============================================================
    // PRESS MENU
    // ============================================================

    IEnumerator PressAndNavigate(
        Transform menuTransform,
        string menu)
    {
        if (menuTransform != null)
        {
            float t = 0f;

            while (t < 0.08f)
            {
                t +=
                    Time.deltaTime;

                menuTransform.localScale =
                    Vector3.one *
                    Mathf.Lerp(
                        1f,
                        0.90f,
                        t / 0.08f
                    );

                yield return null;
            }

            t = 0f;

            while (t < 0.06f)
            {
                t +=
                    Time.deltaTime;

                menuTransform.localScale =
                    Vector3.one *
                    Mathf.Lerp(
                        0.90f,
                        1.04f,
                        t / 0.06f
                    );

                yield return null;
            }

            menuTransform.localScale =
                Vector3.one;
        }

        NavigateTo(menu);
    }


    // ============================================================
    // NAVIGATION
    // ============================================================

    void NavigateTo(
        string menu)
    {
        switch (menu)
        {
            case "Jelajah Budaya":
                ScreenManager.Instance.ChangeScreen(
                    new MapScreen(container)
                );
                break;

            case "Trivia Budaya":
                ScreenManager.Instance.ChangeScreen(
                    new TriviaMenuScreen(container)
                );
                break;

            case "Battle Quiz":
                ScreenManager.Instance.ChangeScreen(
                    new BattleMenuScreen(container)
                );
                break;

            case "Galeri Budaya":
                ScreenManager.Instance.ChangeScreen(
                    new GalleryScreen(container)
                );
                break;

            case "Leaderboard":
                ScreenManager.Instance.ChangeScreen(
                    new LeaderboardScreen(container)
                );
                break;

            case "Profil":
                ScreenManager.Instance.ChangeScreen(
                    new ProfileScreen(container)
                );
                break;
        }
    }


    // ============================================================
    // FETCH PROFILE
    // ============================================================

    private void ShowPendingLevelUp()
    {
        if (screenObj == null ||
            ScreenManager.Instance == null)
            return;

        // Pastikan popup hanya muncul pada Home.
        if (ScreenManager.Instance.GetCurrentScreenName() != "MainMenu")
            return;

        LevelUpPopup.ShowPendingOnHome(
            screenObj.transform,
            homeCharacter3DView,
            homeButet3DView,
            homeCharacterVisual
        );
    }

    private void ApplyPremiumLayout(bool isPremium)
    {
        if (screenObj == null)
            return;

        RectTransform root =
            screenObj.GetComponent<RectTransform>();

        Canvas canvas =
            screenObj.GetComponentInParent<Canvas>();

        if (root == null || canvas == null)
            return;

        float reservedHeight = 0f;

    #if UNITY_ANDROID && !UNITY_EDITOR
        if (!isPremium)
        {
            float density = 1f;

            using (AndroidJavaClass unityPlayer =
                new AndroidJavaClass(
                    "com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity =
                unityPlayer.GetStatic<AndroidJavaObject>(
                    "currentActivity"))
            using (AndroidJavaObject resources =
                activity.Call<AndroidJavaObject>(
                    "getResources"))
            using (AndroidJavaObject metrics =
                resources.Call<AndroidJavaObject>(
                    "getDisplayMetrics"))
            {
                density = metrics.Get<float>("density");
            }

            float bannerPixels = 50f * density;

            reservedHeight =
                (bannerPixels + 8f * density) /
                Mathf.Max(canvas.scaleFactor, 0.01f);
        }
    #endif

        root.offsetMin = new Vector2(
            0f,
            reservedHeight
        );

        root.offsetMax = Vector2.zero;
    }

    private void CreatePremiumButton()
    {
        if (screenObj == null)
            return;

        Transform existing =
            screenObj.transform.Find("PremiumButton");

        if (existing != null)
            return;

        GameObject obj =
            new GameObject("PremiumButton");

        obj.transform.SetParent(
            screenObj.transform, false
        );

        RectTransform rt =
            obj.AddComponent<RectTransform>();

        rt.anchorMin =
            rt.anchorMax =
                new Vector2(0.5f, 0.18f);

        rt.sizeDelta =
            new Vector2(300f, 65f);

        rt.anchoredPosition =
            new Vector2(0f, 0f);

        Image img =
            obj.AddComponent<Image>();

        img.color =
            new Color32(212, 175, 55, 255);

        Button btn =
            obj.AddComponent<Button>();

        btn.targetGraphic = img;

        GameObject label =
            new GameObject("Label");

        label.transform.SetParent(
            obj.transform, false
        );

        RectTransform labelRT =
            label.AddComponent<RectTransform>();

        labelRT.anchorMin = Vector2.zero;
        labelRT.anchorMax = Vector2.one;
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        TextMeshProUGUI txt =
            label.AddComponent<TextMeshProUGUI>();

        txt.text = premiumStatus
            ? "Premium Aktif"
            : "Informasi Premium";

        txt.fontSize = 28f;

        txt.alignment =
            TextAlignmentOptions.Center;

        txt.color =
            new Color32(44, 24, 16, 255);

        txt.raycastTarget = false;

        btn.onClick.AddListener(() =>
        {
            if (!premiumStatusLoaded)
                return;

            if (premiumPopup != null)
                return;

            AdManager.Instance?.SetPopupOpen(true);

            premiumPopup = PremiumPopup.Show(
                screenObj.transform,
                premiumStatus,
                () =>
                {
                    premiumPopup = null;

                    AdManager.Instance?.SetPopupOpen(false);
                }
            );
        });
    }
    private void RefreshPremiumOnResume()
    {
        if (!IsCurrent)
            return;

        FetchProfile();
    }

    public override void Hide()
    {
        if (AdManager.Instance != null)
        {
            AdManager.Instance.ResumeRequested -=
                RefreshPremiumOnResume;

            AdManager.Instance.DestroyBanner();
        }

        base.Hide();
    }

    void FetchProfile()
    {
        int playerID =
            PlayerPrefs.GetInt(
                "PlayerID"
            );

        if (playerID == 0 || APIManager.Instance == null)
        {
            ShowPendingLevelUp();
            return;
        }


        APIManager.Instance.GetRequest(
            "/profile/" + playerID,

            (response) =>
            {
                if (
                    screenObj == null ||
                    nameTxt == null
                )
                    return;


                ProfileResponse res = null;

                try
                {
                    if (string.IsNullOrWhiteSpace(response))
                        throw new System.FormatException("Response profil kosong.");

                    res = JsonUtility.FromJson<ProfileResponse>(response);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning(
                        "[MainMenu] Gagal membaca response profil: " + ex.Message
                    );
                    ShowPendingLevelUp();

                    if (nameTxt != null)
                        nameTxt.text = "OFFLINE";
                    ShowPendingLevelUp();

                    return;
                }

                if (res == null)
                {
                    Debug.LogWarning("[MainMenu] Data profil tidak tersedia.");
                    ShowPendingLevelUp();

                    if (nameTxt != null)
                        nameTxt.text = "OFFLINE";
                    ShowPendingLevelUp();

                    return;
                }

                if (
                    ScreenManager.Instance != null &&
                    ScreenManager.Instance.IsCurrentScreen(this)
                )
                {
                    premiumStatus = res.is_premium;
                    premiumStatusLoaded = true;

                    ApplyPremiumLayout(premiumStatus);

                    CreatePremiumButton();

                    Transform premiumButton =
                        screenObj.transform.Find("PremiumButton");

                    if (premiumButton != null)
                    {
                        TextMeshProUGUI label =
                            premiumButton.GetComponentInChildren<
                                TextMeshProUGUI>();

                        if (label != null)
                        {
                            label.text = premiumStatus
                                ? "Premium Aktif"
                                : "Informasi Premium";
                        }
                    }

                    AdManager.Instance?.SetProfileStatus(
                        premiumStatus
                    );
                }

                // ====================================================
                // CHARACTER DARI BACKEND
                // ====================================================

                selectedCharacterID =
                    res.character_id == 2
                        ? 2
                        : 1;

                PlayerPrefs.SetInt(
                    "SelectedCharacterID",
                    selectedCharacterID
                );

                PlayerPrefs.Save();


                // Update visual karakter:
                // Header + dekorasi + tab Profil
                // TIDAK mengubah menu Profil tengah.
                UpdateCharacterVisuals();


                // ====================================================
                // PROFILE DATA
                // ====================================================

                if (nameTxt != null)
                {
                    nameTxt.text = string.IsNullOrWhiteSpace(res.name)
                        ? "PEMAIN"
                        : res.name.Trim().ToUpperInvariant();
                }

                if (titleTxt != null)
                {
                    titleTxt.text = string.IsNullOrWhiteSpace(res.title_name)
                        ? "PENJELAJAH"
                        : res.title_name;
                }

                if (levelTxt != null)
                    levelTxt.text = "Level " + Mathf.Max(1, res.level);

                if (starTxt != null)
                    starTxt.text = Mathf.Max(0, res.stars).ToString();


                float xpRatio =
                    res.xp_for_next > 0
                        ? Mathf.Clamp01(
                            (float)res.xp_progress /
                            res.xp_for_next
                        )
                        : 0f;


                if (xpBarFill != null)
                {
                    RectTransform fill =
                        xpBarFill.GetComponent<RectTransform>();

                    if (fill != null)
                    {
                        fill.anchorMin =
                            Vector2.zero;

                        fill.anchorMax =
                            new Vector2(
                                xpRatio,
                                1f
                            );

                        fill.offsetMin =
                            fill.offsetMax =
                            Vector2.zero;
                    }
                }


                PlayerPrefs.SetInt(
                    "PlayerLevel",
                    Mathf.Max(1, res.level)
                );

                PlayerPrefs.Save();

                // Home dan karakter sudah selesai diperbarui.
                ShowPendingLevelUp();
            },

            (error) =>
            {
                if (nameTxt != null)
                    nameTxt.text = "OFFLINE";

                // Level Up yang sudah diantrikan tetap dapat tampil
                // ketika profil gagal dimuat, selama Home sudah aktif.
                ShowPendingLevelUp();
            }
        );
    }
}