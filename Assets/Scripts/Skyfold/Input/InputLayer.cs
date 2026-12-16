using System;
using UnityEngine;

namespace Skyfold
{
    /// <summary>포인터(시선/컨트롤러/마우스) → GameCommand. 게임 규칙은 모른다.
    /// 핀치: 아군 위=선택+경로 드래그 / 적 위=락온 1회. 핀치 끊김 시 마지막 경로 유지(SetPath를 드래그 중 계속 발행).</summary>
    public class InputLayer : MonoBehaviour
    {
        public event Action<GameCommand> Command;
        [System.NonSerialized] public CombatSim sim;
        public Unit Selected { get; private set; }
        public Unit Hover { get; private set; }
        public float aimAssistRadius = 0.03f;
        /// <summary>카드 표적 선택 중이면 적 핀치를 가로챈다(true 반환 시 락온 안 함).</summary>
        public Func<Unit, bool> EnemyPickInterceptor;

        readonly System.Collections.Generic.List<IPointerSource> sources = new(); bool sourcesInit;
        public AimMode CurrentAim { get; private set; }
        /// <summary>XR 등 외부 어셈블리가 런타임에 소스 등록(우선순위 큰 순 정렬).</summary>
        public void AddSource(IPointerSource s) { if (s != null && !sources.Contains(s)) { sources.Add(s); SortSources(); } }
        void SortSources() => sources.Sort((a, b) => (b is IPointerPriority pb ? pb.Priority : 0).CompareTo(a is IPointerPriority pa ? pa.Priority : 0));
        Unit dragging; bool dragEmitted;

        void Awake() { InitSources(); }
        void InitSources() { sourcesInit = true; foreach (var s in GetComponents<IPointerSource>()) if (!sources.Contains(s)) sources.Add(s); SortSources(); }

        void Update()
        {
            if (sim == null) return;
            if (!sourcesInit || sources.Count < 2) InitSources();
            PointerState s = default; bool ok = false;
            foreach (var src in sources) if (src.TryGet(out s)) { ok = true; break; }
            if (!ok) return;
            CurrentAim = s.aim;
            Ray pick = s.hasPick ? s.pickRay : s.ray, drag = s.hasDrag ? s.dragRay : s.ray;

            // 호버 강조(확정 전 강조 — 리스크 대응)
            var hov = TargetPicker.Pick(pick, sim.enemies, aimAssistRadius) ?? TargetPicker.Pick(pick, sim.allies, aimAssistRadius);
            if (hov != Hover) { Hover?.SetRing(Hover == Selected ? Unit.RingSelect : null); Hover = hov; if (hov != null) GameEvents.Emit(SkyEvent.TargetHover, hov.transform.position); }
            Hover?.SetRing(Unit.RingHover);

            if (s.execute) Emit(new GameCommand(CommandType.Execute));
            if (s.flipForm && Selected != null) Emit(new GameCommand(CommandType.ToggleForm, Selected));

            if (s.down)
            {
                GameEvents.Emit(SkyEvent.PinchStart, pick.origin);
                var ally = TargetPicker.Pick(pick, sim.allies, aimAssistRadius);
                if (ally != null) { Select(ally); dragging = ally; dragEmitted = false; }
                else
                {
                    var en = TargetPicker.Pick(pick, sim.enemies, aimAssistRadius);
                    if (en != null && EnemyPickInterceptor != null && EnemyPickInterceptor(en)) { }
                    else if (en != null && Selected != null) Emit(new GameCommand(CommandType.LockOn, Selected, en));
                }
            }
            if (s.secondaryDown && Selected != null)
            {
                var en = TargetPicker.Pick(pick, sim.enemies, aimAssistRadius);
                if (en != null) Emit(new GameCommand(CommandType.Unlock, Selected, en));
            }
            if (dragging != null && s.held && TargetPicker.RayOnHorizontalPlane(drag, dragging.transform.position.y, out var pt))
                if ((pt - dragging.transform.position).sqrMagnitude > 0.0004f)
                {
                    if (!dragEmitted) { dragEmitted = true; GameEvents.Emit(SkyEvent.PathDragStart, dragging.transform.position); }
                    Emit(new GameCommand(CommandType.SetPath, dragging, null, sim.Clamp(pt)));
                }
            if (s.up || !s.held && !s.down) { if (dragEmitted) GameEvents.Emit(SkyEvent.PathDragEnd, dragging != null ? dragging.transform.position : default); dragEmitted = false; dragging = null; }
        }

        void Select(Unit u)
        {
            if (Selected != null && Selected != Hover) Selected.SetRing(null);
            Selected = u; u.SetRing(Unit.RingSelect);
            Emit(new GameCommand(CommandType.SelectUnit, u));
        }

        public void ClearSelection() { Selected?.SetRing(null); Selected = null; dragging = null; }
        void Emit(GameCommand c) => Command?.Invoke(c);
    }
}
