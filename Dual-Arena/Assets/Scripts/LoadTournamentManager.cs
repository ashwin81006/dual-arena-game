using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class LoadTournamentManager : MonoBehaviour
{
    public TMP_Dropdown dropdown;
    public APIManager api;

    List<int> tournamentIDs = new List<int>();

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

        StartCoroutine(LoadTournaments());
    }

    IEnumerator LoadTournaments()
    {
        yield return StartCoroutine(api.GetTournaments());

        if (dropdown != null)
        {
            dropdown.ClearOptions();
            tournamentIDs.Clear();

            List<string> options = new List<string>();

            foreach (var t in api.fetchedTournaments)
            {
                options.Add(t.TournamentName + " (ID: " + t.TournamentID + ")");
                tournamentIDs.Add(t.TournamentID);
            }

            if (options.Count == 0)
            {
                options.Add("No tournaments found");
            }

            dropdown.AddOptions(options);
        }
    }

    public void GoNext()
    {
        if (dropdown == null || tournamentIDs.Count == 0 || dropdown.value >= tournamentIDs.Count)
            return;

        int index = dropdown.value;
        int tId = tournamentIDs[index];

        GameData.currentTournamentID = tId;
        GameData.tournamentName = dropdown.options[index].text;
        GameData.isTournamentMode = true;

        StartCoroutine(CheckTournamentAndLoad(tId));
    }

    IEnumerator CheckTournamentAndLoad(int tournamentId)
    {
        string username = string.IsNullOrEmpty(GameData.currentUser) ? "Player" : GameData.currentUser;

        // Try to join if in lobby, or load bracket
        yield return StartCoroutine(api.GetOnlineTournamentStatus(tournamentId, (res) =>
        {
            if (res != null && res.success && res.status == "lobby")
            {
                // Join the lobby
                StartCoroutine(api.JoinOnlineTournament(tournamentId, username, (joined, msg) =>
                {
                    GameData.isTournamentHost = (res.host == username);
                    SceneManager.LoadScene("PlayerSelectionScene");
                }));
            }
            else
            {
                SceneManager.LoadScene("TournamentMatchScene");
            }
        }));
    }

    public void Back()
    {
        SceneManager.LoadScene("TournamentSelect");
    }
}
