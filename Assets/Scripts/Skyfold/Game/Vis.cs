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
