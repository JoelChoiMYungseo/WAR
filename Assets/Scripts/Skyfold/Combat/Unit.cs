using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    public enum Team { Ally, Enemy }

    public class Unit : MonoBehaviour
    {
        public static readonly Color RingSelect = new(0.2f, 0.9f, 1f), RingHover = new(1f, 0.9f, 0.2f);
        public static event Action<Unit> Died;

        public Team team; public string label; public EnemyKind kind;
        public float maxHp = 5, hp = 5;
        public Form form = Form.Jet;
        public int lockJet = 2, lockHover = 6;
        public float jetRange = 1f, hoverRange = 0.12f, rangeMul = 1f;
        public float speed, attackRange, damage; public int shots;   // 적
        public bool large, weakSpot;                                   // 약점조준(C06) 대상
        public float pickRadius = 0.06f;
        public GameObject prefab;                                      // 비주얼 슬롯(없으면 프리미티브)

        // 이번 턴 임시 효과(카드). ClearPlan에서 초기화
        public int turnLockBonus, turnWaypointBonus, flares, jamTurns; public float turnBoost;

        public readonly List<Unit> locks = new();           // 예약된 미사일(표적 중복 = 다발)
        public readonly List<Vector3> way = new();          // 경로 경유점(마지막 = 끝점)
        public bool hasPath => way.Count > 0;
        public Vector3 pathEnd => way.Count > 0 ? way[way.Count - 1] : transform.position;
        readonly List<Vector3> execPts = new(); bool stroke;

        public bool Alive => hp > 0f;
        /// <summary>락온 한도. E5(교란기) 근처면 -1. 한도 초과 핀치는 TryAddLock이 거부한다(예약 안 늘림).</summary>
        public int LockCap
        {
            get
            {
                int b = (form == Form.Jet ? lockJet : lockHover) + turnLockBonus;
                var g = Game.Current; if (team == Team.Ally && g != null && g.sim != null) b -= g.sim.JamPenalty(this);
                return Mathf.Max(1, b);
            }
        }
        public float Range => (form == Form.Jet ? jetRange * (1f + turnBoost) : hoverRange) * rangeMul;
        public int MaxWaypoints => 1 + turnWaypointBonus;

        Renderer[] rends; Color[] baseCols; float flash; bool usePrefab;
        Transform ring; Renderer ringRend; LineRenderer pathLine, threatLine; readonly List<LineRenderer> lockLines = new();
        Material lineMat;

        public bool TryAddLock(Unit t) { if (locks.Count >= LockCap) return false; locks.Add(t); return true; }
        public bool RemoveLock(Unit t) { int i = locks.LastIndexOf(t); if (i < 0) return false; locks.RemoveAt(i); return true; }

        public void SetForm(Form f)
        {
            form = f;
            while (locks.Count > LockCap) locks.RemoveAt(locks.Count - 1);
            ClipPath();
            if (!usePrefab) transform.localScale = new Vector3(1f, f == Form.Hover ? 1.6f : 1f, 1f); // 임시 시각 구분(프리팹이면 생략)
        }

        /// <summary>새 경로 스트로크 시작(핀치 다운). 경유점 여유가 있으면 이어 붙이고, 아니면 새로 그린다(C02 우회기동).</summary>
        public void BeginStroke() { stroke = true; }

        public void SetPath(Vector3 p)
        {
            p.y = transform.position.y;
            if (stroke) { stroke = false; if (!(way.Count > 0 && way.Count < MaxWaypoints)) way.Clear(); way.Add(p); }
            else if (way.Count == 0) way.Add(p);
            else way[way.Count - 1] = p;
            ClipPath();
        }

        /// <summary>총 경로 길이가 Range를 넘지 않게 각 구간을 순서대로 자른다.</summary>
        void ClipPath()
        {
            Vector3 prev = transform.position; float remain = Range;
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 d = way[i] - prev; d.y = 0; float m = d.magnitude;
                if (m > remain) { d = m > 1e-6f ? d / m * remain : Vector3.zero; m = remain; }
                way[i] = prev + d; remain -= m; prev = way[i];
            }
            while (way.Count > 0 && (way[way.Count - 1] - (way.Count > 1 ? way[way.Count - 2] : transform.position)).sqrMagnitude < 1e-8f) way.RemoveAt(way.Count - 1);
        }

        public void ClearPlan()
        {
            locks.Clear(); way.Clear(); stroke = false;
            turnLockBonus = 0; turnWaypointBonus = 0; turnBoost = 0; flares = 0;
        }

        public void BeginExecute()
        {
            execPts.Clear(); execPts.Add(transform.position);
            if (team == Team.Ally && Alive) foreach (var w in way) execPts.Add(w);
        }
        public void SetExecEnd(Vector3 e) { execPts.Clear(); execPts.Add(transform.position); execPts.Add(e); }

        public Vector3 Sample(float s)
        {
            if (execPts.Count < 2) return execPts.Count == 1 ? execPts[0] : transform.position;
            float total = 0; for (int i = 1; i < execPts.Count; i++) total += Vector3.Distance(execPts[i - 1], execPts[i]);
            if (total < 1e-6f) return execPts[0];
            float d = Mathf.Clamp01(s) * total;
            for (int i = 1; i < execPts.Count; i++)
            {
                float seg = Vector3.Distance(execPts[i - 1], execPts[i]);
                if (d <= seg || i == execPts.Count - 1) return Vector3.Lerp(execPts[i - 1], execPts[i], seg < 1e-6f ? 1f : Mathf.Clamp01(d / seg));
                d -= seg;
            }
            return execPts[execPts.Count - 1];
        }

        public void TakeDamage(float d)
        {
            if (!Alive) return;
            hp -= d; flash = 0.15f;
            if (!Alive)
            {
                var pos = transform.position;
                if (team == Team.Enemy)
                {
                    GameEvents.Emit(large ? SkyEvent.ExplosionLarge : SkyEvent.ExplosionSmall, pos);
                    GameEvents.Emit(kind == EnemyKind.BossCore ? SkyEvent.BossDown : SkyEvent.EnemyDown, pos);
                }
                else GameEvents.Emit(SkyEvent.ExplosionSmall, pos);
                Died?.Invoke(this);
            }
        }
        public void Heal(float d) { hp = Mathf.Min(maxHp, hp + d); }

        public void Build(Color col, float scale, bool isBoss = false)
        {
            gameObject.name = $"{team}_{label}";
            usePrefab = prefab != null;
            if (usePrefab) BuildPrefab(scale);
            else
            {
                Vis.Prim(PrimitiveType.Cube, transform, col, Vector3.zero, team == Team.Ally ? new Vector3(.05f, .012f, .08f) : Vector3.one * scale);
                if (team == Team.Ally) Vis.Prim(PrimitiveType.Cube, transform, col * 0.8f, Vector3.zero, new Vector3(.12f, .004f, .03f));
                if (isBoss) Vis.Prim(PrimitiveType.Cube, transform, col * 1.4f, Vector3.up * scale * .6f, new Vector3(scale * 1.6f, scale * .4f, scale * .6f));
            }
            ring = Vis.Prim(PrimitiveType.Cylinder, transform, Color.white, new Vector3(0, -.01f, 0), new Vector3(pickRadius * 2.2f, .001f, pickRadius * 2.2f));
            ringRend = ring.GetComponent<Renderer>(); ring.gameObject.SetActive(false);
            rends = GetComponentsInChildren<Renderer>(); baseCols = new Color[rends.Length];
            for (int i = 0; i < rends.Length; i++) baseCols[i] = usePrefab ? Color.white : Vis.GetColor(rends[i]);
            lineMat = Vis.LineMat();
            if (team == Team.Ally) pathLine = MakeLine(new Color(.3f, 1f, .5f));
            else if (shots > 0) { threatLine = MakeLine(new Color(1f, .15f, .15f, .7f)); threatLine.widthMultiplier = 0.004f; }
        }

        /// <summary>프리팹을 자식으로 붙이고 최대 변 길이를 목표 크기로 맞춘다(FBX 스케일 불문).</summary>
        void BuildPrefab(float scale)
        {
            var inst = Instantiate(prefab, transform); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Destroy(c);
            var rs = inst.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z); float target = team == Team.Ally ? 0.12f : scale * 1.6f;
            if (size > 1e-5f) inst.transform.localScale = Vector3.one * (target / size);
            var b2 = rs[0].bounds; foreach (var r in rs) b2.Encapsulate(r.bounds);
            inst.transform.position += transform.position - b2.center;
        }

        public void SetRing(Color? c)
        {
            if (ring == null) return;
            ring.gameObject.SetActive(c.HasValue);
            if (c.HasValue) Vis.SetColor(ringRend, c.Value);
        }

        LineRenderer MakeLine(Color c)
        {
            var go = new GameObject("line"); go.transform.SetParent(transform.parent, false);
            var lr = go.AddComponent<LineRenderer>(); lr.useWorldSpace = true; lr.positionCount = 2;
            lr.widthMultiplier = 0.006f; lr.material = lineMat; lr.startColor = lr.endColor = c; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return lr;
        }

        void LateUpdate()
        {
            if (flash > 0f && !usePrefab)
            {
                flash -= Time.deltaTime;
                for (int i = 0; i < rends.Length; i++) if (rends[i] != ringRend) Vis.SetColor(rends[i], flash > 0 ? Color.white : baseCols[i]);
            }
            var g = Game.Current; bool plan = g != null && g.PlanVisible;
            if (team == Team.Enemy)
            {   // 계획 단계 적 위협선: 적 미사일이 노릴 가장 가까운 아군(이번 실행 동안 접근 가능 거리 포함)
                if (threatLine == null) return;
                Unit t = null; bool show = plan && Alive && jamTurns <= 0 && g.sim != null && (t = CombatSim.Nearest(transform.position, g.sim.allies)) != null
                    && Vector3.Distance(t.transform.position, transform.position) <= attackRange + speed * g.operation.executeSeconds;
                threatLine.enabled = show;
                if (show) { threatLine.SetPosition(0, transform.position); threatLine.SetPosition(1, t.transform.position); }
                return;
            }
            bool showPath = Alive && hasPath && plan;
            pathLine.enabled = showPath;
            if (showPath)
            {
                pathLine.positionCount = way.Count + 1; pathLine.SetPosition(0, transform.position);
                for (int i = 0; i < way.Count; i++) pathLine.SetPosition(i + 1, way[i]);
            }
            int n = Alive && plan ? locks.Count : 0;
            while (lockLines.Count < n) lockLines.Add(MakeLine(new Color(1f, .3f, .2f)));
            for (int i = 0; i < lockLines.Count; i++)
            {
                bool on = i < n && locks[i] != null && locks[i].Alive; lockLines[i].enabled = on;
                if (on)
                {
                    Vector3 off = Vector3.up * 0.004f * i;   // 같은 적 중복 찜은 선을 살짝 어긋나게 해 개수가 보이도록
                    lockLines[i].SetPosition(0, transform.position + off); lockLines[i].SetPosition(1, locks[i].transform.position + off);
                }
            }
        }

        void OnDestroy() { foreach (var l in lockLines) if (l) Destroy(l.gameObject); if (pathLine) Destroy(pathLine.gameObject); if (threatLine) Destroy(threatLine.gameObject); }
    }
}
