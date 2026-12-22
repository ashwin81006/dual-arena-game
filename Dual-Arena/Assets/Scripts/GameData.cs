using System.Collections.Generic;
using UnityEngine;

public static class GameData
{
    // Replace with your deployed HTTPS backend URL before exporting public release builds
    public const string ProductionServerURL = "https://api.yourdomain.com";
    private const string DefaultLocalUrl = "http://localhost:3000";
    private const string DefaultLanUrl = "http://172.26.228.170:3000";
    private const string StaleLanUrl = "http://192.168.1.19:3000";

    // Server Config
    private static string _serverURL = "";
    public static string serverURL
    {
        get
        {
            if (string.IsNullOrEmpty(_serverURL))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
#if UNITY_ANDROID && !UNITY_EDITOR
                _serverURL = PlayerPrefs.GetString("SERVER_URL", DefaultLanUrl);
                if (_serverURL == StaleLanUrl) _serverURL = DefaultLanUrl;
#else
                _serverURL = PlayerPrefs.GetString("SERVER_URL", DefaultLocalUrl);
#endif
#else
                // In release builds, prefer the configured public HTTPS endpoint and ignore stale local PlayerPrefs IPs
                bool hasConfiguredProdUrl = !string.IsNullOrEmpty(ProductionServerURL)
                    && !ProductionServerURL.Contains("yourdomain.com");
                if (hasConfiguredProdUrl)
                {
                    _serverURL = ProductionServerURL.TrimEnd('/');
                }
                else
                {
#if UNITY_ANDROID
                    _serverURL = PlayerPrefs.GetString("SERVER_URL", DefaultLanUrl);
                    if (_serverURL == StaleLanUrl) _serverURL = DefaultLanUrl;
#else
                    _serverURL = PlayerPrefs.GetString("SERVER_URL", DefaultLocalUrl);
#endif
                }
#endif
            }
            return _serverURL;
        }
        set
        {
            _serverURL = NormalizeServerUrl(value);
            PlayerPrefs.SetString("SERVER_URL", _serverURL);
            PlayerPrefs.Save();
        }
    }

    public static string NormalizeServerUrl(string raw)
    {
        string url = (raw ?? "").Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(url)) return DefaultLanUrl;

        if (!url.StartsWith("http://") && !url.StartsWith("https://"))
        {
            url = "http://" + url;
        }

        // If user entered just an IP/hostname without port and uses http://, append :3000
        if (url.StartsWith("http://"))
        {
            string hostPart = url.Substring(7);
            if (!hostPart.Contains(":") && !hostPart.Contains("/"))
            {
                url += ":3000";
            }
        }

        return url;
    }

    // Player & Match Data
    public static string player1Name = "";
    public static string player2Name = "";
    public static int selectedMap = 0;
    public static string currentUser = "";
    public static string myUsername = "";
    public static string currentRoomCode = "";
    public static string currentUserToken = ""; // JWT token stored after login
    public static bool isHost = false;
    public static bool isOnlineMatch = true;
    public static bool is1v1LobbyMode = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnforceLandscapeOrientation()
    {
        Application.runInBackground = true;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
    }
}
