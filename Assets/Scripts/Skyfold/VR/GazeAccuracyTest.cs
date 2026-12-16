using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Skyfold.XR;

namespace Skyfold.VR
{
    /// <summary>U4b 시선 단독 선택 정확도 측정. 표적 각크기(1~6°) × 편심(0/15/30°) × 흡착(off/on), 표적 1 + 근접 방해물 2.
    /// 시선을 표적에 두고 핀치 → 오선택/미선택/지연/시선오차 CSV(Application.persistentDataPath, adb pull). 시선 데이터는 기기 로컬에만 저장.</summary>
    public class GazeAccuracyTest : MonoBehaviour
    {
        public XRHandPointer pointer; public Material mat; public int repsPerCondition = 20; public float distance = 1.5f, trialTimeout = 4f, isi = 0.7f, snapDegOn = 3.5f;
        static readonly float[] Sizes = { 1f, 1.5f, 2f, 3f, 4f, 6f }; static readonly float[] Eccs = { 0f, 15f, 30f };
        struct Trial { public float size, ecc; public bool snap; public float az; }
        readonly List<Trial> trials = new(); int idx = -1; Trial cur; float t0, nextAt; bool running, showing, finished;
        Transform[] tg = new Transform[3]; Text text; Transform anchor; Vector3 fwd; int participant;
        readonly StringBuilder csv = new(); string path; readonly List<string[]> rows = new();
        MaterialPropertyBlock mpb; System.Random rng = new System.Random();

