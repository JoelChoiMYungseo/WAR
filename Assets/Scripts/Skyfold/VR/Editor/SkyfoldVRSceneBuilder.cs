using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Skyfold.VR.EditorTools
{
    /// <summary>Skyfold_Proto 를 복제해 VR 씬 생성(Proto 는 무변경). 메뉴: Skyfold/VR/Build VR Scene</summary>
    public static class SkyfoldVRSceneBuilder
    {
        const string Src = "Assets/Scenes/Skyfold_Proto.unity", Dst = "Assets/Scenes/Skyfold_VR.unity";
        const string RigPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";
        const string MatDir = "Assets/Scripts/Skyfold/VR/Materials";

        public static Material UnlitMat(string name, Color c)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Scripts/Skyfold/VR", "Materials");
            string path = $"{MatDir}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Shader.Find 로 만드는 런타임 머티리얼의 셰이더/변형이 빌드에서 빠지지 않게 하는 더미.</summary>
        public static void ShaderKeeper()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "ShaderKeeper"; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = new Vector3(0, -500, 0); go.transform.localScale = Vector3.one * .01f;
            var lit = new Material(Shader.Find("Universal Render Pipeline/Lit")); string lp = MatDir + "/KeepLit.mat";
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Scripts/Skyfold/VR", "Materials");
            AssetDatabase.CreateAsset(lit, lp); go.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(lp);
            var g2 = GameObject.CreatePrimitive(PrimitiveType.Cube); g2.name = "ShaderKeeper2"; Object.DestroyImmediate(g2.GetComponent<Collider>()); g2.transform.SetParent(go.transform, false);
            g2.GetComponent<Renderer>().sharedMaterial = UnlitMat("KeepUnlit", Color.white);
        }

        [MenuItem("Skyfold/VR/Build VR Scene")]
        public static void Build()
        {
            AssetDatabase.DeleteAsset(Dst); AssetDatabase.CopyAsset(Src, Dst);
            var scene = EditorSceneManager.OpenScene(Dst, OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) Object.DestroyImmediate(c.gameObject);

            var root = new GameObject("XRRig"); var vr = root.AddComponent<VRRig>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            var ovr = rig.GetComponentInChildren<OVRManager>(true) ?? rig.AddComponent<OVRManager>();
            ovr.isInsightPassthroughEnabled = true;
            var layer = rig.GetComponentInChildren<OVRPassthroughLayer>(true) ?? rig.AddComponent<OVRPassthroughLayer>();
            var cam = rig.GetComponentInChildren<Camera>(true); cam.tag = "MainCamera"; cam.nearClipPlane = .02f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var table = new GameObject("Table").transform; table.SetParent(root.transform, false);
            vr.table = table; vr.cameraRig = rig.GetComponentInChildren<OVRCameraRig>(true); vr.passthrough = layer;

            var boot = new GameObject("VRBootstrap").AddComponent<VRBootstrap>();
            boot.game = Object.FindAnyObjectByType<Game>(); boot.rig = vr;
            boot.lineMat = UnlitMat("VRLine", Color.white); boot.glowMat = UnlitMat("VRGlow", Color.white);
            ShaderKeeper();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Dst);
            Debug.Log("[SkyfoldVR] Skyfold_VR 씬 생성: " + Dst);
        }

        const string GazeDst = "Assets/Scenes/Skyfold_GazeTest.unity";
        [MenuItem("Skyfold/VR/Build Gaze Test Scene")]
        public static void BuildGaze()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab));
            var ovr = rig.GetComponentInChildren<OVRManager>(true); ovr.isInsightPassthroughEnabled = false;
            var cam = rig.GetComponentInChildren<Camera>(true); cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.08f, .09f, .12f); cam.nearClipPlane = .05f;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var hp = new GameObject("GazeTest"); var xr = hp.AddComponent<Skyfold.XR.XRHandPointer>(); xr.trackingSpace = rig.GetComponentInChildren<OVRCameraRig>(true).trackingSpace;
            var t = hp.AddComponent<GazeAccuracyTest>(); t.pointer = xr; t.mat = UnlitMat("VRGlow", Color.white);
            var l = new GameObject("Light").AddComponent<Light>(); l.type = LightType.Directional;
            ShaderKeeper();
            EditorSceneManager.SaveScene(scene, GazeDst); Debug.Log("[SkyfoldVR] GazeTest 씬 생성: " + GazeDst);
        }
    }
}