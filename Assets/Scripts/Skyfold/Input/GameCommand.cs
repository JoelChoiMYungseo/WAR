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
    }

    /// <summary>Meta Hand+Eye 구현체는 이 인터페이스만 만들면 된다(추후).</summary>
    public interface IPointerSource { bool TryGet(out PointerState s); }
}
