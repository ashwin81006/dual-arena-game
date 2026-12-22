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
        }
    }

    static void StyleTitles(Canvas canvas)
    {
        foreach (TextMeshProUGUI tmp in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            string goName = tmp.gameObject.name.ToLower();
            if (goName == "title" || goName == "titletext")
            {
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
