using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    public enum AudioBus { World, UI, Bgm, Amb }

    /// <summary>이벤트 → 클립 테이블(이벤트맵.md). 임포터가 Assets/Audio/Skyfold 파일을 이름으로 찾아 채운다.</summary>
    public class SkyfoldAudioTable : ScriptableObject
    {
        [Serializable] public class Entry
        {
            public SkyEvent ev; public AudioClip[] clips; public AudioBus bus; public bool spatial, loop;
            public float volume = 1f, pitchJitter, minInterval; public string[] clipNames;   // clipNames: 매핑 근거(파일명)
        }
        public List<Entry> entries = new();
    }
}
