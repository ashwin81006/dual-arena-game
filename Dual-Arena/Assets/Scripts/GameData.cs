using System.Collections.Generic;
using UnityEngine;

public static class GameData
{
    // Server Config
    private static string _serverURL = "";
    public static string serverURL
    {
        get
        {
            if (string.IsNullOrEmpty(_serverURL))
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                _serverURL = PlayerPrefs.GetString("SERVER_URL", "http://192.168.1.19:3000");
#else
                _serverURL = PlayerPrefs.GetString("SERVER_URL", "http://localhost:3000");
#endif
            }
            return _serverURL;
        }
        set
        {
            _serverURL = value;
            PlayerPrefs.SetString("SERVER_URL", value);
            PlayerPrefs.Save();
        }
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
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
    }
}