        void Start()
        {
            participant = PlayerPrefs.GetInt("gaze_participant", 1);
            var cv = new GameObject("Info").AddComponent<Canvas>(); cv.renderMode = RenderMode.WorldSpace; cv.transform.localScale = Vector3.one * .001f; cv.GetComponent<RectTransform>().sizeDelta = new Vector2(900, 300);
            var tg0 = new GameObject("t"); tg0.transform.SetParent(cv.transform, false); text = tg0.AddComponent<Text>();
            text.font = Font.CreateDynamicFontFromOSFont(new[] { "Noto Sans CJK KR", "Malgun Gothic", "Arial" }, 32); text.fontSize = 34; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white;
            text.rectTransform.sizeDelta = new Vector2(900, 300); anchor = cv.transform;
            for (int i = 0; i < 3; i++) { var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(s.GetComponent<Collider>()); s.GetComponent<Renderer>().sharedMaterial = mat; s.SetActive(false); tg[i] = s.transform; }
            mpb = new MaterialPropertyBlock();
            path = Path.Combine(Application.persistentDataPath, $"skyfold_gaze_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            csv.AppendLine("participant,trial,sizeDeg,eccDeg,snap,result,latencyMs,gazeErrDeg,gazeValid,aim,gazeValidRatio");
            Show("시선 정확도 측정\n표적을 바라보고 핀치(에디터: 마우스 클릭)\n핀치하면 시작 — 참가자 P" + participant);
        }

        void Show(string s) { text.text = s; var cam = Camera.main; if (cam == null) return; anchor.position = cam.transform.position + cam.transform.forward * 1.2f + Vector3.up * .15f; anchor.rotation = Quaternion.LookRotation(anchor.position - cam.transform.position); }

        bool Poll(out Ray pick, out bool down)
        {
            pick = default; down = false; PointerState s;
            if (pointer != null && pointer.TryGet(out s)) { pick = s.hasPick ? s.pickRay : s.ray; down = s.down; return true; }
            var m = Mouse.current; var cam = Camera.main; if (m == null || cam == null) return false;
            pick = cam.ScreenPointToRay(m.position.ReadValue()); down = m.leftButton.wasPressedThisFrame; return true;
        }

        void Build()
        {
            foreach (var sz in Sizes) foreach (var e in Eccs) foreach (var sn in new[] { false, true }) for (int r = 0; r < repsPerCondition; r++) trials.Add(new Trial { size = sz, ecc = e, snap = sn });
            for (int i = trials.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (trials[i], trials[j]) = (trials[j], trials[i]); }
            for (int i = 0; i < trials.Count; i++) { var t = trials[i]; t.az = (float)(rng.NextDouble() * 360.0); trials[i] = t; }
        }

        void Begin() { var cam = Camera.main; fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize(); origin = cam.transform.position; Build(); running = true; idx = -1; nextAt = Time.unscaledTime + .5f; text.text = ""; anchor.gameObject.SetActive(false); }
        Vector3 origin;

        Vector3 DirAt(float eccDeg, float azDeg)
        {   // 정면(fwd) 기준 편심 e, 방위 az. 눈높이 유지(편심은 수평/수직 혼합)
            var q = Quaternion.AngleAxis(azDeg, fwd) * Quaternion.AngleAxis(eccDeg, Vector3.Cross(fwd, Vector3.up));
            return q * fwd;
        }

        void NextTrial()
        {
            foreach (var t in tg) t.gameObject.SetActive(false);
            idx++; if (idx >= trials.Count) { Finish(); return; }
            cur = trials[idx]; var c0 = DirAt(cur.ecc, cur.az);
            for (int i = 0; i < 3; i++)
            {
                float off = i == 0 ? 0 : (cur.size + 3f);   // 방해물: 중심간 거리 = 크기+3°
                Vector3 d = i == 0 ? c0 : Quaternion.AngleAxis((i == 1 ? 0 : 120f) + cur.az, c0) * (Quaternion.AngleAxis(off, Vector3.Cross(c0, Vector3.up).normalized) * c0);
                tg[i].position = origin + d.normalized * distance;
                tg[i].localScale = Vector3.one * (2f * distance * Mathf.Tan(cur.size * .5f * Mathf.Deg2Rad));
                mpb.SetColor("_BaseColor", i == 0 ? new Color(1f, .8f, .1f) : new Color(.3f, .6f, 1f)); tg[i].GetComponent<Renderer>().SetPropertyBlock(mpb);
                tg[i].gameObject.SetActive(true);
            }
            t0 = Time.unscaledTime; showing = true;
        }

        void Resolve(Ray gaze, bool timeout)
        {
            showing = false; foreach (var t in tg) t.gameObject.SetActive(false);
            string res = "none"; float err = -1f;
            if (!timeout)
            {
                int best = -1; float bs = float.MaxValue;
                for (int i = 0; i < 3; i++)
                {
                    float ang = Vector3.Angle(gaze.direction, tg[i].position - gaze.origin), rad = cur.size * .5f;
                    if (i == 0) err = ang;
                    if (ang > rad && !(cur.snap && ang <= snapDegOn)) continue;
                    float sc = ang / rad; if (sc < bs) { bs = sc; best = i; }
                }
                res = best == 0 ? "correct" : best < 0 ? "none" : "wrong";
            }
            else res = "timeout";
            bool gv = pointer != null && pointer.gaze.Valid;
            csv.AppendLine($"{participant},{idx},{cur.size},{cur.ecc},{(cur.snap ? 1 : 0)},{res},{(Time.unscaledTime - t0) * 1000f:0},{err:0.00},{(gv ? 1 : 0)},{(pointer != null ? pointer.aim.ToString() : "Mouse")},{(pointer != null ? pointer.gaze.ValidRatio : 0f):0.00}");
            rows.Add(new[] { cur.size.ToString(), cur.ecc.ToString(), cur.snap ? "1" : "0", res, ((Time.unscaledTime - t0) * 1000f).ToString("0") });
            if (idx % 20 == 0) File.WriteAllText(path, csv.ToString());
            nextAt = Time.unscaledTime + isi;
        }

        void Finish()
        {
            running = false; finished = true; File.WriteAllText(path, csv.ToString());
            var sb = new StringBuilder("크기,편심,흡착,n,오선택%,미선택%,지연ms\n");
            foreach (var sz in Sizes) foreach (var e in Eccs) foreach (var sn in new[] { "0", "1" })
            {
                int n = 0, w = 0, no = 0; float lat = 0;
                foreach (var r in rows) if (r[0] == sz.ToString() && r[1] == e.ToString() && r[2] == sn) { n++; if (r[3] == "wrong") w++; else if (r[3] != "correct") no++; lat += float.Parse(r[4]); }
                if (n > 0) sb.AppendLine($"{sz},{e},{sn},{n},{100f * w / n:0.0},{100f * no / n:0.0},{lat / n:0}");
            }
            File.WriteAllText(path.Replace(".csv", "_summary.csv"), sb.ToString());
            PlayerPrefs.SetInt("gaze_participant", participant + 1);
            anchor.gameObject.SetActive(true); Show("완료! CSV 저장:\n" + path + "\n(adb pull 로 회수)\n핀치하면 게임으로 복귀");
            Debug.Log("[SkyfoldGaze] CSV: " + path);
        }

        void Update()
        {
            if (!Poll(out var gaze, out bool down)) return;
            if (finished) { if (down) UnityEngine.SceneManagement.SceneManager.LoadScene("Skyfold_VR"); return; }
            if (!running) { if (down) Begin(); return; }
            if (showing)
            {
                if (down) Resolve(gaze, false);
                else if (Time.unscaledTime - t0 > trialTimeout) Resolve(gaze, true);
            }
            else if (Time.unscaledTime >= nextAt) NextTrial();
        }
    }
}
