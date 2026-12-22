#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
public static class AppBrandingUtility
{
    private const string IconPath = "Assets/Art/AppIcon.png";
    private const string SplashPath = "Assets/Art/SplashScreen.png";

    static AppBrandingUtility()
    {
        EditorApplication.delayCall += ApplyIfUnset;
    }

    static void ApplyIfUnset()
    {
        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Sprite splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath);
        if (iconTex == null || splashSprite == null) return;

        Texture2D[] standaloneIcons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
        bool needsIcon = standaloneIcons == null || standaloneIcons.Length == 0 || standaloneIcons[0] != iconTex;
        bool needsSplash = PlayerSettings.SplashScreen.background != splashSprite;

        if (needsIcon || needsSplash)
        {
            ApplyBranding();
        }
    }

    [MenuItem("Tools/Apply App Icon & Splash Screen")]
    public static void ApplyBranding()
    {
        EnsureSpriteImport(IconPath, 1024);
        EnsureSpriteImport(SplashPath, 2048);

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Sprite splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath);

        if (iconTex == null || splashSprite == null)
        {
            Debug.LogWarning("[AppBrandingUtility] Missing AppIcon.png or SplashScreen.png in Assets/Art.");
            return;
        }

        // Default & PC Standalone icons
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Application);
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { iconTex }, IconKind.Application);

        // Android Adaptive icons
        PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
        for (int i = 0; i < adaptiveIcons.Length; i++)
        {
            adaptiveIcons[i].SetTextures(iconTex, null);
        }
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptiveIcons);

        // Splash Screen (PC & Mobile)
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
        PlayerSettings.SplashScreen.background = splashSprite;
        PlayerSettings.SplashScreen.backgroundPortrait = splashSprite;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;

        AssetDatabase.SaveAssets();
        Debug.Log("[AppBrandingUtility] Applied Duel Arena App Icon (PC & Android) and Splash Screen.");
    }

    static void EnsureSpriteImport(string path, int maxSize)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.maxTextureSize < maxSize)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.maxTextureSize = maxSize;
            ti.SaveAndReimport();
        }
    }
}
#endif
