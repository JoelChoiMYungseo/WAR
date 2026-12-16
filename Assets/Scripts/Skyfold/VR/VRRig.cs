using UnityEngine;
using UnityEngine.XR;
using Skyfold.XR;

namespace Skyfold.VR
{
    /// <summary>미니어처 스케일 리그. 월드(지름 2)를 실물 약 0.6m로 보이게 리그를 S배 확대하고, 디오라마를 머리 정면 distance/높이 height에 고정.
    /// Table = 실물 좌표계 앵커(자식 단위=실물 m). 월드 원점 = 테이블 위 디오라마 중심. 패스스루 ON/OFF 포함.</summary>
    [DefaultExecutionOrder(-200)]
    public class VRRig : MonoBehaviour
    {
        public static VRRig Instance { get; private set; }
        public Transform table;                    // 실물 앵커(HUD 부모)
        public OVRCameraRig cameraRig; public OVRPassthroughLayer passthrough;
        public float worldDiameter = 2f, realDiameter = 0.6f, height = 0.8f, distance = 0.8f;
        public bool passthroughOn = true; public Color vrSky = new Color(.35f, .5f, .75f, 1f);
        public float Scale => worldDiameter / realDiameter;
        bool placed; float t0;

        void Awake()
        {
            Instance = this; transform.localScale = Vector3.one * Scale;
            height = PlayerPrefs.GetFloat("sky_tbl_h", height); distance = PlayerPrefs.GetFloat("sky_tbl_d", distance);
            if (cameraRig == null) cameraRig = GetComponentInChildren<OVRCameraRig>();
            if (passthrough == null) passthrough = GetComponentInChildren<OVRPassthroughLayer>();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            ApplyPassthrough(passthroughOn && PassthroughSupported);
            if (OVRManager.display != null) OVRManager.display.RecenteredPose += Place;
        }

        public static bool PassthroughSupported { get { try { return OVRManager.IsInsightPassthroughSupported(); } catch { return false; } } }

        public void SetPassthrough(bool on) { passthroughOn = on; ApplyPassthrough(on && PassthroughSupported); }
        void ApplyPassthrough(bool on)
        {
            if (passthrough != null) passthrough.hidden = !on;
            var cam = Camera.main; if (cam == null) return;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = on ? new Color(0, 0, 0, 0) : vrSky;
        }

        public void Adjust(float dh, float dd)
        {
            height = Mathf.Clamp(height + dh, 0.4f, 1.3f); distance = Mathf.Clamp(distance + dd, 0.4f, 1.4f);
            PlayerPrefs.SetFloat("sky_tbl_h", height); PlayerPrefs.SetFloat("sky_tbl_d", distance); Place();
        }

        bool HmdActive => XRSettings.isDeviceActive;

        void Update()
        {
            var cam = Camera.main; if (cam == null) return;
            // 에디터(HMD 없음) 시험용 가상 머리: 키 높이 1.6m, 정면
            if (!HmdActive && cameraRig != null && cameraRig.centerEyeAnchor != null) { cameraRig.centerEyeAnchor.localPosition = new Vector3(0, 1.6f, 0); cameraRig.centerEyeAnchor.localRotation = Quaternion.Euler(28f, 0, 0); }
            if (!placed) { t0 += Time.unscaledDeltaTime; if (t0 > (HmdActive ? 1.5f : 0.2f)) { placed = true; Place(); } }
        }

        /// <summary>현재 머리 방향 기준으로 디오라마/HUD 앵커를 다시 배치(재중심·높이/거리 조절 시).</summary>
        public void Place()
        {
            var cam = Camera.main; if (cam == null || table == null) return;
            Vector3 hp = transform.InverseTransformPoint(cam.transform.position);
            Vector3 fw = transform.InverseTransformDirection(cam.transform.forward); fw.y = 0; if (fw.sqrMagnitude < 1e-4f) fw = Vector3.forward; fw.Normalize();
            Vector3 p = new Vector3(hp.x + fw.x * distance, height, hp.z + fw.z * distance);
            Quaternion yaw = Quaternion.LookRotation(fw, Vector3.up);
            Quaternion newRot = transform.rotation * Quaternion.Inverse(yaw);       // 월드 +z = 사용자 정면
            transform.rotation = newRot; transform.position = -Scale * (newRot * p);
            table.localPosition = p; table.localRotation = yaw; table.localScale = Vector3.one;
            Debug.Log($"[SkyfoldXR] 배치 높이 {height:0.00}m 거리 {distance:0.00}m 스케일 x{Scale:0.0}");
        }
    }
}
