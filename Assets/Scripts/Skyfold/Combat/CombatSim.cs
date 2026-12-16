using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>전투시뮬: 이동·적AI·피격 판정·카드 상태(플레어/재밍/약점). 렌더/입력/미사일 연출을 모른다.</summary>
    public class CombatSim
    {
        public readonly List<Unit> allies = new(), enemies = new();
        public Bounds arena = new(new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.6f, 1.8f));
        public bool WeakAim;                 // C06: 이번 턴 약점/대형 표적 피해 x2
        public int DamageTaken;              // 아군 누적 피격(무피해 별 조건)
        public int BossPhase { get; private set; } = 1;
        public bool HasBoss { get; private set; }
        public float jamRadius = 0.45f;      // E5 교란 반경
        public event Action<int> BossPhaseChanged;
        Transform root; VisualSlots vis;

        public bool AllEnemiesDead { get { foreach (var e in enemies) if (e.Alive) return false; return true; } }
        public bool AllAlliesDead { get { foreach (var a in allies) if (a.Alive) return false; return true; } }
        public Vector3 Clamp(Vector3 p) { var c = arena.ClosestPoint(p); c.y = p.y; return c; }

        public void Load(OperationData op, Transform parent, VisualSlots v)
        {
            root = parent; vis = v; HasBoss = op.bossPhases > 0;
            foreach (var a in op.allies)
            {
                var u = Spawn(Team.Ally, a.label, EnemyKind.Drone, a.position, Color.Lerp(new Color(.3f, .6f, 1f), Color.white, .2f), .05f, false, v?.For(Team.Ally, default, a.form));
                float hp = a.hp * (1f + Campaign.HpMul);
                u.maxHp = u.hp = hp;
                u.lockJet = a.lockJet + Campaign.LockAll + Campaign.LockJet; u.lockHover = a.lockHover + Campaign.LockAll + Campaign.LockHover;
                u.jetRange = a.jetRange * (1f + Campaign.JetSpeed); u.hoverRange = a.hoverRange; u.rangeMul = 1f + Campaign.PathLen;
                u.SetForm(a.form); allies.Add(u);
            }
            foreach (var e in op.enemies) if (e.phase <= 1) SpawnEnemy(e);
        }

        public Unit SpawnEnemy(EnemySpawn e)
        {
            var st = OperationData.StatsOf(e.kind);
            var u = Spawn(Team.Enemy, e.kind.ToString(), e.kind, e.position, st.color, st.scale, e.kind == EnemyKind.BossCore, vis?.For(Team.Enemy, e.kind, Form.Jet), st);
            u.maxHp = u.hp = st.hp; u.speed = st.speed; u.attackRange = st.range; u.damage = st.damage; u.shots = st.shots; u.large = st.large; u.weakSpot = st.weak;
            enemies.Add(u); return u;
        }

        Unit Spawn(Team t, string label, EnemyKind k, Vector3 pos, Color col, float scale, bool boss, GameObject prefab, OperationData.EnemyStats st = default)
        {
            var go = new GameObject(); go.transform.SetParent(root, false); go.transform.position = pos;
            var u = go.AddComponent<Unit>(); u.team = t; u.label = label; u.kind = k; u.prefab = prefab;
            u.pickRadius = Mathf.Max(.05f, scale * .7f); u.shots = st.shots; u.Build(col, scale, boss); return u;
        }

        /// <summary>교란기(E5) 근처 아군 락온 한도 -1(중첩 없음).</summary>
        public int JamPenalty(Unit ally)
        {
            foreach (var e in enemies) if (e.Alive && e.kind == EnemyKind.Jammer && (e.transform.position - ally.transform.position).sqrMagnitude <= jamRadius * jamRadius) return 1;
            return 0;
        }

        /// <summary>미사일 1발의 실제 피해: 약점조준(C06) x2, 보스 코어는 포대가 남은 동안 방어(x0.5, 가안).</summary>
        public float DamageAgainst(Unit t, float baseDmg)
        {
            float d = baseDmg;
            if (WeakAim && (t.weakSpot || t.large)) d *= 2f;
            if (t.kind == EnemyKind.BossCore && BossPhase < 3) d *= 0.5f;
            return d;
        }

        public void ClearPlans() { foreach (var a in allies) a.ClearPlan(); WeakAim = false; }

        /// <summary>실행 시작: 이동 경로 확정. 적은 가장 가까운 아군을 향해 접근(포대·대공포는 고정).</summary>
        public void BeginExecute(float seconds)
        {
            foreach (var a in allies)
            {
                a.BeginExecute();
                foreach (var l in a.locks.ToArray()) if (l == null || !l.Alive) a.locks.Remove(l);
                while (a.locks.Count > a.LockCap) a.locks.RemoveAt(a.locks.Count - 1);   // 교란기 등으로 한도가 줄었을 때
            }
            foreach (var e in enemies)
            {
                e.BeginExecute(); if (!e.Alive || e.speed <= 0f) continue;
                var tgt = Nearest(e.transform.position, allies); if (tgt == null) continue;
                Vector3 s = e.transform.position, d = tgt.transform.position - s; d.y = 0; float dist = d.magnitude;
                float move = Mathf.Clamp(dist - e.attackRange * .8f, 0f, e.speed * seconds);
                e.SetExecEnd(s + d.normalized * move);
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
            Vector3 p = u.Sample(s), p2 = u.Sample(Mathf.Min(1f, s + .03f)), d = p2 - p; d.y = 0;
            u.transform.position = p; if (d.sqrMagnitude > 1e-7f) u.transform.rotation = Quaternion.LookRotation(d);
        }

        /// <summary>판정: 적 미사일(플레어가 있으면 1발씩 무효) → 재밍 차감 → 보스 페이즈 → 목표 판정.</summary>
        public Outcome Resolve(Func<bool> goalMet, out string log)
        {
            log = "";
            foreach (var e in enemies)
            {
                if (!e.Alive) { e.gameObject.SetActive(false); continue; }
                int shots = e.kind == EnemyKind.BossCore ? (BossPhase >= 3 ? e.shots : 0) : e.shots;
                if (e.jamTurns > 0) { e.jamTurns--; if (shots > 0) log += $"{e.label} 재밍 봉쇄  "; continue; }
                if (shots <= 0) continue;
                var t = Nearest(e.transform.position, allies);
                if (t == null || Vector3.Distance(t.transform.position, e.transform.position) > e.attackRange) continue;
                for (int i = 0; i < shots; i++)
                {
                    GameEvents.Emit(SkyEvent.EnemyMissileWarn, e.transform.position);
                    if (t.flares > 0) { t.flares--; log += $"{e.label}→{t.label} 플레어 회피  "; GameEvents.Emit(SkyEvent.CardUseFlare, t.transform.position); }
                    else { t.TakeDamage(e.damage); DamageTaken++; log += $"{e.label}→{t.label} -{e.damage}  "; }
                    if (!t.Alive) break;
                }
            }
            foreach (var u in allies) { u.flares = 0; if (!u.Alive) u.gameObject.SetActive(false); }
            foreach (var e in enemies) if (!e.Alive) e.gameObject.SetActive(false);
            if (HasBoss)
            {
                int dead = 0; foreach (var e in enemies) if (e.kind == EnemyKind.BossBattery && !e.Alive) dead++;
                int ph = Mathf.Clamp(1 + dead, 1, 3);
                if (ph > BossPhase) { BossPhase = ph; BossPhaseChanged?.Invoke(ph); }
            }
            if (goalMet()) return Outcome.Victory;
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
