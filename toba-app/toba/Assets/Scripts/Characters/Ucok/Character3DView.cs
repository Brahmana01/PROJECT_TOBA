using UnityEngine;
using UnityEngine.UI;

public sealed class Character3DView : MonoBehaviour
{
    private const string ConfigPath =
        "Characters/Ucok/Ucok_3D_RuntimeConfig";

    private RawImage output;
    private RenderTexture renderTexture;

    private GameObject characterRoot;
    private GameObject cameraRoot;
    private GameObject lightRoot;

    private Camera renderCamera;
    private Light fillLight;
    private Light renderLight;
    private GameObject fillLightRoot;
    private UcokCharacterRig characterRig;

    public bool IsReady =>
        output != null &&
        renderTexture != null &&
        characterRoot != null &&
        cameraRoot != null &&
        renderCamera != null &&
        renderLight != null &&
        characterRig != null;

    private Transform originalParent;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalSize;
    private Vector2 originalPosition;

    private bool layoutSaved;

    public static Character3DView Create(
        Transform parent,
        string objectName)
    {
        if (parent == null)
            return null;

        GameObject host = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(RawImage)
        );

        host.transform.SetParent(parent, false);

        Character3DView view =
            host.AddComponent<Character3DView>();

        view.Initialize();

        return view;
    }

    private void Initialize()
    {
        output = GetComponent<RawImage>();

        output.raycastTarget = false;
        output.color = Color.white;

        UcokCharacterConfig config =
            Resources.Load<UcokCharacterConfig>(ConfigPath);

        if (config == null || config.Prefab == null)
        {
            Debug.LogError(
                "[Ucok3D] Runtime config atau prefab tidak ditemukan."
            );
            output.color = Color.clear;
            return;
        }

        float slot =
            Mathf.Abs(GetInstanceID() % 1000) * 12f;

        Vector3 origin = new Vector3(
            10000f + slot,
            10000f,
            10000f
        );

        characterRoot = Instantiate(
            config.Prefab,
            origin,
            Quaternion.identity
        );

        int layer = LayerMask.NameToLayer("Character3D");

        if (layer < 0)
        {
            Debug.LogError(
                "[Ucok3D] Layer Character3D belum dibuat."
            );
            return;
        }

        SetLayerRecursively(characterRoot, layer);

        characterRig =
            characterRoot.GetComponent<UcokCharacterRig>();

        if (characterRig == null)
            characterRig =
                characterRoot.GetComponentInChildren<UcokCharacterRig>(true);

        if (characterRig == null)
        {
            Debug.LogError(
                "[Ucok3D] UcokCharacterRig tidak ditemukan."
            );
            return;
        }

        CreateRenderTexture();
        CreateRenderCamera(layer);
        CreateCharacterLight();

        FitCamera();

        output.texture = renderTexture;
        characterRig.PlayIdle();
    }

    private void CreateRenderTexture()
    {
        renderTexture = new RenderTexture(
            512,
            768,
            16,
            RenderTextureFormat.ARGB32
        );

        renderTexture.name =
            "RT_Ucok3D_" + GetInstanceID();

        renderTexture.antiAliasing = 2;
        renderTexture.filterMode = FilterMode.Bilinear;

        renderTexture.Create();
    }

    private void CreateRenderCamera(int layer)
    {
        cameraRoot = new GameObject(
            "UcokRenderCamera_" + GetInstanceID()
        );

        renderCamera = cameraRoot.AddComponent<Camera>();

        renderCamera.clearFlags =
            CameraClearFlags.SolidColor;

        renderCamera.backgroundColor =
            new Color(0f, 0f, 0f, 0f);

        renderCamera.orthographic = true;
        renderCamera.orthographicSize = 1.3f;

        renderCamera.cullingMask = 1 << layer;

        renderCamera.nearClipPlane = 0.01f;
        renderCamera.farClipPlane = 100f;

        renderCamera.allowHDR = false;
        renderCamera.allowMSAA = true;
        renderCamera.useOcclusionCulling = false;

        renderCamera.targetTexture = renderTexture;
    }


    private void CreateCharacterLight()
    {
        // KEY LIGHT: cahaya utama dari depan
        lightRoot = new GameObject(
            "UcokKeyLight_" + GetInstanceID()
        );

        renderLight = lightRoot.AddComponent<Light>();

        renderLight.type = LightType.Directional;
        renderLight.color = Color.white;
        renderLight.intensity = 1.8f;
        renderLight.shadows = LightShadows.None;

        // FILL LIGHT: mengisi bagian yang gelap
        fillLightRoot = new GameObject(
            "UcokFillLight_" + GetInstanceID()
        );

        fillLight = fillLightRoot.AddComponent<Light>();

        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.85f, 0.90f, 1f);
        fillLight.intensity = 0.8f;
        fillLight.shadows = LightShadows.None;
    }

    private void FitCamera()
    {
        Renderer[] renderers =
            characterRoot.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 target =
            bounds.center +
            Vector3.up * (bounds.size.y * 0.04f);

        renderCamera.orthographicSize =
            Mathf.Max(
                0.1f,
                Mathf.Max(bounds.extents.y, bounds.extents.x) * 1.15f
            );

        float distance =
            Mathf.Max(3f, bounds.size.magnitude * 1.5f);

        renderCamera.transform.position =
            target + Vector3.forward * distance;

        renderCamera.transform.LookAt(target);

        // Key Light: dari depan kiri atas
        lightRoot.transform.position =
            target + new Vector3(-2f, 3f, 4f);

        lightRoot.transform.LookAt(target);

        // Fill Light: dari depan kanan
        fillLightRoot.transform.position =
            target + new Vector3(2f, 1.5f, 4f);

        fillLightRoot.transform.LookAt(target);
    }

    private static void SetLayerRecursively(
        GameObject target,
        int layer)
    {
        target.layer = layer;

        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    public void PlayIdle()
    {
        characterRig?.PlayIdle();
    }

    public void PlayThinking()
    {
        characterRig?.PlayThinking();
    }

    public void PlayHappy()
    {
        characterRig?.PlayHappy();
    }

    public void PlayWrong()
    {
        characterRig?.PlayWrong();
    }

    public void PlayVictory()
    {
        characterRig?.PlayVictory();
    }

    public void PlayLevelUp()
    {
        characterRig?.PlayLevelUp();
    }

    public void MoveTo(
        Transform newParent,
        Vector2 size,
        Vector2 position)
    {
        if (newParent == null)
            return;

        RectTransform rt = GetComponent<RectTransform>();

        if (!layoutSaved)
        {
            originalParent = transform.parent;
            originalAnchorMin = rt.anchorMin;
            originalAnchorMax = rt.anchorMax;
            originalPivot = rt.pivot;
            originalSize = rt.sizeDelta;
            originalPosition = rt.anchoredPosition;

            layoutSaved = true;
        }

        transform.SetParent(newParent, false);

        rt.anchorMin = rt.anchorMax =
            new Vector2(0.5f, 0.5f);

        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;

        transform.SetAsLastSibling();
    }

    public void RestoreParent()
    {
        if (!layoutSaved || originalParent == null)
            return;

        transform.SetParent(originalParent, false);

        RectTransform rt = GetComponent<RectTransform>();

        rt.anchorMin = originalAnchorMin;
        rt.anchorMax = originalAnchorMax;
        rt.pivot = originalPivot;
        rt.sizeDelta = originalSize;
        rt.anchoredPosition = originalPosition;

        layoutSaved = false;
        originalParent = null;
    }

    private void OnEnable()
    {
        if (renderCamera != null)
            renderCamera.enabled = true;

        if (renderLight != null)
            renderLight.enabled = true;

        if (fillLight != null)
            fillLight.enabled = true;

        if (characterRoot != null)
            characterRoot.SetActive(true);
    }

    private void OnDisable()
    {
        if (renderCamera != null)
            renderCamera.enabled = false;

        if (renderLight != null)
            renderLight.enabled = false;

        if (fillLight != null)
            fillLight.enabled = false;

        if (characterRoot != null)
            characterRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (renderCamera != null)
            renderCamera.targetTexture = null;

        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }

        if (cameraRoot != null)
            Destroy(cameraRoot);

        if (lightRoot != null)
            Destroy(lightRoot);

        if (fillLightRoot != null)
            Destroy(fillLightRoot);

        if (characterRoot != null)
            Destroy(characterRoot);
    }
}
