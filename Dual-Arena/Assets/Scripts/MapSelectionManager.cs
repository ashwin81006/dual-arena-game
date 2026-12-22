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

        if (statusText != null)
        {
            statusText.color = Color.white;
        }

        // Cache map card components and style the "SELECTED" badge without moving Inspector positions
        if (highlights != null)
        {
            for (int i = 0; i < highlights.Length && i < 4; i++)
            {
                if (highlights[i] == null) continue;

                Transform cardTr = highlights[i].transform.parent;
                if (cardTr == null) continue;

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

        Transform startTr = canvas.transform.Find("Startbtn");
        if (startTr != null)
        {
            startButton = startTr.GetComponent<Button>();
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
