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

        IPointerSource[] sources;
        Unit dragging;

        void Awake() { sources = GetComponents<IPointerSource>(); }

        void Update()
        {
            if (sim == null) return;
            PointerState s = default; bool ok = false;
            foreach (var src in sources) if (src.TryGet(out s)) { ok = true; break; }
            if (!ok) return;

            // 호버 강조(확정 전 강조 — 리스크 대응)
            var hov = TargetPicker.Pick(s.ray, sim.enemies, aimAssistRadius) ?? TargetPicker.Pick(s.ray, sim.allies, aimAssistRadius);
            if (hov != Hover) { Hover?.SetRing(Hover == Selected ? Unit.RingSelect : null); Hover = hov; }
            Hover?.SetRing(Unit.RingHover);

            if (s.execute) Emit(new GameCommand(CommandType.Execute));
            if (s.flipForm && Selected != null) Emit(new GameCommand(CommandType.ToggleForm, Selected));

            if (s.down)
            {
                var ally = TargetPicker.Pick(s.ray, sim.allies, aimAssistRadius);
                if (ally != null) { Select(ally); dragging = ally; }
                else
                {
                    var en = TargetPicker.Pick(s.ray, sim.enemies, aimAssistRadius);
                    if (en != null && Selected != null) Emit(new GameCommand(CommandType.LockOn, Selected, en));
                }
            }
            if (s.secondaryDown && Selected != null)
            {
                var en = TargetPicker.Pick(s.ray, sim.enemies, aimAssistRadius);
                if (en != null) Emit(new GameCommand(CommandType.Unlock, Selected, en));
            }
            if (dragging != null && s.held && TargetPicker.RayOnHorizontalPlane(s.ray, dragging.transform.position.y, out var pt))
                if ((pt - dragging.transform.position).sqrMagnitude > 0.0004f)
                    Emit(new GameCommand(CommandType.SetPath, dragging, null, sim.Clamp(pt)));
            if (s.up || !s.held && !s.down) dragging = null;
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
