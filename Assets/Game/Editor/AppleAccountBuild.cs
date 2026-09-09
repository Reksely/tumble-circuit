#if UNITY_IOS
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
namespace TumbleCircuit.Editor
{
    public static class AppleAccountBuild
    {
        [PostProcessBuild(100)] public static void Configure(BuildTarget target,string path)
        {
            if(target!=BuildTarget.iOS)return;
            string projectPath=PBXProject.GetPBXProjectPath(path);var project=new PBXProject();project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(),"AuthenticationServices.framework",false);
            string bridge=project.FindFileGuidByProjectPath("Libraries/Game/Plugins/iOS/CircuitAppleSignIn.mm");
            if(string.IsNullOrEmpty(bridge))throw new System.InvalidOperationException("Apple sign-in native bridge missing from iOS export.");
            project.SetCompileFlagsForFile(project.GetUnityFrameworkTargetGuid(),bridge,new List<string>{"-fobjc-arc"});
            string main=project.GetUnityMainTargetGuid();
            const string relative="TumbleCircuit.entitlements";string file=Path.Combine(path,relative);
            var entitlement=new PlistDocument();if(File.Exists(file))entitlement.ReadFromFile(file);
            entitlement.root.CreateArray("com.apple.developer.applesignin").AddString("Default");
            entitlement.WriteToFile(file);project.SetBuildProperty(main,"CODE_SIGN_ENTITLEMENTS",relative);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
