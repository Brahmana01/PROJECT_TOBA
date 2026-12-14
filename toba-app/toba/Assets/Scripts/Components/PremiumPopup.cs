using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public static class PremiumPopup
{
    public static GameObject Show(
        Transform parent,
        bool isPremium,
        Action onClose)
    {
        GameObject overlay =
            new GameObject("PremiumPopup");

        overlay.transform.SetParent(
            parent, false
        );

        RectTransform overlayRT =
            overlay.AddComponent<RectTransform>();

        overlayRT.anchorMin = Vector2.zero;
        overlayRT.anchorMax = Vector2.one;
        overlayRT.offsetMin = Vector2.zero;
        overlayRT.offsetMax = Vector2.zero;

        Image overlayImage =
            overlay.AddComponent<Image>();

        overlayImage.color =
            new Color(0f, 0f, 0f, 0.8f);

        overlay.transform.SetAsLastSibling();

        GameObject panel =
            new GameObject("PremiumPanel");

        panel.transform.SetParent(
            overlay.transform, false
        );

        RectTransform panelRT =
            panel.AddComponent<RectTransform>();

        panelRT.anchorMin =
            new Vector2(0.08f, 0.25f);

        panelRT.anchorMax =
            new Vector2(0.92f, 0.75f);

        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;

        Image panelImage =
            panel.AddComponent<Image>();

        panelImage.color =
            new Color32(54, 34, 22, 255);

        CreateText(
            panel.transform,
            "Title",
            "TOBA PREMIUM",
            48f,
            new Vector2(0.05f, 0.78f),
            new Vector2(0.95f, 0.96f),
            new Color32(212, 175, 55, 255)
        );

        string description = isPremium
            ? "Premium Aktif\n\n"
            + "Akun Anda sudah bebas iklan."
            : "TOBA Premium\n\n"
            + "Fitur bermain tanpa iklan.\n\n"
            + "Pengajuan melalui admin oleh "
            + "orang tua atau wali.\n\n"
            + "WhatsApp admin: +62 812-8016-3853";

        CreateText(
            panel.transform,
            "Description",
            description,
            32f,
            new Vector2(0.08f, 0.36f),
            new Vector2(0.92f, 0.78f),
            Color.white
        );

        CreateButton(
            panel.transform,
            "CloseButton",
            "Tutup",
            new Vector2(0.15f, 0.06f),
            new Vector2(0.85f, 0.20f),
            () =>
            {
                UnityEngine.Object.Destroy(overlay);
                onClose?.Invoke();
            }
        );
        
        if (!isPremium)
        {
            CreateButton(
                panel.transform,
                "RequestPremium",
                "Ajukan Premium",
                new Vector2(0.15f, 0.22f),
                new Vector2(0.85f, 0.34f),
                () =>
                {
                    int playerId = PlayerPrefs.GetInt("PlayerID", 0);
                    if (playerId <= 0)
                    {
                        NetworkManager.Instance?.ShowToast("Silakan login terlebih dahulu.", true);
                        return;
                    }
                    string message = "Halo Admin TOBA, saya orang tua/wali ingin mengajukan Premium.\nPlayer ID: " + playerId;
                    Application.OpenURL("https://wa.me/6281280163853?text=" + UnityEngine.Networking.UnityWebRequest.EscapeURL(message));
                }
            );
        }

        return overlay;
    }

    private static void CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        Vector2 min,
        Vector2 max,
        Color color)
    {
        GameObject obj = new GameObject(name);

        obj.transform.SetParent(parent, false);

        RectTransform rt =
            obj.AddComponent<RectTransform>();

        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI txt =
            obj.AddComponent<TextMeshProUGUI>();

        txt.text = value;
        txt.color = color;
        txt.fontSize = fontSize;

        txt.enableAutoSizing = true;
        txt.fontSizeMin = 18f;
        txt.fontSizeMax = fontSize;

        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
    }

    private static void CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 min,
        Vector2 max,
        Action action)
    {
        GameObject obj = new GameObject(name);

        obj.transform.SetParent(parent, false);

        RectTransform rt =
            obj.AddComponent<RectTransform>();

        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = obj.AddComponent<Image>();

        img.color =
            new Color32(212, 175, 55, 255);

        Button btn = obj.AddComponent<Button>();

        btn.targetGraphic = img;

        btn.onClick.AddListener(
            () => action?.Invoke()
        );

        CreateText(
            obj.transform,
            "Label",
            label,
            36f,
            Vector2.zero,
            Vector2.one,
            new Color32(44, 24, 16, 255)
        );
    }
}
