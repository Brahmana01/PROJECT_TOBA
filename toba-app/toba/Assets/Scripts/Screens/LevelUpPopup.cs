using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public static class LevelUpPopup
{
    private static string PendingLevelKey => "TOBA_PENDING_LEVEL_UP_" + PlayerPrefs.GetInt("PlayerID", 0);

    private static string PendingTitleKey => "TOBA_PENDING_LEVEL_TITLE_" + PlayerPrefs.GetInt("PlayerID", 0);

    private static bool isShowing;

    private static Sprite glowSprite;
    private static Sprite raySprite;

    // =====================================================
    // CHARACTER SNAPSHOT FOR 2D BUTET
    // =====================================================

    private sealed class VisualSnapshot
    {
        public Transform parent;
        public RectTransform rect;

        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 sizeDelta;
        public Vector2 anchoredPosition;

        public Vector3 localScale;
        public Vector3 localEulerAngles;

        public Image image;
        public bool imageRaycastTarget;
    }

    // =====================================================
    // QUEUE LEVEL UP
    // =====================================================

    public static void QueueForHome(
        int newLevel,
        string newTitle)
    {
        if (newLevel <= 0 || PlayerPrefs.GetInt("PlayerID", 0) <= 0)
            return;

        int pendingLevel =
            PlayerPrefs.GetInt(PendingLevelKey, 0);

        if (newLevel >= pendingLevel)
        {
            PlayerPrefs.SetInt(
                PendingLevelKey,
                newLevel
            );

            PlayerPrefs.SetString(
                PendingTitleKey,
                newTitle ?? ""
            );

            PlayerPrefs.Save();
        }
    }

    // Kompatibilitas dengan pemanggilan lama.
    // Tidak menampilkan popup pada layar hasil.
    public static void Show(
        Transform parent,
        int newLevel,
        string newTitle)
    {
        QueueForHome(newLevel, newTitle);
    }

    // =====================================================
    // SHOW ONLY ON HOME
    // =====================================================

    public static void ShowPendingOnHome(
        Transform homeParent,
        Character3DView homeCharacter3D,
        Butet3DView homeButet3D,
        Transform homeCharacterVisual)
    {
        if (homeParent == null ||
            ScreenManager.Instance == null ||
            isShowing)
        {
            return;
        }

        int level = PlayerPrefs.GetInt(
            PendingLevelKey,
            0
        );

        if (level <= 0)
            return;

        string title = PlayerPrefs.GetString(
            PendingTitleKey,
            ""
        );

        isShowing = true;

        ScreenManager.Instance.StartCoroutine(
            ShowCoroutine(
                homeParent,
                level,
                title,
                homeCharacter3D,
                homeButet3D,
                homeCharacterVisual
            )
        );
    }

    // Kompatibilitas untuk pemanggil lama.
    public static void ShowPendingOnHome(
        Transform homeParent,
        Character3DView homeCharacter3D,
        Transform homeCharacterVisual)
    {
        ShowPendingOnHome(
            homeParent,
            homeCharacter3D,
            null,
            homeCharacterVisual
        );
    }

    // =====================================================
    // MAIN POPUP
    // =====================================================

    private static IEnumerator ShowCoroutine(
        Transform homeParent,
        int newLevel,
        string newTitle,
        Character3DView homeCharacter3D,
        Butet3DView homeButet3D,
        Transform homeCharacterVisual)
    {
        if (homeParent == null)
        {
            isShowing = false;
            yield break;
        }

        // =================================================
        // FULL SCREEN OVERLAY
        // =================================================

        GameObject overlay = new GameObject(
            "LevelUpOverlay",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );

        overlay.transform.SetParent(
            homeParent,
            false
        );

        RectTransform overlayRect =
            overlay.GetComponent<RectTransform>();

        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image overlayImage =
            overlay.GetComponent<Image>();

        overlayImage.color = new Color(
            0.008f,
            0.018f,
            0.012f,
            0.94f
        );

        overlayImage.raycastTarget = true;

        Button dismissButton =
            overlay.GetComponent<Button>();

        dismissButton.targetGraphic = overlayImage;
        dismissButton.transition =
            Selectable.Transition.None;

        // Antrean dihapus setelah popup berhasil dibuat.
        PlayerPrefs.DeleteKey(PendingLevelKey);
        PlayerPrefs.DeleteKey(PendingTitleKey);
        PlayerPrefs.Save();

        // =================================================
        // GLOW
        // =================================================

        GameObject glow = CreateImage(
            overlay.transform,
            "LevelUpGlow",
            GetGlowSprite(),
            new Vector2(760f, 760f),
            new Vector2(0f, -65f),
            new Color(1f, 0.66f, 0.16f, 0.55f)
        );

        // =================================================
        // ROTATING GOLDEN RAYS
        // =================================================

        GameObject rays = CreateImage(
            overlay.transform,
            "LevelUpRotatingRays",
            GetRaySprite(),
            new Vector2(880f, 880f),
            new Vector2(0f, -65f),
            new Color(1f, 0.78f, 0.30f, 0.82f)
        );

        // =================================================
        // CHARACTER
        // =================================================

        bool useUcok3D =
            homeCharacter3D != null &&
            homeCharacter3D.IsReady;

        bool useButet3D =
            homeButet3D != null &&
            homeButet3D.IsReady;

        VisualSnapshot snapshot = null;

        if (useUcok3D)
        {
            homeCharacter3D.MoveTo(
                overlay.transform,
                new Vector2(360f, 470f),
                new Vector2(0f, -65f)
            );

            homeCharacter3D.PlayLevelUp();
        }
        else if (useButet3D)
        {
            homeButet3D.MoveTo(
                overlay.transform,
                new Vector2(360f, 470f),
                new Vector2(0f, -65f)
            );

            homeButet3D.PlayLevelUp();
        }
        else if (homeCharacterVisual != null)
        {
            // Sprite hanya dipakai sebagai fallback jika prefab 3D gagal.
            snapshot = MoveVisualToOverlay(
                homeCharacterVisual,
                overlay.transform,
                new Vector2(360f, 470f),
                new Vector2(0f, -65f)
            );

            if (snapshot != null &&
                ScreenManager.Instance != null)
            {
                ScreenManager.Instance.StartCoroutine(
                    PulseSprite(
                        homeCharacterVisual,
                        overlay.transform
                    )
                );
            }
        }

        // =================================================
        // TITLE
        // =================================================

        CreateLabel(
            overlay.transform,
            "LevelUpTitle",
            "LEVEL NAIK!",
            68,
            TOBATheme.BatakGold,
            new Vector2(900f, 110f),
            new Vector2(0f, 440f)
        );

        CreateLabel(
            overlay.transform,
            "LevelUpSubtitle",
            "SELAMAT! KAMU MENCAPAI",
            29,
            TOBATheme.TextLight,
            new Vector2(850f, 65f),
            new Vector2(0f, 360f)
        );

        CreateLabel(
            overlay.transform,
            "LevelUpNumber",
            "LEVEL " + newLevel,
            55,
            TOBATheme.BatakGold,
            new Vector2(850f, 90f),
            new Vector2(0f, -350f)
        );

        if (!string.IsNullOrWhiteSpace(newTitle))
        {
            CreateLabel(
                overlay.transform,
                "NewTitle",
                newTitle,
                32,
                TOBATheme.TextLight,
                new Vector2(850f, 60f),
                new Vector2(0f, -415f)
            );
        }

        CreateLabel(
            overlay.transform,
            "DismissInstruction",
            "KETUK DI MANA SAJA UNTUK MENUTUP",
            25,
            TOBATheme.TextLight,
            new Vector2(900f, 55f),
            new Vector2(0f, -500f)
        );

        overlay.transform.SetAsLastSibling();

        // =================================================
        // SOUND AND HAPTIC
        // =================================================

        SoundManager.Instance?.PlaySFX("sfx_levelup");

        HapticManager.Instance?.Vibrate(
            HapticType.Success
        );

        // =================================================
        // VISUAL EFFECT COROUTINES
        // =================================================

        if (ScreenManager.Instance != null)
        {
            ScreenManager.Instance.StartCoroutine(
                RotateRays(rays.transform)
            );

            ScreenManager.Instance.StartCoroutine(
                PulseGlow(glow.transform)
            );
        }

        // =================================================
        // TAP ANYWHERE TO CLOSE
        // =================================================

        bool closed = false;

        dismissButton.onClick.AddListener(() =>
        {
            if (closed)
                return;

            closed = true;

            if (useUcok3D && homeCharacter3D != null)
            {
                homeCharacter3D.RestoreParent();
                homeCharacter3D.PlayIdle();
            }
            else if (useButet3D && homeButet3D != null)
            {
                homeButet3D.RestoreParent();
                homeButet3D.PlayIdle();
            }
            else if (homeCharacterVisual != null)
            {
                RestoreVisual(
                    homeCharacterVisual,
                    snapshot
                );
            }

            UnityEngine.Object.Destroy(overlay);
        });

        while (overlay != null)
            yield return null;

        isShowing = false;
    }

    // =====================================================
    // MOVE 2D CHARACTER
    // =====================================================

    private static VisualSnapshot MoveVisualToOverlay(
        Transform visual,
        Transform overlay,
        Vector2 size,
        Vector2 position)
    {
        if (visual == null || overlay == null)
            return null;

        VisualSnapshot snapshot =
            new VisualSnapshot();

        snapshot.parent = visual.parent;
        snapshot.rect =
            visual.GetComponent<RectTransform>();

        snapshot.localScale = visual.localScale;
        snapshot.localEulerAngles =
            visual.localEulerAngles;

        snapshot.image = visual.GetComponent<Image>();

        if (snapshot.image != null)
        {
            snapshot.imageRaycastTarget =
                snapshot.image.raycastTarget;

            snapshot.image.raycastTarget = false;
        }

        if (snapshot.rect != null)
        {
            snapshot.anchorMin = snapshot.rect.anchorMin;
            snapshot.anchorMax = snapshot.rect.anchorMax;
            snapshot.pivot = snapshot.rect.pivot;
            snapshot.sizeDelta = snapshot.rect.sizeDelta;
            snapshot.anchoredPosition =
                snapshot.rect.anchoredPosition;
        }

        visual.SetParent(overlay, false);

        if (snapshot.rect != null)
        {
            snapshot.rect.anchorMin =
                snapshot.rect.anchorMax =
                new Vector2(0.5f, 0.5f);

            snapshot.rect.pivot =
                new Vector2(0.5f, 0.5f);

            snapshot.rect.sizeDelta = size;
            snapshot.rect.anchoredPosition = position;
        }

        visual.localScale = Vector3.one;
        visual.localEulerAngles = Vector3.zero;

        return snapshot;
    }

    // =====================================================
    // RESTORE 2D CHARACTER
    // =====================================================

    private static void RestoreVisual(
        Transform visual,
        VisualSnapshot snapshot)
    {
        if (visual == null ||
            snapshot == null ||
            snapshot.parent == null)
            return;

        visual.SetParent(snapshot.parent, false);

        if (snapshot.rect != null)
        {
            snapshot.rect.anchorMin = snapshot.anchorMin;
            snapshot.rect.anchorMax = snapshot.anchorMax;
            snapshot.rect.pivot = snapshot.pivot;
            snapshot.rect.sizeDelta = snapshot.sizeDelta;

            snapshot.rect.anchoredPosition =
                snapshot.anchoredPosition;
        }

        visual.localScale = snapshot.localScale;
        visual.localEulerAngles =
            snapshot.localEulerAngles;

        if (snapshot.image != null)
        {
            snapshot.image.raycastTarget =
                snapshot.imageRaycastTarget;
        }
    }

    // =====================================================
    // IMAGE HELPER
    // =====================================================

    private static GameObject CreateImage(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 size,
        Vector2 position,
        Color color)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        obj.transform.SetParent(parent, false);

        RectTransform rt =
            obj.GetComponent<RectTransform>();

        rt.anchorMin = rt.anchorMax =
            new Vector2(0.5f, 0.5f);

        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;

        Image image = obj.GetComponent<Image>();

        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return obj;
    }

    // =====================================================
    // TEXT HELPER
    // =====================================================

    private static GameObject CreateLabel(
        Transform parent,
        string name,
        string value,
        int fontSize,
        Color color,
        Vector2 size,
        Vector2 position)
    {
        GameObject obj = UIBuilder.CreateTextSized(
            parent,
            value,
            fontSize,
            color,
            TextAlignmentOptions.Center,
            size,
            position
        );

        obj.name = name;

        TextMeshProUGUI tmp =
            obj.GetComponent<TextMeshProUGUI>();

        if (tmp != null)
        {
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = fontSize * 0.7f;
            tmp.fontSizeMax = fontSize;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            tmp.margin = Vector4.zero;
        }

        return obj;
    }

    // =====================================================
    // GLOW SPRITE
    // =====================================================

    private static Sprite GetGlowSprite()
    {
        if (glowSprite != null)
            return glowSprite;

        const int size = 256;

        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx =
                    (x + 0.5f - size * 0.5f) /
                    (size * 0.5f);

                float dy =
                    (y + 0.5f - size * 0.5f) /
                    (size * 0.5f);

                float radius = Mathf.Sqrt(
                    dx * dx + dy * dy
                );

                float alpha = Mathf.Pow(
                    Mathf.Clamp01(1f - radius),
                    2.2f
                );

                texture.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        glowSprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );

        return glowSprite;
    }

    // =====================================================
    // ROTATING RAY SPRITE
    // =====================================================

    private static Sprite GetRaySprite()
    {
        if (raySprite != null)
            return raySprite;

        const int size = 256;
        const int rayCount = 16;

        float rayStep = 360f / rayCount;

        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx =
                    (x + 0.5f - size * 0.5f) /
                    (size * 0.5f);

                float dy =
                    (y + 0.5f - size * 0.5f) /
                    (size * 0.5f);

                float radius = Mathf.Sqrt(
                    dx * dx + dy * dy
                );

                if (radius > 1f)
                {
                    texture.SetPixel(
                        x,
                        y,
                        Color.clear
                    );

                    continue;
                }

                float angle =
                    Mathf.Atan2(dy, dx) *
                    Mathf.Rad2Deg;

                float nearestAngle =
                    Mathf.Round(angle / rayStep) *
                    rayStep;

                float delta = Mathf.Abs(
                    Mathf.DeltaAngle(
                        angle,
                        nearestAngle
                    )
                );

                float ray = 1f - Mathf.SmoothStep(
                    3f,
                    10f,
                    delta
                );

                float innerFade = Mathf.SmoothStep(
                    0.05f,
                    0.20f,
                    radius
                );

                float outerFade = 1f - Mathf.SmoothStep(
                    0.75f,
                    1f,
                    radius
                );

                float alpha =
                    ray *
                    innerFade *
                    outerFade *
                    0.85f;

                texture.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        raySprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );

        return raySprite;
    }

    // =====================================================
    // ROTATE RAYS
    // =====================================================

    private static IEnumerator RotateRays(
        Transform target)
    {
        while (target != null)
        {
            target.Rotate(
                0f,
                0f,
                -22f * Time.unscaledDeltaTime
            );

            yield return null;
        }
    }

    // =====================================================
    // PULSE GLOW
    // =====================================================

    private static IEnumerator PulseGlow(
        Transform target)
    {
        while (target != null)
        {
            float scale =
                1f +
                Mathf.Sin(Time.unscaledTime * 2.2f) *
                0.045f;

            target.localScale =
                Vector3.one * scale;

            yield return null;
        }
    }

    // =====================================================
    // BUTET 2D PULSE
    // =====================================================

    private static IEnumerator PulseSprite(
        Transform target,
        Transform popupParent)
    {
        if (target == null)
            yield break;

        Vector3 baseScale = target.localScale;
        float elapsed = 0f;

        while (target != null &&
               target.parent == popupParent)
        {
            elapsed += Time.unscaledDeltaTime;

            float scale =
                1f +
                Mathf.Sin(elapsed * 3f) *
                0.035f;

            target.localScale =
                baseScale * scale;

            yield return null;
        }
    }
}
