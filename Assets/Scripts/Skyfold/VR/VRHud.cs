using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Skyfold.XR;

namespace Skyfold.VR
{
    /// <summary>월드 스페이스 HUD(uGUI, 코드 생성). 패널은 VRRig.table(실물 앵커)의 자식 — 크기는 실물 m(1px=1mm).
    /// 클릭: 손 조준 레이 + 핀치(XRHandPointer.HudHook) / 에디터는 마우스. 작전 선택·전투 상태·컨트롤 태블릿(출격/형태/포기/카드)·결과.</summary>
    public class VRHud : MonoBehaviour
    {
        public Game game; public VRRig rig;
        class Btn { public RectTransform rt; public Image bg; public Text txt; public Action click; public Func<bool> enabled; public Func<string> label; public string tip; public Color col = new Color(.15f, .25f, .4f, .95f); }
        class Panel { public Transform root; public RectTransform rect; public List<Btn> btns = new(); public List<Text> texts = new(); }
        readonly List<Panel> panels = new(); Panel status, tablet; Text statusTxt, tipTxt;
        Font font; Flow builtFlow = (Flow)(-1); OperationData builtOp; int builtHand = -1;
        Btn hover; public bool MouseOver { get; private set; }
        Vector3 lastHit; bool lastHitValid;

