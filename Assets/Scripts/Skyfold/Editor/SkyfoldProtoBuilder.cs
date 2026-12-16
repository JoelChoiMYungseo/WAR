using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Skyfold.EditorTools
{
    public static class SkyfoldProtoBuilder
    {
        const string OpPath = "Assets/Scripts/Skyfold/Data/Op01_FirstSortie.asset";
        const string ScenePath = "Assets/Scenes/Skyfold_Proto.unity";

        [MenuItem("Skyfold/Build Proto Scene")]
        public static void Build()
        {
            var op = AssetDatabase.LoadAssetAtPath<OperationData>(OpPath);
            if (op == null) { op = ScriptableObject.CreateInstance<OperationData>(); AssetDatabase.CreateAsset(op, OpPath); }
            op.displayName = "Op01 첫 출격"; op.turnLimit = 5; op.executeSeconds = 5f;
            op.allies.Clear(); op.enemies.Clear();
            string[] n = { "Alpha", "Bravo", "Charlie" };
            for (int i = 0; i < 3; i++) op.allies.Add(new AllySpawn { label = n[i], position = new Vector3(-.7f + i * .12f, .2f + i * .03f, -.5f + i * .15f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Drone, position = new Vector3(.2f, .25f, .3f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Drone, position = new Vector3(.35f, .3f, .1f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Fighter, position = new Vector3(.5f, .35f, .4f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Interceptor, position = new Vector3(.6f, .2f, -.2f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Bomber, position = new Vector3(.3f, .4f, .6f) });
            op.enemies.Add(new EnemySpawn { kind = EnemyKind.Fortress, position = new Vector3(.7f, .3f, .55f) });
            EditorUtility.SetDirty(op); AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.95f, .6f, .4f); cam.nearClipPlane = .05f;
            camGo.AddComponent<AudioListener>(); camGo.transform.position = new Vector3(0, 1.5f, -2.3f); camGo.transform.LookAt(new Vector3(0, .25f, 0));
            var lg = new GameObject("Directional Light"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(1f, .85f, .7f);
            lg.transform.rotation = Quaternion.Euler(40, -30, 0);
            var g = new GameObject("SkyfoldGame");
            g.AddComponent<MissileSwarm>(); g.AddComponent<ControllerPointer>(); g.AddComponent<MouseSimPointer>(); g.AddComponent<InputLayer>();
            g.AddComponent<Game>().operation = op;
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Skyfold_Proto 씬 생성 완료: " + ScenePath);
        }
    }
}
