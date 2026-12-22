using UnityEngine;

public static class GameData
{
    // Deployed Vercel + Neon HTTPS backend URL
    public const string ProductionServerURL = "https://api-duel-arena-beta.vercel.app";

    // Always route all clients (Editor, PC, Android) to the production backend
    public static string serverURL
    {
        get => ProductionServerURL;
        set { }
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
