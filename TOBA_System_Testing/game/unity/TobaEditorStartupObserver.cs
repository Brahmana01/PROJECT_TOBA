#if UNITY_EDITOR
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

internal sealed class TobaEditorStartupObserver : MonoBehaviour
{
    internal string RunId;
    IEnumerator Start()
    {
        TobaEditorAutomation.Mark(RunId, "PROBE_READY");
        bool splash = false;
        float deadline = Time.realtimeSinceStartup + 35;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForEndOfFrame();
            if (!splash && Visible("SplashScreen", "LoadContainer"))
            {
                Save("ST-01-splash.png");
                TobaEditorAutomation.Mark(RunId, "SPLASH_VISIBLE");
                splash = true;
            }
            if (Visible("Welcome", "BtnJelajah", "BtnLogin"))
            {
                Save("ST-01-welcome.png");
                TobaEditorAutomation.Mark(RunId, "WELCOME_VISIBLE");
                break;
            }
            if (GameObject.Find("Onboarding") != null)
            {
                TobaEditorAutomation.Mark(RunId, "BLOCKED_ONBOARDING");
                break;
            }
            if (GameObject.Find("MainMenu") != null)
            {
                TobaEditorAutomation.Mark(RunId, "BLOCKED_ACTIVE_SESSION");
                break;
            }
        }
        Destroy(gameObject);
    }

    void Save(string name)
    {
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Path.Combine(TobaEditorAutomation.RunFolder(RunId), name), texture.EncodeToPNG()); }
        finally { Destroy(texture); }
    }

    static bool Visible(string screenName, params string[] required)
    {
        var screen = GameObject.Find(screenName);
        if (screen == null || !screen.TryGetComponent<CanvasGroup>(out var group) || group.alpha < .5f) return false;
        foreach (var name in required)
        {
            var child = screen.transform.Find(name);
            if (child == null || !child.gameObject.activeInHierarchy) return false;
            bool shown = false;
            foreach (var graphic in child.GetComponentsInChildren<Graphic>())
            {
                if (graphic.isActiveAndEnabled && !graphic.canvasRenderer.cull && graphic.color.a > .01f &&
                    graphic.canvas != null && graphic.canvas.isActiveAndEnabled)
                { shown = true; break; }
            }
            if (!shown) return false;
        }
        return true;
    }
}
#endif
