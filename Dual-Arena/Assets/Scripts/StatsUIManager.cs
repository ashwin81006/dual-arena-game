using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class PlayerStat
{
    public string Username;
    public int Wins;
}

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
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Center Title cleanly
        Transform titleTr = canvas.transform.Find("Title");
        if (titleTr != null)
        {
            RectTransform trt = titleTr.GetComponent<RectTransform>();
            if (trt != null)
            {
                trt.anchoredPosition = new Vector2(0f, 390f);
                trt.sizeDelta = new Vector2(1000f, 90f);
            }
            TextMeshProUGUI tTmp = titleTr.GetComponent<TextMeshProUGUI>();
            if (tTmp != null)
            {
                tTmp.text = "OVERALL STATS";
                tTmp.enableAutoSizing = true;
                tTmp.fontSizeMin = 36;
                tTmp.fontSizeMax = 56;
            }
        }

        // Re-space only the active menu buttons cleanly (eliminates gap left by removed Tournament button)
        var orderedButtons = new List<RectTransform>();
        Button[] allBtns = canvas.GetComponentsInChildren<Button>(true);
        string[] desiredOrder = { "top players", "match history", "win rate", "most played", "back" };

        foreach (string key in desiredOrder)
        {
            foreach (Button btn in allBtns)
            {
                if (!btn.gameObject.activeSelf) continue;
                if (resultsPanel != null && btn.transform.IsChildOf(resultsPanel.transform)) continue;

                TextMeshProUGUI lbl = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lbl != null && lbl.text.ToLowerInvariant().Contains(key))
                {
                    RectTransform rt = btn.GetComponent<RectTransform>();
                    if (rt != null && !orderedButtons.Contains(rt))
                    {
                        orderedButtons.Add(rt);
                    }
                    break;
                }
            }
        }

        float[] yPositions = { 200f, 100f, 0f, -100f, -225f };
        for (int i = 0; i < orderedButtons.Count && i < yPositions.Length; i++)
        {
            RectTransform rt = orderedButtons[i];
            rt.localScale = Vector3.one;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, yPositions[i]);
            rt.sizeDelta = new Vector2(460f, 76f);
        }

        // Normalize Results Panel + ScrollView + resultsText so long data renders neatly
        if (resultsPanel != null)
        {
            Image panelImg = resultsPanel.GetComponent<Image>();
            if (panelImg != null) panelImg.color = new Color(0.05f, 0.06f, 0.09f, 0.96f);

            resultsScrollRect = resultsPanel.GetComponentInChildren<ScrollRect>(true);
            if (resultsScrollRect != null)
            {
                RectTransform svRt = resultsScrollRect.GetComponent<RectTransform>();
                if (svRt != null)
                {
                    svRt.localScale = Vector3.one;
                    svRt.anchorMin = new Vector2(0.5f, 0.5f);
                    svRt.anchorMax = new Vector2(0.5f, 0.5f);
                    svRt.pivot = new Vector2(0.5f, 0.5f);
                    svRt.anchoredPosition = new Vector2(0f, 45f);
                    svRt.sizeDelta = new Vector2(1180f, 680f);
                }

                Image svImg = resultsScrollRect.GetComponent<Image>();
                if (svImg != null) svImg.color = new Color(0.10f, 0.12f, 0.16f, 0.95f);

                if (resultsScrollRect.viewport != null)
                {
                    resultsScrollRect.viewport.anchorMin = Vector2.zero;
                    resultsScrollRect.viewport.anchorMax = Vector2.one;
                    resultsScrollRect.viewport.offsetMin = new Vector2(24f, 20f);
                    resultsScrollRect.viewport.offsetMax = new Vector2(-36f, -20f);
                }

                if (resultsScrollRect.content != null)
                {
                    RectTransform cRt = resultsScrollRect.content;
                    cRt.localScale = Vector3.one;
                    cRt.anchorMin = new Vector2(0f, 1f);
                    cRt.anchorMax = new Vector2(1f, 1f);
                    cRt.pivot = new Vector2(0.5f, 1f);
                    cRt.anchoredPosition = Vector2.zero;
                    cRt.sizeDelta = new Vector2(0f, 0f);

                    VerticalLayoutGroup vlg = cRt.GetComponent<VerticalLayoutGroup>();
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
                RectTransform rt = resultsText.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.localScale = Vector3.one;
                    rt.sizeDelta = new Vector2(1060f, 0f);
                }
                resultsText.enableAutoSizing = false;
                resultsText.fontSize = 30f;
                resultsText.fontStyle = FontStyles.Normal;
                resultsText.alignment = TextAlignmentOptions.TopLeft;
                resultsText.textWrappingMode = TextWrappingModes.Normal;
                resultsText.color = Color.white;
                resultsText.lineSpacing = 12f;

                ContentSizeFitter csf = resultsText.GetComponent<ContentSizeFitter>();
                if (csf == null) csf = resultsText.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            // Center Back button below Scroll View inside resultsPanel and close panel smoothly
            foreach (Button btn in resultsPanel.GetComponentsInChildren<Button>(true))
            {
                RectTransform brt = btn.GetComponent<RectTransform>();
                if (brt != null)
                {
                    brt.localScale = Vector3.one;
                    brt.anchorMin = new Vector2(0.5f, 0.5f);
                    brt.anchorMax = new Vector2(0.5f, 0.5f);
                    brt.pivot = new Vector2(0.5f, 0.5f);
                    brt.anchoredPosition = new Vector2(0f, -385f);
                    brt.sizeDelta = new Vector2(320f, 74f);
                }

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

    public void ShowTopPlayers() => StartCoroutine(TopPlayersRoutine());
    public void ShowMatchHistory() => StartCoroutine(MatchHistoryRoutine());
    public void ShowMostPlayedMap() => StartCoroutine(MapRoutine());
    public void ShowWinRate() => StartCoroutine(WinRateRoutine());

    IEnumerator TopPlayersRoutine()
    {
        DisplayFormattedResults("<b>TOP PLAYERS</b>\n\nLoading...");
        yield return StartCoroutine(api.GetTopPlayers());

        PlayerStat[] players = JsonHelper.FromJson<PlayerStat>(api.topPlayersJSON);
        string text = "<b>TOP PLAYERS</b>\n\n";

        if (players == null || players.Length == 0)
        {
            text += "No player wins recorded yet.";
        }
        else
        {
            for (int i = 0; i < players.Length; i++)
            {
                string winWord = players[i].Wins == 1 ? "Win" : "Wins";
                text += "#" + (i + 1) + "    <b>" + players[i].Username + "</b>  —  " + players[i].Wins + " " + winWord + "\n";
            }
        }

        DisplayFormattedResults(text);
    }

    IEnumerator MatchHistoryRoutine()
    {
        DisplayFormattedResults("<b>MATCH HISTORY</b>\n\nLoading...");
        yield return StartCoroutine(api.GetMatchHistory());

        MatchDataUI[] matches = JsonHelper.FromJson<MatchDataUI>(api.matchHistoryJSON);
        string text = "<b>MATCH HISTORY</b>\n\n";

        if (matches == null || matches.Length == 0)
        {
            text += "No matches played yet.";
        }
        else
        {
            for (int i = 0; i < matches.Length; i++)
            {
                var m = matches[i];
                string mapInfo = !string.IsNullOrEmpty(m.MapName) ? "  (" + m.MapName + ")" : "";
                text += "#" + (i + 1) + "    <b>" + m.Player1 + "</b> vs <b>" + m.Player2 + "</b>  —  Winner: <b>" + m.Winner + "</b>" + mapInfo + "\n";
            }
        }

        DisplayFormattedResults(text);
    }

    IEnumerator MapRoutine()
    {
        DisplayFormattedResults("<b>MOST PLAYED MAPS</b>\n\nLoading...");
        yield return StartCoroutine(api.GetMostPlayedMap());

        MapData[] maps = JsonHelper.FromJson<MapData>(api.mostPlayedMapJSON);
        string text = "<b>MOST PLAYED MAPS</b>\n\n";

        if (maps == null || maps.Length == 0)
        {
            text += "No map stats available yet.";
        }
        else
        {
            for (int i = 0; i < maps.Length; i++)
            {
                string matchWord = maps[i].TimesPlayed == 1 ? "Match" : "Matches";
                text += "#" + (i + 1) + "    <b>" + maps[i].MapName + "</b>  —  " + maps[i].TimesPlayed + " " + matchWord + "\n";
            }
        }

        DisplayFormattedResults(text);
    }

    IEnumerator WinRateRoutine()
    {
        DisplayFormattedResults("<b>WIN RATE LEADERBOARD</b>\n\nLoading...");
        yield return StartCoroutine(api.GetWinRate());

        WinRateData[] data = JsonHelper.FromJson<WinRateData>(api.winRateJSON);
        string text = "<b>WIN RATE LEADERBOARD</b>\n\n";

        if (data == null || data.Length == 0)
        {
            text += "No win rate data available.";
        }
        else
        {
            var sorted = new List<WinRateData>(data);
            sorted.Sort((a, b) => b.WinRate.CompareTo(a.WinRate));

            for (int i = 0; i < sorted.Count; i++)
            {
                text += "#" + (i + 1) + "    <b>" + sorted[i].Username + "</b>  —  " + sorted[i].WinRate.ToString("0.0") + "%\n";
            }
        }

        DisplayFormattedResults(text);
    }

    public void goos() => SceneManager.LoadScene("StatsScene");
    public void gops() => SceneManager.LoadScene("StatLogin");
    public void gobak() => SceneManager.LoadScene("MainMenu");
    public void gobak2() => SceneManager.LoadScene("PreStat");
    public void hidebak()
    {
        if (resultsPanel != null) resultsPanel.SetActive(false);
    }
}
