using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>QA/검증용 자동 플레이: 게임 API(락온·카드·출격)만 써서 작전을 끝까지 돌린다. HUD '오토플레이' 또는 SkyfoldAutoPlay.Begin(game, "OP01").
    /// passive=true면 아무것도 계획하지 않아 패배(턴 제한) 흐름을 검증한다.</summary>
    public class SkyfoldAutoPlay : MonoBehaviour
    {
        public static SkyfoldAutoPlay Instance;
        public static string Report = "";
        public bool passive; public float speed = 6f; string onlyId; float wait; int guard;

        /// <param name="opId">null이면 해금된 작전을 순서대로 전부(챌린지 제외), 지정하면 그 작전 하나.</param>
        public static SkyfoldAutoPlay Begin(Game g, string opId, bool passive = false, bool debugAllCards = false)
        {
            if (Instance != null) Destroy(Instance);
            var a = g.gameObject.AddComponent<SkyfoldAutoPlay>(); Instance = a; a.onlyId = opId; a.passive = passive; Report = "";
            g.debugAllCards = debugAllCards; Time.timeScale = a.speed; return a;
        }
        public void Stop() { Time.timeScale = 1f; Instance = null; Destroy(this); }

        void Update()
        {
            var g = Game.Current; if (g == null) return;
            if ((wait -= Time.unscaledDeltaTime) > 0) return;
            if (++guard > 20000) { Log("guard 초과 — 중단"); Stop(); return; }
            switch (g.flow)
            {
                case Flow.Menu:
                    var op = Pick(g); if (op == null) { Log("완료: 더 진행할 작전 없음"); Stop(); return; }
                    g.StartOperation(op); break;
                case Flow.Battle:
                    if (g.turn.Phase == Phase.Plan) { if (!passive) Plan(g); g.RequestExecute(); wait = .05f; }
                    break;
                case Flow.Result:
                    var r = g.result;
                    Log($"{g.operation.id} {(r.victory ? "승리" : "패배")} 턴={g.turn.Turn} 별={r.stars}/{r.starOk.Length} 카드사용={g.stats.cardsUsed} 거부={g.stats.lockRejects} | {r.reward}");
                    if (onlyId != null) { Stop(); return; }
                    if (!r.victory) { Log("패배로 중단"); Stop(); return; }
                    g.ShowMenu(); break;
            }
        }

        OperationData Pick(Game g)
        {
            foreach (var o in g.catalog.operations)
            {
                if (onlyId != null) { if (o.id == onlyId) return o; continue; }
                if (o.endless) continue;
                if (Campaign.IsUnlocked(o) && !Campaign.IsCleared(o.id)) return o;
            }
            return null;
        }

        void Log(string s) { Report += s + "\n"; Debug.Log("[AutoPlay] " + s); }

        void Plan(Game g)
        {
            var sim = g.sim; var allies = sim.allies.FindAll(a => a.Alive); var foes = sim.enemies.FindAll(e => e.Alive);
            if (allies.Count == 0 || foes.Count == 0) return;
            // 1) 카드: 가용한 것만, 효과별 단순 규칙
            foreach (var cs in g.hand)
            {
                for (int k = 0; k < 3 && cs.CanUse; k++)
                {
                    bool ok = false;
                    switch (cs.data.effect)
                    {
                        case CardEffect.Flare: { var shooters = foes.FindAll(e => e.shots > 0); if (shooters.Count > 0) ok = g.ApplyCard(cs, allies[k % allies.Count], null); break; }
                        case CardEffect.Detour: ok = g.ApplyCard(cs, allies[0], null); if (ok) { allies[0].BeginStroke(); allies[0].SetPath(allies[0].transform.position + new Vector3(.1f, 0, 0)); allies[0].BeginStroke(); allies[0].SetPath(allies[0].transform.position + new Vector3(.1f, 0, .1f)); } break;
                        case CardEffect.Support: ok = g.ApplyCard(cs, null, Strongest(foes)); break;
                        case CardEffect.Overcharge: ok = g.ApplyCard(cs, allies[0], null); break;
                        case CardEffect.Jam: { var s = foes.FindAll(e => e.shots > 0 && e.jamTurns == 0); if (s.Count > 0) ok = g.ApplyCard(cs, null, s[0]); break; }
                        case CardEffect.WeakAim: if (foes.Exists(e => e.large || e.weakSpot)) ok = g.ApplyCard(cs, null, null); break;
                        case CardEffect.Repair: { var hurt = allies.Find(a => a.hp <= a.maxHp * .5f); if (hurt != null) ok = g.ApplyCard(cs, hurt, null); break; }
                        case CardEffect.Boost: { var jet = allies.Find(a => a.form == Form.Jet); if (jet != null) ok = g.ApplyCard(cs, jet, null); break; }
                    }
                    if (!ok) break;
                }
            }
            // 2) 호버로 한도 최대화 → 락온: 교란기 우선, 그 다음 약한 적부터 필요 피해만큼
            foreach (var a in allies) g.SetForm(a, Form.Hover);
            var need = new Dictionary<Unit, float>();
            foreach (var e in foes) need[e] = e.hp;
            foes.Sort((x, y) => Prio(x).CompareTo(Prio(y)));
            foreach (var a in allies)
            {
                while (a.locks.Count < a.LockCap)
                {
                    Unit t = foes.Find(e => need[e] > 0f) ?? foes[0];
                    float dmg = sim.DamageAgainst(t, 1f); need[t] -= dmg;
                    if (!g.TryLock(a, t)) break;
                    if (!foes.Exists(e => need[e] > 0f)) break;
                }
            }
        }

        static float Prio(Unit e) => (e.kind == EnemyKind.Jammer ? -100f : 0f) + e.hp;
        static Unit Strongest(List<Unit> l) { Unit b = null; foreach (var e in l) if (b == null || e.hp > b.hp) b = e; return b; }
    }

}
