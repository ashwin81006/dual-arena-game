using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerSelectionManager : MonoBehaviour
{
    public Transform leftColumn;
    public Transform rightColumn;
    public GameObject playerRowPrefab;
    public GameObject registerPanel;

    public List<string> selectedPlayers = new List<string>();
    public PasswordManager passwordManager;
    public int totalPlayers = 4;
    private int lockedPlayers = 0;

    public Button nextButton;
    public TextMeshProUGUI titleText;
    public APIManager api;

    private Coroutine lobbyPollRoutine;
    private List<PlayerRow> spawnedRows = new List<PlayerRow>();

    [System.Serializable]
    public class MatchSend
    {
        public string player1;
        public string player2;
        public int roundNumber;
        public int matchOrder;
    }

    [System.Serializable]
    public class MatchWrapper
    {
        public List<MatchSend> matches;
    }

    void Start()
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

        totalPlayers = GameData.tournamentPlayerCount > 0 ? GameData.tournamentPlayerCount : 4;

        if (titleText == null)
        {
            Transform tObj = transform.Find("TitleText");
            if (tObj != null) titleText = tObj.GetComponent<TextMeshProUGUI>();
        }

        if (titleText != null)
        {
            titleText.text = "TOURNAMENT LOBBY (ID: " + GameData.currentTournamentID + ")\n<size=60%>" + GameData.tournamentName + "</size>";
        }

        CreateSlots(totalPlayers);

        if (nextButton != null)
        {
            TextMeshProUGUI btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                btnText.text = GameData.isTournamentHost ? "Start Tournament" : "Waiting for Host...";
            }
            nextButton.interactable = false;
        }

        lobbyPollRoutine = StartCoroutine(PollLobbyRoutine());
    }

    void OnDestroy()
    {
        if (lobbyPollRoutine != null)
        {
            StopCoroutine(lobbyPollRoutine);
        }
    }

    void CreateSlots(int count)
    {
        spawnedRows.Clear();
        foreach (Transform child in leftColumn) Destroy(child.gameObject);
        foreach (Transform child in rightColumn) Destroy(child.gameObject);

        int half = Mathf.CeilToInt(count / 2f);

        for (int i = 0; i < count; i++)
        {
            Transform parent = (i < half) ? leftColumn : rightColumn;
            GameObject rowObj = Instantiate(playerRowPrefab, parent);
            PlayerRow row = rowObj.GetComponentInChildren<PlayerRow>();
            row.SetOnlinePlayer(i + 1, "", false);
            row.manager = this;
            spawnedRows.Add(row);
        }
    }

    IEnumerator PollLobbyRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);

            if (GameData.currentTournamentID <= 0)
                continue;

            yield return StartCoroutine(api.GetOnlineTournamentStatus(GameData.currentTournamentID, (res) =>
            {
                if (res != null && res.success)
                {
                    UpdateLobbyUI(res);

                    // If tournament has started, go to TournamentMatchScene
                    if (res.status == "in_progress")
                    {
                        Debug.Log("🚀 Tournament started! Moving to bracket scene...");
                        SceneManager.LoadScene("TournamentMatchScene");
                    }
                }
            }));
        }
    }

    void UpdateLobbyUI(OnlineTournamentStatusResponse res)
    {
        if (res.players == null) return;

        selectedPlayers.Clear();
        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (i < res.players.Length)
            {
                string p = res.players[i];
                selectedPlayers.Add(p);
                bool isHost = (p == res.host);
                spawnedRows[i].SetOnlinePlayer(i + 1, p, isHost);
            }
            else
            {
                spawnedRows[i].SetOnlinePlayer(i + 1, "", false);
            }
        }

        // Host can start when at least 2 players have joined (or when full)
        if (nextButton != null)
        {
            if (GameData.isTournamentHost)
            {
                nextButton.interactable = (res.players.Length >= 2);
                TextMeshProUGUI btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = "Start Tournament (" + res.players.Length + "/" + res.totalPlayers + ")";
                }
            }
            else
            {
                nextButton.interactable = false;
                TextMeshProUGUI btnText = nextButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = "Waiting for Host (" + res.players.Length + "/" + res.totalPlayers + ")";
                }
            }
        }
    }

    public void OnNextPressed()
    {
        // Host clicked Start Tournament!
        if (GameData.isTournamentHost)
        {
            StartCoroutine(StartTournamentRoutine());
        }
    }

    IEnumerator StartTournamentRoutine()
    {
        if (nextButton != null) nextButton.interactable = false;

        bool started = false;
        yield return StartCoroutine(api.StartOnlineTournament(GameData.currentTournamentID, GameData.currentUser, (success) =>
        {
            started = success;
        }));

        if (started)
        {
            Debug.Log("✅ Tournament started by host!");
            SceneManager.LoadScene("TournamentMatchScene");
        }
        else
        {
            Debug.LogError("❌ Failed to start tournament");
            if (nextButton != null) nextButton.interactable = true;
        }
    }

    public void AddPlayer(string username)
    {
        if (!selectedPlayers.Contains(username))
        {
            selectedPlayers.Add(username);
        }
    }

    public void OpenRegister()
    {
        if (registerPanel != null) registerPanel.SetActive(true);
    }

    public void CloseRegister()
    {
        if (registerPanel != null) registerPanel.SetActive(false);
    }

    public void RefreshUsers()
    {
        // Handled by poller
    }

    public void GoBack()
    {
        SceneManager.LoadScene("TournamentScene");
    }

    public void OnPlayerLocked()
    {
        lockedPlayers++;
        if (lockedPlayers >= totalPlayers && nextButton != null)
        {
            nextButton.interactable = true;
        }
    }
}
