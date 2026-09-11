using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_IOS
using System.Collections.Generic;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace TumbleCircuit.Editor
{
    public static class GameBuild
    {
        public const string Scene = "Assets/Game/Scenes/Circuit.unity";
        [MenuItem("Tumble Circuit/Prepare Project")]
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/Game/Scenes"); Directory.CreateDirectory("Assets/Game/Resources"); Directory.CreateDirectory("Assets/Game/Art/Materials");
            AssetDatabase.Refresh();
            foreach(string art in new[]{"PondGarden","GardenPlant","SoftBlock"}) {
                var terrain=AssetImporter.GetAtPath("Assets/Game/Resources/"+art+".fbx") as ModelImporter;
                if(terrain&&!terrain.isReadable){terrain.isReadable=true;terrain.SaveAndReimport();}
            }
            var lobbyAtlas=AssetImporter.GetAtPath("Assets/Game/Resources/Lobby/LobbyIcons.png") as TextureImporter;
            if(lobbyAtlas) {
                lobbyAtlas.alphaIsTransparency=true;lobbyAtlas.mipmapEnabled=false;lobbyAtlas.npotScale=TextureImporterNPOTScale.None;
                lobbyAtlas.wrapMode=TextureWrapMode.Clamp;lobbyAtlas.maxTextureSize=2048;lobbyAtlas.textureCompression=TextureImporterCompression.CompressedHQ;
                lobbyAtlas.SaveAndReimport();
            }
            var keychain=AssetImporter.GetAtPath("Assets/Game/Plugins/macOS/libCircuitKeychain.dylib") as PluginImporter;
            if(keychain) {
                keychain.SetCompatibleWithAnyPlatform(false);keychain.SetCompatibleWithEditor(true);
                keychain.SetEditorData("OS","OSX");keychain.SetEditorData("CPU","AnyCPU");
                keychain.SetCompatibleWithPlatform(BuildTarget.StandaloneOSX,true);keychain.SetPlatformData(BuildTarget.StandaloneOSX,"CPU","AnyCPU");keychain.SaveAndReimport();
            }
            var iosKeychain=AssetImporter.GetAtPath("Assets/Game/Plugins/iOS/CircuitKeychain.mm") as PluginImporter;
            if(iosKeychain) {
                iosKeychain.SetCompatibleWithAnyPlatform(false);iosKeychain.SetCompatibleWithEditor(false);
                iosKeychain.SetCompatibleWithPlatform(BuildTarget.iOS,true);
                iosKeychain.SetPlatformData(BuildTarget.iOS,"FrameworkDependencies","Foundation;Security");iosKeychain.SaveAndReimport();
            }
            PierRollerImport.Bake();
            // Re-bakes the authored run cycle over the sheet's placeholder Run clip as its last step.
            CourierEmoteImport.Bake();
            var names = new[] { "CourierRobot", "CourierBuddy", "CourierMallowRound", "CourierExpression", "InflatableBumper", "CheckpointArch", "HexTrophy", "CaptainCap", "SignalCrown", "OrbitHeadphones", "ParcelPack", "TwinJetPack", "GardenRaceSet", "CloudHopSet", "GardenRaceSetSurround", "CloudHopSetSurround", "MeadowLobby", "PierSet", "BloomPickup", "PrismEmitter", "PetalTile", "SeedCannon", "SeedBomb", "TippingPlank" };
            foreach (string name in names)
            {
                string path = "Assets/Game/Art/Models/" + name + ".fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.importCameras = false; importer.importLights = false; importer.SaveAndReimport();
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!source) continue;
                if(name=="MeadowLobby")GardenArtImport.ExtractMeadowShrub(source);
                var instance = UnityEngine.Object.Instantiate(source); instance.name = name;
                if(name=="PierSet")PierArtImport.ApplyPalette(instance);
                foreach (var r in instance.GetComponentsInChildren<Renderer>())
                {
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        if (!materials[i]) continue;
                        string matName = materials[i].name.Replace(" (Instance)", "");
                        string matPath = "Assets/Game/Art/Materials/" + matName + ".mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if (!material)
                        {
                            material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.name = matName;
                            material.color = materials[i].HasProperty("_Color") ? materials[i].color : Color.white;
                            material.SetFloat("_Smoothness", .25f); AssetDatabase.CreateAsset(material, matPath);
                        }
                        if(matName.StartsWith("Garden_")&&materials[i].HasProperty("_Color"))material.color=materials[i].color;
                        material.SetFloat("_Smoothness",matName.Contains("Buddy_")?.18f:matName.Contains("Visor")?.65f:matName.Contains("Gold")?.4f:.28f);
                        material.SetFloat("_Metallic",matName.Contains("Gold")?.55f:matName.Contains("Visor")?.15f:0);
                        if(matName.Contains("Signal_Mint")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.08f,.7f,.45f));}
                        EditorUtility.SetDirty(material);
                        materials[i] = material;
                    }
                    r.sharedMaterials = materials;
                }
                if(name!="PierSet")GardenArtImport.ApplyPalette(instance);
                if(GardenArtImport.IsFeatureProp(name))instance=GardenArtImport.PrepareFeatureProp(instance,name);
                if (GardenArtImport.IsGardenSet(name))
                {
                    var batched = GardenArtImport.BuildPrefabSource(instance, name);
                    UnityEngine.Object.DestroyImmediate(instance); instance = batched;
                }
                PrefabUtility.SaveAsPrefabAsset(instance, "Assets/Game/Resources/" + name + ".prefab"); UnityEngine.Object.DestroyImmediate(instance);
            }
            SculptedGardenImport.Bake();
            if (!File.Exists(Scene))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, Scene);
            }
            else EditorSceneManager.OpenScene(Scene);
            PlayerSettings.companyName = "Courier Club"; PlayerSettings.productName = "Tumble Circuit";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.courierclub.tumblecircuit");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.courierclub.tumblecircuit");
            // The OAuth callback (ASWebAuthenticationSession) returns to the app through this scheme.
            PlayerSettings.iOS.iOSUrlSchemes = new[] { SupabaseAuth.NativeScheme };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // Prepare deliberately does NOT set the iOS build number. It runs before every bake,
            // playtest and desktop build, so stamping a literal here silently reset the recorded
            // number (8 -> 1) whenever anyone imported an asset, and App Store Connect rejects a
            // build number that goes backwards. Export IOS/Simulator set it from TC_BUILD_NUMBER.
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.insecureHttpOption=InsecureHttpOption.DevelopmentOnly;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets(); Debug.Log("TUMBLE_CIRCUIT_PREPARED");
        }
        [MenuItem("Tumble Circuit/Play Game")]
        public static void Play()
        {
            if (EditorApplication.isPlaying) return;
            Prepare(); EditorApplication.isPlaying = true;
        }
        // Capture an already-imported scene in a fresh editor process.
        public static void PlayPrepared()
        {
            EditorSceneManager.OpenScene(Scene);EditorApplication.isPlaying=true;
        }
        [MenuItem("Tumble Circuit/Build macOS Playtest")]
        public static void BuildMac()
        {
            RequireActiveTarget(BuildTarget.StandaloneOSX);
            Prepare(); Build("Builds/macOS/Tumble Circuit.app", BuildTarget.StandaloneOSX, BuildOptions.Development);
        }
        // Stage a review build without replacing an owner's running playtest.
        public static void BuildMacCandidate()
        {
            RequireActiveTarget(BuildTarget.StandaloneOSX);
            Prepare(); Build("Builds/candidate/Tumble Circuit.app", BuildTarget.StandaloneOSX, BuildOptions.Development);
        }
        [MenuItem("Tumble Circuit/Export iOS")]
        public static void BuildIOS()
        {
            RequireActiveTarget(BuildTarget.iOS);
            Prepare();
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.appleDeveloperTeamID = Environment.GetEnvironmentVariable("TC_APPLE_TEAM") ?? "T5AFCHT6YV";
            PlayerSettings.iOS.buildNumber = Environment.GetEnvironmentVariable("TC_BUILD_NUMBER") ?? "1";
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            Build("Builds/iOS", BuildTarget.iOS);
        }
        [MenuItem("Tumble Circuit/Export iOS Simulator")]
        public static void BuildIOSSimulator()
        {
            RequireActiveTarget(BuildTarget.iOS);
            Prepare();
            var previousSdk = PlayerSettings.iOS.sdkVersion;
            PlayerSettings.iOS.buildNumber = Environment.GetEnvironmentVariable("TC_BUILD_NUMBER") ?? "1";
            var previousArchitecture = PlayerSettings.iOS.simulatorSdkArchitecture;
            try {
                PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
                PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
                // Match release stripping and startup behavior in the simulator.
                Build("Builds/iOSSimulator", BuildTarget.iOS);
                File.Copy("Verification/build-iOS.txt", "Verification/build-iOSSimulator.txt", true);
            } finally {
                PlayerSettings.iOS.sdkVersion = previousSdk;
                PlayerSettings.iOS.simulatorSdkArchitecture = previousArchitecture;
                AssetDatabase.SaveAssets();
            }
        }
        [MenuItem("Tumble Circuit/Build Linux Dedicated Server")]
        public static void BuildLinuxServer()
        {
            RequireActiveTarget(BuildTarget.StandaloneLinux64);
            Prepare();
            Directory.CreateDirectory("Builds/LinuxServer");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene }, locationPathName = "Builds/LinuxServer/TumbleCircuitServer",
                target = BuildTarget.StandaloneLinux64, subtarget = (int)StandaloneBuildSubtarget.Server,
                options = BuildOptions.None
            });
            Directory.CreateDirectory("Verification");
            File.WriteAllText("Verification/build-LinuxServer.txt", DateTime.UtcNow.ToString("O") + "\n" + report.summary.result + "\nErrors: " + report.summary.totalErrors);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Linux server build failed");
        }
        // URP gathers shader and renderer resources from the active editor target.
        // Letting BuildPlayer switch targets here can mix mobile prefiltering with
        // desktop stripping (or vice versa), producing an otherwise successful
        // build with zero Lit forward variants and missing SSAO resources.
        // Batch target selection must happen at editor startup, before imports.
        static void RequireActiveTarget(BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return;
            string argument = target == BuildTarget.StandaloneOSX ? "OSXUniversal"
                : target == BuildTarget.iOS ? "iOS" : "Linux64";
            throw new InvalidOperationException($"Select {target} before building, or launch Unity with -buildTarget {argument}. Active target: {EditorUserBuildSettings.activeBuildTarget}");
        }
