using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TournamentBracketManager : MonoBehaviour
{
    public TextMeshProUGUI lbracketText;
    public TextMeshProUGUI rbracketText;
    public TextMeshProUGUI bracketText;
    public TextMeshProUGUI matchInfoText;
    public TextMeshProUGUI nametext;

    public GameObject nextButton;
    public GameObject mmButton;
    public APIManager api;

    private Coroutine pollRoutine;
    private OnlineTournamentMatchInfo currentOnlineMatch = null;
    private bool isMyTurn = false;

    IEnumerator Start()
    {
        if (api == null)
        {
            api = FindFirstObjectByType<APIManager>();
            if (api == null)
            {
                GameObject apiObj = new GameObject("APIManager");
                api = apiObj.AddComponent<APIManager>();
            }
        }

        if (nametext != null)
        {
            nametext.text = "Tournament: " + GameData.tournamentName + " (ID: " + GameData.currentTournamentID + ")";
        }

        yield return StartCoroutine(RefreshBracket());

        pollRoutine = StartCoroutine(PollBracketRoutine());
    }

    void OnDestroy()
    {
        if (pollRoutine != null)
        {
            StopCoroutine(pollRoutine);
        }
    }

    IEnumerator PollBracketRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(1.5f);

            if (GameData.tournamentFinished)
                yield break;

            yield return StartCoroutine(RefreshBracket());
        }
    }

    IEnumerator RefreshBracket()
    {
        if (GameData.currentTournamentID <= 0)
            yield break;

        OnlineTournamentStatusResponse statusRes = null;
        yield return StartCoroutine(api.GetOnlineTournamentStatus(GameData.currentTournamentID, (res) =>
        {
            statusRes = res;
        }));

        if (statusRes == null || !statusRes.success)
        {
            // Fallback to DB matches if online status is null
            yield return StartCoroutine(FetchFromDB());
            yield break;
        }

        GameData.tournamentName = statusRes.name;
        GameData.currentRound = statusRes.currentRound;
        GameData.tournamentMatchIndex = statusRes.currentMatchIndex;

        if (statusRes.status == "completed" || !string.IsNullOrEmpty(statusRes.winner))
        {
            GameData.tournamentFinished = true;
            GameData.tournamentWinner = statusRes.winner;

            if (nextButton != null) nextButton.SetActive(false);
            if (bracketText != null) bracketText.text = "🏆 TOURNAMENT OVER!";
            if (matchInfoText != null) matchInfoText.text = "CHAMPION:\n<b><color=yellow>" + statusRes.winner + "</color></b>";
            yield break;
        }

        // Build MatchData list from online matches
        GameData.tournamentMatches.Clear();
        if (statusRes.matches != null)
        {
            foreach (var m in statusRes.matches)
            {
                MatchData match = new MatchData();
                match.player1 = m.player1;
                match.player2 = m.player2;
                match.winner = m.winner;
                GameData.tournamentMatches.Add(match);
            }
        }

        currentOnlineMatch = statusRes.currentMatch;
        if (currentOnlineMatch == null && statusRes.matches != null && statusRes.matches.Length > statusRes.currentMatchIndex)
        {
            currentOnlineMatch = statusRes.matches[statusRes.currentMatchIndex];
        }
        DisplayBracket(statusRes.matches);
        UpdateCurrentMatchInfo(currentOnlineMatch);
    }

    IEnumerator FetchFromDB()
    {
        yield return StartCoroutine(api.GetTournamentMatches(GameData.currentTournamentID));
        if (api.fetchedMatches == null || api.fetchedMatches.Count == 0)
            yield break;

        int latestRound = -1;
        foreach (var m in api.fetchedMatches)
        {
            if (m.RoundNumber > latestRound) latestRound = m.RoundNumber;
        }
        GameData.currentRound = latestRound;

        GameData.tournamentMatches.Clear();
        foreach (var m in api.fetchedMatches)
        {
            if (m.RoundNumber == latestRound)
            {
                MatchData match = new MatchData();
                match.player1 = m.Player1;
                match.player2 = m.Player2;
                match.winner = m.Winner;
                GameData.tournamentMatches.Add(match);
            }
        }

        DisplayBracketLegacy();
    }

    void DisplayBracket(OnlineTournamentMatchInfo[] matches)
    {
        if (matches == null || matches.Length == 0) return;

        string roundName = GetRoundName(GameData.currentRound);
        if (bracketText != null) bracketText.text = roundName + "\n\n";
        if (lbracketText != null) lbracketText.text = "";
        if (rbracketText != null) rbracketText.text = "";

        int matchCount = matches.Length;
        int half = Mathf.CeilToInt(matchCount / 2f);

        for (int i = 0; i < matchCount; i++)
        {
            var m = matches[i];
            string p1 = GetColoredName(m.player1, m.winner);
            string p2 = GetColoredName(m.player2, m.winner);

            string matchText = "M" + (i + 1) + "\n" + p1 + " vs " + p2 + "\n\n";

            if (i == GameData.tournamentMatchIndex)
            {
                matchText = "<b><color=yellow>" + matchText + "</color></b>";
            }

            if (i < half)
            {
                if (lbracketText != null) lbracketText.text += matchText;
            }
            else
            {
                if (rbracketText != null) rbracketText.text += matchText;
            }
        }
    }

    void DisplayBracketLegacy()
    {
        int matchCount = GameData.tournamentMatches.Count;
        string roundName = GetRoundName(GameData.currentRound);
        if (bracketText != null) bracketText.text = roundName + "\n\n";
        if (lbracketText != null) lbracketText.text = "";
        if (rbracketText != null) rbracketText.text = "";

        int half = Mathf.CeilToInt(matchCount / 2f);
        for (int i = 0; i < matchCount; i++)
        {
            var m = GameData.tournamentMatches[i];
            string p1 = GetColoredName(m.player1, m.winner);
            string p2 = GetColoredName(m.player2, m.winner);

            string matchText = "M" + (i + 1) + "\n" + p1 + " vs " + p2 + "\n\n";
            if (i == GameData.tournamentMatchIndex)
            {
                matchText = "<b><color=yellow>" + matchText + "</color></b>";
            }

            if (i < half)
            {
                if (lbracketText != null) lbracketText.text += matchText;
            }
            else
            {
                if (rbracketText != null) rbracketText.text += matchText;
            }
        }
    }

    void UpdateCurrentMatchInfo(OnlineTournamentMatchInfo match)
    {
        if (match == null)
        {
            if (matchInfoText != null) matchInfoText.text = "Waiting for match...";
            if (nextButton != null) nextButton.SetActive(false);
            return;
        }

        string roundName = GetRoundName(GameData.currentRound);
        string currentDeviceUser = GameData.currentUser;

        bool isP1 = (currentDeviceUser == match.player1);
        bool isP2 = (currentDeviceUser == match.player2);
        isMyTurn = isP1 || isP2;

        if (matchInfoText != null)
        {
            matchInfoText.text = "Next Game:\n" + roundName + " - Match " + (GameData.tournamentMatchIndex + 1) + "\n" +
                match.player1 + " vs " + match.player2;

            if (isMyTurn)
            {
                matchInfoText.text += "\n\n<b><color=green>⚔️ IT'S YOUR TURN TO DUEL! ⚔️</color></b>";
            }
            else
            {
                matchInfoText.text += "\n\n<color=cyan>Match in progress. Waiting for results...</color>";
            }
        }

        if (nextButton != null)
        {
            nextButton.SetActive(true);
            Button btn = nextButton.GetComponent<Button>();
            if (btn != null) btn.interactable = isMyTurn;

            TextMeshProUGUI btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                btnText.text = isMyTurn ? "Start Match" : "Waiting for Match...";
            }
        }
    }

    string GetColoredName(string player, string winner)
    {
        if (string.IsNullOrEmpty(winner))
            return player;

        if (player == winner)
            return "<color=green>" + player + "</color>";

        return "<color=red>" + player + "</color>";
    }

    string GetRoundName(int roundNumber)
    {
        if (roundNumber == 4) return "Round of 16";
        if (roundNumber == 3) return "Quarter Final";
        if (roundNumber == 2) return "Semi Final";
        if (roundNumber == 1) return "Final";
        return "Round " + roundNumber;
    }

    public void StartMatch()
    {
        if (currentOnlineMatch == null)
        {
            if (GameData.tournamentMatches != null && GameData.tournamentMatches.Count > GameData.tournamentMatchIndex)
            {
                var legacyM = GameData.tournamentMatches[GameData.tournamentMatchIndex];
                GameData.player1Name = legacyM.player1;
                GameData.player2Name = legacyM.player2;
                GameData.currentRoomCode = "TRN-" + GameData.currentTournamentID + "-" + GameData.tournamentMatchIndex;
                GameData.isHost = (GameData.currentUser == legacyM.player1);
                SceneManager.LoadScene("MapSelection");
                return;
            }
            return;
        }

        GameData.player1Name = currentOnlineMatch.player1;
        GameData.player2Name = currentOnlineMatch.player2;
        GameData.currentRoomCode = string.IsNullOrEmpty(currentOnlineMatch.roomCode)
            ? ("TRN-" + GameData.currentTournamentID + "-" + GameData.tournamentMatchIndex)
            : currentOnlineMatch.roomCode;

        GameData.isHost = (GameData.currentUser == currentOnlineMatch.player1);

        if (GameData.isHost)
        {
            SceneManager.LoadScene("MapSelection");
        }
        else
        {
            SceneManager.LoadScene("DualScene");
        }
    }

    public void mm()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
