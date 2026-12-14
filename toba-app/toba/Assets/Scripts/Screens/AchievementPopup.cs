using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System;

public static class AchievementPopup
{
    // Fetch durable unclaimed rewards, not just newly-unlocked records.
    public static void ShowPending(Transform parent, Action onClaimed = null)
    {
        if (parent == null || APIManager.Instance == null) return;
        int playerId = PlayerPrefs.GetInt("PlayerID", 0);
        string token = PlayerPrefs.GetString("UserToken", "");
        if (playerId <= 0 || string.IsNullOrEmpty(token)) return;
        Action fetch = () =>
        {
            if (parent == null || token != PlayerPrefs.GetString("UserToken", "")) return;
            APIManager.Instance.GetRequest("/player/" + playerId + "/achievements", response =>
            {
                if (parent == null || token != PlayerPrefs.GetString("UserToken", "") ||
                    parent.Find("AchievementOverlay") != null) return;
                AchievementResponse rows = null;
                try { rows = JsonUtility.FromJson<AchievementResponse>(response); }
                catch (Exception) { }
                if (rows?.achievements == null) return;
                foreach (PlayerAchievementData entry in rows.achievements)
                {
                    if (entry == null || entry.claimed || entry.achievement == null) continue;
                    Show(parent, entry.achievement, onClaimed ?? (() => ShowPending(parent)));
                    break;
                }
            }, error => Debug.LogWarning("[Achievement] " + error));
        };
        APIManager.Instance.GetRequest("/check-achievements/" + playerId, _ => fetch(),
            error => fetch());
    }

    public static void Show(Transform parent, AchievementData achievement, Action onClaimed = null)
    {
        if (parent == null || achievement == null || parent.Find("AchievementOverlay") != null) return;
        if (ScreenManager.Instance != null)
            ScreenManager.Instance.StartCoroutine(ShowCoroutine(parent, achievement, onClaimed));
    }

