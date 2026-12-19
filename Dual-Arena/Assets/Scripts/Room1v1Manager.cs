using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class Room1v1Manager : MonoBehaviour
{
    public APIManager api;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI userText;

    [Header("Join Controls")]
    public GameObject joinPanel;
    public TMP_InputField roomCodeInput;
    public TextMeshProUGUI panelStatusText;

    void Awake()
    {
        AutoWireUI();
    }

    void Start()
    {
        if (string.IsNullOrEmpty(GameData.currentUser))
        {
            Debug.Log("🔒 No user logged in! Redirecting to LoginScreen...");
            SceneManager.LoadScene("LoginScreen");
            return;
        }

        // Clear any leftover room state when returning to 1v1 lobby
        GameData.currentRoomCode = "";

        if (api == null)
        {
            api = FindFirstObjectByType<APIManager>();
            if (api == null)
            {
                GameObject apiObj = new GameObject("APIManager");
                api = apiObj.AddComponent<APIManager>();
            }
        }

        if (userText != null)
        {
            userText.text = "Logged in: <b>" + GameData.currentUser + "</b>";
        }

        SetStatus("1v1 Online Battle", Color.white);

        // Ensure join panel is hidden initially
        if (joinPanel != null)
        {
            joinPanel.SetActive(false);
        }
    }

    void AutoWireUI()
    {
        // 1. Auto-discover joinPanel if not assigned in Inspector
        if (joinPanel == null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.Trim().ToLower();
                    if (n == "join room" || n == "joinroom" || n == "join_room" || n == "joinpanel" || n == "join panel" || n == "join")
                    {
                        // Ensure it's a panel/container, not the main Join Room button itself
                        if (t.GetComponent<Button>() == null)
                        {
                            joinPanel = t.gameObject;
                            break;
                        }
                    }
                }
            }
        }

        // 2. Wire controls inside joinPanel
        if (joinPanel != null)
        {
            // Auto-find input field inside panel if not set
            if (roomCodeInput == null)
            {
                roomCodeInput = joinPanel.GetComponentInChildren<TMP_InputField>(true);
            }

            if (roomCodeInput != null)
            {
                roomCodeInput.characterLimit = 4;
                roomCodeInput.contentType = TMP_InputField.ContentType.IntegerNumber;
                if (roomCodeInput.placeholder is TextMeshProUGUI ph)
                {
                    ph.text = "Enter 4-digit Room Code...";
                }
                roomCodeInput.onSubmit.RemoveAllListeners();
                roomCodeInput.onSubmit.AddListener((val) => SubmitJoinCode());
            }

            // Center Title & Status inside joinPanel cleanly
            Transform panelTitle = joinPanel.transform.Find("Title");
            if (panelTitle != null)
            {
                RectTransform trt = panelTitle.GetComponent<RectTransform>();
                if (trt != null)
                {
                    trt.anchoredPosition = new Vector2(0f, 350f);
                }
                TextMeshProUGUI tTmp = panelTitle.GetComponent<TextMeshProUGUI>();
                if (tTmp != null) tTmp.alignment = TextAlignmentOptions.Center;
            }

            // Auto-find status/error text inside joinPanel
            if (panelStatusText == null)
            {
                foreach (TextMeshProUGUI tmp in joinPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (tmp.GetComponentInParent<Button>(true) != null) continue;
                    if (tmp.GetComponentInParent<TMP_InputField>(true) != null) continue;
                    if (tmp.gameObject.name.ToLower().Contains("status"))
                    {
                        panelStatusText = tmp;
                        break;
                    }
                }
            }

            if (panelStatusText != null)
            {
                RectTransform prt = panelStatusText.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchoredPosition = new Vector2(0f, -390f);
                    prt.sizeDelta = new Vector2(900f, 60f);
                }
                panelStatusText.alignment = TextAlignmentOptions.Center;
                panelStatusText.text = "Enter Room Code to join";
            }

            // Auto-wire buttons inside join panel
            Button[] panelButtons = joinPanel.GetComponentsInChildren<Button>(true);
            foreach (var btn in panelButtons)
            {
                string bName = btn.name.ToLower();
                TextMeshProUGUI bTmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                string bText = bTmp != null ? bTmp.text.ToLower() : "";

                if (bName.Contains("close") || bName.Contains("cancel") || bName.Contains("back") || bName.Contains("exit") ||
                    bText.Contains("close") || bText.Contains("cancel") || bText.Contains("back") || bText.Contains("exit") || bText.Trim() == "x")
                {
                    btn.onClick.RemoveListener(CloseJoinPanel);
                    btn.onClick.AddListener(CloseJoinPanel);
                }
                else
                {
                    // Action button in join panel: Submit join code
                    btn.onClick.RemoveListener(SubmitJoinCode);
                    btn.onClick.AddListener(SubmitJoinCode);
                }
            }

            // Ensure joinPanel starts hidden
            joinPanel.SetActive(false);
        }

        // 3. Find the main "Join Room" button on the 1v1 menu (outside the joinPanel)
        Button[] allButtons = FindObjectsByType<Button>(FindObjectsSortMode.None);
        foreach (var btn in allButtons)
        {
            if (joinPanel != null && btn.transform.IsChildOf(joinPanel.transform)) continue;

            TextMeshProUGUI bTmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            string bText = bTmp != null ? bTmp.text.Trim().ToLower() : "";
            string bName = btn.name.ToLower();

            if (bText == "join room" || bText == "join" || bName.Contains("join"))
            {
                btn.onClick.RemoveListener(OnJoinRoomClicked);
                btn.onClick.AddListener(OnJoinRoomClicked);
            }
        }
    }

    public void SetStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }
        if (panelStatusText != null)
        {
            panelStatusText.text = message;
            panelStatusText.color = color;
        }
    }

    // BUTTON 1: CREATE ROOM
    public void OnCreateRoomClicked()
    {
        GameData.isHost = true;
        GameData.player1Name = GameData.currentUser;
        GameData.player2Name = "Waiting for Opponent...";

        // Flow: Create room goes to MapSelection -> Host picks map -> Room code shared -> Enters arena
        SceneManager.LoadScene("MapSelection");
    }

    // BUTTON 2: MAIN "JOIN ROOM" BUTTON (Unhides the Join Room panel)
    public void OnJoinRoomClicked()
    {
        if (joinPanel != null)
        {
            joinPanel.SetActive(true);
            SetStatus("Enter Room Code to join", Color.white);
            if (roomCodeInput != null)
            {
                roomCodeInput.text = "";
                roomCodeInput.ActivateInputField();
            }
            return;
        }

        // Fallback if panel wasn't created or found
        if (roomCodeInput != null)
        {
            SubmitJoinCode();
        }
    }

    // CANCEL / CLOSE BUTTON INSIDE JOIN PANEL
    public void CloseJoinPanel()
    {
        if (joinPanel != null)
        {
            joinPanel.SetActive(false);
        }
        SetStatus("1v1 Online Battle", Color.white);
    }

    // BUTTON INSIDE JOIN PANEL: SUBMIT CODE
    public void SubmitJoinCode()
    {
        string code = roomCodeInput != null ? roomCodeInput.text.Trim() : "";

        if (string.IsNullOrEmpty(code))
        {
            SetStatus("Enter a 4-digit Room Code!", Color.red);
            return;
        }

        StartCoroutine(JoinRoutine(code));
    }

    IEnumerator JoinRoutine(string code)
    {
        SetStatus("Connecting to room " + code + "...", Color.yellow);

        bool joined = false;
        string errorMsg = "";

        yield return StartCoroutine(api.JoinOnlineRoom(GameData.currentUser, code, (success, msg) =>
        {
            joined = success;
            errorMsg = msg;
        }));

        if (joined)
        {
            GameData.currentRoomCode = code;
            GameData.isHost = false;
            GameData.myUsername = GameData.currentUser;
            GameData.player2Name = GameData.currentUser;

            if (api.lastJoinedRoom != null)
            {
                GameData.player1Name = api.lastJoinedRoom.host;
                GameData.selectedMap = api.lastJoinedRoom.mapId;
            }
            else
            {
                yield return StartCoroutine(api.GetOnlineRoomStatus(code, (status) =>
                {
                    if (status != null && status.success)
                    {
                        GameData.player1Name = status.host;
                        GameData.selectedMap = status.mapId;
                    }
                }));
            }

            SetStatus("Connected! Loading arena...", Color.green);

            yield return new WaitForSeconds(0.4f);
            SceneManager.LoadScene("DualScene");
        }
        else
        {
            SetStatus("Failed to join: " + (string.IsNullOrEmpty(errorMsg) ? "Room not found or full!" : errorMsg), Color.red);
        }
    }

    // BUTTON 3: BACK TO MAIN MENU
    public void GoBack()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
