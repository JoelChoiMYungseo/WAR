using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Skyfold.VR.EditorTools
{
    /// <summary>Quest(Android) 빌드 설정 일괄 적용. 멱등. 변경 내역은 Docs/Skyfold/VR/구현로그.md 참고.</summary>
    public static class SkyfoldVRSetup
    {
        static readonly string[] FeatureNames = {
            "MetaQuestFeature", "MetaXRFeature", "HandTracking", "MetaHandTrackingAim", "EyeGazeInteraction",
            "OculusTouchControllerProfile", "MetaQuestTouchProControllerProfile", "MetaQuestTouchPlusControllerProfile" };

        [MenuItem("Skyfold/VR/Apply Quest Settings")]
        public static void Apply()
        {
            var nbt = NamedBuildTarget.Android;
            PlayerSettings.productName = "Skyfold";
            PlayerSettings.SetApplicationIdentifier(nbt, "com.dugxr.skyfold");
            PlayerSettings.SetScriptingBackend(nbt, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.forceInternetPermission = false;

            // XR Plug-in Management: Android = OpenXR
            var g = BuildTargetGroup.Android;
            XRGeneralSettingsPerBuildTarget per;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out per) || per == null)
            { per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateFolder("Assets", "XR"); AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettings.asset"); EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, per, true); }
            if (!per.HasSettingsForBuildTarget(g)) per.CreateDefaultSettingsForBuildTarget(g);
            if (!per.HasManagerSettingsForBuildTarget(g)) per.CreateDefaultManagerSettingsForBuildTarget(g);
            var gs = per.SettingsForBuildTarget(g); gs.InitManagerOnStart = true;
            var mgr = per.ManagerSettingsForBuildTarget(g);
            Debug.Log("[SkyfoldVR] OpenXR 로더 할당: " + XRPackageMetadataStore.AssignLoader(mgr, "UnityEngine.XR.OpenXR.OpenXRLoader", g));
            EditorUtility.SetDirty(per); EditorUtility.SetDirty(mgr); EditorUtility.SetDirty(gs);

            var xs = OpenXRSettings.GetSettingsForBuildTargetGroup(g);
            if (xs != null)
            {
                xs.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                xs.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.Depth16Bit;
                var on = new List<string>(); var seen = new HashSet<string>();
                foreach (var f in xs.GetFeatures<OpenXRFeature>())
                {
                    string n = f.GetType().Name; seen.Add(n);
                    if (FeatureNames.Contains(n)) { f.enabled = true; on.Add(n); EditorUtility.SetDirty(f); }
                }
                Debug.Log("[SkyfoldVR] OpenXR 기능 ON: " + string.Join(", ", on) + " | 없음: " + string.Join(", ", FeatureNames.Where(x => !seen.Contains(x))));
                EditorUtility.SetDirty(xs);
            }
            else Debug.LogWarning("[SkyfoldVR] OpenXRSettings(Android) 없음");

            // Meta 프로젝트 설정: Quest Pro 포함, 시선/핸드/패스스루 Supported(Required 아님 → 3/3S 설치 가능)
            var cfg = OVRProjectConfig.CachedProjectConfig;
            cfg.targetDeviceTypes = new List<OVRProjectConfig.DeviceType> { OVRProjectConfig.DeviceType.QuestPro, OVRProjectConfig.DeviceType.Quest3, OVRProjectConfig.DeviceType.Quest3S };
            cfg.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersAndHands;
            cfg.eyeTrackingSupport = OVRProjectConfig.FeatureSupport.Supported;
            cfg.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Supported;
            cfg.metaXrFeaturePromptDeclined = false;
            OVRProjectConfig.CommitProjectConfig(cfg);

            // Shader.Find 로 만드는 Vis 머티리얼이 빌드에서 제거되지 않게
            AddAlwaysIncluded("Universal Render Pipeline/Lit"); AddAlwaysIncluded("Universal Render Pipeline/Unlit"); AddAlwaysIncluded("Sprites/Default");
            AssetDatabase.SaveAssets();
            Debug.Log("[SkyfoldVR] Quest 설정 적용 완료");
        }

        static void AddAlwaysIncluded(string shaderName)
        {
            var sh = Shader.Find(shaderName); if (sh == null) { Debug.LogWarning("셰이더 없음: " + shaderName); return; }
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs.FirstOrDefault());
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            so.ApplyModifiedProperties();
        }
    }
}
