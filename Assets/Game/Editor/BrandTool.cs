using System.IO;
using BattleGame.UnityView;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BattleGame.EditorTools
{
    /// <summary>
    /// Makes the app icon and launch images (ArtKit paints them) and wires them into the player settings.
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod BattleGame.EditorTools.BrandTool.Make
    /// Output: Assets/Game/Art/Brand/*.png. Safe to run again; it overwrites the same files.
    /// </summary>
    public static class BrandTool
    {
        const string Dir = "Assets/Game/Art/Brand";
        public const string IconPath = Dir + "/AppIcon-1024.png";
        public const string SplashLandscape = Dir + "/Launch-landscape-1600x1200.png";
        public const string SplashPortrait = Dir + "/Launch-portrait-1200x1600.png";
        /// <summary>Small copy of the icon art that the title screen shows (loaded with Resources.Load, so it lives in a Resources folder).</summary>
        public const string AdaptiveBackground = Dir + "/Android-adaptive-background-432.png";
        public const string AdaptiveForeground = Dir + "/Android-adaptive-foreground-432.png";
        public const string TitleLogo = "Assets/Game/Resources/Brand/TitleLogo.png";

        [MenuItem("Battle Game/Make Icon And Splash")]
        public static void Make()
        {
            ArtKit.KeepReadable = true;
            Directory.CreateDirectory(Dir);

            var icon = ArtKit.BuildIconTexture(1024);
            File.WriteAllBytes(IconPath, icon.EncodeToPNG());
            var land = ArtKit.BuildSplashTexture(1600, 1200);
            File.WriteAllBytes(SplashLandscape, land.EncodeToPNG());
            var port = ArtKit.BuildSplashTexture(1200, 1600);
            File.WriteAllBytes(SplashPortrait, port.EncodeToPNG());
            Directory.CreateDirectory(Path.GetDirectoryName(TitleLogo));
            File.WriteAllBytes(TitleLogo, ArtKit.BuildIconTexture(320).EncodeToPNG());
            AssetDatabase.Refresh();
            foreach (var p in new[] { IconPath, SplashLandscape, SplashPortrait }) SetImportSettings(p);
            SetImportSettings(TitleLogo, readable: false, max: 512);

            var master = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            WireIcons(master);
            WireAndroidIcons(master);
            WireLaunch(AssetDatabase.LoadAssetAtPath<Texture2D>(SplashLandscape), AssetDatabase.LoadAssetAtPath<Texture2D>(SplashPortrait));
            AssetDatabase.SaveAssets();
            Debug.Log("Battle Game: icon and launch images made and wired");
        }

        static void SetImportSettings(string path, bool readable = true, int max = 2048)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.None; // an App Store icon must have no alpha channel
            imp.alphaIsTransparency = false;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = max;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.isReadable = readable; // PlayerSettings.SetIcons scales from the icon, so it stays readable
            imp.SaveAndReimport();
        }

        /// <summary>
        /// The default icon (all platforms). Unity makes every iPhone, iPad, desktop and legacy Android size from it, which is
        /// why the platform slots are left empty: textures made in memory cannot be saved into the player settings, only assets can.
        /// </summary>
        static void WireIcons(Texture2D master)
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { master }, IconKind.Any);
        }

        /// <summary>
        /// Android has three icon kinds: legacy (square), round, and adaptive (two layers the launcher masks and moves). Fills
        /// every slot the editor offers for the platform: layered slots get the wood and emblem layers, the rest the full icon.
        /// </summary>
        static void WireAndroidIcons(Texture2D master)
        {
            var target = NamedBuildTarget.Android;
            ArtKit.BuildAdaptiveLayers(432, out var bgTex, out var fgTex);
            File.WriteAllBytes(AdaptiveBackground, bgTex.EncodeToPNG());
            File.WriteAllBytes(AdaptiveForeground, fgTex.EncodeToPNG());
            AssetDatabase.Refresh();
            SetImportSettings(AdaptiveBackground, readable: true, max: 512);
            SetImportSettings(AdaptiveForeground, readable: true, max: 512);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AdaptiveForeground);
            imp.alphaSource = TextureImporterAlphaSource.FromInput; // the emblem sits on a transparent layer
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveBackground);
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveForeground);

            int filled = 0;
            foreach (var kind in PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                bool layered = false;
                foreach (var icon in icons)
                    if (icon.maxLayerCount >= 2) { icon.SetTextures(bg, fg); filled++; layered = true; }
                if (layered) PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
            Debug.Log("Battle Game: Android adaptive icon slots filled: " + filled);
        }

        static void WireLaunch(Texture2D landscape, Texture2D portrait)
        {
            // iOS: a launch image on the table colour, scaled to fit. (Android uses its own splash; see docs/design/brand.md.)
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetLaunchScreenImage(landscape, iOSLaunchScreenImageType.iPhoneLandscapeImage);
            PlayerSettings.iOS.SetLaunchScreenImage(portrait, iOSLaunchScreenImageType.iPhonePortraitImage);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetLaunchScreenImage(landscape, iOSLaunchScreenImageType.iPadImage);
        }
    }
}
