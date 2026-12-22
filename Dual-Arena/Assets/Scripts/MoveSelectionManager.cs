using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using TMPro;

public class MoveSelectionManager : MonoBehaviour
{
    public List<int> player1Moves = new List<int>();
    public List<int> player2Moves = new List<int>();
    public List<int> myMoves = new List<int>();

    public TextMeshProUGUI statusText;
    public bool simulationRunning = false;
    public bool movesSubmitted = false;

    private APIManager api;
    private RoundManager roundManager;
    private Coroutine pollCoroutine;
    private bool isSyncingRoom = false;

    public void SelectLight() => RegisterMove(0);
    public void SelectHeavy() => RegisterMove(1);
    public void SelectBlock() => RegisterMove(2);

    string MoveName(int move)
    {
        if (move == 0) return "Light";
        if (move == 1) return "Heavy";
        if (move == 2) return "Block";
        return "?";
    }

    void Start()
    {
        api = FindFirstObjectByType<APIManager>();
        if (api == null)
        {
            GameObject apiObj = new GameObject("APIManager");
            api = apiObj.AddComponent<APIManager>();
        }

        roundManager = FindFirstObjectByType<RoundManager>();

        ResetTurn();

        // Start room connection polling
        pollCoroutine = StartCoroutine(PollRoomRoutine());
    }

    void OnDestroy()
    {
        if (pollCoroutine != null)
        {
            StopCoroutine(pollCoroutine);
        }
    }

    IEnumerator PollRoomRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);

            if (string.IsNullOrEmpty(GameData.currentRoomCode) || (roundManager != null && roundManager.IsMatchEnded))
            {
                if (roundManager != null && roundManager.IsMatchEnded) yield break;
                continue;
            }

            bool matchFinished = false;
            yield return StartCoroutine(api.GetOnlineRoomStatus(GameData.currentRoomCode, (res) =>
            {
                matchFinished = HandleRoomStatus(res);
            }));

            if (matchFinished)
            {
                yield break;
            }
        }
    }

    IEnumerator SyncRoomImmediate()
    {
        if (isSyncingRoom || api == null || string.IsNullOrEmpty(GameData.currentRoomCode)) yield break;
        if (roundManager != null && roundManager.IsMatchEnded) yield break;

        isSyncingRoom = true;
        yield return StartCoroutine(api.GetOnlineRoomStatus(GameData.currentRoomCode, (res) =>
        {
            HandleRoomStatus(res);
        }));
        isSyncingRoom = false;
    }

    bool HandleRoomStatus(OnlineRoomStatusResponse res)
    {
        if (res == null || !res.success) return false;

        if (roundManager != null && roundManager.IsMatchEnded)
        {
            return true;
        }

        // Check if match ended by opponent quitting / disconnecting
        if (res.status == "finished" && !string.IsNullOrEmpty(res.disconnectedUser))
        {
            if (statusText != null)
            {
                statusText.text = res.disconnectedUser + " left the match!\n<color=green>" + res.winner + " wins by default!</color>";
            }
            if (roundManager != null)
            {
                roundManager.SetButtons(false);
                roundManager.ShowResult(res.winner, res.disconnectedUser + " Left Match");
            }
            return true;
        }

        // Sync map if different
        if (res.mapId >= 0 && GameData.selectedMap != res.mapId)
        {
            GameData.selectedMap = res.mapId;
            if (roundManager != null) roundManager.UpdateMapBackground();
        }

        // 1. If host and waiting for guest to join
        if (GameData.isHost && (string.IsNullOrEmpty(GameData.player2Name) || GameData.player2Name.Contains("Waiting")))
        {
            if (!string.IsNullOrEmpty(res.guest))
            {
                GameData.player2Name = res.guest;
                if (roundManager != null)
                {
                    roundManager.UpdatePlayerNameLabels();
                    roundManager.SetButtons(true);
                }
                if (statusText != null) statusText.text = "<color=#FCA5A5><b>" + res.guest + "</b></color> joined! Choose 3 moves (0/3)";
            }
        }

        // 2. If moves submitted, check if both are locked in
        if (movesSubmitted && !simulationRunning)
        {
            if (res.bothSubmitted && res.p1Moves != null && res.p2Moves != null)
            {
                player1Moves = new List<int>(res.p1Moves);
                player2Moves = new List<int>(res.p2Moves);

                simulationRunning = true;
                movesSubmitted = false;
                if (statusText != null) statusText.text = "Both moves locked in! Simulating battle...";

                if (roundManager != null)
                {
                    roundManager.StartSimulation();
                }
            }
        }

        return false;
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused)
        {
            StartCoroutine(SyncRoomImmediate());
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            StartCoroutine(SyncRoomImmediate());
        }
    }

    void RegisterMove(int move)
    {
        if (simulationRunning || movesSubmitted || (roundManager != null && roundManager.IsMatchEnded))
            return;

        myMoves.Add(move);
        statusText.text = "Move " + myMoves.Count + "/3: " + MoveName(move);

        if (myMoves.Count == 3)
        {
            movesSubmitted = true;
            if (roundManager != null)
            {
                roundManager.SetButtons(false);
            }

            statusText.text = "Moves locked! Waiting for opponent...";
            StartCoroutine(SubmitMovesRoutine());
        }
    }

    IEnumerator SubmitMovesRoutine()
    {
        int roundNum = roundManager != null ? roundManager.roundNumber : 1;
        yield return StartCoroutine(api.SubmitOnlineMoves(
            GameData.currentRoomCode,
            GameData.myUsername,
            myMoves,
            roundNum,
            (success, bothSubmitted) =>
            {
                if (bothSubmitted)
                {
                    Debug.Log("Both submitted! Poller will fetch moves immediately.");
                }
            }
        ));
    }

    public void ResetTurn()
    {
        simulationRunning = false;
        movesSubmitted = false;
        myMoves.Clear();
        player1Moves.Clear();
        player2Moves.Clear();

        bool waitingForOpponent = GameData.isHost && (string.IsNullOrEmpty(GameData.player2Name) || GameData.player2Name.Contains("Waiting"));

        if (waitingForOpponent)
        {
            if (statusText != null)
            {
                statusText.text = "ROOM CODE: <color=yellow><b>" + GameData.currentRoomCode + "</b></color>\n<size=80%>Waiting for opponent to connect...</size>";
            }
            if (roundManager != null) roundManager.SetButtons(false);
        }
        else
        {
            int r = roundManager != null ? roundManager.roundNumber : 1;
            if (statusText != null)
            {
                statusText.text = "Round " + r + ": Choose 3 Moves (0/3)";
            }
            if (roundManager != null) roundManager.SetButtons(true);
        }
    }

    void OnApplicationQuit()
    {
        if (api != null && !string.IsNullOrEmpty(GameData.currentRoomCode) && !string.IsNullOrEmpty(GameData.currentUser))
        {
            StartCoroutine(api.LeaveOnlineRoom(GameData.currentRoomCode, GameData.currentUser));
        }
    }
}
