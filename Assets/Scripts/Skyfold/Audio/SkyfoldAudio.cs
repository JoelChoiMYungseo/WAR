using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    /// <summary>GameEvents 구독 → 클립 재생. 클립이 없으면 경고 1회만 남기고 무시(크래시 금지).
    /// 버스: World(3D)/UI(2D)/Bgm/Amb. BGM·앰비언스는 전용 소스 2개씩 크로스페이드(1.5s).</summary>
    public class SkyfoldAudio : MonoBehaviour
    {
        public SkyfoldAudioTable table;
        public float worldVol = 1f, uiVol = 0.8f, bgmVol = 0.45f, ambVol = 0.35f, duckVol = 0.5f;

        readonly Dictionary<SkyEvent, SkyfoldAudioTable.Entry> map = new();
        readonly Dictionary<SkyEvent, float> last = new();
        readonly HashSet<SkyEvent> warned = new();
        readonly List<AudioSource> pool = new();
        readonly Dictionary<SkyEvent, AudioSource> loops = new();
        class Fade { public AudioSource a, b; public int cur; public float target; }
        Fade bgm = new(), amb = new();
        float duck = 1f, duckTarget = 1f;
        AudioSource swarmSrc;

        void Awake()
        {
            bgm.a = NewSrc(); bgm.b = NewSrc(); amb.a = NewSrc(); amb.b = NewSrc();
            for (int i = 0; i < 24; i++) pool.Add(NewSrc());
            Rebuild();
        }
        void OnEnable() { GameEvents.Fired += OnEvent; }
        void OnDisable() { GameEvents.Fired -= OnEvent; }

        AudioSource NewSrc() { var go = new GameObject("snd"); go.transform.SetParent(transform, false); var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        public void Rebuild()
        {
            map.Clear(); if (table == null) { Debug.LogWarning("[SkyfoldAudio] table 없음 — 소리 없이 진행"); return; }
            foreach (var e in table.entries) map[e.ev] = e;
        }

        bool TryGet(SkyEvent ev, out SkyfoldAudioTable.Entry e)
        {
            if (map.TryGetValue(ev, out e) && e.clips != null && e.clips.Length > 0) return true;
            if (warned.Add(ev)) Debug.LogWarning($"[SkyfoldAudio] 클립 없음: {ev} (Assets/Audio/Skyfold 매핑 확인)");
            return false;
        }

        void OnEvent(SkyEvent ev, Vector3 pos, int arg)
        {
            switch (ev)
            {
                case SkyEvent.BattleStart:
                    var tod = (TimeOfDay)arg; PlayMusic(bgm, tod == TimeOfDay.Sunset ? SkyEvent.BgmSunset : tod == TimeOfDay.Day ? SkyEvent.BgmDay : SkyEvent.BgmNight, bgmVol);
                    PlayMusic(amb, tod == TimeOfDay.Sunset ? SkyEvent.AmbSunset : tod == TimeOfDay.Day ? SkyEvent.AmbDay : SkyEvent.AmbNight, ambVol); duckTarget = 1f; return;
                case SkyEvent.PlanPhase: amb.target = ambVol; duckTarget = 1f; return;            // 계획 단계만 앰비언스
                case SkyEvent.ExecutePhase: amb.target = 0f; return;
                case SkyEvent.ExecuteStart: duckTarget = duckVol; break;                          // 출격 직후 BGM duck
                case SkyEvent.BattleEnd: bgm.target = 0f; amb.target = 0f; StopLoop(SkyEvent.PathDragStart); return;
                case SkyEvent.PathDragStart: StartLoop(ev, pos); return;
                case SkyEvent.PathDragEnd: StopLoop(SkyEvent.PathDragStart); break;               // 이어서 commit 재생
                case SkyEvent.TurnStart: duckTarget = 1f; break;
            }
            if (ev == SkyEvent.ExplosionSmall || ev == SkyEvent.ExplosionLarge) { StartCoroutine(Delayed(ev, pos, arg, 0.08f)); return; }   // 명중→폭발 +0.08s(SOUND 권장)
            Play(ev, pos, arg);
        }

        System.Collections.IEnumerator Delayed(SkyEvent ev, Vector3 pos, int arg, float t) { yield return new WaitForSecondsRealtime(t); Play(ev, pos, arg); }

        void Play(SkyEvent ev, Vector3 pos, int arg)
        {
            if (!TryGet(ev, out var e)) return;
            float now = Time.unscaledTime;
            if (e.minInterval > 0f && last.TryGetValue(ev, out var t) && now - t < e.minInterval) return;   // 같은 클립 중복 억제
            last[ev] = now;
            var clip = e.clips[Random.Range(0, e.clips.Length)]; if (clip == null) return;
            var s = FreeSrc(); if (s == null) return;
            s.clip = clip; s.loop = false; s.volume = e.volume * (e.bus == AudioBus.UI ? uiVol : worldVol);
            s.pitch = 1f + Random.Range(-e.pitchJitter, e.pitchJitter);
            if (ev == SkyEvent.LockOnStack) s.pitch = 1f + 0.12f * Mathf.Max(0, arg - 1);             // 스택 수만큼 피치 상승
            if (ev == SkyEvent.MissileLaunch || ev == SkyEvent.MissileHit) { }                         // 위치 3D
            s.spatialBlend = e.spatial ? 1f : 0f; s.minDistance = 0.3f; s.maxDistance = 8f; s.rolloffMode = AudioRolloffMode.Linear;
            s.transform.position = pos; s.Play();
        }

        AudioSource FreeSrc() { foreach (var s in pool) if (!s.isPlaying) return s; return null; }

        void StartLoop(SkyEvent ev, Vector3 pos)
        {
            if (!TryGet(ev, out var e)) return;
            if (!loops.TryGetValue(ev, out var s)) loops[ev] = s = NewSrc();
            s.clip = e.clips[0]; s.loop = true; s.volume = e.volume * worldVol; s.spatialBlend = e.spatial ? 1f : 0f; s.transform.position = pos; if (!s.isPlaying) s.Play();
        }
        void StopLoop(SkyEvent ev) { if (loops.TryGetValue(ev, out var s) && s.isPlaying) s.Stop(); }

        void PlayMusic(Fade f, SkyEvent ev, float vol)
        {
            if (!TryGet(ev, out var e)) { f.target = 0f; return; }
            var clip = e.clips[0]; var cur = f.cur == 0 ? f.a : f.b;
            if (cur.isPlaying && cur.clip == clip) { f.target = vol; return; }
            f.cur = 1 - f.cur; var nxt = f.cur == 0 ? f.a : f.b;
            nxt.clip = clip; nxt.loop = true; nxt.volume = 0f; nxt.spatialBlend = 0f; nxt.Play(); f.target = vol;
        }

        void FadeStep(Fade f, float mul)
        {
            float rate = Time.unscaledDeltaTime / 1.5f;                                              // 크로스페이드 1.5s
            var cur = f.cur == 0 ? f.a : f.b; var old = f.cur == 0 ? f.b : f.a;
            cur.volume = Mathf.MoveTowards(cur.volume, f.target * mul, rate * Mathf.Max(f.target, 0.01f));
            old.volume = Mathf.MoveTowards(old.volume, 0f, rate * Mathf.Max(f.target, 0.01f));
            if (old.isPlaying && old.volume <= 0f) old.Stop();
            if (cur.isPlaying && f.target <= 0f && cur.volume <= 0f) cur.Stop();
        }

        void Update()
        {
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 2f);
            FadeStep(bgm, duck); FadeStep(amb, 1f);
            // SwarmFlight: 활성 미사일 수 → 볼륨, 0이면 정지
            var g = Game.Current; int n = g != null && g.swarm != null ? g.swarm.ActiveCount : 0;
            if (n > 0)
            {
                if (swarmSrc == null && TryGet(SkyEvent.SwarmFlight, out var e)) { swarmSrc = NewSrc(); swarmSrc.clip = e.clips[0]; swarmSrc.loop = true; swarmSrc.spatialBlend = 0f; }
                if (swarmSrc != null) { swarmSrc.volume = worldVol * Mathf.Clamp01(n / 12f) * 0.8f; if (!swarmSrc.isPlaying) swarmSrc.Play(); }
            }
            else if (swarmSrc != null && swarmSrc.isPlaying) swarmSrc.Stop();
        }
    }
}
