using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

#region DATA CLASSES

[System.Serializable]
public class PlayerStats
{
    public string Username;
    public int TotalMatches;
    public int Wins;
    public int Losses;
    public float WinRate;
}

[System.Serializable]
public class PlayerStatsWrapper
{
    public PlayerStats[] array;
}

[System.Serializable]
public class MoveData
{
    public string MoveType;
    public int UsageCount;
}

[System.Serializable]
public class MoveWrapper
{
    public MoveData[] array;
}

#endregion

public class PlayerStatsUI : MonoBehaviour
{
    public APIManager api;

    public TMP_Dropdown usernameDropdown;
    public TMP_InputField passwordInput;

    public GameObject statsPanel;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI statusText;

    void Start()
    {
        if (api == null)
        {
            api = FindFirstObjectByType<APIManager>();
        }

        SetupProfilePanelLayout();
        DuelArenaUITheme.ApplyThemeToActiveScene();

        // Player is already logged in — skip redundant login/password controls and display their profile directly
        if (!string.IsNullOrEmpty(GameData.currentUser))
        {
            HideObsoleteLoginControls();
            if (statsPanel != null) statsPanel.SetActive(true);
            if (statsText != null) statsText.text = "<b>PLAYER PROFILE</b>\n\nLoading stats for " + GameData.currentUser + "...";
            StartCoroutine(FetchPlayerProfileRoutine(GameData.currentUser));
            return;
        }

        if (statsPanel != null) statsPanel.SetActive(false);
        StartCoroutine(LoadUsernames());
    }

    void SetupProfilePanelLayout()
    {
        if (statsPanel != null)
        {
            RectTransform prt = statsPanel.GetComponent<RectTransform>();
            if (prt != null)
            {
                prt.localScale = Vector3.one;
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
            }

            Image pImg = statsPanel.GetComponent<Image>();
            if (pImg != null) pImg.color = new Color(0.05f, 0.06f, 0.09f, 0.96f);

            // Center a Back button at the bottom of statsPanel
            foreach (Button btn in statsPanel.GetComponentsInChildren<Button>(true))
            {
                RectTransform brt = btn.GetComponent<RectTransform>();
                if (brt != null)
                {
                    brt.localScale = Vector3.one;
                    brt.anchorMin = new Vector2(0.5f, 0.5f);
                    brt.anchorMax = new Vector2(0.5f, 0.5f);
                    brt.pivot = new Vector2(0.5f, 0.5f);
                    brt.anchoredPosition = new Vector2(0f, -350f);
                    brt.sizeDelta = new Vector2(320f, 74f);
                }

                // Ensure Back inside statsPanel navigates back to PreStat when logged in directly
                if (!string.IsNullOrEmpty(GameData.currentUser))
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(bak1);
                }
            }
        }

