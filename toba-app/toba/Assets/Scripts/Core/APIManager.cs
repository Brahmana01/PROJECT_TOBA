using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using NativeWebSocket;
using System.Collections.Generic;

public class APIManager : MonoBehaviour
{
    public static APIManager Instance;

    [Header("URLs")]
    private string BASE_URL = "http://43.173.13.187/api";
    private string WS_URL = "ws://43.173.13.187/ws";

    private const int DEFAULT_TIMEOUT = 10;

    // WebSocket Battle
    private WebSocket battleSocket;
    private Action<string> battleMessageHandler;

    public void SetBattleMessageHandler(Action<string> handler) { battleMessageHandler = handler; }
    private bool wsConnected;
    private int wsConnectionVersion;

    // ============================================================
    // LIFECYCLE
    // ============================================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Debug.Log("[API] APIManager siap digunakan.");
    }

    private void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (battleSocket == null)
            return;

        try
        {
            battleSocket.DispatchMessageQueue();
        }
        catch (Exception ex)
        {
            // Kegagalan dispatch socket tidak boleh menghentikan Update Unity.
            Debug.LogWarning("[WS] Gagal memproses message queue: " + ex.Message);
        }
#endif
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        Instance = null;
        wsConnectionVersion++;
        wsConnected = false;

        WebSocket socket = battleSocket;
        battleSocket = null;

        if (socket != null)
            CloseSocketAfterDestroy(socket);
    }

    private async void CloseSocketAfterDestroy(WebSocket socket)
    {
        if (socket == null)
            return;

        try
        {
            await socket.Close();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Gagal menutup socket saat cleanup: " + ex.Message);
        }
    }

    private async void OnApplicationQuit()
    {
        wsConnectionVersion++;
        wsConnected = false;

        WebSocket socket = battleSocket;
        battleSocket = null;

        if (socket == null)
            return;

        try
        {
            await socket.Close();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Gagal menutup koneksi saat aplikasi ditutup: " + ex.Message);
        }
    }

    // ============================================================
    // URL CONFIGURATION
    // ============================================================

    public string GetBaseUrl()
    {
        return string.IsNullOrWhiteSpace(BASE_URL)
            ? string.Empty
            : BASE_URL.TrimEnd('/');
    }

    public string GetWsUrl()
    {
        return string.IsNullOrWhiteSpace(WS_URL)
            ? string.Empty
            : WS_URL.TrimEnd('/');
    }


    private bool TryBuildApiUrl(
        string endpoint,
        out string url,
        out string error)
    {
        url = null;
        error = null;

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            error = "Alamat permintaan tidak valid.";
            return false;
        }

        string value = endpoint.Trim();

        // 1. Jika endpoint sudah berupa URL HTTP/HTTPS.
        bool isHttpUrl =
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        if (isHttpUrl)
        {
            Uri absoluteUri;

            if (!Uri.TryCreate(value, UriKind.Absolute, out absoluteUri))
            {
                error = "Alamat server tidak valid.";
                return false;
            }

            url = absoluteUri.ToString();
            return true;
        }

        // 2. Tolak protokol selain HTTP/HTTPS.
        if (value.Contains("://"))
        {
            error = "Protokol alamat server tidak didukung.";
            return false;
        }

        // 3. Periksa BASE_URL.
        if (string.IsNullOrWhiteSpace(BASE_URL))
        {
            error = "Alamat server belum dikonfigurasi.";
            return false;
        }

        string baseUrl = BASE_URL.Trim().TrimEnd('/');

        Uri baseUri;

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp &&
            baseUri.Scheme != Uri.UriSchemeHttps))
        {
            error = "Konfigurasi alamat server tidak valid.";
            return false;
        }

        // 4. Gabungkan BASE_URL dengan endpoint relatif.
        string finalUrl =
            baseUrl + "/" + value.TrimStart('/');

        Uri finalUri;

        if (!Uri.TryCreate(finalUrl, UriKind.Absolute, out finalUri))
        {
            error = "Alamat permintaan tidak dapat dibaca.";
            return false;
        }

        url = finalUri.ToString();
        return true;
    }


    private bool CanStartRequest(Action<string> onError)
    {
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy)
        {
            onError?.Invoke("Layanan API sedang tidak aktif. Silakan coba lagi.");
            return false;
        }

        return true;
    }

    // ============================================================
    // GET REQUEST
    // ============================================================

    public void GetRequest(
        string endpoint,
        Action<string> onSuccess,
        Action<string> onError)
    {
        string url;
        string error;

        if (!TryBuildApiUrl(endpoint, out url, out error))
        {
            onError?.Invoke(error);
            return;
        }

        if (!CanStartRequest(onError))
            return;

        StartCoroutine(SendGet(url, onSuccess, onError));
    }

    // ============================================================
    // GET REQUEST WITH OFFLINE CACHE
    // ============================================================

    public void GetRequestWithCache(
        string endpoint,
        string cachedData,
        Action<string> onSuccess,
        Action<string> onError,
        Action<string> saveFresh = null)
    {
        string url;
        string error;
        if (!TryBuildApiUrl(endpoint, out url, out error))
        {
            onError?.Invoke(error);
            return;
        }
        if (!CanStartRequest(onError)) return;
        StartCoroutine(SendGetWithCache(url, cachedData, onSuccess, onError, saveFresh));
    }

    private IEnumerator SendGetWithCache(
        string url,
        string cachedData,
        Action<string> onSuccess,
        Action<string> onError,
        Action<string> saveFresh)
    {
        bool succeeded = false;
        bool canUseCache = false;
        string responseData = null;
        string failureMessage = null;
        yield return StartCoroutine(SendGet(url,
            response => { succeeded = true; responseData = response; },
            error => { failureMessage = error; },
            (result, status) => { canUseCache = result == UnityWebRequest.Result.ConnectionError || status >= 500; }));
        if (succeeded)
        {
            saveFresh?.Invoke(responseData);
            onSuccess?.Invoke(responseData);
            yield break;
        }
        if (canUseCache && !string.IsNullOrEmpty(cachedData))
        {
            NetworkManager.Instance?.ShowToast("Menampilkan data terakhir tersimpan.", false);
            onSuccess?.Invoke(cachedData);
            yield break;
        }
        onError?.Invoke(string.IsNullOrEmpty(failureMessage)
            ? "Data tidak dapat dimuat. Periksa koneksi internet." : failureMessage);
    }

    // ============================================================
    // GET REQUEST WITH RETRY
    // ============================================================

    public void GetRequestWithRetry(
        string endpoint,
        Transform canvas,
        Action<string> onSuccess,
        Action<string> onError,
        int maxRetry = 3)
    {
        string url;
        string error;

        if (!TryBuildApiUrl(endpoint, out url, out error))
        {
            onError?.Invoke(error);
            return;
        }

        if (!CanStartRequest(onError))
            return;

        maxRetry = Mathf.Max(1, maxRetry);

        StartCoroutine(RetryCoroutine(
            url,
            canvas,
            onSuccess,
            onError,
            maxRetry
        ));
    }

    private IEnumerator RetryCoroutine(
        string url,
        Transform canvas,
        Action<string> onSuccess,
        Action<string> onError,
        int maxRetry)
    {
        for (int attempt = 1; attempt <= maxRetry; attempt++)
        {
            bool succeeded = false;
            string responseData = null;
            string failureMessage = null;

            yield return StartCoroutine(SendGet(
                url,
                response =>
                {
                    succeeded = true;
                    responseData = response;
                },
                error =>
                {
                    failureMessage = error;
                }
            ));

            if (succeeded)
            {
                onSuccess?.Invoke(responseData);
                yield break;
            }

            if (attempt < maxRetry)
            {
                if (canvas != null)
                {
                    NetworkManager.Instance?.ShowToast(
                        "Gagal, mencoba ulang... (" + attempt + "/" + maxRetry + ")",
                        true
                    );
                }

                yield return new WaitForSecondsRealtime(2f);
            }
            else
            {
                onError?.Invoke(
                    string.IsNullOrEmpty(failureMessage)
                        ? "Gagal setelah " + maxRetry + " percobaan."
                        : failureMessage
                );
            }
        }
    }

    // ============================================================
    // GET REQUEST COROUTINE
    // ============================================================

    private IEnumerator SendGet(
        string url,
        Action<string> onSuccess,
        Action<string> onError,
        Action<UnityWebRequest.Result, long> failureStatus = null)
    {
        UnityWebRequest request = null;
        string setupError = null;

        try
        {
            request = UnityWebRequest.Get(url);
        }
        catch (Exception ex)
        {
            setupError = ex.Message;
        }

        if (request == null)
        {
            Debug.LogWarning("[API] GET tidak dapat disiapkan: " + setupError);
            onError?.Invoke("Permintaan ke server tidak dapat disiapkan.");
            yield break;
        }

        using (request)
        {
            if (!TryPrepareRequest(request, DEFAULT_TIMEOUT, out setupError))
            {
                Debug.LogWarning("[API] GET konfigurasi gagal: " + setupError);
                onError?.Invoke("Permintaan ke server tidak dapat disiapkan.");
                yield break;
            }

            UnityWebRequestAsyncOperation operation = null;

            try
            {
                operation = request.SendWebRequest();
            }
            catch (Exception ex)
            {
                setupError = ex.Message;
            }

            if (operation == null)
            {
                Debug.LogWarning("[API] GET gagal dimulai: " + setupError);
                onError?.Invoke("Koneksi ke server gagal dimulai. Silakan coba lagi.");
                yield break;
            }

            string requestToken = PlayerPrefs.GetString("UserToken", string.Empty);
            yield return operation;

            if (request.result == UnityWebRequest.Result.Success)
            {
                string response = request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

                onSuccess?.Invoke(response);
                yield break;
            }

            failureStatus?.Invoke(request.result, request.responseCode);
            LogRequestFailure("GET", request);
            string responseBody = request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty;

            try
            {
                onError?.Invoke(GetFriendlyError(
                    request.result, request.responseCode, request.error, responseBody
                ));
            }
            finally
            {
                if (request.responseCode == 401)
                    HandleInvalidSession(url, requestToken);
            }
        }
    }

    // ============================================================
    // POST REQUEST
    // ============================================================

    public void PostRequest(
        string endpoint,
        string jsonData,
        Action<string> onSuccess,
        Action<string> onError)
    {
        string url;
        string error;

        if (!TryBuildApiUrl(endpoint, out url, out error))
        {
            onError?.Invoke(error);
            return;
        }

        if (string.IsNullOrWhiteSpace(jsonData))
        {
            onError?.Invoke("Data permintaan kosong atau tidak valid.");
            return;
        }

        if (!CanStartRequest(onError))
            return;

        StartCoroutine(SendPost(url, jsonData, onSuccess, onError));
    }

    private IEnumerator SendPost(
        string url,
        string jsonData,
        Action<string> onSuccess,
        Action<string> onError)
    {
        UnityWebRequest request = null;
        string setupError = null;

        try
        {
            request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonData));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
        }
        catch (Exception ex)
        {
            setupError = ex.Message;
        }

        if (request == null || !string.IsNullOrEmpty(setupError))
        {
            if (request != null)
                request.Dispose();

            Debug.LogWarning("[API] POST tidak dapat disiapkan: " + setupError);
            onError?.Invoke("Permintaan ke server tidak dapat disiapkan.");
            yield break;
        }

        using (request)
        {
            if (!TryPrepareRequest(request, DEFAULT_TIMEOUT, out setupError))
            {
                Debug.LogWarning("[API] POST konfigurasi gagal: " + setupError);
                onError?.Invoke("Permintaan ke server tidak dapat disiapkan.");
                yield break;
            }

            UnityWebRequestAsyncOperation operation = null;

            try
            {
                operation = request.SendWebRequest();
            }
            catch (Exception ex)
            {
                setupError = ex.Message;
            }

            if (operation == null)
            {
                Debug.LogWarning("[API] POST gagal dimulai: " + setupError);
                onError?.Invoke("Koneksi ke server gagal dimulai. Silakan coba lagi.");
                yield break;
            }

            string requestToken = PlayerPrefs.GetString("UserToken", string.Empty);
            yield return operation;

            if (request.result == UnityWebRequest.Result.Success)
            {
                string response = request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

                onSuccess?.Invoke(response);
                yield break;
            }

            LogRequestFailure("POST", request);
            string responseBody = request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty;

            try
            {
                onError?.Invoke(GetFriendlyError(
                    request.result, request.responseCode, request.error, responseBody
                ));
            }
            finally
            {
                if (request.responseCode == 401)
                    HandleInvalidSession(url, requestToken);
            }
        }
    }

    // ============================================================
    // REQUEST CONFIGURATION AND ERROR HANDLING
    // ============================================================

    private void HandleInvalidSession(string url, string requestToken)
    {
        if (string.IsNullOrWhiteSpace(requestToken) ||
            requestToken != PlayerPrefs.GetString("UserToken", string.Empty))
            return;

        if (Uri.TryCreate(url, UriKind.Absolute, out Uri uri))
        {
            string path = uri.AbsolutePath.TrimEnd('/');
            if (path.EndsWith("/login", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith("/register", StringComparison.OrdinalIgnoreCase))
                return;
        }

        PlayerSessionState.ClearLocal();
        DisconnectBattleWS();
        var manager = ScreenManager.Instance;
        if (manager != null && manager.canvasTransform != null)
            manager.ChangeScreen(new WelcomeScreen(manager.canvasTransform));
        NetworkManager.Instance?.ShowToast("Sesi tidak valid. Silakan login kembali.", true);
    }

    private bool TryPrepareRequest(
        UnityWebRequest request,
        int timeoutSeconds,
        out string error)
    {
        error = null;

        if (request == null)
        {
            error = "Request object null.";
            return false;
        }

        try
        {
            request.timeout = Mathf.Max(1, timeoutSeconds);

            string token = PlayerPrefs.GetString("UserToken", string.Empty);

            if (!string.IsNullOrWhiteSpace(token))
            {
                request.SetRequestHeader(
                    "Authorization",
                    "Bearer " + token.Trim()
                );
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private void LogRequestFailure(string method, UnityWebRequest request)
    {
        if (request == null)
            return;

        // HTTP/network failure adalah kondisi runtime yang harus ditangani,
        // bukan exception Unity. Gunakan Warning agar tidak menjadi error merah.
        Debug.LogWarning(
            "[API] " + method + " gagal. HTTP=" + request.responseCode +
            ", Result=" + request.result +
            ", Error=" + (string.IsNullOrEmpty(request.error) ? "Tidak diketahui" : request.error)
        );
    }

    private string GetFriendlyError(
        UnityWebRequest.Result result,
        long responseCode,
        string raw,
        string responseBody = null)
    {
        string serverMessage = ExtractServerMessage(responseBody);

        if (result == UnityWebRequest.Result.ConnectionError)
        {
            return "Tidak dapat terhubung ke server. Periksa koneksi internet kamu.";
        }

        if (result == UnityWebRequest.Result.ProtocolError)
        {
            // Untuk error validasi/autentikasi, tampilkan pesan yang memang
            // disediakan backend. Pesan internal dari HTTP 5xx tetap disembunyikan.
            if ((responseCode == 400 || responseCode == 401 ||
                 responseCode == 403 || responseCode == 404 ||
                 responseCode == 409 || responseCode == 410 ||
                 responseCode == 422) &&
                !string.IsNullOrWhiteSpace(serverMessage))
            {
                return serverMessage;
            }

            if (responseCode == 401)
                return "Sesi login tidak valid. Silakan login kembali.";

            if (responseCode == 403)
                return "Kamu tidak memiliki izin untuk melakukan tindakan ini.";

            if (responseCode == 404)
                return "Data atau layanan yang diminta tidak ditemukan.";

            if (responseCode == 429)
                return "Terlalu banyak permintaan. Tunggu sebentar lalu coba lagi.";

            if (responseCode >= 500)
                return "Server sedang mengalami gangguan. Coba lagi nanti.";

            return "Server merespons dengan error. Coba lagi nanti.";
        }

        if (result == UnityWebRequest.Result.DataProcessingError)
        {
            return "Terjadi kesalahan saat memproses respons server.";
        }

        return string.IsNullOrWhiteSpace(raw)
            ? "Terjadi kesalahan saat menghubungi server."
            : raw;
    }

    private string ExtractServerMessage(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return null;

        try
        {
            LoginErrorResponse parsed =
                JsonUtility.FromJson<LoginErrorResponse>(responseBody);

            if (parsed != null && !string.IsNullOrWhiteSpace(parsed.message))
                return parsed.message.Trim();
        }
        catch (Exception)
        {
            // Respons bukan JSON dengan field message; gunakan pesan fallback.
        }

        return null;
    }

    // ============================================================
    // WEBSOCKET BATTLE
    // ============================================================



    public async void ConnectBattleWS(
        string roomCode,
        System.Action<string> onMessage,
        System.Action onConnected,
        System.Action onDisconnected)
    {
        if (battleSocket != null)
        {
            wsConnected = false;
            WebSocket previous = battleSocket;
            battleSocket = null;
            try { await previous.Close(); }
            catch (Exception ex) { Debug.LogWarning("[WS] " + ex.Message); }
        }

        string token = PlayerPrefs.GetString("UserToken", "");

        if (string.IsNullOrWhiteSpace(token))
        {
            Debug.LogError("[WS] UserToken tidak ditemukan.");
            onDisconnected?.Invoke();
            return;
        }

        if (string.IsNullOrWhiteSpace(roomCode))
        {
            Debug.LogError("[WS] RoomCode tidak valid.");
            onDisconnected?.Invoke();
            return;
        }

        string url =
            $"{WS_URL}/battle/{UnityWebRequest.EscapeURL(roomCode)}";

        var headers = new Dictionary<string, string>
        {
            { "Authorization", "Bearer " + token }
        };

        battleMessageHandler = onMessage;
        WebSocket socket = new WebSocket(url, headers);
        battleSocket = socket;

        socket.OnOpen += () =>
        {
            if (battleSocket != socket) return;
            wsConnected = true;
            Debug.Log("[WS] Connected: " + url);
            onConnected?.Invoke();
        };

        socket.OnMessage += bytes =>
        {
            if (battleSocket != socket) return;
            string msg = System.Text.Encoding.UTF8.GetString(bytes);
            InvokeMessage(battleMessageHandler, msg);
        };

        socket.OnError += err =>
        {
            Debug.LogWarning("[WS] Error: " + err);
        };

        socket.OnClose += code =>
        {
            if (battleSocket != socket) return;
            wsConnected = false;
            Debug.Log("[WS] Closed. Code: " + code);
            onDisconnected?.Invoke();
        };

        try
        {
            await socket.Connect();
        }
        catch (System.Exception ex)
        {
            if (battleSocket != socket) return;
            wsConnected = false;
            Debug.LogError("[WS] Connection failed: " + ex.Message);
            onDisconnected?.Invoke();
        }
    }


    public async void SendBattleWSMessage(string json)
    {
        WebSocket socket = battleSocket;

        if (socket == null || !wsConnected || string.IsNullOrWhiteSpace(json))
            return;

        try
        {
            await socket.SendText(json);
        }
        catch (Exception ex)
        {
            if (battleSocket == socket)
                wsConnected = false;

            Debug.LogWarning("[WS] Gagal mengirim pesan battle: " + ex.Message);
        }
    }

    public async void DisconnectBattleWS()
    {
        battleMessageHandler = null;
        WebSocket socket = battleSocket;

        if (socket == null)
        {
            wsConnected = false;
            return;
        }

        wsConnected = false;

        try
        {
            await socket.Close();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Gagal memutus koneksi battle: " + ex.Message);
        }
        finally
        {
            if (battleSocket == socket)
                battleSocket = null;
        }
    }

    public bool IsWSConnected()
    {
        return wsConnected && battleSocket != null;
    }

    // ============================================================
    // SAFE WEBSOCKET CALLBACKS
    // ============================================================

    private void InvokeMessage(Action<string> callback, string message)
    {
        if (callback == null)
            return;

        try
        {
            callback(message);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Callback message gagal: " + ex.Message);
        }
    }

    private void InvokeConnected(Action callback)
    {
        if (callback == null)
            return;

        try
        {
            callback();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Callback connected gagal: " + ex.Message);
        }
    }

    private void InvokeDisconnected(Action callback)
    {
        if (callback == null)
            return;

        try
        {
            callback();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[WS] Callback disconnected gagal: " + ex.Message);
        }
    }
}
