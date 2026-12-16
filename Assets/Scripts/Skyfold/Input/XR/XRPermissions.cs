using UnityEngine;

namespace Skyfold.XR
{
    /// <summary>시선 추적 런타임 권한(Quest). 매니페스트 항목은 OVRProjectConfig(eyeTrackingSupport=Supported)가 빌드 시 추가한다.
    /// 거부되면 GazeProvider가 Unsupported/Invalid → 손 조준으로 자동 폴백.</summary>
    public static class XRPermissions
    {
        public static void Request()
        {
#if SKYFOLD_META_CORE && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var need = new System.Collections.Generic.List<OVRPermissionsRequester.Permission>();
                if (!OVRPermissionsRequester.IsPermissionGranted(OVRPermissionsRequester.Permission.EyeTracking)) need.Add(OVRPermissionsRequester.Permission.EyeTracking);
                if (need.Count > 0) OVRPermissionsRequester.Request(need);
                Debug.Log("[SkyfoldXR] 시선 권한 요청: " + need.Count);
            }
            catch (System.Exception e) { Debug.LogWarning("[SkyfoldXR] 권한 요청 실패: " + e.Message); }
#endif
        }
    }
}
