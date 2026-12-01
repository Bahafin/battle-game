#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace BattleGame.EditorTools
{
    /// <summary>
    /// After an iOS build, adds the Sign in with Apple entitlement and the AuthenticationServices framework
    /// to the generated Xcode project. The App ID also needs the capability enabled at developer.apple.com.
    /// </summary>
    public static class IosSignInWithApple
    {
        [PostProcessBuild(100)]
        public static void Apply(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string pbxPath = PBXProject.GetPBXProjectPath(path);
            var pbx = new PBXProject();
            pbx.ReadFromFile(pbxPath);
            string main = pbx.GetUnityMainTargetGuid();

            const string entFile = "Refought.entitlements";
            string entPath = Path.Combine(path, entFile);
            var plist = new PlistDocument();
            if (File.Exists(entPath)) plist.ReadFromFile(entPath);
            else plist.Create();
            var apple = plist.root.CreateArray("com.apple.developer.applesignin");
            apple.AddString("Default");
            plist.WriteToFile(entPath);

            pbx.AddFile(entFile, entFile);
            pbx.SetBuildProperty(main, "CODE_SIGN_ENTITLEMENTS", entFile);
            pbx.AddFrameworkToProject(main, "AuthenticationServices.framework", false);
            pbx.WriteToFile(pbxPath);
        }
    }
}
#endif
