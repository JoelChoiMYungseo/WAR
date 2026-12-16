using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfold
{
    /// <summary>부트스트랩 + 4시스템 배선. 입력 → (턴매니저 | 전투시뮬 | 미사일군집 | 작전데이터).</summary>
    public class Game : MonoBehaviour
    {
        public static Game Current { get; private set; }
        public OperationData operation;
        public CombatSim sim { get; private set; }
        public TurnManager turn { get; private set; }
        public MissileSwarm swarm { get; private set; }
        public InputLayer input { get; private set; }
        public bool PlanVisible => turn.Phase == Phase.Plan;
        public string message = "";

        // 데스크톱 시뮬 카메라(두 손 회전/확대 대응): Q/E 회전, 휠 확대
        float camYaw = 0f, camDist = 2.3f;

        void Awake()
        {
            Current = this;
            if (operation == null) { Debug.LogError("Game.operation 비어있음"); enabled = false; return; }
            BuildDiorama();
            sim = new CombatSim(); sim.Load(operation, transform);
            swarm = GetComponent<MissileSwarm>() ?? gameObject.AddComponent<MissileSwarm>();
            input = GetComponent<InputLayer>() ?? gameObject.AddComponent<InputLayer>();
            if (GetComponent<ControllerPointer>() == null) gameObject.AddComponent<ControllerPointer>();
            if (GetComponent<MouseSimPointer>() == null) gameObject.AddComponent<MouseSimPointer>();
            input.sim = sim; input.Command += Handle;
            turn = new TurnManager();
            turn.ExecuteStarted += OnExecuteStarted; turn.ExecuteFinished += OnExecuteFinished;
            turn.Begin(operation.turnLimit, operation.executeSeconds);
            MouseSimPointer.PointerBlocker = p => Hud.Blocks(p);
            message = "아군 클릭→드래그=경로 / 적 클릭=락온 / 우클릭=해제 / F=형태 / Space=출격";
        }
        void OnDestroy() { if (Current == this) Current = null; MouseSimPointer.PointerBlocker = null; }

        void BuildDiorama()
        {   // 유리 돔 디오라마 자리표시: 바다 + 항모
            Vis.Prim(PrimitiveType.Cylinder, transform, new Color(.1f, .3f, .5f), new Vector3(0, -.02f, 0), new Vector3(2f, .02f, 2f));
            Vis.Prim(PrimitiveType.Cube, transform, new Color(.35f, .38f, .42f), new Vector3(-.7f, .0f, -.6f), new Vector3(.9f, .03f, .22f));
            RenderSettings.ambientLight = new Color(.55f, .55f, .6f);
        }

        void Update()
        {
            turn.Tick(Time.deltaTime);
            if (turn.Phase == Phase.Execute) sim.Tick(turn.Exec01);
            UpdateCamera();
        }

        void UpdateCamera()
        {
            var cam = Camera.main; if (cam == null) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null) camYaw += ((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0)) * 60f * Time.deltaTime;
            if (m != null) camDist = Mathf.Clamp(camDist - m.scroll.ReadValue().y * .002f, 1.2f, 4f);
            Vector3 c = new(0, .25f, 0);
            cam.transform.position = c + Quaternion.Euler(0, camYaw, 0) * new Vector3(0, 1.3f, -camDist);
            cam.transform.LookAt(c);
        }

        // ---- 명령 처리(계획 단계에서만) ----
        void Handle(GameCommand c)
        {
            if (c.type == CommandType.Execute) { RequestExecute(); return; }
            if (turn.Phase != Phase.Plan) return;
            switch (c.type)
            {
                case CommandType.SetPath: c.unit.SetPath(c.point); break;
                case CommandType.LockOn:
                    message = c.unit.TryAddLock(c.target) ? $"{c.unit.label} 락온 {c.unit.locks.Count}/{c.unit.LockCap}" : $"{c.unit.label} 한도 {c.unit.LockCap}발 초과";
                    break;
                case CommandType.Unlock: c.unit.RemoveLock(c.target); break;
                case CommandType.ToggleForm: c.unit.SetForm(c.unit.form == Form.Jet ? Form.Hover : Form.Jet); break;
            }
        }

        public void RequestExecute() { if (turn.Phase == Phase.Plan) turn.RequestExecute(); }

        void OnExecuteStarted()
        {
            sim.BeginExecute(turn.ExecDuration); swarm.Begin();
            int ai = 0;
            foreach (var a in sim.allies)
            {
                if (!a.Alive) continue;
                for (int i = 0; i < a.locks.Count; i++)
                    swarm.Queue(a, a.locks[i], i, a.locks.Count, .3f + i * .08f + ai * .05f);
                ai++;
            }
            message = "실행 중…";
        }

        void OnExecuteFinished()
        {
            swarm.ForceResolve();
            var o = sim.Resolve(out var log);
            turn.Resolve(o);
            message = $"판정: {(log.Length > 0 ? log : "적 반격 없음")}";
            if (turn.Phase == Phase.Reward)
            {   // 보상 자리표시: 카드/기체강화 시스템 전까지 수리만
                foreach (var a in sim.allies) if (a.Alive) a.Heal(a.maxHp * .25f);
                message += " | 보상: 기체 25% 수리 (카드 TODO)";
                sim.ClearPlans(); input.ClearSelection(); turn.NextTurn();
            }
        }

        void OnGUI() => Hud.Draw(this);
    }

    public static class Hud
    {
        static Rect execBtn = new(20, 20, 120, 40), formBtn = new(150, 20, 120, 40);
        static Rect panel = new(0, 0, 0, 0);
        public static bool Blocks(Vector2 mouse)
        { Vector2 g = new(mouse.x, Screen.height - mouse.y); return execBtn.Contains(g) || formBtn.Contains(g); }

        public static void Draw(Game g)
        {
            var t = g.turn; if (t == null) return;
            GUI.Label(new Rect(20, 70, 900, 24), $"[{g.operation.displayName}] 턴 {t.Turn}/{t.TurnLimit}  단계: {t.Phase}" + (t.Phase == Phase.Execute ? $"  {t.ExecT:0.0}/{t.ExecDuration:0}s  미사일 {g.swarm.ActiveCount}/{MissileSwarm.Cap}" : ""));
            GUI.Label(new Rect(20, 94, 1200, 24), g.message);
            var sel = g.input.Selected;
            if (sel != null) GUI.Label(new Rect(20, 118, 900, 24), $"선택: {sel.label} [{sel.form}] HP {sel.hp:0.#}/{sel.maxHp:0}  락온 {sel.locks.Count}/{sel.LockCap}  경로범위 {sel.Range:0.00}m");
            GUI.enabled = t.Phase == Phase.Plan;
            if (GUI.Button(execBtn, "출격 (Space)")) g.RequestExecute();
            if (GUI.Button(formBtn, "형태전환 (F)") && sel != null) sel.SetForm(sel.form == Form.Jet ? Form.Hover : Form.Jet);
            GUI.enabled = true;
            if (t.Phase == Phase.Victory || t.Phase == Phase.Defeat)
                GUI.Label(new Rect(Screen.width / 2 - 80, Screen.height / 2 - 20, 300, 40), t.Phase == Phase.Victory ? "작전 성공!" : "작전 실패");
            int e = 0; foreach (var u in g.sim.enemies) if (u.Alive) e++;
            GUI.Label(new Rect(20, 142, 400, 24), $"남은 적 {e}");
        }
    }
}
