using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Skyfold.EditorTools
{
    public static class SkyfoldProtoBuilder
    {
        const string ScenePath = "Assets/Scenes/Skyfold_Proto.unity";
        const string Data = "Assets/Data/Skyfold/";

        /// <summary>데이터 임포트 → Skyfold_Proto 씬 생성(카메라·라이트·Game). Play 누르면 작전 선택 화면.</summary>
        [MenuItem("Skyfold/Build Proto Scene")]
        public static void Build()
        {
            SkyfoldDataImporter.Import();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.95f, .6f, .4f); cam.nearClipPlane = .05f;
            camGo.AddComponent<AudioListener>(); camGo.transform.position = new Vector3(0, 1.5f, -2.3f); camGo.transform.LookAt(new Vector3(0, .25f, 0));
            var lg = new GameObject("Directional Light"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(1f, .85f, .7f);
            lg.transform.rotation = Quaternion.Euler(40, -30, 0);
            var g = new GameObject("SkyfoldGame");
            var game = g.AddComponent<Game>();
            game.catalog = AssetDatabase.LoadAssetAtPath<OperationCatalog>(Data + "Catalog.asset");
            game.visuals = AssetDatabase.LoadAssetAtPath<VisualSlots>(Data + "VisualSlots.asset");
            game.audioTable = AssetDatabase.LoadAssetAtPath<SkyfoldAudioTable>(Data + "AudioTable.asset");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Skyfold_Proto 씬 생성 완료: " + ScenePath);
        }
    }
}
