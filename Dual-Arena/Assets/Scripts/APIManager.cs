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
    public string rulesJSON;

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
        AddAuthHeader(req);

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
        AddAuthHeader(req);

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
        AddAuthHeader(req);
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
        AddAuthHeader(req);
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
        AddAuthHeader(req);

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
        AddAuthHeader(req);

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
        AddAuthHeader(req);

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

    public IEnumerator GetMostUsedMove(string username)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/mostUsedMove/" + UnityWebRequest.EscapeURL(username));
        yield return www.SendWebRequest();

        lastMoveJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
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
        string jsonBody = "{\"username\":\"" + username + "\",\"password\":\"" + password + "\"}";
        UnityWebRequest www = new UnityWebRequest(baseURL + "/auth/login", "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        www.uploadHandler = new UploadHandlerRaw(bodyRaw);
        www.downloadHandler = new DownloadHandlerBuffer();
        www.SetRequestHeader("Content-Type", "application/json");

        yield return www.SendWebRequest();

        if (www.result == UnityWebRequest.Result.Success)
        {
            string text = www.downloadHandler.text;
            lastLoginSuccess = text.Contains("\"success\":true");

            if (lastLoginSuccess)
            {
                // Extract JWT token from response
                int tokenStart = text.IndexOf("\"token\":\"");
                if (tokenStart >= 0)
                {
                    tokenStart += 9; // skip past "token":"
                    int tokenEnd = text.IndexOf("\"", tokenStart);
                    if (tokenEnd > tokenStart)
                    {
                        GameData.currentUserToken = text.Substring(tokenStart, tokenEnd - tokenStart);
                        Debug.Log("✅ JWT token stored.");
                    }
                }
            }
        }
        else
        {
            lastLoginSuccess = false;
            Debug.LogError("❌ Login failed: " + www.error);
        }
    }

    // Helper: add Authorization header if token is available
    private void AddAuthHeader(UnityWebRequest req)
    {
        if (!string.IsNullOrEmpty(GameData.currentUserToken))
            req.SetRequestHeader("Authorization", "Bearer " + GameData.currentUserToken);
    }

    public IEnumerator GetPlayerStats(string username)
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/playerStats/" + UnityWebRequest.EscapeURL(username));
        yield return www.SendWebRequest();

        lastPlayerStatsJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
    }

    public IEnumerator GetTopPlayers()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/topPlayers");
        yield return www.SendWebRequest();

        topPlayersJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
    }

    public IEnumerator GetMatchHistory()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/matchHistory");
        yield return www.SendWebRequest();

        matchHistoryJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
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

        mostPlayedMapJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
    }

    public IEnumerator GetWinRate()
    {
        UnityWebRequest www = UnityWebRequest.Get(baseURL + "/stats/winRate");
        yield return www.SendWebRequest();

        winRateJSON = (www.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(www.downloadHandler.text))
            ? www.downloadHandler.text
            : "[]";
    }
}
