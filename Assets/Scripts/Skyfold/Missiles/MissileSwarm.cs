using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>미사일 군집: 부채꼴 발사 → 곡선 추적(회전율 증가 = 비례항법 근사) → 표적. 풀링(동시 48) + 트레일 재사용.</summary>
    public class MissileSwarm : MonoBehaviour
    {
        public const int Cap = 48;
        public float damage = 1f, hitRadius = 0.04f, boostTime = 0.4f;
        public float speedStart = 0.9f, speedEnd = 2.4f, fanDegrees = 55f, fanPitch = 35f;
        public int ActiveCount { get; private set; }
        public bool Busy => pending.Count > 0 || ActiveCount > 0;

        class M { public Transform tr; public TrailRenderer trail; public bool on; public Unit target, from; public Vector3 dir, fanDir; public float age, speed; }
        struct Pending { public float t; public Unit from, target; public int idx, count; }

        readonly M[] pool = new M[Cap]; readonly List<Pending> pending = new(); float clock;

        void Awake()
        {
            var mat = Vis.LineMat();
            for (int i = 0; i < Cap; i++)
            {
                var m = new M(); var go = NewBody();
                go.gameObject.name = "Missile"; m.tr = go; m.trail = go.gameObject.AddComponent<TrailRenderer>();
                m.trail.time = .6f; m.trail.widthMultiplier = .012f; m.trail.material = mat; m.trail.startColor = new Color(1f, .8f, .4f, 1f); m.trail.endColor = new Color(1f, .4f, .2f, 0f);
                m.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.gameObject.SetActive(false); pool[i] = m;
            }
        }

        /// <summary>미사일 비주얼: 슬롯 프리팹이 있으면 사용, 없으면 구체.</summary>
        Transform NewBody()
        {
            var slot = Game.Current != null && Game.Current.visuals != null ? Game.Current.visuals.missile : null;
            if (slot == null) return Vis.Prim(PrimitiveType.Sphere, transform, new Color(1f, .9f, .5f), Vector3.zero, Vector3.one * .015f);
            var root = new GameObject("Missile").transform; root.SetParent(transform, false);
            var inst = Instantiate(slot, root); foreach (var c in inst.GetComponentsInChildren<Collider>()) Destroy(c);
            var rs = inst.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); float sz = Mathf.Max(b.size.x, b.size.y, b.size.z); if (sz > 1e-5f) inst.transform.localScale = Vector3.one * (0.03f / sz); }
            return root;
        }

        public void Begin() { clock = 0; pending.Clear(); foreach (var m in pool) Release(m); }

        public void Queue(Unit from, Unit target, int idx, int count, float delay)
            => pending.Add(new Pending { t = clock + delay, from = from, target = target, idx = idx, count = count });

        void Update()
        {
            if (!Busy) return;
            clock += Time.deltaTime;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i]; if (p.t > clock) continue;
                if (p.from == null || !p.from.Alive) { pending.RemoveAt(i); continue; }  // 격추된 기체는 발사 취소
                var m = Free(); if (m == null) continue;                                   // 풀 소진 → 다음 프레임에 재시도(48 상한)
                Launch(m, p); pending.RemoveAt(i);
            }
            foreach (var m in pool) if (m.on) Step(m, Time.deltaTime);
        }

        M Free() { foreach (var m in pool) if (!m.on) return m; return null; }

        void Launch(M m, Pending p)
        {
            Vector3 fwd = p.from.transform.forward; fwd.y = 0; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
            float k = p.count <= 1 ? 0f : (p.idx - (p.count - 1) * .5f) / ((p.count - 1) * .5f);   // -1..1
            Vector3 d = Quaternion.AngleAxis(k * fanDegrees, Vector3.up) * fwd;
            d = Quaternion.AngleAxis(-fanPitch, Vector3.Cross(Vector3.up, d)) * d;
            m.fanDir = d; m.dir = d; m.age = 0; m.speed = speedStart; m.target = p.target; m.from = p.from;
            m.tr.position = p.from.transform.position + Vector3.up * .02f;
            m.tr.gameObject.SetActive(true); m.trail.Clear(); m.on = true; ActiveCount++;
            GameEvents.Emit(SkyEvent.MissileLaunch, m.tr.position);
        }

        void Step(M m, float dt)
        {
            m.age += dt; m.speed = Mathf.Lerp(speedStart, speedEnd, m.age / 1.2f);
            if (m.target == null || !m.target.Alive) m.target = LivingNearest(m.tr.position);
            if (m.target == null) { Release(m); return; }
            if (m.age > boostTime)
            {
                Vector3 want = (m.target.transform.position - m.tr.position).normalized;
                float turn = Mathf.Lerp(90f, 540f, (m.age - boostTime) / 0.8f) * dt;           // 시간이 갈수록 급선회 → 부드러운 곡선 후 정밀 추적
                m.dir = Vector3.RotateTowards(m.dir, want, turn * Mathf.Deg2Rad, 0f);
            }
            m.tr.position += m.dir * (m.speed * dt);
            if ((m.target.transform.position - m.tr.position).sqrMagnitude <= hitRadius * hitRadius + m.target.pickRadius * .1f) Hit(m);
        }

        Unit LivingNearest(Vector3 p) { var g = Game.Current; return g == null ? null : CombatSim.Nearest(p, g.sim.enemies); }
        void Hit(M m) { GameEvents.Emit(SkyEvent.MissileHit, m.target.transform.position); m.target.TakeDamage(Dmg(m.target)); Release(m); }
        float Dmg(Unit t) { var g = Game.Current; return g != null && g.sim != null ? g.sim.DamageAgainst(t, damage) : damage; }
        void Release(M m) { if (m.on) ActiveCount--; m.on = false; m.target = null; if (m.tr) m.tr.gameObject.SetActive(false); }

        /// <summary>실행 시간 종료 시 남은 미사일 강제 명중(판정 단계에서 결과 확정).</summary>
        public void ForceResolve()
        {
            foreach (var p in pending) if (p.target != null && p.target.Alive && p.from != null && p.from.Alive) { GameEvents.Emit(SkyEvent.MissileHit, p.target.transform.position); p.target.TakeDamage(Dmg(p.target)); }
            pending.Clear();
            foreach (var m in pool) if (m.on) { if (m.target != null && m.target.Alive) { GameEvents.Emit(SkyEvent.MissileHit, m.target.transform.position); m.target.TakeDamage(Dmg(m.target)); } Release(m); }
        }
    }
}
