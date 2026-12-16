using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>전투시뮬: 이동·적AI·피격 판정. 렌더/입력/미사일 연출을 모른다.</summary>
    public class CombatSim
    {
        public readonly List<Unit> allies = new(), enemies = new();
        public Bounds arena = new(new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.6f, 1.8f));
        Transform root;

        public bool AllEnemiesDead { get { foreach (var e in enemies) if (e.Alive) return false; return true; } }
        public bool AllAlliesDead { get { foreach (var a in allies) if (a.Alive) return false; return true; } }
        public Vector3 Clamp(Vector3 p) { var c = arena.ClosestPoint(p); c.y = p.y; return c; }

        public void Load(OperationData op, Transform parent)
        {
            root = parent;
            foreach (var a in op.allies)
            {
                var u = Spawn(Team.Ally, a.label, a.position, Color.Lerp(new Color(.3f, .6f, 1f), Color.white, .2f), .05f);
                u.maxHp = u.hp = a.hp; u.lockJet = a.lockJet; u.lockHover = a.lockHover; u.jetRange = a.jetRange; u.hoverRange = a.hoverRange;
                u.pickRadius = .06f; u.SetForm(a.form); allies.Add(u);
            }
            foreach (var e in op.enemies)
            {
                var st = OperationData.StatsOf(e.kind);
                var u = Spawn(Team.Enemy, e.kind.ToString(), e.position, st.color, st.scale, e.kind == EnemyKind.Fortress);
                u.maxHp = u.hp = st.hp; u.speed = st.speed; u.attackRange = st.range; u.damage = st.damage;
                u.pickRadius = Mathf.Max(.05f, st.scale * .7f);
                enemies.Add(u);
            }
        }

        Unit Spawn(Team t, string label, Vector3 pos, Color col, float scale, bool boss = false)
        {
            var go = new GameObject(); go.transform.SetParent(root, false); go.transform.position = pos;
            var u = go.AddComponent<Unit>(); u.team = t; u.label = label;
            u.pickRadius = Mathf.Max(.05f, scale * .7f); u.Build(col, scale, boss); return u;
        }

        public void ClearPlans() { foreach (var a in allies) a.ClearPlan(); }

        /// <summary>실행 시작: 이동 시작/끝점 확정. 적은 가장 가까운 아군을 향해 접근.</summary>
        public void BeginExecute(float seconds)
        {
            foreach (var a in allies)
            {
                a.execStart = a.transform.position; a.execEnd = a.Alive && a.hasPath ? a.pathEnd : a.execStart;
                foreach (var l in a.locks.ToArray()) if (l == null || !l.Alive) a.locks.Remove(l);
            }
            foreach (var e in enemies)
            {
                e.execStart = e.transform.position; e.execEnd = e.execStart; if (!e.Alive) continue;
                var tgt = Nearest(e.execStart, allies); if (tgt == null) continue;
                Vector3 d = tgt.transform.position - e.execStart; d.y = 0; float dist = d.magnitude;
                float move = Mathf.Clamp(dist - e.attackRange * .8f, 0f, e.speed * seconds);
                e.execEnd = e.execStart + d.normalized * move;
            }
        }

        public void Tick(float t01)
        {
            float s = t01 * t01 * (3f - 2f * t01);
            foreach (var a in allies) Move(a, s);
            foreach (var e in enemies) Move(e, s);
        }

        void Move(Unit u, float s)
        {
            if (!u.Alive) { if (u.gameObject.activeSelf) u.gameObject.SetActive(false); return; }
            Vector3 p = Vector3.Lerp(u.execStart, u.execEnd, s); Vector3 d = u.execEnd - u.execStart; d.y = 0;
            u.transform.position = p; if (d.sqrMagnitude > 1e-6f) u.transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>판정: 적 반격(사거리 안 최근접 아군 피격). 미사일 피격은 MissileSwarm이 즉시 처리.</summary>
        public Outcome Resolve(out string log)
        {
            log = "";
            foreach (var u in allies) if (!u.Alive) u.gameObject.SetActive(false);
            foreach (var e in enemies)
            {
                if (!e.Alive) { e.gameObject.SetActive(false); continue; }
                var t = Nearest(e.transform.position, allies);
                if (t != null && Vector3.Distance(t.transform.position, e.transform.position) <= e.attackRange)
                { t.TakeDamage(e.damage); log += $"{e.label}→{t.label} -{e.damage}  "; }
            }
            foreach (var u in allies) if (!u.Alive) u.gameObject.SetActive(false);
            if (AllEnemiesDead) return Outcome.Victory;
            if (AllAlliesDead) return Outcome.Defeat;
            return Outcome.Continue;
        }

        public static Unit Nearest(Vector3 p, List<Unit> list)
        {
            Unit best = null; float bd = float.MaxValue;
            foreach (var u in list) { if (!u.Alive) continue; float d = (u.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = u; } }
            return best;
        }
    }
}
