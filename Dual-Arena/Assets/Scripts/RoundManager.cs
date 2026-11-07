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

    public void PlayAgain()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        StartCoroutine(LeaveAndGoToMainMenu());
    }

    IEnumerator LeaveAndGoToMainMenu()
    {
        if (api != null && !string.IsNullOrEmpty(GameData.currentRoomCode) && !string.IsNullOrEmpty(GameData.currentUser))
        {
            yield return StartCoroutine(api.LeaveOnlineRoom(GameData.currentRoomCode, GameData.currentUser));
        }
        GameData.currentRoomCode = "";
        SceneManager.LoadScene("MainMenu");
    }

    public void GoToMap()
    {
        SceneManager.LoadScene("MapSelection");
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

        player1NameText.text = GameData.player1Name;
        player2NameText.text = GameData.player2Name;

        UpdateMapBackground();

        if (p1Transform != null) p1StartPos = p1Transform.position;
        if (p2Transform != null) p2StartPos = p2Transform.position;

        if (p1Shield != null) p1Shield.SetActive(false);
        if (p2Shield != null) p2Shield.SetActive(false);

        UpdateHPUI();
    }

    public void UpdateMapBackground()
    {
        if (maps != null && maps.Length > 0 && backgroundRenderer != null)
        {
            int mapIndex = Mathf.Clamp(GameData.selectedMap, 0, maps.Length - 1);
            backgroundRenderer.sprite = maps[mapIndex];

            // Ensure background is detached from UI Canvas so it renders in 2D World Space
            backgroundRenderer.transform.SetParent(null);
            backgroundRenderer.transform.position = new Vector3(0, 0, 5f);
            backgroundRenderer.sortingOrder = -10;

            // Dynamically scale sprite to completely cover the camera view on any screen aspect ratio (mobile / PC)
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
                    backgroundRenderer.transform.localScale = new Vector3(fillScale, fillScale, 1f);
                }
            }
            else
            {
                backgroundRenderer.transform.localScale = new Vector3(2.5f, 2.9f, 1f);
            }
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
        SetButtons(false);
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
        Debug.Log("🔥 Match ended! Winner: " + winnerName);

        // Host saves the match record to MySQL DB to avoid double entry
        if (GameData.isHost)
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
            if (!string.IsNullOrEmpty(disconnectNote))
            {
                resultText.text = "WINNER: " + winnerName + "\n<size=50%><color=yellow>(" + disconnectNote + ")</color></size>";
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

        GameData.lastWinner = winnerName;
        GameData.winnerProcessed = false;

        if (GameData.isTournamentMode)
        {
            // Report to online tournament manager
            StartCoroutine(api.ReportOnlineTournamentMatch(
                GameData.currentTournamentID,
                GameData.tournamentMatchIndex,
                winnerName,
                GameData.currentRound,
                null
            ));

            StartCoroutine(api.SaveTournamentMatch(
                GameData.currentTournamentID,
                GameData.tournamentMatchIndex,
                winnerName
            ));

            if (playAgainButton != null) playAgainButton.SetActive(false);
            if (mainMenuButton != null) mainMenuButton.SetActive(true);
            if (nextMatchButton != null) nextMatchButton.SetActive(true);
            if (MapSelectButton != null) MapSelectButton.SetActive(false);
        }
        else
        {
            if (playAgainButton != null) playAgainButton.SetActive(true);
            if (mainMenuButton != null) mainMenuButton.SetActive(true);
            if (MapSelectButton != null) MapSelectButton.SetActive(true);
            if (nextMatchButton != null) nextMatchButton.SetActive(false);
        }
    }

    public void GoToNextMatch()
    {
        SceneManager.LoadScene("TournamentMatchScene");
    }

    IEnumerator SimulateRounds()
    {
        List<int> p1Moves = moveManager.player1Moves;
        List<int> p2Moves = moveManager.player2Moves;

        if (roundText != null) roundText.text = "ROUND " + roundNumber;

        for (int i = 0; i < 3; i++)
        {
            if (p1Moves.Count > i && p2Moves.Count > i)
            {
                yield return StartCoroutine(ResolveRound(p1Moves[i], p2Moves[i]));
            }

            if (player1HP <= 0 || player2HP <= 0)
                break;

            yield return new WaitForSeconds(2f);
        }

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
        if (p1MoveText != null) p1MoveText.text = GameData.player1Name + " chooses " + MoveName(p1Move);
        yield return new WaitForSeconds(1f);
        if (p2MoveText != null) p2MoveText.text = GameData.player2Name + " chooses " + MoveName(p2Move);

        if (statusText != null) statusText.text = "";

        yield return new WaitForSeconds(2f);

        int winner = GetWinner(p1Move, p2Move);

        PlayAnimations(p1Move, p2Move, winner);

        yield return new WaitForSeconds(1.2f);

        if (winner == 0)
        {
            if (statusText != null) statusText.text += "\nDraw!";
            yield return new WaitForSeconds(1.5f);
            yield break;
        }

        ShowResultMessage(winner, p1Move, p2Move);
        ApplyDamage(winner, p1Move, p2Move);

        yield return new WaitForSeconds(1.5f);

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
