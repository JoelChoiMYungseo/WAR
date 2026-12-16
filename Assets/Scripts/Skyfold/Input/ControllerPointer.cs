using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfold
{
    /// <summary>Touch Plus 컨트롤러 매핑(동일 명령): 오른손 레이+트리거=핀치, 그립=해제, B=형태전환, 왼손 Y=출격.
    /// 컨트롤러가 없으면 TryGet=false 라 마우스 시뮬로 넘어간다.</summary>
    public class ControllerPointer : MonoBehaviour, IPointerSource
    {
        InputAction pos, rot, trigger, grip, flip, exec;

        void OnEnable()
        {
            pos = new InputAction("pos", InputActionType.Value, "<XRController>{RightHand}/devicePosition");
            rot = new InputAction("rot", InputActionType.Value, "<XRController>{RightHand}/deviceRotation");
            trigger = new InputAction("trg", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
            grip = new InputAction("grip", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");
            flip = new InputAction("flip", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");
            exec = new InputAction("exec", InputActionType.Button, "<XRController>{LeftHand}/{PrimaryButton}");
            foreach (var a in new[] { pos, rot, trigger, grip, flip, exec }) a.Enable();
        }
        void OnDisable() { foreach (var a in new[] { pos, rot, trigger, grip, flip, exec }) a?.Dispose(); }

        public bool TryGet(out PointerState s)
        {
            s = default;
            if (pos == null || pos.controls.Count == 0) return false;
            var origin = Camera.main != null ? Camera.main.transform.parent : null; // XR Origin
            Vector3 p = pos.ReadValue<Vector3>(); Quaternion q = rot.ReadValue<Quaternion>();
            if (origin != null) { p = origin.TransformPoint(p); q = origin.rotation * q; }
            s.ray = new Ray(p, q * Vector3.forward);
            s.down = trigger.WasPressedThisFrame(); s.held = trigger.IsPressed(); s.up = trigger.WasReleasedThisFrame();
            s.secondaryDown = grip.WasPressedThisFrame();
            s.flipForm = flip.WasPressedThisFrame(); s.execute = exec.WasPressedThisFrame();
            return true;
        }
    }
}
