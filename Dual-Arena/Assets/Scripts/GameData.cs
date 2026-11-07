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
    public static bool isHost = false;
    public static bool isOnlineMatch = true;
    public static bool is1v1LobbyMode = false;

    // Tournament Data
    public static int tournamentPlayerCount = 4;
    public static string lastWinner = "";
    public static bool isTournamentMode = false;
    public static List<string> tournamentPlayers = new List<string>();
    public static List<MatchData> tournamentMatches = new List<MatchData>();
    public static bool winnerProcessed = false;
    public static int tournamentMatchIndex = 0;
    public static string tournamentWinner = "";
    public static string tournamentName = "";
    public static bool tournamentFinished = false;
    public static int currentTournamentID = 0;
    public static int currentRound = 1;
    public static bool nextRoundGenerated = false;
    public static bool isTournamentHost = false;
    public static bool isTournamentJoinMode = false;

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
