using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace AshfallSurvivors.Editor
{
    public static class AndroidDelivery
    {
        public const string Scene = "Assets/Scenes/AshfallPrototype.unity";
        const string Forge = "Assets/Resources/Ashfall/Forge/";

        [MenuItem("Ashfall Survivors/Verify Build Inputs")]
        public static void Verify()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) || !ContentCatalogValidator.IsValid())
                throw new BuildFailedException("Scene or catalog invalid. Check the Console.");
            foreach (var id in "mara bram ashling cinderstalker slagbound ashcaller hollowmire cinderelite ashwarden".Split(' '))
                if (CheckMesh(id) <= CheckMesh(id+"_far")) throw new BuildFailedException("Invalid LOD pair: "+id);
            foreach (var id in "gate pyre relics prism".Split(' ')) CheckMesh(id);
            foreach (var id in new[]{"Ember","Wisp"})
            {
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(Forge+id+".shader");
                if (!shader || ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException("Shader error: "+id);
            }
            Debug.Log("Ashfall build inputs verified.");
        }
        static int CheckMesh(string id)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(Forge+id+".bytes");
            int size=asset ? asset.bytes.Length : 0;
            if(size==0 || size%72!=0 || size/24>65535) throw new BuildFailedException("Invalid mesh: "+id);
            return size;
        }
        [MenuItem("Ashfall Survivors/Build Android Development APK")]
        public static void DevelopmentApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android || !BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new BuildFailedException("Install Android Build Support and switch to Android in Build Profiles first.");
            Verify();
            PlayerSettings.productName="Ashfall Survivors";
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            var platform=NamedBuildTarget.Android;
            string id=PlayerSettings.GetApplicationIdentifier(platform);
            if(string.IsNullOrEmpty(id) || id.Contains("DefaultCompany") || id.Contains("defaultcompany"))
                PlayerSettings.SetApplicationIdentifier(platform,"com.ashfallsurvivors.dev");
            PlayerSettings.SetScriptingBackend(platform,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            Directory.CreateDirectory("Builds/Android");
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{Scene},target=BuildTarget.Android, targetGroup=BuildTargetGroup.Android,
                locationPathName="Builds/Android/AshfallSurvivors-dev.apk", options=BuildOptions.Development
            });
            if(result.summary.result!=BuildResult.Succeeded) throw new BuildFailedException("APK build failed: "+result.summary.result);
            Debug.Log("Built "+result.summary.outputPath);
        }
    }
}
