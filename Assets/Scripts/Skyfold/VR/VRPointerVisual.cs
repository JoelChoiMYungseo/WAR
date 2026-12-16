using UnityEngine;
using Skyfold.XR;

namespace Skyfold.VR
{
    /// <summary>손 조준 레이 + 핀치 점(강도→색) + 선택 중 경로 끝점 피드백. 시선은 InputLayer 호버 링(확정 전 강조)이 담당.</summary>
    public class VRPointerVisual : MonoBehaviour
    {
        public Material lineMat, glowMat; public VRHud hud;
        LineRenderer line; Transform dot, gazeDot;
        void Start()
        {
            var lg = new GameObject("HandRay"); lg.transform.SetParent(transform, false);
            line = lg.AddComponent<LineRenderer>(); line.material = lineMat; line.positionCount = 2; line.startWidth = .012f; line.endWidth = .004f; line.useWorldSpace = true;
            dot = Mk("PinchDot", .03f); gazeDot = Mk("GazeDot", .05f);
        }
        Transform Mk(string n, float sz)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); o.name = n; Destroy(o.GetComponent<Collider>()); o.transform.SetParent(transform, false);
            o.transform.localScale = Vector3.one * sz; o.GetComponent<Renderer>().sharedMaterial = glowMat; return o.transform;
        }
        void Update()
        {
            var p = XRHandPointer.Active;
            bool show = p != null && p.hasHand; line.enabled = show; dot.gameObject.SetActive(show);
            gazeDot.gameObject.SetActive(p != null && p.aim == AimMode.Gaze && Game.Current != null && Game.Current.flow == Flow.Battle);
            if (!show) return;
            float k = (VRRig.Instance != null ? VRRig.Instance.Scale : 1f);   // 월드 단위에서 실물 크기 유지
            Vector3 end; var r = p.handRay;
            if (hud != null && hud.TryHitPoint(r, out var hp)) end = hp;
            else if (TargetPicker.RayOnHorizontalPlane(r, 0.3f, out var pl) && (pl - r.origin).magnitude < 12f * k) end = pl;
            else end = r.origin + r.direction * 0.9f * k;
            line.SetPosition(0, r.origin); line.SetPosition(1, end);
            line.startWidth = .012f * k; line.endWidth = .004f * k;
            Color c = Color.Lerp(new Color(.6f, .9f, 1f, .6f), p.pinching ? new Color(1f, .35f, .2f) : new Color(.3f, 1f, .5f), Mathf.Clamp01(p.pinchStrength));
            line.startColor = line.endColor = c;
            dot.position = end; dot.localScale = Vector3.one * (p.pinching ? .035f : .022f) * k; SetCol(dot, c);
            if (gazeDot.gameObject.activeSelf && p.pickRay.direction != default)
            {
                // 시선 점: 선택 대상 위(없으면 테이블 면)
                var u = Game.Current.input.Hover; Vector3 gp = u != null ? u.transform.position : (TargetPicker.RayOnHorizontalPlane(p.pickRay, 0.3f, out var gpl) ? gpl : p.pickRay.GetPoint(2f * k));
                gazeDot.position = gp; gazeDot.localScale = Vector3.one * .04f * k; SetCol(gazeDot, new Color(1f, 1f, .3f, .8f));
            }
        }
        static readonly int Base = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock mpb;
        void SetCol(Transform t, Color c) { mpb ??= new MaterialPropertyBlock(); var r = t.GetComponent<Renderer>(); r.GetPropertyBlock(mpb); mpb.SetColor(Base, c); r.SetPropertyBlock(mpb); }
    }
}
