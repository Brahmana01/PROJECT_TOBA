#if UNITY_EDITOR

using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ButetPrefabBuilder
{
    private const string NormalModelPath =
        "Assets/Characters/Butet/Model/Butet_Base_Rig.fbx";

    private const string ThinkingModelPath =
        "Assets/Characters/Butet/Model/Butet_Base_Rig_Thinking.fbx";

    private const string NormalControllerPath =
        "Assets/Characters/Butet/Controllers/Butet_Normal.controller";

    private const string ThinkingControllerPath =
        "Assets/Characters/Butet/Controllers/Butet_Thinking.controller";

    private const string NormalPrefabPath =
        "Assets/Characters/Butet/Prefabs/Butet_3D_Character.prefab";

    private const string ThinkingPrefabPath =
        "Assets/Characters/Butet/Prefabs/Butet_3D_Thinking_Character.prefab";

    private const string ConfigPath =
        "Assets/Resources/Characters/Butet/Butet_3D_RuntimeConfig.asset";

    [MenuItem("TOBA/Characters/Build Butet Runtime Prefabs")]
    public static void Build()
    {
        GameObject normalModel =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                NormalModelPath
            );

        GameObject thinkingModel =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                ThinkingModelPath
            );

        RuntimeAnimatorController normalController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                NormalControllerPath
            );

        RuntimeAnimatorController thinkingController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                ThinkingControllerPath
            );

        if (
            normalModel == null ||
            thinkingModel == null ||
            normalController == null ||
            thinkingController == null
        )
        {
            Debug.LogError(
                "[ButetBuilder] Model atau Controller tidak ditemukan."
            );
            return;
        }

        // Setiap FBX memakai Avatar dari modelnya sendiri.
        // Thinking tidak boleh dipaksa memakai Avatar normal.
        Avatar normalAvatar =
            AssetDatabase.LoadAllAssetsAtPath(NormalModelPath)
                .OfType<Avatar>()
                .FirstOrDefault(a => a != null && a.isHuman && a.isValid);

        Avatar thinkingAvatar =
            AssetDatabase.LoadAllAssetsAtPath(ThinkingModelPath)
                .OfType<Avatar>()
                .FirstOrDefault(a => a != null && a.isHuman && a.isValid);

        if (normalAvatar == null || thinkingAvatar == null)
        {
            Debug.LogError(
                "[ButetBuilder] Humanoid Avatar normal atau Thinking tidak ditemukan/valid."
            );
            return;
        }

        if (!EnsureCharacterLayer())
            return;

        GameObject normalPrefab = BuildPrefab(
            normalModel,
            normalController,
            normalAvatar,
            NormalPrefabPath,
            "Butet_3D_Character"
        );

        if (normalPrefab == null)
            return;

        GameObject thinkingPrefab = BuildPrefab(
            thinkingModel,
            thinkingController,
            thinkingAvatar,
            ThinkingPrefabPath,
            "Butet_3D_Thinking_Character"
        );

        if (thinkingPrefab == null)
            return;

        Directory.CreateDirectory(
            Path.GetDirectoryName(ConfigPath)
        );

        ButetCharacterConfig config =
            AssetDatabase.LoadAssetAtPath<ButetCharacterConfig>(
                ConfigPath
            );

        if (config == null)
        {
            config =
                ScriptableObject.CreateInstance<ButetCharacterConfig>();

            AssetDatabase.CreateAsset(config, ConfigPath);
        }

        SerializedObject serializedConfig =
            new SerializedObject(config);

        SerializedProperty normalProperty =
            serializedConfig.FindProperty("prefab");

        SerializedProperty thinkingProperty =
            serializedConfig.FindProperty("thinkingPrefab");

        if (
            normalProperty == null ||
            thinkingProperty == null
        )
        {
            Debug.LogError(
                "[ButetBuilder] Properti Runtime Config tidak ditemukan."
            );
            return;
        }

        normalProperty.objectReferenceValue = normalPrefab;

        thinkingProperty.objectReferenceValue =
            thinkingPrefab;

        serializedConfig.ApplyModifiedProperties();

        EditorUtility.SetDirty(config);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = normalPrefab;
        EditorGUIUtility.PingObject(normalPrefab);

        Debug.Log(
            "[ButetBuilder] BERHASIL! " +
            "Kedua prefab dan Runtime Config Butet siap."
        );
    }

    // =====================================================
    // BUILD PREFAB
    // =====================================================

    private static GameObject BuildPrefab(
        GameObject model,
        RuntimeAnimatorController controller,
        Avatar avatar,
        string prefabPath,
        string objectName
    )
    {
        GameObject instance = Object.Instantiate(model);

        instance.name = objectName;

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
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode =
            AnimatorCullingMode.AlwaysAnimate;

        ButetCharacterRig rig =
            instance.GetComponent<ButetCharacterRig>();

        if (rig == null)
            rig = instance.AddComponent<ButetCharacterRig>();

        rig.Configure(animator);

        int layer = LayerMask.NameToLayer("Character3D");

        SetLayerRecursively(instance, layer);

        Directory.CreateDirectory(
            Path.GetDirectoryName(prefabPath)
        );

        GameObject prefab =
            PrefabUtility.SaveAsPrefabAsset(
                instance,
                prefabPath,
                out bool success
            );

        Object.DestroyImmediate(instance);

        if (!success || prefab == null)
        {
            Debug.LogError(
                "[ButetBuilder] Gagal membuat prefab: " +
                objectName
            );

            return null;
        }

        Debug.Log(
            "[ButetBuilder] Prefab berhasil: " + prefabPath
        );

        return prefab;
    }

    // =====================================================
    // CHARACTER LAYER
    // =====================================================

    private static bool EnsureCharacterLayer()
    {
        Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/TagManager.asset"
            );

        if (assets.Length == 0)
            return false;

        SerializedObject tagManager =
            new SerializedObject(assets[0]);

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
                    "[ButetBuilder] Layer Character3D berhasil dibuat."
                );

                return true;
            }
        }

        Debug.LogError(
            "[ButetBuilder] Tidak tersedia User Layer kosong."
        );

        return false;
    }

    // =====================================================
    // RECURSIVE LAYER
    // =====================================================

    private static void SetLayerRecursively(
        GameObject target,
        int layer
    )
    {
        if (layer < 0)
            return;

        target.layer = layer;

        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}

#endif
