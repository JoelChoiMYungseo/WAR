using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>최소 UI(OnGUI): 작전 선택 / 전투 HUD + 카드 바 / 결과·보상. 720p 기준 좌표를 화면 높이에 맞춰 스케일.</summary>
    public static class Hud
    {
        static readonly List<Rect> blockers = new(); static float scale = 1f;
        static GUIStyle big, small, wrap;

        public static bool Blocks(Vector2 mouse)
        {
            Vector2 g = new(mouse.x / scale, (Screen.height - mouse.y) / scale);
            foreach (var r in blockers) if (r.Contains(g)) return true;
            return false;
        }

        static bool Btn(Rect r, string t) { blockers.Add(r); return GUI.Button(r, t); }
        static void Box(Rect r, string t = "") { blockers.Add(r); GUI.Box(r, t); }

        public static void Draw(Game g)
        {
            if (g.turn == null) return;
            scale = Screen.height / 720f; blockers.Clear();
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            big ??= new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 13 };
            wrap ??= new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            if (g.flow == Flow.Menu) DrawMenu(g); else if (g.flow == Flow.Battle) DrawBattle(g); else DrawResult(g);
            GUI.matrix = Matrix4x4.identity;
        }

        static void DrawMenu(Game g)
        {
            float w = Screen.width / scale;
            Box(new Rect(w / 2 - 330, 30, 660, 640));
            GUI.Label(new Rect(w / 2 - 310, 40, 600, 36), "SKYFOLD — 작전 선택", big);
            var ops = g.catalog != null ? g.catalog.operations : null;
            if (ops == null) { GUI.Label(new Rect(w / 2 - 310, 90, 600, 24), "OperationCatalog 없음 — 메뉴 Skyfold/Import Data 실행", small); return; }
            for (int i = 0; i < ops.Count; i++)
            {
                var o = ops[i]; bool open = Campaign.IsUnlocked(o); int st = Campaign.Stars(o.id);
                var r = new Rect(w / 2 - 310, 84 + i * 44, 620, 40);
                GUI.enabled = open;
                string stars = Campaign.IsCleared(o.id) ? (o.endless ? $" 최고 {Campaign.BestScore}" : "  " + new string('★', st) + new string('☆', Mathf.Max(0, 3 - st))) : "";
                if (Btn(r, $"{o.id}  {o.displayName}   [{o.timeOfDay} · 난이도 {o.difficulty} · 권장락온 {o.recommendedLock}]{(open ? "" : "  🔒")}{stars}")) { GameEvents.Emit(SkyEvent.UiClick); g.StartOperation(o); }
                GUI.enabled = true;
            }
            float by = 84 + ops.Count * 44 + 6;
            if (Btn(new Rect(w / 2 - 310, by, 200, 30), "진행 초기화")) { Campaign.Reset(); }
            if (Btn(new Rect(w / 2 - 100, by, 200, 30), "QA 오토플레이(전체)")) SkyfoldAutoPlay.Begin(g, null);
            GUI.Label(new Rect(w / 2 - 310, by + 34, 620, 24), "보유 카드: " + OwnedCards(g), small);
        }

        static string OwnedCards(Game g)
        {
            if (g.catalog == null) return ""; var s = "";
            foreach (var c in g.catalog.cards) if (Campaign.Owns(c)) s += c.id + " ";
            return s.Length == 0 ? "(없음)" : s + $"| 강화 락온+{Campaign.LockAll} 호버+{Campaign.LockHover} 제트+{Campaign.LockJet} 경로+{Campaign.PathLen:P0} 체력+{Campaign.HpMul:P0}";
        }

        static void DrawBattle(Game g)
        {
            var t = g.turn; var op = g.operation;
            string lim = t.TurnLimit > 0 ? $"/{t.TurnLimit}" : " (무제한)";
            GUI.Label(new Rect(20, 66, 1100, 24), $"[{op.id} {op.displayName}] 턴 {t.Turn}{lim}  단계: {t.Phase}" + (t.Phase == Phase.Execute ? $"  {t.ExecT:0.0}/{t.ExecDuration:0}s  미사일 {g.swarm.ActiveCount}/{MissileSwarm.Cap}" : "") + (g.sim.HasBoss ? $"  보스 페이즈 {g.sim.BossPhase}" : "") + (op.endless ? $"  웨이브 {g.stats.wave}  점수 {g.stats.score}" : ""), small);
            GUI.Label(new Rect(20, 88, 1100, 24), "목표: " + op.goalText + "   별: " + string.Join(" / ", op.stars.ConvertAll(s => s.text)), small);
            GUI.Label(new Rect(20, 110, 1100, 24), g.message, small);
            var sel = g.input.Selected;
            if (sel != null) GUI.Label(new Rect(20, 132, 1100, 24), $"선택: {sel.label} [{sel.form}] HP {sel.hp:0.#}/{sel.maxHp:0.#}  락온 {sel.locks.Count}/{sel.LockCap}  경로 {sel.way.Count}/{sel.MaxWaypoints} 범위 {sel.Range:0.00}m" + (sel.flares > 0 ? $"  플레어 {sel.flares}" : ""), small);
            int e = 0; foreach (var u in g.sim.enemies) if (u.Alive) e++;
            GUI.Label(new Rect(20, 154, 400, 24), $"남은 적 {e}", small);
            if (g.rejectFlash > 0f)
            {
                var c = GUI.color; GUI.color = Color.red; GUI.Label(new Rect(Screen.width / scale / 2 - 160, 200, 400, 40), "락온 한도 초과 — 거부됨", big); GUI.color = c;
            }
            GUI.enabled = t.Phase == Phase.Plan;
            if (Btn(new Rect(20, 20, 120, 40), "출격 (Space)")) { GameEvents.Emit(SkyEvent.UiClick); g.RequestExecute(); }
            if (Btn(new Rect(150, 20, 120, 40), "형태전환 (F)") && sel != null) g.SetForm(sel, sel.form == Form.Jet ? Form.Hover : Form.Jet);
            if (Btn(new Rect(280, 20, 120, 40), op.endless ? "종료(점수 확정)" : "작전 포기")) { GameEvents.Emit(SkyEvent.UiBack); g.Retire(); }
            // 카드 바
            float h = Screen.height / scale; float x = 20;
            foreach (var cs in g.hand)
            {
                bool pend = g.pendingCard == cs; GUI.enabled = t.Phase == Phase.Plan && cs.CanUse;
                string uses = cs.data.usesPerOperation == 0 ? "∞" : cs.usesLeft.ToString();
                var r = new Rect(x, h - 70, 150, 50);
                if (pend) { var old = GUI.color; GUI.color = Color.yellow; if (Btn(r, $"{cs.data.id} {cs.data.displayName} ({uses})")) g.OnCardClicked(cs); GUI.color = old; }
                else if (Btn(r, $"{cs.data.id} {cs.data.displayName} ({uses})")) g.OnCardClicked(cs);
                if (r.Contains(Event.current.mousePosition)) GUI.Label(new Rect(x, h - 118, 420, 44), cs.data.description + (cs.data.todo ? " (가안)" : ""), wrap);
                x += 156;
            }
            GUI.enabled = true;
            if (g.hand.Count == 0) GUI.Label(new Rect(20, h - 50, 600, 24), "보유 카드 없음", small);
        }

        static void DrawResult(Game g)
        {
            var r = g.result; float w = Screen.width / scale, h = Screen.height / scale;
            Box(new Rect(w / 2 - 260, h / 2 - 170, 520, 340));
            GUI.Label(new Rect(w / 2 - 240, h / 2 - 160, 480, 36), r.victory ? "작전 성공!" : (g.operation.endless ? "챌린지 종료" : "작전 실패"), big);
            float y = h / 2 - 118;
            if (r.victory)
            {
                GUI.Label(new Rect(w / 2 - 240, y, 480, 24), $"별 {r.stars}/{r.starOk.Length}", small); y += 24;
                for (int i = 0; i < r.starOk.Length; i++) { GUI.Label(new Rect(w / 2 - 240, y, 480, 22), (r.starOk[i] ? "★ " : "☆ ") + g.operation.stars[i].text, small); y += 22; }
            }
            if (g.operation.endless) { GUI.Label(new Rect(w / 2 - 240, y, 480, 24), $"점수 {r.score}  (웨이브 {g.stats.wave})", small); y += 24; }
            GUI.Label(new Rect(w / 2 - 240, y + 6, 480, 50), "보상: " + (r.reward.Length > 0 ? r.reward : "-"), wrap);
            var next = r.victory ? g.NextOperation() : null;
            if (r.victory && next != null && Btn(new Rect(w / 2 - 240, h / 2 + 100, 150, 40), "다음 작전")) g.StartOperation(next);
            if (!r.victory && Btn(new Rect(w / 2 - 240, h / 2 + 100, 150, 40), "재도전")) g.StartOperation(g.operation);
            if (Btn(new Rect(w / 2 - 70, h / 2 + 100, 150, 40), "작전 선택")) { GameEvents.Emit(SkyEvent.UiBack); g.ShowMenu(); }
        }
    }
}
