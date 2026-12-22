#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

[InitializeOnLoad]
public static class AppBrandingUtility
{
    private const string IconPath = "Assets/Art/AppIcon.png";

    static AppBrandingUtility()
    {
        EditorApplication.delayCall += ApplyIfUnset;
    }

    static void ApplyIfUnset()
    {
        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
        if (iconTex == null || iconSprite == null) return;

        Texture2D[] standaloneIcons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
        bool needsIcon = standaloneIcons == null || standaloneIcons.Length == 0 || standaloneIcons[0] != iconTex;
        PlayerSettings.SplashScreenLogo[] logos = PlayerSettings.SplashScreen.logos;
        bool needsSplash = PlayerSettings.SplashScreen.background != null
            || logos == null || logos.Length != 1 || logos[0].logo != iconSprite;

        if (needsIcon || needsSplash)
        {
            ApplyBranding();
        }
    }

    [MenuItem("Tools/Apply App Icon & Splash Screen")]
    public static void ApplyBranding()
    {
        EnsureSpriteImport(IconPath, 1024);

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);

        if (iconTex == null || iconSprite == null)
        {
            Debug.LogWarning("[AppBrandingUtility] Missing AppIcon.png in Assets/Art.");
            return;
        }

        // Default & PC Standalone icons (populate exact required slot count per target)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Application);
        int[] standaloneSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
        Texture2D[] standaloneIcons = new Texture2D[standaloneSizes.Length];
        for (int i = 0; i < standaloneIcons.Length; i++)
        {
            standaloneIcons[i] = iconTex;
        }
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standaloneIcons, IconKind.Application);

        // Android Adaptive icons
        PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
        for (int i = 0; i < adaptiveIcons.Length; i++)
        {
            adaptiveIcons[i].SetTextures(iconTex, null);
        }
        PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptiveIcons);

        // Clean minimal Splash Screen: AppIcon centered on dark background, zero text
        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
        PlayerSettings.SplashScreen.background = null;
        PlayerSettings.SplashScreen.backgroundPortrait = null;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
        PlayerSettings.SplashScreen.logos = new[]
        {
            PlayerSettings.SplashScreenLogo.Create(2f, iconSprite)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("[AppBrandingUtility] Applied clean App Icon (PC & Android) and centered AppIcon Splash Screen.");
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
