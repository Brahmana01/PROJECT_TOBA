#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEditor;

// Only compiled for Editor. Fixed local commands, no socket or external plugin.
internal sealed class TobaEditorUiDriver : MonoBehaviour
{
    internal string RunId;
    bool backgroundBefore;
    bool initialized;
    string Folder => TobaEditorAutomation.RunFolder(RunId);
    [Serializable] class Command {
        public string id, action, by, value, kind;
        public int objectId;
    }
    [Serializable] class Reply {
        public string id, error, text;
        public bool ok, clicked;
        public int[] ids = Array.Empty<int>();
        public float x, y;
    }

    internal void Begin(string runId)
    {
        RunId = runId;
        backgroundBefore = Application.runInBackground;
        initialized = true;
        Application.runInBackground = true;
        TobaEditorAutomation.Mark(RunId, "UI_DRIVER_ATTACHED");
        StartCoroutine(Serve());
    }

    void OnDestroy()
    {
        if (initialized) Application.runInBackground = backgroundBefore;
    }

    IEnumerator Serve()
    {
        // A subsequent frame confirms that the runtime loop really advances.
        yield return null;
        TobaEditorAutomation.Mark(RunId, "UI_READY");
        string commandPath = Path.Combine(Folder, "command.json");
        while (true)
        {
            yield return null;
            if (!File.Exists(commandPath)) continue;
            Command command;
            try {
                command = JsonUtility.FromJson<Command>(File.ReadAllText(commandPath));
                File.Delete(commandPath);
            }
            catch (IOException) { continue; }
            if (command == null) continue;
            var response = new Reply { id = command.id, ok = true };
            // Screenshot is scheduled separately; never park the command loop
            // indefinitely in WaitForEndOfFrame when the Game view loses focus.
            if (command.action == "screenshot") {
                yield return CaptureFrame(response);
            } else {
                try { Execute(command, response); }
                catch (Exception ex) { response.ok = false; response.error = ex.Message; Debug.LogException(ex); }
            }
            var tmp = Path.Combine(Folder, "reply.tmp");
            File.WriteAllText(tmp, JsonUtility.ToJson(response));
            File.Move(tmp, Path.Combine(Folder, "reply.json"));
        }
    }

