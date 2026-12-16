using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    public enum Team { Ally, Enemy }

    public class Unit : MonoBehaviour
    {
        public static readonly Color RingSelect = new(0.2f, 0.9f, 1f), RingHover = new(1f, 0.9f, 0.2f);

        public Team team; public string label;
        public float maxHp = 5, hp = 5;
        public Form form = Form.Jet;
        public int lockJet = 2, lockHover = 6;
        public float jetRange = 1f, hoverRange = 0.12f;
        public float speed, attackRange, damage;           // 적
        public float pickRadius = 0.06f;

        public readonly List<Unit> locks = new();           // 예약된 미사일(표적 중복 = 다발)
        public bool hasPath; public Vector3 pathEnd;
        [HideInInspector] public Vector3 execStart, execEnd;

        public bool Alive => hp > 0f;
        public int LockCap => form == Form.Jet ? lockJet : lockHover;
        public float Range => form == Form.Jet ? jetRange : hoverRange;

        Renderer[] rends; Color[] baseCols; float flash;
        Transform ring; Renderer ringRend; LineRenderer pathLine; readonly List<LineRenderer> lockLines = new();
        Material lineMat;

        public bool TryAddLock(Unit t) { if (locks.Count >= LockCap) return false; locks.Add(t); return true; }
        public bool RemoveLock(Unit t) { int i = locks.LastIndexOf(t); if (i < 0) return false; locks.RemoveAt(i); return true; }

        public void SetForm(Form f)
        {
            form = f;
            while (locks.Count > LockCap) locks.RemoveAt(locks.Count - 1);
            if (hasPath) SetPath(pathEnd);
            transform.localScale = new Vector3(1f, f == Form.Hover ? 1.6f : 1f, 1f); // 임시 시각 구분(GRAPHIC 교체 예정)
        }

        public void SetPath(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0;
            if (d.magnitude > Range) d = d.normalized * Range;
            pathEnd = transform.position + d; hasPath = d.sqrMagnitude > 1e-6f;
        }

        public void ClearPlan() { locks.Clear(); hasPath = false; }
        public void TakeDamage(float d) { hp -= d; flash = 0.15f; }
        public void Heal(float d) { hp = Mathf.Min(maxHp, hp + d); }

        public void Build(Color col, float scale, bool isBoss = false)
        {
            gameObject.name = $"{team}_{label}";
            var body = Vis.Prim(PrimitiveType.Cube, transform, col, Vector3.zero, team == Team.Ally ? new Vector3(.05f, .012f, .08f) : Vector3.one * scale);
            if (team == Team.Ally) Vis.Prim(PrimitiveType.Cube, transform, col * 0.8f, Vector3.zero, new Vector3(.12f, .004f, .03f));
            if (isBoss) Vis.Prim(PrimitiveType.Cube, transform, col * 1.4f, Vector3.up * scale * .6f, new Vector3(scale * 1.6f, scale * .4f, scale * .6f));
            ring = Vis.Prim(PrimitiveType.Cylinder, transform, Color.white, new Vector3(0, -.01f, 0), new Vector3(pickRadius * 2.2f, .001f, pickRadius * 2.2f));
            ringRend = ring.GetComponent<Renderer>(); ring.gameObject.SetActive(false);
            rends = GetComponentsInChildren<Renderer>(); baseCols = new Color[rends.Length];
            for (int i = 0; i < rends.Length; i++) baseCols[i] = Vis.GetColor(rends[i]);
            lineMat = Vis.LineMat();
            if (team == Team.Ally) pathLine = MakeLine(new Color(.3f, 1f, .5f));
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
            if (flash > 0f)
            {
                flash -= Time.deltaTime;
                for (int i = 0; i < rends.Length; i++) if (rends[i] != ring.GetComponent<Renderer>()) Vis.SetColor(rends[i], flash > 0 ? Color.white : baseCols[i]);
            }
            if (team != Team.Ally) return;
            bool show = Alive && hasPath && Game.Current != null && Game.Current.PlanVisible;
            pathLine.enabled = show;
            if (show) { pathLine.SetPosition(0, transform.position); pathLine.SetPosition(1, pathEnd); }
            int n = Alive && Game.Current != null && Game.Current.PlanVisible ? locks.Count : 0;
            while (lockLines.Count < n) lockLines.Add(MakeLine(new Color(1f, .3f, .2f)));
            for (int i = 0; i < lockLines.Count; i++)
            {
                bool on = i < n && locks[i] != null && locks[i].Alive; lockLines[i].enabled = on;
                if (on)
                {
                    // 같은 적 중복 찜은 선을 살짝 어긋나게 해 개수가 보이도록
                    Vector3 off = Vector3.up * 0.004f * i;
                    lockLines[i].SetPosition(0, transform.position + off); lockLines[i].SetPosition(1, locks[i].transform.position + off);
                }
            }
        }

        void OnDestroy() { foreach (var l in lockLines) if (l) Destroy(l.gameObject); if (pathLine) Destroy(pathLine.gameObject); }
    }
}
