#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Skyfold.EditorTools
{
    /// <summary>
    /// Assets/Audio/Skyfold 하위 오디오 임포트 설정을 강제한다(신규/재임포트 자동 적용).
    /// SFX      : Vorbis, 모노 강제, 1.0s 미만=DecompressOnLoad / 이상=CompressedInMemory, q=0.5
    /// BGM/Amb  : Vorbis, Streaming, 스테레오 유지, q=0.4 (루프는 AudioSource.loop=true 로 코드에서 켠다)
    /// 일괄 재적용: 메뉴 Skyfold/Apply Audio Import Settings
    /// </summary>
    public class SkyfoldAudioImport : AssetPostprocessor
    {
        const string Root = "Assets/Audio/Skyfold/";
        const float ShortSfxSec = 1.0f;
        const float SfxQ = 0.5f, MusicQ = 0.4f;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            Apply((AudioImporter)assetImporter, assetPath);
        }

        static void Apply(AudioImporter imp, string path)
        {
            bool sfx = path.StartsWith(Root + "SFX/");
            float sec = WavSeconds(path);

            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = sfx ? SfxQ : MusicQ;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (sfx) s.loadType = sec < ShortSfxSec ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            else s.loadType = AudioClipLoadType.Streaming;
            s.preloadAudioData = sfx;
            imp.defaultSampleSettings = s;

            // Quest(Android): 기본과 동일 + 샘플레이트 최적화(32k/44.1k 원본 유지, 불필요한 고주파 제거)
            var a = s;
            a.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
            imp.SetOverrideSampleSettings("Android", a);

            imp.forceToMono = sfx;
            imp.loadInBackground = !sfx;
            imp.ambisonic = false;

            // 모노 강제 시 자동 노멀라이즈가 켜져 있으면 합성한 상대 레벨이 깨진다 → 끈다.
            var so = new SerializedObject(imp);
            var n = so.FindProperty("m_Normalize") ?? so.FindProperty("normalize");
            if (n != null) { n.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // PCM16 wav 헤더에서 길이(초)만 읽는다(임포트 전 단계라 AudioClip 사용 불가).
        public static float WavSeconds(string assetPath)
        {
            try
            {
                var b = File.ReadAllBytes(Path.Combine(Directory.GetCurrentDirectory(), assetPath));
                int sr = System.BitConverter.ToInt32(b, 24), ch = System.BitConverter.ToInt16(b, 22), bits = System.BitConverter.ToInt16(b, 34);
                int p = 12;
                while (p + 8 < b.Length)
                {
                    int sz = System.BitConverter.ToInt32(b, p + 4);
                    if (b[p] == 'd' && b[p + 1] == 'a' && b[p + 2] == 't' && b[p + 3] == 'a')
                        return sz / (float)(sr * ch * (bits / 8));
                    p += 8 + sz + (sz & 1);
                }
            }
            catch { }
            return 0f;
        }

        [MenuItem("Skyfold/Apply Audio Import Settings")]
        static void ApplyAll()
        {
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Skyfold" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); n++;
            }
            Debug.Log($"[SkyfoldAudio] import settings reapplied to {n} clips");
        }
    }
}
#endif
