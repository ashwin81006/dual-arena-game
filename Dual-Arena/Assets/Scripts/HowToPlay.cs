using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class HowToPlay : MonoBehaviour
{
    [System.Serializable]
    public class RulesData
    {
        public string Title;
        public string LeftText;
        public string RightText;
    }

    public APIManager api;
    public GameObject panel;
    public TextMeshProUGUI leftText;
    public TextMeshProUGUI rrule;
    public TextMeshProUGUI rightText;
    public TextMeshProUGUI rulesText;
    public GameObject BackBtn;

    void Awake()
    {
        if (api == null) api = FindFirstObjectByType<APIManager>();

        // Separate rrule from leftText if both were pointed to the same TMP in the scene
        if (panel != null && (rrule == null || rrule == leftText))
        {
            Transform titleTr = panel.transform.Find("TitleText (1)");
            if (titleTr == null) titleTr = panel.transform.Find("TitleText");
            if (titleTr != null) rrule = titleTr.GetComponent<TextMeshProUGUI>();
        }
    }

    void NormalizePanelLayout()
    {
        if (rrule != null)
        {
            rrule.fontStyle = FontStyles.Bold;
            rrule.color = Color.white;
        }

        SetupRuleColumn(leftText);
        SetupRuleColumn(rightText);
    }

    void SetupRuleColumn(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.color = Color.white;
    }

    public void OpenPanel()
    {
        NormalizePanelLayout();
        if (panel != null) panel.SetActive(true);
        if (rulesText != null && rulesText != leftText) rulesText.text = "";
    }

    public void ClosePanel()
    {
        if (panel != null) panel.SetActive(false);
    }

    IEnumerator LoadRules(string type)
    {
        if (api == null) api = FindFirstObjectByType<APIManager>();

        NormalizePanelLayout();
        if (panel != null) panel.SetActive(true);
        if (BackBtn != null) BackBtn.SetActive(true);
        if (leftText != null)
        {
            leftText.gameObject.SetActive(true);
            leftText.text = "Loading rules...";
        }
        if (rightText != null)
        {
            rightText.gameObject.SetActive(true);
            rightText.text = "";
        }

        if (api != null)
        {
            yield return StartCoroutine(api.GetRules(type));
        }

        RulesData data = (api != null && !string.IsNullOrEmpty(api.rulesJSON))
            ? JsonUtility.FromJson<RulesData>(api.rulesJSON)
            : null;

        if (data == null || (string.IsNullOrEmpty(data.LeftText) && string.IsNullOrEmpty(data.RightText)))
        {
            if (rrule != null) rrule.text = "1V1 BATTLE RULES";
            if (leftText != null) leftText.text = "<b>COMBAT TRIANGLE</b>\n\n• Light Attack beats Block\n• Heavy Attack beats Light Attack\n• Block deflects Heavy Attack\n\nSame move = Draw (0 damage).";
            if (rightText != null) rightText.text = "<b>MATCH FLOW</b>\n\n• Each player starts with 100 HP.\n• Select 3 moves per round.\n• Once both players lock in, all 3 moves resolve.\n• First player to reach 0 HP loses.";
            yield break;
        }

        if (rrule != null) rrule.text = string.IsNullOrEmpty(data.Title) ? "RULES" : data.Title;
        if (leftText != null) leftText.text = data.LeftText;
        if (rightText != null) rightText.text = data.RightText;
    }

    public void Show1v1Rules()
    {
        StartCoroutine(LoadRules("1v1"));
    }

    public void BackGo()
    {
        if (rrule != null) rrule.text = "Rules";
        if (rulesText != null && rulesText != leftText) rulesText.text = "Rules";

        if (BackBtn != null) BackBtn.SetActive(false);
        if (panel != null) panel.SetActive(false);
        if (leftText != null) leftText.gameObject.SetActive(false);
        if (rightText != null) rightText.gameObject.SetActive(false);
    }
}