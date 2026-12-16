#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Skyfold.EditorTools
{
    /// <summary>
    /// 메뉴 Skyfold/Audio Report: 원본 wav(PCM16)를 직접 읽어 클립별 길이·피크·RMS를 CSV로 쓴다.
    /// 출력: Docs/Skyfold/SOUND/audio_report.csv · 플래그 CLIP(피크>0.98) / LEVEL(카테고리 중앙값 대비 RMS ±4dB)
    /// </summary>
    public static class SkyfoldAudioReport
    {
        [MenuItem("Skyfold/Audio Report")]
        public static void Run()
        {
            var rows = new List<(string cat, string name, float sec, int ch, int sr, float pk, float rms, string load, float q, long kb)>();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Skyfold" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (!p.EndsWith(".wav")) continue;
                var b = File.ReadAllBytes(Path.Combine(Directory.GetCurrentDirectory(), p));
                int ch = BitConverter.ToInt16(b, 22), sr = BitConverter.ToInt32(b, 24);
                int pos = 12, off = -1, sz = 0;
                while (pos + 8 < b.Length)
                {
                    sz = BitConverter.ToInt32(b, pos + 4);
                    if (b[pos] == 'd' && b[pos + 1] == 'a' && b[pos + 2] == 't' && b[pos + 3] == 'a') { off = pos + 8; break; }
                    pos += 8 + sz + (sz & 1);
                }
                if (off < 0) continue;
                int n = sz / 2; double sum = 0; float pk = 0;
                for (int i = 0; i < n; i++)
                {
                    float v = BitConverter.ToInt16(b, off + i * 2) / 32768f;
                    pk = Mathf.Max(pk, Mathf.Abs(v)); sum += v * v;
                }
                float rmsDb = 20f * Mathf.Log10((float)Math.Sqrt(sum / Math.Max(1, n)) + 1e-9f);
                var imp = (AudioImporter)AssetImporter.GetAtPath(p);
                var ds = imp.defaultSampleSettings;
                rows.Add((p.Split('/')[3], Path.GetFileNameWithoutExtension(p), n / (float)(ch * sr), ch, sr, pk, rmsDb,
                    ds.loadType.ToString(), ds.quality, new FileInfo(p).Length / 1024));
            }

            var med = rows.GroupBy(r => r.cat).ToDictionary(g => g.Key, g => g.Select(r => r.rms).OrderBy(x => x).ElementAt(g.Count() / 2));
            var sb = new StringBuilder("category,name,seconds,channels,sampleRate,peak,rmsDb,flag,loadType,quality,wavKB\n");
            int clip = 0, lvl = 0;
            foreach (var r in rows.OrderBy(r => r.cat).ThenBy(r => r.name))
            {
                var flag = "";
                if (r.pk > 0.98f) { flag += "CLIP "; clip++; }
                if (Mathf.Abs(r.rms - med[r.cat]) > 4f) { flag += "LEVEL"; lvl++; }
                sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1},{2:F2},{3},{4},{5:F3},{6:F1},{7},{8},{9:F2},{10}", r.cat, r.name, r.sec, r.ch, r.sr, r.pk, r.rms, flag.Trim(), r.load, r.q, r.kb));
            }
            var outPath = Path.Combine(Directory.GetCurrentDirectory(), "Docs/Skyfold/SOUND/audio_report.csv");
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));
            Debug.Log($"[SkyfoldAudio] report: {rows.Count} clips, CLIP={clip}, LEVEL={lvl} -> {outPath}");
        }
    }
}
#endif
