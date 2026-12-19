using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MapSelectionManager : MonoBehaviour
{
    public TextMeshProUGUI statusText;
    public GameObject[] highlights;
    public APIManager api;

    string[] mapsname = { "Castle Arena", "Colosseum Arena", "Prison Arena", "Cave Arena" };
    int selectedMap = -1;

    private Button[] mapButtons = new Button[4];
    private Outline[] mapOutlines = new Outline[4];
    private Image[] mapImages = new Image[4];
    private Button startButton;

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

        SetupMapSelectionLayout();
        DuelArenaUITheme.ApplyThemeToActiveScene();

        if (GameData.isHost)
        {
            GameData.currentRoomCode = "";
            SetStatusMessage("Select an arena to generate your 1v1 Room Code");
        }
        else
        {
            SetStatusMessage("Choose an arena for your match");
        }

        if (startButton != null)
        {
            startButton.interactable = false;
        }
    }

    void SetupMapSelectionLayout()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. Center Title cleanly at top
        Transform titleTr = canvas.transform.Find("Title");
        if (titleTr != null)
        {
            RectTransform trt = titleTr.GetComponent<RectTransform>();
            if (trt != null)
            {
                trt.anchorMin = new Vector2(0.5f, 0.5f);
                trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0f, 455f);
                trt.sizeDelta = new Vector2(1000f, 80f);
            }
            TextMeshProUGUI tTmp = titleTr.GetComponent<TextMeshProUGUI>();
            if (tTmp != null)
            {
                tTmp.margin = Vector4.zero;
                tTmp.alignment = TextAlignmentOptions.Center;
                tTmp.fontStyle = FontStyles.Bold;
                tTmp.enableAutoSizing = true;
                tTmp.fontSizeMin = 36;
                tTmp.fontSizeMax = 54;
            }
        }

        // 2. Clean white Status label below Title
        if (statusText != null)
        {
            RectTransform srt = statusText.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchorMin = new Vector2(0.5f, 0.5f);
                srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(0f, 378f);
                srt.sizeDelta = new Vector2(1000f, 50f);
            }

            statusText.margin = Vector4.zero;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.enableAutoSizing = true;
            statusText.fontSizeMin = 18;
            statusText.fontSizeMax = 24;
            statusText.fontStyle = FontStyles.Bold;
            statusText.color = Color.white;
        }

        // 3. Normalize 2x2 Map Cards
        Vector2[] cardPositions = new Vector2[]
        {
            new Vector2(-330f, 148f),  // Map 0: Castle
            new Vector2(330f, 148f),   // Map 1: Colosseum
            new Vector2(-330f, -182f), // Map 2: Prison
            new Vector2(330f, -182f)   // Map 3: Cave
        };

        if (highlights != null)
        {
            for (int i = 0; i < highlights.Length && i < 4; i++)
            {
                if (highlights[i] == null) continue;

                Transform cardTr = highlights[i].transform.parent;
                if (cardTr == null) continue;

                RectTransform crt = cardTr.GetComponent<RectTransform>();
                if (crt != null)
                {
                    crt.localScale = Vector3.one;
                    crt.anchorMin = new Vector2(0.5f, 0.5f);
                    crt.anchorMax = new Vector2(0.5f, 0.5f);
                    crt.pivot = new Vector2(0.5f, 0.5f);
                    crt.anchoredPosition = cardPositions[i];
                    crt.sizeDelta = new Vector2(600f, 295f);
                }

                mapButtons[i] = cardTr.GetComponent<Button>();
                mapImages[i] = cardTr.GetComponent<Image>();

                Outline cardOutline = cardTr.GetComponent<Outline>();
                if (cardOutline == null) cardOutline = cardTr.gameObject.AddComponent<Outline>();
                cardOutline.effectColor = new Color(1f, 1f, 1f, 0.25f);
                cardOutline.effectDistance = new Vector2(2f, -2f);
                mapOutlines[i] = cardOutline;

                // Clean white "SELECTED" badge with black text
                Image hlImg = highlights[i].GetComponent<Image>();
                if (hlImg != null)
                {
                    hlImg.sprite = DuelArenaUITheme.GetRectSprite();
                    hlImg.type = Image.Type.Sliced;
                    hlImg.color = Color.white;
                    hlImg.raycastTarget = false;
                }

                RectTransform hlrt = highlights[i].GetComponent<RectTransform>();
                if (hlrt != null)
                {
                    hlrt.localScale = Vector3.one;
                    hlrt.anchorMin = new Vector2(1f, 1f);
                    hlrt.anchorMax = new Vector2(1f, 1f);
                    hlrt.pivot = new Vector2(1f, 1f);
                    hlrt.anchoredPosition = new Vector2(-10f, -6f);
                    hlrt.sizeDelta = new Vector2(126f, 28f);
                }

                Outline hlOutline = highlights[i].GetComponent<Outline>();
                if (hlOutline != null) Destroy(hlOutline);

                TextMeshProUGUI badgeTmp = highlights[i].GetComponentInChildren<TextMeshProUGUI>(true);
                if (badgeTmp == null)
                {
                    GameObject bTxtObj = new GameObject("SelectedBadgeText");
                    bTxtObj.transform.SetParent(highlights[i].transform, false);
                    RectTransform btrt = bTxtObj.AddComponent<RectTransform>();
                    btrt.anchorMin = Vector2.zero;
                    btrt.anchorMax = Vector2.one;
                    btrt.offsetMin = Vector2.zero;
                    btrt.offsetMax = Vector2.zero;
                    badgeTmp = bTxtObj.AddComponent<TextMeshProUGUI>();
                }
                badgeTmp.text = "SELECTED";
                badgeTmp.alignment = TextAlignmentOptions.Center;
                badgeTmp.fontSize = 16;
                badgeTmp.fontStyle = FontStyles.Bold;
                badgeTmp.color = Color.black;

                highlights[i].SetActive(false);
            }
        }

        // 4. Position Back & Start buttons cleanly
        Transform backTr = canvas.transform.Find("Backbtn");
        if (backTr != null)
        {
            RectTransform brt = backTr.GetComponent<RectTransform>();
            if (brt != null)
            {
                brt.anchoredPosition = new Vector2(-210f, -432f);
                brt.sizeDelta = new Vector2(340f, 68f);
            }
        }

        Transform startTr = canvas.transform.Find("Startbtn");
        if (startTr != null)
        {
            startButton = startTr.GetComponent<Button>();
            RectTransform srt = startTr.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchoredPosition = new Vector2(210f, -432f);
                srt.sizeDelta = new Vector2(340f, 68f);
            }
        }
    }

    void SetStatusMessage(string text)
    {
        if (statusText != null)
        {
            statusText.color = Color.white;
            statusText.text = text;
        }
    }

    public void SelectMap(int index)
    {
        GameData.selectedMap = index;
        selectedMap = index;

        if (startButton != null)
        {
            startButton.interactable = true;
        }

        if (highlights != null)
        {
            for (int i = 0; i < highlights.Length; i++)
            {
                bool isSelected = (i == index);
                if (highlights[i] != null) highlights[i].SetActive(isSelected);

                if (i < 4)
                {
                    if (mapOutlines[i] != null)
                    {
                        mapOutlines[i].effectColor = isSelected
                            ? Color.white
                            : new Color(1f, 1f, 1f, 0.25f);
                        mapOutlines[i].effectDistance = isSelected
                            ? new Vector2(4f, -4f)
                            : new Vector2(2f, -2f);
                    }

                    if (mapImages[i] != null)
                    {
                        mapImages[i].color = isSelected
                            ? Color.white
                            : new Color(0.70f, 0.70f, 0.70f, 1f);
                    }

                    if (mapButtons[i] != null)
                    {
                        mapButtons[i].transform.localScale = isSelected
                            ? new Vector3(1.03f, 1.03f, 1f)
                            : Vector3.one;
                    }
                }
            }
        }

        if (GameData.isHost)
        {
            if (string.IsNullOrEmpty(GameData.currentRoomCode))
            {
                StartCoroutine(CreateRoomAndShowCode(index));
            }
            else
            {
                SetStatusMessage("ROOM CODE: " + GameData.currentRoomCode + "  |  " + mapsname[index] + "  -  Share with Player 2 & click Start!");
            }
        }
        else
        {
            SetStatusMessage("Selected: " + mapsname[index]);
        }
    }

    IEnumerator CreateRoomAndShowCode(int index)
    {
        SetStatusMessage("Creating online room for " + mapsname[index] + "...");

        bool created = false;
        string code = "";

        yield return StartCoroutine(api.CreateOnlineRoom(GameData.currentUser, index, (success, roomCode) =>
        {
            created = success;
            code = roomCode;
        }));

        if (created)
        {
            GameData.currentRoomCode = code;
            GameData.selectedMap = index;
            SetStatusMessage("ROOM CODE: " + code + "  |  " + mapsname[index] + "  -  Share with Player 2 & click Start!");
        }
        else
        {
            SetStatusMessage("Failed to create online room. Check server connection!");
        }
    }

    public void StartGame()
    {
        if (selectedMap == -1)
        {
            SetStatusMessage("Please select a map first!");
            return;
        }

        if (GameData.isHost)
        {
            if (!string.IsNullOrEmpty(GameData.currentRoomCode))
            {
                SceneManager.LoadScene("DualScene");
            }
            else
            {
                StartCoroutine(CreateRoomAndStart());
            }
        }
        else
        {
            SceneManager.LoadScene("DualScene");
        }
    }

    IEnumerator CreateRoomAndStart()
    {
        SetStatusMessage("Creating online room...");

        bool created = false;
        string code = "";

        yield return StartCoroutine(api.CreateOnlineRoom(GameData.currentUser, selectedMap, (success, roomCode) =>
        {
            created = success;
            code = roomCode;
        }));

        if (created)
        {
            GameData.currentRoomCode = code;
            GameData.selectedMap = selectedMap;
            SetStatusMessage("Room " + code + " created! Loading arena...");
            yield return new WaitForSeconds(0.4f);
            SceneManager.LoadScene("DualScene");
        }
        else
        {
            SetStatusMessage("Failed to create online room. Check server connection!");
        }
    }

    public void GoBack()
    {
        SceneManager.LoadScene("1v1Room");
    }
}
