#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Editor-only testing bridge. No network listener, gameplay mutation, or release code.
[InitializeOnLoad]
internal static class TobaEditorAutomation
{
    internal static string Root => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "TOBA_SystemTesting");
    const string SessionKey = "TOBA.SystemTesting.ActiveRequest";
    static string Request => Path.Combine(Root, "request.txt");
    static TobaEditorAutomation()
    {
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
        EditorApplication.playModeStateChanged -= StateChanged;
        EditorApplication.playModeStateChanged += StateChanged;
    }

    internal static string Active => SessionState.GetString(SessionKey, "");
    internal static string RunFolder(string id) => Path.Combine(Root, id);
    internal static void Mark(string id, string eventName)
    {
        if (!Guid.TryParseExact(id, "N", out _)) return;
        Directory.CreateDirectory(RunFolder(id));
        File.AppendAllText(Path.Combine(RunFolder(id), "events.log"), eventName + Environment.NewLine);
        Debug.Log("[TOBA-ST] " + eventName);
    }

    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Request)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying) return;
        var raw = File.ReadAllText(Request).Trim().Split('|');
        if (raw.Length != 2 || !Guid.TryParseExact(raw[0], "N", out _) || (raw[1] != "startup" && raw[1] != "restart")) return;
        string id = raw[0];
        if (Active == id && EditorApplication.isPlaying) return;
        if (EditorApplication.isPlaying)
        {
            // Stop existing instance; leave request for the next Edit Mode update.
            EditorApplication.ExitPlaymode();
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        if (SceneManager.GetActiveScene().isDirty || SceneManager.GetActiveScene().path != "Assets/Scenes/MainScene.unity")
        {
            Mark(id, "BLOCKED_OPEN_AND_SAVE_MAIN_SCENE");
            return;
        }
        if (EditorSettings.enterPlayModeOptionsEnabled && EditorSettings.enterPlayModeOptions != EnterPlayModeOptions.None)
        {
            Mark(id, "BLOCKED_ENABLE_DOMAIN_AND_SCENE_RELOAD");
            return;
        }
        SessionState.SetString(SessionKey, id);
        SessionState.SetString(SessionKey + ".Mode", raw[1]);
        Mark(id, "PLAY_REQUESTED");
        // Open/focus Game View before play, not the Device Simulator.
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.EnterPlaymode();
    }

    static void StateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(Active))
        {
            string id = Active;
            Mark(id, "PLAY_ENTERED");
            if (SessionState.GetString(SessionKey + ".Mode", "") == "restart")
            {
                try
                {
                    EditorApplication.isPaused = false;
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
                    var obj = new GameObject("TOBA Editor UI Driver");
                    UnityEngine.Object.DontDestroyOnLoad(obj);
                    obj.AddComponent<TobaEditorUiDriver>().Begin(id);
                    EditorApplication.QueuePlayerLoopUpdate();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    Mark(id, "BLOCKED_UI_DRIVER_INIT");
                }
            }
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseString(SessionKey);
            SessionState.EraseString(SessionKey + ".Mode");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Observe()
    {
        string id = Active;
        if (!Guid.TryParseExact(id, "N", out _)) return;
        string mode = SessionState.GetString(SessionKey + ".Mode", "");
        if (mode != "startup") return;
        var obj = new GameObject("TOBA Editor Startup Observer");
        UnityEngine.Object.DontDestroyOnLoad(obj);
        obj.AddComponent<TobaEditorStartupObserver>().RunId = id;
    }
}

#endif
