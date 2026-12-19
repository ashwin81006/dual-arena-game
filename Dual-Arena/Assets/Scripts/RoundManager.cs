using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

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

        if (player1NameText != null) player1NameText.text = GameData.player1Name;
        if (player2NameText != null) player2NameText.text = GameData.player2Name;

        UpdateMapBackground();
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
        if (Input.GetKeyDown(KeyCode.Escape) && !resultShown && quitConfirmPanel != null)
        {
            if (quitConfirmPanel.activeSelf)
                CloseQuitConfirm();
            else
                OnQuitButtonClicked();
        }
    }

    void SetupEndScreenUI()
    {
        // Never show Play Again or Next Match
        if (playAgainButton != null) playAgainButton.SetActive(false);
        if (nextMatchButton != null) nextMatchButton.SetActive(false);

        if (resultText != null)
        {
            RectTransform rt = resultText.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 150f);
                rt.sizeDelta = new Vector2(1000f, 150f);
            }
            resultText.alignment = TextAlignmentOptions.Center;
            resultText.enableAutoSizing = true;
            resultText.fontSizeMin = 30;
            resultText.fontSizeMax = 64;
            resultText.fontStyle = FontStyles.Bold;
            resultText.color = Color.white;
        }

        if (statsText != null)
        {
            RectTransform rt = statsText.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 0f);
                rt.sizeDelta = new Vector2(800f, 160f);
            }
            statsText.alignment = TextAlignmentOptions.Center;
            statsText.enableAutoSizing = true;
            statsText.fontSizeMin = 24;
            statsText.fontSizeMax = 38;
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
                rt.anchoredPosition = new Vector2(-210f, -190f);
                rt.sizeDelta = new Vector2(340f, 74f);
            }
            TextMeshProUGUI lbl = mainMenuButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null) lbl.text = "Main Menu";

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
                rt.anchoredPosition = new Vector2(210f, -190f);
                rt.sizeDelta = new Vector2(340f, 74f);
            }
            TextMeshProUGUI lbl = MapSelectButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (lbl != null) lbl.text = "1v1 Menu";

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

        if (player1HPText != null) player1HPText.text = player1HP.ToString();
        if (player2HPText != null) player2HPText.text = player2HP.ToString();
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

        if (resultPanel != null) resultPanel.SetActive(true);

        if (resultText != null)
        {
            if (isForfeit)
            {
                resultText.text = "WINNER: " + winnerName + "\n<size=50%><color=#FFD700>(" + disconnectNote + ")</color></size>";
            }
            else
            {
                resultText.text = "WINNER: " + winnerName;
            }
        }

        if (statsText != null)
        {
            statsText.text = "HP Remaining:\n" +
                GameData.player1Name + ": " + player1HP + "\n" +
                GameData.player2Name + ": " + player2HP;
        }

        // Only Main Menu and 1v1 Menu buttons — no Play Again button
        if (playAgainButton != null) playAgainButton.SetActive(false);
        if (nextMatchButton != null) nextMatchButton.SetActive(false);
        if (mainMenuButton != null) mainMenuButton.SetActive(true);
        if (MapSelectButton != null) MapSelectButton.SetActive(true);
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

    void ShowResultMessage(int winner, int p1Move, int p2Move)
    {
        if (statusText == null) return;

        string p1 = GameData.player1Name;
        string p2 = GameData.player2Name;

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
            if (statusText != null) statusText.text = GameData.player2Name + " deflects the attack! Hard luck for " + GameData.player1Name;
            DamagePlayer1(blockReflect);
            return;
        }

        if (p2Move == 1 && p1Move == 2)
        {
            lastP2Damage = 0;
            lastP1Damage = blockReflect;
            if (statusText != null) statusText.text = GameData.player1Name + " deflects the attack! Hard luck for " + GameData.player2Name;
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
        string p1 = GameData.player1Name;
        int actualDamage = Mathf.Min(dmg, player1HP);
        player1HP -= actualDamage;
        lastP2Damage = actualDamage;

        if (statusText != null) statusText.text += "\n-" + actualDamage + " HP for " + p1;
        UpdateHPUI();
    }

    void DamagePlayer2(int dmg)
    {
        string p2 = GameData.player2Name;
        int actualDamage = Mathf.Min(dmg, player2HP);
        player2HP -= actualDamage;
        lastP1Damage = actualDamage;

        if (statusText != null) statusText.text += "\n-" + actualDamage + " HP for " + p2;
        UpdateHPUI();
    }
}
