using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public static class DuelArenaUITheme
{
    private static Sprite rectSprite;
    private static bool initialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (initialized) return;
        initialized = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyThemeToActiveScene();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyThemeToActiveScene();
    }

    public static void ApplyThemeToActiveScene()
    {
        EnsureRectSprite();

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            StyleTitles(canvas);
            StyleInputFields(canvas);
            StyleButtons(canvas);
            ApplySafeAreaInsets(canvas);
        }
    }

    static void ApplySafeAreaInsets(Canvas canvas)
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;
        if (Mathf.Approximately(safe.x, 0f) &&
            Mathf.Approximately(safe.y, 0f) &&
            Mathf.Approximately(safe.width, Screen.width) &&
            Mathf.Approximately(safe.height, Screen.height))
        {
            return;
        }

        RectTransform canvasRt = canvas.GetComponent<RectTransform>();
        if (canvasRt == null) return;

        float canvasW = canvasRt.rect.width > 0 ? canvasRt.rect.width : 1920f;
        float canvasH = canvasRt.rect.height > 0 ? canvasRt.rect.height : 1080f;

        float leftInset = (safe.xMin / Screen.width) * canvasW;
        float rightInset = ((Screen.width - safe.xMax) / Screen.width) * canvasW;
        float bottomInset = (safe.yMin / Screen.height) * canvasH;
        float topInset = ((Screen.height - safe.yMax) / Screen.height) * canvasH;

        float halfW = canvasW * 0.5f;
        float halfH = canvasH * 0.5f;

        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            RectTransform child = canvas.transform.GetChild(i) as RectTransform;
            if (child == null) continue;

            string n = child.gameObject.name.ToLowerInvariant();
            if (n.Contains("bg") || n.Contains("background") || n.Contains("overlay")) continue;

            // Only nudge elements that actually touch or cross the unsafe bezel/notch zone
            Vector2 pos = child.anchoredPosition;
            Vector2 halfSize = child.rect.size * 0.5f;

            float minX = -halfW + leftInset + halfSize.x;
            float maxX = halfW - rightInset - halfSize.x;
            float minY = -halfH + bottomInset + halfSize.y;
            float maxY = halfH - topInset - halfSize.y;

            if (minX <= maxX) pos.x = Mathf.Clamp(pos.x, minX, maxX);
            if (minY <= maxY) pos.y = Mathf.Clamp(pos.y, minY, maxY);

            child.anchoredPosition = pos;
        }
    }

    static void StyleTitles(Canvas canvas)
    {
        foreach (TextMeshProUGUI tmp in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            string goName = tmp.gameObject.name.ToLower();
            if (goName == "title" || goName == "titletext")
            {
                tmp.margin = Vector4.zero;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
            }
        }
    }

    static void StyleInputFields(Canvas canvas)
    {
        foreach (TMP_InputField input in canvas.GetComponentsInChildren<TMP_InputField>(true))
        {
            Image bg = input.GetComponent<Image>();
            if (bg != null && IsDefaultUISprite(bg.sprite))
            {
                bg.sprite = rectSprite;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            Outline outline = input.GetComponent<Outline>();
            if (outline != null) Object.Destroy(outline);

            if (input.textComponent != null)
            {
                input.textComponent.color = Color.black;
            }
            if (input.placeholder is TextMeshProUGUI ph)
            {
                ph.color = new Color(0.45f, 0.45f, 0.45f, 1f);
            }
        }
    }

    static void StyleButtons(Canvas canvas)
    {
        foreach (Button btn in canvas.GetComponentsInChildren<Button>(true))
        {
            Image img = btn.GetComponent<Image>();
            if (img == null) continue;

            // Never overwrite custom artwork buttons (e.g. map thumbnails, move icons)
            if (!IsDefaultUISprite(img.sprite)) continue;

            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            Text legacyTxt = btn.GetComponentInChildren<Text>(true);
            string label = tmp != null ? tmp.text : (legacyTxt != null ? legacyTxt.text : "");

            if (string.IsNullOrWhiteSpace(label)) continue;

            // Clean white rectangular button with black text
            img.sprite = rectSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Outline outline = btn.GetComponent<Outline>();
            if (outline != null) Object.Destroy(outline);

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            cb.selectedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
            cb.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            if (tmp != null)
            {
                tmp.color = Color.black;
                tmp.fontStyle = FontStyles.Bold;
                tmp.fontWeight = FontWeight.Black;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 24;
                tmp.fontSizeMax = 38;
                tmp.margin = new Vector4(14f, 4f, 14f, 4f);
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Ellipsis;

                Shadow txtShadow = tmp.GetComponent<Shadow>();
                if (txtShadow != null) Object.Destroy(txtShadow);

                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt != null && rt.localScale.x > 0.1f && rt.localScale.y > 0.1f)
                {
                    float minWidthForText = Mathf.Clamp(label.Trim().Length * 18f + 72f, 160f, 560f);
                    if (rt.sizeDelta.x < minWidthForText)
                    {
                        rt.sizeDelta = new Vector2(minWidthForText, rt.sizeDelta.y);
                    }
                    if (rt.sizeDelta.y < 54f)
                    {
                        rt.sizeDelta = new Vector2(rt.sizeDelta.x, 58f);
                    }
                }
            }
            else if (legacyTxt != null)
            {
                legacyTxt.color = Color.black;
                legacyTxt.fontStyle = FontStyle.Bold;
                legacyTxt.alignment = TextAnchor.MiddleCenter;
            }
        }
    }

    static bool IsDefaultUISprite(Sprite sp)
    {
        if (sp == null) return true;
        if (sp == rectSprite) return true;
        string n = sp.name;
        return n == "UISprite" || n == "Background" || n == "InputFieldBackground" || n == "ModernRectPlate";
    }

    public static Sprite GetRectSprite()
    {
        EnsureRectSprite();
        return rectSprite;
    }

    static void EnsureRectSprite()
    {
        if (rectSprite != null) return;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, Color.white);
            }
        }

        tex.Apply();
        rectSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(2f, 2f, 2f, 2f)
        );
        rectSprite.name = "ModernRectPlate";
    }
}
