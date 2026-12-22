using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class WinRateData
{
    public string Username;
    public float WinRate;
}

[System.Serializable]
public class MapData
{
    public string MapName;
    public int TimesPlayed;
    public int Wins;
}

[System.Serializable]
public class PlayerSummaryData
{
    public string Username;
    public int TotalMatches;
    public int Wins;
    public int Losses;
    public float WinRate;
    public int TotalRounds;
    public int TotalDamageDealt;
    public int TotalDamageTaken;
    public string FavoriteMove;
    public int FavoriteMoveCount;
}

[System.Serializable]
public class MoveStatEntry
{
    public string MoveType;
    public int UsageCount;
    public int TotalDamage;
    public float AvgDamage;
}

[System.Serializable]
public class CombatStatsResponse
{
    public string Username;
    public int TotalMoves;
    public int TotalDamageDealt;
    public int TotalDamageTaken;
    public MoveStatEntry[] Moves;
}

[System.Serializable]
public class MatchDataUI
{
    public string Player1;
    public string Player2;
    public string Winner;
    public string MapName;
    public string MatchDate;
}

public class StatsUIManager : MonoBehaviour
{
    public APIManager api;

    public GameObject resultsPanel;
    public TextMeshProUGUI resultsText;

    private ScrollRect resultsScrollRect;

    void Start()
    {
        if (api == null)
        {
            api = FindFirstObjectByType<APIManager>();
        }

        if (SceneManager.GetActiveScene().name == "StatsScene")
        {
            SetupStatsSceneLayout();
            DuelArenaUITheme.ApplyThemeToActiveScene();
        }
    }

