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

    public void cm1() => StartCoroutine(ShowOverlay(g1));
    public void cm2() => StartCoroutine(ShowOverlay(g2));
    public void cm3() => StartCoroutine(ShowOverlay(g3));
    public void cm4() => StartCoroutine(ShowOverlay(g4));

    IEnumerator ShowOverlay(GameObject target)
    {
        if (panel != null) panel.SetActive(true);
        if (target != null) target.SetActive(true);
        yield return new WaitForSeconds(2f);
        if (panel != null) panel.SetActive(false);
        if (target != null) target.SetActive(false);
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
