using UnityEngine;

namespace Skyfold.XR
{
    public enum GazeStatus { Unsupported, NotEnabled, Invalid, Valid }

    /// <summary>시선 레이(Quest Pro). OVRPlugin 시선 상호작용 API(결합 시선 1개). 상태 판별 + 직전 N ms 평균(핀치 직전 시선 보정).
    /// 폴백 체인(시선→손 조준→머리)은 XRHandPointer가 상태를 보고 결정한다. 시선 데이터는 로컬 처리만(저장·전송 안 함).</summary>
    public class GazeProvider
    {
        public GazeStatus Status { get; private set; } = GazeStatus.Unsupported;
        public int validFrames, totalFrames;
        struct S { public float t; public Vector3 o, d; }
        readonly S[] buf = new S[48]; int head, count;
#if SKYFOLD_META_CORE
        OVRPlugin.EyeGazeInteractionState st; float nextSupportCheck; bool supported, broken;
#endif

        /// <summary>매 프레임 1회. trackingSpace = OVRCameraRig.trackingSpace(리그 스케일 포함).</summary>
        public bool Tick(Transform trackingSpace)
        {
            totalFrames++;
#if SKYFOLD_META_CORE
            if (broken || trackingSpace == null) { Status = GazeStatus.Unsupported; return false; }
            try
            {
                if (Time.unscaledTime >= nextSupportCheck) { supported = OVRPlugin.eyeGazeInteractionsSupported; nextSupportCheck = Time.unscaledTime + 2f; }
                if (!supported) { Status = GazeStatus.Unsupported; return false; }
                if (!OVRPlugin.eyeGazeInteractionsEnabled) { Status = GazeStatus.NotEnabled; return false; }
                if (!OVRPlugin.GetEyeGazeInteractionState(OVRPlugin.Step.Render, -1, ref st) || !st.IsValid) { Status = GazeStatus.Invalid; return false; }
                Vector3 p = trackingSpace.TransformPoint(st.Pose.Position.FromFlippedZVector3f());
                Vector3 d = trackingSpace.rotation * (st.Pose.Orientation.FromFlippedZQuatf() * Vector3.forward);
                buf[head] = new S { t = Time.unscaledTime, o = p, d = d.normalized }; head = (head + 1) % buf.Length; if (count < buf.Length) count++;
                Status = GazeStatus.Valid; validFrames++; return true;
            }
            catch (System.Exception e) { broken = true; Debug.LogWarning("[SkyfoldXR] 시선 API 예외 — 폴백 고정: " + e.Message); }
#endif
            Status = GazeStatus.Unsupported; return false;
        }

        public bool Valid => Status == GazeStatus.Valid;

        /// <summary>최근 window초 평균 레이(없으면 false). window=0 이면 최신 1샘플.</summary>
        public bool TryRay(float window, out Ray ray)
        {
            ray = default; if (count == 0 || Status != GazeStatus.Valid) return false;
            float now = Time.unscaledTime; Vector3 o = Vector3.zero, d = Vector3.zero; int n = 0;
            for (int i = 1; i <= count; i++)
            {
                var s = buf[(head - i + buf.Length) % buf.Length];
                if (i > 1 && now - s.t > window) break;
                o += s.o; d += s.d; n++;
            }
            if (n == 0 || d.sqrMagnitude < 1e-6f) return false;
            ray = new Ray(o / n, d.normalized); return true;
        }

        public float ValidRatio => totalFrames == 0 ? 0f : (float)validFrames / totalFrames;
    }
}
