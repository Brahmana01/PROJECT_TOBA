#if UNITY_EDITOR

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class UcokPrefabBuilder
{
    private const string ModelPath =
        "Assets/Characters/Ucok/Model/Ucok_Base_Rig.fbx";

    private const string NormalControllerPath =
        "Assets/Characters/Ucok/Controllers/Ucok_Normal.controller";

    private const string ThinkingControllerPath =
        "Assets/Characters/Ucok/Controllers/Ucok_Thinking.controller";

    private const string PrefabPath =
        "Assets/Characters/Ucok/Prefabs/Ucok_3D_Character.prefab";

    private const string ConfigPath =
        "Assets/Resources/Characters/Ucok/Ucok_3D_RuntimeConfig.asset";

    private const string ThinkingModelPath =
        "Assets/Characters/Ucok/Model/Ucok_Base_Rig_Thinking.fbx";

    private const string ThinkingPrefabPath =
        "Assets/Characters/Ucok/Prefabs/Ucok_Thinking_3D_Character.prefab";

    private const string ThinkingConfigPath =
        "Assets/Resources/Characters/Ucok/Ucok_Thinking_3D_RuntimeConfig.asset";

    [MenuItem("TOBA/Characters/Build Ucok Runtime Prefab")]
    public static void Build()
    {
        GameObject model =
            AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);

        RuntimeAnimatorController normal =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                NormalControllerPath
            );

        RuntimeAnimatorController thinking =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                ThinkingControllerPath
            );

        if (model == null || normal == null || thinking == null)
        {
            Debug.LogError(
                "[UcokBuilder] Model atau Animator Controller tidak ditemukan."
            );
            return;
        }

        Avatar avatar =
            AssetDatabase.LoadAllAssetsAtPath(ModelPath)
                .OfType<Avatar>()
                .FirstOrDefault(a => a.isHuman);

        if (avatar == null)
        {
            Debug.LogError(
                "[UcokBuilder] Humanoid Avatar tidak ditemukan."
            );
            return;
        }

        if (!EnsureCharacterLayer())
            return;

        GameObject instance = Object.Instantiate(model);

        instance.name = "Ucok_3D_Character";
        instance.transform.SetPositionAndRotation(
            Vector3.zero,
            Quaternion.identity
        );

        instance.transform.localScale = Vector3.one;

        Animator animator =
            instance.GetComponent<Animator>();

        if (animator == null)
        {
            animator =
                instance.GetComponentInChildren<Animator>(true);
        }

        if (animator == null)
            animator = instance.AddComponent<Animator>();

        animator.avatar = avatar;
        animator.runtimeAnimatorController = normal;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        UcokCharacterRig rig =
            instance.GetComponent<UcokCharacterRig>();

        if (rig == null)
            rig = instance.AddComponent<UcokCharacterRig>();

        rig.Configure(animator, normal, thinking);

        Directory.CreateDirectory(
            Path.GetDirectoryName(PrefabPath)
        );

        GameObject prefab =
            PrefabUtility.SaveAsPrefabAsset(
                instance,
                PrefabPath,
                out bool success
            );

        Object.DestroyImmediate(instance);

        if (!success || prefab == null)
        {
            Debug.LogError(
                "[UcokBuilder] Gagal membuat prefab."
            );
            return;
        }

        Directory.CreateDirectory(
            Path.GetDirectoryName(ConfigPath)
        );

        UcokCharacterConfig config =
            AssetDatabase.LoadAssetAtPath<UcokCharacterConfig>(
                ConfigPath
            );

        if (config == null)
        {
            config =
                ScriptableObject.CreateInstance<UcokCharacterConfig>();

            AssetDatabase.CreateAsset(config, ConfigPath);
        }

        SerializedObject serializedConfig =
            new SerializedObject(config);

        serializedConfig.FindProperty("prefab")
            .objectReferenceValue = prefab;

        serializedConfig.ApplyModifiedProperties();

        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);

        Debug.Log(
            "[UcokBuilder] BERHASIL! Prefab dan Runtime Config Ucok siap."
        );
    }



    [MenuItem("TOBA/Characters/Build Ucok Thinking Runtime Prefab")]
    public static void BuildThinking()
    {
        GameObject model =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                ThinkingModelPath
            );

        RuntimeAnimatorController normal =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                NormalControllerPath
            );

        RuntimeAnimatorController thinking =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                ThinkingControllerPath
            );

        if (model == null || normal == null || thinking == null)
        {
            Debug.LogError(
                "[UcokThinkingBuilder] Model atau Controller tidak ditemukan."
            );
            return;
        }

        Avatar avatar =
            AssetDatabase.LoadAllAssetsAtPath(ThinkingModelPath)
                .OfType<Avatar>()
                .FirstOrDefault(a => a.isHuman);

        if (avatar == null)
        {
            Debug.LogError(
                "[UcokThinkingBuilder] Humanoid Avatar Thinking tidak ditemukan."
            );
            return;
        }

        if (!EnsureCharacterLayer())
            return;

        GameObject instance = Object.Instantiate(model);

        instance.name = "Ucok_Thinking_3D_Character";

        instance.transform.SetPositionAndRotation(
            Vector3.zero,
            Quaternion.identity
        );

        instance.transform.localScale = Vector3.one;

        Animator animator =
            instance.GetComponent<Animator>();

        if (animator == null)
        {
            animator =
                instance.GetComponentInChildren<Animator>(true);
        }

        if (animator == null)
            animator = instance.AddComponent<Animator>();

        animator.avatar = avatar;
        animator.runtimeAnimatorController = thinking;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        UcokCharacterRig rig =
            instance.GetComponent<UcokCharacterRig>();

        if (rig == null)
            rig = instance.AddComponent<UcokCharacterRig>();

        rig.Configure(animator, normal, thinking);

        // Pastikan model Thinking menggunakan Controller Thinking.
        animator.avatar = avatar;
        animator.runtimeAnimatorController = thinking;

        Directory.CreateDirectory(
            Path.GetDirectoryName(ThinkingPrefabPath)
        );

        GameObject prefab =
            PrefabUtility.SaveAsPrefabAsset(
                instance,
                ThinkingPrefabPath,
                out bool success
            );

        Object.DestroyImmediate(instance);

        if (!success || prefab == null)
        {
            Debug.LogError(
                "[UcokThinkingBuilder] Gagal membuat prefab."
            );
            return;
        }

        Directory.CreateDirectory(
            Path.GetDirectoryName(ThinkingConfigPath)
        );

        UcokCharacterConfig config =
            AssetDatabase.LoadAssetAtPath<UcokCharacterConfig>(
                ThinkingConfigPath
            );

        if (config == null)
        {
            config =
                ScriptableObject.CreateInstance<UcokCharacterConfig>();

            AssetDatabase.CreateAsset(config, ThinkingConfigPath);
        }

        SerializedObject serializedConfig =
            new SerializedObject(config);

        serializedConfig.FindProperty("prefab")
            .objectReferenceValue = prefab;

        serializedConfig.ApplyModifiedProperties();

        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject(prefab);

        Debug.Log(
            "[UcokThinkingBuilder] BERHASIL! Prefab dan Runtime Config Thinking siap."
        );
    }


    private static bool EnsureCharacterLayer()
    {
        Object tagManagerAsset =
            AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/TagManager.asset"
            )[0];

        SerializedObject tagManager =
            new SerializedObject(tagManagerAsset);

        SerializedProperty layers =
            tagManager.FindProperty("layers");

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer =
                layers.GetArrayElementAtIndex(i);

            if (layer.stringValue == "Character3D")
                return true;
        }

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer =
                layers.GetArrayElementAtIndex(i);

            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = "Character3D";

                tagManager.ApplyModifiedProperties();

                Debug.Log(
                    "[UcokBuilder] Layer Character3D berhasil dibuat."
                );

                return true;
            }
        }

        Debug.LogError(
            "[UcokBuilder] Tidak tersedia User Layer kosong."
        );

        return false;
    }
}

#endif