        if (statsText != null)
        {
            RectTransform srt = statsText.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.localScale = Vector3.one;
                srt.anchorMin = new Vector2(0.5f, 0.5f);
                srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(0f, 40f);
                srt.sizeDelta = new Vector2(900f, 520f);
            }
            statsText.enableAutoSizing = false;
            statsText.fontSize = 36f;
            statsText.fontStyle = FontStyles.Normal;
            statsText.alignment = TextAlignmentOptions.Center;
            statsText.color = Color.white;
            statsText.lineSpacing = 14f;
        }
    }

    void HideObsoleteLoginControls()
    {
        if (usernameDropdown != null) usernameDropdown.gameObject.SetActive(false);
        if (passwordInput != null) passwordInput.gameObject.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        foreach (Transform child in canvas.transform)
        {
            if (child.gameObject == gameObject) continue;
            if (api != null && child.gameObject == api.gameObject) continue;
            if (transform.IsChildOf(child)) continue;
            if (statsPanel != null && (child.gameObject == statsPanel || statsPanel.transform.IsChildOf(child))) continue;

            string n = child.gameObject.name.ToLowerInvariant();
            if (n.Contains("bg") || n.Contains("overlay") || n.Contains("manager")) continue;

            child.gameObject.SetActive(false);
        }
    }

    public void bak()
    {
        if (!string.IsNullOrEmpty(GameData.currentUser))
        {
            bak1();
            return;
        }
        if (statsPanel != null) statsPanel.SetActive(false);
        if (passwordInput != null) passwordInput.text = "";
    }

    public void bak1()
    {
        SceneManager.LoadScene("PreStat");
    }

    IEnumerator LoadUsernames()
    {
        yield return StartCoroutine(api.GetUsers());
        if (usernameDropdown == null) yield break;

        usernameDropdown.ClearOptions();
        usernameDropdown.AddOptions(api.fetchedUsers);

        if (!string.IsNullOrEmpty(GameData.currentUser))
        {
            int idx = api.fetchedUsers.IndexOf(GameData.currentUser);
            if (idx >= 0) usernameDropdown.value = idx;
        }
    }

    public void LoginAndShowStats()
    {
        if (!string.IsNullOrEmpty(GameData.currentUser))
        {
            StartCoroutine(FetchPlayerProfileRoutine(GameData.currentUser));
            return;
        }
        StartCoroutine(LoginThenFetch());
    }

    IEnumerator FetchPlayerProfileRoutine(string username)
    {
        yield return StartCoroutine(api.GetPlayerStats(username));
        yield return StartCoroutine(api.GetMostUsedMove(username));
        yield return StartCoroutine(api.GetWinRate());

        PopulateStatsFromAPI(username);
    }

    void PopulateStatsFromAPI(string username)
    {
        string json = api.lastPlayerStatsJSON;
        if (string.IsNullOrEmpty(json) || json == "[]")
        {
            if (statsText != null) statsText.text = "<b>PLAYER PROFILE</b>\n\nNo stats found for " + username + ".";
            if (statusText != null) statusText.text = "No stats found!";
            return;
        }

        PlayerStatsWrapper wrapper = JsonUtility.FromJson<PlayerStatsWrapper>("{\"array\":" + json + "}");
        if (wrapper == null || wrapper.array == null || wrapper.array.Length == 0)
        {
            if (statsText != null) statsText.text = "<b>PLAYER PROFILE</b>\n\nNo stats available.";
            if (statusText != null) statusText.text = "No stats available!";
            return;
        }

        PlayerStats p = wrapper.array[0];

        float actualWinRate = p.TotalMatches > 0 ? (p.Wins * 100f / p.TotalMatches) : 0f;
        if (!string.IsNullOrEmpty(api.winRateJSON) && api.winRateJSON != "[]")
        {
            WinRateData[] winRates = JsonHelper.FromJson<WinRateData>(api.winRateJSON);
            if (winRates != null)
            {
                foreach (var w in winRates)
                {
                    if (w.Username == username)
                    {
                        actualWinRate = w.WinRate;
                        break;
                    }
                }
            }
        }

        string moveText = "No moves recorded";
        if (!string.IsNullOrEmpty(api.lastMoveJSON) && api.lastMoveJSON != "[]")
        {
            MoveWrapper moveWrapper = JsonUtility.FromJson<MoveWrapper>("{\"array\":" + api.lastMoveJSON + "}");
            if (moveWrapper != null && moveWrapper.array != null && moveWrapper.array.Length > 0)
            {
                moveText = moveWrapper.array[0].MoveType + " (" + moveWrapper.array[0].UsageCount + "x)";
            }
        }

        string rank = "Beginner";
        if (actualWinRate >= 70f && p.TotalMatches > 0) rank = "Pro Player";
        else if (actualWinRate >= 50f && p.TotalMatches > 0) rank = "Intermediate";

        if (statsText != null)
        {
            statsText.color = Color.white;
            statsText.text =
                "<b>PLAYER PROFILE</b>\n\n" +
                "<b>Username:</b>  " + p.Username + "\n" +
                "<b>Matches Played:</b>  " + p.TotalMatches + "\n" +
                "<b>Wins:</b>  " + p.Wins + "    |    <b>Losses:</b>  " + p.Losses + "\n" +
                "<b>Win Rate:</b>  " + actualWinRate.ToString("0.0") + "%\n" +
                "<b>Favorite Move:</b>  " + moveText + "\n\n" +
                "<b>Rank:</b>  " + rank;
        }

        if (statsPanel != null) statsPanel.SetActive(true);
    }

    IEnumerator LoginThenFetch()
    {
        if (usernameDropdown == null || usernameDropdown.options.Count == 0)
        {
            if (statusText != null) statusText.text = "No users available.";
            yield break;
        }

        string username = usernameDropdown.options[usernameDropdown.value].text;
        string password = passwordInput != null ? passwordInput.text : "";

        if (string.IsNullOrEmpty(password))
        {
            if (statusText != null) statusText.text = "Enter password!";
            yield break;
        }

        yield return StartCoroutine(api.Login(username, password));

        if (!api.lastLoginSuccess)
        {
            if (statusText != null) statusText.text = "Wrong password";
            yield break;
        }

        if (statusText != null) statusText.text = "Login Success";
        yield return StartCoroutine(FetchPlayerProfileRoutine(username));
    }
}
