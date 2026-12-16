using UnityEngine;

namespace Skyfold
{
    /// <summary>입력 레이어 출력. 손·눈 / Touch Plus / 마우스 모두 이 명령으로 수렴한다.</summary>
    public enum CommandType { SelectUnit, SetPath, LockOn, Unlock, ToggleForm, Execute }

    public readonly struct GameCommand
    {
        public readonly CommandType type;
        public readonly Unit unit;      // 주체(아군)
        public readonly Unit target;    // 표적(적)
        public readonly Vector3 point;  // 경로 끝점
        public GameCommand(CommandType t, Unit u = null, Unit tg = null, Vector3 p = default) { type = t; unit = u; target = tg; point = p; }
    }

    /// <summary>포인터 한 프레임 상태. 시선+핀치 = (gaze ray, pinch). 컨트롤러 = (controller ray, trigger).</summary>
    public struct PointerState
    {
        public Ray ray;
        public bool down, held, up;     // 핀치(트리거/클릭) 시작·유지·해제
        public bool secondaryDown;      // 락온 해제
        public bool flipForm;           // 손바닥 뒤집기 / B버튼 / F키
        public bool execute;            // 중앙 버튼 / "출격" 음성 / 스페이스
        // --- VR 확장(후방 호환: 기존 소스는 기본값 → ray 하나로 동작) ---
        public bool hasPick; public Ray pickRay;   // 대상 지정(시선). 없으면 ray
        public bool hasDrag; public Ray dragRay;   // 경로 드래그(손). 없으면 ray
        public AimMode aim; public float pinchStrength;
    }
    public enum AimMode { Mouse, Controller, Head, HandRay, Gaze }

    /// <summary>InputLayer 소스 우선순위(큰 값 먼저). 미구현 시 0.</summary>
    public interface IPointerPriority { int Priority { get; } }

    /// <summary>Meta Hand+Eye 구현체는 이 인터페이스만 만들면 된다(추후).</summary>
    public interface IPointerSource { bool TryGet(out PointerState s); }
}
