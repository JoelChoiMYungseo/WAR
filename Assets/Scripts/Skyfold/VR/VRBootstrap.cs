using UnityEngine;
using Skyfold.XR;

namespace Skyfold.VR
{
    /// <summary>Skyfold_VR 씬 배선: Game을 VR 모드로, XR 소스 등록, HUD·포인터 시각화 생성.</summary>
    [DefaultExecutionOrder(-150)]
    public class VRBootstrap : MonoBehaviour
    {
        public Game game; public VRRig rig; public Material lineMat, glowMat;
        void Awake()
        {
            if (game == null) game = FindAnyObjectByType<Game>();
            game.vrMode = true;
            var hp = game.GetComponent<XRHandPointer>() ?? game.gameObject.AddComponent<XRHandPointer>();
            if (rig != null && rig.cameraRig != null) hp.trackingSpace = rig.cameraRig.trackingSpace;
            var hud = gameObject.AddComponent<VRHud>(); hud.game = game; hud.rig = rig;
            var vis = gameObject.AddComponent<VRPointerVisual>(); vis.lineMat = lineMat; vis.glowMat = glowMat; vis.hud = hud;
        }
        void Start() { var hp = game.GetComponent<XRHandPointer>(); if (rig != null && rig.cameraRig != null && hp.trackingSpace == null) hp.trackingSpace = rig.cameraRig.trackingSpace; }
    }
}
