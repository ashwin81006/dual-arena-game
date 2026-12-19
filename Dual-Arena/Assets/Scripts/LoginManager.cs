using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class LoginManager : MonoBehaviour
{
    public APIManager api;

    [Header("Single Player Login")]
    public TMP_Dropdown p1Dropdown;
    public TMP_InputField p1UsernameInput; // Text input for username (recommended for online)
    public TMP_InputField p1Password;
    public TextMeshProUGUI p1Status;

    [Header("Registration")]
    public TMP_InputField regUsername;
    public TMP_InputField regPassword;
    public TextMeshProUGUI registerStatus;
    public GameObject registerPanel;

    private GameObject playerPanel1Obj;
    private GameObject playerPanel2Obj;
    private GameObject startBtnObj;
    private GameObject backBtnObj;
    private TMP_InputField serverUrlInput;

    void Start()
    {
        FindUIReferences();
        SetupUI();
        CreateServerConfigBar();
        DuelArenaUITheme.ApplyThemeToActiveScene();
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

        if (PlayerPrefs.HasKey("LastUsername"))
        {
            PlayerPrefs.DeleteKey("LastUsername");
            PlayerPrefs.Save();
        }
        if (p1UsernameInput != null)
        {
            p1UsernameInput.text = "";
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
            RectTransform srt = p1Status.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchoredPosition = new Vector2(0f, -205f);
                srt.sizeDelta = new Vector2(860f, 52f);
            }
            p1Status.text = "Enter Username and Password";
            p1Status.color = Color.white;
            p1Status.fontStyle = FontStyles.Bold;
            p1Status.alignment = TextAlignmentOptions.Center;
        }

        if (registerPanel != null)
        {
            Transform regTitle = registerPanel.transform.Find("Title");
            if (regTitle != null)
            {
                RectTransform rtrt = regTitle.GetComponent<RectTransform>();
                if (rtrt != null) rtrt.anchoredPosition = new Vector2(0f, 400f);
                TextMeshProUGUI rTmp = regTitle.GetComponent<TextMeshProUGUI>();
                if (rTmp != null) rTmp.alignment = TextAlignmentOptions.Center;
            }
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

    void CreateServerConfigBar()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // Avoid duplicating if Start runs again or object already exists
        if (canvas.transform.Find("ServerConfigBar") != null) return;

        GameObject bar = new GameObject("ServerConfigBar");
        bar.transform.SetParent(canvas.transform, false);
        RectTransform brt = bar.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -295f);
        brt.sizeDelta = new Vector2(760f, 64f);

        // Input field for Server IP / URL
        GameObject inputObj = new GameObject("ServerUrlInput");
        inputObj.transform.SetParent(bar.transform, false);
        RectTransform irt = inputObj.AddComponent<RectTransform>();
        irt.anchorMin = new Vector2(0.5f, 0.5f);
        irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.pivot = new Vector2(0.5f, 0.5f);
        irt.anchoredPosition = new Vector2(-120f, 0f);
        irt.sizeDelta = new Vector2(460f, 58f);

        Image inputBg = inputObj.AddComponent<Image>();
        inputBg.color = Color.white;

        GameObject textArea = new GameObject("Text Area");
        textArea.transform.SetParent(inputObj.transform, false);
        RectTransform tart = textArea.AddComponent<RectTransform>();
        tart.anchorMin = Vector2.zero;
        tart.anchorMax = Vector2.one;
        tart.offsetMin = new Vector2(14f, 6f);
        tart.offsetMax = new Vector2(-14f, -6f);
        textArea.AddComponent<RectMask2D>();

        GameObject phObj = new GameObject("Placeholder");
        phObj.transform.SetParent(textArea.transform, false);
        RectTransform phrt = phObj.AddComponent<RectTransform>();
        phrt.anchorMin = Vector2.zero;
        phrt.anchorMax = Vector2.one;
        phrt.offsetMin = Vector2.zero;
        phrt.offsetMax = Vector2.zero;
        TextMeshProUGUI phTmp = phObj.AddComponent<TextMeshProUGUI>();
        phTmp.text = "Server IP (e.g. 172.26.228.170)";
        phTmp.fontSize = 22f;
        phTmp.alignment = TextAlignmentOptions.MidlineLeft;
        phTmp.color = new Color(0.45f, 0.45f, 0.45f, 1f);

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(textArea.transform, false);
        RectTransform trt = txtObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        TextMeshProUGUI txtTmp = txtObj.AddComponent<TextMeshProUGUI>();
        txtTmp.fontSize = 22f;
        txtTmp.fontStyle = FontStyles.Bold;
        txtTmp.alignment = TextAlignmentOptions.MidlineLeft;
        txtTmp.color = Color.black;

        serverUrlInput = inputObj.AddComponent<TMP_InputField>();
        serverUrlInput.targetGraphic = inputBg;
        serverUrlInput.textViewport = tart;
        serverUrlInput.textComponent = txtTmp;
        serverUrlInput.placeholder = phTmp;
        serverUrlInput.text = GameData.serverURL;

        // Save Server button
        GameObject btnObj = new GameObject("SaveServerBtn");
        btnObj.transform.SetParent(bar.transform, false);
        RectTransform sbrt = btnObj.AddComponent<RectTransform>();
        sbrt.anchorMin = new Vector2(0.5f, 0.5f);
        sbrt.anchorMax = new Vector2(0.5f, 0.5f);
        sbrt.pivot = new Vector2(0.5f, 0.5f);
        sbrt.anchoredPosition = new Vector2(230f, 0f);
        sbrt.sizeDelta = new Vector2(210f, 58f);

        Image btnBg = btnObj.AddComponent<Image>();
        btnBg.color = Color.white;
        Button saveBtn = btnObj.AddComponent<Button>();
        saveBtn.targetGraphic = btnBg;
        saveBtn.onClick.AddListener(SaveServerURL);

        GameObject bTxtObj = new GameObject("Text (TMP)");
        bTxtObj.transform.SetParent(btnObj.transform, false);
        RectTransform btrt = bTxtObj.AddComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.offsetMin = Vector2.zero;
        btrt.offsetMax = Vector2.zero;
        TextMeshProUGUI bTmp = bTxtObj.AddComponent<TextMeshProUGUI>();
        bTmp.text = "Set Server";
        bTmp.color = Color.black;
        bTmp.alignment = TextAlignmentOptions.Center;
    }

    public void SaveServerURL()
    {
        if (serverUrlInput == null) return;
        GameData.serverURL = serverUrlInput.text;
        serverUrlInput.text = GameData.serverURL;
        if (p1Status != null)
        {
            p1Status.text = "Server: " + GameData.serverURL + " (Connecting...)";
            p1Status.color = Color.yellow;
        }
        StartCoroutine(TestServerAndRefreshUsers());
    }

    IEnumerator TestServerAndRefreshUsers()
    {
        yield return StartCoroutine(api.GetUsers());
        PopulateDropdowns();
        if (p1Status != null)
        {
            if (api.fetchedUsers != null && api.fetchedUsers.Count > 0)
            {
                p1Status.text = "Connected to " + GameData.serverURL;
                p1Status.color = Color.green;
            }
            else
            {
                p1Status.text = "Check server at " + GameData.serverURL;
                p1Status.color = Color.red;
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
    }

    // =================================================================
    // LOGIN (DEVICE PLAYER)
    // =================================================================

    public void LoginP1()
    {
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

        if (string.IsNullOrEmpty(p1Password.text))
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
            p1Status.text = "Login successful! Entering game...";
            p1Status.color = Color.green;
            p1Password.text = "";

            yield return new WaitForSeconds(0.6f);

            GameData.is1v1LobbyMode = false;
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            p1Status.text = !string.IsNullOrEmpty(api.lastLoginError) ? api.lastLoginError : "Wrong password!";
            p1Status.color = Color.red;
        }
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

        StartCoroutine(Register_API(regUsername.text.Trim(), regPassword.text));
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

    public void GoBack()
    {
        Application.Quit();
        Debug.Log("Quit application from LoginScreen");
    }
}
