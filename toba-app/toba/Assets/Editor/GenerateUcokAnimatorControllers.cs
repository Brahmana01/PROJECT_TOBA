
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class GenerateUcokAnimatorControllers
{
    private const string ANIMATION_PATH =
        "Assets/Characters/Ucok/Animations/";

    private const string CONTROLLER_PATH =
        "Assets/Characters/Ucok/Controllers/";

    [MenuItem("Tools/TOBA/Generate Ucok Animator Controllers")]
    public static void GenerateControllers()
    {
        try
        {
            // 1. Periksa semua file animasi
            string[] animationFiles =
            {
                "Ucok_Idle.fbx",
                "Ucok_Happy.fbx",
                "Ucok_Wrong.fbx",
                "Ucok_Victory.fbx",
                "Ucok_LevelUp.fbx",
                "Ucok_Thinking.fbx"
            };

            foreach (string file in animationFiles)
            {
                string path = ANIMATION_PATH + file;

                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    throw new Exception(
                        "File animasi tidak ditemukan: " + path
                    );
                }
            }

            // 2. Pastikan folder Controller tersedia
            if (!AssetDatabase.IsValidFolder(
                "Assets/Characters/Ucok/Controllers"))
            {
                throw new Exception(
                    "Folder Controllers tidak ditemukan."
                );
            }

            string normalPath =
                CONTROLLER_PATH + "Ucok_Normal.controller";

            string thinkingPath =
                CONTROLLER_PATH + "Ucok_Thinking.controller";

            // 3. Jangan menimpa Controller yang sudah ada
            if (AssetDatabase.LoadMainAssetAtPath(normalPath) != null ||
                AssetDatabase.LoadMainAssetAtPath(thinkingPath) != null)
            {
                throw new Exception(
                    "Controller Ucok sudah tersedia. " +
                    "Generator dihentikan agar tidak menimpa aset lama."
                );
            }

            // 4. Atur pengulangan animasi
            SetLoop("Ucok_Idle.fbx", true);
            SetLoop("Ucok_Happy.fbx", false);
            SetLoop("Ucok_Wrong.fbx", false);
            SetLoop("Ucok_Victory.fbx", false);
            SetLoop("Ucok_LevelUp.fbx", false);
            SetLoop("Ucok_Thinking.fbx", true);

            // 5. Ambil Animation Clip dari FBX
            AnimationClip idle = LoadClip("Ucok_Idle.fbx");
            AnimationClip happy = LoadClip("Ucok_Happy.fbx");
            AnimationClip wrong = LoadClip("Ucok_Wrong.fbx");
            AnimationClip victory = LoadClip("Ucok_Victory.fbx");
            AnimationClip levelUp = LoadClip("Ucok_LevelUp.fbx");
            AnimationClip thinking = LoadClip("Ucok_Thinking.fbx");

            // 6. Buat Controller Normal
            CreateNormalController(
                normalPath,
                idle,
                happy,
                wrong,
                victory,
                levelUp
            );

            // 7. Buat Controller Thinking
            CreateThinkingController(
                thinkingPath,
                thinking
            );

            // 8. Simpan semua aset
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "TOBA - Success",
                "Dua Animator Controller Ucok berhasil dibuat!",
                "OK"
            );

            Debug.Log(
                "[TOBA] Ucok Animator Controllers berhasil dibuat."
            );
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);

            EditorUtility.DisplayDialog(
                "TOBA - Generation Failed",
                ex.Message,
                "OK"
            );
        }
    }

    // Mengatur apakah animasi akan berulang
    private static void SetLoop(string file, bool loop)
    {
        string path = ANIMATION_PATH + file;

        ModelImporter importer =
            AssetImporter.GetAtPath(path) as ModelImporter;

        if (importer == null)
        {
            throw new Exception(
                "ModelImporter tidak ditemukan: " + file
            );
        }

        var clips = importer.clipAnimations;

        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        if (clips == null || clips.Length == 0)
        {
            throw new Exception(
                "Animation Clip kosong: " + file
            );
        }

        bool changed = false;

        foreach (var clip in clips)
        {
            if (clip.loopTime != loop)
            {
                clip.loopTime = loop;
                changed = true;
            }
        }

        if (changed)
        {
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }
    }

    // Mengambil Animation Clip dari file FBX
    private static AnimationClip LoadClip(string file)
    {
        string path = ANIMATION_PATH + file;

        AnimationClip clip =
            AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>()
            .FirstOrDefault(c =>
                c != null &&
                c.length > 0 &&
                !c.name.StartsWith("__preview__")
            );

        if (clip == null)
        {
            throw new Exception(
                "Animation Clip tidak ditemukan: " + file
            );
        }

        return clip;
    }

    // Membuat Controller Ucok Normal
    private static void CreateNormalController(
        string path,
        AnimationClip idleClip,
        AnimationClip happyClip,
        AnimationClip wrongClip,
        AnimationClip victoryClip,
        AnimationClip levelUpClip)
    {
        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(path);

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        // Membuat lima state animasi
        AnimatorState idle =
            machine.AddState("Idle", new Vector3(250, 50));

        AnimatorState happy =
            machine.AddState("Happy", new Vector3(500, 150));

        AnimatorState wrong =
            machine.AddState("Wrong", new Vector3(500, 50));

        AnimatorState victory =
            machine.AddState("Victory", new Vector3(500, -50));

        AnimatorState levelUp =
            machine.AddState("LevelUp", new Vector3(500, -150));

        // Memasukkan Animation Clip ke masing-masing state
        idle.motion = idleClip;
        happy.motion = happyClip;
        wrong.motion = wrongClip;
        victory.motion = victoryClip;
        levelUp.motion = levelUpClip;

        // Idle menjadi animasi default
        machine.defaultState = idle;

        // Membuat parameter pemanggil animasi
        controller.AddParameter(
            "PlayHappy", AnimatorControllerParameterType.Trigger);

        controller.AddParameter(
            "PlayWrong", AnimatorControllerParameterType.Trigger);

        controller.AddParameter(
            "PlayVictory", AnimatorControllerParameterType.Trigger);

        controller.AddParameter(
            "PlayLevelUp", AnimatorControllerParameterType.Trigger);

        // Membuat transisi dari Any State
        AddTrigger(machine, happy, "PlayHappy");
        AddTrigger(machine, wrong, "PlayWrong");
        AddTrigger(machine, victory, "PlayVictory");
        AddTrigger(machine, levelUp, "PlayLevelUp");

        // Kembali ke Idle setelah animasi reaksi selesai
        AddReturnToIdle(happy, idle);
        AddReturnToIdle(wrong, idle);
        AddReturnToIdle(victory, idle);
        AddReturnToIdle(levelUp, idle);

        EditorUtility.SetDirty(controller);
    }

    // Membuat Controller khusus Thinking
    private static void CreateThinkingController(
        string path,
        AnimationClip thinkingClip)
    {
        AnimatorController controller =
            AnimatorController.CreateAnimatorControllerAtPath(path);

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        AnimatorState thinking =
            machine.AddState("Thinking", new Vector3(250, 50));

        thinking.motion = thinkingClip;

        // Thinking menjadi animasi default
        machine.defaultState = thinking;

        EditorUtility.SetDirty(controller);
    }

    // Membuat transisi berdasarkan Trigger
    private static void AddTrigger(
        AnimatorStateMachine machine,
        AnimatorState destination,
        string parameter)
    {
        AnimatorStateTransition transition =
            machine.AddAnyStateTransition(destination);

        transition.hasExitTime = false;
        transition.duration = 0.12f;
        transition.hasFixedDuration = true;
        transition.canTransitionToSelf = false;

        transition.AddCondition(
            AnimatorConditionMode.If,
            0,
            parameter
        );
    }

    // Mengembalikan karakter ke Idle
    private static void AddReturnToIdle(
        AnimatorState source,
        AnimatorState idle)
    {
        AnimatorStateTransition transition =
            source.AddTransition(idle);

        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.duration = 0.12f;
        transition.hasFixedDuration = true;
    }
}
