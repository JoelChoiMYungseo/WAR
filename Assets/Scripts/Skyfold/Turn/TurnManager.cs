using System;

namespace Skyfold
{
    public enum Phase { Plan, Execute, Resolve, Reward, Victory, Defeat }
    public enum Outcome { Continue, Victory, Defeat }

    /// <summary>턴 상태머신: 계획(시간제한 없음) → 실행(고정 N초) → 판정 → 보상 → 계획. 시뮬은 이벤트로만 연결.</summary>
    public class TurnManager
    {
        public Phase Phase { get; private set; } = Phase.Plan;
        public int Turn { get; private set; } = 1;
        public int TurnLimit { get; private set; }
        public float ExecDuration { get; private set; }
        public float ExecT { get; private set; }
        public float Exec01 => ExecDuration <= 0 ? 1 : Math.Min(1f, ExecT / ExecDuration);

        public event Action<Phase> PhaseChanged;
        public event Action ExecuteStarted;
        public event Action ExecuteFinished; // 실행 시간 종료 → 호출자가 판정 후 Resolve(outcome) 호출

        public void Begin(int turnLimit, float execSeconds)
        { TurnLimit = turnLimit; ExecDuration = execSeconds; Turn = 1; Set(Phase.Plan); }

        public bool RequestExecute()
        {
            if (Phase != Phase.Plan) return false;
            ExecT = 0; Set(Phase.Execute); ExecuteStarted?.Invoke(); return true;
        }

        public void Tick(float dt)
        {
            if (Phase != Phase.Execute) return;
            ExecT += dt;
            if (ExecT >= ExecDuration) { ExecT = ExecDuration; Set(Phase.Resolve); ExecuteFinished?.Invoke(); }
        }

        /// <summary>판정 결과 반영. Continue면 보상 단계를 거쳐 다음 계획으로(NextTurn 호출 필요).</summary>
        public void Resolve(Outcome o)
        {
            if (Phase != Phase.Resolve) return;
            if (o == Outcome.Victory) Set(Phase.Victory);
            else if (o == Outcome.Defeat || (TurnLimit > 0 && Turn >= TurnLimit)) Set(Phase.Defeat);   // TurnLimit 0 = 무제한(챌린지)
            else Set(Phase.Reward);
        }

        public void Abort() { Set(Phase.Defeat); }   // 챌린지 종료/포기
        public void NextTurn() { if (Phase != Phase.Reward) return; Turn++; Set(Phase.Plan); }
        void Set(Phase p) { Phase = p; PhaseChanged?.Invoke(p); }
    }
}