    static IEnumerator ShowCoroutine(Transform parent, AchievementData achievement, Action onClaimed)
    {
        if (parent == null) yield break;
        // Overlay gelap
        GameObject overlay = new GameObject("AchievementOverlay");
        overlay.transform.SetParent(parent, false);
        RectTransform rtO = overlay.AddComponent<RectTransform>();
        rtO.anchorMin = Vector2.zero;
        rtO.anchorMax = Vector2.one;
        rtO.offsetMin = rtO.offsetMax = Vector2.zero;
        overlay.AddComponent<Image>().color = new Color(0, 0, 0, 0.75f);

        // Card achievement
        GameObject card = UIBuilder.CreatePanelSized(overlay.transform,
            "AchCard", TOBATheme.WoodDark, new Vector2(860, 600), Vector2.zero);
        card.transform.localScale = Vector3.zero;

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = TOBATheme.BatakGold;
        outline.effectDistance = new Vector2(5, 5);

        // Header banner
        GameObject banner = UIBuilder.CreatePanelSized(card.transform,
            "Banner", TOBATheme.BatakGold, new Vector2(860, 100), new Vector2(0, 240f));

        UIBuilder.CreateTextSized(banner.transform,
            "<color=#D6A84B><sprite name=\"leaderboard\" tint=1></color> ACHIEVEMENT DIBUKA!", 38, TOBATheme.WoodDark, TextAlignmentOptions.Center,
            new Vector2(820, 80), Vector2.zero);

        // Icon achievement
        UIBuilder.CreateTextSized(card.transform,
            string.IsNullOrEmpty(achievement.icon) ? "<color=#D6A84B><sprite name=\"star\" tint=1></color>" : achievement.icon,
            100, TOBATheme.BatakGold, TextAlignmentOptions.Center,
            new Vector2(200, 140), new Vector2(0, 100f));

        // Nama achievement
        UIBuilder.CreateTextSized(card.transform,
            achievement.name, 48, Color.white, TextAlignmentOptions.Center,
            new Vector2(800, 70), new Vector2(0, -20f));

        // Deskripsi
        TextMeshProUGUI descTmp = UIBuilder.CreateTextSized(card.transform,
            achievement.description, 32, TOBATheme.TextLight, TextAlignmentOptions.Center,
            new Vector2(780, 70), new Vector2(0, -90f))
            .GetComponent<TextMeshProUGUI>();
        descTmp.fontStyle = FontStyles.Normal;
        UIBuilder.SetWordWrap(descTmp, true);

        // Reward
        string rewardStr = "";
        if (achievement.reward_xp > 0)   rewardStr += "✨ +" + achievement.reward_xp + " XP  ";
        if (achievement.reward_stars > 0) rewardStr += "<color=#D6A84B><sprite name=\"star\" tint=1></color> +" + achievement.reward_stars;

        if (!string.IsNullOrEmpty(rewardStr))
        {
            UIBuilder.CreateTextSized(card.transform,
                rewardStr.Trim(), 36, TOBATheme.BatakGold, TextAlignmentOptions.Center,
                new Vector2(800, 55), new Vector2(0, -165f));
        }

        // Tombol klaim tetap aktif jika request gagal.
        Button claimButton = null;
        Button laterButton = null;
        string token = PlayerPrefs.GetString("UserToken", "");
        GameObject btnKlaim = UIBuilder.CreateButton(card.transform,
            "BtnKlaim", "KLAIM REWARD",
            new Vector2(520, 100), TOBATheme.BtnPrimary, () => {
                if (claimButton == null || !claimButton.interactable ||
                    token != PlayerPrefs.GetString("UserToken", "")) return;
                claimButton.interactable = false;
                if (laterButton != null) laterButton.interactable = false;
                ClaimAndClose(overlay, achievement, token, () =>
                {
                    if (claimButton != null) claimButton.interactable = true;
                    if (laterButton != null) laterButton.interactable = true;
                }, onClaimed);
            });
        claimButton = btnKlaim.GetComponent<Button>();
        btnKlaim.GetComponent<RectTransform>().anchoredPosition = new Vector2(-115, -250f);
        GameObject later = UIBuilder.CreateButton(card.transform,
            "BtnKlaimNanti", "NANTI", new Vector2(190, 100), TOBATheme.BtnSecondary,
            () => UnityEngine.Object.Destroy(overlay));
        laterButton = later.GetComponent<Button>();
        later.GetComponent<RectTransform>().anchoredPosition = new Vector2(255, -250f);

        // Animasi masuk
        yield return UIBuilder.AnimateScaleIn(card.transform, 0.3f);
    }

    static void ClaimAndClose(GameObject overlay, AchievementData achievement, string token,
        Action onFailure, Action onClaimed)
    {
        int playerID = PlayerPrefs.GetInt("PlayerID");
        ClaimAchievementRequest req = new ClaimAchievementRequest
        {
            player_id = playerID, achievement_id = achievement.id
        };
        if (APIManager.Instance == null) { onFailure?.Invoke(); return; }

        APIManager.Instance.PostRequest("/player/achievement/claim",
            JsonUtility.ToJson(req), response =>
            {
                if (token != PlayerPrefs.GetString("UserToken", "")) return;
                ClaimAchievementResponse result = null;
                try { result = JsonUtility.FromJson<ClaimAchievementResponse>(response); }
                catch (Exception) { }
                if (result == null || result.level <= 0)
                {
                    NetworkManager.Instance?.ShowToast("Respons klaim belum terverifikasi. Coba lagi.", true);
                    onFailure?.Invoke();
                    return;
                }
                int previous = PlayerPrefs.GetInt("PlayerLevel", 1);
                if (result.level > previous) LevelUpPopup.QueueForHome(result.level, "");
                PlayerPrefs.SetInt("PlayerLevel", result.level);
                PlayerPrefs.Save();
                if (overlay != null) UnityEngine.Object.Destroy(overlay);
                NetworkManager.Instance?.ShowToast(result.message ?? "Reward berhasil diklaim.", false);
                if (ScreenManager.Instance != null)
                    ScreenManager.Instance.StartCoroutine(AfterClose(onClaimed));
            }, error =>
            {
                if (token != PlayerPrefs.GetString("UserToken", "")) return;
                NetworkManager.Instance?.ShowToast(error, true);
                onFailure?.Invoke();
            });
    }

    static IEnumerator AfterClose(Action callback)
    {
        yield return null;
        callback?.Invoke();
    }
}
