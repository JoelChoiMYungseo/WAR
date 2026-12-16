using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfold
{
    public enum Form { Jet, Hover }
    /// <summary>E1~E5 + 보스 부위(B1). 명칭은 기획 가안.</summary>
    public enum EnemyKind { Drone, Fighter, Turret, Frigate, Jammer, BossBattery, BossCore }
    public enum TimeOfDay { Sunset, Day, Night }
    public enum GoalType { Annihilate, KillKind, KillAny, KillAllKind, BossBatteries, BossCore, Score }
    public enum UpgradeKind { None, LockAll, LockHover, LockJet, PathLen, JetSpeed, HpMul, Ending }
    public enum StarType { Clear, NoDamage, TurnsWithin, StackTimes, SpreadTargets, NoFlare, AllAlive, CardsAtMost, KillKindFirst, BatteriesDestroyed, Manual }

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
        public int phase = 1;                    // 1=시작 시 등장, 2·3=보스 페이즈 증원
    }

    [Serializable] public class StarCond
    {
        public StarType type; public int n; public EnemyKind kind; public string text;
    }

    /// <summary>작전 데이터: 작전표.csv 한 행 = 에셋 1개. 메뉴 Skyfold/Import Data 로 생성.</summary>
    [CreateAssetMenu(menuName = "Skyfold/Operation", fileName = "Operation")]
    public class OperationData : ScriptableObject
    {
        public string id = "OP00";
        public string displayName = "Operation";
        public string unlockAfter = "";            // 이 id 클리어 시 해금(빈 값=처음부터)
        public TimeOfDay timeOfDay = TimeOfDay.Sunset, timeOfDayEnd = TimeOfDay.Sunset;
        public GoalType goal = GoalType.Annihilate; public EnemyKind goalKind; public int goalCount;
        public string goalText;
        public int turnLimit = 5;                  // 0 = 무제한(챌린지)
        public float executeSeconds = 5f;          // SPEC: 실행 5초
        public bool endless;                       // 점수 챌린지(웨이브 증가)
        public int bossPhases;                     // 0=보스 없음
        public List<AllySpawn> allies = new();
        public List<EnemySpawn> enemies = new();
        public List<CardData> startCards = new();  // 이 작전에 들고 갈 수 있는 카드(보유분과 교집합)
        public int startCardPick;                  // "중 N장" (0=전부). TODO: 플레이어 선택 UI, 지금은 앞에서 N장
        public CardData rewardCard;
        public UpgradeKind upgrade; public float upgradeValue;   // 기체강화 보상(최초 클리어 1회)
        public string upgradeText;
        public int recommendedLock, difficulty;
        public List<StarCond> stars = new();
        public string intent;

        public struct EnemyStats { public float hp, speed, range, damage; public int shots; public bool large, weak; public Color color; public float scale; }

        public static EnemyStats StatsOf(EnemyKind k) => k switch
        {
            EnemyKind.Drone       => new EnemyStats { hp = 1, speed = 0.30f, range = 0f,   damage = 0, shots = 0, color = new Color(1f, .5f, .3f),  scale = 0.04f },
            EnemyKind.Fighter     => new EnemyStats { hp = 2, speed = 0.40f, range = 0.30f, damage = 1, shots = 1, color = new Color(1f, .25f, .25f), scale = 0.05f },
            EnemyKind.Turret      => new EnemyStats { hp = 3, speed = 0f,    range = 0.45f, damage = 1, shots = 2, color = new Color(.8f, .5f, .1f),  scale = 0.06f },
            EnemyKind.Frigate     => new EnemyStats { hp = 6, speed = 0.05f, range = 0.50f, damage = 1, shots = 1, color = new Color(.5f, .5f, .55f), scale = 0.12f, large = true },
            EnemyKind.Jammer      => new EnemyStats { hp = 3, speed = 0.30f, range = 0f,   damage = 0, shots = 0, color = new Color(.9f, .2f, .7f),  scale = 0.06f },
            EnemyKind.BossBattery => new EnemyStats { hp = 4, speed = 0f,    range = 0.50f, damage = 1, shots = 2, color = new Color(.6f, .1f, .1f),  scale = 0.07f, large = true, weak = true },
            _                     => new EnemyStats { hp = 8, speed = 0f,    range = 0.50f, damage = 1, shots = 2, color = new Color(.9f, .1f, .1f),  scale = 0.09f, large = true, weak = true },
        };
    }
}
