using UnityEngine;
using UnityEngine.UI;

public sealed class Character3DView : MonoBehaviour
{
    private const string ConfigPath =
        "Characters/Ucok/Ucok_3D_RuntimeConfig";

    private const string ThinkingConfigPath =
        "Characters/Ucok/Ucok_Thinking_3D_RuntimeConfig";

    private RawImage output;
    private RenderTexture renderTexture;

    private GameObject characterRoot;
    private GameObject cameraRoot;
    private GameObject lightRoot;
    private GameObject fillLightRoot;

    private Camera renderCamera;
    private Light renderLight;
    private Light fillLight;

    private UcokCharacterRig characterRig;

    // Thinking is loaded only when PlayThinking() is first called.
    private GameObject thinkingCharacterRoot;
    private UcokCharacterRig thinkingCharacterRig;
    private bool isThinkingActive;

    public bool IsThinkingReady =>
        thinkingCharacterRoot != null &&
        thinkingCharacterRig != null;

    public bool IsReady =>
        output != null &&
        renderTexture != null &&
        characterRoot != null &&
        cameraRoot != null &&
        renderCamera != null &&
        renderLight != null &&
        fillLight != null &&
        characterRig != null;

    private Transform originalParent;
    private Vector2 originalAnchorMin;
    private Vector2 originalAnchorMax;
    private Vector2 originalPivot;
    private Vector2 originalSize;
    private Vector2 originalPosition;
    private Vector3 originalLocalScale;
    private Vector3 originalLocalEulerAngles;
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
                "[Ucok3D] Runtime config atau prefab normal tidak ditemukan."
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
            output.color = Color.clear;
            return;
        }

        SetLayerRecursively(characterRoot, layer);

        characterRig =
            characterRoot.GetComponent<UcokCharacterRig>();

        if (characterRig == null)
        {
            characterRig =
                characterRoot.GetComponentInChildren<UcokCharacterRig>(true);
        }

        if (characterRig == null)
        {
            Debug.LogError(
                "[Ucok3D] UcokCharacterRig pada prefab normal tidak ditemukan."
            );
            output.color = Color.clear;
            return;
        }

        CreateRenderTexture();
        CreateRenderCamera(layer);
        CreateCharacterLight();
        FitCamera();

        output.texture = renderTexture;
        isThinkingActive = false;

        characterRoot.SetActive(true);
        characterRig.PlayIdle();
    }

    // =========================================================
    // LAZY LOAD THINKING MODEL
    // =========================================================

    private bool EnsureThinkingCharacter()
    {
        if (IsThinkingReady)
            return true;

        if (characterRoot == null || renderCamera == null)
        {
            Debug.LogError(
                "[Ucok3D] Model normal atau kamera belum siap untuk memuat Thinking."
            );
            return false;
        }

        UcokCharacterConfig thinkingConfig =
            Resources.Load<UcokCharacterConfig>(ThinkingConfigPath);

        if (thinkingConfig == null || thinkingConfig.Prefab == null)
        {
            Debug.LogError(
                "[Ucok3D] Thinking Runtime Config atau Prefab tidak ditemukan."
            );
            return false;
        }

        thinkingCharacterRoot = Instantiate(
            thinkingConfig.Prefab,
            characterRoot.transform.position,
            characterRoot.transform.rotation
        );

        thinkingCharacterRoot.name = "Ucok_Thinking_RuntimeInstance";

        int layer = LayerMask.NameToLayer("Character3D");

        if (layer < 0)
        {
            Debug.LogError(
                "[Ucok3D] Layer Character3D tidak ditemukan saat memuat Thinking."
            );
            Destroy(thinkingCharacterRoot);
            thinkingCharacterRoot = null;
            return false;
        }

        SetLayerRecursively(thinkingCharacterRoot, layer);

        thinkingCharacterRig =
            thinkingCharacterRoot.GetComponent<UcokCharacterRig>();

        if (thinkingCharacterRig == null)
        {
            thinkingCharacterRig =
                thinkingCharacterRoot.GetComponentInChildren<UcokCharacterRig>(true);
        }

        if (thinkingCharacterRig == null)
        {
            Debug.LogError(
                "[Ucok3D] UcokCharacterRig pada prefab Thinking tidak ditemukan."
            );
            Destroy(thinkingCharacterRoot);
            thinkingCharacterRoot = null;
            return false;
        }

        // Aktifkan sebentar agar bounds Renderer Thinking terhitung,
        // lalu sesuaikan kamera untuk kedua model dan sembunyikan lagi.
        thinkingCharacterRoot.SetActive(true);
        FitCamera();
        thinkingCharacterRoot.SetActive(false);

        Debug.Log(
            "[Ucok3D] Model Thinking berhasil dimuat secara lazy loading."
        );

        return true;
    }

    // =========================================================
    // RENDER TEXTURE AND CAMERA
    // =========================================================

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
        renderCamera.clearFlags = CameraClearFlags.SolidColor;
        renderCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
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

    // =========================================================
    // CHARACTER LIGHTING
    // =========================================================

    private void CreateCharacterLight()
    {
        // KEY LIGHT: cahaya utama dari depan.
        lightRoot = new GameObject(
            "UcokKeyLight_" + GetInstanceID()
        );

        renderLight = lightRoot.AddComponent<Light>();
        renderLight.type = LightType.Directional;
        renderLight.color = Color.white;
        renderLight.intensity = 1.8f;
        renderLight.shadows = LightShadows.None;

        // FILL LIGHT: mengisi bagian yang gelap.
        fillLightRoot = new GameObject(
            "UcokFillLight_" + GetInstanceID()
        );

        fillLight = fillLightRoot.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.85f, 0.90f, 1f);
        fillLight.intensity = 0.8f;
        fillLight.shadows = LightShadows.None;
    }

    // =========================================================
    // CAMERA FITTING
    // =========================================================

    private void FitCamera()
    {
        if (characterRoot == null || renderCamera == null)
            return;

        Renderer[] renderers =
            characterRoot.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        // Jika Thinking sudah dimuat, gabungkan bounds-nya
        // agar kedua model memakai framing kamera yang sesuai.
        if (thinkingCharacterRoot != null)
        {
            Renderer[] thinkingRenderers =
                thinkingCharacterRoot.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in thinkingRenderers)
                bounds.Encapsulate(renderer.bounds);
        }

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

        // Key Light: depan kiri atas.
        lightRoot.transform.position =
            target + new Vector3(-2f, 3f, 4f);

        lightRoot.transform.LookAt(target);

        // Fill Light: depan kanan.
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

    // =========================================================
    // CHARACTER SWITCHING
    // =========================================================

    private void ActivateNormalCharacter()
    {
        isThinkingActive = false;

        if (characterRoot != null)
            characterRoot.SetActive(true);

        if (thinkingCharacterRoot != null)
            thinkingCharacterRoot.SetActive(false);
    }

    public void PlayIdle()
    {
        ActivateNormalCharacter();
        characterRig?.PlayIdle();
    }

    public void PlayThinking()
    {
        if (!EnsureThinkingCharacter())
        {
            ActivateNormalCharacter();
            characterRig?.PlayIdle();
            return;
        }

        isThinkingActive = true;

        if (characterRoot != null)
            characterRoot.SetActive(false);

        thinkingCharacterRoot.SetActive(true);
        thinkingCharacterRig.PlayThinking();
    }

    public void PlayHappy()
    {
        ActivateNormalCharacter();
        characterRig?.PlayHappy();
    }

    public void PlayWrong()
    {
        ActivateNormalCharacter();
        characterRig?.PlayWrong();
    }

    public void PlayVictory()
    {
        ActivateNormalCharacter();
        characterRig?.PlayVictory();
    }

    public void PlayLevelUp()
    {
        ActivateNormalCharacter();
        characterRig?.PlayLevelUp();
    }

    // =========================================================
    // UI LAYOUT TRANSFER
    // =========================================================

    public void MoveTo(
        Transform newParent,
        Vector2 size,
        Vector2 position)
    {
        if (newParent == null)
            return;

        RectTransform rect = GetComponent<RectTransform>();

        if (rect == null)
            return;

        if (!layoutSaved)
        {
            originalParent = transform.parent;
            originalAnchorMin = rect.anchorMin;
            originalAnchorMax = rect.anchorMax;
            originalPivot = rect.pivot;
            originalSize = rect.sizeDelta;
            originalPosition = rect.anchoredPosition;
            originalLocalScale = transform.localScale;
            originalLocalEulerAngles = transform.localEulerAngles;
            layoutSaved = true;
        }

        transform.SetParent(newParent, false);

        rect.anchorMin = rect.anchorMax =
            new Vector2(0.5f, 0.5f);

        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        transform.localScale = Vector3.one;
        transform.localEulerAngles = Vector3.zero;
        transform.SetAsLastSibling();
    }

    public void RestoreParent()
    {
        if (!layoutSaved || originalParent == null)
            return;

        transform.SetParent(originalParent, false);

        RectTransform rect = GetComponent<RectTransform>();

        if (rect != null)
        {
            rect.anchorMin = originalAnchorMin;
            rect.anchorMax = originalAnchorMax;
            rect.pivot = originalPivot;
            rect.sizeDelta = originalSize;
            rect.anchoredPosition = originalPosition;
        }

        transform.localScale = originalLocalScale;
        transform.localEulerAngles = originalLocalEulerAngles;

        layoutSaved = false;
        originalParent = null;
    }

    // =========================================================
    // ENABLE / DISABLE LIFECYCLE
    // =========================================================

    private void OnEnable()
    {
        if (renderCamera != null)
            renderCamera.enabled = true;

        if (renderLight != null)
            renderLight.enabled = true;

        if (fillLight != null)
            fillLight.enabled = true;

        // Pulihkan model yang terakhir aktif, bukan selalu model normal.
        if (characterRoot != null)
            characterRoot.SetActive(!isThinkingActive);

        if (thinkingCharacterRoot != null)
            thinkingCharacterRoot.SetActive(isThinkingActive);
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

        if (thinkingCharacterRoot != null)
            thinkingCharacterRoot.SetActive(false);
    }

    // =========================================================
    // CLEANUP
    // =========================================================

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

        if (thinkingCharacterRoot != null)
            Destroy(thinkingCharacterRoot);
    }
}
