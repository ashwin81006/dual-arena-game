using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[System.Serializable]
public class MoveDataSend
{
    public string player;
    public string move;
    public int damage;
}

[System.Serializable]
public class RoundDataSend
{
    public int roundNumber;
    public List<MoveDataSend> moves;
}

public class RoundManager : MonoBehaviour
{
    public MoveSelectionManager moveManager;
    public SpriteRenderer backgroundRenderer;
    public Sprite[] maps;
    public APIManager api;

    List<RoundDataSend> allRounds = new List<RoundDataSend>();

    public GameObject p1Shield;
    public GameObject p2Shield;

    public Transform p1Transform;
    public Transform p2Transform;
    Vector3 p1StartPos;
    Vector3 p2StartPos;
    public GameObject resultPanel;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI statsText;
    public Slider player1HPBar;
    public Slider player2HPBar;

    public GameObject statusPanel;

    public GameObject playAgainButton;
    public GameObject nextMatchButton;
    public GameObject MapSelectButton;
    public GameObject mainMenuButton;

    public TextMeshProUGUI player1NameText;
    public TextMeshProUGUI player2NameText;
    public TextMeshProUGUI p1MoveText;
    public TextMeshProUGUI p2MoveText;

    public TextMeshProUGUI player1HPText;
    public TextMeshProUGUI player2HPText;

    public TextMeshProUGUI statusText;
    public TextMeshProUGUI roundText;

    public Animator p1Anim;
    public Animator p2Anim;

    public int player1HP = 100;
    public int player2HP = 100;
    public GameObject[] uiButtons;
    int lastP1Damage = 0;
    int lastP2Damage = 0;

    public int roundNumber = 1;

    private bool resultShown = false;
    public bool IsMatchEnded => resultShown;

    private GameObject quitButtonObj;
    private GameObject quitConfirmPanel;
    private TextMeshProUGUI quitConfirmText;
    private Button confirmQuitBtn;
    private GameObject resultCardObj;
    private Image resultCardImage;
    private Outline resultCardOutline;

    public void PlayAgain()
    {
        // Play Again removed per design — go back to 1v1 Menu instead
        GoTo1v1Menu();
    }

    public void GoToMainMenu()
    {
        StartCoroutine(LeaveAndLoadScene("MainMenu"));
    }

    public void GoTo1v1Menu()
    {
        StartCoroutine(LeaveAndLoadScene("1v1Room"));
    }

    public void GoToMap()
    {
        GoTo1v1Menu();
    }

    IEnumerator LeaveAndLoadScene(string sceneName)
    {
        string uname = !string.IsNullOrEmpty(GameData.currentUser) ? GameData.currentUser : GameData.myUsername;
        if (api != null && !string.IsNullOrEmpty(GameData.currentRoomCode) && !string.IsNullOrEmpty(uname))
        {
            yield return StartCoroutine(api.LeaveOnlineRoom(GameData.currentRoomCode, uname));
        }
        GameData.currentRoomCode = "";
        SceneManager.LoadScene(sceneName);
    }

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

        // Rebind HP texts to the actual P1_HP / P2_HP labels above the HP bars (and clear misplaced name-box HP labels)
        Canvas hudCanvas = FindFirstObjectByType<Canvas>();
        if (hudCanvas != null)
        {
            if (player1HPText != null && player1HPText.gameObject.name != "P1_HP")
                player1HPText.text = "";
            if (player2HPText != null && player2HPText.gameObject.name != "P2_HP")
                player2HPText.text = "";

            Transform p1HpTr = hudCanvas.transform.Find("p1_hpbg/P1_HP");
            if (p1HpTr != null) player1HPText = p1HpTr.GetComponent<TextMeshProUGUI>();

            Transform p2HpTr = hudCanvas.transform.Find("p2_hpbg/P2_HP");
            if (p2HpTr != null) player2HPText = p2HpTr.GetComponent<TextMeshProUGUI>();
        }

        // Prevent move log from overwriting player name labels
        if (p1MoveText == player1NameText) p1MoveText = null;
        if (p2MoveText == player2NameText) p2MoveText = null;

        UpdatePlayerNameLabels();

        UpdateMapBackground();
        DisableHudRaycasts();
        SetupEndScreenUI();
        CreateQuitUI();
        DuelArenaUITheme.ApplyThemeToActiveScene();

        if (p1Transform != null) p1StartPos = p1Transform.position;
        if (p2Transform != null) p2StartPos = p2Transform.position;

        if (p1Shield != null) p1Shield.SetActive(false);
        if (p2Shield != null) p2Shield.SetActive(false);

