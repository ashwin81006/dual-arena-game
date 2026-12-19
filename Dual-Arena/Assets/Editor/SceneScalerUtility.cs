// Comprehensive Editor utility: Tools > Fix Canvas Scalers & UI Alignment (All Scenes)
// Sets CanvasScaler to 1920x1080 (0.5 match), bolds all button texts, titles, and labels,
// centers titles, prevents text overlaps, and normalizes local scales across all scenes.

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class SceneScalerUtility
{
    private const float REFERENCE_WIDTH  = 1920f;
    private const float REFERENCE_HEIGHT = 1080f;
    private const float MATCH_BLEND      = 0.5f;

    [MenuItem("Tools/Fix Canvas Scalers & UI Alignment (All Scenes)")]
    public static void FixAllScenes()
    {
        string[] scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        int fixedCount = 0;

        foreach (string guid in scenePaths)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool modified = false;

            // 1. Fix CanvasScalers to 1920x1080 (0.5 match)
            var scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var scaler in scalers)
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                    scaler.referenceResolution != new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT) ||
                    !Mathf.Approximately(scaler.matchWidthOrHeight, MATCH_BLEND))
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
                    scaler.matchWidthOrHeight = MATCH_BLEND;
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    EditorUtility.SetDirty(scaler);
                    modified = true;
                }
            }

            // 2. Fix Buttons & Button Labels (Bold, Large, Auto-sized, Centered)
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var btn in buttons)
            {
                RectTransform btnRt = btn.GetComponent<RectTransform>();
                if (btnRt != null)
                {
                    // Normalize button scale
                    if (btnRt.localScale != Vector3.one)
                    {
                        btnRt.localScale = Vector3.one;
                        EditorUtility.SetDirty(btnRt);
                        modified = true;
                    }
                }

                var texts = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in texts)
                {
                    bool textChanged = false;
                    RectTransform rt = t.rectTransform;

                    if (rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one)
                    {
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.offsetMin = new Vector2(10f, 4f);
                        rt.offsetMax = new Vector2(-10f, -4f);
                        textChanged = true;
                    }

                    // Bold font styling
                    if (t.fontStyle != FontStyles.Bold)
                    {
                        t.fontStyle = FontStyles.Bold;
                        textChanged = true;
                    }
                    if (t.fontWeight != FontWeight.Bold)
                    {
                        t.fontWeight = FontWeight.Bold;
                        textChanged = true;
                    }

                    // Large, prominent button font (30-46)
                    if (!t.enableAutoSizing)
                    {
                        t.enableAutoSizing = true;
                        textChanged = true;
                    }

                    if (t.fontSizeMin < 26f)
                    {
                        t.fontSizeMin = 28f;
                        textChanged = true;
                    }

                    if (t.fontSizeMax < 44f)
                    {
                        t.fontSizeMax = 46f;
                        textChanged = true;
                    }

                    if (t.alignment != TextAlignmentOptions.Center)
                    {
                        t.alignment = TextAlignmentOptions.Center;
                        textChanged = true;
                    }

                    if (textChanged)
                    {
                        EditorUtility.SetDirty(t);
                        modified = true;
                    }
                }
            }

            // 3. Fix Input Fields
            var inputFields = Object.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var inp in inputFields)
            {
                RectTransform inpRt = inp.GetComponent<RectTransform>();
                if (inpRt != null && inpRt.localScale != Vector3.one)
                {
                    inpRt.localScale = Vector3.one;
                    EditorUtility.SetDirty(inpRt);
                    modified = true;
                }

                if (inp.textComponent != null)
                {
                    inp.textComponent.fontStyle = FontStyles.Bold;
                    inp.textComponent.enableAutoSizing = true;
                    inp.textComponent.fontSizeMin = 22f;
                    inp.textComponent.fontSizeMax = 36f;
                    inp.textComponent.alignment = TextAlignmentOptions.Center;
                    EditorUtility.SetDirty(inp.textComponent);
                    modified = true;
                }
                if (inp.placeholder is TextMeshProUGUI ph)
                {
                    ph.fontStyle = FontStyles.Bold;
                    ph.enableAutoSizing = true;
                    ph.fontSizeMin = 22f;
                    ph.fontSizeMax = 36f;
                    ph.alignment = TextAlignmentOptions.Center;
                    EditorUtility.SetDirty(ph);
                    modified = true;
                }
            }

            // 4. Fix Standalone Labels & Headers
            var allTexts = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tmp in allTexts)
            {
                if (tmp.GetComponentInParent<Button>() != null) continue;
                if (tmp.GetComponentInParent<TMP_InputField>() != null) continue;

                RectTransform rt = tmp.rectTransform;
                if (rt != null && rt.localScale != Vector3.one)
                {
                    rt.localScale = Vector3.one;
                    EditorUtility.SetDirty(rt);
                    modified = true;
                }

                string goName = tmp.gameObject.name.ToLower();
                string textContent = (tmp.text ?? "").ToLower();

                // Main Headers & Titles
                if (goName.Contains("title") || goName.Contains("header") || textContent.Contains("duel arena") || tmp.fontSize > 60f)
                {
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontWeight = FontWeight.Bold;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 44f;
                    tmp.fontSizeMax = 82f;
                    tmp.alignment = TextAlignmentOptions.Center;

                    if (rt.sizeDelta.x < 900f)
                    {
                        rt.sizeDelta = new Vector2(1000f, Mathf.Max(rt.sizeDelta.y, 110f));
                    }

                    // Always center main titles horizontally
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);

                    EditorUtility.SetDirty(tmp);
                    modified = true;
                }
                // Section labels like "Enter Tournament name:", "Select Number of Players:"
                else if (textContent.Contains("enter") || textContent.Contains("select") || textContent.Contains("password") || textContent.Contains("username"))
                {
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontWeight = FontWeight.Bold;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 24f;
                    tmp.fontSizeMax = 38f;

                    if (rt.sizeDelta.x < 600f)
                    {
                        rt.sizeDelta = new Vector2(800f, Mathf.Max(rt.sizeDelta.y, 50f));
                    }
                    EditorUtility.SetDirty(tmp);
                    modified = true;
                }
                // Status Texts
                else if (goName.Contains("status") || goName.Contains("stat") || textContent.Contains("host:") || textContent.Contains("logged in"))
                {
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontWeight = FontWeight.Bold;
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = 22f;
                    tmp.fontSizeMax = 36f;
                    tmp.alignment = TextAlignmentOptions.Center;
                    EditorUtility.SetDirty(tmp);
                    modified = true;
                }
            }

            if (modified)
            {
                EditorSceneManager.SaveScene(scene);
                fixedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[UI Alignment Fixer] Successfully aligned, scaled, and bolded {fixedCount} scene(s).");
    }
}
#endif
