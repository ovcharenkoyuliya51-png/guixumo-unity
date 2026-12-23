using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GuixuMo.EditorTools
{
    /// <summary>一键打包安卓 APK：菜单 GuixuMo/Build Android APK。
    /// 需要在 Unity Hub 为编辑器安装 Android Build Support（含 SDK/NDK/JDK）。</summary>
    public static class BuildAndroid
    {
        [MenuItem("GuixuMo/Build Android APK")]
        public static void Build()
        {
            PreExport();
            string path = EditorUtility.SaveFilePanel("保存 APK", "", "GuixuMo-5.5.apk", "apk");
            if (!string.IsNullOrEmpty(path)) Export(path);
        }

        // Unity Build Automation pre-export method. Leave the target's signing configuration intact.
        public static void PreExport()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new UnityEditor.Build.BuildFailedException("Select Android before exporting V5.5.");
            ValidateAssets();
            PlayerSettings.bundleVersion="5.5.0";
            PlayerSettings.Android.bundleVersionCode=Mathf.Max(50500,PlayerSettings.Android.bundleVersionCode);
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            PlayerSettings.companyName = "GuixuMo";
            PlayerSettings.productName = "归墟墨";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.guixumo.inkarpg");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
            AssetDatabase.SaveAssets();
        }

        static void ValidateAssets()
        {
            const string root="Assets/Resources/";
            foreach(var id in new[]{"Swordsman","Moon","Grove","West","Meadow","Spray0","Spray1","Spray2","Spray3","Spray4","PineCourt","CourtV4","QingHe"})
            {
                bool hero=id=="Swordsman" || id=="Moon";
                var data=System.IO.File.ReadAllBytes(root+id+".bytes");
                var map=hero?System.IO.File.ReadAllBytes(root+(id=="Moon"?"MoonBones":"Bones")+".bytes"):null;
                if(!InkMesh.Valid(data,map,hero)) throw new UnityEditor.Build.BuildFailedException("Invalid V5.5 mesh: "+id);
            }
            foreach(string file in new[]{"Qinglan.bytes","QSilk.shader","QMap0.png","QMap1.png","QMap2.png","QMap3.jpg","QMap4.png","QMap5.png","SilkWash.shader","InkBackup.shader","Stroke.shader","GuixuSans.ttf"})
                if(!System.IO.File.Exists(root+file)) throw new UnityEditor.Build.BuildFailedException("Missing "+file);
            if(!System.IO.File.Exists("Assets/Scenes/Main.unity")) throw new UnityEditor.Build.BuildFailedException("Missing Main scene");
            Debug.Log("GuixuMo V5.5 asset preflight passed");
        }

        public static void BuildBatch()
        {
            PreExport();
            System.IO.Directory.CreateDirectory("Builds/Android");
            Export("Builds/Android/GuixuMo-5.5.apk");
        }
        static void Export(string path)
        {
            var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Main.unity"},path,BuildTarget.Android,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded || !System.IO.File.Exists(path))
                throw new UnityEditor.Build.BuildFailedException("Android build failed: "+report.summary.result);
            Debug.Log("V5.5 APK "+path);
        }

        [MenuItem("GuixuMo/Open Main Scene")]
        public static void OpenMain()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        }
    }
}
