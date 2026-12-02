using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;

public class TriviaQuizScreen : BaseScreen
{
    private TriviaCategoryData categoryData;
    private string sessionID;
    private List<QuizQuestionData> questions = new List<QuizQuestionData>();

    private int currentIndex;
    private int correctCount;

    private TextMeshProUGUI progressTxt;
    private TextMeshProUGUI questionTxt;
    private TextMeshProUGUI timerTxt;
    private RectTransform progressFill;
    private GameObject optionsContainer;
    private GameObject characterGO;
    private Character3DView character3DView;
    private Butet3DView butet3DView;
    private GameObject feedbackPanel;
    private GameObject exitDialog;
    private bool isPaused;

    private readonly float timeLimit = 15f;
    private float timeRemaining;
    private bool isAnswered;
    private Coroutine timerCoroutine;
    private Coroutine feedbackCoroutine;

    // Sprite membulat dibuat lewat kode (tanpa aset tambahan)
    private static Sprite roundedSprite;
    private static Sprite circleSprite;
    private static Sprite chevronSprite;

    // ───────── PAPAN HEADER (aset AI di Resources/gambar/) ─────────
    // Area papan header (anchor 0-1 terhadap layar)
    private const float HeaderMinX = 0.15f;
    private const float HeaderMaxX = 0.85f;
    private const float HeaderMinY = 0.865f;
    private const float HeaderMaxY = 0.985f;

    // Titik tengah bagian KAYU pada gambar papan, dihitung dari bawah gambar
    // (kayu berpusat di y=392 dari 724 px -> 1 - 392/724 = 0.459)
    private const float WoodCenterFromBottom = 0.459f;

    // Titik tengah vertikal kayu di layar (dipakai tombol kembali)
    private static float HeaderCenterY =>
        HeaderMinY + (HeaderMaxY - HeaderMinY) * WoodCenterFromBottom;

    // Sprite tombol kembali (sama dengan layar lain), path di dalam folder Resources
    private const string BackSpritePath = "RegisterNameScreen/register_name_back_button_v2";
    private const float BackButtonSize = 120f;
    private const float BackButtonLeft = 30f;

    public TriviaQuizScreen(Transform parent, TriviaCategoryData cat)
        : base(parent, "TriviaQuiz")
    {
        categoryData = cat;
    }

    public override void Show()
    {
        CreateTriviaBackground();
        CreateHeader();
        CreateBackButton();
        CreateProgressArea();
        CreateQuestionArea();
        CreateOptionsArea();
        CreateCharacter();
        FetchQuiz();
    }

    // ───────────────── SPRITE HELPER ─────────────────
    private static Sprite GetRoundedSprite()
    {
        if (roundedSprite == null)
            roundedSprite = BuildSprite(64, 20, 22);
        return roundedSprite;
    }

    private static Sprite GetCircleSprite()
    {
        if (circleSprite == null)
            circleSprite = BuildSprite(64, 32, 0);
        return circleSprite;
    }

