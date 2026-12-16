using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Skyfold.Tests
{
    /// <summary>EditMode에서 Game을 띄우는 헬퍼. MonoBehaviour.Awake는 EditMode에서 안 불리므로 리플렉션으로 호출한다(게임 코드 수정 없음).
    /// Campaign은 PlayerPrefs를 쓰므로 테스트 전후로 저장분을 백업/복원한다.</summary>
    public static class SkyfoldTestUtil
    {
        const string SaveKey = "skyfold.campaign.v1";
        static string backup; static bool had;
        public static OperationCatalog Catalog => AssetDatabase.LoadAssetAtPath<OperationCatalog>("Assets/Data/Skyfold/Catalog.asset");

        public static void BackupSave() { had = PlayerPrefs.HasKey(SaveKey); backup = PlayerPrefs.GetString(SaveKey, ""); PlayerPrefs.DeleteKey(SaveKey); Campaign.Load(); }
        public static void RestoreSave() { if (had) PlayerPrefs.SetString(SaveKey, backup); else PlayerPrefs.DeleteKey(SaveKey); Campaign.Load(); }

        public static Game NewGame()
        {
            // Vis.Prim 등이 Destroy()를 써서 EditMode에서 [Error] 로그가 난다(동작 무관) → 로그 실패 무시(코드요청 CR-02)
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var go = new GameObject("TestGame"); var g = go.AddComponent<Game>();
            // Game.Awake의 `GetComponent<T>() ?? AddComponent<T>()`는 에디터의 fake-null 때문에 부재 시 NRE → 미리 붙여 둔다(BUG-02 참고)
            Invoke(go.AddComponent<MissileSwarm>(), "Awake"); go.AddComponent<InputLayer>(); go.AddComponent<SkyfoldAudio>();   // 미사일 풀은 Awake에서 생성
            g.catalog = Catalog; g.debugAllCards = true;
            try { typeof(Game).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(g, null); }
            catch (TargetInvocationException e) { throw new System.Exception("Game.Awake 실패: " + e.InnerException, e.InnerException); }
            return g;
        }
        static void Invoke(object o, string m) { o.GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(o, null); }
        public static void Dispose(Game g) { UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false; if (g != null) Object.DestroyImmediate(g.gameObject); }

        public static OperationData Op(string id) { var o = Catalog.Find(id); Assert.NotNull(o, id); return o; }

        public static Unit FirstAlive(System.Collections.Generic.List<Unit> l) { foreach (var u in l) if (u.Alive) return u; return null; }
    }
}
