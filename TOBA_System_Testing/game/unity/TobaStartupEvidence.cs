#if UNITY_ANDROID && DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

internal sealed class TobaStartupEvidence : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        var observer = new GameObject(nameof(TobaStartupEvidence));
        DontDestroyOnLoad(observer);
        observer.AddComponent<TobaStartupEvidence>();
    }

    private IEnumerator Start()
    {
        const string Prefix = "[TOBA-ST-01]";
        Debug.Log(Prefix + " PROBE_READY");
        var frameEnd = new WaitForEndOfFrame();
        var deadline = Time.realtimeSinceStartup + 30;
        var splashObserved = false;

        while (Time.realtimeSinceStartup < deadline)
        {
            yield return frameEnd;
            if (!splashObserved && IsVisible("SplashScreen", "LoadContainer"))
            {
                splashObserved = true;
                Debug.Log(Prefix + " SPLASH_VISIBLE");
            }

            if (IsVisible("Welcome", "BtnJelajah", "BtnLogin"))
            {
                Debug.Log(Prefix + " WELCOME_VISIBLE");
                break;
            }

            if (GameObject.Find("MainMenu") != null)
            {
                Debug.Log(Prefix + " MAIN_MENU_INSTEAD_OF_WELCOME");
                break;
            }
        }

        Destroy(gameObject);
    }

    private static bool IsVisible(string screenName, params string[] requiredChildren)
    {
        var screen = GameObject.Find(screenName);
        if (screen == null || !screen.TryGetComponent<CanvasGroup>(out var group) || group.alpha < 0.5f)
            return false;

        foreach (var childName in requiredChildren)
        {
            var child = screen.transform.Find(childName);
            if (child == null || !child.gameObject.activeInHierarchy)
                return false;

            var graphics = child.GetComponentsInChildren<Graphic>();
            var hasVisibleGraphic = false;
            foreach (var graphic in graphics)
            {
                if (graphic.isActiveAndEnabled && !graphic.canvasRenderer.cull &&
                    graphic.color.a > 0.01f && graphic.canvas != null && graphic.canvas.isActiveAndEnabled)
                {
                    hasVisibleGraphic = true;
                    break;
                }
            }

            if (!hasVisibleGraphic)
                return false;
        }

        return true;
    }
}
#endif