    private static Sprite BuildSprite(int size, int radius, int border)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x, radius, size - 1 - radius);
                float cy = Mathf.Clamp(y, radius, size - 1 - radius);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border)
        );
    }

    // Membuat anak Image yang mengisi parent dengan inset (px)
    private Image CreateInsetImage(Transform parent, string name, Color color, float inset)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);

        Image img = go.AddComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // ───────────────── BACKGROUND ─────────────────
    private void CreateTriviaBackground()
    {
        GameObject bg = new GameObject("TriviaBackground");
        bg.transform.SetParent(screenObj.transform, false);

        RectTransform rt = bg.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = bg.AddComponent<Image>();

        // Coba trivia_bg dulu, kalau tidak ada pakai bg_toba
        Sprite sprite = Resources.Load<Sprite>("Backgrounds/trivia_bg");
        if (sprite == null) sprite = Resources.Load<Sprite>("bg_toba");

        img.sprite = sprite;
        img.color = sprite != null ? Color.white : TOBATheme.ForestGreen;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.raycastTarget = false;
        bg.transform.SetAsFirstSibling();

        // Lapisan gelap tipis agar teks tetap terbaca
        GameObject shade = new GameObject("BackgroundShade");
        shade.transform.SetParent(screenObj.transform, false);

        RectTransform shadeRt = shade.AddComponent<RectTransform>();
        shadeRt.anchorMin = Vector2.zero;
        shadeRt.anchorMax = Vector2.one;
        shadeRt.offsetMin = Vector2.zero;
        shadeRt.offsetMax = Vector2.zero;

        Image shadeImg = shade.AddComponent<Image>();
        shadeImg.color = new Color(0.02f, 0.08f, 0.08f, 0.35f);
        shadeImg.raycastTarget = false;
    }

    // ───────────────── HEADER (PAPAN AI PER KATEGORI) ─────────────────
    private static Sprite LoadBoardSprite(string categoryName, out bool hasBakedText)
    {
        string key = (categoryName ?? "").ToLowerInvariant();
        string file = null;

        if (key.Contains("makanan")) file = "papan_makanan_tradisional";
        else if (key.Contains("pakaian")) file = "papan_pakaian_adat";
        else if (key.Contains("musik")) file = "papan_musik_tradisional";
        else if (key.Contains("wisata")) file = "papan_tempat_wisata";

        if (file != null)
        {
            Sprite s = Resources.Load<Sprite>("gambar/" + file);
            if (s != null)
            {
                hasBakedText = true;   // tulisan sudah ada di gambar
                return s;
            }
        }

        hasBakedText = false;          // papan polos + judul dari kode
        return Resources.Load<Sprite>("gambar/papan_polos");
    }

    private void CreateHeader()
    {
        string title = categoryData != null &&
                       !string.IsNullOrEmpty(categoryData.name)
            ? categoryData.name.ToUpper()
            : "TRIVIA BUDAYA";

        bool baked;
        Sprite board = LoadBoardSprite(
            categoryData != null ? categoryData.name : "", out baked);

        GameObject header = new GameObject("TriviaBoardHeader");
        header.transform.SetParent(screenObj.transform, false);

        RectTransform rt = header.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(HeaderMinX, HeaderMinY);
        rt.anchorMax = new Vector2(HeaderMaxX, HeaderMaxY);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = header.AddComponent<Image>();
        img.sprite = board;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;      // tidak gepeng / melar
        img.color = board != null ? Color.white : TOBATheme.WoodMedium;
        img.raycastTarget = false;

        // Papan polos dipakai (kategori tanpa papan khusus) -> tulis judul dari kode
        if (!baked)
        {
            GameObject titleObj = UIBuilder.CreateTextSized(
                header.transform,
                title,
                44,
                TOBATheme.BatakGold,
                TextAlignmentOptions.Center,
                new Vector2(480f, 90f),
                new Vector2(0f, -9f)    // kayu sedikit di bawah tengah rect
            );

            TextMeshProUGUI titleTxt = titleObj.GetComponent<TextMeshProUGUI>();
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 22;
            titleTxt.fontSizeMax = 44;
            titleTxt.raycastTarget = false;
        }
    }

    // ───────────────── PROGRESS + TIMER ─────────────────
    private void CreateProgressArea()
    {
        GameObject bar = CreateAnchoredPanel(
            "ProgressBar",
            new Vector2(0.055f, 0.800f),
            new Vector2(0.945f, 0.855f),
            TOBATheme.WoodDark
        );

        Outline outline = bar.AddComponent<Outline>();
        outline.effectColor = TOBATheme.BatakGold;
        outline.effectDistance = new Vector2(2f, 2f);

        // Jalur progres emas di bagian bawah bar
        GameObject track = new GameObject("ProgressTrack");
        track.transform.SetParent(bar.transform, false);

        RectTransform trackRt = track.AddComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0.04f, 0.10f);
        trackRt.anchorMax = new Vector2(0.96f, 0.24f);
        trackRt.offsetMin = Vector2.zero;
        trackRt.offsetMax = Vector2.zero;

        Image trackImg = track.AddComponent<Image>();
        trackImg.sprite = GetRoundedSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0f, 0f, 0f, 0.5f);
        trackImg.raycastTarget = false;

        GameObject fill = new GameObject("ProgressFill");
        fill.transform.SetParent(track.transform, false);

        progressFill = fill.AddComponent<RectTransform>();
        progressFill.anchorMin = new Vector2(0f, 0f);
        progressFill.anchorMax = new Vector2(0f, 1f);
        progressFill.offsetMin = Vector2.zero;
        progressFill.offsetMax = Vector2.zero;

        Image fillImg = fill.AddComponent<Image>();
        fillImg.sprite = GetRoundedSprite();
        fillImg.type = Image.Type.Sliced;
        fillImg.color = TOBATheme.BatakGold;
        fillImg.raycastTarget = false;

        progressTxt = UIBuilder.CreateTextSized(
            bar.transform,
            "SOAL 0 / 0",
            38,
            TOBATheme.TextLight,
            TextAlignmentOptions.Left,
            new Vector2(520, 90),
            new Vector2(-180f, 8f)
        ).GetComponent<TextMeshProUGUI>();

        progressTxt.fontStyle = FontStyles.Bold;
        progressTxt.raycastTarget = false;

        timerTxt = UIBuilder.CreateTextSized(
            bar.transform,
            "15",
            46,
            TOBATheme.BatakGold,
            TextAlignmentOptions.Right,
            new Vector2(180, 90),
            new Vector2(330f, 8f)
        ).GetComponent<TextMeshProUGUI>();

        timerTxt.fontStyle = FontStyles.Bold;
        timerTxt.raycastTarget = false;
    }

    private void SetProgressFill(int current, int total)
    {
        if (progressFill == null) return;

        float p = Mathf.Clamp01((float)current / Mathf.Max(1, total));
        progressFill.anchorMax = new Vector2(Mathf.Max(0.04f, p), 1f);
    }

    // ───────────────── KARTU PERTANYAAN ─────────────────
    private void CreateQuestionArea()
    {
        // Lapis 1: emas (luar)
        GameObject card = CreateAnchoredPanel(
            "QuestionCard",
            new Vector2(0.065f, 0.605f),
            new Vector2(0.935f, 0.785f),
            TOBATheme.BatakGold
        );

        Shadow shadow = card.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -7f);

        // Lapis 2: cokelat
        Image brown = CreateInsetImage(
            card.transform, "CardBorder", TOBATheme.CardBorder, 5f);

        // Lapis 3: perkamen krem (atau panel_parchment kalau ada)
        Image parchmentImg = CreateInsetImage(
            brown.transform, "CardParchment", TOBATheme.CardBG, 4f);

        Sprite parchment = TOBATheme.LoadSprite("panel_parchment");
        if (parchment != null)
        {
            parchmentImg.sprite = parchment;
            parchmentImg.type = parchment.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            parchmentImg.color = Color.white;
        }

        questionTxt = UIBuilder.CreateTextSized(
            parchmentImg.transform,
            "Memuat soal...",
            39,
            TOBATheme.TextDark,
            TextAlignmentOptions.Center,
            new Vector2(900, 300),
            Vector2.zero
        ).GetComponent<TextMeshProUGUI>();

        questionTxt.fontStyle = FontStyles.Bold;
        questionTxt.textWrappingMode = TextWrappingModes.Normal;
        questionTxt.overflowMode = TextOverflowModes.Ellipsis;
        questionTxt.enableAutoSizing = true;
        questionTxt.fontSizeMin = 32;
        questionTxt.fontSizeMax = 48;
        questionTxt.margin = new Vector4(20, 15, 20, 15);
        questionTxt.raycastTarget = false;
    }

    private void CreateOptionsArea()
    {
        optionsContainer = new GameObject("OptionsContainer");
        optionsContainer.transform.SetParent(screenObj.transform, false);

        RectTransform rt = optionsContainer.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.055f, 0.19f);
        rt.anchorMax = new Vector2(0.945f, 0.585f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private GameObject CreateAnchoredPanel(
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(screenObj.transform, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.AddComponent<Image>();
        img.sprite = GetRoundedSprite();
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;

        return go;
    }

    // ───────────────── TOMBOL KEMBALI + KONFIRMASI KELUAR ─────────────────
    private static Sprite GetChevronSprite()
    {
        if (chevronSprite != null) return chevronSprite;

        const int size = 128;
        Vector2 a = new Vector2(86f, 24f);
        Vector2 b = new Vector2(42f, 64f);
        Vector2 c = new Vector2(86f, 104f);
        const float half = 11f;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(
                    DistToSegment(p, a, b),
                    DistToSegment(p, b, c));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f,
                    Mathf.Clamp01(half - d + 0.5f)));
            }
        }

        tex.Apply();

        chevronSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
        return chevronSprite;
    }

    private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    // Tombol kembali memakai sprite yang sama dengan layar lain.
    // Titik tengahnya sejajar dengan titik tengah kayu papan.
    private void CreateBackButton()
    {
        Sprite backSprite = Resources.Load<Sprite>(BackSpritePath);

        if (backSprite == null)
        {
            Debug.LogWarning("[TriviaQuiz] Sprite tombol kembali '" +
                BackSpritePath + "' tidak ditemukan, pakai tombol bawaan.");
            CreateBackButtonFallback();
            return;
        }

        GameObject root = new GameObject("BtnBack");
        root.transform.SetParent(screenObj.transform, false);

        RectTransform rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, HeaderCenterY);
        rt.anchorMax = new Vector2(0f, HeaderCenterY);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(BackButtonSize, BackButtonSize);
        rt.anchoredPosition = new Vector2(BackButtonLeft, 0f);

        Image img = root.AddComponent<Image>();
        img.sprite = backSprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = true;

        Shadow shadow = root.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -4f);

        Button btn = root.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
        colors.pressedColor = new Color(0.8f, 0.7f, 0.5f, 1f);
        btn.colors = colors;

        btn.onClick.AddListener(() =>
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySFX("sfx_click");

            ShowExitDialog();
        });
    }

    // Cadangan: tombol digambar lewat kode kalau sprite tidak ditemukan
    private void CreateBackButtonFallback()
    {
        GameObject root = new GameObject("BtnBack");
        root.transform.SetParent(screenObj.transform, false);

        RectTransform rt = root.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, HeaderCenterY);
        rt.anchorMax = new Vector2(0f, HeaderCenterY);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(104f, 104f);
        rt.anchoredPosition = new Vector2(40f, 0f);   // jarak dari tepi kiri layar

        Image frame = root.AddComponent<Image>();
        frame.sprite = GetRoundedSprite();
        frame.type = Image.Type.Sliced;
        frame.color = TOBATheme.BatakGold;
        frame.raycastTarget = true;

        Shadow shadow = root.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -4f);

        Image face = CreateInsetImage(
            root.transform, "Face", TOBATheme.WoodDark, 4f);

        GameObject icon = new GameObject("Chevron");
        icon.transform.SetParent(face.transform, false);

        RectTransform iconRt = icon.AddComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(60f, 60f);
        iconRt.anchoredPosition = new Vector2(-2f, 0f);

        Image iconImg = icon.AddComponent<Image>();
        iconImg.sprite = GetChevronSprite();
        iconImg.type = Image.Type.Simple;
        iconImg.color = TOBATheme.BatakGold;
        iconImg.raycastTarget = false;

        Button btn = root.AddComponent<Button>();
        btn.targetGraphic = face;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
        colors.pressedColor = new Color(0.8f, 0.7f, 0.5f, 1f);
        btn.colors = colors;

        btn.onClick.AddListener(() =>
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySFX("sfx_click");

            ShowExitDialog();
        });
    }

    private void ShowExitDialog()
    {
        if (screenObj == null || exitDialog != null) return;

        isPaused = true;

        // Lapisan gelap yang menahan semua sentuhan di belakangnya
        exitDialog = new GameObject("ExitDialog");
        exitDialog.transform.SetParent(screenObj.transform, false);

        RectTransform dimRt = exitDialog.AddComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;

        Image dim = exitDialog.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);
        dim.raycastTarget = true;

        // Kartu: emas, cokelat, perkamen
        GameObject card = new GameObject("DialogCard");
        card.transform.SetParent(exitDialog.transform, false);

        RectTransform cardRt = card.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.08f, 0.355f);
        cardRt.anchorMax = new Vector2(0.92f, 0.645f);
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = GetRoundedSprite();
        cardImg.type = Image.Type.Sliced;
        cardImg.color = TOBATheme.BatakGold;
        cardImg.raycastTarget = false;

        Shadow cardShadow = card.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        cardShadow.effectDistance = new Vector2(0f, -8f);

        Image brown = CreateInsetImage(
            card.transform, "DialogBorder", TOBATheme.CardBorder, 5f);
        Image parchment = CreateInsetImage(
            brown.transform, "DialogParchment", TOBATheme.CardBG, 4f);

        Transform p = parchment.transform;

        TextMeshProUGUI title = UIBuilder.CreateTextSized(
            p,
            "KELUAR DARI KUIS?",
            54,
            TOBATheme.WoodDark,
            TextAlignmentOptions.Center,
            new Vector2(860f, 90f),
            new Vector2(0f, 170f)
        ).GetComponent<TextMeshProUGUI>();
        title.fontStyle = FontStyles.Bold;
        title.enableAutoSizing = true;
        title.fontSizeMin = 30;
        title.fontSizeMax = 54;
        title.raycastTarget = false;

        TextMeshProUGUI msg = UIBuilder.CreateTextSized(
            p,
            "Progres kuis ini akan hilang dan XP tidak akan didapat.",
            38,
            TOBATheme.TextDark,
            TextAlignmentOptions.Center,
            new Vector2(820f, 170f),
            new Vector2(0f, 15f)
        ).GetComponent<TextMeshProUGUI>();
        msg.fontStyle = FontStyles.Normal;
        msg.textWrappingMode = TextWrappingModes.Normal;
        msg.enableAutoSizing = true;
        msg.fontSizeMin = 28;
        msg.fontSizeMax = 38;
        msg.raycastTarget = false;

        CreateDialogButton(
            p, "LANJUT MAIN", new Vector2(-215f, -175f),
            TOBATheme.BtnPrimary, Color.white,
            CloseExitDialog);

        CreateDialogButton(
            p, "KELUAR", new Vector2(215f, -175f),
            TOBATheme.BtnDanger, Color.white,
            ExitQuiz);
    }

    private void CreateDialogButton(
        Transform parent,
        string label,
        Vector2 pos,
        Color faceColor,
        Color textColor,
        Action onClick)
    {
        GameObject root = new GameObject("Btn_" + label);
        root.transform.SetParent(parent, false);

        RectTransform rt = root.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(410f, 115f);
        rt.anchoredPosition = pos;

        Image frame = root.AddComponent<Image>();
        frame.sprite = GetRoundedSprite();
        frame.type = Image.Type.Sliced;
        frame.color = TOBATheme.BatakGold;
        frame.raycastTarget = true;

        Shadow shadow = root.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -5f);

        Image face = CreateInsetImage(root.transform, "Face", faceColor, 5f);

        TextMeshProUGUI txt = UIBuilder.CreateTextSized(
            face.transform,
            label,
            42,
            textColor,
            TextAlignmentOptions.Center,
            new Vector2(380f, 100f),
            Vector2.zero
        ).GetComponent<TextMeshProUGUI>();
        txt.fontStyle = FontStyles.Bold;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 24;
        txt.fontSizeMax = 42;
        txt.raycastTarget = false;

        Button btn = root.AddComponent<Button>();
        btn.targetGraphic = face;

        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.95f, 0.8f, 1f);
        colors.pressedColor = new Color(0.8f, 0.7f, 0.5f, 1f);
        btn.colors = colors;

        btn.onClick.AddListener(() =>
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySFX("sfx_click");

            if (onClick != null)
                onClick();
        });
    }

    private void CloseExitDialog()
    {
        if (exitDialog != null)
            UnityEngine.Object.Destroy(exitDialog);

        exitDialog = null;
        isPaused = false;
    }

    private void ExitQuiz()
    {
        isPaused = false;

        if (ScreenManager.Instance != null)
            ScreenManager.Instance.ChangeScreen(new TriviaMenuScreen(container));
    }

    private void CreateCharacter()
    {
        int charID = PlayerPrefs.GetInt(
            "SelectedCharacterID",
            1
        );

        charID = charID == 2 ? 2 : 1;

        // =====================================================
        // UCOK 3D
        // =====================================================

        if (charID == 1)
        {
            Character3DView candidate =
                Character3DView.Create(
                    screenObj.transform,
                    "TriviaQuizUcok3D"
                );

            if (candidate != null && candidate.IsReady)
            {
                character3DView = candidate;

                RectTransform rt =
                    candidate.GetComponent<RectTransform>();

                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax =
                        new Vector2(0.5f, 0.5f);

                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(200f, 280f);
                    rt.anchoredPosition = new Vector2(356f, -797f);
                }

                candidate.PlayThinking();
                candidate.transform.SetAsLastSibling();

                Debug.Log("[TriviaQuiz] Ucok 3D berhasil ditampilkan.");
                return;
            }

            if (candidate != null)
                UnityEngine.Object.Destroy(candidate.gameObject);

            Debug.LogWarning("[TriviaQuiz] Ucok 3D gagal dimuat. Menggunakan sprite fallback.");
        }

        // =====================================================
        // BUTET 3D
        // =====================================================

        if (charID == 2)
        {
            Butet3DView candidate =
                Butet3DView.Create(
                    screenObj.transform,
                    "TriviaQuizButet3D"
                );

            if (candidate != null && candidate.IsReady)
            {
                butet3DView = candidate;

                RectTransform rt =
                    candidate.GetComponent<RectTransform>();

                if (rt != null)
                {
                    rt.anchorMin = rt.anchorMax =
                        new Vector2(0.5f, 0.5f);

                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(200f, 280f);
                    rt.anchoredPosition = new Vector2(356f, -797f);
                }

                candidate.PlayThinking();
                candidate.transform.SetAsLastSibling();

                Debug.Log("[TriviaQuiz] Butet 3D berhasil ditampilkan.");
                return;
            }

            if (candidate != null)
                UnityEngine.Object.Destroy(candidate.gameObject);

            Debug.LogWarning("[TriviaQuiz] Butet 3D gagal dimuat. Menggunakan sprite fallback.");
        }

        // =====================================================
        // FALLBACK SPRITE
        // =====================================================

        string path = charID == 2
            ? "gambar/butet_berpikir"
            : "gambar/ucok_berpikir";

        Sprite sp =
            TOBATheme.LoadSprite(path) ??
            TOBATheme.LoadSprite(
                charID == 2 ? "char_butet" : "char_ucok"
            );

        if (sp == null)
            return;

        characterGO = UIBuilder.CreateImage(
            screenObj.transform,
            "TriviaCharacter",
            sp,
            new Vector2(200f, 280f),
            new Vector2(356f, -797f)
        );

        Image image = characterGO != null
            ? characterGO.GetComponent<Image>()
            : null;

        if (image != null)
        {
            image.preserveAspect = true;
            image.raycastTarget = false;
        }
    }

    private void SetCharacterExpression(bool correct)
    {
        int charID = PlayerPrefs.GetInt(
            "SelectedCharacterID",
            1
        );

        if (charID == 1 &&
            character3DView != null &&
            character3DView.IsReady)
        {
            if (correct)
                character3DView.PlayHappy();
            else
                character3DView.PlayWrong();

            return;
        }

        if (charID == 2 &&
            butet3DView != null &&
            butet3DView.IsReady)
        {
            if (correct)
                butet3DView.PlayHappy();
            else
                butet3DView.PlayWrong();

            return;
        }

        if (characterGO == null)
            return;

        string characterName = charID == 2
            ? "butet"
            : "ucok";

        Sprite sp = TOBATheme.LoadSprite(
            "gambar/" + characterName +
            (correct ? "_senang" : "_salah")
        );

        if (sp == null)
        {
            sp = TOBATheme.LoadSprite(
                charID == 2 ? "char_butet" : "char_ucok"
            );
        }

        Image image = characterGO.GetComponent<Image>();

        if (sp != null && image != null)
            image.sprite = sp;
    }



    private void PlayThinkingCharacter()
    {
        int charID = PlayerPrefs.GetInt(
            "SelectedCharacterID",
            1
        );

        if (charID == 1 &&
            character3DView != null &&
            character3DView.IsReady)
        {
            character3DView.PlayThinking();
            return;
        }

        if (charID == 2 &&
            butet3DView != null &&
            butet3DView.IsReady)
        {
            butet3DView.PlayThinking();
            return;
        }

        if (characterGO == null)
            return;

        string characterName = charID == 2
            ? "butet"
            : "ucok";

        Sprite thinkingSprite = TOBATheme.LoadSprite(
            "gambar/" + characterName + "_berpikir"
        );

        if (thinkingSprite != null)
        {
            Image image = characterGO.GetComponent<Image>();

            if (image != null)
                image.sprite = thinkingSprite;
        }
    }

    // ───────────────── FETCH SOAL ─────────────────
    private void FetchQuiz()
    {
        if (screenObj == null)
            return;

        if (categoryData == null || categoryData.id <= 0)
        {
            SetQuestionMessage("Kategori kuis tidak ditemukan.");
            Debug.LogWarning("[Trivia] Kategori tidak valid.");
            return;
        }

        if (APIManager.Instance == null)
        {
            SetQuestionMessage("Layanan belum tersedia. Silakan coba lagi.");
            Debug.LogError("[Trivia] APIManager tidak tersedia.");
            return;
        }

        SetQuestionMessage("Memuat soal...");
        LoadingOverlay.Show(screenObj.transform, "Memuat soal Trivia...");
        APIManager.Instance.GetRequest(
            "/trivia/" + categoryData.id + "/quiz",
            response =>
            {
                if (screenObj == null)
                    return;

                LoadingOverlay.Hide(screenObj.transform);
                try
                {
                    if (string.IsNullOrWhiteSpace(response))
                        throw new System.FormatException("Response Trivia kosong.");

                    TriviaQuizResponse res = JsonUtility.FromJson<TriviaQuizResponse>(response);
                    if (res == null || string.IsNullOrWhiteSpace(res.session_id) || res.questions == null)
                        throw new System.FormatException("Session atau struktur response Trivia tidak valid.");

                    res.questions.RemoveAll(q =>
                        q == null || string.IsNullOrWhiteSpace(q.question) ||
                        q.options == null || q.options.Count != 4);
                    foreach (QuizQuestionData question in res.questions)
                    {
                        question.options.RemoveAll(option =>
                            option == null || string.IsNullOrWhiteSpace(option.option_text));
                    }
                    res.questions.RemoveAll(q => q.options == null || q.options.Count != 4);
                    if (res.questions.Count != 10)
                        throw new System.FormatException("Server harus memberikan tepat 10 soal Trivia.");

                    sessionID = res.session_id;
                    questions = res.questions;
                    correctCount = 0;

                    int answeredCount = res.answered_questions != null
                        ? res.answered_questions.Count
                        : 0;
                    if (answeredCount > questions.Count)
                        throw new System.FormatException("Jumlah jawaban session Trivia melebihi jumlah soal.");

                    for (int i = 0; i < answeredCount; i++)
                    {
                        QuizAnswerResponse savedAnswer = res.answered_questions[i];
                        if (savedAnswer == null || savedAnswer.question_id != questions[i].id)
                            throw new System.FormatException("Urutan jawaban session Trivia tidak sesuai.");
                        if (savedAnswer.is_correct)
                            correctCount++;
                    }

                    currentIndex = answeredCount;
                    if (currentIndex >= questions.Count)
                        GoToResult();
                    else
                        ShowQuestion(currentIndex);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[Trivia] Gagal membaca soal: " + ex.Message);
                    sessionID = null;
                    questions.Clear();
                    SetQuestionMessage("Soal belum tersedia atau data tidak valid.");
                }
            },
            err =>
            {
                if (screenObj == null)
                    return;

                LoadingOverlay.Hide(screenObj.transform);
                Debug.LogWarning("[Trivia] Request soal gagal: " + err);
                SetQuestionMessage("Gagal memuat soal.\nPeriksa koneksi lalu coba lagi.");
            }
        );
    }

    private void SetQuestionMessage(string message)
    {
        if (questionTxt != null)
            questionTxt.text = message;
    }

    // ───────────────── TAMPILKAN SOAL ─────────────────
    private void ShowQuestion(int index)
    {
        if (screenObj == null ||
            questions == null ||
            optionsContainer == null ||
            index < 0 ||
            index >= questions.Count)
            return;

        QuizQuestionData q = questions[index];

        if (q == null || q.options == null || q.options.Count == 0)
        {
            SetQuestionMessage("Pilihan jawaban belum tersedia.");
            return;
        }

        isAnswered = false;
        currentIndex = index;

        if (feedbackPanel != null)
        {
            UnityEngine.Object.Destroy(feedbackPanel);
            feedbackPanel = null;
        }

        if (progressTxt != null)
            progressTxt.text =
                "SOAL " + (index + 1) + " / " + questions.Count;

        SetProgressFill(index + 1, questions.Count);

        if (questionTxt != null)
            questionTxt.text = q.question ?? "Pertanyaan tidak tersedia.";

        // FIX: hapus tombol soal sebelumnya (bukan feedbackPanel)
        foreach (Transform child in optionsContainer.transform)
            UnityEngine.Object.Destroy(child.gameObject);

        // Kembalikan karakter ke animasi Thinking.
        PlayThinkingCharacter();

        int count = Mathf.Min(q.options.Count, 4);
        string[] labels = { "A", "B", "C", "D" };

        RectTransform containerRt =
            optionsContainer.GetComponent<RectTransform>();

        float containerHeight = containerRt.rect.height;
        float spacing = Mathf.Min(190f, containerHeight / Mathf.Max(1, count));
        float startY = ((count - 1) * spacing) / 2f;

        for (int i = 0; i < count; i++)
        {
            QuizOptionData opt = q.options[i];
            if (opt == null) continue;

            int captured = i;

            CreateOptionButton(
                opt,
                labels[i],
                startY - i * spacing,
                () =>
                {
                    if (!isAnswered)
                        OnAnswerSelected(opt, captured, q);
                }
            );
        }

        if (timerCoroutine != null && ScreenManager.Instance != null)
            ScreenManager.Instance.StopCoroutine(timerCoroutine);

        timeRemaining = timeLimit;

        if (ScreenManager.Instance != null)
            timerCoroutine =
                ScreenManager.Instance.StartCoroutine(RunTimer());
    }

    // ───────────────── TOMBOL JAWABAN ─────────────────
    private void CreateOptionButton(
        QuizOptionData opt,
        string label,
        float yPos,
        Action onClick)
    {
        // Root = bingkai emas
        GameObject option = new GameObject("Option_" + label);
        option.transform.SetParent(optionsContainer.transform, false);

        RectTransform rt = option.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(980f, 150f);
        rt.anchoredPosition = new Vector2(0f, yPos);

        Image frame = option.AddComponent<Image>();
        frame.sprite = GetRoundedSprite();
        frame.type = Image.Type.Sliced;
        frame.color = TOBATheme.BatakGold;
        frame.raycastTarget = true;

        Shadow shadow = option.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -6f);

        // Face = permukaan krem (warna berubah saat benar/salah)
        Image face = CreateInsetImage(
            option.transform, "Face", TOBATheme.OptionNormal, 4f);

        // Lencana huruf (lingkaran cokelat bingkai emas)
        GameObject badge = new GameObject("LetterBadge");
        badge.transform.SetParent(face.transform, false);

        RectTransform badgeRt = badge.AddComponent<RectTransform>();
        badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(0f, 0.5f);
        badgeRt.pivot = new Vector2(0f, 0.5f);
        badgeRt.sizeDelta = new Vector2(92f, 92f);
        badgeRt.anchoredPosition = new Vector2(16f, 0f);

        Image badgeImg = badge.AddComponent<Image>();
        badgeImg.sprite = GetCircleSprite();
        badgeImg.type = Image.Type.Simple;
        badgeImg.color = TOBATheme.WoodMedium;
        badgeImg.raycastTarget = false;

        Outline badgeOutline = badge.AddComponent<Outline>();
        badgeOutline.effectColor = TOBATheme.BatakGold;
        badgeOutline.effectDistance = new Vector2(3f, 3f);

        GameObject letterObj = UIBuilder.CreateTextSized(
            badge.transform,
            label,
            42,
            TOBATheme.BatakGold,
            TextAlignmentOptions.Center,
            new Vector2(92f, 92f),
            Vector2.zero
        );

        TextMeshProUGUI letter = letterObj.GetComponent<TextMeshProUGUI>();
        letter.fontStyle = FontStyles.Bold;
        letter.raycastTarget = false;

        // Teks jawaban
        GameObject optionTextObj = UIBuilder.CreateTextSized(
            face.transform,
            opt.option_text ?? "",
            34,
            TOBATheme.TextDark,
            TextAlignmentOptions.Left,
            new Vector2(760f, 126f),
            new Vector2(70f, 0f)
        );
        optionTextObj.name = "OptionText";

        TextMeshProUGUI optionText =
            optionTextObj.GetComponent<TextMeshProUGUI>();
        optionText.fontStyle = FontStyles.Bold;
        optionText.textWrappingMode = TextWrappingModes.Normal;
        optionText.overflowMode = TextOverflowModes.Ellipsis;
        optionText.enableAutoSizing = true;
        optionText.fontSizeMin = 30;
        optionText.fontSizeMax = 42;
        optionText.margin = new Vector4(8, 5, 8, 5);
        optionText.raycastTarget = false;

        Button button = option.AddComponent<Button>();
        button.targetGraphic = face;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.72f, 1f);
        colors.pressedColor = new Color(0.88f, 0.76f, 0.52f, 1f);
        colors.disabledColor = Color.white;
        button.colors = colors;

        button.onClick.AddListener(() =>
        {
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySFX("sfx_click");

            if (onClick != null)
                onClick();
        });
    }

    // ───────────────── JAWAB ─────────────────
    private void OnAnswerSelected(
        QuizOptionData selected,
        int selectedIndex,
        QuizQuestionData question)
    {
        if (screenObj == null || isAnswered || selected == null || question == null)
            return;
        SubmitAnswerToServer(question, selected.id, selectedIndex);
    }

    private void SubmitAnswerToServer(
        QuizQuestionData question,
        int selectedOptionID,
        int selectedIndex)
    {
        if (screenObj == null || isAnswered || question == null)
            return;

        if (string.IsNullOrWhiteSpace(sessionID) || APIManager.Instance == null)
        {
            NetworkManager.Instance?.ShowToast("Session Trivia tidak tersedia. Muat ulang kuis.", true);
            return;
        }

        isAnswered = true;
        if (timerCoroutine != null && ScreenManager.Instance != null)
        {
            ScreenManager.Instance.StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }

        TriviaAnswerRequest request = new TriviaAnswerRequest
        {
            session_id = sessionID,
            category_id = categoryData.id,
            question_id = question.id,
            selected_option_id = selectedOptionID
        };

        APIManager.Instance.PostRequest(
            "/trivia/answer",
            JsonUtility.ToJson(request),
            response =>
            {
                if (screenObj == null)
                    return;
                try
                {
                    QuizAnswerResponse answer = JsonUtility.FromJson<QuizAnswerResponse>(response);
                    if (answer == null || answer.question_id != question.id || answer.correct_option_id <= 0)
                        throw new System.FormatException("Response validasi jawaban Trivia tidak sesuai.");

                    if (answer.is_correct)
                        correctCount++;

                    // Mainkan animasi sesuai hasil validasi server.
                    SetCharacterExpression(answer.is_correct);

                    HighlightOptions(
                        question,
                        selectedIndex,
                        answer.correct_option_id
                    );
                    SetCharacterExpression(answer.is_correct);
                    if (ScreenManager.Instance != null)
                    {
                        feedbackCoroutine = ScreenManager.Instance.StartCoroutine(
                            ShowFeedbackThenNext(answer.is_correct, answer.explanation ?? string.Empty));
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[Trivia] Gagal membaca validasi jawaban: " + ex.Message);
                    isAnswered = false;
                    timeRemaining = 5f;
                    if (ScreenManager.Instance != null)
                        timerCoroutine = ScreenManager.Instance.StartCoroutine(RunTimer());
                    NetworkManager.Instance?.ShowToast("Jawaban belum dapat diverifikasi. Coba pilih lagi.", true);
                }
            },
            error =>
            {
                if (screenObj == null)
                    return;
                isAnswered = false;
                timeRemaining = 5f;
                if (ScreenManager.Instance != null)
                    timerCoroutine = ScreenManager.Instance.StartCoroutine(RunTimer());
                NetworkManager.Instance?.ShowToast("Jawaban belum tersimpan. Periksa koneksi lalu pilih lagi.", true);
                Debug.LogWarning("[Trivia] Submit jawaban gagal: " + error);
            }
        );
    }


    private void HighlightOptions(
        QuizQuestionData question,
        int selectedIndex,
        int correctOptionID)
    {
        if (optionsContainer == null || question == null || question.options == null)
            return;

        for (int i = 0; i < optionsContainer.transform.childCount; i++)
        {
            Transform child = optionsContainer.transform.GetChild(i);
            if (i >= question.options.Count || question.options[i] == null)
                continue;

            Transform faceTr = child.Find("Face");
            Image face = faceTr != null ? faceTr.GetComponent<Image>() : null;
            Button btn = child.GetComponent<Button>();
            Transform textTr = faceTr != null ? faceTr.Find("OptionText") : null;
            TextMeshProUGUI txt = textTr != null ? textTr.GetComponent<TextMeshProUGUI>() : null;

            if (face != null)
            {
                if (question.options[i].id == correctOptionID)
                {
                    face.color = TOBATheme.OptionCorrect;
                    if (txt != null) txt.color = Color.white;
                }
                else if (i == selectedIndex)
                {
                    face.color = TOBATheme.OptionWrong;
                    if (txt != null) txt.color = Color.white;
                }
                else
                {
                    face.color = new Color(TOBATheme.CardBG.r, TOBATheme.CardBG.g, TOBATheme.CardBG.b, 0.6f);
                }
            }
            if (btn != null) btn.interactable = false;
        }
    }

    // ───────────────── FEEDBACK ─────────────────
    private IEnumerator ShowFeedbackThenNext(
        bool isCorrect,
        string explanation)
    {
        if (screenObj == null) yield break;

        feedbackPanel = CreateAnchoredPanel(
            "FeedbackPanel",
            new Vector2(0.05f, 0.025f),
            new Vector2(0.95f, 0.18f),
            isCorrect ? TOBATheme.Success : TOBATheme.Error
        );

        Outline outline = feedbackPanel.AddComponent<Outline>();
        outline.effectColor = TOBATheme.BatakGold;
        outline.effectDistance = new Vector2(3f, 3f);

        Shadow shadow = feedbackPanel.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -5f);

        TextMeshProUGUI resultTxt = UIBuilder.CreateTextSized(
            feedbackPanel.transform,
            isCorrect ? "BENAR!" : "SALAH!",
            46,
            Color.white,
            TextAlignmentOptions.Center,
            new Vector2(880f, 60f),
            new Vector2(0f, 100f)
        ).GetComponent<TextMeshProUGUI>();

        resultTxt.fontStyle = FontStyles.Bold;
        resultTxt.raycastTarget = false;

        TextMeshProUGUI expTxt = UIBuilder.CreateTextSized(
            feedbackPanel.transform,
            string.IsNullOrEmpty(explanation)
                ? "Lanjut ke soal berikutnya."
                : explanation,
            30,
            Color.white,
            TextAlignmentOptions.Center,
            new Vector2(880f, 190f),
            new Vector2(0f, -35f)
        ).GetComponent<TextMeshProUGUI>();

        expTxt.fontStyle = FontStyles.Normal;
        expTxt.textWrappingMode = TextWrappingModes.Normal;
        expTxt.overflowMode = TextOverflowModes.Ellipsis;
        expTxt.enableAutoSizing = true;
        expTxt.fontSizeMin = 20;
        expTxt.fontSizeMax = 30;
        expTxt.margin = new Vector4(10, 5, 10, 5);
        expTxt.raycastTarget = false;

        float waited = 0f;
        while (waited < 2.5f)
        {
            if (screenObj == null) yield break;
            if (!isPaused) waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (screenObj == null) yield break;

        if (feedbackPanel != null)
            UnityEngine.Object.Destroy(feedbackPanel);

        feedbackPanel = null;

        int next = currentIndex + 1;

        if (next < questions.Count)
            ShowQuestion(next);
        else
            GoToResult();
    }

    // ───────────────── TIMER ─────────────────
    private IEnumerator RunTimer()
    {
        while (timeRemaining > 0f && !isAnswered)
        {
            if (timerTxt != null)
            {
                timerTxt.text = Mathf.CeilToInt(timeRemaining).ToString();
                timerTxt.color = timeRemaining <= 5f ? TOBATheme.Error : TOBATheme.BatakGold;
            }
            if (!isPaused) timeRemaining -= Time.deltaTime;
            yield return null;
        }

        timerCoroutine = null;
        if (!isAnswered && screenObj != null && questions != null && currentIndex >= 0 && currentIndex < questions.Count)
        {
            QuizQuestionData question = questions[currentIndex];
            if (question != null)
                SubmitAnswerToServer(question, 0, -1);
            else
                GoToResult();
        }
    }

    private void GoToResult()
    {
        if (screenObj == null || ScreenManager.Instance == null)
            return;

        ScreenManager.Instance.ChangeScreen(
            new TriviaResultScreen(
                container,
                categoryData,
                correctCount,
                questions.Count,
                sessionID
            )
        );
    }

    public override void Hide()
    {
        if (ScreenManager.Instance != null)
        {
            if (timerCoroutine != null)
                ScreenManager.Instance.StopCoroutine(timerCoroutine);

            if (feedbackCoroutine != null)
                ScreenManager.Instance.StopCoroutine(feedbackCoroutine);
        }

        timerCoroutine = null;
        feedbackCoroutine = null;

        base.Hide();
    }
}