        void Awake() { font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK KR", "NotoSansCJK-Regular", "Malgun Gothic", "Roboto", "Arial" }, 32); }
        void Start() { XRHandPointer.HudHook = Hook; MouseSimPointer.PointerBlocker = _ => MouseOver; }
        void OnDestroy() { if (XRHandPointer.HudHook == Hook) XRHandPointer.HudHook = null; foreach (var p in panels) if (p.root) Destroy(p.root.gameObject); }

        // ---------- 입력 ----------
        bool Hook(Ray r, bool down)
        {
            bool over = Raycast(r, out var b, out lastHit); lastHitValid = over; hover = b;
            if (over && down && b != null && (b.enabled == null || b.enabled())) { GameEvents.Emit(SkyEvent.UiClick); b.click?.Invoke(); }
            return over;
        }
        public bool TryHitPoint(Ray r, out Vector3 p) { bool o = Raycast(r, out _, out p); return o; }

        bool Raycast(Ray r, out Btn btn, out Vector3 hit)
        {
            btn = null; hit = default; float best = 1e9f; bool any = false;
            foreach (var p in panels)
            {
                if (p.root == null || !p.root.gameObject.activeInHierarchy) continue;
                var pl = new Plane(p.root.forward, p.root.position);
                if (!pl.Raycast(r, out float t) || t <= 0f || t >= best) continue;
                Vector3 w = r.GetPoint(t); Vector3 l = p.root.InverseTransformPoint(w);
                // 루트 로컬 = 캔버스 픽셀 단위(루트 스케일 0.001*S 포함)
                var sz = p.rect.sizeDelta; if (Mathf.Abs(l.x) > sz.x / 2 || Mathf.Abs(l.y) > sz.y / 2) continue;
                best = t; hit = w; any = true; btn = null;
                foreach (var b in p.btns) { var a = b.rt.anchoredPosition; var s = b.rt.sizeDelta; if (Mathf.Abs(l.x - a.x) <= s.x / 2 && Mathf.Abs(l.y - a.y) <= s.y / 2) { btn = b; break; } }
            }
            return any;
        }

        // ---------- 생성 ----------
        Panel NewPanel(string name, Vector2 size, Vector3 localPos, Vector3 euler, Color bg)
        {
            var go = new GameObject(name); go.transform.SetParent(rig != null ? rig.table : transform, false);
            go.transform.localPosition = localPos; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = Vector3.one * 0.001f;
            var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = size;
            var img = new GameObject("bg").AddComponent<Image>(); img.transform.SetParent(go.transform, false); img.color = bg; img.raycastTarget = false;
            var r2 = img.rectTransform; r2.sizeDelta = size; r2.anchoredPosition = Vector2.zero;
            var p = new Panel { root = go.transform, rect = rt }; panels.Add(p); return p;
        }
        Text NewText(Panel p, Vector2 pos, Vector2 size, int fs, TextAnchor a, string s)
        {
            var go = new GameObject("t"); go.transform.SetParent(p.root, false); var t = go.AddComponent<Text>(); t.font = font; t.fontSize = fs; t.alignment = a; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false; t.color = Color.white;
            t.rectTransform.anchoredPosition = pos; t.rectTransform.sizeDelta = size; p.texts.Add(t); return t;
        }
        Btn NewBtn(Panel p, Vector2 pos, Vector2 size, int fs, string label, Action click, Func<bool> enabled = null, Func<string> dyn = null, Color? col = null)
        {
            var go = new GameObject("b"); go.transform.SetParent(p.root, false); var img = go.AddComponent<Image>(); img.raycastTarget = false;
            img.rectTransform.anchoredPosition = pos; img.rectTransform.sizeDelta = size;
            var b = new Btn { rt = img.rectTransform, bg = img, click = click, enabled = enabled, label = dyn }; if (col.HasValue) b.col = col.Value; img.color = b.col;
            b.txt = NewText(p, pos, size - new Vector2(8, 4), fs, TextAnchor.MiddleCenter, label); p.btns.Add(b); return b;
        }
        void Clear() { foreach (var p in panels) if (p.root) Destroy(p.root.gameObject); panels.Clear(); hover = null; status = tablet = null; statusTxt = tipTxt = null; }

        void Build()
        {
            Clear(); builtFlow = game.flow; builtOp = game.operation; builtHand = game.hand.Count;
            if (game.flow == Flow.Menu) BuildMenu(); else if (game.flow == Flow.Battle) BuildBattle(); else BuildResult();
        }

        void Tools(Panel p, float y)
        {
            NewBtn(p, new Vector2(-380, y), new Vector2(210, 60), 26, "", () => rig.SetPassthrough(!rig.passthroughOn), null, () => "패스스루 " + (rig.passthroughOn ? "ON" : "OFF"));
            NewBtn(p, new Vector2(-150, y), new Vector2(210, 60), 26, "재배치(정면)", () => rig.Place());
            NewBtn(p, new Vector2(80, y), new Vector2(160, 60), 26, "높이 -", () => rig.Adjust(-.05f, 0));
            NewBtn(p, new Vector2(250, y), new Vector2(160, 60), 26, "높이 +", () => rig.Adjust(.05f, 0));
            NewBtn(p, new Vector2(420, y), new Vector2(150, 60), 26, "", () => rig.Adjust(0, -.05f), null, () => $"거리-({rig.distance:0.00})");
        }

        void BuildMenu()
        {
            var p = NewPanel("Menu", new Vector2(1000, 640), new Vector3(0, .5f, .1f), Vector3.zero, new Color(.04f, .06f, .12f, .92f));
            NewText(p, new Vector2(0, 280), new Vector2(900, 60), 40, TextAnchor.MiddleCenter, "SKYFOLD — 작전 선택");
            var ops = game.catalog != null ? game.catalog.operations : null;
            if (ops == null) { NewText(p, Vector2.zero, new Vector2(900, 60), 28, TextAnchor.MiddleCenter, "OperationCatalog 없음"); return; }
            for (int i = 0; i < ops.Count && i < 12; i++)
            {
                var o = ops[i]; int col = i / 6, row = i % 6;
                bool open = Campaign.IsUnlocked(o); int st = Campaign.Stars(o.id);
                string stars = Campaign.IsCleared(o.id) ? (o.endless ? $" 최고{Campaign.BestScore}" : " " + new string('★', st)) : "";
                var op = o;
                NewBtn(p, new Vector2(-245 + col * 490, 195 - row * 72), new Vector2(480, 64), 22, $"{o.id} {o.displayName}{(open ? "" : " [잠김]")}{stars}\n{o.timeOfDay} · 난이도 {o.difficulty} · 락온 {o.recommendedLock}", () => game.StartOperation(op), () => Campaign.IsUnlocked(op));
            }
            NewBtn(p, new Vector2(400, 280), new Vector2(190, 50), 22, "시선 정확도 측정", () => UnityEngine.SceneManagement.SceneManager.LoadScene("Skyfold_GazeTest"));
            Tools(p, -285);
        }

        void BuildBattle()
        {
            status = NewPanel("Status", new Vector2(900, 190), new Vector3(0, .45f, .38f), Vector3.zero, new Color(.04f, .06f, .12f, .8f));
            statusTxt = NewText(status, Vector2.zero, new Vector2(880, 180), 26, TextAnchor.UpperLeft, "");
            tablet = NewPanel("Tablet", new Vector2(960, 250), new Vector3(0, .05f, -.42f), new Vector3(55, 0, 0), new Color(.04f, .06f, .12f, .9f));
            tipTxt = NewText(tablet, new Vector2(0, 100), new Vector2(920, 44), 22, TextAnchor.MiddleLeft, "");
            NewBtn(tablet, new Vector2(-330, 40), new Vector2(260, 70), 30, "출격", () => game.RequestExecute(), () => game.turn.Phase == Phase.Plan, null, new Color(.7f, .25f, .15f, .95f));
            NewBtn(tablet, new Vector2(-50, 40), new Vector2(260, 70), 30, "형태전환", () => { var s = game.input.Selected; if (s != null) game.SetForm(s, s.form == Form.Jet ? Form.Hover : Form.Jet); }, () => game.turn.Phase == Phase.Plan && game.input.Selected != null);
            NewBtn(tablet, new Vector2(230, 40), new Vector2(260, 70), 30, game.operation.endless ? "종료(점수)" : "작전 포기", () => game.Retire(), () => game.turn.Phase == Phase.Plan);
            float x = -440;
            foreach (var cs in game.hand)
            {
                var c = cs;
                var b = NewBtn(tablet, new Vector2(x, -70), new Vector2(112, 100), 18, "", () => game.OnCardClicked(c), () => game.turn.Phase == Phase.Plan && c.CanUse, () => $"{c.data.id}\n{c.data.displayName}\n({(c.data.usesPerOperation == 0 ? "∞" : c.usesLeft.ToString())})");
                b.tip = c.data.description + (c.data.todo ? " (가안)" : ""); x += 118;
            }
            if (game.hand.Count == 0) NewText(tablet, new Vector2(0, -70), new Vector2(600, 40), 24, TextAnchor.MiddleCenter, "보유 카드 없음");
        }

        void BuildResult()
        {
            var r = game.result; var p = NewPanel("Result", new Vector2(760, 640), new Vector3(0, .5f, .1f), Vector3.zero, new Color(.04f, .06f, .12f, .94f));
            NewText(p, new Vector2(0, 260), new Vector2(700, 60), 42, TextAnchor.MiddleCenter, r.victory ? "작전 성공!" : (game.operation.endless ? "챌린지 종료" : "작전 실패"));
            string body = "";
            if (r.victory) { body += $"별 {r.stars}/{r.starOk.Length}\n"; for (int i = 0; i < r.starOk.Length; i++) body += (r.starOk[i] ? "★ " : "☆ ") + game.operation.stars[i].text + "\n"; }
            if (game.operation.endless) body += $"점수 {r.score} (웨이브 {game.stats.wave})\n";
            body += "보상: " + (r.reward.Length > 0 ? r.reward : "-");
            NewText(p, new Vector2(0, 90), new Vector2(700, 300), 26, TextAnchor.UpperLeft, body);
            var next = r.victory ? game.NextOperation() : null;
            if (r.victory && next != null) NewBtn(p, new Vector2(-190, -170), new Vector2(300, 80), 30, "다음 작전", () => game.StartOperation(next));
            if (!r.victory) NewBtn(p, new Vector2(-190, -170), new Vector2(300, 80), 30, "재도전", () => game.StartOperation(game.operation));
            NewBtn(p, new Vector2(190, -170), new Vector2(300, 80), 30, "작전 선택", () => game.ShowMenu());
            Tools(p, -270);
        }

        // ---------- 갱신 ----------
        void Update()
        {
            if (game == null || game.turn == null) return;
            if (builtFlow != game.flow || builtOp != game.operation || (game.flow == Flow.Battle && builtHand != game.hand.Count)) Build();
            // 에디터/마우스: 손 추적 없으면 마우스 레이로 호버·클릭
            MouseOver = false;
            var hp = XRHandPointer.Active; var m = Mouse.current; var cam = Camera.main;
            if ((hp == null || !hp.hasHand) && m != null && cam != null)
            {
                var ray = cam.ScreenPointToRay(m.position.ReadValue());
                MouseOver = Raycast(ray, out hover, out _);
                if (MouseOver && m.leftButton.wasPressedThisFrame && hover != null && (hover.enabled == null || hover.enabled())) { GameEvents.Emit(SkyEvent.UiClick); hover.click?.Invoke(); }
            }
            if (statusTxt != null) UpdateStatus(hp);
            string tip = "";
            foreach (var p in panels) foreach (var b in p.btns)
            {
                bool en = b.enabled == null || b.enabled();
                if (b.label != null) { var s = b.label(); if (b.txt.text != s) b.txt.text = s; }
                var cs = b.col; if (!en) cs *= .45f; if (b == hover && en) cs = Color.Lerp(cs, Color.white, .35f); cs.a = b.col.a; b.bg.color = cs;
                if (b == hover && b.tip != null) tip = b.tip;
            }
            if (tipTxt != null && tipTxt.text != tip) tipTxt.text = tip;
        }

        void UpdateStatus(XRHandPointer hp)
        {
            var t = game.turn; var op = game.operation; var sb = new System.Text.StringBuilder();
            string lim = t.TurnLimit > 0 ? $"/{t.TurnLimit}" : "";
            sb.Append($"[{op.id} {op.displayName}] 턴 {t.Turn}{lim}  {t.Phase}");
            if (t.Phase == Phase.Execute) sb.Append($"  {t.ExecT:0.0}/{t.ExecDuration:0}s  미사일 {game.swarm.ActiveCount}");
            if (op.endless) sb.Append($"  웨이브 {game.stats.wave} 점수 {game.stats.score}");
            sb.Append("\n목표: ").Append(op.goalText).Append('\n').Append(game.message);
            var sel = game.input.Selected;
            if (sel != null) sb.Append($"\n선택: {sel.label}[{sel.form}] HP {sel.hp:0}/{sel.maxHp:0} 락온 {sel.locks.Count}/{sel.LockCap} 경로 {sel.way.Count}/{sel.MaxWaypoints}");
            if (game.rejectFlash > 0f) sb.Append("\n<락온 한도 초과 — 거부됨>");
            sb.Append("\n입력: ").Append(hp != null && hp.hasHand ? hp.aim.ToString() : "손 없음(마우스/컨트롤러)");
            if (hp != null) sb.Append($" · 시선 {hp.gaze.Status}");
            var s2 = sb.ToString(); if (statusTxt.text != s2) statusTxt.text = s2;
        }
    }
}
