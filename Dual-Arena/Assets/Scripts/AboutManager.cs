using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AboutManager : MonoBehaviour
{
    public GameObject g1;
    public GameObject g2;
    public GameObject g3;
    public GameObject g4;
    public GameObject panel;

    private Coroutine overlayRoutine;

    public void cm1() => StartOverlay(g1);
    public void cm2() => StartOverlay(g2);
    public void cm3() => StartOverlay(g3);
    public void cm4() => StartOverlay(g4);

    void StartOverlay(GameObject target)
    {
        if (overlayRoutine != null) StopCoroutine(overlayRoutine);
        if (g1 != null) g1.SetActive(false);
        if (g2 != null) g2.SetActive(false);
        if (g3 != null) g3.SetActive(false);
        if (g4 != null) g4.SetActive(false);
        overlayRoutine = StartCoroutine(ShowOverlay(target));
    }

    IEnumerator ShowOverlay(GameObject target)
    {
        if (panel != null) panel.SetActive(true);
        if (target != null) target.SetActive(true);
        yield return new WaitForSeconds(2f);
        if (panel != null) panel.SetActive(false);
        if (target != null) target.SetActive(false);
        overlayRoutine = null;
    }

    public void back() => Back();

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
