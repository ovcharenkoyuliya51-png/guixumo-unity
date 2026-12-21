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
            PlayerSettings.companyName = "GuixuMo";
            PlayerSettings.productName = "归墟墨";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.guixumo.inkarpg");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.gpuSkinning = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            PlayerSettings.stripEngineCode = false;
            AssetDatabase.SaveAssets();
            var scenes = new[] { "Assets/Scenes/Main.unity" };
            string path = EditorUtility.SaveFilePanel("保存 APK", "", "GuixuMo.apk", "apk");
            if (string.IsNullOrEmpty(path)) return;
            var report = BuildPipeline.BuildPlayer(scenes, path, BuildTarget.Android, BuildOptions.None);
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.DisplayDialog("打包成功", "APK 已生成：\n" + path, "好");
            else
                EditorUtility.DisplayDialog("打包失败", "请确认已安装 Android Build Support 模块，并查看 Console 报错。", "好");
        }

        [MenuItem("GuixuMo/Open Main Scene")]
        public static void OpenMain()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        }
    }
}
