using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfold
{
    /// <summary>XR 기기 없이 에디터에서 테스트: 마우스 위치=시선, 좌클릭=핀치, 우클릭=해제, F=형태전환, Space=출격.</summary>
    public class MouseSimPointer : MonoBehaviour, IPointerSource
    {
        public static System.Func<Vector2, bool> PointerBlocker; // HUD 위 클릭 차단

        public bool TryGet(out PointerState s)
        {
            s = default;
            var m = Mouse.current; var cam = Camera.main;
            if (m == null || cam == null) return false;
            Vector2 pos = m.position.ReadValue();
            bool blocked = PointerBlocker != null && PointerBlocker(pos);
            s.ray = cam.ScreenPointToRay(pos);
            if (!blocked)
            {
                s.down = m.leftButton.wasPressedThisFrame; s.held = m.leftButton.isPressed; s.up = m.leftButton.wasReleasedThisFrame;
                s.secondaryDown = m.rightButton.wasPressedThisFrame;
            }
            var k = Keyboard.current;
            if (k != null) { s.flipForm = k.fKey.wasPressedThisFrame; s.execute = k.spaceKey.wasPressedThisFrame; }
            return true;
        }
    }
}
