using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerRow : MonoBehaviour
{
    public TextMeshProUGUI playerLabel;
    public TMP_Dropdown dropdown;
    public Button loginButton;
    public string selectedUsername;
    int playerIndex;
    bool isLocked = false;

    public PlayerSelectionManager manager;
    public PasswordManager passwordManager;

    public string GetSelectedUsername()
    {
        if (dropdown != null && dropdown.options.Count > dropdown.value)
            return dropdown.options[dropdown.value].text;
        return selectedUsername;
    }

    public void SetPlayerNumber(int index)
    {
        playerIndex = index;
        if (playerLabel != null) playerLabel.text = "Player " + index;
    }

    public void SetOnlinePlayer(int index, string username, bool isHost)
    {
        playerIndex = index;
        selectedUsername = username;
        isLocked = !string.IsNullOrEmpty(username);

        if (playerLabel != null)
        {
            if (string.IsNullOrEmpty(username))
            {
                playerLabel.text = "Player " + index + ": <color=grey>Waiting...</color>";
            }
            else
            {
                string tag = isHost ? " <color=yellow>[Host]</color>" : " <color=green>[Ready]</color>";
                playerLabel.text = "Player " + index + ": <b>" + username + "</b>" + tag;
            }
        }

        if (dropdown != null) dropdown.gameObject.SetActive(false);
        if (loginButton != null) loginButton.gameObject.SetActive(false);
    }

    public void OnLoginClicked()
    {
        if (isLocked) return;
        if (passwordManager != null) passwordManager.Open(this);
    }

    public void LockPlayer()
    {
        string username = GetSelectedUsername();
        if (manager != null && manager.selectedPlayers.Contains(username))
        {
            Debug.Log("Player already selected!");
            return;
        }

        isLocked = true;
        selectedUsername = username;

        if (dropdown != null) dropdown.interactable = false;
        if (loginButton != null) loginButton.interactable = false;

        if (manager != null)
        {
            manager.AddPlayer(username);
            manager.OnPlayerLocked();
        }
    }
}