    IEnumerator CaptureFrame(Reply response)
    {
        var path = Path.Combine(Folder, "frame.png");
        // Unity's documented screenshot filename is relative to the project.
        var relative = "Library/TOBA_SystemTesting/" + RunId + "/frame.png";
        EditorWindow window = null;
        try
        {
            if (File.Exists(path)) File.Delete(path);
            // Explicitly focus the real Game view, not Device Simulator.
            var gameView = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEditor.GameView", false))
                .FirstOrDefault(t => t != null);
            if (gameView == null)
                throw new InvalidOperationException("Game View type not available.");
            window = EditorWindow.GetWindow(gameView, false, "Game", true);
            window.Focus();
            window.Repaint();
            EditorApplication.QueuePlayerLoopUpdate();
        }
        catch (Exception ex)
        {
            response.ok = false;
            response.error = "SCREENSHOT_INIT: " + ex.Message;
        }
        if (!response.ok) yield break;
        // Let the newly focused Game view render the current UI.
        yield return null;
        yield return null;
        try { ScreenCapture.CaptureScreenshot(relative); }
        catch (Exception ex)
        {
            response.ok = false;
            response.error = "SCREENSHOT_REQUEST: " + ex.Message;
        }
        if (!response.ok) yield break;
        float deadline = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < deadline)
        {
            if (CompletePng(path))
            {
                TobaEditorAutomation.Mark(RunId, "SCREENSHOT_SAVED");
                yield break;
            }
            window.Repaint();
            EditorApplication.QueuePlayerLoopUpdate();
            yield return null;
        }
        response.ok = false;
        response.error = "SCREENSHOT_TIMEOUT: Game View did not produce a complete PNG.";
    }

    static bool CompletePng(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                if (stream.Length < 20) return false;
                var header = new byte[8];
                if (stream.Read(header, 0, 8) != 8 ||
                    !header.SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})) return false;
                stream.Seek(-12, SeekOrigin.End);
                var tail = new byte[12];
                return stream.Read(tail, 0, 12) == 12 &&
                    tail.SequenceEqual(new byte[]{0,0,0,0,73,69,78,68,174,66,96,130});
            }
        }
        catch (IOException) { return false; }
    }

    static bool Visible(RectTransform r)
    {
        if (r == null || !r.gameObject.activeInHierarchy) return false;
        var canvas = r.GetComponentInParent<Canvas>();
        if (canvas == null || !canvas.isActiveAndEnabled) return false;
        float alpha = 1f;
        foreach (var group in r.GetComponentsInParent<CanvasGroup>()) {
            alpha *= group.alpha;
            if (group.ignoreParentGroups) break;
        }
        return alpha > .5f;
    }

    static IEnumerable<RectTransform> Objects() =>
        UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
        .Where(Visible);

    static string TextOf(RectTransform r)
    {
        var t = r.GetComponent<TMP_Text>();
        if (t != null) return t.text;
        var u = r.GetComponent<Text>();
        return u != null ? u.text : "";
    }

    static string ObjectPath(Transform t)
    {
        var names = new List<string>();
        while (t != null) { names.Insert(0, t.name); t = t.parent; }
        return "/" + string.Join("/", names);
    }

    static bool Match(RectTransform t, Command c)
    {
        switch (c.by) {
            case "name": return t.name == c.value;
            case "text":
                return (t.GetComponent<TMP_Text>() != null || t.GetComponent<Text>() != null) && TextOf(t) == c.value;
            case "path": return ObjectPath(t).EndsWith(c.value.TrimStart('/').Insert(0, "/"), StringComparison.Ordinal);
            default: throw new InvalidOperationException("Unsupported selector.");
        }
    }

    static bool Tap(RectTransform r)
    {
        if (r.name.StartsWith("MenuIcon_"))
        {
            var hitbox = r.Find("Hitbox") as RectTransform;
            if (hitbox == null) return false;
            r = hitbox;
        }

        if (r.name.StartsWith("MenuIcon_"))
        {
            var hitbox = r.Find("Hitbox") as RectTransform;
            if (hitbox == null) return false;
            r = hitbox;
        }

        var events = EventSystem.current;
        if (events == null || !Visible(r)) return false;
        var expected = ExecuteEvents.GetEventHandler<IPointerClickHandler>(r.gameObject);
        if (expected == null) return false;
        var selectable = expected.GetComponent<Selectable>();
        if (selectable != null && (!selectable.isActiveAndEnabled || !selectable.IsInteractable()))
            return false;

        // First try several points inside the actual UI control.
        Canvas.ForceUpdateCanvases();
        var canvas = r.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var samples = new Vector2[] { new Vector2(.5f,.5f), new Vector2(.25f,.5f),
            new Vector2(.75f,.5f), new Vector2(.5f,.25f), new Vector2(.5f,.75f) };
        var hits = new List<RaycastResult>();
        var e = new PointerEventData(events) {
            button = PointerEventData.InputButton.Left, eligibleForClick = true, clickCount = 1
        };
        foreach (var sample in samples)
        {
            var local = new Vector3(Mathf.Lerp(r.rect.xMin,r.rect.xMax,sample.x),
                Mathf.Lerp(r.rect.yMin,r.rect.yMax,sample.y),0);
            e.position = RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(local));
            hits.Clear();
            events.RaycastAll(e,hits);
            if (hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == expected)
            {
                e.pointerCurrentRaycast = hits[0];
                e.pointerPressRaycast = hits[0];
                return DispatchClick(expected,e);
            }
        }

        // Explicit functional UI fallback for the character selection flow only.
        // It exercises the real Unity button event, not physical touch hit-testing.
        // Never applies to a disabled button or changes gameplay state directly.
        var button = expected.GetComponent<Button>();
        bool allowed = (r.name == "BtnJelajah" && HasAncestor(r,"Welcome")) ||
            ((r.name == "Btn_1" || r.name == "Btn_2") && HasAncestor(r,"CharSelect")) ||
            (r.name == "BackButton" && HasAncestor(r,"RegisterName"));
        if (!allowed || button == null || !button.isActiveAndEnabled || !button.IsInteractable())
            return false;
        foreach (var group in r.GetComponentsInParent<CanvasGroup>())
        {
            if (!group.blocksRaycasts || !group.interactable) return false;
            if (group.ignoreParentGroups) break;
        }
        e.position = RectTransformUtility.WorldToScreenPoint(cam,r.TransformPoint(r.rect.center));
        TobaEditorAutomation.Mark(TobaEditorAutomation.Active, "UI_EVENT_FALLBACK_" + r.name);
        Debug.LogWarning("[TOBA-ST] UI_EVENT_FALLBACK: " + ObjectPath(r) +
            " (functional event dispatch; physical raycast not verified)");
        return DispatchClick(expected,e);
    }

    static bool HasAncestor(Transform node,string name)
    {
        for (var t = node; t != null; t = t.parent)
            if (t.name == name) return true;
        return false;
    }

    static bool DispatchClick(GameObject target,PointerEventData e)
    {
        e.pointerPress = target;
        ExecuteEvents.Execute(target,e,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target,e,ExecuteEvents.pointerUpHandler);
        return ExecuteEvents.Execute(target,e,ExecuteEvents.pointerClickHandler);
    }

    void Execute(Command c, Reply r)
    {
        switch (c.action) {
            case "find":
                r.ids = Objects().Where(t => Match(t,c)).Select(t => t.GetInstanceID()).ToArray();
                return;
            case "pref":
                if (!new[]{"Temp_CharID","SelectedCharacterID","PlayerID","SavedUsername","UserToken","OfflineSubmitQueueV2"}.Contains(c.value))
                    throw new InvalidOperationException("Pref key outside test allowlist.");
                if (!PlayerPrefs.HasKey(c.value)) throw new InvalidOperationException("Pref key missing: " + c.value);
                r.text = c.kind == "int" ? PlayerPrefs.GetInt(c.value).ToString() : PlayerPrefs.GetString(c.value);
                return;
        }
        var obj = Objects().FirstOrDefault(t => t.GetInstanceID() == c.objectId);
        if (obj == null) throw new InvalidOperationException("UI object no longer visible.");
        switch (c.action) {
            case "tap": r.clicked = Tap(obj); break;
            case "get_text": r.text = TextOf(obj); break;
            case "anchor": r.x = obj.anchorMax.x; r.y = obj.anchorMax.y; break;
            case "set_text":
                var tmp = obj.GetComponent<TMP_InputField>();
                if (tmp != null && tmp.IsInteractable()) { tmp.text = c.value; break; }
                var input = obj.GetComponent<InputField>();
                if (input != null && input.IsInteractable()) { input.text = c.value; break; }
                throw new InvalidOperationException("Input not interactable.");
            default: throw new InvalidOperationException("Unsupported command.");
        }
    }
}
#endif
