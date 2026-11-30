
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BuildUcokCharacterPrefab
{
    private const string ModelPath =
        "Assets/Characters/Ucok/Model/";

    private const string ControllerPath =
        "Assets/Characters/Ucok/Controllers/";

    private const string PrefabPath =
        "Assets/Characters/Ucok/Prefabs/Ucok_Character.prefab";

    [MenuItem("Tools/TOBA/Build Ucok Character Prefab")]
    public static void Build()
    {
        GameObject root = null;

        try
        {
            // Load both character models
            GameObject normalAsset =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    ModelPath + "Ucok_Base_Rig.fbx");

            GameObject thinkingAsset =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    ModelPath + "Ucok_Base_Rig_Thinking.fbx");

            // Load both controllers
            RuntimeAnimatorController normalController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    ControllerPath + "Ucok_Normal.controller");

            RuntimeAnimatorController thinkingController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    ControllerPath + "Ucok_Thinking.controller");

            // Load Humanoid Avatars from their respective FBX
            Avatar normalAvatar = LoadAvatar(
                ModelPath + "Ucok_Base_Rig.fbx");

            Avatar thinkingAvatar = LoadAvatar(
                ModelPath + "Ucok_Base_Rig_Thinking.fbx");

            if (normalAsset == null || thinkingAsset == null)
                throw new System.Exception("Model FBX tidak ditemukan.");

            if (normalController == null || thinkingController == null)
                throw new System.Exception("Animator Controller tidak ditemukan.");

            if (normalAvatar == null || thinkingAvatar == null)
                throw new System.Exception("Humanoid Avatar tidak ditemukan.");

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
                throw new System.Exception(
                    "Ucok_Character.prefab sudah ada. Tidak akan ditimpa.");

            // Create character root
            root = new GameObject("Ucok_Character");

            // Create Normal model
            GameObject normal = CreateModel(
                normalAsset, root.transform, "Ucok_Normal");

            // Create Thinking model
            GameObject thinking = CreateModel(
                thinkingAsset, root.transform, "Ucok_Thinking");

            // Configure both Animators
            Animator normalAnimator = ConfigureAnimator(
                normal, normalController, normalAvatar);

            Animator thinkingAnimator = ConfigureAnimator(
                thinking, thinkingController, thinkingAvatar);

            // Default visible character
            normal.SetActive(true);
            thinking.SetActive(false);

            // Save prefab
            GameObject savedPrefab =
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            if (savedPrefab == null)
                throw new System.Exception("Prefab gagal disimpan.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[TOBA] Ucok Character Prefab berhasil dibuat: " +
                PrefabPath);

            EditorUtility.DisplayDialog(
                "TOBA",
                "Ucok Character Prefab berhasil dibuat!",
                "OK");
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);

            EditorUtility.DisplayDialog(
                "TOBA - Error",
                ex.Message,
                "OK");
        }
        finally
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }
    }

    private static Avatar LoadAvatar(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Avatar>()
            .FirstOrDefault(a => a != null && a.isHuman && a.isValid);
    }

    private static GameObject CreateModel(
        GameObject source,
        Transform parent,
        string objectName)
    {
        GameObject instance =
            PrefabUtility.InstantiatePrefab(source) as GameObject;

        if (instance == null)
            instance = Object.Instantiate(source);

        instance.name = objectName;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;

        return instance;
    }

    private static Animator ConfigureAnimator(
        GameObject model,
        RuntimeAnimatorController controller,
        Avatar avatar)
    {
        Animator animator = model.GetComponent<Animator>();

        if (animator == null)
            animator = model.GetComponentInChildren<Animator>(true);

        if (animator == null)
            animator = model.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.avatar = avatar;
        animator.applyRootMotion = false;

        return animator;
    }
}
