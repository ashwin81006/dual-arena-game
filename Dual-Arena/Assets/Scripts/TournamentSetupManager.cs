using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class TournamentSetupManager : MonoBehaviour
{
    public TMP_Dropdown playerCountDropdown;
    public TMP_InputField tournName;
    public TextMeshProUGUI stat;
    public APIManager api;

    void Start()
    {
        // Must be logged in to access tournaments!
        if (string.IsNullOrEmpty(GameData.currentUser))
        {
            SceneManager.LoadScene("LoginScreen");
            return;
        }

        if (api == null)
        {
            api = FindFirstObjectByType<APIManager>();
            if (api == null)
            {
                GameObject apiObj = new GameObject("APIManager");
                api = apiObj.AddComponent<APIManager>();
            }
        }

        SetupModeUI();
    }

    void SetupModeUI()
    {
        // Differentiate Create Mode vs Join Mode in TournamentScene
        if (tournName == null) return; // If on TournamentSelect scene, tournName is null

        if (GameData.isTournamentJoinMode)
        {
            // JOIN TOURNAMENT MODE
            Transform titleObj = transform.parent?.Find("TitleText") ?? transform.Find("TitleText");
            if (titleObj != null)
            {
                TextMeshProUGUI t = titleObj.GetComponent<TextMeshProUGUI>();
                if (t != null) t.text = "Join Tournament";
            }

            Transform labelObj = transform.parent?.Find("TitleText (1)");
            if (labelObj != null)
            {
                TextMeshProUGUI l = labelObj.GetComponent<TextMeshProUGUI>();
                if (l != null) l.text = "Enter Tournament ID:";
            }

            if (tournName.placeholder != null)
            {
                TextMeshProUGUI ph = tournName.placeholder.GetComponent<TextMeshProUGUI>();
                if (ph != null) ph.text = "Enter Tournament ID (e.g. 1)...";
            }

            if (playerCountDropdown != null)
            {
                // Hide or disable player count dropdown in join mode
                playerCountDropdown.gameObject.SetActive(false);
                Transform dropdownLabel = transform.parent?.Find("Text (TMP) (1)");
                if (dropdownLabel != null) dropdownLabel.gameObject.SetActive(false);
            }

            Transform nextBtnObj = transform.parent?.Find("Button (1)");
            if (nextBtnObj != null)
            {
                TextMeshProUGUI btnTxt = nextBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnTxt != null) btnTxt.text = "Join";
            }

            if (stat != null)
            {
                stat.text = "Logged in as: " + GameData.currentUser + "\nEnter the Tournament ID to join.";
                stat.color = Color.white;
            }
        }
        else
        {
            // CREATE TOURNAMENT MODE
            Transform titleObj = transform.parent?.Find("TitleText") ?? transform.Find("TitleText");
            if (titleObj != null)
            {
                TextMeshProUGUI t = titleObj.GetComponent<TextMeshProUGUI>();
                if (t != null) t.text = "Create Tournament";
            }

            if (playerCountDropdown != null)
            {
                playerCountDropdown.gameObject.SetActive(true);
            }

            Transform nextBtnObj = transform.parent?.Find("Button (1)");
            if (nextBtnObj != null)
            {
                TextMeshProUGUI btnTxt = nextBtnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnTxt != null) btnTxt.text = "Next";
            }

            if (stat != null)
            {
                stat.text = "Host: " + GameData.currentUser;
                stat.color = Color.green;
            }
        }
    }

    public void OnNext()
    {
        if (string.IsNullOrWhiteSpace(tournName.text))
        {
            if (stat != null)
            {
                stat.text = GameData.isTournamentJoinMode ? "Enter Tournament ID!" : "Enter tournament name!";
                stat.color = Color.red;
            }
            return;
        }

        string input = tournName.text.Trim();

        if (GameData.isTournamentJoinMode)
        {
            // Join Mode: Parse ID and join online tournament
            int tId = 0;
            if (input.StartsWith("TRN-", System.StringComparison.OrdinalIgnoreCase))
            {
                string[] parts = input.Split('-');
                if (parts.Length > 1) int.TryParse(parts[1], out tId);
            }
            else
            {
                int.TryParse(input, out tId);
            }

            if (tId <= 0)
            {
                if (stat != null)
                {
                    stat.text = "Invalid Tournament ID. Enter a number!";
                    stat.color = Color.red;
                }
                return;
            }

            StartCoroutine(JoinOnlineTournamentRoutine(tId));
        }
        else
        {
            // Create Mode: Create new online tournament
            int count = GetSelectedCount();
            GameData.tournamentPlayerCount = count;
            GameData.tournamentName = input;
            GameData.isTournamentMode = true;
            GameData.isTournamentHost = true;

            StartCoroutine(CreateOnlineTournamentRoutine(input, count, GameData.currentUser));
        }
    }

    IEnumerator JoinOnlineTournamentRoutine(int tId)
    {
        if (stat != null)
        {
            stat.text = "Joining tournament " + tId + "...";
            stat.color = Color.yellow;
        }

        bool joined = false;
        string msg = "";

        yield return StartCoroutine(api.JoinOnlineTournament(tId, GameData.currentUser, (success, message) =>
        {
            joined = success;
            msg = message;
        }));

        if (joined)
        {
            GameData.currentTournamentID = tId;
            GameData.isTournamentHost = false;
            GameData.isTournamentMode = true;

            // Fetch tournament details
            yield return StartCoroutine(api.GetOnlineTournamentStatus(tId, (res) =>
            {
                if (res != null && res.success)
                {
                    GameData.tournamentName = res.name;
                    GameData.tournamentPlayerCount = res.totalPlayers;
                    GameData.isTournamentHost = (res.host == GameData.currentUser);
                }
            }));

            SceneManager.LoadScene("PlayerSelectionScene");
        }
        else
        {
            if (stat != null)
            {
                stat.text = "Failed to join: " + (string.IsNullOrEmpty(msg) ? "Tournament not found or full" : msg);
                stat.color = Color.red;
            }
        }
    }

    IEnumerator CreateOnlineTournamentRoutine(string name, int count, string host)
    {
        if (stat != null)
        {
            stat.text = "Creating online tournament...";
            stat.color = Color.yellow;
        }

        bool created = false;
        int tId = 0;

        yield return StartCoroutine(api.CreateOnlineTournament(name, count, host, (success, id) =>
        {
            created = success;
            tId = id;
        }));

        if (created)
        {
            GameData.currentTournamentID = tId;
            Debug.Log("🎯 Online Tournament created with ID: " + tId);
            SceneManager.LoadScene("PlayerSelectionScene");
        }
        else
        {
            if (stat != null)
            {
                stat.text = "Failed to create tournament. Check server connection!";
                stat.color = Color.red;
            }
        }
    }

    int GetSelectedCount()
    {
        if (playerCountDropdown == null) return 4;

        switch (playerCountDropdown.value)
        {
            case 0: return 4;
            case 1: return 8;
            case 2: return 16;
        }
        return 4;
    }

    // Called by "Create Tournament" button on TournamentSelect
    public void onNew()
    {
        GameData.isTournamentJoinMode = false;
        SceneManager.LoadScene("TournamentScene");
    }

    // Called by "Join Tournament" button on TournamentSelect
    public void onJoin()
    {
        GameData.isTournamentJoinMode = true;
        SceneManager.LoadScene("TournamentScene");
    }

    // Legacy fallback: redirects to onJoin() since Load Tournament was removed
    public void onLoad()
    {
        onJoin();
    }

    public void bak()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void bak1()
    {
        SceneManager.LoadScene("TournamentSelect");
    }
}
