using UnityEngine;

namespace Skyfold
{
    /// <summary>임시 프리미티브 비주얼 헬퍼(GRAPHIC 에셋 도착 전). URP Lit/Unlit 사용.</summary>
    public static class Vis
    {
        static Material lit, line;
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        public static Transform Prim(PrimitiveType t, Transform parent, Color c, Vector3 localPos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(t); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos; go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Lit(); SetColor(r, c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go.transform;
        }

        /// <summary>프리팹 슬롯 배치: 가장 긴 변이 maxSize(m)가 되도록 스케일, 바닥 중심을 localPos에 맞춘다.</summary>
        public static Transform Place(GameObject prefab, Transform parent, Vector3 localPos, float maxSize)
        {
            var inst = Object.Instantiate(prefab, parent); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            var rs = inst.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float sz = Mathf.Max(b.size.x, b.size.z); if (sz > 1e-5f) inst.transform.localScale = Vector3.one * (maxSize / sz);
                var b2 = rs[0].bounds; foreach (var r in rs) b2.Encapsulate(r.bounds);
                inst.transform.position += parent.TransformPoint(localPos) - new Vector3(b2.center.x, b2.min.y, b2.center.z);
            }
            return inst.transform;
        }

        public static void SetColor(Renderer r, Color c)
        { var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); b.SetColor(Base, c); r.SetPropertyBlock(b); }

        public static Color GetColor(Renderer r)
        { var b = new MaterialPropertyBlock(); r.GetPropertyBlock(b); return b.isEmpty ? Color.white : b.GetColor(Base); }

        static Material Lit()
        { if (lit == null) lit = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); return lit; }

        public static Material LineMat()
        { if (line == null) line = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); return line; }
    }
}
