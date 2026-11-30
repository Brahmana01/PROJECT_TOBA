
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ConfigureUcokAnimationManager
{
    private const string PREFAB_PATH =
        "Assets/Characters/Ucok/Prefabs/Ucok_Character.prefab";

    [MenuItem("Tools/TOBA/Configure Ucok Animation Manager")]
    public static void Configure()
    {
        GameObject root = null;

        try
        {
            root = PrefabUtility.LoadPrefabContents(PREFAB_PATH);

            if (root == null)
                throw new Exception("Ucok Character Prefab tidak ditemukan.");

            Transform normal =
                root.transform.Find("Ucok_Normal");

            Transform thinking =
                root.transform.Find("Ucok_Thinking");

            if (normal == null || thinking == null)
                throw new Exception("Struktur model Ucok tidak sesuai.");

            Animator normalAnimator =
                normal.GetComponentInChildren<Animator>(true);

            Animator thinkingAnimator =
                thinking.GetComponentInChildren<Animator>(true);

            if (normalAnimator == null || thinkingAnimator == null)
                throw new Exception("Animator karakter tidak ditemukan.");

            Type managerType =
                TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .FirstOrDefault(t =>
                    t.Name == "UcokAnimationManager" && !t.IsAbstract);

            if (managerType == null)
                throw new Exception(
                    "UcokAnimationManager belum berhasil dikompilasi.");

            Component manager =
                root.GetComponent(managerType);

            if (manager == null)
                manager = root.AddComponent(managerType);

            SerializedObject serialized =
                new SerializedObject(manager);

            Assign(serialized, "normalModel", normal.gameObject);
            Assign(serialized, "thinkingModel", thinking.gameObject);
            Assign(serialized, "normalAnimator", normalAnimator);
            Assign(serialized, "thinkingAnimator", thinkingAnimator);

            serialized.ApplyModifiedPropertiesWithoutUndo();

            normal.gameObject.SetActive(true);
            thinking.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "[TOBA] Ucok Animation Manager berhasil dipasang."
            );

            EditorUtility.DisplayDialog(
                "TOBA",
                "Ucok Animation Manager berhasil dikonfigurasi!",
                "OK"
            );
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);

            EditorUtility.DisplayDialog(
                "TOBA Error",
                ex.Message,
                "OK"
            );
        }
        finally
        {
            if (root != null)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Assign(
        SerializedObject serialized,
        string propertyName,
        UnityEngine.Object value)
    {
        SerializedProperty property =
            serialized.FindProperty(propertyName);

        if (property == null)
            throw new Exception(
                "Field tidak ditemukan: " + propertyName);

        property.objectReferenceValue = value;
    }
}
