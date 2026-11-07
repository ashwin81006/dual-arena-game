using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    public TextMeshProUGUI userStatusText;

    void Start()
    {
        // Enforce: User must be logged in to access anything!
        if (string.IsNullOrEmpty(GameData.currentUser))
        {
            Debug.Log("🔒 No user logged in! Redirecting to LoginScreen...");
            SceneManager.LoadScene("LoginScreen");
            return;
        }

        // Display current user
        if (userStatusText != null)
        {
            userStatusText.text = "Logged in: <b>" + GameData.currentUser + "</b>";
        }
        else
        {
            // Try to find TitleText to display user info subtitle
            Transform titleObj = transform.Find("TitleText");
            if (titleObj != null)
            {
                TextMeshProUGUI t = titleObj.GetComponent<TextMeshProUGUI>();
                if (t != null && !t.text.Contains(GameData.currentUser))
                {
                    t.text = "DUEL ARENA\n<size=50%><color=#90EE90>Player: " + GameData.currentUser + "</color></size>";
                }
            }
        }
    }

    public void Load1v1()
    {
        Debug.Log("Button pressed: 1v1");
        GameData.isTournamentMode = false;
        SceneManager.LoadScene("1v1Room");
    }

    public void LoadTournament()
    {
        Debug.Log("Button pressed: Tournament");
        GameData.lastWinner = "";
        GameData.tournamentMatchIndex = 0;
        GameData.tournamentFinished = false;
        GameData.tournamentMatches.Clear();
        GameData.tournamentPlayers.Clear();
        GameData.isTournamentMode = true;
        SceneManager.LoadScene("TournamentSelect");
    }

    public void LoadStats()
    {
        Debug.Log("Button pressed: Stats");
        SceneManager.LoadScene("PreStat");
    }

    public void LoadHTP()
    {
        SceneManager.LoadScene("HowToPlay");
    }

    public void LoadAbout()
    {
        SceneManager.LoadScene("AboutScene");
    }

    public void Logout()
    {
        Debug.Log("Logging out user: " + GameData.currentUser);
        GameData.currentUser = "";
        GameData.myUsername = "";
        SceneManager.LoadScene("LoginScreen");
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Game Closed");
    }
}
