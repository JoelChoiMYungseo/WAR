using System;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.InputSystem.XR;

namespace Skyfold.XR
{
    /// <summary>Quest 손(+시선) → PointerState. 시선=대상 지정(pickRay), 손 조준 레이=경로 드래그(dragRay), 핀치=확정.
    /// 폴백: 시선 무효/없음 → 손 조준 레이 → 머리 전방. 손 추적 자체가 없으면 TryGet=false(→ ControllerPointer/마우스).
    /// 비-조준 손 핀치 = 형태 전환. 핀치 끊김은 holdGrace 동안 유지(디바운스).</summary>
    public class XRHandPointer : MonoBehaviour, IPointerSource, IPointerPriority
    {
        public int Priority => 100;
        public float pinchOn = 0.85f, pinchOff = 0.55f, holdGrace = 0.15f, gazeAvgWindow = 0.15f;
        public float gazeSnapDeg = 3.5f, handSnapDeg = 6f, headSnapDeg = 8f;     // 가안(GazeTest 측정으로 확정)
        public Transform trackingSpace;                                           // OVRCameraRig.trackingSpace
        public GazeProvider gaze = new GazeProvider();

        /// <summary>HUD 훅(VR 어셈블리가 등록): (조준 레이, 이번 프레임 핀치 시작) → 레이가 HUD 위면 true. 핀치 시작이면 HUD가 클릭 처리.</summary>
        public static Func<Ray, bool, bool> HudHook;
        public static XRHandPointer Active { get; private set; }

        // 시각화/디버그용 공개 상태
        public AimMode aim; public Ray handRay, pickRay; public bool hasHand, pinching; public float pinchStrength; public int drops;
        public bool overHud; public string handName = "-";

        MetaAimHand cur; bool held, hudCaptured, prevOtherPinch, otherPinch; float lastPinchSeen, pinchStart;
        AimMode lastLogged = (AimMode)(-1); float nextLog;

        void OnEnable() { Active = this; XRPermissions.Request(); }
        void OnDisable() { if (Active == this) Active = null; }

        Transform TS { get { if (trackingSpace == null) { var cam = Camera.main; if (cam != null) trackingSpace = cam.transform.parent; } return trackingSpace; } }

        static bool Tracked(MetaAimHand h) => h != null && h.added && h.isTracked.isPressed;

        public bool TryGet(out PointerState s)
        {
            s = default; var ts = TS; var cam = Camera.main;
            gaze.Tick(ts);
            var R = MetaAimHand.right; var L = MetaAimHand.left;
            // 조준 손: 핀치 중이면 유지, 아니면 추적되는 오른손 우선
            if (!(held && Tracked(cur))) cur = Tracked(R) ? R : (Tracked(L) ? L : null);
            hasHand = cur != null;
            if (!hasHand && !held) { pinching = false; return false; }
            if (ts == null || cam == null) return false;

            float t = Time.unscaledTime; float str = 0f;
            if (cur != null)
            {
                Vector3 hp = ts.TransformPoint(cur.devicePosition.ReadValue()); Quaternion hr = ts.rotation * cur.deviceRotation.ReadValue();
                handRay = new Ray(hp, hr * Vector3.forward); str = cur.pinchStrengthIndex.ReadValue(); handName = cur.handedness.ToString();
                var other = cur == R ? L : R; otherPinch = Tracked(other) && other.pinchStrengthIndex.ReadValue() > pinchOn;
            }
            pinchStrength = str;
            bool raw = cur != null && (held ? str > pinchOff : str > pinchOn);
            if (raw) lastPinchSeen = t;
            bool nowHeld = raw || (held && t - lastPinchSeen < holdGrace);   // 끊김 디바운스
            bool down = nowHeld && !held, up = !nowHeld && held;
            if (up && t - pinchStart < 0.4f) { }                               // 짧은 핀치도 정상
            if (!nowHeld && held && cur == null) drops++;
            if (down) pinchStart = t;

            // 대상 지정 레이: 시선(평균) → 손 → 머리
            Ray head = new Ray(cam.transform.position, cam.transform.forward);
            if (gaze.Valid && gaze.TryRay(down || held ? gazeAvgWindow : 0.05f, out var g)) { pickRay = g; aim = AimMode.Gaze; TargetPicker.snapDegrees = gazeSnapDeg; }
            else if (cur != null) { pickRay = handRay; aim = AimMode.HandRay; TargetPicker.snapDegrees = handSnapDeg; }
            else { pickRay = head; aim = AimMode.Head; TargetPicker.snapDegrees = headSnapDeg; }
            // 핀치 중엔 시작 시점 시선 대상 유지: 시선 흔들림으로 선택이 바뀌지 않게(InputLayer는 down 프레임에만 pick 사용)

            // HUD 위 레이는 게임 입력을 막고 HUD가 클릭을 처리
            if (down) hudCaptured = false;
            overHud = HudHook != null && HudHook(handRay, down);
            if (down && overHud) hudCaptured = true;
            if (!nowHeld) { /* 릴리스 후 다음 프레임부터 새 핀치 */ }

            s.ray = pickRay; s.hasPick = true; s.pickRay = pickRay; s.hasDrag = true; s.dragRay = handRay; s.aim = aim; s.pinchStrength = str;
            bool block = hudCaptured || (overHud && !held);
            if (!block) { s.down = down; s.held = nowHeld; s.up = up; }
            s.flipForm = otherPinch && !prevOtherPinch;
            prevOtherPinch = otherPinch; held = nowHeld; pinching = nowHeld;
            if (up) hudCaptured = false;

            if (aim != lastLogged || t > nextLog) { if (aim != lastLogged) Debug.Log($"[SkyfoldXR] AimMode={aim} gaze={gaze.Status} hand={handName}"); lastLogged = aim; nextLog = t + 30f; }
            return true;
        }
    }
}
