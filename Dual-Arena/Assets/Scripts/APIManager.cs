using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System.Text;

[System.Serializable]
public class Wrapper
{
    public List<RoundDataSend> rounds;
}

[System.Serializable]
public class CreateRoomResponse
{
    public bool success;
    public string roomCode;
    public string message;
}

[System.Serializable]
public class JoinRoomResponse
{
    public bool success;
    public string message;
    public OnlineRoomStatusResponse room;
}

[System.Serializable]
public class OnlineRoomStatusResponse
{
    public bool success;
    public string roomCode;
    public string host;
    public string guest;
    public int mapId;
    public string status;
    public int currentRound;
    public bool hostSubmitted;
    public bool guestSubmitted;
    public bool bothSubmitted;
    public int[] p1Moves;
    public int[] p2Moves;
    public int p1HP;
    public int p2HP;
    public string winner;
    public string disconnectedUser;
}

[System.Serializable]
public class SubmitMovesResponse
{
    public bool success;
    public bool bothSubmitted;
    public string message;
}

[System.Serializable]
public class OnlineTournamentMatchInfo
{
    public string player1;
    public string player2;
    public string winner;
    public int roundNumber;
    public int matchOrder;
    public string roomCode;
}

[System.Serializable]
public class OnlineTournamentStatusResponse
{
    public bool success;
    public int tournamentId;
    public string name;
    public int totalPlayers;
    public string host;
    public string[] players;
    public string status;
    public int currentRound;
    public int currentMatchIndex;
    public OnlineTournamentMatchInfo[] matches;
    public OnlineTournamentMatchInfo currentMatch;
    public string winner;
    public string message;
}

[System.Serializable]
public class CreateTournamentResponse
{
    public bool success;
    public int tournamentId;
    public string message;
}

public class APIManager : MonoBehaviour
{
    public string baseURL => GameData.serverURL;

    public bool lastLoginSuccess;
    public bool lastRegisterSuccess;
    public OnlineRoomStatusResponse lastJoinedRoom;
    public string lastPlayerStatsJSON;
    public string lastMoveJSON;
    public string topPlayersJSON;
    public string matchHistoryJSON;
    public string mostPlayedMapJSON;
    public string winRateJSON;
    public int createdTournamentID;
    public string rulesJSON;
    public string tournamentStatsJSON;

    [System.Serializable]
    public class Tournament
    {
        public int TournamentID;
        public string TournamentName;
    }

    [System.Serializable]
    public class TournamentListWrapper
    {
        public List<Tournament> tournaments;
    }

    public List<Tournament> fetchedTournaments = new List<Tournament>();

    [System.Serializable]
    public class TournamentMatch
    {
        public string Player1;
        public string Player2;
        public string Winner;
        public int RoundNumber;
        public int MatchOrder;
    }

    [System.Serializable]
    public class MatchListWrapper
    {
        public List<TournamentMatch> matches;
    }

    public List<TournamentMatch> fetchedMatches = new List<TournamentMatch>();
    public List<string> fetchedUsers = new List<string>();

    [System.Serializable]
    public class User
    {
        public string Username;
    }

    [System.Serializable]
    public class UserListWrapper
    {
        public List<User> users;
    }

    // =================================================================
    // ONLINE 1V1 ROOM API
    // =================================================================