        UpdateHPUI();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        bool escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escapePressed = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (escapePressed && !resultShown && quitConfirmPanel != null)
        {
            if (quitConfirmPanel.activeSelf)
                CloseQuitConfirm();
            else
                OnQuitButtonClicked();
        }
    }

    public void UpdatePlayerNameLabels()
    {
        string myName = !string.IsNullOrEmpty(GameData.myUsername) ? GameData.myUsername : GameData.currentUser;
        bool p1IsMe = !string.IsNullOrEmpty(myName)
            ? string.Equals(GameData.player1Name, myName, System.StringComparison.OrdinalIgnoreCase)
            : GameData.isHost;
        bool p2IsMe = !p1IsMe && (!string.IsNullOrEmpty(myName)
            ? string.Equals(GameData.player2Name, myName, System.StringComparison.OrdinalIgnoreCase)
            : !GameData.isHost);

        Color selfColor = new Color(0.29f, 0.87f, 0.50f, 1f);     // Bright Emerald Green for current player
        Color opponentColor = new Color(0.98f, 0.65f, 0.65f, 1f); // Soft Coral for opponent
        Color waitingColor = new Color(0.80f, 0.84f, 0.90f, 1f);  // Neutral slate while waiting

        if (player1NameText != null)
        {
            player1NameText.fontStyle = FontStyles.Bold;
            player1NameText.color = p1IsMe ? selfColor : opponentColor;
            player1NameText.text = p1IsMe
                ? GameData.player1Name + " (YOU)"
                : GameData.player1Name;
            AddLabelShadow(player1NameText.gameObject);
        }

        if (player2NameText != null)
        {
            bool waiting = string.IsNullOrEmpty(GameData.player2Name) || GameData.player2Name.Contains("Waiting");
            player2NameText.fontStyle = FontStyles.Bold;
            player2NameText.color = p2IsMe ? selfColor : (waiting ? waitingColor : opponentColor);
            player2NameText.text = p2IsMe
                ? GameData.player2Name + " (YOU)"
                : GameData.player2Name;
            AddLabelShadow(player2NameText.gameObject);
        }

        if (roundText != null) AddLabelShadow(roundText.gameObject);
        if (player1HPText != null) AddLabelShadow(player1HPText.gameObject);
        if (player2HPText != null) AddLabelShadow(player2HPText.gameObject);
    }

    void AddLabelShadow(GameObject go)
    {
        if (go == null) return;
        Shadow sh = go.GetComponent<Shadow>();
        if (sh == null) sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.90f);
        sh.effectDistance = new Vector2(2f, -2f);
    }

    void DisableHudRaycasts()
    {
        if (statusPanel != null)
        {
            Image sImg = statusPanel.GetComponent<Image>();
            if (sImg != null) sImg.raycastTarget = false;
        }
        if (statusText != null)
        {
            statusText.raycastTarget = false;
            statusText.margin = Vector4.zero;
            RectTransform srt = statusText.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.anchoredPosition = Vector2.zero;
                srt.sizeDelta = new Vector2(-16f, -8f);
            }
        }
        if (roundText != null) roundText.raycastTarget = false;
        if (player1NameText != null) player1NameText.raycastTarget = false;
        if (player2NameText != null) player2NameText.raycastTarget = false;
        if (player1HPText != null) player1HPText.raycastTarget = false;
        if (player2HPText != null) player2HPText.raycastTarget = false;
    }

    void SetupEndScreenUI()
    {
        // Never show Play Again or Next Match
        if (playAgainButton != null) playAgainButton.SetActive(false);
        if (nextMatchButton != null) nextMatchButton.SetActive(false);

        if (resultPanel != null)
        {
            // Hide legacy "VICTORY!!!" TMP objects inside resultPanel so only our styled resultText is shown
            foreach (TextMeshProUGUI tmp in resultPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == resultText || tmp == statsText) continue;
                if (tmp.GetComponentInParent<Button>(true) != null) continue;
                tmp.gameObject.SetActive(false);
            }

            if (resultCardObj == null)
            {
                resultCardObj = new GameObject("ResultCard");
                resultCardObj.transform.SetParent(resultPanel.transform, false);
                resultCardObj.transform.SetSiblingIndex(0);

                RectTransform crt = resultCardObj.AddComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = Vector2.zero;
                crt.sizeDelta = new Vector2(920f, 520f);

                resultCardImage = resultCardObj.AddComponent<Image>();
                resultCardImage.color = new Color(0.06f, 0.07f, 0.10f, 0.96f);
                resultCardImage.raycastTarget = false;

                resultCardOutline = resultCardObj.AddComponent<Outline>();
                resultCardOutline.effectColor = new Color(1f, 1f, 1f, 0.5f);
                resultCardOutline.effectDistance = new Vector2(3f, -3f);
            }
        }

        if (resultText != null)
        {
            resultText.margin = Vector4.zero;
            resultText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform rt = resultText.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 130f);
                rt.sizeDelta = new Vector2(840f, 160f);
            }
            resultText.alignment = TextAlignmentOptions.Center;
            resultText.enableAutoSizing = true;
            resultText.fontSizeMin = 28;
            resultText.fontSizeMax = 52;
            resultText.fontStyle = FontStyles.Bold;
            resultText.color = Color.white;
        }

        if (statsText != null)
        {
            statsText.margin = Vector4.zero;
            statsText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform rt = statsText.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -25f);
                rt.sizeDelta = new Vector2(840f, 130f);
            }
            statsText.alignment = TextAlignmentOptions.Center;
            statsText.enableAutoSizing = true;
            statsText.fontSizeMin = 22;
            statsText.fontSizeMax = 32;
            statsText.color = Color.white;
        }

        if (mainMenuButton != null)
        {
            RectTransform rt = mainMenuButton.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-190f, -170f);
                rt.sizeDelta = new Vector2(320f, 74f);
            }
            TextMeshProUGUI lbl = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.gameObject.SetActive(true);
                lbl.text = "Main Menu";
                lbl.color = Color.black;
                lbl.fontStyle = FontStyles.Bold;
                lbl.fontWeight = FontWeight.Black;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.margin = Vector4.zero;
                lbl.raycastTarget = false;
                RectTransform lrt = lbl.GetComponent<RectTransform>();
                if (lrt != null)
                {
                    lrt.localScale = Vector3.one;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.anchoredPosition = Vector2.zero;
                    lrt.sizeDelta = Vector2.zero;
                }
            }

            Button btn = mainMenuButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(GoToMainMenu);
            }
        }

        if (MapSelectButton != null)
        {
            RectTransform rt = MapSelectButton.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(190f, -170f);
                rt.sizeDelta = new Vector2(320f, 74f);
            }
            TextMeshProUGUI lbl = MapSelectButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.gameObject.SetActive(true);
                lbl.text = "1v1 Menu";
                lbl.color = Color.black;
                lbl.fontStyle = FontStyles.Bold;
                lbl.fontWeight = FontWeight.Black;
                lbl.alignment = TextAlignmentOptions.Center;
                lbl.margin = Vector4.zero;
                lbl.raycastTarget = false;
                RectTransform lrt = lbl.GetComponent<RectTransform>();
                if (lrt != null)
                {
                    lrt.localScale = Vector3.one;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.anchoredPosition = Vector2.zero;
                    lrt.sizeDelta = Vector2.zero;
                }
            }

            Button btn = MapSelectButton.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(GoTo1v1Menu);
            }
        }
    }

    void CreateQuitUI()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        // 1. Top-center Quit button
        quitButtonObj = new GameObject("QuitMatchBtn");
        quitButtonObj.transform.SetParent(canvas.transform, false);
        // Place behind resultPanel so game-over covers it cleanly
        if (resultPanel != null)
        {
            quitButtonObj.transform.SetSiblingIndex(resultPanel.transform.GetSiblingIndex());
        }

        RectTransform qrt = quitButtonObj.AddComponent<RectTransform>();
        qrt.anchorMin = new Vector2(0.5f, 0.5f);
        qrt.anchorMax = new Vector2(0.5f, 0.5f);
        qrt.pivot = new Vector2(0.5f, 0.5f);
        qrt.anchoredPosition = new Vector2(0f, 470f);
        qrt.sizeDelta = new Vector2(170f, 56f);

        Image qImg = quitButtonObj.AddComponent<Image>();
        qImg.color = Color.white;
        Button qBtn = quitButtonObj.AddComponent<Button>();
        qBtn.targetGraphic = qImg;
        qBtn.onClick.AddListener(OnQuitButtonClicked);

        GameObject qTxtObj = new GameObject("Text (TMP)");
        qTxtObj.transform.SetParent(quitButtonObj.transform, false);
        RectTransform qtrt = qTxtObj.AddComponent<RectTransform>();
        qtrt.anchorMin = Vector2.zero;
        qtrt.anchorMax = Vector2.one;
        qtrt.offsetMin = Vector2.zero;
        qtrt.offsetMax = Vector2.zero;
        TextMeshProUGUI qTmp = qTxtObj.AddComponent<TextMeshProUGUI>();
        qTmp.text = "Quit";
        qTmp.color = Color.black;
        qTmp.alignment = TextAlignmentOptions.Center;

        // 2. Full-screen Quit Confirmation Modal
        quitConfirmPanel = new GameObject("QuitConfirmPanel");
        quitConfirmPanel.transform.SetParent(canvas.transform, false);
        if (resultPanel != null)
        {
            quitConfirmPanel.transform.SetSiblingIndex(resultPanel.transform.GetSiblingIndex());
        }

        RectTransform prt = quitConfirmPanel.AddComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;

        Image pImg = quitConfirmPanel.AddComponent<Image>();
        pImg.color = new Color(0f, 0f, 0f, 0.85f);

        // Centered Dialog Box
        GameObject box = new GameObject("ConfirmBox");
        box.transform.SetParent(quitConfirmPanel.transform, false);
        RectTransform brt = box.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = Vector2.zero;
        brt.sizeDelta = new Vector2(720f, 340f);

        Image boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(0.08f, 0.09f, 0.12f, 0.98f);

        GameObject msgObj = new GameObject("ConfirmText");
        msgObj.transform.SetParent(box.transform, false);
        RectTransform mrt = msgObj.AddComponent<RectTransform>();
        mrt.anchorMin = new Vector2(0.5f, 0.5f);
        mrt.anchorMax = new Vector2(0.5f, 0.5f);
        mrt.pivot = new Vector2(0.5f, 0.5f);
        mrt.anchoredPosition = new Vector2(0f, 55f);
        mrt.sizeDelta = new Vector2(640f, 160f);

        quitConfirmText = msgObj.AddComponent<TextMeshProUGUI>();
        quitConfirmText.text = "<b>QUIT MATCH?</b>\n\nLeaving now forfeits the match.\nYour opponent will win automatically.";
        quitConfirmText.fontSize = 30f;
        quitConfirmText.color = Color.white;
        quitConfirmText.alignment = TextAlignmentOptions.Center;

        // Confirm Quit Button
        GameObject confirmObj = new GameObject("ConfirmQuitBtn");
        confirmObj.transform.SetParent(box.transform, false);
        RectTransform crt = confirmObj.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = new Vector2(-165f, -95f);
        crt.sizeDelta = new Vector2(280f, 68f);

        Image cImg = confirmObj.AddComponent<Image>();
        cImg.color = Color.white;
        confirmQuitBtn = confirmObj.AddComponent<Button>();
        confirmQuitBtn.targetGraphic = cImg;
        confirmQuitBtn.onClick.AddListener(OnConfirmQuitClicked);

        GameObject cTxtObj = new GameObject("Text (TMP)");
        cTxtObj.transform.SetParent(confirmObj.transform, false);
        RectTransform ctrt = cTxtObj.AddComponent<RectTransform>();
        ctrt.anchorMin = Vector2.zero;
        ctrt.anchorMax = Vector2.one;
        ctrt.offsetMin = Vector2.zero;
        ctrt.offsetMax = Vector2.zero;
        TextMeshProUGUI cTmp = cTxtObj.AddComponent<TextMeshProUGUI>();
        cTmp.text = "Confirm Quit";
        cTmp.color = Color.black;
        cTmp.alignment = TextAlignmentOptions.Center;

        // Cancel Button
        GameObject cancelObj = new GameObject("CancelQuitBtn");
        cancelObj.transform.SetParent(box.transform, false);
        RectTransform xrt = cancelObj.AddComponent<RectTransform>();
        xrt.anchorMin = new Vector2(0.5f, 0.5f);
        xrt.anchorMax = new Vector2(0.5f, 0.5f);
        xrt.pivot = new Vector2(0.5f, 0.5f);
        xrt.anchoredPosition = new Vector2(165f, -95f);
        xrt.sizeDelta = new Vector2(280f, 68f);

        Image xImg = cancelObj.AddComponent<Image>();
        xImg.color = Color.white;
        Button cancelBtn = cancelObj.AddComponent<Button>();
        cancelBtn.targetGraphic = xImg;
        cancelBtn.onClick.AddListener(CloseQuitConfirm);

        GameObject xTxtObj = new GameObject("Text (TMP)");
        xTxtObj.transform.SetParent(cancelObj.transform, false);
        RectTransform xtrt = xTxtObj.AddComponent<RectTransform>();
        xtrt.anchorMin = Vector2.zero;
        xtrt.anchorMax = Vector2.one;
        xtrt.offsetMin = Vector2.zero;
        xtrt.offsetMax = Vector2.zero;
        TextMeshProUGUI xTmp = xTxtObj.AddComponent<TextMeshProUGUI>();
        xTmp.text = "Cancel";
        xTmp.color = Color.black;
        xTmp.alignment = TextAlignmentOptions.Center;

        quitConfirmPanel.SetActive(false);
    }

    public void OnQuitButtonClicked()
    {
        if (resultShown || quitConfirmPanel == null) return;

        bool hasOpponent = !string.IsNullOrEmpty(GameData.player2Name) && !GameData.player2Name.Contains("Waiting");
        if (quitConfirmText != null)
        {
            quitConfirmText.text = hasOpponent
                ? "<b>QUIT MATCH?</b>\n\nLeaving now forfeits the match.\nYour opponent will win automatically."
                : "<b>LEAVE ROOM?</b>\n\nNo opponent has joined yet.\nReturn to the Main Menu?";
        }

        quitConfirmPanel.SetActive(true);
    }

    public void CloseQuitConfirm()
    {
        if (quitConfirmPanel != null) quitConfirmPanel.SetActive(false);
    }

    public void OnConfirmQuitClicked()
    {
        if (confirmQuitBtn != null) confirmQuitBtn.interactable = false;
        resultShown = true;
        SetButtons(false);
        if (quitButtonObj != null) quitButtonObj.SetActive(false);

        if (moveManager != null)
        {
            moveManager.simulationRunning = true;
        }

        StartCoroutine(LeaveAndLoadScene("MainMenu"));
    }

    public void UpdateMapBackground()
    {
        if (maps != null && maps.Length > 0 && backgroundRenderer != null)
        {
            int mapIndex = Mathf.Clamp(GameData.selectedMap, 0, maps.Length - 1);
            backgroundRenderer.sprite = maps[mapIndex];

            // Ensure background renders in 2D World Space without tiling
            backgroundRenderer.drawMode = SpriteDrawMode.Simple;
            backgroundRenderer.transform.SetParent(null);
            backgroundRenderer.sortingOrder = -10;

            float finalScale = 1.2f;
            float yOffset = 0.35f;
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic && backgroundRenderer.sprite != null)
            {
                float camHeight = cam.orthographicSize * 2f;
                float camWidth = camHeight * cam.aspect;

                float spriteWidth = backgroundRenderer.sprite.bounds.size.x;
                float spriteHeight = backgroundRenderer.sprite.bounds.size.y;

                if (spriteWidth > 0 && spriteHeight > 0)
                {
                    float scaleX = camWidth / spriteWidth;
                    float scaleY = camHeight / spriteHeight;
                    float fillScale = Mathf.Max(scaleX, scaleY);
                    // Scale 16% beyond full-screen and shift slightly up so the baked-in top title bar is cropped out on every map
                    finalScale = fillScale * 1.16f;
                    yOffset = (camHeight * 0.16f) * 0.22f;
                }
            }
            backgroundRenderer.transform.position = new Vector3(0f, yOffset, 5f);
            backgroundRenderer.transform.localScale = new Vector3(finalScale, finalScale, 1f);
        }
    }

    void UpdateHPUI()
    {
        if (player1HPBar != null) player1HPBar.value = player1HP;
        if (player2HPBar != null) player2HPBar.value = player2HP;

        if (player1HPText != null) player1HPText.text = player1HP + " HP";
        if (player2HPText != null) player2HPText.text = player2HP + " HP";
    }

    public void StartSimulation()
    {
        if (resultShown) return;
        StartCoroutine(SimulateRounds());
    }

    string MoveName(int move)
    {
        if (move == 0) return "Light";
        if (move == 1) return "Heavy";
        if (move == 2) return "Block";
        return "Unknown";
    }

    public void ShowResult(string winnerName, string disconnectNote = "")
    {
        if (resultShown) return;
        resultShown = true;

        Debug.Log("🔥 Match ended! Winner: " + winnerName);

        if (quitConfirmPanel != null) quitConfirmPanel.SetActive(false);
        if (quitButtonObj != null) quitButtonObj.SetActive(false);
        if (statusPanel != null) statusPanel.SetActive(false);
        SetButtons(false);

        string myName = !string.IsNullOrEmpty(GameData.currentUser) ? GameData.currentUser : GameData.myUsername;
        bool isForfeit = !string.IsNullOrEmpty(disconnectNote);
        bool iAmWinner = string.Equals(winnerName, myName, System.StringComparison.OrdinalIgnoreCase);

        // Normal match end: Host saves to avoid double DB write.
        // Quit / Disconnect forfeit: the surviving winner saves so even if Host quit, the win is recorded once.
        bool shouldSave = isForfeit ? iAmWinner : GameData.isHost;

        if (shouldSave && api != null)
        {
            StartCoroutine(api.SaveMatchWithRounds(
                GameData.player1Name,
                GameData.player2Name,
                winnerName,
                GameData.selectedMap,
                allRounds
            ));

            StartCoroutine(api.FinishOnlineMatch(GameData.currentRoomCode, winnerName, null));
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            Image bgImg = resultPanel.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = new Color(0.02f, 0.03f, 0.05f, 0.88f);
            }
        }

        if (resultCardImage != null)
        {
            resultCardImage.color = new Color(0.06f, 0.07f, 0.10f, 0.97f);
        }
        if (resultCardOutline != null)
        {
            resultCardOutline.effectColor = iAmWinner
                ? new Color(0.98f, 0.80f, 0.08f, 0.95f)  // Gold Victory border
                : new Color(0.94f, 0.27f, 0.27f, 0.95f); // Crimson Defeat border
        }

        if (resultText != null)
        {
            string headline = iAmWinner
                ? "<color=#FFD700>YOU WIN!</color>"
                : "<color=#F87171>YOU LOSE</color>";
            string subColor = iAmWinner ? "#4ADE80" : "#FCA5A5";
            string sub = "\n<size=46%><color=" + subColor + ">Winner: <b>" + winnerName + "</b></color></size>";
            string note = isForfeit
                ? "\n<size=36%><color=#FDE047>(" + disconnectNote + ")</color></size>"
                : "";

            resultText.text = headline + sub + note;
        }

        if (statsText != null)
        {
            bool p1IsMe = !string.IsNullOrEmpty(myName)
                ? string.Equals(GameData.player1Name, myName, System.StringComparison.OrdinalIgnoreCase)
                : GameData.isHost;
            string p1Colored = p1IsMe
                ? "<color=#4ADE80><b>" + GameData.player1Name + " (YOU): " + player1HP + " HP</b></color>"
                : "<color=#FCA5A5>" + GameData.player1Name + ": " + player1HP + " HP</color>";
            string p2Colored = !p1IsMe
                ? "<color=#4ADE80><b>" + GameData.player2Name + " (YOU): " + player2HP + " HP</b></color>"
                : "<color=#FCA5A5>" + GameData.player2Name + ": " + player2HP + " HP</color>";

            statsText.text = "<b>FINAL HP</b>\n" + p1Colored + "   |   " + p2Colored +
                "\n<size=75%><color=#CBD5E1>Rounds Completed: " + allRounds.Count + "</color></size>";
        }

        // Only Main Menu and 1v1 Menu buttons — no Play Again button
        if (playAgainButton != null) playAgainButton.SetActive(false);
        if (nextMatchButton != null) nextMatchButton.SetActive(false);
        if (mainMenuButton != null)
        {
            mainMenuButton.SetActive(true);
            TextMeshProUGUI lbl = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.gameObject.SetActive(true);
                lbl.text = "Main Menu";
                lbl.color = Color.black;
            }
        }
        if (MapSelectButton != null)
        {
            MapSelectButton.SetActive(true);
            TextMeshProUGUI lbl = MapSelectButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null)
            {
                lbl.gameObject.SetActive(true);
                lbl.text = "1v1 Menu";
                lbl.color = Color.black;
            }
        }
    }

    IEnumerator SimulateRounds()
    {
        List<int> p1Moves = moveManager.player1Moves;
        List<int> p2Moves = moveManager.player2Moves;

        if (roundText != null) roundText.text = "ROUND " + roundNumber;

        for (int i = 0; i < 3; i++)
        {
            if (resultShown) yield break;

            if (p1Moves.Count > i && p2Moves.Count > i)
            {
                yield return StartCoroutine(ResolveRound(p1Moves[i], p2Moves[i]));
            }

            if (resultShown) yield break;

            if (player1HP <= 0 || player2HP <= 0)
                break;

            yield return new WaitForSeconds(2f);
        }

        if (resultShown) yield break;

        if (player1HP <= 0)
        {
            ShowResult(GameData.player2Name);
            if (p1Anim != null) p1Anim.SetTrigger("Death");
            yield break;
        }
        else if (player2HP <= 0)
        {
            ShowResult(GameData.player1Name);
            if (p2Anim != null) p2Anim.SetTrigger("Death");
            yield break;
        }

        // Neither died, advance round online
        if (GameData.isHost)
        {
            yield return StartCoroutine(api.AdvanceOnlineRound(
                GameData.currentRoomCode,
                roundNumber + 1,
                player1HP,
                player2HP,
                null
            ));
        }

        if (resultShown) yield break;

        roundNumber++;
        moveManager.ResetTurn();
        SetButtons(true);
    }

    public void SetButtons(bool state)
    {
        if (uiButtons != null)
        {
            foreach (GameObject btn in uiButtons)
            {
                if (btn != null) btn.SetActive(state);
            }
        }
    }

    int GetWinner(int p1, int p2)
    {
        if (p1 == p2) return 0;

        if (p1 == 0 && p2 == 2) return 1;
        if (p2 == 0 && p1 == 2) return 2;

        if (p1 == 2 && p2 == 1) return 1;
        if (p2 == 2 && p1 == 1) return 2;

        if (p1 == 1 && p2 == 0) return 1;
        if (p2 == 1 && p1 == 0) return 2;

        return 0;
    }

    IEnumerator ResolveRound(int p1Move, int p2Move)
    {
        if (resultShown) yield break;

        if (p1MoveText != null) p1MoveText.text = GameData.player1Name + " chooses " + MoveName(p1Move);
        yield return new WaitForSeconds(1f);
        if (resultShown) yield break;

        if (p2MoveText != null) p2MoveText.text = GameData.player2Name + " chooses " + MoveName(p2Move);

        if (statusText != null) statusText.text = "";

        yield return new WaitForSeconds(2f);
        if (resultShown) yield break;

        int winner = GetWinner(p1Move, p2Move);

        PlayAnimations(p1Move, p2Move, winner);

        yield return new WaitForSeconds(1.2f);
        if (resultShown) yield break;

        if (winner == 0)
        {
            if (statusText != null) statusText.text += "\nDraw!";
            yield return new WaitForSeconds(1.5f);
            yield break;
        }

        ShowResultMessage(winner, p1Move, p2Move);
        ApplyDamage(winner, p1Move, p2Move);

        yield return new WaitForSeconds(1.5f);
        if (resultShown) yield break;

        RoundDataSend round = new RoundDataSend();
        round.roundNumber = roundNumber;
        round.moves = new List<MoveDataSend>();

        round.moves.Add(new MoveDataSend
        {
            player = GameData.player1Name,
            move = MoveName(p1Move),
            damage = lastP1Damage
        });

        round.moves.Add(new MoveDataSend
        {
            player = GameData.player2Name,
            move = MoveName(p2Move),
            damage = lastP2Damage
        });

        allRounds.Add(round);
        if (p1MoveText != null) p1MoveText.text = "";
        if (p2MoveText != null) p2MoveText.text = "";
    }

    string FormatColoredPlayer(string playerName)
    {
        string myName = !string.IsNullOrEmpty(GameData.myUsername) ? GameData.myUsername : GameData.currentUser;
        bool isMe = !string.IsNullOrEmpty(myName) && string.Equals(playerName, myName, System.StringComparison.OrdinalIgnoreCase);
        return isMe
            ? "<color=#4ADE80><b>" + playerName + "</b></color>"
            : "<color=#FCA5A5><b>" + playerName + "</b></color>";
    }

    void ShowResultMessage(int winner, int p1Move, int p2Move)
    {
        if (statusText == null) return;

        string p1 = FormatColoredPlayer(GameData.player1Name);
        string p2 = FormatColoredPlayer(GameData.player2Name);

        if (winner == 0)
        {
            statusText.text = "Same moves!\nNo HP loss!";
            return;
        }

        if (winner == 1)
        {
            if (p1Move == 0)
                statusText.text = p1 + " lands a quick strike on " + p2;
            else if (p1Move == 1)
                statusText.text = p1 + " delivers a powerful blow on " + p2;
            else if (p1Move == 2)
                statusText.text = p1 + " perfectly defends!";
        }
        else if (winner == 2)
        {
            if (p2Move == 0)
                statusText.text = p2 + " lands a quick strike on " + p1;
            else if (p2Move == 1)
                statusText.text = p2 + " delivers a powerful blow on " + p1;
            else if (p2Move == 2)
                statusText.text = p2 + " perfectly defends!";
        }
    }

    IEnumerator MoveAttackReturn(Transform player, Animator anim, int move, Vector3 startPos, float dir, float distance, Animator targetToHit)
    {
        if (player == null) yield break;

        Vector3 target = startPos + new Vector3(distance * dir, 0, 0);
        float t = 0;

        while (t < 1)
        {
            t += Time.deltaTime * 4;
            player.position = Vector3.Lerp(startPos, target, t);
            yield return null;
        }

        yield return new WaitForSeconds(0.2f);

        TriggerMove(anim, move);

        if (targetToHit != null)
        {
            yield return new WaitForSeconds(0.2f);
            targetToHit.SetTrigger("Hit");
        }

        yield return new WaitForSeconds(0.8f);

        t = 0;
        while (t < 1)
        {
            t += Time.deltaTime * 5;
            player.position = Vector3.Lerp(target, startPos, t);
            yield return null;
        }
    }

    void PlayAnimations(int p1Move, int p2Move, int winner)
    {
        if (p1Move == 2 && p2Move == 2)
        {
            if (p1Shield != null) p1Shield.SetActive(true);
            if (p2Shield != null) p2Shield.SetActive(true);
            Invoke(nameof(HideP1Shield), 1.2f);
            Invoke(nameof(HideP2Shield), 1.2f);
        }
        else if (p1Move == 1 && p2Move == 2)
        {
            if (p2Shield != null) p2Shield.SetActive(true);
            Invoke(nameof(HideP2Shield), 1.2f);
        }
        else if (p2Move == 1 && p1Move == 2)
        {
            if (p1Shield != null) p1Shield.SetActive(true);
            Invoke(nameof(HideP1Shield), 1.2f);
        }

        if (p1Move == 2 && p2Move == 2)
        {
            if (p1Anim != null) p1Anim.SetTrigger("Block");
            if (p2Anim != null) p2Anim.SetTrigger("Block");
            return;
        }

        if (p1Move == 1 && p2Move == 2)
        {
            StartCoroutine(MoveAttackReturn(p1Transform, p1Anim, 1, p1StartPos, 1, 6.5f, null));
            if (p2Anim != null) p2Anim.SetTrigger("Block");
            return;
        }

        if (p2Move == 1 && p1Move == 2)
        {
            StartCoroutine(MoveAttackReturn(p2Transform, p2Anim, 1, p2StartPos, -1, 6.5f, null));
            if (p1Anim != null) p1Anim.SetTrigger("Block");
            return;
        }

        if (p1Move == 0 && p2Move == 1)
        {
            StartCoroutine(MoveAttackReturn(p2Transform, p2Anim, 1, p2StartPos, -1, 6.5f, p1Anim));
            return;
        }

        if (p2Move == 0 && p1Move == 1)
        {
            StartCoroutine(MoveAttackReturn(p1Transform, p1Anim, 1, p1StartPos, 1, 6.5f, p2Anim));
            return;
        }

        if (p1Move == p2Move)
        {
            StartCoroutine(MoveAttackReturn(p1Transform, p1Anim, p1Move, p1StartPos, 1, 3.5f, null));
            StartCoroutine(MoveAttackReturn(p2Transform, p2Anim, p2Move, p2StartPos, -1, 3.5f, null));
            return;
        }

        if (winner == 1)
        {
            StartCoroutine(MoveAttackReturn(p1Transform, p1Anim, p1Move, p1StartPos, 1, 6.5f, p2Anim));
        }
        else if (winner == 2)
        {
            StartCoroutine(MoveAttackReturn(p2Transform, p2Anim, p2Move, p2StartPos, -1, 6.5f, p1Anim));
        }
    }

    void TriggerMove(Animator anim, int move)
    {
        if (anim == null) return;
        if (move == 0) anim.SetTrigger("Light");
        if (move == 1) anim.SetTrigger("Heavy");
        if (move == 2) anim.SetTrigger("Block");
    }

    void HideP1Shield() { if (p1Shield != null) p1Shield.SetActive(false); }
    void HideP2Shield() { if (p2Shield != null) p2Shield.SetActive(false); }

    void ApplyDamage(int winner, int p1Move, int p2Move)
    {
        int lightDamage = Random.Range(18, 25);
        int heavyDamage = Random.Range(27, 35);
        int blockReflect = Random.Range(12, 17);

        if (p1Move == 1 && p2Move == 2)
        {
            lastP1Damage = 0;
            lastP2Damage = blockReflect;
            if (statusText != null) statusText.text = FormatColoredPlayer(GameData.player2Name) + " deflects the attack! Hard luck for " + FormatColoredPlayer(GameData.player1Name);
            DamagePlayer1(blockReflect);
            return;
        }

        if (p2Move == 1 && p1Move == 2)
        {
            lastP2Damage = 0;
            lastP1Damage = blockReflect;
            if (statusText != null) statusText.text = FormatColoredPlayer(GameData.player1Name) + " deflects the attack! Hard luck for " + FormatColoredPlayer(GameData.player2Name);
            DamagePlayer2(blockReflect);
            return;
        }

        lastP1Damage = 0;
        lastP2Damage = 0;

        if (winner == 1)
        {
            if (p1Move == 1) DamagePlayer2(heavyDamage);
            else if (p1Move == 0) DamagePlayer2(lightDamage);
        }
        else if (winner == 2)
        {
            if (p2Move == 1) DamagePlayer1(heavyDamage);
            else if (p2Move == 0) DamagePlayer1(lightDamage);
        }
    }

    void DamagePlayer1(int dmg)
    {
        string p1 = FormatColoredPlayer(GameData.player1Name);
        int actualDamage = Mathf.Min(dmg, player1HP);
        player1HP -= actualDamage;
        lastP2Damage = actualDamage;

        if (statusText != null) statusText.text += "\n<color=#F87171>-" + actualDamage + " HP</color> for " + p1;
        UpdateHPUI();
    }

    void DamagePlayer2(int dmg)
    {
        string p2 = FormatColoredPlayer(GameData.player2Name);
        int actualDamage = Mathf.Min(dmg, player2HP);
        player2HP -= actualDamage;
        lastP1Damage = actualDamage;

        if (statusText != null) statusText.text += "\n<color=#F87171>-" + actualDamage + " HP</color> for " + p2;
        UpdateHPUI();
    }
}
