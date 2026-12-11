using UnityEngine;
using GoogleMobileAds.Api;

public class AdManager : MonoBehaviour
{
    public static AdManager Instance
    {
        get;
        private set;
    }

    private const string BannerID =
        "ca-app-pub-3940256099942544/6300978111";

    private BannerView bannerView;

    private bool initialized;
    private bool profileVerified;
    private bool isPremium;
    private bool isHome;
    private bool isPaused;
    private bool popupOpen;

    public event System.Action ResumeRequested;

    public static void CreateInstance()
    {
        if (Instance != null)
            return;

        GameObject obj =
            new GameObject("AdManager");

        obj.AddComponent<AdManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

#if UNITY_ANDROID && !UNITY_EDITOR

        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        RequestConfiguration configuration =
            new RequestConfiguration
            {
                TagForChildDirectedTreatment =
                    TagForChildDirectedTreatment.True,

                MaxAdContentRating =
                    MaxAdContentRating.G
            };

        MobileAds.SetRequestConfiguration(
            configuration
        );

        MobileAds.Initialize(status =>
        {
            initialized = true;
            RefreshBanner();
        });

#endif
    }

    public void SetProfileStatus(bool premium)
    {
        profileVerified = true;
        isPremium = premium;

        RefreshBanner();
    }

    public void SetScreen(string screenName)
    {
        isHome = screenName == "MainMenu";

        profileVerified = false;
        popupOpen = false;

        RefreshBanner();
    }

    public void SetPopupOpen(bool open)
    {
        popupOpen = open;

        RefreshBanner();
    }

    private void RefreshBanner()
    {
#if UNITY_ANDROID && !UNITY_EDITOR

        if (
            !initialized ||
            !profileVerified ||
            isPremium ||
            !isHome ||
            isPaused ||
            popupOpen
        )
        {
            DestroyBanner();
            return;
        }

        if (bannerView != null)
            return;

        bannerView = new BannerView(
            BannerID,
            AdSize.Banner,
            AdPosition.Bottom
        );

        bannerView.OnBannerAdLoadFailed += error =>
        {
            Debug.LogWarning(
                "[AdManager] Banner gagal dimuat: "
                + error
            );
        };

        bannerView.LoadAd(new AdRequest());

#endif
    }

    public void DestroyBanner()
    {
        if (bannerView == null)
            return;

        bannerView.Destroy();
        bannerView = null;
    }

    private void OnApplicationPause(bool paused)
    {
        isPaused = paused;

        if (paused)
        {
            profileVerified = false;
            DestroyBanner();
        }
        else if (isHome)
        {
            ResumeRequested?.Invoke();
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        DestroyBanner();

        ResumeRequested = null;
        Instance = null;
    }
}