    public IEnumerator CreateOnlineRoom(string host, int mapId, System.Action<bool, string> callback)
    {
        string jsonBody = "{\"host\":\"" + host + "\",\"mapId\":" + mapId + "}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/create", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            CreateRoomResponse res = JsonUtility.FromJson<CreateRoomResponse>(req.downloadHandler.text);
            callback?.Invoke(res.success, res.roomCode);
        }
        else
        {
            Debug.LogError("❌ CreateOnlineRoom failed: " + req.error);
            callback?.Invoke(false, "");
        }
    }

    public IEnumerator JoinOnlineRoom(string guest, string roomCode, System.Action<bool, string> callback)
    {
        string jsonBody = "{\"guest\":\"" + guest + "\",\"roomCode\":\"" + roomCode + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/join", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            JoinRoomResponse res = JsonUtility.FromJson<JoinRoomResponse>(req.downloadHandler.text);
            lastJoinedRoom = res.room;
            callback?.Invoke(res.success, res.message);
        }
        else
        {
            Debug.LogError("❌ JoinOnlineRoom failed: " + req.error);
            callback?.Invoke(false, req.error);
        }
    }

    public IEnumerator LeaveOnlineRoom(string roomCode, string username)
    {
        string jsonBody = "{\"username\":\"" + username + "\",\"roomCode\":\"" + roomCode + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/leave", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        yield return req.SendWebRequest();
    }

    public IEnumerator GetOnlineRoomStatus(string roomCode, System.Action<OnlineRoomStatusResponse> callback)
    {
        string url = baseURL + "/online/room/status/" + roomCode;
        if (!string.IsNullOrEmpty(GameData.currentUser))
        {
            url += "?user=" + UnityWebRequest.EscapeURL(GameData.currentUser);
        }
        UnityWebRequest req = UnityWebRequest.Get(url);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            OnlineRoomStatusResponse res = JsonUtility.FromJson<OnlineRoomStatusResponse>(req.downloadHandler.text);
            callback?.Invoke(res);
        }
        else
        {
            callback?.Invoke(null);
        }
    }

    public IEnumerator SubmitOnlineMoves(string roomCode, string username, List<int> moves, int round, System.Action<bool, bool> callback)
    {
        string movesJson = "[" + string.Join(",", moves) + "]";
        string jsonBody = "{\"roomCode\":\"" + roomCode + "\",\"username\":\"" + username + "\",\"moves\":" + movesJson + ",\"round\":" + round + "}";

        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/submitMoves", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            SubmitMovesResponse res = JsonUtility.FromJson<SubmitMovesResponse>(req.downloadHandler.text);
            callback?.Invoke(res.success, res.bothSubmitted);
        }
        else
        {
            Debug.LogError("❌ SubmitOnlineMoves failed: " + req.error);
            callback?.Invoke(false, false);
        }
    }

    public IEnumerator AdvanceOnlineRound(string roomCode, int round, int p1HP, int p2HP, System.Action<bool> callback)
    {
        string jsonBody = "{\"roomCode\":\"" + roomCode + "\",\"round\":" + round + ",\"p1HP\":" + p1HP + ",\"p2HP\":" + p2HP + "}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/nextRound", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();
        callback?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    public IEnumerator FinishOnlineMatch(string roomCode, string winner, System.Action<bool> callback)
    {
        string jsonBody = "{\"roomCode\":\"" + roomCode + "\",\"winner\":\"" + winner + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/room/finishMatch", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();
        callback?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    // =================================================================
    // ONLINE TOURNAMENT API
    // =================================================================

    public IEnumerator CreateOnlineTournament(string name, int totalPlayers, string host, System.Action<bool, int> callback)
    {
        string jsonBody = "{\"name\":\"" + name + "\",\"totalPlayers\":" + totalPlayers + ",\"host\":\"" + host + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/tournament/create", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            CreateTournamentResponse res = JsonUtility.FromJson<CreateTournamentResponse>(req.downloadHandler.text);
            createdTournamentID = res.tournamentId;
            callback?.Invoke(res.success, res.tournamentId);
        }
        else
        {
            Debug.LogError("❌ CreateOnlineTournament failed: " + req.error);
            callback?.Invoke(false, 0);
        }
    }

    public IEnumerator JoinOnlineTournament(int tournamentId, string username, System.Action<bool, string> callback)
    {
        string jsonBody = "{\"tournamentId\":" + tournamentId + ",\"username\":\"" + username + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/tournament/join", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            string text = req.downloadHandler.text;
            bool success = text.Contains("\"success\":true");
            callback?.Invoke(success, text);
        }
        else
        {
            Debug.LogError("❌ JoinOnlineTournament failed: " + req.error);
            callback?.Invoke(false, req.error);
        }
    }

    public IEnumerator GetOnlineTournamentStatus(int tournamentId, System.Action<OnlineTournamentStatusResponse> callback)
    {
        UnityWebRequest req = UnityWebRequest.Get(baseURL + "/online/tournament/status/" + tournamentId);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            OnlineTournamentStatusResponse res = JsonUtility.FromJson<OnlineTournamentStatusResponse>(req.downloadHandler.text);
            callback?.Invoke(res);
        }
        else
        {
            callback?.Invoke(null);
        }
    }

    public IEnumerator StartOnlineTournament(int tournamentId, string username, System.Action<bool> callback)
    {
        string jsonBody = "{\"tournamentId\":" + tournamentId + ",\"username\":\"" + username + "\"}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/tournament/start", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();
        callback?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    public IEnumerator ReportOnlineTournamentMatch(int tournamentId, int matchIndex, string winner, int roundNumber, System.Action<bool> callback)
    {
        string jsonBody = "{\"tournamentId\":" + tournamentId + ",\"matchIndex\":" + matchIndex + ",\"winner\":\"" + winner + "\",\"roundNumber\":" + roundNumber + "}";
        UnityWebRequest req = new UnityWebRequest(baseURL + "/online/tournament/reportMatch", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");

        yield return req.SendWebRequest();
        callback?.Invoke(req.result == UnityWebRequest.Result.Success);
    }

    // =================================================================
    // ORIGINAL ENDPOINTS (PRESERVED)
    // =================================================================

    public IEnumerator GetRules(string type)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/rules/" + type);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            rulesJSON = www.downloadHandler.text;
        }
        else
        {
            Debug.LogError("Failed to fetch rules");
        }
    }

    public IEnumerator GetTournamentMatches(int tournamentId)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/tournament/getMatches/" + tournamentId);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            string json = www.downloadHandler.text;
            MatchListWrapper wrapper = JsonUtility.FromJson<MatchListWrapper>("{\"matches\":" + json + "}");
            fetchedMatches = wrapper.matches;
        }
        else
        {
            Debug.LogError("❌ Failed to fetch matches: " + www.error);
        }
    }

    public IEnumerator GetTournamentStats()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/tournamentStats");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            tournamentStatsJSON = www.downloadHandler.text;
        }
        else
        {
            Debug.LogError("❌ Failed to get tournament stats: " + www.error);
            tournamentStatsJSON = "[]";
        }
    }

    public IEnumerator GetTournaments()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/tournament/getTournaments");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            string json = www.downloadHandler.text;
            TournamentListWrapper wrapper = JsonUtility.FromJson<TournamentListWrapper>("{\"tournaments\":" + json + "}");
            fetchedTournaments = wrapper.tournaments;
        }
        else
        {
            Debug.LogError("❌ Error fetching tournaments: " + www.error);
        }
    }

    public IEnumerator CreateTournament(string name, int playerCount)
    {
        WWWForm form = new WWWForm();
        form.AddField("name", name);
        form.AddField("playerCount", playerCount);

        UnityWebRequest www = UnityWebRequest.Post(baseURL + "/tournament/createTournament", form);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            string json = www.downloadHandler.text;
            createdTournamentID = int.Parse(json.Split(':')[2].Replace("}", "").Trim());
        }
        else
        {
            Debug.LogError("❌ CreateTournament failed: " + www.error);
        }
    }

    public IEnumerator SaveTournamentMatch(int tournamentId, int matchIndex, string winner)
    {
        WWWForm form = new WWWForm();
        form.AddField("tournamentId", tournamentId);
        form.AddField("matchIndex", matchIndex);
        form.AddField("winner", winner);
        form.AddField("roundNumber", GameData.currentRound);

        using (UnityWebRequest www = UnityWebRequest.Post(baseURL + "/tournament/saveMatch", form))
        {
            yield return www.SendWebRequest();
            if (www.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("❌ SaveTournamentMatch failed: " + www.error);
            }
        }
    }

    public IEnumerator GetMostUsedMove(string username)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/mostUsedMove/" + username);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            lastMoveJSON = www.downloadHandler.text;
        }
    }

    public IEnumerator SaveMatchWithRounds(string p1, string p2, string winner, int mapId, List<RoundDataSend> rounds)
    {
        Wrapper w = new Wrapper();
        w.rounds = rounds;
        string json = JsonUtility.ToJson(w);

        WWWForm form = new WWWForm();
        form.AddField("player1", p1);
        form.AddField("player2", p2);
        form.AddField("winner", winner);
        form.AddField("mapId", mapId);
        form.AddField("rounds", json);

        UnityWebRequest www = UnityWebRequest.Post(baseURL + "/match/saveMatch", form);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            Debug.Log("Match + Rounds saved!");
        }
        else
        {
            Debug.Log("Error: " + www.error);
        }
    }

    public IEnumerator SaveMatch(string p1, string p2, string winner, int mapId)
    {
        WWWForm form = new WWWForm();
        form.AddField("player1", p1);
        form.AddField("player2", p2);
        form.AddField("winner", winner);
        form.AddField("mapId", mapId);

        UnityWebRequest www = UnityWebRequest.Post(baseURL + "/match/saveMatch", form);
        yield return www.SendWebRequest();
    }

    public IEnumerator Login(string username, string password)
    {
        WWWForm form = new WWWForm();
        form.AddField("username", username);
        form.AddField("password", password);

        UnityWebRequest www = UnityWebRequest.Post(baseURL + "/auth/login", form);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            lastLoginSuccess = www.downloadHandler.text.Contains("true");
        }
        else
        {
            lastLoginSuccess = false;
        }
    }

    public IEnumerator GetPlayerStats(string username)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/playerStats/" + username);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            lastPlayerStatsJSON = www.downloadHandler.text;
        }
    }

    public IEnumerator GetTopPlayers()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/topPlayers");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            topPlayersJSON = www.downloadHandler.text;
        }
    }

    public IEnumerator GetMatchHistory()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/matchHistory");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            matchHistoryJSON = www.downloadHandler.text;
        }
    }

    public IEnumerator GetUsers()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/auth/users");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            string json = www.downloadHandler.text;
            UserListWrapper wrapper = JsonUtility.FromJson<UserListWrapper>("{\"users\":" + json + "}");

            fetchedUsers.Clear();
            if (wrapper != null && wrapper.users != null)
            {
                foreach (var u in wrapper.users)
                {
                    fetchedUsers.Add(u.Username);
                }
            }
        }
    }

    public IEnumerator Register(string username, string password)
    {
        WWWForm form = new WWWForm();
        form.AddField("username", username);
        form.AddField("password", password);

        UnityWebRequest www = UnityWebRequest.Post(baseURL + "/auth/register", form);
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            lastRegisterSuccess = www.downloadHandler.text.Contains("true");
        }
        else
        {
            lastRegisterSuccess = false;
        }
    }

    public IEnumerator GetMostPlayedMap()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/mostPlayedMap");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            mostPlayedMapJSON = www.downloadHandler.text;
        }
    }

    public IEnumerator GetWinRate()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/winRate");
        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            winRateJSON = www.downloadHandler.text;
        }
    }
}