#if UNITY_IOS
        // Runs after AppleAccountBuild (100) so the entitlement it writes can be checked here rather
        // than discovered as a rejected archive. The URL scheme comes from PlayerSettings in Prepare;
        // this only repairs an export that somehow lost it and wires the web-auth bridge like the Apple one.
        [PostProcessBuild(110)] public static void ConfigureAuthCallback(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist"); var plist = new PlistDocument(); plist.ReadFromFile(plistPath);
            var types = plist.root["CFBundleURLTypes"]?.AsArray() ?? plist.root.CreateArray("CFBundleURLTypes");
            bool registered = false;
            foreach (var type in types.values) { var schemes = type.AsDict()?["CFBundleURLSchemes"]?.AsArray(); if (schemes == null) continue; foreach (var scheme in schemes.values) registered |= scheme.AsString() == SupabaseAuth.NativeScheme; }
            if (!registered) { var type = types.AddDict(); type.SetString("CFBundleURLName", SupabaseAuth.NativeScheme); type.SetString("CFBundleTypeRole", "Editor"); type.CreateArray("CFBundleURLSchemes").AddString(SupabaseAuth.NativeScheme); }
            plist.WriteToFile(plistPath);
            string entitlements = Path.Combine(path, "TumbleCircuit.entitlements");
            var entitlement = new PlistDocument(); if (File.Exists(entitlements)) entitlement.ReadFromFile(entitlements);
            var signIn = entitlement.root["com.apple.developer.applesignin"]?.AsArray();
            if (signIn == null || signIn.values.Count == 0) throw new InvalidOperationException("Sign in with Apple entitlement missing from iOS export; AppleAccountBuild must run first.");
            string projectPath = PBXProject.GetPBXProjectPath(path); var project = new PBXProject(); project.ReadFromFile(projectPath);
            string bridge = project.FindFileGuidByProjectPath("Libraries/Game/Plugins/iOS/CircuitWebAuth.mm");
            if (string.IsNullOrEmpty(bridge)) throw new InvalidOperationException("Web auth native bridge missing from iOS export.");
            project.SetCompileFlagsForFile(project.GetUnityFrameworkTargetGuid(), bridge, new List<string> { "-fobjc-arc" });
            project.WriteToFile(projectPath);
        }
#endif
        static void Build(string output, BuildTarget target, BuildOptions options=BuildOptions.None)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            // A prior Linux dedicated-server export leaves Unity's standalone
            // subtarget at Server. Desktop clients must explicitly select Player.
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene }, locationPathName = output, target = target, options = options,
                subtarget = target == BuildTarget.StandaloneOSX ? (int)StandaloneBuildSubtarget.Player : 0
            });
            Directory.CreateDirectory("Verification");
            File.WriteAllText("Verification/build-" + target + ".txt", DateTime.UtcNow.ToString("O") + "\n" + report.summary.result + "\nErrors: " + report.summary.totalErrors + "\nWarnings: " + report.summary.totalWarnings + "\nSize: " + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed for " + target);
        }
    }
}
