#if UNITY_EDITOR

using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BuildUcokMetallicSmoothness
{
    private const string TextureFolder =
        "Assets/Characters/Ucok/Materials/Textures";

    private const string MaterialPath =
        "Assets/Characters/Ucok/Materials/tripo_mat_abf8e0ed.mat";

    private const string OutputPath =
        "Assets/Characters/Ucok/Materials/Textures/ucok_metallic_smoothness.png";

    [MenuItem("TOBA/Characters/Build Ucok Metallic Smoothness Map")]
    public static void Build()
    {
        try
        {
            string metallicPath = FindTexture("ucok_metallic");
            string roughnessPath = FindTexture("ucok_roughness");

            int mw, mh, rw, rh;

            Color32[] metallic = ReadPixels(
                metallicPath, out mw, out mh);

            Color32[] roughness = ReadPixels(
                roughnessPath, out rw, out rh);

            int width = Mathf.Max(mw, rw);
            int height = Mathf.Max(mh, rh);

            Color32[] result = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = width > 1 ? (float)x / (width - 1) : 0;
                    float v = height > 1 ? (float)y / (height - 1) : 0;

                    Color32 metal = Sample(
                        metallic, mw, mh, u, v);

                    Color32 rough = Sample(
                        roughness, rw, rh, u, v);

                    byte smoothness = (byte)(255 - rough.r);

                    result[y * width + x] = new Color32(
                        metal.r,
                        metal.g,
                        metal.b,
                        smoothness
                    );
                }
            }

            Texture2D combined = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false,
                true
            );

            combined.SetPixels32(result);
            combined.Apply();

            Directory.CreateDirectory(
                Path.GetDirectoryName(OutputPath));

            File.WriteAllBytes(
                OutputPath,
                combined.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(combined);

            AssetDatabase.ImportAsset(
                OutputPath,
                ImportAssetOptions.ForceUpdate);

            TextureImporter outputImporter =
                AssetImporter.GetAtPath(OutputPath) as TextureImporter;

            if (outputImporter == null)
                throw new Exception("Output texture gagal diimpor.");

            outputImporter.sRGBTexture = false;
            outputImporter.alphaSource =
                TextureImporterAlphaSource.FromInput;
            outputImporter.alphaIsTransparency = false;
            outputImporter.textureCompression =
                TextureImporterCompression.Uncompressed;

            outputImporter.SaveAndReimport();

            AssignToMaterial();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "TOBA",
                "Metallic + Smoothness Map berhasil dibuat dan dipasang!",
                "OK");

            Debug.Log(
                "[TOBA] Ucok Metallic Smoothness Map berhasil dibuat: "
                + OutputPath);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);

            EditorUtility.DisplayDialog(
                "TOBA ERROR",
                ex.Message,
                "OK");
        }
    }

    private static string FindTexture(string fileName)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:Texture2D",
            new[] { TextureFolder });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) == fileName)
                return path;
        }

        throw new Exception(
            "Tekstur tidak ditemukan: " + fileName);
    }

    private static Color32[] ReadPixels(
        string path,
        out int width,
        out int height)
    {
        TextureImporter importer =
            AssetImporter.GetAtPath(path) as TextureImporter;

        if (importer == null)
            throw new Exception("Texture Importer tidak ditemukan: " + path);

        bool oldReadable = importer.isReadable;
        bool oldSRGB = importer.sRGBTexture;
        TextureImporterCompression oldCompression =
            importer.textureCompression;

        try
        {
            importer.isReadable = true;
            importer.sRGBTexture = false;
            importer.textureCompression =
                TextureImporterCompression.Uncompressed;

            importer.SaveAndReimport();

            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            if (texture == null)
                throw new Exception("Gagal membaca tekstur: " + path);

            width = texture.width;
            height = texture.height;

            return texture.GetPixels32();
        }
        finally
        {
            importer =
                AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer != null)
            {
                importer.isReadable = oldReadable;
                importer.sRGBTexture = oldSRGB;
                importer.textureCompression = oldCompression;

                importer.SaveAndReimport();
            }
        }
    }

    private static Color32 Sample(
        Color32[] pixels,
        int width,
        int height,
        float u,
        float v)
    {
        float px = u * (width - 1);
        float py = v * (height - 1);

        int x0 = Mathf.FloorToInt(px);
        int y0 = Mathf.FloorToInt(py);

        int x1 = Mathf.Min(x0 + 1, width - 1);
        int y1 = Mathf.Min(y0 + 1, height - 1);

        Color c00 = pixels[y0 * width + x0];
        Color c10 = pixels[y0 * width + x1];
        Color c01 = pixels[y1 * width + x0];
        Color c11 = pixels[y1 * width + x1];

        Color bottom = Color.Lerp(c00, c10, px - x0);
        Color top = Color.Lerp(c01, c11, px - x0);

        return Color.Lerp(bottom, top, py - y0);
    }

    private static void AssignToMaterial()
    {
        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

        Texture2D combined =
            AssetDatabase.LoadAssetAtPath<Texture2D>(OutputPath);

        if (material == null || combined == null)
            throw new Exception("Material atau hasil tekstur tidak ditemukan.");

        if (!material.HasProperty("_MetallicGlossMap") ||
            !material.HasProperty("_SmoothnessTextureChannel"))
        {
            throw new Exception(
                "Material tidak mendukung Metallic + Smoothness Map URP Lit.");
        }

        material.SetTexture("_MetallicGlossMap", combined);

        // Smoothness diambil dari Alpha Metallic Map.
        material.SetFloat("_SmoothnessTextureChannel", 0f);
        material.SetFloat("_Smoothness", 1f);

        material.EnableKeyword("_METALLICSPECGLOSSMAP");

        EditorUtility.SetDirty(material);
    }
}

#endif
