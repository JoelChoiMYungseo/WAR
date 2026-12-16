using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    public enum Form { Jet, Hover }
    public enum EnemyKind { Drone, Fighter, Bomber, Interceptor, Fortress }

    [Serializable] public class AllySpawn
    {
        public string label = "Alpha";
        public Vector3 position;
        public Form form = Form.Jet;
        public float hp = 5f;
        public int lockJet = 2, lockHover = 6;   // 기체당 락온 한도(가안, SPEC)
        public float jetRange = 1.0f, hoverRange = 0.12f;
    }

    [Serializable] public class EnemySpawn
    {
        public EnemyKind kind = EnemyKind.Drone;
        public Vector3 position;
    }

    /// <summary>작전 데이터: 한 판의 구성. 작전 8~10개는 이 에셋을 복제해 만든다.</summary>
    [CreateAssetMenu(menuName = "Skyfold/Operation", fileName = "Operation")]
    public class OperationData : ScriptableObject
    {
        public string displayName = "Operation";
        public int turnLimit = 5;
        public float executeSeconds = 5f;          // SPEC: 실행 5초
        public List<AllySpawn> allies = new();
        public List<EnemySpawn> enemies = new();

        public struct EnemyStats { public float hp, speed, range, damage; public Color color; public float scale; }

        public static EnemyStats StatsOf(EnemyKind k) => k switch
        {
            EnemyKind.Drone       => new EnemyStats { hp = 1, speed = 0.25f, range = 0.20f, damage = 1, color = new Color(1f, .5f, .3f), scale = 0.04f },
            EnemyKind.Fighter     => new EnemyStats { hp = 2, speed = 0.40f, range = 0.25f, damage = 1, color = new Color(1f, .25f, .25f), scale = 0.05f },
            EnemyKind.Interceptor => new EnemyStats { hp = 2, speed = 0.55f, range = 0.20f, damage = 1, color = new Color(.9f, .2f, .6f), scale = 0.045f },
            EnemyKind.Bomber      => new EnemyStats { hp = 4, speed = 0.15f, range = 0.30f, damage = 2, color = new Color(.7f, .3f, .1f), scale = 0.07f },
            _                     => new EnemyStats { hp = 12, speed = 0.04f, range = 0.45f, damage = 2, color = new Color(.5f, .1f, .1f), scale = 0.16f },
        };
    }
}
