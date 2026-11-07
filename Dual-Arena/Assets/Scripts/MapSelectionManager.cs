using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class MapSelectionManager : MonoBehaviour
{
    public TextMeshProUGUI statusText;
    public GameObject[] highlights;
    public APIManager api;

    string[] mapsname = { "Castle Arena", "Colosseum Arena", "Prison Arena", "Cave Arena" };
    int selectedMap = -1;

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

        if (GameData.isHost && !GameData.isTournamentMode)
        {
            GameData.currentRoomCode = "";
            if (statusText != null)
            {
                statusText.text = "Click a map to generate your 1v1 Room Code";
                statusText.color = Color.white;
            }
        }
    }

    public void SelectMap(int index)
    {
        GameData.selectedMap = index;
        selectedMap = index;

        if (highlights != null)
        {
            for (int i = 0; i < highlights.Length; i++)
            {
                if (highlights[i] != null) highlights[i].SetActive(false);
            }

            if (index >= 0 && index < highlights.Length && highlights[index] != null)
            {
                highlights[index].SetActive(true);
            }
        }

        if (GameData.isHost && !GameData.isTournamentMode)
        {
            if (string.IsNullOrEmpty(GameData.currentRoomCode))
            {
                StartCoroutine(CreateRoomAndShowCode(index));
            }
            else
            {
                if (statusText != null)
                {
                    statusText.text = "Map: " + mapsname[index] + " | CODE: " + GameData.currentRoomCode + "\nShare code with opponent & click Start!";
                    statusText.color = Color.green;
                }
            }
        }
        else
        {
            if (statusText != null)
            {
                statusText.text = "Selected Map: " + mapsname[index];
            }
        }
    }

    IEnumerator CreateRoomAndShowCode(int index)
    {
        if (statusText != null)
        {
            statusText.text = "Creating online room for " + mapsname[index] + "...";
            statusText.color = Color.yellow;
        }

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
            if (statusText != null)
            {
                statusText.text = "ROOM CODE: " + code + "\nShare code with Player 2 & click Start!";
                statusText.color = Color.green;
            }
        }
        else
        {
            if (statusText != null)
            {
                statusText.text = "Failed to create online room. Check server connection!";
                statusText.color = Color.red;
            }
        }
    }

    public void StartGame()
    {
        if (selectedMap == -1)
        {
            if (statusText != null) statusText.text = "Select a map!";
            return;
        }

        // If in tournament mode, proceed to DualScene
        if (GameData.isTournamentMode)
        {
            SceneManager.LoadScene("DualScene");
            return;
        }

        // If hosting a 1v1 online room, check if room created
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
        if (statusText != null) statusText.text = "Creating online room...";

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
            if (statusText != null) statusText.text = "Room " + code + " created! Loading arena...";
            yield return new WaitForSeconds(0.4f);
            SceneManager.LoadScene("DualScene");
        }
        else
        {
            if (statusText != null) statusText.text = "Failed to create online room. Check server connection!";
        }
    }

    public void GoBack()
    {
        if (GameData.isTournamentMode)
            SceneManager.LoadScene("TournamentMatchScene");
        else
            SceneManager.LoadScene("1v1Room");
    }
}
