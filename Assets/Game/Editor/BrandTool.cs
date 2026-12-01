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

        static Texture2D Scaled(Texture2D src, int size)
        {
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(size, size, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }

        static void WireIcons(Texture2D master)
        {
            foreach (var target in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android, NamedBuildTarget.Standalone })
            {
                int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
                if (sizes == null || sizes.Length == 0) continue;
                var set = new Texture2D[sizes.Length];
                for (int i = 0; i < sizes.Length; i++) set[i] = Scaled(master, sizes[i]);
                PlayerSettings.SetIcons(target, set, IconKind.Application);
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { master }, IconKind.Any);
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