    void SetupStatsSceneLayout()
    {
        if (resultsPanel != null)
        {
            Image panelImg = resultsPanel.GetComponent<Image>();
            if (panelImg != null) panelImg.color = new Color(0.05f, 0.06f, 0.09f, 0.96f);

            resultsScrollRect = resultsPanel.GetComponentInChildren<ScrollRect>(true);
            if (resultsScrollRect != null)
            {
                Image svImg = resultsScrollRect.GetComponent<Image>();
                if (svImg != null) svImg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);

                if (resultsScrollRect.content != null)
                {
                    VerticalLayoutGroup vlg = resultsScrollRect.content.GetComponent<VerticalLayoutGroup>();
                    if (vlg != null)
                    {
                        vlg.padding = new RectOffset(20, 20, 16, 20);
                        vlg.childAlignment = TextAnchor.UpperLeft;
                        vlg.childControlWidth = true;
                        vlg.childForceExpandWidth = true;
                        vlg.childControlHeight = true;
                        vlg.childForceExpandHeight = false;
                    }
                }
            }

            if (resultsText != null)
            {
                resultsText.textWrappingMode = TextWrappingModes.Normal;
                resultsText.color = Color.white;

                ContentSizeFitter csf = resultsText.GetComponent<ContentSizeFitter>();
                if (csf == null) csf = resultsText.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            foreach (Button btn in resultsPanel.GetComponentsInChildren<Button>(true))
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(hidebak);
            }
        }
    }

    void DisplayFormattedResults(string content)
    {
        if (resultsPanel != null) resultsPanel.SetActive(true);
        if (resultsText != null) resultsText.text = content;

        if (resultsScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            resultsScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void ShowPlayerProfile() => StartCoroutine(PlayerProfileRoutine());
    public void ShowPlayerSummary() => ShowPlayerProfile();
    public void ShowMatchHistory() => StartCoroutine(MatchHistoryRoutine());
    public void ShowMostPlayedMap() => StartCoroutine(MapRoutine());
    public void ShowCombatStats() => StartCoroutine(CombatStatsRoutine());

    string GetLoggedInUsername()
    {
        return !string.IsNullOrEmpty(GameData.currentUser) ? GameData.currentUser : GameData.myUsername;
    }

    IEnumerator PlayerProfileRoutine()
    {
        string myUser = GetLoggedInUsername();
        DisplayFormattedResults("<b>PLAYER PROFILE</b>\n\nLoading...");
        yield return StartCoroutine(api.GetPlayerSummary(myUser));

        PlayerSummaryData data = JsonUtility.FromJson<PlayerSummaryData>(api.playerSummaryJSON);
        string text = "<b>PLAYER PROFILE</b>\n\n";

        if (data == null || string.IsNullOrEmpty(data.Username))
        {
            text += "No profile data available yet.";
        }
        else
        {
            string rank = "Beginner";
            if (data.WinRate >= 70f && data.TotalMatches > 0) rank = "Pro Player";
            else if (data.WinRate >= 50f && data.TotalMatches > 0) rank = "Intermediate";

            string favMove = !string.IsNullOrEmpty(data.FavoriteMove)
                ? data.FavoriteMove + " (" + data.FavoriteMoveCount + "x)"
                : "No moves recorded";

            text += "<b>Username:</b>  " + data.Username + "\n";
            text += "<b>Matches Played:</b>  " + data.TotalMatches + "\n";
            text += "<b>Wins:</b>  <color=#4ADE80>" + data.Wins + "</color>   |   <b>Losses:</b>  <color=#FCA5A5>" + data.Losses + "</color>\n";
            text += "<b>Win Rate:</b>  " + data.WinRate.ToString("0.0") + "%\n";
            text += "<b>Rounds Fought:</b>  " + data.TotalRounds + "\n";
            text += "<b>Favorite Move:</b>  " + favMove + "\n";
            text += "<b>Damage Dealt:</b>  " + data.TotalDamageDealt + " HP   |   <b>Damage Taken:</b>  " + data.TotalDamageTaken + " HP\n\n";
            text += "<b>Rank:</b>  " + rank;
        }

        DisplayFormattedResults(text);
    }

    IEnumerator MatchHistoryRoutine()
    {
        string myUser = GetLoggedInUsername();
        DisplayFormattedResults("<b>YOUR MATCH HISTORY</b>\n\nLoading...");
        yield return StartCoroutine(api.GetMatchHistory(myUser));

        MatchDataUI[] matches = JsonHelper.FromJson<MatchDataUI>(api.matchHistoryJSON);
        string text = !string.IsNullOrEmpty(myUser)
            ? "<b>YOUR MATCH HISTORY (" + myUser + ")</b>\n\n"
            : "<b>YOUR MATCH HISTORY</b>\n\n";

        if (matches == null || matches.Length == 0)
        {
            text += "You have not completed any matches yet.";
        }
        else
        {
            for (int i = 0; i < matches.Length; i++)
            {
                var m = matches[i];
                string mapInfo = !string.IsNullOrEmpty(m.MapName) ? "  (" + m.MapName + ")" : "";
                bool won = !string.IsNullOrEmpty(myUser) && string.Equals(m.Winner, myUser, System.StringComparison.OrdinalIgnoreCase);
                string badge = !string.IsNullOrEmpty(myUser)
                    ? (won ? "<color=#4ADE80><b>[WIN]</b></color> " : "<color=#FCA5A5><b>[LOSS]</b></color> ")
                    : "";

                text += "#" + (i + 1) + "  " + badge + "<b>" + m.Player1 + "</b> vs <b>" + m.Player2 + "</b>  —  Winner: <b>" + m.Winner + "</b>" + mapInfo + "\n";
            }
        }

        DisplayFormattedResults(text);
    }

    IEnumerator MapRoutine()
    {
        string myUser = GetLoggedInUsername();
        DisplayFormattedResults("<b>YOUR PLAYED MAPS</b>\n\nLoading...");
        yield return StartCoroutine(api.GetMostPlayedMap(myUser));

        MapData[] maps = JsonHelper.FromJson<MapData>(api.mostPlayedMapJSON);
        string text = !string.IsNullOrEmpty(myUser)
            ? "<b>YOUR PLAYED MAPS (" + myUser + ")</b>\n\n"
            : "<b>YOUR PLAYED MAPS</b>\n\n";

        if (maps == null || maps.Length == 0)
        {
            text += "You haven't played on any maps yet.";
        }
        else
        {
            for (int i = 0; i < maps.Length; i++)
            {
                string matchWord = maps[i].TimesPlayed == 1 ? "Match" : "Matches";
                string winWord = maps[i].Wins == 1 ? "Win" : "Wins";
                text += "#" + (i + 1) + "    <b>" + maps[i].MapName + "</b>  —  " + maps[i].TimesPlayed + " " + matchWord + "  (" + maps[i].Wins + " " + winWord + ")\n";
            }
        }

        DisplayFormattedResults(text);
    }

    IEnumerator CombatStatsRoutine()
    {
        string myUser = GetLoggedInUsername();
        DisplayFormattedResults("<b>YOUR COMBAT STATS</b>\n\nLoading...");
        yield return StartCoroutine(api.GetCombatStats(myUser));

        CombatStatsResponse data = JsonUtility.FromJson<CombatStatsResponse>(api.combatStatsJSON);
        string text = !string.IsNullOrEmpty(myUser)
            ? "<b>YOUR COMBAT STATS (" + myUser + ")</b>\n\n"
            : "<b>YOUR COMBAT STATS</b>\n\n";

        if (data == null || (data.TotalMoves == 0 && data.TotalDamageDealt == 0 && data.TotalDamageTaken == 0))
        {
            text += "No combat moves recorded for you yet.";
            DisplayFormattedResults(text);
            yield break;
        }

        text += "<b>Damage Dealt:</b>  " + data.TotalDamageDealt + " HP   |   <b>Damage Taken:</b>  " + data.TotalDamageTaken + " HP\n";
        text += "<b>Total Moves Used:</b>  " + data.TotalMoves + "\n\n";

        if (data.Moves != null && data.Moves.Length > 0)
        {
            text += "<b>MOVE BREAKDOWN</b>\n";
            foreach (var mv in data.Moves)
            {
                float pct = data.TotalMoves > 0 ? (mv.UsageCount * 100f / data.TotalMoves) : 0f;
                text += "• <b>" + mv.MoveType + "</b>:  " + mv.UsageCount + " (" + pct.ToString("0.0") + "%)  —  " + mv.TotalDamage + " total dmg  (" + mv.AvgDamage.ToString("0.0") + " avg)\n";
            }
        }

        DisplayFormattedResults(text);
    }

    public void goos() => SceneManager.LoadScene("StatsScene");
    public void gops() => SceneManager.LoadScene("StatLogin");
    public void gobak() => SceneManager.LoadScene("MainMenu");
    public void gobak2() => SceneManager.LoadScene("MainMenu");
    public void hidebak()
    {
        if (resultsPanel != null) resultsPanel.SetActive(false);
    }
}
