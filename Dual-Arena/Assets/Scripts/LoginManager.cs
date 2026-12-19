using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class LoginManager : MonoBehaviour
{
    public UserManager userManager;
    public APIManager api;

    [Header("Single Player Login")]
    public TMP_Dropdown p1Dropdown;
    public TMP_InputField p1UsernameInput; // Text input for username (recommended for online)
    public TMP_InputField p1Password;
    public TextMeshProUGUI p1Status;

    [Header("Online Room Controls")]
    public TMP_Dropdown p2Dropdown;
    public TMP_InputField p2Password; // Used as Room Code Input
    public TextMeshProUGUI p2Status;

    [Header("Registration")]
    public TMP_InputField regUsername;
    public TMP_InputField regPassword;
    public TextMeshProUGUI registerStatus;
    public GameObject registerPanel;

    private GameObject playerPanel1Obj;
    private GameObject playerPanel2Obj;
    private GameObject startBtnObj;
    private GameObject backBtnObj;

    void Start()
    {
        FindUIReferences();
        SetupUI();
        PopulateDropdowns();
    }

    void FindUIReferences()
    {
        Transform canvas = transform.parent;
        if (canvas != null)
        {
            Transform p1 = canvas.Find("PlayerPanel1");
            if (p1 != null) playerPanel1Obj = p1.gameObject;

            Transform p2 = canvas.Find("PlayerPanel2");
            if (p2 != null) playerPanel2Obj = p2.gameObject;

            Transform sBtn = canvas.Find("Start_Btn");
            if (sBtn != null) startBtnObj = sBtn.gameObject;

            Transform bBtn = canvas.Find("Back_Btn");
            if (bBtn != null) backBtnObj = bBtn.gameObject;

            // Auto-detect username input field if added
            if (p1UsernameInput == null && playerPanel1Obj != null)
            {
                Transform uInput = playerPanel1Obj.transform.Find("P1_Username");
                if (uInput == null) uInput = playerPanel1Obj.transform.Find("UsernameInput");
                if (uInput != null) p1UsernameInput = uInput.GetComponent<TMP_InputField>();
            }
        }

        if (p1UsernameInput != null && PlayerPrefs.HasKey("LastUsername"))
        {
            p1UsernameInput.text = PlayerPrefs.GetString("LastUsername");
        }
    }

    void SetupUI()
    {
        Transform canvas = transform.parent;
        Transform titleObj = canvas?.Find("TitleText");
        TextMeshProUGUI titleText = titleObj?.GetComponent<TextMeshProUGUI>();

        if (titleText != null)
        {
            titleText.text = "<b>DUEL ARENA</b>\n<size=50%>LOGIN / REGISTER</size>";
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
        }

        // Show Login Panel and center it
        if (playerPanel1Obj != null)
        {
            playerPanel1Obj.SetActive(true);
            RectTransform rt = playerPanel1Obj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchoredPosition = new Vector2(0f, 50f);
            }
        }

        // Hide legacy Player 2 and Start buttons (LoginScreen is exclusively for initial login)
        if (playerPanel2Obj != null) playerPanel2Obj.SetActive(false);
        if (startBtnObj != null) startBtnObj.SetActive(false);

        Transform p1Title = playerPanel1Obj != null ? playerPanel1Obj.transform.Find("Player1_text") : canvas?.Find("Player1_text");
        if (p1Title != null)
        {
            TextMeshProUGUI t = p1Title.GetComponent<TextMeshProUGUI>();
            if (t != null)
            {
                t.text = "<b>PLAYER LOGIN</b>";
                t.fontStyle = FontStyles.Bold;
                t.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform p2Title = playerPanel2Obj != null ? playerPanel2Obj.transform.Find("Player2_text") : canvas?.Find("Player2_text");
        if (p2Title != null) p2Title.gameObject.SetActive(false);

        if (p1Status != null)
        {
            p1Status.text = "Enter Username and Password";
            p1Status.color = Color.white;
            p1Status.fontStyle = FontStyles.Bold;
            p1Status.alignment = TextAlignmentOptions.Center;
        }

        if (backBtnObj != null)
        {
            TextMeshProUGUI bTxt = backBtnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (bTxt != null)
            {
                bTxt.text = "<b>Exit</b>";
                bTxt.fontStyle = FontStyles.Bold;
                bTxt.alignment = TextAlignmentOptions.Center;
            }
        }
    }

    public void PopulateDropdowns()
    {
        StartCoroutine(PopulateFromAPI());
    }

    IEnumerator PopulateFromAPI()
    {
        yield return StartCoroutine(api.GetUsers());

        if (p1Dropdown != null)
        {
            p1Dropdown.ClearOptions();
            p1Dropdown.AddOptions(api.fetchedUsers);

            // If already logged in, select current user
            if (!string.IsNullOrEmpty(GameData.currentUser))
            {
                int idx = api.fetchedUsers.IndexOf(GameData.currentUser);
                if (idx >= 0) p1Dropdown.value = idx;
            }
        }

        if (p2Dropdown != null)
        {
            p2Dropdown.ClearOptions();
            List<string> options = new List<string> { "-- Quick Options --", "Server: Localhost (3000)" };
            p2Dropdown.AddOptions(options);
        }
    }

    // =================================================================
    // LOGIN (DEVICE PLAYER)
    // =================================================================

    public void LoginP1()
    {
        if (GameData.is1v1LobbyMode && !string.IsNullOrEmpty(GameData.currentUser))
        {
            // Already logged in in 1v1 lobby
            p1Status.text = "Logged in: " + GameData.currentUser;
            return;
        }

        string username = "";
        if (p1UsernameInput != null && !string.IsNullOrEmpty(p1UsernameInput.text.Trim()))
        {
            username = p1UsernameInput.text.Trim();
        }
        else if (p1Dropdown != null && p1Dropdown.options.Count > 0)
        {
            username = p1Dropdown.options[p1Dropdown.value].text;
        }

        if (string.IsNullOrEmpty(username))
        {
            p1Status.text = "Enter username!";
            p1Status.color = Color.red;
            return;
        }

        if (p1Password.text == "")
        {
            p1Status.text = "Enter password!";
            p1Status.color = Color.red;
            return;
        }

        StartCoroutine(LoginRoutine(username, p1Password.text));
    }

    IEnumerator LoginRoutine(string username, string password)
    {
        p1Status.text = "Logging in...";
        p1Status.color = Color.yellow;

        yield return StartCoroutine(api.Login(username, password));

        if (api.lastLoginSuccess)
        {
            GameData.currentUser = username;
            GameData.myUsername = username;
            GameData.player1Name = username;
            // Token is stored by APIManager.Login into GameData.currentUserToken automatically

            PlayerPrefs.SetString("LastUsername", username);
            PlayerPrefs.Save();

            p1Status.text = "Login successful! Entering game...";
            p1Status.color = Color.green;
            p1Password.text = "";

            yield return new WaitForSeconds(0.6f);

            // Flow: Once logged in, immediately enter MainMenu!
            GameData.is1v1LobbyMode = false;
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            p1Status.text = "Wrong password!";
            p1Status.color = Color.red;
        }
    }

    // =================================================================
    // JOIN ONLINE ROOM (P2_LoginBtn in scene)
    // =================================================================

    public void LoginP2()
    {
        JoinRoomClicked();
    }

    public void JoinRoomClicked()
    {
        if (string.IsNullOrEmpty(GameData.currentUser))
        {
            if (p2Status != null)
            {
                p2Status.text = "Please log in first!";
                p2Status.color = Color.red;
            }
            return;
        }

        string roomCode = p2Password != null ? p2Password.text.Trim() : "";

        // Check if user is configuring server URL
        if (roomCode.StartsWith("http://") || roomCode.StartsWith("https://"))
        {
            GameData.serverURL = roomCode;
            p2Status.text = "Server set to: " + roomCode;
            p2Status.color = Color.green;
            p2Password.text = "";
            PopulateDropdowns();
            return;
        }

        if (string.IsNullOrEmpty(roomCode))
        {
            if (p2Status != null)
            {
                p2Status.text = "Enter a 4-digit Room Code!";
                p2Status.color = Color.red;
            }
            return;
        }

        StartCoroutine(JoinRoomRoutine(roomCode));
    }

    IEnumerator JoinRoomRoutine(string roomCode)
    {
        p2Status.text = "Connecting to room " + roomCode + "...";
        p2Status.color = Color.yellow;

        bool joined = false;
        string errorMsg = "";

        yield return StartCoroutine(api.JoinOnlineRoom(GameData.currentUser, roomCode, (success, msg) =>
        {
            joined = success;
            errorMsg = msg;
        }));

        if (joined)
        {
            p2Status.text = "Connected! Joining arena...";
            p2Status.color = Color.green;

            GameData.currentRoomCode = roomCode;
            GameData.isHost = false;
            GameData.isOnlineMatch = true;

            // Fetch room status to get host name and map
            yield return StartCoroutine(api.GetOnlineRoomStatus(roomCode, (status) =>
            {
                if (status != null && status.success)
                {
                    GameData.player1Name = status.host;
                    GameData.player2Name = GameData.currentUser;
                    GameData.selectedMap = status.mapId;
                }
            }));

            yield return new WaitForSeconds(0.5f);
            SceneManager.LoadScene("DualScene");
        }
        else
        {
            p2Status.text = "Failed to join: " + (string.IsNullOrEmpty(errorMsg) ? "Room not found or full" : errorMsg);
            p2Status.color = Color.red;
        }
    }

    // =================================================================
    // CREATE ONLINE ROOM (Start_Btn in scene)
    // =================================================================

    public void GoToMapSelection()
    {
        CreateRoomClicked();
    }

    public void CreateRoomClicked()
    {
        if (string.IsNullOrEmpty(GameData.currentUser))
        {
            if (p1Status != null)
            {
                p1Status.text = "Login required first!";
                p1Status.color = Color.red;
            }
            return;
        }

        GameData.isHost = true;
        GameData.isOnlineMatch = true;
        GameData.player1Name = GameData.currentUser;
        GameData.player2Name = "Waiting for Opponent...";

        // Host selects map in MapSelection scene, which creates the room!
        SceneManager.LoadScene("MapSelection");
    }

    // =================================================================
    // REGISTRATION
    // =================================================================

    public void RegisterUser()
    {
        if (regUsername.text == "" || regPassword.text == "")
        {
            registerStatus.text = "Fill all fields!";
            registerStatus.color = Color.red;
            return;
        }

        StartCoroutine(Register_API(regUsername.text, regPassword.text));
    }

    IEnumerator Register_API(string username, string password)
    {
        yield return StartCoroutine(api.Register(username, password));

        if (api.lastRegisterSuccess)
        {
            registerStatus.text = "Registered successfully!";
            registerStatus.color = Color.green;

            PopulateDropdowns();
            if (p1UsernameInput != null) p1UsernameInput.text = username;
            regUsername.text = "";
            regPassword.text = "";
        }
        else
        {
            registerStatus.text = "Username already exists!";
            registerStatus.color = Color.red;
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

    public void OnP1DropdownChanged()
    {
        if (p1Status != null)
        {
            p1Status.text = "Enter password to login";
            p1Status.color = Color.white;
        }
    }

    public void OnP2DropdownChanged()
    {
        if (p2Dropdown != null && p2Dropdown.value == 1)
        {
            GameData.serverURL = "http://localhost:3000";
            if (p2Status != null)
            {
                p2Status.text = "Server set to http://localhost:3000";
                p2Status.color = Color.cyan;
            }
        }
    }

    public void GoBack()
    {
        Application.Quit();
        Debug.Log("Quit application from LoginScreen");
    }
}
