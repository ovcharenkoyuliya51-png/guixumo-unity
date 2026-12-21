using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace GuixuMo.EditorTools
{
    /// <summary>
    /// 云打包（UBA）构建前强制纠正 PlayerSettings：
    /// 工程原本缺 ProjectSettings.asset，UBA 默认打成 ARMv7(32位)/Mono/Vulkan，导致64位手机白屏。
    /// 这里在每次构建前写死：ARM64 only + IL2CPP + 只用 OpenGLES3 + 横屏 + 包名，
    /// 并把代码里 Shader.Find 用到的 Standard / Sprites/Default 加入 Always Included Shaders 防剔除。
    /// </summary>
    public class PreBuildSettings : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;

            PlayerSettings.companyName = "GuixuMo";
            PlayerSettings.productName = "归墟墨";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.guixumo.inkarpg");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.gpuSkinning = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            EnsureAlwaysIncludedShaders();
            AssetDatabase.SaveAssets();
            Debug.Log("[GuixuMo PreBuild] ARM64/IL2CPP/OpenGLES3-only/Landscape/com.guixumo.inkarpg applied.");
        }

        static void EnsureAlwaysIncludedShaders()
        {
            var graphicsSettings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettings == null)
            {
                Debug.LogWarning("[GuixuMo PreBuild] GraphicsSettings.asset not found, skip Always Included Shaders.");
                return;
            }
            var so = new SerializedObject(graphicsSettings);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            string[] names = { "Standard", "Sprites/Default", "Unlit/Color", "Hidden/InternalErrorShader" };
            foreach (var n in names)
            {
                var shader = Shader.Find(n);
                if (shader == null) { Debug.LogWarning("[GuixuMo PreBuild] Shader not found in editor: " + n); continue; }
                bool exists = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { exists = true; break; }
                }
                if (!exists)
                {
                    int idx = list.arraySize;
                    list.InsertArrayElementAtIndex(idx);
                    list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
                    Debug.Log("[GuixuMo PreBuild] Always Included Shader added: " + n);
                }
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(graphicsSettings);
        }
    }
}
