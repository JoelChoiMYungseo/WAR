using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Skyfold
{
    public enum Flow { Menu, Battle, Result }

    public class CardState
    {
        public CardData data; public int usesLeft, usedTurn;
        public bool CanUse => (data.usesPerOperation == 0 || usesLeft > 0) && (data.usesPerTurn == 0 || usedTurn < data.usesPerTurn);
    }

    /// <summary>별 조건·결과 집계용(작전 1판).</summary>
    public class BattleStats
    {
        public int kills, stackTurns, flares, cardsUsed, lockRejects, score, wave = 1; public bool spread4, hadFirstKill; public EnemyKind firstKill;
        public readonly int[] byKind = new int[7];
    }

    public class ResultInfo { public bool victory; public int stars; public bool[] starOk = new bool[0]; public string reward = ""; public int score; }

    /// <summary>부트스트랩 + 흐름(작전 선택 → 전투 → 결과/보상 → 다음 작전) + 4시스템 배선.
    /// 입력 → (턴매니저 | 전투시뮬 | 미사일군집 | 작전데이터). 락온 한도 초과 핀치는 "거부"(예약 안 늘림, LockRejected 이벤트).</summary>
    [DefaultExecutionOrder(-100)]
    public class Game : MonoBehaviour
    {
        public static Game Current { get; private set; }
        public OperationCatalog catalog; public VisualSlots visuals; public SkyfoldAudioTable audioTable;
        public OperationData operation;                       // 현재(또는 마지막) 작전
        public Flow flow { get; private set; } = Flow.Menu;
        public CombatSim sim { get; private set; }
        public TurnManager turn { get; private set; }
        public MissileSwarm swarm { get; private set; }
        public InputLayer input { get; private set; }
        public SkyfoldAudio audioSys { get; private set; }
        public BattleStats stats { get; private set; } = new();
        public ResultInfo result { get; private set; } = new();
        public readonly List<CardState> hand = new();
        [System.NonSerialized] public CardState pendingCard;
        public bool PlanVisible => flow == Flow.Battle && turn.Phase == Phase.Plan;
        public string message = ""; public float rejectFlash;
        public bool vrMode;                                   // VR: 카메라·OnGUI 비활성(XR 리그/월드 HUD가 담당)
        public bool debugAllCards;                            // QA: 보유 여부 무시하고 시작 카드 전부 지급

        Transform battleRoot; readonly List<Unit> supportTargets = new();
        float camYaw = 0f, camDist = 2.3f;

        void Awake()
        {
            Current = this; Campaign.Load();
            swarm = GetComponent<MissileSwarm>() ?? gameObject.AddComponent<MissileSwarm>();
            input = GetComponent<InputLayer>() ?? gameObject.AddComponent<InputLayer>();
            if (GetComponent<ControllerPointer>() == null) gameObject.AddComponent<ControllerPointer>();
            if (GetComponent<MouseSimPointer>() == null) gameObject.AddComponent<MouseSimPointer>();
            input.Command += Handle;
            audioSys = GetComponent<SkyfoldAudio>(); if (audioSys == null) { audioSys = gameObject.AddComponent<SkyfoldAudio>(); }
            audioSys.table = audioTable; audioSys.Rebuild();
            turn = new TurnManager();
            turn.ExecuteStarted += OnExecuteStarted; turn.ExecuteFinished += OnExecuteFinished; turn.PhaseChanged += OnPhase;
            Unit.Died += OnUnitDied;
            MouseSimPointer.PointerBlocker = p => Hud.Blocks(p);
            ShowMenu();
        }
        void OnDestroy() { if (Current == this) Current = null; MouseSimPointer.PointerBlocker = null; Unit.Died -= OnUnitDied; }

        // ---------------- 흐름 ----------------
        public void ShowMenu()
        {
            Teardown(); flow = Flow.Menu; input.sim = null; message = "작전을 선택하세요";
            GameEvents.Emit(SkyEvent.BattleEnd); ApplyTimeOfDay(TimeOfDay.Sunset);
        }

        void Teardown()
        {
            if (battleRoot != null) Destroy(battleRoot.gameObject); battleRoot = null; sim = null;
            swarm.Begin(); hand.Clear(); pendingCard = null; input.EnemyPickInterceptor = null; input.ClearSelection();
        }

        public void StartOperation(OperationData op)
        {
            if (op == null) return;
            Teardown(); operation = op; stats = new BattleStats(); supportTargets.Clear();
            battleRoot = new GameObject("Battle").transform; battleRoot.SetParent(transform, false);
            BuildDiorama(op);
            sim = new CombatSim(); sim.Load(op, battleRoot, visuals); sim.BossPhaseChanged += OnBossPhase;
            input.sim = sim;
            foreach (var c in Campaign.HandFor(op, debugAllCards)) hand.Add(new CardState { data = c, usesLeft = c.usesPerOperation });
            ApplyTimeOfDay(op.timeOfDay);
            flow = Flow.Battle; turn.Begin(op.turnLimit, op.executeSeconds);
            GameEvents.Emit(SkyEvent.BattleStart, default, (int)op.timeOfDay);
            message = $"{op.id} {op.displayName} — 목표: {op.goalText}";
        }

        void FinishOperation(bool victory)
        {
            flow = Flow.Result; pendingCard = null; input.EnemyPickInterceptor = null;
            result = new ResultInfo { victory = victory, score = stats.score };
            if (victory)
            {
                result.starOk = new bool[operation.stars.Count]; int n = 0;
                for (int i = 0; i < result.starOk.Length; i++) { result.starOk[i] = EvalStar(operation.stars[i]); if (result.starOk[i]) n++; }
                result.stars = n; result.reward = Campaign.Complete(operation, n);
                GameEvents.Emit(SkyEvent.JudgeSuccess);
            }
            else
            {
                if (operation.endless) { Campaign.SubmitScore(stats.score); result.reward = $"점수 {stats.score}  (최고 {Campaign.BestScore})"; }
                GameEvents.Emit(SkyEvent.JudgeFail);
            }
            GameEvents.Emit(SkyEvent.BattleEnd);
            message = victory ? "작전 성공" : (operation.endless ? "챌린지 종료" : "작전 실패");
        }

        /// <summary>챌린지/작전 포기. 챌린지는 점수 확정.</summary>
        public void Retire() { if (flow != Flow.Battle) return; if (turn.Phase == Phase.Execute) return; turn.Abort(); FinishOperation(false); }

        public OperationData NextOperation()
        {
            if (catalog == null || operation == null) return null;
            int i = catalog.operations.IndexOf(operation);
            for (int k = i + 1; k < catalog.operations.Count; k++) if (Campaign.IsUnlocked(catalog.operations[k])) return catalog.operations[k];
            return null;
        }

        void OnPhase(Phase p)
        {
            if (p == Phase.Plan) { GameEvents.Emit(SkyEvent.TurnStart); GameEvents.Emit(SkyEvent.PlanPhase); }
            else if (p == Phase.Execute) GameEvents.Emit(SkyEvent.ExecutePhase);
        }

        // ---------------- 비주얼/환경 ----------------
        void BuildDiorama(OperationData op)
        {   // 유리 돔 디오라마: 슬롯 프리팹이 있으면 사용, 없으면 바다+항모 프리미티브
            if (visuals != null && visuals.diorama != null) Vis.Place(visuals.diorama, battleRoot, new Vector3(0, -.02f, 0), 2f);
            else Vis.Prim(PrimitiveType.Cylinder, battleRoot, new Color(.1f, .3f, .5f), new Vector3(0, -.02f, 0), new Vector3(2f, .02f, 2f));
            if (visuals != null && visuals.carrier != null) Vis.Place(visuals.carrier, battleRoot, new Vector3(-.7f, 0f, -.6f), .9f);
            else Vis.Prim(PrimitiveType.Cube, battleRoot, new Color(.35f, .38f, .42f), new Vector3(-.7f, .0f, -.6f), new Vector3(.9f, .03f, .22f));
        }

        void ApplyTimeOfDay(TimeOfDay t)
        {
            Color bg = t == TimeOfDay.Sunset ? new Color(.95f, .6f, .4f) : t == TimeOfDay.Day ? new Color(.5f, .75f, .95f) : new Color(.05f, .07f, .15f);
            Color lc = t == TimeOfDay.Sunset ? new Color(1f, .85f, .7f) : t == TimeOfDay.Day ? Color.white : new Color(.5f, .6f, .9f);
            var cam = vrMode ? null : Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = bg; }
            var l = FindAnyObjectByType<Light>(); if (l != null) { l.color = lc; l.intensity = t == TimeOfDay.Night ? .6f : 1f; }
            RenderSettings.ambientLight = t == TimeOfDay.Night ? new Color(.2f, .25f, .4f) : new Color(.55f, .55f, .6f);
        }

        void Update()
        {
            if (turn == null) return;
            turn.Tick(Time.deltaTime);
            if (rejectFlash > 0f) rejectFlash -= Time.deltaTime;
            if (flow == Flow.Battle && sim != null && turn.Phase == Phase.Execute) sim.Tick(turn.Exec01);
            UpdateCamera();
        }

        void UpdateCamera()
        {
            if (vrMode) return;
            var cam = Camera.main; if (cam == null) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k != null)
            {
                camYaw += ((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0)) * 60f * Time.deltaTime;
                if (k.qKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) GameEvents.Emit(SkyEvent.DioramaManipulate);
            }
            if (m != null) camDist = Mathf.Clamp(camDist - m.scroll.ReadValue().y * .002f, 1.2f, 4f);
            Vector3 c = new(0, .25f, 0);
            cam.transform.position = c + Quaternion.Euler(0, camYaw, 0) * new Vector3(0, 1.3f, -camDist);
            cam.transform.LookAt(c);
        }

        // ---------------- 명령 처리(계획 단계에서만) ----------------
        void Handle(GameCommand c)
        {
            if (flow != Flow.Battle) return;
            if (c.type == CommandType.Execute) { RequestExecute(); return; }
            if (turn.Phase != Phase.Plan) return;
            switch (c.type)
            {
                case CommandType.SelectUnit: c.unit.BeginStroke(); break;
                case CommandType.SetPath: c.unit.SetPath(c.point); break;
                case CommandType.LockOn: TryLock(c.unit, c.target); break;
                case CommandType.Unlock: if (c.unit.RemoveLock(c.target)) GameEvents.Emit(SkyEvent.LockOnCancel, c.target.transform.position); break;
                case CommandType.ToggleForm: SetForm(c.unit, c.unit.form == Form.Jet ? Form.Hover : Form.Jet); break;
            }
        }

        public void SetForm(Unit u, Form f) { if (u.form == f) return; u.SetForm(f); GameEvents.Emit(f == Form.Jet ? SkyEvent.FormJet : SkyEvent.FormHover, u.transform.position); }

        /// <summary>핀치 1회 = 미사일 1발 예약. 한도 초과면 거부: 예약을 늘리지 않고 LockRejected 이벤트 + HUD 경고.</summary>
        public bool TryLock(Unit ally, Unit target)
        {
            if (ally.TryAddLock(target))
            {
                int stack = 0; foreach (var l in ally.locks) if (l == target) stack++;
                GameEvents.Emit(stack > 1 ? SkyEvent.LockOnStack : SkyEvent.LockOn, target.transform.position, stack);
                message = $"{ally.label} 락온 {ally.locks.Count}/{ally.LockCap}" + (stack > 1 ? $" (같은 적 {stack}발)" : "");
                return true;
            }
            stats.lockRejects++; rejectFlash = 1.2f;
            message = $"{ally.label} 락온 한도 {ally.LockCap}발 — 추가 거부";
            GameEvents.Emit(SkyEvent.LockRejected, target.transform.position);
            return false;
        }

        public void RequestExecute() { if (flow == Flow.Battle && turn.Phase == Phase.Plan) { pendingCard = null; input.EnemyPickInterceptor = null; turn.RequestExecute(); } }

        // ---------------- 카드 ----------------
        public void OnCardClicked(CardState c)
        {
            if (flow != Flow.Battle || turn.Phase != Phase.Plan) return;
            if (!c.CanUse) { message = $"{c.data.displayName}: 사용 횟수 소진"; GameEvents.Emit(SkyEvent.UiBack); return; }
            GameEvents.Emit(SkyEvent.CardSelect);
            switch (c.data.target)
            {
                case CardTarget.None: ApplyCard(c, null, null); break;
                case CardTarget.Ally:
                    var a = input.Selected; if (a == null || !a.Alive) { message = $"{c.data.displayName}: 먼저 아군 기체를 선택하세요"; return; }
                    ApplyCard(c, a, null); break;
                default:
                    pendingCard = pendingCard == c ? null : c; input.EnemyPickInterceptor = pendingCard != null ? OnEnemyForCard : null;
                    message = pendingCard != null ? $"{c.data.displayName}: 표적 적을 클릭" : "카드 취소"; break;
            }
        }

        bool OnEnemyForCard(Unit e)
        {
            if (pendingCard == null) return false;
            var c = pendingCard; pendingCard = null; input.EnemyPickInterceptor = null; ApplyCard(c, null, e); return true;
        }

        /// <summary>카드 효과 적용(UI·오토플레이·테스트 공용). 성공 시 사용 횟수 차감. 신규(가안) 카드는 todo 표시.</summary>
        public bool ApplyCard(CardState c, Unit ally, Unit enemy)
        {
            if (flow != Flow.Battle || turn.Phase != Phase.Plan || c == null || !c.CanUse) return false;
            var d = c.data; string fail = null;
            if (d.target == CardTarget.Ally && (ally == null || !ally.Alive)) fail = "아군 기체 필요";
            if (d.target == CardTarget.Enemy && (enemy == null || !enemy.Alive)) fail = "적 표적 필요";
            if (fail == null)
                switch (d.effect)
                {
                    case CardEffect.Flare: ally.flares += Mathf.RoundToInt(d.value); stats.flares++; break;                  // C01: 적 미사일 N발 무효(이번 실행)
                    case CardEffect.Detour: ally.turnWaypointBonus += Mathf.RoundToInt(d.value); break;                      // C02: 경유점 +1
                    case CardEffect.Support: supportTargets.Add(enemy); break;                                               // C03: 한도 소모 없는 별도 큐 1발
                    case CardEffect.Overcharge: ally.turnLockBonus += Mathf.RoundToInt(d.value); break;                      // C04(TODO 가안): 한도 +2
                    case CardEffect.Jam: enemy.jamTurns = Mathf.Max(enemy.jamTurns, 1); break;                               // C05(TODO 가안): 발사 1턴 봉쇄
                    case CardEffect.WeakAim: sim.WeakAim = true; break;                                                      // C06(TODO 가안): 약점/대형 x2
                    case CardEffect.Repair: if (ally.hp >= ally.maxHp) fail = "이미 체력 가득"; else ally.Heal(ally.maxHp * d.value); break;   // C07(TODO 가안)
                    case CardEffect.Boost: if (ally.form != Form.Jet) fail = "제트 형태에서만 유효"; else ally.turnBoost += d.value; break; // C08(TODO 가안)
                }
            if (fail != null) { message = $"{d.displayName}: {fail}"; GameEvents.Emit(SkyEvent.UiBack); return false; }
            c.usesLeft--; c.usedTurn++; stats.cardsUsed++;
            var pos = ally != null ? ally.transform.position : enemy != null ? enemy.transform.position : Vector3.zero;
            GameEvents.Emit(d.effect == CardEffect.Flare ? SkyEvent.CardUseFlare : d.effect == CardEffect.Detour ? SkyEvent.CardUseDetour : d.effect == CardEffect.Support ? SkyEvent.CardUseSupport : SkyEvent.CardUse, pos);
            message = $"카드 사용: {d.displayName}" + (ally != null ? $" → {ally.label}" : enemy != null ? $" → {enemy.label}" : "");
            return true;
        }

        // ---------------- 실행 / 판정 ----------------
        void OnExecuteStarted()
        {
            // 별 조건 집계: 한 표적 2발 이상 / 한 턴 서로 다른 표적 N기
            var cnt = new Dictionary<Unit, int>();
            foreach (var a in sim.allies) if (a.Alive) foreach (var l in a.locks) if (l != null) cnt[l] = cnt.TryGetValue(l, out var v) ? v + 1 : 1;
            foreach (var kv in cnt) if (kv.Value >= 2) stats.stackTurns++;
            if (cnt.Count >= 4) stats.spread4 = true;
            sim.BeginExecute(turn.ExecDuration); swarm.Begin();
            int ai = 0;
            foreach (var a in sim.allies)
            {
                if (!a.Alive) continue;
                for (int i = 0; i < a.locks.Count; i++) swarm.Queue(a, a.locks[i], i, a.locks.Count, .3f + i * .08f + ai * .05f);
                ai++;
            }
            foreach (var t in supportTargets)        // C03 지원사격: 락온 한도와 별도 큐. 표적에 가장 가까운 생존 아군이 발사
            {
                var from = CombatSim.Nearest(t.transform.position, sim.allies); if (from != null) swarm.Queue(from, t, 0, 1, .5f);
            }
            GameEvents.Emit(SkyEvent.ExecuteStart);
            message = "실행 중…";
        }

        void OnExecuteFinished()
        {
            swarm.ForceResolve();
            var o = sim.Resolve(GoalMet, out var log);
            if (o == Outcome.Continue && operation.endless && sim.AllEnemiesDead) { NextWave(); log += $"웨이브 {stats.wave} 시작  "; }
            turn.Resolve(o);
            message = $"판정: {(log.Length > 0 ? log : "적 반격 없음")}";
            if (turn.Phase == Phase.Reward)
            {   // 턴 사이 보상은 없음(카드·기체강화는 작전 클리어 시). 다음 계획으로 복귀.
                sim.ClearPlans(); supportTargets.Clear(); input.ClearSelection();
                foreach (var cs in hand) cs.usedTurn = 0;
                turn.NextTurn();
            }
            else if (turn.Phase == Phase.Victory) FinishOperation(true);
            else if (turn.Phase == Phase.Defeat) FinishOperation(false);
        }

        void OnBossPhase(int ph)
        {
            foreach (var e in operation.enemies) if (e.phase == ph) sim.SpawnEnemy(e);   // 페이즈별 증원
            if (ph == 3 && operation.timeOfDayEnd != operation.timeOfDay) { ApplyTimeOfDay(operation.timeOfDayEnd); GameEvents.Emit(SkyEvent.BattleStart, default, (int)operation.timeOfDayEnd); }
            message = $"보스 페이즈 {ph}";
        }

        void OnUnitDied(Unit u)
        {
            if (flow != Flow.Battle || u.team != Team.Enemy) return;
            stats.kills++; stats.byKind[(int)u.kind]++;
            if (!stats.hadFirstKill) { stats.hadFirstKill = true; stats.firstKill = u.kind; }
            int pts = u.kind switch { EnemyKind.Drone => 100, EnemyKind.Fighter => 200, EnemyKind.Turret => 300, EnemyKind.Jammer => 300, EnemyKind.Frigate => 500, _ => 400 };
            stats.score += pts * stats.wave;
        }

        bool GoalMet()
        {
            var op = operation;
            switch (op.goal)
            {
                case GoalType.Annihilate: return sim.AllEnemiesDead;
                case GoalType.KillKind: return stats.byKind[(int)op.goalKind] >= op.goalCount;
                case GoalType.KillAny: return stats.kills >= op.goalCount;
                case GoalType.KillAllKind: foreach (var e in sim.enemies) if (e.Alive && e.kind == op.goalKind) return false; return true;
                case GoalType.BossBatteries: foreach (var e in sim.enemies) if (e.Alive && e.kind != EnemyKind.BossCore) return false; return true;   // 호위 제거 + 포대 파괴
                case GoalType.BossCore: foreach (var e in sim.enemies) if (e.Alive && e.kind == EnemyKind.BossCore) return false; return true;
                default: return false;
            }
        }

        bool EvalStar(StarCond s)
        {
            switch (s.type)
            {
                case StarType.Clear: case StarType.BatteriesDestroyed: return true;
                case StarType.NoDamage: return sim.DamageTaken == 0;
                case StarType.TurnsWithin: return turn.Turn <= s.n;
                case StarType.StackTimes: return stats.stackTurns >= s.n;
                case StarType.SpreadTargets: return stats.spread4;
                case StarType.NoFlare: return stats.flares == 0;
                case StarType.AllAlive: foreach (var a in sim.allies) if (!a.Alive) return false; return true;
                case StarType.CardsAtMost: return stats.cardsUsed <= s.n;
                case StarType.KillKindFirst: return stats.hadFirstKill && stats.firstKill == s.kind;
                default: return false;   // Manual: 미구현 조건(TODO) — 별 미지급
            }
        }

        /// <summary>챌린지: 웨이브 증가. TODO 가안 곡선(웨이브당 +2기, 종류 점증).</summary>
        void NextWave()
        {
            stats.wave++; int n = 3 + stats.wave * 2; var rng = new System.Random(stats.wave * 7919);
            var kinds = new List<EnemyKind> { EnemyKind.Drone };
            if (stats.wave >= 2) kinds.Add(EnemyKind.Fighter); if (stats.wave >= 3) kinds.Add(EnemyKind.Turret);
            if (stats.wave >= 4) kinds.Add(EnemyKind.Jammer); if (stats.wave >= 5) kinds.Add(EnemyKind.Frigate);
            for (int i = 0; i < n; i++)
            {
                var k = kinds[rng.Next(kinds.Count)];
                float y = k == EnemyKind.Frigate ? .05f : k == EnemyKind.Turret ? .08f : .2f + (float)rng.NextDouble() * .25f;
                sim.SpawnEnemy(new EnemySpawn { kind = k, position = new Vector3(.05f + (float)rng.NextDouble() * .75f, y, -.7f + (float)rng.NextDouble() * 1.4f) });
            }
            foreach (var a in sim.allies) if (a.Alive) a.Heal(a.maxHp * .25f);
            stats.score += 500 * stats.wave;
        }

        void OnGUI() { if (!vrMode) Hud.Draw(this); }
    }
}
