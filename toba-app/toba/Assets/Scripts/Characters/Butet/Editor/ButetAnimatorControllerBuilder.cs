#if UNITY_EDITOR

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ButetAnimatorControllerBuilder
{
    private const string AnimationFolder =
        "Assets/Characters/Butet/Animations/";

    private const string ControllerFolder =
        "Assets/Characters/Butet/Controllers/";

    private const string NormalControllerPath =
        ControllerFolder + "Butet_Normal.controller";

    private const string ThinkingControllerPath =
        ControllerFolder + "Butet_Thinking.controller";

    [MenuItem("TOBA/Characters/Build Butet Animator Controllers")]
    public static void Build()
    {
        AnimationClip idle =
            LoadClip("Butet_Idle.fbx");

        AnimationClip happy =
            LoadClip("Butet_Happy.fbx");

        AnimationClip wrong =
            LoadClip("Butet_Wrong.fbx");

        AnimationClip victory =
            LoadClip("Butet_Victory.fbx");

        AnimationClip levelUp =
            LoadClip("Butet_LevelUp.fbx");

        AnimationClip thinking =
            LoadClip("Butet_Thinking.fbx");

        if (
            idle == null ||
            happy == null ||
            wrong == null ||
            victory == null ||
            levelUp == null ||
            thinking == null
        )
        {
            Debug.LogError(
                "[ButetBuilder] Ada Animation Clip yang tidak ditemukan."
            );
            return;
        }

        if (!AssetDatabase.IsValidFolder(ControllerFolder.TrimEnd('/')))
        {
            Debug.LogError(
                "[ButetBuilder] Folder Controllers tidak ditemukan."
            );
            return;
        }

        bool existing =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                NormalControllerPath
            ) != null ||
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                ThinkingControllerPath
            ) != null;

        if (
            existing &&
            !EditorUtility.DisplayDialog(
                "Replace Butet Controllers",
                "Controller Butet sudah ada. Ganti kedua controller dengan konfigurasi baru?",
                "Replace",
                "Cancel"
            )
        )
        {
            return;
        }

        if (existing)
        {
            AssetDatabase.DeleteAsset(NormalControllerPath);
            AssetDatabase.DeleteAsset(ThinkingControllerPath);
        }

        BuildNormalController(
            idle,
            happy,
            wrong,
            victory,
            levelUp
        );

        BuildThinkingController(thinking);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        AnimatorController normal =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                NormalControllerPath
            );

        Selection.activeObject = normal;
        EditorGUIUtility.PingObject(normal);

        Debug.Log(
            "[ButetBuilder] BERHASIL! " +
            "Butet_Normal.controller dan " +
            "Butet_Thinking.controller berhasil dibuat."
        );
    }

    // =====================================================
    // LOAD ANIMATION CLIP
    // =====================================================

    private static AnimationClip LoadClip(string fileName)
    {
        string path = AnimationFolder + fileName;

        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(path);

        AnimationClip[] clips = assets
            .OfType<AnimationClip>()
            .Where(c =>
                c != null &&
                !c.name.StartsWith(
                    "__preview__",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .ToArray();

        if (clips.Length == 0)
        {
            Debug.LogError(
                "[ButetBuilder] Clip tidak ditemukan: " + path
            );

            return null;
        }

        string expectedName =
            System.IO.Path.GetFileNameWithoutExtension(fileName);

        AnimationClip exact = clips.FirstOrDefault(
            c => string.Equals(
                c.name,
                expectedName,
                StringComparison.OrdinalIgnoreCase
            )
        );

        if (exact != null)
            return exact;

        if (clips.Length == 1)
            return clips[0];

        Debug.LogError(
            "[ButetBuilder] Terdapat beberapa clip pada " +
            fileName + ": " +
            string.Join(", ", clips.Select(c => c.name))
        );

        return null;
    }

    // =====================================================
    // NORMAL CONTROLLER
    // =====================================================

    private static void BuildNormalController(
        AnimationClip idle,
        AnimationClip happy,
        AnimationClip wrong,
        AnimationClip victory,
        AnimationClip levelUp
    )
    {
        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(
                NormalControllerPath
            );

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        machine.name = "ButetNormalStateMachine";

        AnimatorState idleState =
            machine.AddState("Idle");

        idleState.motion = idle;
        idleState.writeDefaultValues = true;

        machine.defaultState = idleState;

        CreateAnimationState(
            controller,
            machine,
            idleState,
            "Happy",
            happy,
            "PlayHappy",
            new Vector3(300f, 0f, 0f)
        );

        CreateAnimationState(
            controller,
            machine,
            idleState,
            "Wrong",
            wrong,
            "PlayWrong",
            new Vector3(300f, 90f, 0f)
        );

        CreateAnimationState(
            controller,
            machine,
            idleState,
            "Victory",
            victory,
            "PlayVictory",
            new Vector3(300f, 180f, 0f)
        );

        CreateAnimationState(
            controller,
            machine,
            idleState,
            "LevelUp",
            levelUp,
            "PlayLevelUp",
            new Vector3(300f, 270f, 0f)
        );

        EditorUtility.SetDirty(controller);

        Debug.Log(
            "[ButetBuilder] Normal Controller berhasil dibuat."
        );
    }

    // =====================================================
    // CREATE ANIMATION STATE
    // =====================================================

    private static void CreateAnimationState(
        AnimatorController controller,
        AnimatorStateMachine machine,
        AnimatorState idleState,
        string stateName,
        AnimationClip clip,
        string triggerName,
        Vector3 position
    )
    {
        AnimatorState state =
            machine.AddState(stateName, position);

        state.motion = clip;
        state.writeDefaultValues = true;

        controller.AddParameter(
            triggerName,
            AnimatorControllerParameterType.Trigger
        );

        // Any State -> Animation
        AnimatorStateTransition enter =
            machine.AddAnyStateTransition(state);

        enter.hasExitTime = false;
        enter.duration = 0.12f;
        enter.hasFixedDuration = true;
        enter.canTransitionToSelf = false;

        enter.AddCondition(
            AnimatorConditionMode.If,
            0f,
            triggerName
        );

        // Animation -> Idle
        AnimatorStateTransition back =
            state.AddTransition(idleState);

        back.hasExitTime = true;
        back.exitTime = 0.95f;
        back.duration = 0.12f;
        back.hasFixedDuration = true;
        back.canTransitionToSelf = false;
    }

    // =====================================================
    // THINKING CONTROLLER
    // =====================================================

    private static void BuildThinkingController(
        AnimationClip thinking
    )
    {
        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(
                ThinkingControllerPath
            );

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        machine.name = "ButetThinkingStateMachine";

        AnimatorState state =
            machine.AddState("Thinking");

        state.motion = thinking;
        state.writeDefaultValues = true;

        machine.defaultState = state;

        EditorUtility.SetDirty(controller);

        Debug.Log(
            "[ButetBuilder] Thinking Controller berhasil dibuat."
        );
    }
}

#endif
